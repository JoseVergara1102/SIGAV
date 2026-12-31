using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.Calidad;
public partial class IntegracionCalidadService
{
 public async Task<List<CalOrigen>> Buscar(string fuente,string? texto,int excluir)
 {
  if(!(await FuentesPermitidas()).Any(f=>f.Codigo==fuente))return [];
  var q=texto?.Trim()??"";if(q.Length>120)return [];int.TryParse(q,out var numero);
  IQueryable<int>? ids=fuente switch{
   "ticket"=>(await tickets.Consulta()).Where(t=>q==""||t.Id==numero||t.Titulo.Contains(q)).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "equipo"=>db.AfEquipos.Where(t=>t.Especialidad==EspecialidadAf.Sistemas&&(q==""||t.Id==numero||t.Codigo.Contains(q)||t.Nombre.Contains(q))).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "mantenimiento"=>db.AfMantenimientos.Where(t=>t.Equipo.Especialidad==EspecialidadAf.Sistemas&&(q==""||t.Id==numero||t.Equipo.Codigo.Contains(q)||t.Descripcion.Contains(q))).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "backup"=>db.AfBackupsNas.Where(t=>q==""||t.Id==numero||t.Origen.Contains(q)).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "colaborador"=>db.ThEmpleados.Where(t=>q==""||t.Id==numero||t.Nombres.Contains(q)||t.Apellidos.Contains(q)||t.NumeroIdentificacion.Contains(q)).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "contrato"=>db.ThContratos.Where(t=>q==""||t.Id==numero||t.Numero.Contains(q)||t.Empleado.Nombres.Contains(q)||t.Empleado.Apellidos.Contains(q)).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "formacion"=>db.Set<ThGestionIntegral>().Where(t=>t.Proceso=="formacion"&&(q==""||t.Id==numero||t.Titulo.Contains(q))).OrderByDescending(t=>t.Id).Select(t=>t.Id),
   "calidad"=>(await calidad.Autorizados()).Where(t=>t.Id!=excluir&&(q==""||t.Id==numero||t.Codigo.Contains(q)||t.Titulo.Contains(q))).OrderByDescending(t=>t.Id).Select(t=>t.Id),_=>null};
  var result=new List<CalOrigen>();if(ids==null)return result;
  foreach(var id in await ids.Take(15).ToListAsync())if(await Obtener(fuente,id) is {} o)result.Add(o);return result;
 }
 public async Task<CalControlVista> Control()
 {
  var m=new CalControlVista();var hoy=RelojCalidad.Hoy;var dia=DateOnly.FromDateTime(hoy);
  if(await nav.PuedeAsync("tk.indicadores")){
   var datos=await tickets.Auditoria(null,null,null);
   m.Metricas.Add(new("Tickets abiertos",datos.AbiertosActuales,"Casos sin resolver en las áreas autorizadas para indicadores, de todas las fechas de creación. Se excluyen resueltos, cerrados y cancelados.","Tickets","Indicadores","Index"));
   m.Metricas.Add(new("Tickets con SLA de resolución vencido",datos.VencidosActuales,"Casos abiertos con plazo de resolución superado al consultar, dentro de las áreas autorizadas y de todas las fechas de creación.","Tickets","Indicadores","Index","Revisar causas y recurrencia"));
  }else m.SinAcceso.Add("Indicadores de Tickets");
  if(await nav.PuedeAsync("af.sistemas.inventario")){
   var e=db.AfEquipos.AsNoTracking().Where(x=>x.Especialidad==EspecialidadAf.Sistemas&&x.Activo&&x.Estado!=EstadoEquipo.Baja);
   m.Metricas.Add(new("Equipos vigentes de Sistemas",await e.CountAsync(),"Equipos activos de la especialidad Sistemas, excluidas las bajas.","ActivoFijo","Equipos","Index"));
   m.Metricas.Add(new("Equipos críticos no operativos",await e.CountAsync(x=>x.Criticidad==CriticidadEquipo.Alta&&(x.Estado==EstadoEquipo.FueraServicio||x.Estado==EstadoEquipo.EnMantenimiento)),"Criticidad alta con estado fuera de servicio o en mantenimiento; revisar disponibilidad real en la ficha.","ActivoFijo","Equipos","Index","Revisar cobertura y contingencias"));
  }else m.SinAcceso.Add("Inventario de Sistemas");
  if(await nav.PuedeAsync("af.sistemas.mantenimientos"))m.Metricas.Add(new("Órdenes de Sistemas vencidas",await db.AfMantenimientos.CountAsync(x=>x.Equipo.Especialidad==EspecialidadAf.Sistemas&&x.Programada<dia&&(x.Estado==EstadoMantenimientoAf.Programado||x.Estado==EstadoMantenimientoAf.EnCurso)),"Programación anterior a hoy, en estado programado o en curso. Excluye órdenes eliminadas mediante el filtro del sistema.","ActivoFijo","Mantenimientos","Agenda"));
  else m.SinAcceso.Add("Mantenimientos de Sistemas");
  if(await nav.PuedeAsync("af.sistemas.backups")){
   var b=db.AfBackupsNas.Where(x=>x.FechaCopia==dia);
   m.Metricas.Add(new("Controles de copia con novedad hoy",await b.CountAsync(x=>x.Realizada!=true||x.ExisteCopia!=true||!x.EstadoVerificado),"Controles registrados hoy sin copia realizada, sin existencia confirmada o sin verificación. No incluye orígenes sin registro.","ActivoFijo","BackupsNas","Index"));
   m.Metricas.Add(new("Orígenes sin control diario",await db.AfOrigenesBackup.Where(Sigav.Services.ActivoFijo.PresentacionBackup.DebioCorrer(dia)).CountAsync(x=>!db.AfBackupsNas.Any(b=>b.OrigenId==x.Id&&b.FechaCopia==dia)),"Copias programadas para hoy, con su hora ya cumplida, sin control registrado. Una copia reportada no acredita por sí sola su restauración.","ActivoFijo","BackupsNas","Index"));
  }else m.SinAcceso.Add("Copias de seguridad");
  if(await nav.PuedeAsync("th.empleados"))m.Metricas.Add(new("Colaboradores activos",await db.ThEmpleados.CountAsync(x=>x.Activo),"Fichas administrativas activas; no representa disponibilidad por turno ni cumplimiento asistencial.","TalentoHumano","Empleados","Index"));else m.SinAcceso.Add("Colaboradores");
  if(await nav.PuedeAsync("th.contratos")){
   var dias=(await nav.ParametrosAsync()).DiasContratosPorVencer;var fin=dia.AddDays(dias);
   m.Metricas.Add(new($"Contratos por vencer en {dias} días",await db.ThContratos.CountAsync(x=>x.Estado==EstadoContrato.Activo&&x.Fin>=dia&&x.Fin<=fin),$"Contratos activos con fin entre hoy y los próximos {dias} días, ambos inclusive; no incluye contratos ya vencidos.","TalentoHumano","Contratos","Index"));
  }else m.SinAcceso.Add("Contratos de Talento Humano");
  return m;
 }
}
