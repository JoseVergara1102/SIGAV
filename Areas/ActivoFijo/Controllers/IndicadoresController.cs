using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;

[Modulo("af.sistemas.indicadores")]
public class IndicadoresController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<IndicadoresController> log,IndicadoresSistemasService indicadores):AfController(db,nav,af,r,log)
{
 /// <summary>Calidad usa este mismo tablero con sus indicadores: ver TableroController.</summary>
 protected virtual string Area=>TableroIndicadoresVista.Sistemas;
 private ViewResult Vista(string nombre,TableroIndicadoresVista x)=>View($"~/Areas/ActivoFijo/Views/Indicadores/{nombre}.cshtml",x);
 private Task<TableroIndicadoresVista> Leer(int anio,int? mes=null)=>indicadores.Leer(anio,mes,area:Area);
 private static bool Valido(int? anio,int? mes)=>anio is null or >=2020 and <=2099&&mes is null or >=1 and <=12;
 private static int Ano(int? anio)=>anio??ActivoFijoService.Hoy.Year;
 [HttpGet]public async Task<IActionResult> Index(int? anio,int? mes)=>Valido(anio,mes)?Vista("Index",await Leer(Ano(anio),mes)):BadRequest();
 [HttpGet]public async Task<IActionResult> Detalle(int id,int? anio,int? mes,int? accion)
 {
  if(!Valido(anio,mes))return BadRequest();var x=await Leer(Ano(anio),mes);if(x.Todos.All(i=>i.Id!=id))return NotFound();
  ViewData["Id"]=id;ViewData["Accion"]=x.Acciones.FirstOrDefault(a=>a.Id==accion&&a.IndicadorId==id);return Vista("Detalle",x);
 }
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Mes(int? anio,int? mes)
 {
  if(!Valido(anio,mes))return BadRequest();var hoy=ActivoFijoService.Hoy;
  return Vista("Mes",await Leer(Ano(anio),mes??(Ano(anio)==hoy.Year?hoy.Month:Ano(anio)>hoy.Year?1:12)));
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Mes(MesIndicadoresEntrada entrada)
 {
  if(!Valido(entrada.Anio,entrada.Mes))return BadRequest();
  try
  {
   if(!ModelState.IsValid)throw new ReglaThException("Escribe las cantidades solo con números enteros, sin puntos ni letras.");
   await indicadores.GuardarMes(entrada,Area);TempData["Mensaje"]="Indicadores del mes guardados.";return RedirectToAction(nameof(Index),new{entrada.Anio,entrada.Mes});
  }
  catch(Exception ex)when(Controlado(ex)){ModelState.Clear();Error(ex);ViewData["Entrada"]=entrada;return Vista("Mes",await Leer(entrada.Anio,entrada.Mes));}
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Accion(AccionIndicador accion,bool retirar=false)
 {
  if(!ModelState.IsValid){TempData["Error"]="Revisa las fechas del plan de acción.";return Volver();}
  await Ejecutar(()=>indicadores.GuardarAccion(accion,retirar),retirar?"Acción retirada del plan.":"Plan de acción actualizado.");return Volver();
  IActionResult Volver()=>RedirectToAction(nameof(Detalle),null,new{id=accion.IndicadorId,anio=accion.Anio},"plan");
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Ficha(int id,string? version,string? objetivo,string? meta,string? responsable,string? interpretacion,string? fuente,string? interesados,bool activo,int anio)=>
  Ejecutar(()=>indicadores.GuardarFicha(new(){Id=id,Version=version??"",Objetivo=objetivo??"",Responsable=responsable??"",Interpretacion=interpretacion,Fuente=fuente,Interesados=interesados,Activo=activo},IndicadoresSistemasService.LeerNumero(meta)),"Ficha del indicador actualizada.",nameof(Detalle),new{id,anio});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Presentar(int anio,int mes,string? nota)=>Ejecutar(()=>indicadores.Presentar("Presentar",anio,mes,nota,Area),"Indicadores enviados a Dirección de Proyectos.",nameof(Index),new{anio,mes});
 /// <summary>Quita la presentación y reabre el mes; las cantidades y los análisis se conservan.</summary>
 [HttpPost,Permiso(AccionPermiso.Eliminar)]public Task<IActionResult> EliminarPresentacion(int anio,int mes)=>Ejecutar(()=>indicadores.Presentar("Eliminar",anio,mes,null,Area),"Presentación eliminada. El mes quedó abierto.",nameof(Index),new{anio,mes});
 [HttpGet]public async Task<IActionResult> Presentacion(int? anio,int? mes)=>Valido(anio,mes)?Vista("Presentacion",await ConReporte(anio,mes)):BadRequest();
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Informe(int? anio,int? mes)=>Valido(anio,mes)?Vista("Informe",await ConReporte(anio,mes)):BadRequest();
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Excel(int? anio)
 {
  if(!Valido(anio,null))return BadRequest();var x=await Leer(Ano(anio));var rep=await Reporte($"{x.Formato} Tablero de indicadores · {x.Proceso}","Año "+x.Anio);
  rep.Columnas=["Código","Indicador","Período","Numerador","Denominador","Resultado","Unidad","Meta","Estado","Análisis"];
  foreach(var i in x.Indicadores)foreach(var p in new[]{1,2,3,4,5,6,21,7,8,9,10,11,12,22,30})if(i.En(p) is {} d)
   rep.Filas.Add([i.Codigo,i.Nombre,p switch{21=>"Primer semestre",22=>"Segundo semestre",30=>"Año",_=>TableroIndicadoresVista.Meses[p-1]},d.Numerador.ToString("0.##"),d.Denominador.ToString("0.##"),d.Resultado?.ToString("0.##")??"Sin casos",i.Unidad,d.Meta.ToString("0.##"),d.Estado,d.Analisis??""]);
  return await Excel(rep,$"{x.Formato}-Indicadores-{x.Area}-{x.Anio}");
 }
 private async Task<TableroIndicadoresVista> ConReporte(int? anio,int? mes){var x=await Leer(Ano(anio),mes);x.Reporte=await Reporte("Tablero de indicadores");return x;}
}
