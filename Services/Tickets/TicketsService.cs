using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
namespace Sigav.Services.Tickets;
public class TicketException(int status,string message):Exception(message){public int Status{get;}=status;}
public partial class TicketsService(SigavSeguridadContext db,NavegacionService nav,IWebHostEnvironment env)
{
    public int UsuarioId=>nav.UsuarioId;
    public async Task<IQueryable<TkTicket>> Consulta(bool propios=false,bool bandeja=false)
    {
        var mis=await nav.PuedeAsync("tk.mis");var agente=await nav.PuedeAsync("tk.bandeja");var global=agente&&await Global();
        var areas=agente?await AreasConsulta():[];
        var personales=(await Accesos()).Where(x=>x.Perfil!=PerfilesTicket.Ninguno).Select(x=>x.AreaId).ToArray();
        return db.TkTickets.AsNoTracking().Where(t=>!bandeja&&mis&&t.SolicitanteId==UsuarioId&&(global||personales.Contains(t.AreaId))||!propios&&agente&&(global||areas.Contains(t.AreaId)));
    }
    public async Task<TkTicket> Obtener(int id,bool rastrear=false)
    {
        var consulta=await Consulta();
        return await (rastrear?consulta.AsTracking():consulta).SingleOrDefaultAsync(x=>x.Id==id)??throw new TicketException(404,"No se encontró el ticket.");
    }
    public async Task<TicketOpciones> Opciones(int[]? permitidas=null)
    {
        permitidas??=await Global()?await db.TkAreas.Select(a=>a.Id).ToArrayAsync():(await Accesos()).Where(a=>a.Perfil!=PerfilesTicket.Ninguno&&a.PuedeCrear).Select(a=>a.AreaId).ToArray();
        return new(await db.TkAreas.AsNoTracking().Include(x=>x.Dependencia).Where(x=>x.Activa&&permitidas.Contains(x.Id)).OrderBy(x=>x.Nombre).ToListAsync(),await db.TkCategorias.AsNoTracking().Where(x=>x.Activa&&x.Area.Activa&&permitidas.Contains(x.AreaId)).OrderBy(x=>x.Nombre).ToListAsync(),await db.TkPrioridades.AsNoTracking().Where(x=>x.Activa).OrderBy(x=>x.Nivel).ToListAsync(),await db.Sedes.AsNoTracking().Where(x=>x.Activa).OrderBy(x=>x.Nombre).ToListAsync(),await db.Dependencias.AsNoTracking().Where(x=>x.Activa&&x.Sede.Activa).OrderBy(x=>x.Nombre).ToListAsync(),await db.ParametrosSistema.AsNoTracking().SingleAsync()){Tipos=await db.TkTiposSolicitud.AsNoTracking().Where(t=>t.Activo).OrderBy(t=>t.Nombre).ToListAsync()};
    }
    private async Task<TkSla> Politica(int area,int categoria,int prioridad)
    {
        if(!await db.TkCategorias.AnyAsync(x=>x.Id==categoria&&x.AreaId==area&&x.Activa&&x.Area.Activa))throw new TicketException(400,"Selecciona una categoría activa que pertenezca al área.");
        if(!await db.TkPrioridades.AnyAsync(x=>x.Id==prioridad&&x.Activa))throw new TicketException(400,"Selecciona una prioridad activa.");
        return await db.TkSlas.AsNoTracking().SingleOrDefaultAsync(x=>x.AreaId==area&&x.PrioridadId==prioridad)??throw new TicketException(400,"El área no tiene un acuerdo de servicio para esta prioridad. Comunícalo al administrador.");
    }
    public async Task<int> Crear(TicketEntrada x)
    {
        if(!await nav.PuedeAsync("tk.mis",Sigav.Models.Navegacion.AccionPermiso.Crear))throw new TicketException(403,"No tienes permiso para radicar casos.");
        var parametros=await db.ParametrosSistema.AsNoTracking().SingleAsync();if(!parametros.RecibirTickets)throw new TicketException(400,"La recepción de nuevos casos está suspendida temporalmente.");
        Texto(x.Titulo,180,"el título");Texto(x.Descripcion,8000,"la descripción");
        if(!await PuedeCrearEn(x.AreaId))throw new TicketException(403,"Tu rol no permite crear solicitudes en esta área.");
        if(x.TipoSolicitudId!=null&&!await db.TkTiposSolicitud.AnyAsync(t=>t.Id==x.TipoSolicitudId&&t.Activo))throw new TicketException(400,"Selecciona un tipo de solicitud activo.");
        var evaluacion=x.SituacionServicio!=null
            ?await EvaluarAutomaticamente(x.AreaId,x.CategoriaId,x.Impacto,x.SituacionServicio.Value,x.AlternativaDisponible,x.RiesgoAsistencial,x.TipoSolicitudId)
            :await EvaluarServicio(x.AreaId,x.CategoriaId,x.PrioridadId,x.Impacto,x.Urgencia,x.RiesgoAsistencial);
        x.PrioridadId=evaluacion.PrioridadId;x.Urgencia=evaluacion.Urgencia;
        await DependenciaAtencion(x);
        var descripcion=await DescripcionSolicitud(x);
        if(x.SedeId!=null&&!await db.Sedes.AnyAsync(s=>s.Id==x.SedeId&&s.Activa))throw new TicketException(400,"La sede no está disponible.");
        if(x.DependenciaId!=null&&!await db.Dependencias.AnyAsync(d=>d.Id==x.DependenciaId&&d.SedeId==x.SedeId&&d.Activa&&d.Sede.Activa))throw new TicketException(400,"La dependencia debe pertenecer a la sede seleccionada.");
        var ahora=DateTimeOffset.UtcNow;
        var t=new TkTicket{Titulo=x.Titulo.Trim(),Descripcion=descripcion,SolicitanteId=UsuarioId,AreaId=x.AreaId,CategoriaId=x.CategoriaId,PrioridadId=x.PrioridadId,SedeId=x.SedeId,DependenciaId=x.DependenciaId,ReferenciaActivo=x.ReferenciaActivo?.Trim(),Creado=ahora,Actualizado=ahora,VenceRespuesta=ahora.AddMinutes(evaluacion.RespuestaMinutos),VenceResolucion=ahora.AddMinutes(evaluacion.ResolucionMinutos),TipoSolicitudId=x.TipoSolicitudId,Impacto=x.Impacto,Urgencia=x.Urgencia,RiesgoAsistencial=x.RiesgoAsistencial,RespuestaObjetivoMinutos=evaluacion.RespuestaMinutos,ResolucionObjetivoMinutos=evaluacion.ResolucionMinutos};
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;
        var archivos=await PrepararArchivos(t,x.Archivos,false,parametros);
        try{db.TkTickets.Add(t);db.TkAdjuntos.AddRange(archivos);Evento(t,"Caso radicado.");if(evaluacion.Automatica)Evento(t,$"Evaluación automática: servicio {(x.SituacionServicio==3?"detenido":x.SituacionServicio==2?"parcialmente afectado":"operativo")}, alternativa {(x.AlternativaDisponible?"disponible":"no disponible")}, impacto {x.Impacto}, urgencia {x.Urgencia}, prioridad {evaluacion.Prioridad}. {evaluacion.Motivo} Primera respuesta: {evaluacion.RespuestaMinutos} min; solución: {evaluacion.ResolucionMinutos} min.");await db.SaveChangesAsync();await SincronizarSolicitud(t);await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();}
        catch{BorrarPreparados(archivos);throw;}
        return t.Id;
    }
    public async Task Responder(int id,string cuerpo,bool interno,byte[] version)
    {
        Texto(cuerpo,8000,"la respuesta");var t=await Obtener(id,true);
        if(!await Responde(t)||interno&&(!await Gestiona(t)||!await VerInternos(t)))throw new TicketException(403,"No puedes responder o registrar notas internas en este caso.");
        Abierto(t);Version(t,version);
        var agente=await Gestiona(t)&&t.SolicitanteId!=UsuarioId;
        db.TkMensajes.Add(new TkMensaje{Ticket=t,AutorId=UsuarioId,Cuerpo=cuerpo.Trim(),Interno=interno});
        if(agente&&!interno){t.PrimeraRespuesta??=DateTimeOffset.UtcNow;await AutoAsignar(t);if(t.Estado is EstadosTicket.Nuevo or EstadosTicket.Asignado)t.Estado=EstadosTicket.Atencion;}
        if(t.SolicitanteId==UsuarioId&&t.Estado==EstadosTicket.Espera){t.Estado=EstadosTicket.Atencion;Evento(t,"El solicitante respondió; el caso vuelve a atención.");}
        await Guardar();
    }
    public async Task Asignar(int id,int areaId,int categoriaId,int prioridadId,int? asignadoId,byte[] version)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;
        await BloquearRelaciones();
        var t=await Obtener(id,true);Abierto(t);
        if(!await Atiende(t))throw new TicketException(403,"No puedes gestionar esta área.");
        var coordina=await Coordina(t);
        if(!coordina&&(t.AsignadoId!=null||asignadoId!=UsuarioId||areaId!=t.AreaId||categoriaId!=t.CategoriaId||prioridadId!=t.PrioridadId))throw new TicketException(403,"Solo puedes tomar un caso sin asignar. La reclasificación requiere coordinación.");
        if(areaId!=t.AreaId&&(!await Transfiere(t.AreaId)||!await Transfiere(areaId)))throw new TicketException(403,"La transferencia requiere autorización en el área de destino.");
        var reclasifica=areaId!=t.AreaId||categoriaId!=t.CategoriaId||prioridadId!=t.PrioridadId;
        var sla=reclasifica?await EvaluarServicio(areaId,categoriaId,prioridadId,t.Impacto,t.Urgencia,t.RiesgoAsistencial):null;
        if(sla!=null)prioridadId=sla.PrioridadId;
        if(asignadoId!=null&&!(await AgentesAsignables([areaId])).Any(x=>x.UsuarioId==asignadoId))throw new TicketException(400,"Selecciona un agente activo y autorizado para el área de destino.");
        if(areaId!=t.AreaId)await SincronizacionGestion.ComprobarProcesos(db,t,"transferir");
        await ComprobarAsignacionOrden(t,asignadoId);
        Version(t,version);t.AreaId=areaId;t.CategoriaId=categoriaId;t.PrioridadId=prioridadId;t.AsignadoId=asignadoId;
        if(reclasifica){var destino=new TicketEntrada{AreaId=areaId};await DependenciaAtencion(destino);if(destino.DependenciaId!=null){t.DependenciaId=destino.DependenciaId;t.SedeId=destino.SedeId;}}
        if(sla!=null){t.VenceRespuesta=t.Creado.AddMinutes(sla.RespuestaMinutos);t.VenceResolucion=t.Creado.AddMinutes(sla.ResolucionMinutos);t.RespuestaObjetivoMinutos=sla.RespuestaMinutos;t.ResolucionObjetivoMinutos=sla.ResolucionMinutos;}
        if(t.Estado is EstadosTicket.Nuevo or EstadosTicket.Asignado)t.Estado=asignadoId==null?EstadosTicket.Nuevo:EstadosTicket.Asignado;
        Evento(t,"Clasificación y asignación actualizadas. Los plazos se calculan desde la radicación original.");await Guardar();
        if(tx!=null)await tx.CommitAsync();
    }
    public async Task Estado(int id,string accion,string nota,byte[] version)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;
        await BloquearRelaciones();
        Texto(nota,8000,"el motivo o resultado");var t=await Obtener(id,true);Version(t,version);
        var agente=await Gestiona(t);var propio=await PropietarioConEdicion(t);
        if(accion is "resolver" or "cerrar")await ComprobarDependencias(t);
        if(accion is "resolver" or "cerrar" or "cancelar")await SincronizacionGestion.ComprobarProcesos(db,t,accion);
        switch(accion)
        {
            case "atender":case "esperar":case "resolver":
                if(!agente)throw new TicketException(403,"El cambio requiere un agente autorizado y asignado.");Abierto(t);await AutoAsignar(t);
                t.Estado=accion=="atender"?EstadosTicket.Atencion:accion=="esperar"?EstadosTicket.Espera:EstadosTicket.Resuelto;
                if(accion=="resolver"){t.Resuelto=DateTimeOffset.UtcNow;t.PrimeraRespuesta??=t.Resuelto;db.TkMensajes.Add(new TkMensaje{Ticket=t,AutorId=UsuarioId,Cuerpo=nota.Trim()});}
                break;
            case "cerrar":
                if(!(agente||propio)||t.Estado!=EstadosTicket.Resuelto)throw new TicketException(400,"Solo puede cerrarse un caso resuelto por su solicitante o agente autorizado.");
                t.Estado=EstadosTicket.Cerrado;t.Cerrado=DateTimeOffset.UtcNow;break;
            case "reabrir":
                if(await db.TkRelacionesTicket.AnyAsync(r=>r.Activa&&r.Obligatoria&&r.RelacionadoId==id&&(r.Principal.Estado==EstadosTicket.Resuelto||r.Principal.Estado==EstadosTicket.Cerrado)))throw new TicketException(400,"Reabre primero el caso principal antes de reabrir una dependencia obligatoria.");
                var config=await db.ParametrosSistema.AsNoTracking().SingleAsync();
                if(!(agente||propio)||t.Estado is not EstadosTicket.Resuelto and not EstadosTicket.Cerrado||t.Resuelto==null||t.Resuelto.Value.AddDays(config.ReaperturaDias)<DateTimeOffset.UtcNow)throw new TicketException(400,"El caso no puede reabrirse o superó el plazo configurado.");
                t.Estado=EstadosTicket.Atencion;t.Resuelto=null;t.Cerrado=null;t.Reaperturas++;break;
            case "cancelar":
                var anula=await Cancela(t);
                if(!anula)throw new TicketException(403,"No tienes permiso para cancelar el caso.");Abierto(t);t.Estado=EstadosTicket.Cancelado;break;
            default:throw new TicketException(400,"Acción no válida.");
        }
        if(accion!="resolver")db.TkMensajes.Add(new TkMensaje{Ticket=t,AutorId=UsuarioId,Cuerpo=nota.Trim()});
        if(agente&&t.SolicitanteId!=UsuarioId&&accion is "atender" or "esperar")t.PrimeraRespuesta??=DateTimeOffset.UtcNow;
        Evento(t,"Estado: "+t.Estado+". "+nota.Trim()[..Math.Min(nota.Trim().Length,400)]);await Guardar();
        if(tx!=null)await tx.CommitAsync();
    }
    public async Task Calificar(int id,int valor,string? comentario,byte[] version)
    {
        var t=await Obtener(id,true);
        if(!await PropietarioConEdicion(t))throw new TicketException(403,"Solo el solicitante puede calificar.");
        if(t.Estado is not EstadosTicket.Resuelto and not EstadosTicket.Cerrado||t.Calificacion!=null||valor<1||valor>5||(comentario?.Length??0)>1000)throw new TicketException(400,"Selecciona una calificación de 1 a 5 para un caso resuelto sin calificar.");
        Version(t,version);t.Calificacion=valor;t.ComentarioCalificacion=comentario?.Trim();Evento(t,"Atención valorada por el solicitante.");await Guardar();
    }
    private void Version(TkTicket t,byte[] version){if(version is not{Length:8})throw new TicketException(400,"Recarga el caso para obtener su versión vigente.");if(!t.Version.SequenceEqual(version))throw new TicketException(409,"El caso cambió. Recarga antes de continuar.");db.Entry(t).Property(x=>x.Version).OriginalValue=version;t.Actualizado=DateTimeOffset.UtcNow;}
    private static void Abierto(TkTicket t){if(EstadosTicket.Final(t.Estado))throw new TicketException(400,"El caso ya está finalizado. Usa la reapertura si corresponde.");}
    private static void Texto(string? valor,int max,string campo){if(string.IsNullOrWhiteSpace(valor)||valor.Length>max)throw new TicketException(400,"Completa "+campo+" (hasta "+max+" caracteres).");}
    private void Evento(TkTicket t,string texto)=>db.TkEventos.Add(new TkEvento{Ticket=t,AutorId=UsuarioId,Detalle=texto});
    private async Task Guardar(){try{foreach(var e in db.ChangeTracker.Entries<TkTicket>().Where(e=>e.State==EntityState.Modified).ToList())await SincronizarSolicitud(e.Entity);await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){throw new TicketException(409,"Otro usuario actualizó el caso. Recarga la página antes de continuar.");}}
}
