using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
// Programación de mantenimientos: responsables disponibles, planes preventivos y reparto de varios equipos en el calendario.
public partial class ActivoFijoService
{
 public const string PorAsignar="Por asignar";public const int MaximoMasivo=300;
 private static string Corto(string nombre)=>nombre.Length<=150?nombre:nombre[..150];
 /// <summary>Quien coordina puede asignar órdenes a otras cuentas o dejarlas por asignar.</summary>
 public Task<bool> CoordinaMantenimientos()=>contexto.EsSistemas?nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear):nav.PuedeAsync(contexto.Codigo+".mantenimientos",AccionPermiso.Aprobar);
 /// <summary>Cuentas y proveedores que el usuario actual puede elegir como responsables.</summary>
 public async Task<List<ResponsableMantenimientoAf>> ResponsablesProgramacion()
 {
  var coordina=await CoordinaMantenimientos();List<TecnicoEspecialidad> cuentas;
  if(contexto.EsSistemas)cuentas=(await TecnicosEspecialidad.Sistemas(db).AsNoTracking().OrderBy(e=>e.Nombres).ThenBy(e=>e.Apellidos).ToListAsync()).Select(e=>new TecnicoEspecialidad(e.UsuarioId!.Value,e.NombreCompleto)).ToList();
  else cuentas=await TecnicosEspecialidad.Consultar(db,contexto.Especialidad,UsuarioId);
  var lista=cuentas.Where(c=>coordina||c.UsuarioId==UsuarioId).Select(c=>new ResponsableMantenimientoAf("u"+c.UsuarioId,Corto(c.Nombre),c.UsuarioId,null)).ToList();
  lista.AddRange((await db.AfProveedores.AsNoTracking().Where(p=>p.Activo).OrderBy(p=>p.Nombre).Select(p=>new{p.Id,p.Nombre}).ToListAsync()).Select(p=>new ResponsableMantenimientoAf("p"+p.Id,Corto(p.Nombre),null,p.Id)));
  return lista;
 }
 public async Task<ResponsableMantenimientoAf> ResolverResponsable(string? valor)
 {
  if(string.IsNullOrWhiteSpace(valor))return await CoordinaMantenimientos()?new("",PorAsignar,null,null):throw new ReglaThException("Selecciona quién atenderá la orden.");
  return (await ResponsablesProgramacion()).SingleOrDefault(r=>r.Valor==valor)??throw new ReglaThException("Selecciona un responsable activo y autorizado.");
 }
 public async Task EditarPlan(int id,string version,AfPlanMantenimiento x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var plan=await db.AfPlanes.SingleOrDefaultAsync(p=>p.Id==id)??throw new ReglaThException("Plan no encontrado.");Version(plan,version);await Equipo(plan.EquipoId);
  var nombre=x.Nombre?.Trim()??"";if(nombre.Length is 0 or >200||x.Actividades?.Length>2000)throw new ReglaThException("Completa el nombre del plan y respeta la longitud de las actividades.");
  if(x.FrecuenciaMeses is <1 or >60||x.ProximaFecha.Year is <1900 or >2100)throw new ReglaThException("La frecuencia debe estar entre 1 y 60 meses y la próxima fecha debe ser válida.");
  if(await db.AfPlanes.AnyAsync(p=>p.Id!=id&&p.EquipoId==plan.EquipoId&&p.Nombre==nombre))throw new ReglaThException("Ese plan ya existe para el equipo.");
  _=ListaComprobacion(x.Actividades);plan.Nombre=nombre;plan.FrecuenciaMeses=x.FrecuenciaMeses;plan.ProximaFecha=x.ProximaFecha;plan.Actividades=x.Actividades;await db.SaveChangesAsync();await tx.CommitAsync();
 }
 /// <summary>Crea la orden de un plan en la fecha elegida, aunque esté fuera del horizonte configurado.</summary>
 public async Task<int> OrdenDesdePlan(int planId,DateOnly fecha,string? responsable)
 {
  if(fecha<Hoy||fecha>Hoy.AddYears(2))throw new ReglaThException("Selecciona una fecha desde hoy y hasta dos años.");
  var r=await ResolverResponsable(responsable);
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var plan=await db.AfPlanes.SingleOrDefaultAsync(p=>p.Id==planId&&p.Activo)??throw new ReglaThException("El plan no existe o está inactivo.");
  if(await db.AfMantenimientos.AnyAsync(o=>o.PlanId==planId&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)))throw new ReglaThException("El plan ya tiene una orden pendiente.");
  if(await db.AfMantenimientos.AnyAsync(o=>o.PlanId==planId&&o.Programada==fecha&&o.Estado!=EstadoMantenimientoAf.Cancelado))throw new ReglaThException("El plan ya tuvo una orden en esa fecha. Elige otra.");
  var equipo=await Equipo(plan.EquipoId);var orden=OrdenPreventiva(equipo,fecha,r,plan.Nombre+". "+plan.Actividades,plan.Actividades,plan);
  await db.SaveChangesAsync();AnotarProgramacion(equipo,orden);await db.SaveChangesAsync();await tx.CommitAsync();return orden.Id;
 }
 private AfMantenimiento OrdenPreventiva(AfEquipo equipo,DateOnly fecha,ResponsableMantenimientoAf r,string descripcion,string? actividades,AfPlanMantenimiento? plan)
 {
  descripcion=descripcion.Trim();
  var orden=new AfMantenimiento{EquipoId=equipo.Id,Plan=plan,Tipo=TipoMantenimientoAf.Preventivo,Programada=fecha,Descripcion=descripcion[..Math.Min(2000,descripcion.Length)],Tecnico=r.Nombre,UsuarioTecnicoId=r.UsuarioId,ProveedorId=r.ProveedorId,RegistradoPorId=UsuarioId,Comprobaciones=ListaComprobacion(actividades)};
  db.AfMantenimientos.Add(orden);return orden;
 }
 private void AnotarProgramacion(AfEquipo equipo,AfMantenimiento orden)=>Movimiento(equipo,TipoMovimientoAf.Mantenimiento,$"Programación de MT-{orden.Id:D6} para {orden.Tecnico}",FotoEstado(equipo)).OrdenId=orden.Id;
 /// <summary>
 /// Reparte los equipos por ubicación desde la fecha inicial. Nunca usa domingos ni festivos, y descuenta del cupo diario las órdenes ya programadas.
 /// La vista previa y el guardado usan este mismo cálculo.
 /// </summary>
 public async Task<DistribucionMasivaAf> DistribuirMasivo(ProgramacionMasivaEntrada x)
 {
  Validar(x);var ids=x.EquipoIds.Distinct().ToList();
  if(ids.Count==0)throw new ReglaThException("Selecciona al menos un equipo.");
  if(ids.Count>MaximoMasivo)throw new ReglaThException($"Programa hasta {MaximoMasivo} equipos por vez.");
  var fecha=x.Fecha!.Value;if(fecha<Hoy||fecha>Hoy.AddYears(2))throw new ReglaThException("La fecha inicial debe estar entre hoy y los próximos dos años.");
  if(x.CrearPlan&&string.IsNullOrWhiteSpace(x.NombrePlan))throw new ReglaThException("Escribe el nombre del plan preventivo.");
  _=ListaComprobacion(x.Actividades);
  var responsables=new List<ResponsableMantenimientoAf>();foreach(var v in x.Responsables.Where(v=>!string.IsNullOrWhiteSpace(v)).Distinct())responsables.Add(await ResolverResponsable(v));
  if(responsables.Count==0)responsables.Add(await ResolverResponsable(null));
  var equipos=await Equipos().Where(e=>ids.Contains(e.Id)&&e.Activo&&e.Estado!=EstadoEquipo.Baja).ToListAsync();
  if(equipos.Count!=ids.Count)throw new ReglaThException("Uno de los equipos ya no está vigente. Recarga la lista y vuelve a seleccionar.");
  var ocupados=await db.AfMantenimientos.Where(o=>ids.Contains(o.EquipoId)&&o.Tipo==TipoMantenimientoAf.Preventivo&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).Select(o=>o.EquipoId).Distinct().ToListAsync();
  var ordenados=equipos.OrderBy(e=>e.Ubicacion.Descripcion,StringComparer.CurrentCultureIgnoreCase).ThenBy(e=>e.Nombre,StringComparer.CurrentCultureIgnoreCase).ThenBy(e=>e.Id).ToList();
  var r=new DistribucionMasivaAf{Omitidos=ordenados.Where(e=>ocupados.Contains(e.Id)).ToList()};
  var cupos=await db.AfMantenimientos.Where(o=>o.Programada>=fecha&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).GroupBy(o=>o.Programada).Select(g=>new{g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Key,g=>g.Total);
  foreach(var equipo in ordenados.Where(e=>!ocupados.Contains(e.Id)))
  {
   while(FestivosColombia.DomingoOFestivo(fecha)||fecha.DayOfWeek==DayOfWeek.Saturday&&!x.IncluirSabados||cupos.GetValueOrDefault(fecha)>=x.PorDia)fecha=fecha.AddDays(1);
   if(fecha.Year>2099)throw new ReglaThException("La programación supera el calendario disponible. Aumenta los equipos por día.");
   cupos[fecha]=cupos.GetValueOrDefault(fecha)+1;r.Filas.Add(new(equipo,fecha,responsables[r.Filas.Count%responsables.Count]));
  }
  return r;
 }
 public async Task<DistribucionMasivaAf> ProgramarMasivo(ProgramacionMasivaEntrada x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var r=await DistribuirMasivo(x);if(r.Filas.Count==0)throw new ReglaThException("Todos los equipos seleccionados ya tienen un preventivo pendiente.");
  var nombre=x.NombrePlan?.Trim()??"";Dictionary<int,AfPlanMantenimiento> planes=[];
  if(x.CrearPlan)
  {
   var ids=r.Filas.Select(f=>f.Equipo.Id).ToList();planes=await db.AfPlanes.Where(p=>ids.Contains(p.EquipoId)&&p.Nombre==nombre).ToDictionaryAsync(p=>p.EquipoId);
   if(planes.Values.Count(p=>!p.Activo) is >0 and var inactivos)throw new ReglaThException($"{inactivos} de los equipos tienen un plan inactivo con ese nombre. Actívalo o usa otro nombre.");
  }
  var ordenes=new List<(AfEquipo Equipo,AfMantenimiento Orden)>();
  foreach(var f in r.Filas)
  {
   AfPlanMantenimiento? plan=null;
   if(x.CrearPlan&&!planes.TryGetValue(f.Equipo.Id,out plan)){plan=new(){EquipoId=f.Equipo.Id,Nombre=nombre,FrecuenciaMeses=x.FrecuenciaMeses,ProximaFecha=f.Fecha,Actividades=x.Actividades};db.AfPlanes.Add(plan);}
   ordenes.Add((f.Equipo,OrdenPreventiva(f.Equipo,f.Fecha,f.Responsable,x.Descripcion,x.Actividades,plan)));
  }
  await db.SaveChangesAsync();foreach(var (equipo,orden) in ordenes)AnotarProgramacion(equipo,orden);
  await db.SaveChangesAsync();await tx.CommitAsync();return r;
 }
}
