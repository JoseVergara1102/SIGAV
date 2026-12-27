using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Inventario;

namespace Sigav.Areas.Inventario.Controllers;

[Modulo("inv.reposicion")]
public class ReposicionController(InventarioService s,ILogger<ReposicionController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,int? bodegaId=null,int pagina=1)
 {if(q?.Length>150)return BadRequest();return View(new ListaIv{Titulo="Reposición por bodega",Descripcion="Mínimos y máximos por artículo y bodega, excluyendo existencias vencidas de la cantidad utilizable.",Vista="Niveles",Q=q,BodegaId=bodegaId,Pagina=Math.Max(1,pagina),Datos=await S.Planificacion("Niveles",q,bodegaId,pagina:Math.Max(1,pagina)),Opciones=await S.Consultar("Opciones")});}
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Formulario(new());
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {var ds=await S.Planificacion("Niveles",id:id);return ds.Tables[0].Rows.Count==0?NotFound():await Formulario(Iv.Map<NivelIv>(ds.Tables[0].Rows[0]));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(NivelIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(NivelIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(NivelIv x)
 {if(decimal.Round(x.Minimo,4)!=x.Minimo||decimal.Round(x.Maximo,4)!=x.Maximo)ModelState.AddModelError("","Usa hasta cuatro decimales para los niveles de existencia.");if(ModelState.IsValid&&await Intentar(async()=>{await S.Nivel(x);})){Mensaje("Regla de reposición guardada.");return RedirectToAction(nameof(Index));}return await Formulario(x);}
 private async Task<IActionResult> Formulario(NivelIv x){x.Opciones=await S.Consultar("Opciones");return View("Formulario",x);}
}

[Modulo("inv.periodos")]
public class PeriodosController(InventarioService s,ILogger<PeriodosController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(int? anio=null)
 {var year=anio??DateTime.Today.Year;if(year is <2000 or >2100)return BadRequest();return View(new PeriodosIv{Anio=year,Datos=await S.Planificacion("Periodos",anio:year)});}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Cambiar(DateOnly periodo,bool cerrar,string? motivo,string? version)
 {if(ModelState.IsValid&&await Intentar(async()=>{await S.Periodo(periodo,cerrar,motivo,version);}))Mensaje(cerrar?"Periodo cerrado. Se conservó una fotografía de sus saldos.":"Periodo reabierto. El cambio quedó auditado.");else ErrorAccion();return RedirectToAction(nameof(Index),new{anio=periodo.Year is >=2000 and <=2100?periodo.Year:DateTime.Today.Year});}
}
