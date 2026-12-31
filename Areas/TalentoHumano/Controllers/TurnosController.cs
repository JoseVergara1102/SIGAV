using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.turnos")]
public class TurnosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,TurnosService turnos,ILogger<TurnosController> logger):ThController(db,nav,th,logger)
{
 private static RangoTurnos Rango(string? vista,DateOnly? fecha){var f=fecha??RelojTh.Hoy;if(f.Year is <2000 or >2099)throw new ReglaThException("Selecciona una fecha válida.");return RangoTurnos.Crear(vista,f);}
 [HttpGet]public async Task<IActionResult>Index(DateOnly? fecha,string? vista,string? servicio,int? cargoId,string? q,string? mostrar)=>View(await turnos.Cuadro(Rango(vista,fecha),servicio,cargoId,q,mostrar:mostrar??""));
 [HttpGet]public async Task<IActionResult>Colaborador(int id,DateOnly? fecha)
 {
  var v=await turnos.Horas(Rango("mes",fecha),empleadoId:id);if(v.Cuadro.Filas.Count==0)return NotFound();
  return View(new CalendarioTurnos{Cuadro=v.Cuadro,Fila=v.Cuadro.Filas[0],Valores=v.ConValores?v.Filas.FirstOrDefault():null});
 }
 [HttpGet]public async Task<IActionResult>Horas(DateOnly? fecha,string? vista,string? servicio,int? cargoId,string? q)=>View(await turnos.Horas(Rango(vista??"quincena",fecha),servicio,cargoId,q));
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>EnviarNomina(int periodoId,DateOnly fecha,string vista,string huella,List<int> empleados,string? servicio,int? cargoId,string? q)
 {
  try{TempData["Mensaje"]=await turnos.Enviar(periodoId,fecha,vista,huella,empleados,servicio,cargoId,q);}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return RedirectToAction(nameof(Horas),new{fecha=fecha.ToString("yyyy-MM-dd"),vista,servicio,cargoId,q});
 }

 // Cambios directos sobre el cuadro.
 private async Task<IActionResult>Lote(Func<Task<ResultadoTurnos>> accion)
 {
  if(!ModelState.IsValid)return BadRequest(new{mensaje="La selección no es válida. Recarga la página."});
  try{var r=await accion();return Json(new{r.Creados,r.Quitados,omitidos=r.Omitidos.Take(12),totalOmitidos=r.Omitidos.Count});}
  catch(Exception ex)when(Controlado(ex)){Error(ex);return BadRequest(new{mensaje=(string?)ViewData["Error"]});}
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Pintar([FromBody]PintarEntrada x)=>Lote(()=>turnos.Pintar(x));
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Patron([FromBody]PatronEntrada x)=>Lote(()=>turnos.Patron(x));
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Copiar([FromBody]CopiaEntrada x)=>Lote(()=>turnos.Copiar(x));

 // Cuadro en Excel: se lee, se compara con lo que hay y solo se agrega lo que falta.
 private ImportacionTurnosService Lector=>HttpContext.RequestServices.GetRequiredService<ImportacionTurnosService>();
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Importar(string? mes)=>View(await Lector.Inicio(mes));
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Importar(string? mes,IFormFile? archivo)
 {
  try{return RedirectToAction(nameof(Revisar),new{id=await Lector.Leer(archivo,mes)});}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  return View(await Lector.Inicio(mes));
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Revisar(Guid id)
 {
  try{return View(await Lector.Revisar(id));}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];return RedirectToAction(nameof(Importar));}
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Recordar(Guid id,List<NombreElegido> nombres,List<LetraElegida> letras)=>Ejecutar(()=>Lector.Recordar(id,nombres,letras),"Guardado. Los próximos archivos lo reconocerán igual.",nameof(Revisar),new{id});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Cargar(Guid id,bool actualizar=false)
 {
  try{var(mes,mensaje)=await Lector.Confirmar(id,actualizar);TempData["Mensaje"]=mensaje;return RedirectToAction(nameof(Index),new{fecha=mes.ToString("yyyy-MM-dd"),vista="mes"});}
  catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];return RedirectToAction(nameof(Revisar),new{id});}
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Olvidar(string clase,int id)=>Ejecutar(()=>Lector.Olvidar(clase,id),"Equivalencia retirada.",nameof(Importar));

 // Turno individual, para horarios especiales.
 private async Task OpcionesTurno(){await Opciones();ViewBag.Tipos=ThGrupoTurno.Dividir(await turnos.Grupos(),(await turnos.Tipos()).Where(t=>t.Activo)).Where(g=>g.Tipos.Count>0).ToList();}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(int? empleadoId,DateOnly? dia){var id=await ColaboradorInicial(empleadoId);await OpcionesTurno();var d=dia??RelojTh.Hoy;return View("Editar",new TurnoEntrada{EmpleadoId=id,Inicio=d.ToDateTime(new TimeOnly(7,0)),Fin=d.ToDateTime(new TimeOnly(15,0))});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult>Editar(int id){var t=await Db.ThTurnos.AsNoTracking().SingleOrDefaultAsync(t=>t.Id==id&&!t.Anulado);if(t==null)return NotFound();await OpcionesTurno();return View(new TurnoEntrada{Id=t.Id,EmpleadoId=t.EmpleadoId,Inicio=t.Inicio.ToOffset(TimeSpan.FromHours(-5)).DateTime,Fin=t.Fin.ToOffset(TimeSpan.FromHours(-5)).DateTime,DescansoMinutos=t.DescansoMinutos,Tipo=t.Tipo,TipoTurnoId=t.TipoTurnoId,Nota=t.Nota,Version=Convert.ToBase64String(t.Version)});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Registrar(TurnoEntrada x)=>Guardar(x,false);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Editar(TurnoEntrada x)=>Guardar(x,true);
 private async Task<IActionResult>Guardar(TurnoEntrada x,bool editar){if(!editar)x.Id=0;if(ModelState.IsValid)try{await Th.GuardarTurno(x,editar);TempData["Mensaje"]="Turno guardado correctamente.";return RedirectToAction(nameof(Colaborador),new{id=x.EmpleadoId,fecha=DateOnly.FromDateTime(x.Inicio).ToString("yyyy-MM-dd")});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await OpcionesTurno();return View("Editar",x);}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult>Anular(int id,string version)
 {
  var actual=await Db.ThTurnos.AsNoTracking().SingleOrDefaultAsync(t=>t.Id==id);if(actual==null)return NotFound();
  return await Ejecutar(async()=>{var t=await Db.ThTurnos.SingleOrDefaultAsync(t=>t.Id==id&&!t.Anulado)??throw new ReglaThException("El turno ya no está en el cuadro.");Th.Version(t,version);t.Anulado=true;await Db.SaveChangesAsync();},"Turno anulado.",nameof(Colaborador),new{id=actual.EmpleadoId,fecha=CalculoHorasTurno.Dia(actual).ToString("yyyy-MM-dd")});
 }

 // Tipos de turno y reglas de horas.
 [HttpGet]public async Task<IActionResult>Tipos()=>View(new TiposTurnoVista{Grupos=await turnos.Grupos(),Tipos=await turnos.Tipos(),Regla=await turnos.Regla()});
 private async Task<IActionResult>Ajuste(Func<Task<string>> accion)
 {
  // La ventana del cuadro guarda sin salir de la página.
  if(Request.Headers.Accept.ToString().Contains("application/json"))
  {
   if(!ModelState.IsValid)return BadRequest(new{mensaje=string.Join(" ",ModelState.Values.SelectMany(v=>v.Errors).Select(e=>e.ErrorMessage).Distinct().Take(3))});
   try{return Json(new{mensaje=await accion()});}catch(Exception ex)when(Controlado(ex)){Error(ex);return BadRequest(new{mensaje=(string?)ViewData["Error"]});}
  }
  if(!ModelState.IsValid){TempData["Error"]=string.Join(" ",ModelState.Values.SelectMany(v=>v.Errors).Select(e=>e.ErrorMessage).Distinct().Take(3));return RedirectToAction(nameof(Tipos));}
  try{TempData["Mensaje"]=await accion();}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return RedirectToAction(nameof(Tipos));
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>GuardarTipo([Bind("Id,GrupoId,Codigo,Nombre,HoraInicio,HoraFin,DescansoMinutos,Color,Orden,Activo")]ThTipoTurno x,string? marca,bool actualizar=false)=>Ajuste(()=>turnos.GuardarTipo(x,marca,actualizar));
 [HttpPost,Elimina,Permiso(AccionPermiso.Anular)]public Task<IActionResult>EliminarTipo(int id,string? marca)=>Ajuste(async()=>{await turnos.EliminarTipo(id,marca);return "Turno eliminado.";});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>GuardarGrupo(int id,string? nombre,string? marca,List<int>? servicios,bool conServicios=false)=>Ajuste(()=>turnos.GuardarGrupo(id,nombre,marca,conServicios?servicios??[]:null));
 [HttpPost,Elimina,Permiso(AccionPermiso.Anular)]public Task<IActionResult>EliminarGrupo(int id,string? marca)=>Ajuste(async()=>{await turnos.EliminarGrupo(id,marca);return "Grupo eliminado.";});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>GuardarRegla([Bind("HorasSemana,HorasDia,NocheInicio,NocheFin,DescansoEntreTurnos")]ThReglaTurno x,string? marca)=>Ajuste(async()=>{await turnos.GuardarRegla(x,marca);return "Reglas guardadas. Las horas del cuadro se recalculan con ellas.";});

 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(DateOnly? fecha,string? vista,string? servicio,int? cargoId,string? q,string? mostrar)=>Imprimir(await turnos.ReporteCuadro(await turnos.Cuadro(Rango(vista,fecha),servicio,cargoId,q,mostrar:mostrar??"")));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(DateOnly? fecha,string? vista,string? servicio,int? cargoId,string? q,string? mostrar)=>await Excel(await turnos.ReporteCuadro(await turnos.Cuadro(Rango(vista,fecha),servicio,cargoId,q,mostrar:mostrar??"")),"Cuadro-turnos");
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>ExportarHoras(DateOnly? fecha,string? vista,string? servicio,int? cargoId,string? q)=>await Excel(await turnos.ReporteHoras(await turnos.Horas(Rango(vista??"quincena",fecha),servicio,cargoId,q)),"Horas-turnos");
}
