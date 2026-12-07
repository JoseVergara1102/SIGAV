using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.ausentismo")]
public class AusentismoController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ImportacionAusenciasService importador,ILogger<AusentismoController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index(DateOnly? mes){var model=await Th.Indicadores(mes??RelojTh.Hoy);ViewBag.Pendientes=await Db.ThAusencias.AsNoTracking().Include(a=>a.Empleado).Include(a=>a.Motivo).Where(a=>a.Estado==EstadoNovedad.Pendiente).OrderBy(a=>a.Inicio).Take(200).ToListAsync();return View(model);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(){await Opciones();return View(new AusenciaEntrada{Inicio=RelojTh.Hoy.ToDateTime(new TimeOnly(7,0)),Fin=RelojTh.Hoy.ToDateTime(new TimeOnly(15,0)),Horas=8});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(AusenciaEntrada x){if(ModelState.IsValid)try{await Th.GuardarAusencia(x);TempData["Mensaje"]="Novedad registrada, pendiente de aprobación.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View(x);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Aprobar(int id,string version)=>Ejecutar(async()=>{var a=await Db.ThAusencias.SingleOrDefaultAsync(a=>a.Id==id&&a.Estado==EstadoNovedad.Pendiente)??throw new ReglaThException("La novedad ya fue procesada o no existe.");Th.Version(a,version);await Th.ExigirEmpleado(a.EmpleadoId);a.Estado=EstadoNovedad.Aprobada;await Db.SaveChangesAsync();},"Novedad aprobada.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult>Anular(int id,string version)=>Ejecutar(async()=>{var a=await Db.ThAusencias.SingleOrDefaultAsync(a=>a.Id==id)??throw new ReglaThException("Novedad no encontrada.");Th.Version(a,version);a.Estado=EstadoNovedad.Anulada;await Db.SaveChangesAsync();},"Novedad anulada. Se excluye de los indicadores.");
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Importar()=>View();
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(6*1024*1024)]public async Task<IActionResult>Importar(IFormFile? archivo)
 {
  try{if(archivo==null)throw new ReglaThException("Selecciona un archivo XLSX.");var lote=await importador.Previsualizar(archivo);return RedirectToAction(nameof(Previa),new{id=lote.Lote.Id});}catch(Exception ex)when(Controlado(ex)){Error(ex);return View();}
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Previa(Guid id){try{return View(await importador.Obtener(id));}catch(ReglaThException){return NotFound();}}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Confirmar(Guid id)=>Ejecutar(()=>importador.Confirmar(id),"Importación confirmada. Las novedades están pendientes de aprobación.");
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>AprobarLote(Guid id)=>Ejecutar(async()=>{await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var rows=await Db.ThAusencias.Include(a=>a.Empleado).Where(a=>a.ImportacionId==id&&a.Estado==EstadoNovedad.Pendiente).ToListAsync();if(rows.Count==0||rows.Any(a=>!a.Empleado.Activo))throw new ReglaThException("No hay novedades pendientes o hay colaboradores inactivos.");foreach(var a in rows)a.Estado=EstadoNovedad.Aprobada;await Db.SaveChangesAsync();await tx.CommitAsync();},"Lote aprobado.");
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Plantilla(){var r=await Th.Reporte("Plantilla de importación de ausentismo","Fechas: yyyy-MM-dd HH:mm. Motivo: código del catálogo. Máximo 1000 novedades por archivo.");r.Columnas=["TipoIdentificacion","NumeroIdentificacion","Inicio","Fin","Motivo","Horas","Observacion"];return await Excel(r,"Plantilla-ausentismo",true);}
 private async Task<ReporteInstitucional>Datos(DateOnly? mes){var m=await Th.Indicadores(mes??RelojTh.Hoy);var r=await Th.Reporte("Indicadores y novedades de ausentismo",$"Período: {m.Mes:yyyy-MM}. Horas aprobadas: {m.HorasAusentes:0.00} · Programadas: {m.HorasProgramadas:0.00} · Índice: {(m.Indice.HasValue?m.Indice.Value.ToString("0.00")+"%":"Sin programación")}");r.Columnas=["Colaborador","Identificación","Motivo","Inicio","Fin","Horas de la novedad"];r.Filas=m.Filas.Select(a=>new List<string>{a.Empleado.NombreCompleto,a.Empleado.NumeroIdentificacion,a.Motivo.Nombre,RelojTh.Fecha(a.Inicio),RelojTh.Fecha(a.Fin),a.Horas.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)}).ToList();r.Nota="Índice = horas aprobadas del período / horas netas programadas × 100. Los intervalos que abarcan varios meses se distribuyen proporcionalmente a su duración en cada mes. Sin turnos no se calcula porcentaje. Las horas por fila corresponden al total de la novedad.";return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(DateOnly? mes)=>Imprimir(await Datos(mes));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(DateOnly? mes)=>await Excel(await Datos(mes),"Ausentismo");
}


