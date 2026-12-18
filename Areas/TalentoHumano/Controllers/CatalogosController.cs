using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
public class CatalogosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<CatalogosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet,Modulo("th.cargos"),Permiso(AccionPermiso.Consultar)]public Task<IActionResult>Cargos(string? estado,int pagina=1,string? q=null)=>Lista("Cargos",estado,pagina,q);
 [HttpGet,Modulo("cfg.dependencias"),Permiso(AccionPermiso.Consultar)]public IActionResult Dependencias()=>RedirectToAction("Index","Dependencias",new{area="Configuracion"});
 [HttpGet,Modulo("cfg.sedes"),Permiso(AccionPermiso.Consultar)]public IActionResult Sedes()=>RedirectToAction("Index","Sedes",new{area="Configuracion"});
 [HttpGet,Modulo("th.ausentismo"),Permiso(AccionPermiso.Consultar)]public Task<IActionResult>Motivos(int pagina=1,string? q=null)=>Lista("Motivos",null,pagina,q);
 private async Task<IActionResult> Lista(string tipo,string? estado,int pagina,string? q)
 {
  pagina=Math.Clamp(pagina,1,100000);estado=tipo=="Cargos"&&estado is "Activo" or "Inactivo"?estado:null;
  IQueryable<CatalogoEntrada> consulta=tipo switch{
   "Cargos"=>Db.ThCargos.AsNoTracking().Where(c=>estado==null||c.Activo==(estado=="Activo")).Select(c=>new CatalogoEntrada{Id=c.Id,Codigo=c.Codigo,Nombre=c.Nombre,Activo=c.Activo,Version=Convert.ToBase64String(c.Version)}),
   "Sedes"=>Db.Sedes.AsNoTracking().Select(c=>new CatalogoEntrada{Id=c.Id,Codigo=c.Codigo,Nombre=c.Nombre,Activo=c.Activa}),
   "Dependencias"=>Db.Dependencias.AsNoTracking().Select(c=>new CatalogoEntrada{Id=c.Id,Codigo=c.Codigo,Nombre=c.Nombre,Activo=c.Activa,SedeId=c.SedeId}),
   _=>Db.ThMotivos.AsNoTracking().Select(c=>new CatalogoEntrada{Id=c.Id,Codigo=c.Codigo,Nombre=c.Nombre,Activo=c.Activo,Version=Convert.ToBase64String(c.Version)})};
  q=string.IsNullOrWhiteSpace(q)?null:q.Trim();consulta=consulta.Where(c=>q==null||c.Nombre.Contains(q)||c.Codigo.Contains(q));var total=await consulta.CountAsync();pagina=Math.Min(pagina,Math.Max(1,(total+14)/15));ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.EstadoFiltro=estado;ViewBag.Q=q;ViewBag.Tamano=15;
  var rows=await consulta.OrderBy(c=>c.Nombre).ThenBy(c=>c.Id).Skip((pagina-1)*15).Take(15).ToListAsync();
  return View("Catalogo",new CatalogoVista{Tipo=tipo,Titulo=tipo=="Motivos"?"Motivos de ausentismo":tipo,Filas=rows,Sedes=await Db.Sedes.AsNoTracking().OrderBy(s=>s.Nombre).ToListAsync()});
 }
 [HttpPost,Modulo("th.cargos"),Permiso(AccionPermiso.Crear)]public Task<IActionResult>Cargos(CatalogoEntrada x)=>Crear(x,"Cargos");
 [HttpPost,Modulo("cfg.sedes"),Permiso(AccionPermiso.Crear)]public Task<IActionResult>Sedes(CatalogoEntrada x)=>Crear(x,"Sedes");
 [HttpPost,Modulo("cfg.dependencias"),Permiso(AccionPermiso.Crear)]public Task<IActionResult>Dependencias(CatalogoEntrada x)=>Crear(x,"Dependencias");
 [HttpPost,Modulo("th.ausentismo"),Permiso(AccionPermiso.Crear)]public Task<IActionResult>Motivos(CatalogoEntrada x)=>Crear(x,"Motivos");
 private Task<IActionResult> Crear(CatalogoEntrada x,string tipo)=>Ejecutar(async()=>{
  var codigoAutomatico=tipo is "Cargos" or "Dependencias";
  if(codigoAutomatico)
  {
   ModelState.Remove(nameof(CatalogoEntrada.Codigo));
   do{x.Codigo=(tipo=="Cargos"?"CAR-":"DEP-")+Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();}
   while(tipo=="Cargos"?await Db.ThCargos.AnyAsync(c=>c.Codigo==x.Codigo):await Db.Dependencias.AnyAsync(d=>d.SedeId==x.SedeId&&d.Codigo==x.Codigo));
  }
  if(!ModelState.IsValid)throw new ReglaThException(codigoAutomatico?"Completa un nombre válido.":"Completa código y nombre válidos.");x.Codigo=x.Codigo.Trim().ToUpperInvariant();x.Nombre=x.Nombre.Trim();if(x.Codigo.Length==0||x.Nombre.Length==0)throw new ReglaThException(codigoAutomatico?"El nombre es obligatorio.":"Código y nombre son obligatorios.");
  if(tipo=="Cargos"){if(x.Codigo.Length>20||x.Nombre.Length>100)throw new ReglaThException("El cargo admite 20 caracteres de código y 100 de nombre.");Db.ThCargos.Add(new(){Codigo=x.Codigo,Nombre=x.Nombre,Activo=x.Activo});}
  else if(tipo=="Sedes"){if(x.Codigo.Length>20)throw new ReglaThException("El código admite hasta 20 caracteres.");Db.Sedes.Add(new(){Codigo=x.Codigo,Nombre=x.Nombre,Activa=x.Activo});}
  else if(tipo=="Dependencias"){if(!await Db.Sedes.AnyAsync(s=>s.Id==x.SedeId&&s.Activa))throw new ReglaThException("Selecciona una sede activa.");Db.Dependencias.Add(new(){Codigo=x.Codigo,Nombre=x.Nombre,SedeId=x.SedeId!.Value,Activa=x.Activo});}
  else{if(x.Nombre.Length>100)throw new ReglaThException("El nombre admite hasta 100 caracteres.");Db.ThMotivos.Add(new(){Codigo=x.Codigo,Nombre=x.Nombre,Activo=x.Activo});}
  await Db.SaveChangesAsync();},"Registro creado correctamente.",tipo);
 [HttpPost,Modulo("th.cargos"),Permiso(AccionPermiso.Editar)]public Task<IActionResult>EstadoCargo(int id,bool activo)=>Ejecutar(async()=>{var c=await Db.ThCargos.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Registro no encontrado.");c.Activo=activo;await Db.SaveChangesAsync();},"Estado actualizado.","Cargos");
 [HttpPost,Modulo("cfg.sedes"),Permiso(AccionPermiso.Editar)]public Task<IActionResult>EstadoSede(int id,bool activo)=>Ejecutar(async()=>{var c=await Db.Sedes.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Registro no encontrado.");c.Activa=activo;await Db.SaveChangesAsync();},"Estado actualizado.","Sedes");
 [HttpPost,Modulo("cfg.dependencias"),Permiso(AccionPermiso.Editar)]public Task<IActionResult>EstadoDependencia(int id,bool activo)=>Ejecutar(async()=>{var c=await Db.Dependencias.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Registro no encontrado.");c.Activa=activo;await Db.SaveChangesAsync();},"Estado actualizado.","Dependencias");
 [HttpPost,Modulo("th.ausentismo"),Permiso(AccionPermiso.Editar)]public Task<IActionResult>EstadoMotivo(int id,bool activo)=>Ejecutar(async()=>{var c=await Db.ThMotivos.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Registro no encontrado.");c.Activo=activo;await Db.SaveChangesAsync();},"Estado actualizado.","Motivos");
}

