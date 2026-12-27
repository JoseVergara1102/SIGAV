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

[Modulo("inv.proyeccion")]
public class ProyeccionController(InventarioService s,ILogger<ProyeccionController> l):InventarioController(s,l)
{
 [HttpGet]public Task<IActionResult> Index([FromQuery]FiltroProyeccionIv filtro)=>Vista("Pedido",filtro);
 [HttpGet]public Task<IActionResult> Vencimientos([FromQuery]FiltroProyeccionIv filtro)=>Vista("Vencimientos",filtro);
 [HttpGet]public Task<IActionResult> SinMovimiento([FromQuery]FiltroProyeccionIv filtro)=>Vista("SinMovimiento",filtro);
 [HttpGet]public Task<IActionResult> Valorizacion([FromQuery]FiltroProyeccionIv filtro)=>Vista("Valorizacion",filtro);
 private async Task<IActionResult> Vista(string vista,FiltroProyeccionIv filtro)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
  if(vista=="Pedido"&&filtro.BodegaId!=null)filtro.Nivel="bodega";
  var x=new ProyeccionIv{Vista=vista,Filtro=filtro};
  try{x.Opciones=await S.OpcionesProyeccion();if(x.Carga!=null){x.Datos=await S.Proyeccion(vista,filtro);filtro.Corte=DateOnly.FromDateTime(Convert.ToDateTime(x.Resumen!["Corte"]));}}
  catch(ReglaInventarioException ex){x.Error=ex.Message;Response.StatusCode=400;}
  catch(Exception ex)when(ErroresDatos.EsError(ex)){l.LogError(ex,"No se pudo consultar la planeación de abastecimiento.");x.Error="No fue posible consultar la planeación. Intenta nuevamente.";Response.StatusCode=503;}
  return View("Index",x);
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]
 public async Task<IActionResult> Exportar([FromQuery]FiltroProyeccionIv filtro,string vista="Pedido")
 {
  if(!ModelState.IsValid||!ProyeccionIv.Vistas.ContainsKey(vista))return BadRequest();
  DataSet ds;try{ds=await S.Proyeccion(vista,filtro,true);}catch(ReglaInventarioException ex){return BadRequest(ex.Message);}
  if(ds.Tables[1].Rows[0].I("Total")>50000)return BadRequest("Filtra el reporte a un máximo de 50.000 líneas.");
  var columnas=vista switch
  {
   "Pedido"=>new[]{"Codigo","Articulo","Fabricante","Grupo","Bodega","Estado","Clase","Utilizable","Vencida","Consumo","DiasConsumo","Esporadico","Mensual","Cobertura","Entrega","OrigenEntrega","Seguridad","Reorden","Sugerido","Costo","ValorSugerido"},
   "Vencimientos"=>["Codigo","Articulo","Fabricante","Bodega","Lote","Vence","Dias","Cantidad","Mensual","Riesgo","Valor","ValorRiesgo"],
   "SinMovimiento"=>["Codigo","Articulo","Fabricante","Grupo","Bodega","Cantidad","Vencida","UltimaEntrada","UltimaSalida","DiasSin","Valor"],
   _=>["Codigo","Nombre","Articulos","Cantidad","Valor","ValorVencido","Consumo","ValorConsumo","Participacion"]
  };
  static string Celda(object v){if(v==DBNull.Value)return "";if(v is DateTime f)return f.ToString("yyyy-MM-dd");if(v is not string t)return Convert.ToString(v,CultureInfo.InvariantCulture)??"";if(t.TrimStart() is{Length:>0} i&&"=+-@".Contains(i[0]))t="'"+t;return "\""+t.Replace("\"","\"\"")+"\"";}
  var csv=new StringBuilder(string.Join(';',columnas)+";Corte\r\n");var corte=Convert.ToDateTime(ds.Tables[2].Rows[0]["Corte"]).ToString("yyyy-MM-dd");
  foreach(DataRow r in ds.Tables[0].Rows)csv.Append(string.Join(';',columnas.Select(c=>Celda(r[c])))).Append(';').Append(corte).Append("\r\n");
  return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),"text/csv; charset=utf-8",$"Planeacion-{vista}-{corte}.csv");
 }
}
