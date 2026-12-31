using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services.Nomina;
namespace Sigav.Services.TalentoHumano;

/// <summary>Cuadro de turnos: consulta, programación por lotes, clasificación de horas y entrega a Nómina.</summary>
public class TurnosService(SigavSeguridadContext db,SigavNominaContext nomina,NavegacionService nav,TalentoHumanoService th,NominaSp sql)
{
 private const int MaximoCeldas=1500;
 private record Programado(int EmpleadoId,DateOnly Dia,ThTurno? Turno);
 public async Task<ThReglaTurno> Regla()
 {
  var r=await db.Set<ThReglaTurno>().AsNoTracking().OrderBy(r=>r.Id).FirstOrDefaultAsync()??new();var p=await nav.ParametrosAsync();
  r.SemanasCiclo=p.SemanasCicloTurnos;r.AusenciasBajanMeta=p.AusenciasBajanMeta=="S";return r;
 }
 public Task<List<ThGrupoTurno>> Grupos()=>db.Set<ThGrupoTurno>().AsNoTracking().OrderBy(g=>g.Orden).ThenBy(g=>g.Id).ToListAsync();
 public Task<List<ThTipoTurno>> Tipos()=>db.Set<ThTipoTurno>().AsNoTracking().OrderBy(t=>t.Orden).ThenBy(t=>t.Nombre).ToListAsync();

 // ---- Consulta ----
 public async Task<CuadroVista> Cuadro(RangoTurnos rango,string? area=null,int? cargoId=null,string? q=null,int? empleadoId=null,string? mostrar=null)
 {
  q=string.IsNullOrWhiteSpace(q)?null:q.Trim();if(q?.Length>100)throw new ReglaThException("La búsqueda admite hasta 100 caracteres.");
  var m=new CuadroVista{Rango=rango,Area=string.IsNullOrWhiteSpace(area)?null:area,CargoId=cargoId,Q=q,Tipos=await Tipos(),Grupos=await Grupos(),Regla=await Regla()};
  var contratos=await nomina.Contratos.AsNoTracking().Where(c=>c.Activo||c.RetiroId!=null&&c.Fin>=rango.Desde).OrderBy(c=>c.Activo).ThenBy(c=>c.Id).Select(c=>new{c.EmpleadoId,c.CentroCostoId,c.CentroCosto.Nombre}).ToListAsync();
  var ligados=await db.Set<ThServicioTurno>().AsNoTracking().ToDictionaryAsync(s=>s.CentroCostoId,s=>s.GrupoId);
  m.Servicios=contratos.DistinctBy(c=>c.CentroCostoId).Select(c=>new ServicioTurnos(c.CentroCostoId,c.Nombre,ligados.TryGetValue(c.CentroCostoId,out var g)?g:null)).OrderBy(s=>s.Nombre,StringComparer.CurrentCulture).ToList();
  var areas=contratos.GroupBy(c=>c.EmpleadoId).ToDictionary(g=>g.Key,g=>g.Last().Nombre);
  // Desde el inicio del ciclo: las extras se acumulan por ciclo aunque el rango empiece a mitad.
  var ciclo=CalculoHorasTurno.Ciclo(rango.Desde,m.Regla);var inicio=RelojTh.Inicio(ciclo).AddDays(-1);var fin=RelojTh.Inicio(CalculoHorasTurno.Lunes(rango.Hasta).AddDays(7));
  var empleados=await db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Include(e=>e.TipoIdentificacion).Where(e=>empleadoId!=null?e.Id==empleadoId:e.Activo&&(cargoId==null||e.CargoId==cargoId)&&(q==null||(e.Nombres+" "+e.Apellidos).Contains(q)||e.NumeroIdentificacion.Contains(q))).ToListAsync();
  var turnos=(await db.ThTurnos.AsNoTracking().Where(t=>!t.Anulado&&t.Inicio<fin&&t.Fin>inicio&&(empleadoId==null||t.EmpleadoId==empleadoId)).ToListAsync()).ToLookup(t=>t.EmpleadoId);
  var cierre=CalculoHorasTurno.FinCiclo(rango.Hasta,m.Regla);var desde=RelojTh.Inicio(ciclo);var hasta=RelojTh.Inicio(cierre.AddDays(1));// La meta depende de las ausencias de todo el ciclo, también las posteriores al rango.
  var ausencias=(await db.ThAusencias.AsNoTracking().Include(a=>a.Motivo).Where(a=>a.Estado==EstadoNovedad.Aprobada&&a.Inicio<hasta&&a.Fin>desde&&(empleadoId==null||a.EmpleadoId==empleadoId)).ToListAsync()).ToLookup(a=>a.EmpleadoId);
  var vacaciones=(await db.ThVacaciones.AsNoTracking().Where(v=>v.Estado==EstadoNovedad.Aprobada&&v.Inicio<=cierre&&v.Fin>=ciclo&&(empleadoId==null||v.EmpleadoId==empleadoId)).ToListAsync()).ToLookup(v=>v.EmpleadoId);
  foreach(var e in empleados)
  {
   var nombre=areas.GetValueOrDefault(e.Id,"SIN SERVICIO ASIGNADO");if(m.Area!=null&&nombre!=m.Area)continue;
   // El tiempo compensatorio devuelve horas extras ya trabajadas: si bajara la meta, se contarían otra vez.
   var suyas=ausencias[e.Id].ToLookup(a=>a.Motivo.Codigo=="COMPENSATORIO");
   decimal Ausente(DateOnly d)=>!m.Regla.AusenciasBajanMeta?0:d.DayOfWeek!=DayOfWeek.Sunday&&vacaciones[e.Id].Any(v=>v.Inicio<=d&&v.Fin>=d)?m.Regla.HorasDiaLaboral:CalculoHorasTurno.HorasAusente(d,suyas[false],m.Regla);
   var suyos=turnos[e.Id].ToList();var dias=CalculoHorasTurno.PorDia(suyos,m.Regla,Ausente);
   var fila=new FilaCuadro{Empleado=e,Area=nombre,Dias=dias,Turnos=suyos.OrderBy(t=>t.Inicio).ToLookup(CalculoHorasTurno.Dia)};
   NovedadCuadro? Novedad(DateOnly d)=>vacaciones[e.Id].Any(v=>v.Inicio<=d&&v.Fin>=d)?new("V","Vacaciones aprobadas"):ausencias[e.Id].FirstOrDefault(a=>a.Inicio<RelojTh.Inicio(d.AddDays(1))&&a.Fin>RelojTh.Inicio(d)) is{ } a?new("AUS",a.Motivo.Nombre):null;
   foreach(var d in rango.Fechas)
   {
    if(dias.TryGetValue(d,out var h))fila.Horas.Sumar(h);
    if(Novedad(d) is{ } n)fila.Novedades[d]=n;
   }
   fila.Alertas=CalculoHorasTurno.Alertas(suyos,dias,m.Regla,rango,Ausente,d=>CalculoHorasTurno.HorasAusente(d,suyas[true],m.Regla));m.Filas.Add(fila);
  }
  m.Filas=m.Filas.OrderBy(f=>f.Area,StringComparer.CurrentCulture).ThenBy(f=>f.Empleado.NombreCompleto,StringComparer.CurrentCulture).ToList();
  // Quien está en vacaciones también se ve, aunque no tenga turnos.
  bool Tiene(FilaCuadro f)=>f.Turnos.Any(g=>g.Key>=rango.Desde&&g.Key<=rango.Hasta)||f.Novedades.Values.Any(n=>n.Vacaciones);
  m.Personas=m.Filas.Count;m.ConTurnos=m.Filas.Count(Tiene);
  if(mostrar!=null)
  {
   // Sin elegir nada se ven quienes ya tienen turnos; si nadie tiene o se busca por nombre, todos.
   m.Mostrar=mostrar is "con" or "sin" or "todos"?mostrar:m.ConTurnos>0&&q==null?"con":"todos";
   if(m.Mostrar!="todos")m.Filas=m.Filas.Where(f=>Tiene(f)==(m.Mostrar=="con")).ToList();
  }
  m.Areas=areas.Values.Distinct().Order().ToList();
  m.Cargos=await db.ThCargos.AsNoTracking().Where(c=>db.ThEmpleados.Any(e=>e.Activo&&e.CargoId==c.Id)).OrderBy(c=>c.Nombre).ToListAsync();
  return m;
 }

 // ---- Programación por lotes ----
 public static ThTurno Nuevo(int empleado,DateOnly dia,ThTipoTurno t)
 {
  var inicio=RelojTh.Local(dia.ToDateTime(t.HoraInicio));return new(){EmpleadoId=empleado,Inicio=inicio,Fin=RelojTh.Local(dia.AddDays(t.CruzaMedianoche?1:0).ToDateTime(t.HoraFin)),DescansoMinutos=t.DescansoMinutos,Tipo=t.Nombre,TipoTurnoId=t.Id};
 }
 public async Task<ResultadoTurnos> Pintar(PintarEntrada x)
 {
  var celdas=x.Celdas.DistinctBy(c=>(c.EmpleadoId,c.Dia)).ToList();ThTipoTurno? tipo=null;
  if(x.TipoId!=0)tipo=await db.Set<ThTipoTurno>().AsNoTracking().SingleOrDefaultAsync(t=>t.Id==x.TipoId&&t.Activo)??throw new ReglaThException("Ese tipo de turno ya no está disponible. Recarga la página.");
  return await Programar(celdas.Select(c=>new Programado(c.EmpleadoId,c.Dia,tipo==null?null:Nuevo(c.EmpleadoId,c.Dia,tipo))).ToList(),true);
 }
 public async Task<ResultadoTurnos> Patron(PatronEntrada x)
 {
  var personas=x.Empleados.Distinct().ToList();var largo=x.Hasta.DayNumber-x.Desde.DayNumber+1;
  if(personas.Count==0)throw new ReglaThException("Selecciona al menos un colaborador en el cuadro.");
  if(x.Ciclo.Count is 0 or >42||x.Ciclo.All(c=>c==0))throw new ReglaThException("Arma la secuencia con al menos un turno y hasta 42 días.");
  if(largo is <1 or >93||x.Escalonar is <0 or >41)throw new ReglaThException("Revisa las fechas: la secuencia admite hasta 93 días por aplicación.");
  if((long)personas.Count*largo>MaximoCeldas)throw new ReglaThException($"Son demasiados días a la vez. Reduce personas o fechas (máximo {MaximoCeldas} días-persona).");
  var tipos=await db.Set<ThTipoTurno>().AsNoTracking().Where(t=>t.Activo).ToDictionaryAsync(t=>t.Id);if(x.Ciclo.Any(c=>c!=0&&!tipos.ContainsKey(c)))throw new ReglaThException("La secuencia usa un tipo de turno que ya no está disponible.");
  var celdas=new List<Programado>();
  for(var p=0;p<personas.Count;p++)for(var d=0;d<largo;d++)
  {
   var id=x.Ciclo[(d+p*x.Escalonar)%x.Ciclo.Count];var dia=x.Desde.AddDays(d);
   if(id!=0)celdas.Add(new(personas[p],dia,Nuevo(personas[p],dia,tipos[id])));else if(x.Reemplazar)celdas.Add(new(personas[p],dia,null));
  }
  return await Programar(celdas,x.Reemplazar);
 }
 public async Task<ResultadoTurnos> Copiar(CopiaEntrada x)
 {
  var rango=RangoTurnos.Crear(x.Vista,x.Fecha);var salto=rango.Vista=="mes"?28:rango.Vista=="quincena"?14:7;var personas=x.Empleados.Distinct().ToList();
  if(personas.Count==0)throw new ReglaThException("No hay colaboradores en el cuadro para copiar.");
  // Los días del mes que pasan de 28 repiten la misma semana de origen: se conserva siempre el día de la semana.
  var desde=RelojTh.Inicio(rango.Desde.AddDays(-salto));var hasta=RelojTh.Inicio(rango.Desde);
  var origen=(await db.ThTurnos.AsNoTracking().Where(t=>!t.Anulado&&t.Inicio>=desde&&t.Inicio<hasta&&personas.Contains(t.EmpleadoId)).ToListAsync()).ToLookup(t=>(t.EmpleadoId,CalculoHorasTurno.Dia(t)));
  var celdas=new List<Programado>();
  foreach(var persona in personas)foreach(var dia in rango.Fechas)
  {
   var vueltas=((dia.DayNumber-rango.Desde.DayNumber)/salto+1)*salto;
   foreach(var t in origen[(persona,dia.AddDays(-vueltas))])celdas.Add(new(persona,dia,new(){EmpleadoId=persona,Inicio=t.Inicio.AddDays(vueltas),Fin=t.Fin.AddDays(vueltas),DescansoMinutos=t.DescansoMinutos,Tipo=t.Tipo,TipoTurnoId=t.TipoTurnoId}));
  }
  if(celdas.Count==0)throw new ReglaThException($"No hay turnos en los {salto} días anteriores para copiar.");
  return await Programar(celdas,false);
 }
 /// <summary>Un mes completo leído de Excel. Un turno nulo deja el día libre; «alGuardar» corre en la misma transacción.</summary>
 public Task<ResultadoTurnos> Cargar(IEnumerable<(int EmpleadoId,DateOnly Dia,ThTurno? Turno)> dias,bool reemplazar,Func<Task> alGuardar)=>Programar(dias.Select(d=>new Programado(d.EmpleadoId,d.Dia,d.Turno)).ToList(),reemplazar,10000,alGuardar);
 private async Task<ResultadoTurnos> Programar(List<Programado> celdas,bool reemplazar,int maximo=MaximoCeldas,Func<Task>? alGuardar=null)
 {
  if(celdas.Count==0)throw new ReglaThException("Selecciona al menos un día del cuadro.");if(celdas.Count>maximo)throw new ReglaThException($"Son demasiados días a la vez (máximo {maximo}).");
  if(celdas.Any(c=>c.Dia.Year is <2000 or >2099))throw new ReglaThException("Selecciona fechas válidas.");
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var ids=celdas.Select(c=>c.EmpleadoId).Distinct().ToList();var activos=await db.ThEmpleados.AsNoTracking().Where(e=>ids.Contains(e.Id)&&e.Activo).ToDictionaryAsync(e=>e.Id,e=>e.NombreCompleto);
  if(activos.Count!=ids.Count)throw new ReglaThException("Hay colaboradores inactivos o inexistentes en la selección. Recarga la página.");
  var primero=celdas.Min(c=>c.Dia);var ultimo=celdas.Max(c=>c.Dia);var desde=RelojTh.Inicio(primero.AddDays(-2));var hasta=RelojTh.Inicio(ultimo.AddDays(3));var limite=ultimo.AddDays(3);
  var vigentes=(await db.ThTurnos.Where(t=>ids.Contains(t.EmpleadoId)&&!t.Anulado&&t.Inicio<hasta&&t.Fin>desde).ToListAsync()).GroupBy(t=>t.EmpleadoId).ToDictionary(g=>g.Key,g=>g.ToList());
  var ausencias=(await db.ThAusencias.AsNoTracking().Where(a=>ids.Contains(a.EmpleadoId)&&a.Estado==EstadoNovedad.Aprobada&&a.Inicio<hasta&&a.Fin>desde).ToListAsync()).ToLookup(a=>a.EmpleadoId);
  var vacaciones=(await db.ThVacaciones.AsNoTracking().Where(v=>ids.Contains(v.EmpleadoId)&&v.Estado==EstadoNovedad.Aprobada&&v.Inicio<=limite&&v.Fin>=primero).ToListAsync()).ToLookup(v=>v.EmpleadoId);
  var ocupados=vigentes.Values.SelectMany(l=>l).Select(t=>(t.EmpleadoId,CalculoHorasTurno.Dia(t))).ToHashSet();
  int creados=0,quitados=0;var omitidos=new List<string>();var previos=new Dictionary<(int,DateOnly),List<ThTurno>>();
  // Primero se retira lo que se va a reemplazar, para que el orden de los días no genere cruces falsos.
  foreach(var c in celdas)
  {
   if(!vigentes.TryGetValue(c.EmpleadoId,out var lista))vigentes[c.EmpleadoId]=lista=[];
   if(!reemplazar)continue;
   var suyos=lista.Where(t=>CalculoHorasTurno.Dia(t)==c.Dia).ToList();
   if(c.Turno!=null&&suyos.Count==1&&suyos[0].Inicio==c.Turno.Inicio&&suyos[0].Fin==c.Turno.Fin&&suyos[0].Tipo==c.Turno.Tipo&&suyos[0].TipoTurnoId==c.Turno.TipoTurnoId&&suyos[0].DescansoMinutos==c.Turno.DescansoMinutos)continue;
   if(suyos.Count>0){previos[(c.EmpleadoId,c.Dia)]=suyos;foreach(var t in suyos)lista.Remove(t);}
  }
  foreach(var c in celdas.OrderBy(c=>c.EmpleadoId).ThenBy(c=>c.Dia).ThenBy(c=>c.Turno?.Inicio))
  {
   var lista=vigentes[c.EmpleadoId];previos.TryGetValue((c.EmpleadoId,c.Dia),out var anteriores);
   if(c.Turno is not{ } n){if(anteriores!=null){foreach(var t in anteriores)t.Anulado=true;quitados+=anteriores.Count;}continue;}
   if(lista.Any(t=>t.Inicio==n.Inicio&&t.Fin==n.Fin&&t.Tipo==n.Tipo))continue;
   string? motivo=null;var finDia=DateOnly.FromDateTime(n.Fin.AddTicks(-1).DateTime);
   if(!reemplazar&&ocupados.Contains((c.EmpleadoId,c.Dia)))motivo="ya tiene turno";
   else if(lista.Any(t=>t.Inicio<n.Fin&&t.Fin>n.Inicio))motivo="se cruza con otro turno";
   else if(vacaciones[c.EmpleadoId].Any(v=>v.Inicio<=finDia&&v.Fin>=c.Dia))motivo="está en vacaciones";
   else if(ausencias[c.EmpleadoId].Any(a=>a.Inicio<n.Fin&&a.Fin>n.Inicio))motivo="tiene una ausencia aprobada";
   if(motivo!=null){omitidos.Add($"{activos[c.EmpleadoId]}, {c.Dia:dd/MM}: {motivo}");if(anteriores!=null)lista.AddRange(anteriores);continue;}
   if(anteriores!=null){foreach(var t in anteriores)t.Anulado=true;quitados+=anteriores.Count;}
   lista.Add(n);db.ThTurnos.Add(n);creados++;
  }
  if(creados>0&&!await nav.PuedeAsync("th.turnos",AccionPermiso.Crear)||quitados>0&&!await nav.PuedeAsync("th.turnos",AccionPermiso.Anular))throw new ReglaThException("Tu perfil no puede hacer ese cambio en el cuadro.");
  // Un turno restaurado por un conflicto pudo quedar cruzado con uno recién creado: se descarta todo el lote.
  foreach(var lista in vigentes.Values){var orden=lista.Where(t=>!t.Anulado).OrderBy(t=>t.Inicio).ToList();for(var i=1;i<orden.Count;i++)if(orden[i].Inicio<orden[i-1].Fin)throw new ReglaThException($"El cambio deja turnos cruzados para {activos[orden[i].EmpleadoId]} el {CalculoHorasTurno.Dia(orden[i]):dd/MM}. No se guardó nada.");}
  await db.SaveChangesAsync();if(alGuardar!=null)await alGuardar();await tx.CommitAsync();return new(creados,quitados,omitidos);
 }

 // ---- Tipos y reglas ----
 public async Task<string> GuardarTipo(ThTipoTurno x,string? version,bool actualizar=false)
 {
  x.Codigo=x.Codigo.Trim().ToUpperInvariant();x.Nombre=x.Nombre.Trim();
  if(x.Horas<=0||x.Nombre.Length==0)throw new ReglaThException("Revisa el horario: el descanso debe ser menor que la duración del turno.");
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var grupo=await db.Set<ThGrupoTurno>().SingleOrDefaultAsync(g=>g.Id==x.GrupoId)??throw new ReglaThException("Selecciona el grupo al que pertenece el turno.");
  if(await db.Set<ThTipoTurno>().AnyAsync(t=>t.Id!=x.Id&&t.GrupoId==grupo.Id&&t.Nombre==x.Nombre))throw new ReglaThException($"{grupo.Nombre} ya tiene un turno llamado «{x.Nombre}».");
  // La sigla es lo único que se ve en cada casilla y en los reportes: no se repite entre grupos.
  if(await db.Set<ThTipoTurno>().Include(t=>t.Grupo).FirstOrDefaultAsync(t=>t.Id!=x.Id&&t.Codigo==x.Codigo) is{ } ocupada)throw new ReglaThException($"La sigla {x.Codigo} ya la usa «{ocupada.Nombre}» de {ocupada.Grupo?.Nombre??"otro grupo"}. Escribe otra, de hasta 4 letras o números.");
  var t=x.Id==0?new ThTipoTurno():await db.Set<ThTipoTurno>().SingleOrDefaultAsync(t=>t.Id==x.Id)??throw new ReglaThException("Tipo de turno no encontrado.");
  // Dos turnos con el mismo horario y descanso son el mismo: la paleta queda solo con los necesarios.
  if(x.Activo&&(x.Id==0||!t.Activo||t.HoraInicio!=x.HoraInicio||t.HoraFin!=x.HoraFin||t.DescansoMinutos!=x.DescansoMinutos)&&await db.Set<ThTipoTurno>().FirstOrDefaultAsync(o=>o.Id!=x.Id&&o.Activo&&o.HoraInicio==x.HoraInicio&&o.HoraFin==x.HoraFin&&o.DescansoMinutos==x.DescansoMinutos) is{ } igual)throw new ReglaThException($"«{igual.Nombre}» ({igual.Codigo}) ya tiene ese horario y descanso. Úsalo en lugar de crear otro igual.");
  if(x.Id==0)db.Add(t);else{th.Version(t,version);if(t.Nombre!=x.Nombre)foreach(var turno in await db.ThTurnos.Where(r=>r.TipoTurnoId==t.Id).ToListAsync())turno.Tipo=x.Nombre;}
  t.GrupoId=grupo.Id;t.Codigo=x.Codigo;t.Nombre=x.Nombre;t.HoraInicio=x.HoraInicio;t.HoraFin=x.HoraFin;t.DescansoMinutos=x.DescansoMinutos;t.Color=x.Color.ToLowerInvariant();t.Orden=x.Orden;t.Activo=x.Activo;
  await db.SaveChangesAsync();
  var texto="Turno guardado.";
  if(x.Id!=0&&actualizar)
  {
   var (cambiados,omitidos)=await ActualizarProgramados(t);await db.SaveChangesAsync();
   texto+=cambiados switch{0=>" Ningún turno programado cambió de horario.",1=>" Se actualizó 1 turno programado.",_=>$" Se actualizaron {cambiados} turnos programados."};
   if(omitidos.Count>0)texto+=$" {(omitidos.Count==1?"Conserva su horario 1":$"Conservan su horario {omitidos.Count}")}: {string.Join("; ",omitidos.Take(6))}{(omitidos.Count>6?"…":".")}";
  }
  else if(x.Id!=0)texto+=" Los turnos ya programados conservan su horario.";
  await tx.CommitAsync();return texto;
 }
 /// <summary>Turnos sin empezar de cada tipo y cuántos tienen un horario distinto al del tipo.</summary>
 public async Task<Dictionary<int,(int Total,int Distintos)>> PorEmpezar(IEnumerable<ThTipoTurno> tipos)
 {
  var ahora=RelojTh.Ahora;var turnos=(await db.ThTurnos.AsNoTracking().Where(t=>!t.Anulado&&t.Inicio>ahora).ToListAsync()).ToLookup(t=>t.TipoTurnoId);
  return tipos.ToDictionary(t=>t.Id,t=>(turnos[t.Id].Count(),turnos[t.Id].Count(p=>!MismoHorario(p,Nuevo(p.EmpleadoId,CalculoHorasTurno.Dia(p),t)))));
 }
 private static bool MismoHorario(ThTurno a,ThTurno b)=>a.Inicio==b.Inicio&&a.Fin==b.Fin&&a.DescansoMinutos==b.DescansoMinutos;
 /// <summary>Lleva al horario del tipo sus turnos sin empezar. El que choque con otro turno o con una ausencia conserva el suyo.</summary>
 private async Task<(int Cambiados,List<string> Omitidos)> ActualizarProgramados(ThTipoTurno tipo)
 {
  var ahora=RelojTh.Ahora;var omitidos=new List<(ThTurno Turno,string Motivo)>();
  var cambios=(await db.ThTurnos.Where(t=>t.TipoTurnoId==tipo.Id&&!t.Anulado&&t.Inicio>ahora).ToListAsync()).Select(t=>(Turno:t,Nuevo:Nuevo(t.EmpleadoId,CalculoHorasTurno.Dia(t),tipo))).Where(c=>!MismoHorario(c.Turno,c.Nuevo)).ToDictionary(c=>c.Turno,c=>c.Nuevo);
  if(cambios.Count==0)return(0,[]);
  var ids=cambios.Keys.Select(t=>t.EmpleadoId).Distinct().ToList();var desde=cambios.Keys.Min(t=>t.Inicio).AddDays(-2);var hasta=cambios.Keys.Max(t=>t.Inicio).AddDays(3);var primero=DateOnly.FromDateTime(desde.DateTime);var ultimo=DateOnly.FromDateTime(hasta.DateTime);
  var personas=(await db.ThTurnos.Where(t=>ids.Contains(t.EmpleadoId)&&!t.Anulado&&t.Inicio<hasta&&t.Fin>desde).ToListAsync()).GroupBy(t=>t.EmpleadoId).ToList();
  var ausencias=(await db.ThAusencias.AsNoTracking().Where(a=>ids.Contains(a.EmpleadoId)&&a.Estado==EstadoNovedad.Aprobada&&a.Inicio<hasta&&a.Fin>desde).ToListAsync()).ToLookup(a=>a.EmpleadoId);
  var vacaciones=(await db.ThVacaciones.AsNoTracking().Where(v=>ids.Contains(v.EmpleadoId)&&v.Estado==EstadoNovedad.Aprobada&&v.Inicio<=ultimo&&v.Fin>=primero).ToListAsync()).ToLookup(v=>v.EmpleadoId);
  void Omitir(ThTurno t,string motivo){cambios.Remove(t);omitidos.Add((t,motivo));}
  foreach(var(t,n)in cambios.ToList())
  {
   var dia=CalculoHorasTurno.Dia(n);var finDia=DateOnly.FromDateTime(n.Fin.AddTicks(-1).DateTime);
   if(n.Inicio<=ahora)Omitir(t,"la nueva hora de inicio ya pasó");
   else if(vacaciones[t.EmpleadoId].Any(v=>v.Inicio<=finDia&&v.Fin>=dia))Omitir(t,"está en vacaciones");
   else if(ausencias[t.EmpleadoId].Any(a=>a.Inicio<n.Fin&&a.Fin>n.Inicio))Omitir(t,"tiene una ausencia aprobada");
  }
  // Un turno que conserva su horario puede chocar con el nuevo de otro: se repite hasta que no quede ningún cruce.
  foreach(var suyos in personas)
  {
   ThTurno Queda(ThTurno t)=>cambios.GetValueOrDefault(t,t);
   while(suyos.Where(cambios.ContainsKey).OrderByDescending(t=>t.Inicio).FirstOrDefault(t=>suyos.Any(o=>o!=t&&Queda(o).Inicio<cambios[t].Fin&&Queda(o).Fin>cambios[t].Inicio)) is{ } choque)Omitir(choque,"se cruza con otro turno");
  }
  foreach(var(t,n)in cambios){t.Inicio=n.Inicio;t.Fin=n.Fin;t.DescansoMinutos=n.DescansoMinutos;}
  var conOmision=omitidos.Select(o=>o.Turno.EmpleadoId).Distinct().ToList();var nombres=conOmision.Count==0?[]:await db.ThEmpleados.AsNoTracking().Where(e=>conOmision.Contains(e.Id)).ToDictionaryAsync(e=>e.Id,e=>e.NombreCompleto);
  return(cambios.Count,omitidos.OrderBy(o=>o.Turno.Inicio).Select(o=>$"{nombres.GetValueOrDefault(o.Turno.EmpleadoId,"Colaborador")}, {CalculoHorasTurno.Dia(o.Turno):dd/MM}: {o.Motivo}").ToList());
 }
 /// <summary>Solo se elimina lo que nadie tiene programado; lo usado se oculta para no perder su color ni su sigla.</summary>
 public async Task EliminarTipo(int id,string? version)
 {
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var t=await db.Set<ThTipoTurno>().SingleOrDefaultAsync(t=>t.Id==id)??throw new ReglaThException("Tipo de turno no encontrado.");th.Version(t,version);
  var usos=await db.ThTurnos.CountAsync(r=>r.TipoTurnoId==t.Id&&!r.Anulado);
  if(usos>0)throw new ReglaThException($"«{t.Nombre}» está en {usos} {(usos==1?"turno programado":"turnos programados")}. Para dejar de usarlo, desmarca «Mostrar este turno en el cuadro».");
  db.Remove(t);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 /// <param name="servicios">Centros de costo que usan el grupo. Nulo: no se cambian.</param>
 public async Task<string> GuardarGrupo(int id,string? nombre,string? version,List<int>? servicios=null)
 {
  nombre=string.Join(' ',(nombre??"").Split(' ',StringSplitOptions.RemoveEmptyEntries));if(nombre.Length is 0 or >40)throw new ReglaThException("Escribe un nombre de hasta 40 caracteres para el grupo.");
  servicios=servicios?.Distinct().ToList();if(servicios?.Count>0&&await nomina.Catalogos.CountAsync(c=>c.Tipo=="centros-costo"&&servicios.Contains(c.Id))!=servicios.Count)throw new ReglaThException("Uno de los servicios ya no existe en Nómina. Recarga la página.");
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);var grupos=db.Set<ThGrupoTurno>();ThGrupoTurno? grupo;
  if(await grupos.AnyAsync(g=>g.Id!=id&&g.Nombre==nombre))throw new ReglaThException($"Ya existe el grupo «{nombre}».");
  if(id==0)db.Add(grupo=new ThGrupoTurno{Nombre=nombre,Orden=(await grupos.MaxAsync(g=>(int?)g.Orden)??0)+10});
  else{grupo=await grupos.SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Grupo no encontrado.");th.Version(grupo,version);grupo.Nombre=nombre;}
  await db.SaveChangesAsync();
  if(servicios!=null)
  {
   // Cada servicio usa un solo grupo: marcarlo aquí lo trae del que tenía.
   var actuales=await db.Set<ThServicioTurno>().Where(s=>s.GrupoId==grupo.Id||servicios.Contains(s.CentroCostoId)).ToListAsync();
   foreach(var s in actuales)if(servicios.Contains(s.CentroCostoId))s.GrupoId=grupo.Id;else db.Remove(s);
   foreach(var nuevo in servicios.Except(actuales.Select(s=>s.CentroCostoId)))db.Add(new ThServicioTurno{CentroCostoId=nuevo,GrupoId=grupo.Id});
   await db.SaveChangesAsync();
  }
  await tx.CommitAsync();return id==0?"Grupo creado. Ya puedes agregarle turnos.":"Grupo guardado.";
 }
 public async Task EliminarGrupo(int id,string? version)
 {
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var g=await db.Set<ThGrupoTurno>().SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Grupo no encontrado.");th.Version(g,version);
  if(await db.Set<ThTipoTurno>().AnyAsync(t=>t.GrupoId==id))throw new ReglaThException($"«{g.Nombre}» todavía tiene turnos. Pásalos a otro grupo o elimínalos primero.");
  db.RemoveRange(await db.Set<ThServicioTurno>().Where(s=>s.GrupoId==id).ToListAsync());await db.SaveChangesAsync();
  db.Remove(g);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task GuardarRegla(ThReglaTurno x,string? version)
 {
  if(x.NocheInicio==x.NocheFin)throw new ReglaThException("La jornada nocturna necesita una hora inicial y una final distintas.");
  var r=await db.Set<ThReglaTurno>().OrderBy(r=>r.Id).FirstOrDefaultAsync()??throw new ReglaThException("Faltan las reglas iniciales del cuadro.");th.Version(r,version);
  r.HorasSemana=x.HorasSemana;r.HorasDia=x.HorasDia;r.NocheInicio=x.NocheInicio;r.NocheFin=x.NocheFin;r.DescansoEntreTurnos=x.DescansoEntreTurnos;await db.SaveChangesAsync();
 }

 // ---- Horas y Nómina ----
 private record TarifaHora(string Codigo,DateOnly Desde,DateOnly Hasta,decimal Factor);
 public async Task<HorasVista> Horas(RangoTurnos rango,string? area=null,int? cargoId=null,string? q=null,int? empleadoId=null,bool conSalario=false)
 {
  var cuadro=await Cuadro(rango,area,cargoId,q,empleadoId);var conValores=conSalario||await nav.PuedeAsync("th.salarios");
  DataSet ds;try{ds=await sql.Ejecutar("usp_Nm_ConsultarHorasTurnos",NominaSp.P("@Desde",SqlDbType.Date,rango.Desde.ToDateTime(default)),NominaSp.P("@Hasta",SqlDbType.Date,rango.Hasta.ToDateTime(default)),NominaSp.P("@ConSalario",SqlDbType.Bit,conValores));}catch(ReglaNominaException ex){throw new ReglaThException(ex.Message);}
  static DateOnly F(object v)=>DateOnly.FromDateTime((DateTime)v);
  var contratos=ds.Tables[0].Rows.Cast<DataRow>().ToLookup(r=>(int)r["EmpleadoId"],r=>new ContratoHoras{ContratoId=(int)r["ContratoId"],Salario=(decimal)r["Salario"],HorasMes=(decimal)r["HorasMes"],TipoSalario=(string)r["TipoSalario"],EmpresaId=(int)r["EmpresaId"],GrupoId=(int)r["GrupoId"],Periodicidad=(string)r["Periodicidad"]});
  var reglas=ds.Tables[1].Rows.Cast<DataRow>().Select(r=>new TarifaHora((string)r["Codigo"],F(r["Desde"]),F(r["Hasta"]),(decimal)r["Factor"])).ToList();
  var v=new HorasVista{Cuadro=cuadro,ConValores=conValores,Periodos=ds.Tables[2].Rows.Cast<DataRow>().Select(r=>new PeriodoHoras{Id=(int)r["Id"],Codigo=(string)r["Codigo"],Nombre=(string)r["Nombre"],Estado=(string)r["Estado"]}).ToList(),
   SinReglas=HorasClasificadas.Conceptos.Skip(1).Any(c=>!reglas.Any(r=>r.Codigo==c.Codigo&&r.Desde<=rango.Desde&&r.Hasta>=rango.Desde))};
  var enviado=ds.Tables[3].Rows.Cast<DataRow>().ToLookup(r=>(int)r["EmpleadoId"],r=>((string)r["Codigo"],(decimal)r["Cantidad"]));
  v.EnNomina=ds.Tables[3].Rows.Cast<DataRow>().GroupBy(r=>((int)r["EmpleadoId"],(string)r["Codigo"])).ToDictionary(g=>g.Key,g=>g.Sum(r=>(decimal)r["Cantidad"]));
  var decisiones=ds.Tables[4].Rows.Cast<DataRow>().ToLookup(r=>(int)r["EmpleadoId"]);
  foreach(var f in cuadro.Filas)
  {
   var previo=enviado[f.Empleado.Id].ToList();if(f.Horas.Total==0&&previo.Count==0&&empleadoId==null)continue;
   var suyos=contratos[f.Empleado.Id].ToList();var l=new LiquidacionHoras{Fila=f,Contrato=suyos.Count==1?suyos[0]:null};
   l.Motivo=suyos.Count==0?"Sin contrato activo en Nómina":suyos.Count>1?"Tiene varios contratos activos":suyos[0].TipoSalario=="Integral"?"Salario integral: ya incluye recargos y extras":null;
   if(decisiones[f.Empleado.Id].FirstOrDefault() is{ } d0){l.DecisionId=(int)d0["Id"];l.DecisionVersion=(byte[])d0["Version"];l.Revertida=(string)d0["Decision"]=="Revertida";if(!l.Revertida){l.Decision=(string)d0["Decision"];l.Decididas=[(decimal)d0["ExtraDia"],(decimal)d0["ExtraNoche"],(decimal)d0["FestivaDia"],(decimal)d0["FestivaNoche"]];}}
   if(conValores&&l.Contrato is{HorasMes:>0} c&&l.Enviable)
   {
    for(var i=1;i<8;i++)
    {
     // Se agrupa por factor: un rango puede cruzar un cambio legal de recargo.
     decimal suma=0;var falta=false;
     foreach(var g in f.Dias.Where(d=>d.Key>=rango.Desde&&d.Key<=rango.Hasta&&d.Value.Minutos[i]>0).GroupBy(d=>reglas.FirstOrDefault(r=>r.Codigo==HorasClasificadas.Conceptos[i].Codigo&&r.Desde<=d.Key&&r.Hasta>=d.Key)?.Factor)){if(g.Key==null)falta=true;else suma+=Math.Round(c.Salario*Math.Round(g.Sum(d=>d.Value.Minutos[i])/60m,2)*g.Key.Value/c.HorasMes,0,MidpointRounding.AwayFromZero);}
     l.Valores[i]=falta?null:suma;
    }
   }
   l.Estado=previo.Count==0?"":Enumerable.Range(1,7).All(i=>previo.Where(p=>p.Item1==HorasClasificadas.Conceptos[i].Codigo).Sum(p=>p.Item2)==l.ANomina(i))?"Al día":"Cambió";
   v.Filas.Add(l);
  }
  v.PuedeEnviar=await nav.PuedeAsync("nom.novedades",AccionPermiso.Crear);v.Huella=Huella(v.Filas);return v;
 }
 private static string Huella(IEnumerable<LiquidacionHoras> filas)=>RelojTh.Hash(string.Join("|",filas.OrderBy(f=>f.Fila.Empleado.Id).Select(f=>f.Fila.Empleado.Id+":"+string.Join(",",f.Fila.Horas.Minutos)+":"+f.Decision)));
 public async Task<string> Enviar(int periodoId,DateOnly desde,string vista,string huella,IReadOnlyCollection<int> empleados,string? area,int? cargoId,string? q)
 {
  if(!await nav.PuedeAsync("nom.novedades",AccionPermiso.Crear))throw new ReglaThException("Tu perfil no puede registrar novedades de Nómina.");
  var v=await Horas(RangoTurnos.Crear(vista,desde),area,cargoId,q);if(v.Huella!=huella)throw new ReglaThException("El cuadro cambió desde que abriste esta página. Revisa las horas y vuelve a enviarlas.");
  if(v.Periodos.All(p=>p.Id!=periodoId))throw new ReglaThException("El periodo de nómina no coincide con las fechas consultadas.");
  var elegidos=v.Filas.Where(f=>empleados.Contains(f.Fila.Empleado.Id)&&f.Enviable).ToList();if(elegidos.Count==0)throw new ReglaThException("Selecciona al menos un colaborador.");
  var filas=elegidos.SelectMany(f=>Enumerable.Range(1,7).Select(i=>new{EmpleadoId=f.Fila.Empleado.Id,HorasClasificadas.Conceptos[i].Codigo,Cantidad=f.Fila.Horas.Horas(i)}));
  try{var r=(await sql.Ejecutar("usp_Nm_AplicarHorasTurnos",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@Filas",SqlDbType.NVarChar,JsonSerializer.Serialize(filas),-1))).Tables[0].Rows[0];return $"Horas enviadas a Nómina: {r["Colaboradores"]} colaboradores y {r["Novedades"]} novedades."+((int)r["SinDecidir"] is var n&&n>0?$" Las horas extras de {n} {(n==1?"persona esperan":"personas esperan")} tu decisión en Nómina, Pago de horas extras.":"");}
  catch(ReglaNominaException ex){throw new ReglaThException(ex.Message);}
 }

 /// <summary>Horas por pasar a la nómina de un periodo, sin las personas que no pueden recibirlas. Nulo si el perfil no consulta turnos o las fechas no son una quincena o un mes.</summary>
 public async Task<Sigav.Areas.Nomina.Models.HorasPendientes?> ParaNomina(DateOnly desde,DateOnly hasta,int? empleadoId=null)
 {
  var rango=new[]{"quincena","mes"}.Select(v=>RangoTurnos.Crear(v,desde)).FirstOrDefault(r=>r.Desde==desde&&r.Hasta==hasta);if(rango==null)return null;
  HorasVista v;try{v=await Horas(rango,empleadoId:empleadoId);}catch(ReglaThException){return null;}
  var filas=v.Filas.Where(f=>f.Enviable&&f.Estado!="Al día"&&(f.Estado!=""||Enumerable.Range(1,7).Any(i=>f.ANomina(i)>0))).ToList();
  return new(Huella(filas),filas.Count,filas.Sum(f=>Enumerable.Range(1,7).Sum(f.ANomina)),filas.SelectMany(f=>Enumerable.Range(1,7).Select(i=>new Sigav.Areas.Nomina.Models.HoraPendiente(desde.ToString("yyyy-MM-dd"),f.Fila.Empleado.Id,HorasClasificadas.Conceptos[i].Codigo,f.ANomina(i)))).ToList(),v.Filas.Count(f=>f.PorDecidir));
 }

 /// <summary>Todas las horas extras y recargos de una persona en el cuadro, sin importar si ya se decidió su pago. Nulo si el perfil no consulta turnos.</summary>
 public async Task<List<Sigav.Areas.Nomina.Models.HoraPendiente>?> ParaSimular(DateOnly desde,DateOnly hasta,int empleadoId)
 {
  var rango=new[]{"quincena","mes"}.Select(v=>RangoTurnos.Crear(v,desde)).FirstOrDefault(r=>r.Desde==desde&&r.Hasta==hasta);if(rango==null)return [];
  HorasVista v;try{v=await Horas(rango,empleadoId:empleadoId);}catch(ReglaThException){return null;}
  return v.Filas.Where(f=>f.Enviable&&f.Fila.Horas.Total>0).SelectMany(f=>Enumerable.Range(1,7).Select(i=>new Sigav.Areas.Nomina.Models.HoraPendiente(desde.ToString("yyyy-MM-dd"),f.Fila.Empleado.Id,HorasClasificadas.Conceptos[i].Codigo,f.Fila.Horas.Horas(i)))).ToList();
 }

 // ---- Pago de horas extras ----
 /// <summary>Personas con horas extras en las fechas de un periodo. Nulo si el periodo no es una quincena ni un mes completo.</summary>
 public async Task<HorasVista?> Extras(Sigav.Areas.Nomina.Models.NmPeriodo p)
 {
  var rango=new[]{"quincena","mes"}.Select(v=>RangoTurnos.Crear(v,p.Inicio)).FirstOrDefault(r=>r.Desde==p.Inicio&&r.Hasta==p.Fin);if(rango==null)return null;
  var v=await Horas(rango,conSalario:true);
  // Quien pertenece a otro periodo de las mismas fechas se decide allá; quien no tiene contrato se muestra con su motivo.
  v.Filas=v.Filas.Where(f=>(f.Fila.Horas.Extras>0||f.DecisionId>0)&&(f.Contrato is not{ } c||c.EmpresaId==p.EmpresaId&&c.GrupoId==(p.GrupoId??0)&&c.Periodicidad==p.Periodicidad)).ToList();
  v.Huella=Huella(v.Filas);return v;
 }
 public async Task<string> DecidirExtras(Sigav.Areas.Nomina.Models.NmPeriodo p,string decision,IReadOnlyCollection<int> empleados,string? huella)
 {
  var v=await Extras(p)??throw new ReglaThException("Este periodo no coincide con una quincena ni con un mes completo.");
  if(v.Huella!=huella)throw new ReglaThException("Las horas cambiaron desde que abriste la página. Revísalas y vuelve a decidir.");
  var elegidos=v.Filas.Where(f=>f.Enviable&&(f.Fila.Horas.Extras>0||decision=="Revertida")&&empleados.Contains(f.Fila.Empleado.Id)).ToList();if(elegidos.Count==0)throw new ReglaThException("Selecciona al menos un colaborador.");
  var filas=elegidos.SelectMany(f=>Enumerable.Range(1,7).Select(i=>new{EmpleadoId=f.Fila.Empleado.Id,HorasClasificadas.Conceptos[i].Codigo,Cantidad=f.Fila.Horas.Horas(i)}));
  try
  {
   var r=(await sql.Ejecutar("usp_Nm_DecidirHorasExtras",NominaSp.P("@PeriodoId",SqlDbType.Int,p.Id),NominaSp.P("@Decision",SqlDbType.NVarChar,decision,20),NominaSp.P("@Filas",SqlDbType.NVarChar,JsonSerializer.Serialize(filas),-1))).Tables.Cast<DataTable>().Last().Rows[0];
   // El pago solo cambia al sumarlas o al retirar horas que ya estaban en la nómina.
   var sumadas=elegidos.Any(f=>Enumerable.Range(4,4).Any(i=>v.EnNomina.TryGetValue((f.Fila.Empleado.Id,HorasClasificadas.Conceptos[i].Codigo),out var n)&&n>0));
   var quien=elegidos.Count==1?elegidos[0].Fila.Empleado.NombreCompleto:$"{elegidos.Count} colaboradores";
   return (decision=="Revertida"?$"Se revirtió la decisión de {quien}: sus horas extras vuelven a estar por decidir.":decision=="Pago"?$"Las horas extras de {quien} se pagan en {p.Codigo}.":$"Las horas extras de {quien} se compensan con tiempo libre: no se pagan ni cuentan en la nómina.")+((string)r["Estado"]=="Abierto"||decision!="Pago"&&!sumadas?"":decision=="Pago"?$" {p.Codigo} ya no tiene la captura abierta: recalcúlalo para que lleguen al pago.":$" Ya estaban sumadas en {p.Codigo}: recalcúlalo para retirarlas.");
  }
  catch(ReglaNominaException ex){throw new ReglaThException(ex.Message);}
 }

 // ---- Reportes ----
 private static string N(decimal v)=>v==0?"":v.ToString("0.##",CultureInfo.InvariantCulture);
 public async Task<ReporteInstitucional> ReporteCuadro(CuadroVista m)
 {
  var c=CultureInfo.GetCultureInfo("es-CO");var r=await th.Reporte("Cuadro de turnos",$"{m.Rango.Texto}{(m.Area==null?"":" · "+m.Area)}. Hora de Colombia.");
  r.Columnas=["Colaborador","Identificación","Servicio",..m.Rango.Fechas.Select(d=>c.DateTimeFormat.GetShortestDayName(d.DayOfWeek)[..1].ToUpper(c)+" "+d.Day),"Horas","Noct.","Dom./fest.","Extra"];
  r.Filas=m.Filas.Select(f=>new List<string>([f.Empleado.NombreCompleto,f.Empleado.NumeroIdentificacion,f.Area,..m.Rango.Fechas.Select(d=>f.Turnos[d].Any()?string.Join("/",f.Turnos[d].Select(t=>m.Tipo(t).Codigo)):f.Novedades.GetValueOrDefault(d)?.Sigla??""),N(f.Horas.Total),N(f.Horas.Nocturnas),N(f.Horas.Festivas),N(f.Horas.Extras)])).ToList();
  r.Nota="Convenciones: "+string.Join(" · ",ThGrupoTurno.Dividir(m.Grupos,m.Tipos.Where(t=>t.Activo&&(m.GrupoServicio==null||t.GrupoId==m.GrupoServicio)||m.Filas.Any(f=>f.Turnos.SelectMany(g=>g).Any(x=>m.Tipo(x)==t)))).Where(g=>g.Tipos.Count>0).Select(g=>$"{g.Grupo.Nombre}: "+string.Join(", ",g.Tipos.Select(t=>$"{t.Codigo} = {t.Nombre} ({t.HoraInicio:HH\\:mm} a {t.HoraFin:HH\\:mm})"))))+" · V = vacaciones · AUS = ausencia aprobada.";return r;
 }
 public async Task<ReporteInstitucional> ReporteHoras(HorasVista v)
 {
  var r=await th.Reporte("Horas del cuadro de turnos",v.Cuadro.Rango.Texto+". Horas programadas, clasificadas por concepto de Nómina.");
  r.Columnas=["Colaborador","Identificación","Servicio","Total horas",..HorasClasificadas.Conceptos.Select(c=>c.Corto)];if(v.ConValores)r.Columnas.AddRange(["Valor hora","Valor estimado"]);r.Columnas.Add("Observación");
  r.Filas=v.Filas.Select(f=>{var x=new List<string>([f.Fila.Empleado.NombreCompleto,f.Fila.Empleado.NumeroIdentificacion,f.Fila.Area,N(f.Fila.Horas.Total),..Enumerable.Range(0,8).Select(i=>N(f.Fila.Horas.Horas(i)))]);if(v.ConValores)x.AddRange([f.Contrato==null?"":N(Math.Round(f.Contrato.ValorHora,2)),N(f.Total)]);x.Add(f.Motivo??"");return x;}).ToList();return r;
 }
}
