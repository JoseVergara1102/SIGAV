using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    public async Task<PrioridadServicio> Previsualizar(int areaId,int categoriaId,int prioridadId,int impacto,int urgencia,bool riesgo,int? situacionServicio=null,bool alternativaDisponible=false,int? tipoSolicitudId=null)
    {
        if(!await PuedeCrearEn(areaId))throw new TicketException(403,"No tienes acceso al servicio solicitado.");
        return situacionServicio!=null
            ?await EvaluarAutomaticamente(areaId,categoriaId,impacto,situacionServicio.Value,alternativaDisponible,riesgo,tipoSolicitudId)
            :await EvaluarServicio(areaId,categoriaId,prioridadId,impacto,urgencia,riesgo);
    }
    private async Task<PrioridadServicio> EvaluarAutomaticamente(int areaId,int categoriaId,int impacto,int situacion,bool alternativa,bool riesgo,int? tipoSolicitudId)
    {
        if(situacion is <1 or >3||impacto is <1 or >3)throw new TicketException(400,"Selecciona el alcance y el estado del servicio.");
        var tipo=tipoSolicitudId==null?null:await db.TkTiposSolicitud.AsNoTracking().SingleOrDefaultAsync(t=>t.Id==tipoSolicitudId&&t.Activo)??throw new TicketException(400,"Selecciona un tipo de solicitud activo.");
        var emergencia=tipo?.Codigo=="EMERGENCIA";
        var urgencia=riesgo||emergencia||situacion==3&&!alternativa?3:situacion==3||situacion==2&&!alternativa?2:1;
        var prioridades=await db.TkPrioridades.AsNoTracking().Where(p=>p.Activa).OrderBy(p=>p.Nivel).ThenBy(p=>p.Id).ToListAsync();
        if(prioridades.Count==0)throw new TicketException(400,"No hay prioridades activas. Comunícalo al administrador.");
        // Matriz de referencia: suma 2–3 baja, 4 normal, 5 alta y 6 crítica.
        // Se adapta al número de prioridades activas; la matriz institucional tiene precedencia.
        var nivel=(impacto+urgencia) switch{<=3=>0,4=>1,5=>2,_=>3};
        var indice=(int)Math.Round(nivel*(prioridades.Count-1)/3d,MidpointRounding.AwayFromZero);
        var calculo=await EvaluarServicio(areaId,categoriaId,prioridades[indice].Id,impacto,urgencia,riesgo,emergencia);
        var motivo=riesgo?"Riesgo para la seguridad del paciente: atención inmediata.":emergencia?"Solicitud de emergencia: atención inmediata.":situacion==3&&!alternativa?"Servicio detenido sin alternativa: atención inmediata.":situacion==3?"Servicio detenido con una alternativa disponible.":situacion==2&&!alternativa?"Servicio parcialmente afectado sin alternativa disponible.":situacion==2?"Servicio parcialmente afectado con una alternativa disponible.":"El servicio continúa funcionando y permite programar la atención.";
        var origen=riesgo||emergencia?"Se aplica la prioridad activa de mayor nivel.":calculo.Calculada?"Prioridad definida por la matriz configurada del área.":"Prioridad definida por el alcance y la urgencia calculada.";
        return calculo with{Automatica=true,Calculada=true,Motivo=motivo+" "+origen};
    }
    private async Task<PrioridadServicio> EvaluarServicio(int areaId,int categoriaId,int prioridadId,int impacto,int urgencia,bool riesgo,bool emergencia=false)
    {
        if(impacto is <1 or >3||urgencia is <1 or >3)throw new TicketException(400,"Impacto y urgencia deben estar entre 1 y 3.");
        if(!await db.TkCategorias.AnyAsync(c=>c.Id==categoriaId&&c.AreaId==areaId&&c.Activa&&c.Area.Activa))throw new TicketException(400,"Selecciona un servicio activo del área.");
        var matriz=await db.TkMatrizPrioridades.AsNoTracking().Where(m=>m.AreaId==areaId&&m.Impacto==impacto&&m.Urgencia==urgencia&&m.Activa&&m.Prioridad.Activa).Select(m=>(int?)m.PrioridadId).SingleOrDefaultAsync();
        var prioridad=await db.TkPrioridades.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==(matriz??prioridadId)&&p.Activa)??throw new TicketException(400,"Selecciona una prioridad activa.");
        if(riesgo||emergencia)prioridad=await db.TkPrioridades.AsNoTracking().Where(p=>p.Activa).OrderByDescending(p=>p.Nivel).ThenBy(p=>p.Id).FirstAsync();
        var plazos=await PlazosServicio(areaId,categoriaId,prioridad.Id);
        var ahora=DateTimeOffset.UtcNow;
        return new(prioridad.Id,prioridad.Nombre,plazos.respuesta,plazos.resolucion,matriz!=null||riesgo||emergencia,riesgo){Impacto=impacto,Urgencia=urgencia,RespuestaEstimada=ahora.AddMinutes(plazos.respuesta),ResolucionEstimada=ahora.AddMinutes(plazos.resolucion)};
    }
    private async Task<(int respuesta,int resolucion)> PlazosServicio(int area,int categoria,int prioridad)
    {
        var regla=await db.TkReglasServicio.AsNoTracking().Where(r=>r.Activa&&r.AreaId==area&&r.PrioridadId==prioridad&&(r.CategoriaId==null||r.CategoriaId==categoria)).OrderByDescending(r=>r.CategoriaId!=null).FirstOrDefaultAsync();
        if(regla!=null)return(regla.RespuestaMinutos,regla.ResolucionMinutos);
        var anterior=await Politica(area,categoria,prioridad);
        return(checked(anterior.RespuestaHoras*60),checked(anterior.ResolucionHoras*60));
    }
    public async Task Recibir(int id,byte[] version)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();
        var t=await Obtener(id,true);Abierto(t);
        if(!await Gestiona(t))throw new TicketException(403,"Solo el responsable autorizado puede recibir el caso.");
        if(t.Recibido!=null)throw new TicketException(400,"El caso ya tiene recepción registrada.");
        Version(t,version);await AutoAsignar(t);t.Recibido=DateTimeOffset.UtcNow;t.RecibidoPorId=UsuarioId;
        await ConfirmarRecepcionOrden(t);
        Evento(t,"Recepción confirmada por el responsable. La primera respuesta se mide por separado.");await Guardar();
        if(tx!=null)await tx.CommitAsync();
    }
    public async Task Reevaluar(int id,int? tipoSolicitudId,int impacto,int urgencia,bool riesgo,int prioridadId,string motivo,byte[] version)
    {
        Texto(motivo,1000,"el motivo de la evaluación");var t=await Obtener(id,true);Abierto(t);
        if(!await Coordina(t))throw new TicketException(403,"La evaluación requiere coordinación del área.");
        if(tipoSolicitudId!=null&&tipoSolicitudId!=t.TipoSolicitudId&&!await db.TkTiposSolicitud.AnyAsync(x=>x.Id==tipoSolicitudId&&x.Activo))throw new TicketException(400,"Selecciona un tipo activo.");
        var calculo=await EvaluarServicio(t.AreaId,t.CategoriaId,prioridadId,impacto,urgencia,riesgo);
        var antes=$"Impacto {t.Impacto}, urgencia {t.Urgencia}, riesgo {(t.RiesgoAsistencial?"sí":"no")}, prioridad {t.PrioridadId}";
        Version(t,version);t.TipoSolicitudId=tipoSolicitudId;t.Impacto=impacto;t.Urgencia=urgencia;t.RiesgoAsistencial=riesgo;t.PrioridadId=calculo.PrioridadId;
        t.RespuestaObjetivoMinutos=calculo.RespuestaMinutos;t.ResolucionObjetivoMinutos=calculo.ResolucionMinutos;
        t.VenceRespuesta=t.Creado.AddMinutes(calculo.RespuestaMinutos);t.VenceResolucion=t.Creado.AddMinutes(calculo.ResolucionMinutos);
        Evento(t,$"Evaluación: {antes} → impacto {impacto}, urgencia {urgencia}, riesgo {(riesgo?"sí":"no")}, prioridad {calculo.PrioridadId}. Plazos desde la radicación original.");
        db.TkMensajes.Add(new(){Ticket=t,AutorId=UsuarioId,Cuerpo="Motivo de evaluación del servicio: "+motivo.Trim()});await Guardar();
    }
    public async Task<TicketKanban> Kanban(string? buscar,int? areaId,bool mios)
    {
        var origen=await Consulta(bandeja:true);var q=origen;
        if(areaId!=null)q=q.Where(t=>t.AreaId==areaId);
        if(mios)q=q.Where(t=>t.AsignadoId==UsuarioId);
        if(!string.IsNullOrWhiteSpace(buscar)){buscar=buscar.Trim();int.TryParse(buscar.Split('-').Last(),out var numero);q=q.Where(t=>t.Titulo.Contains(buscar)||t.Id==numero);}
        var grupos=await q.GroupBy(t=>t.Estado).Select(g=>new{Estado=g.Key,Total=g.Count()}).ToListAsync();
        var columnas=new List<KanbanColumna>();
        foreach(var estado in EstadosTicket.Todos)columnas.Add(new(estado,grupos.SingleOrDefault(g=>g.Estado==estado)?.Total??0,await Ficha(q.Where(t=>t.Estado==estado)).OrderByDescending(t=>t.RiesgoAsistencial).ThenByDescending(t=>t.Prioridad.Nivel).ThenBy(t=>t.VenceResolucion).Take(30).ToListAsync()));
        var permitidas=await origen.Select(t=>t.AreaId).Distinct().ToArrayAsync();
        var areas=await db.TkAreas.AsNoTracking().Where(a=>permitidas.Contains(a.Id)).OrderBy(a=>a.Nombre).ToListAsync();
        return new(columnas,areas,buscar,areaId,mios);
    }
    // El mismo cerrojo serializa vínculos y cierres para evitar dependencias nuevas durante un cierre.
    private async Task BloquearRelaciones()
    {
        await ControlDependenciasTicket.Bloquear(db);
    }
    public async Task Relacionar(int id,int relacionadoId,bool obligatoria,string motivo,byte[] version)
    {
        Texto(motivo,500,"el motivo de la relación");
        await using var tx=await db.Database.BeginTransactionAsync();await BloquearRelaciones();
        var principal=await Obtener(id,true);var destino=await Obtener(relacionadoId,true);
        if(id==relacionadoId)throw new TicketException(400,"Un caso no puede relacionarse consigo mismo.");
        if(!await Coordina(principal)||!await Coordina(destino))throw new TicketException(403,"La vinculación requiere coordinación autorizada en ambas áreas.");
        Abierto(principal);Version(principal,version);
        if(await db.TkRelacionesTicket.AnyAsync(r=>r.PrincipalId==id&&r.RelacionadoId==relacionadoId&&r.Activa))throw new TicketException(400,"Los casos ya están vinculados.");
        if(obligatoria)
        {
            var pendientes=new HashSet<int>{relacionadoId};var vistos=new HashSet<int>();
            while(pendientes.Count>0)
            {
                if(pendientes.Contains(id))throw new TicketException(400,"La dependencia produciría un ciclo entre casos.");
                vistos.UnionWith(pendientes);var lote=pendientes.ToArray();
                pendientes=(await db.TkRelacionesTicket.Where(r=>r.Activa&&r.Obligatoria&&lote.Contains(r.PrincipalId)).Select(r=>r.RelacionadoId).ToListAsync()).Where(x=>!vistos.Contains(x)).ToHashSet();
            }
        }
        db.TkRelacionesTicket.Add(new(){Principal=principal,Relacionado=destino,Obligatoria=obligatoria,Motivo=motivo.Trim(),AutorId=UsuarioId});
        Evento(principal,obligatoria?"Se vinculó una dependencia obligatoria.":"Se vinculó un caso relacionado.");
        // No copiar códigos, títulos ni datos del caso relacionado al historial visible del solicitante.
        await Guardar();await tx.CommitAsync();
    }
    public async Task RetirarRelacion(int id,int relacionId,string motivo,byte[] version)
    {
        Texto(motivo,500,"el motivo del retiro");await using var tx=await db.Database.BeginTransactionAsync();await BloquearRelaciones();
        var t=await Obtener(id,true);Abierto(t);var r=await db.TkRelacionesTicket.Include(r=>r.Relacionado).SingleOrDefaultAsync(r=>r.Id==relacionId&&r.PrincipalId==id&&r.Activa)??throw new TicketException(404,"Relación no encontrada.");
        if(!await Coordina(t)||!await (await Consulta()).AnyAsync(x=>x.Id==r.RelacionadoId)||!await Coordina(r.Relacionado)&&r.Relacionado.Estado!=EstadosTicket.Cancelado)throw new TicketException(403,"El retiro requiere coordinación autorizada en ambos casos.");
        Version(t,version);r.Activa=false;r.Retirada=DateTimeOffset.UtcNow;r.RetiradaPorId=UsuarioId;r.MotivoRetiro=motivo.Trim();Evento(t,"Relación retirada con justificación registrada por coordinación.");await Guardar();await tx.CommitAsync();
    }
    public async Task<List<TicketVinculado>> Relaciones(int id)
    {
        var t=await Obtener(id);var visibles=await Consulta();
        var relaciones=await db.TkRelacionesTicket.AsNoTracking().Where(r=>r.Activa&&(r.PrincipalId==id||r.RelacionadoId==id)&&visibles.Any(v=>v.Id==r.PrincipalId)&&visibles.Any(v=>v.Id==r.RelacionadoId)).Include(r=>r.Principal).Include(r=>r.Relacionado).ToListAsync();
        var lista=new List<TicketVinculado>();
        foreach(var r in relaciones){var otro=r.PrincipalId==id?r.Relacionado:r.Principal;lista.Add(new(r.Id,otro.Id,otro.Codigo,otro.Titulo,otro.Estado,r.Obligatoria,r.PrincipalId==id,r.PrincipalId==id&&!EstadosTicket.Final(t.Estado)&&await Coordina(t)&&(otro.Estado==EstadosTicket.Cancelado||await Coordina(otro))));}
        return lista;
    }
    public async Task<List<object>> BuscarRelacion(int id,string? buscar)
    {
        var t=await Obtener(id);if(!await Coordina(t))throw new TicketException(403,"La vinculación requiere coordinación del área.");
        if(string.IsNullOrWhiteSpace(buscar)||buscar.Trim().Length<2)return [];
        buscar=buscar.Trim();if(buscar.Length>180)throw new TicketException(400,"La búsqueda es demasiado extensa.");
        int.TryParse(buscar.Split('-').Last(),out var numero);
        var permitidas=await Global()?await db.TkAreas.Select(a=>a.Id).ToArrayAsync():(await Accesos()).Where(a=>a.Perfil==PerfilesTicket.Administrador&&a.PuedeAsignar).Select(a=>a.AreaId).ToArray();
        var casos=await (await Consulta()).Where(c=>c.Id!=id&&permitidas.Contains(c.AreaId)&&(c.Id==numero||c.Titulo.Contains(buscar))).OrderByDescending(c=>c.Id).Take(20).ToListAsync();
        return casos.Select(c=>(object)new{id=c.Id,texto=c.Codigo+" · "+c.Titulo}).ToList();
    }
    private async Task ComprobarDependencias(TkTicket t)
    {
        if(await ControlDependenciasTicket.Incompletas(db,t.Id))throw new TicketException(400,"Completa las dependencias obligatorias antes de resolver o cerrar este caso.");
    }
}
