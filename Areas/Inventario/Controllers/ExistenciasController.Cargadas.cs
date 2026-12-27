using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Inventario;

namespace Sigav.Areas.Inventario.Controllers;
public partial class ExistenciasController
{
 private async Task<IActionResult> ConsultarCargadas(FiltroExistenciasIv filtro)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
  var modelo=new ExistenciasCargadasIv{Filtro=filtro};
  try
  {
   modelo.Opciones=await S.OpcionesExistencias();
   if(modelo.TieneCarga)
   {
    if(filtro.UnidadId==null&&modelo.Catalogo(1).Count()==1)filtro.UnidadId=modelo.Catalogo(1).Single().I("Id");
    modelo.Datos=await S.ExistenciasCargadas(filtro);
    if(modelo.Resumen is{} resumen){filtro.Pagina=resumen.I("Pagina");filtro.Corte=DateOnly.FromDateTime(Convert.ToDateTime(resumen["Corte"]));filtro.Desde=DateOnly.FromDateTime(Convert.ToDateTime(resumen["Desde"]));}
   }
  }
  catch(ReglaInventarioException ex){modelo.Error=ex.Message;Response.StatusCode=400;}
  catch(Exception ex)when(ErroresDatos.EsError(ex)){l.LogError(ex,"No se pudo consultar la carga local de existencias.");modelo.Error="No fue posible consultar las existencias. Revisa la preparación de la consulta local de inventario.";Response.StatusCode=503;}
  return View("Cargadas",modelo);
 }
 [HttpGet]
 public async Task<IActionResult> MovimientosCargados(int id,DateOnly? desde=null,DateOnly? corte=null)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
  try{return View("MovimientosCargados",await S.KardexCargado(id,desde,corte));}catch(ReglaInventarioException ex){return BadRequest(ex.Message);}
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]
 public async Task<IActionResult> ExportarCargadas([FromQuery]FiltroExistenciasIv filtro)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
  DataSet datos;
  try{datos=await S.ExistenciasCargadas(filtro,true);}catch(ReglaInventarioException ex){return BadRequest(ex.Message);}
  var resumen=datos.Tables[0].Rows[0];if(resumen.I("Total")>50000)return BadRequest("Filtra el reporte a un máximo de 50.000 posiciones.");
  static string Celda(string texto){if(texto.TrimStart().StartsWith('=')||texto.TrimStart().StartsWith('+')||texto.TrimStart().StartsWith('-')||texto.TrimStart().StartsWith('@'))texto="'"+texto;return "\""+texto.Replace("\"","\"\"")+"\"";}
  var csv=new StringBuilder("Codigo;Articulo;Fabricante;Grupo;UnidadNegocio;CodigoBodega;Bodega;Ubicacion;Lote;Vencimiento;Existencia;Corte;Desde;SaldoInicial;Entradas;Salidas\r\n");
  foreach(DataRow r in datos.Tables[0].Rows)
  {
   if(r["Numero"]==DBNull.Value)continue;
   var celdas=new[]{"Codigo","Articulo","Fabricante","Grupo","UnidadNegocio","CodigoBodega","Bodega","Ubicacion","Lote"}.Select(c=>Celda(r.S(c))).ToList();
   celdas.Add(r["Vencimiento"]==DBNull.Value?"":Convert.ToDateTime(r["Vencimiento"]).ToString("yyyy-MM-dd"));celdas.Add(r.D("Cantidad").ToString(CultureInfo.InvariantCulture));celdas.Add(Convert.ToDateTime(resumen["Corte"]).ToString("yyyy-MM-dd"));celdas.Add(Convert.ToDateTime(resumen["Desde"]).ToString("yyyy-MM-dd"));celdas.AddRange(new[]{"SaldoInicial","Entradas","Salidas"}.Select(c=>r.D(c).ToString(CultureInfo.InvariantCulture)));csv.AppendLine(string.Join(';',celdas));
  }
  return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),"text/csv; charset=utf-8",$"Existencias-{Convert.ToDateTime(resumen["Corte"]):yyyyMMdd}.csv");
 }
}
