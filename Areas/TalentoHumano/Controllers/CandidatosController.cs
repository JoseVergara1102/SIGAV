using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.candidatos")]
public class CandidatosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ArchivoThService archivos,ILogger<CandidatosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index(int? vacanteId,EtapaCandidato? etapa){ViewBag.Vacantes=await Db.ThVacantes.AsNoTracking().Include(v=>v.Cargo).OrderByDescending(v=>v.Id).Take(100).ToListAsync();ViewBag.VacanteId=vacanteId;ViewBag.Etapa=etapa;return View(await Db.ThCandidatos.AsNoTracking().Include(c=>c.Vacante).Where(c=>(vacanteId==null||c.VacanteId==vacanteId)&&(etapa==null||c.Etapa==etapa)).OrderByDescending(c=>c.Fecha).Take(300).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>NuevaVacante(){ViewBag.Cargos=await Db.ThCargos.AsNoTracking().Where(c=>c.Activo).OrderBy(c=>c.Nombre).ToListAsync();return View(new ThVacante{Apertura=RelojTh.Hoy});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>NuevaVacante([Bind("CargoId,Titulo,Descripcion,Apertura,Cierre")]ThVacante x){if(ModelState.IsValid)try{if(x.Apertura.Year<1900||x.Cierre<x.Apertura||!await Db.ThCargos.AnyAsync(c=>c.Id==x.CargoId&&c.Activo))throw new ReglaThException("Revisa el cargo y las fechas de la vacante.");Db.ThVacantes.Add(new(){CargoId=x.CargoId,Titulo=x.Titulo,Descripcion=x.Descripcion,Apertura=x.Apertura,Cierre=x.Cierre});await Db.SaveChangesAsync();TempData["Mensaje"]="Vacante creada.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}ViewBag.Cargos=await Db.ThCargos.AsNoTracking().Where(c=>c.Activo).ToListAsync();return View(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>CerrarVacante(int id,string version)=>Ejecutar(async()=>{var v=await Db.ThVacantes.SingleOrDefaultAsync(v=>v.Id==id)??throw new ReglaThException("Vacante no encontrada.");Th.Version(v,version);v.Abierta=false;v.Cierre??=RelojTh.Hoy;await Db.SaveChangesAsync();},"Vacante cerrada para nuevas postulaciones.");
 private async Task Vacantes()=>ViewBag.Vacantes=await Db.ThVacantes.AsNoTracking().Where(v=>v.Abierta&&v.Apertura<=RelojTh.Hoy&&(v.Cierre==null||v.Cierre>=RelojTh.Hoy)).OrderBy(v=>v.Titulo).ToListAsync();
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(){await Vacantes();return View(new ThCandidato());}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar([Bind("VacanteId,Nombre,Email,Telefono")]ThCandidato x){if(ModelState.IsValid)try{
  if(!await Db.ThVacantes.AnyAsync(v=>v.Id==x.VacanteId&&v.Abierta&&v.Apertura<=RelojTh.Hoy&&(v.Cierre==null||v.Cierre>=RelojTh.Hoy)))throw new ReglaThException("Selecciona una vacante abierta dentro de su período.");
  if(await Db.ThCandidatos.AnyAsync(c=>c.VacanteId==x.VacanteId&&c.Email==x.Email.Trim()))throw new ReglaThException("El candidato ya está registrado en esta vacante.");
  var c=new ThCandidato{VacanteId=x.VacanteId,Nombre=x.Nombre,Email=x.Email.Trim().ToLowerInvariant(),Telefono=x.Telefono,Fecha=RelojTh.Ahora};Db.ThCandidatos.Add(c);await Db.SaveChangesAsync();TempData["Mensaje"]="Candidato registrado.";return RedirectToAction(nameof(Detalle),new{id=c.Id});
 }catch(Exception ex)when(Controlado(ex)){Error(ex);}await Vacantes();return View(x);}
 [HttpGet]public async Task<IActionResult>Detalle(int id){var c=await Db.ThCandidatos.AsNoTracking().Include(c=>c.Vacante).SingleOrDefaultAsync(c=>c.Id==id);if(c==null)return NotFound();return View(new CandidatoDetalle{Candidato=c,Historial=await Db.ThMovimientosCandidato.AsNoTracking().Include(m=>m.Usuario).Where(m=>m.CandidatoId==id).OrderByDescending(m=>m.Fecha).ToListAsync(),Documentos=await Db.ThDocumentos.AsNoTracking().Where(d=>d.CandidatoId==id&&d.Estado!=EstadoDocumento.Anulado).ToListAsync()});}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult>CambiarEtapa(int id,EtapaCandidato etapa,string comentario,string version)
 {
  if(etapa is EtapaCandidato.Seleccionado or EtapaCandidato.Contratado&&!await Nav.PuedeAsync("th.candidatos",AccionPermiso.Aprobar))return Forbid();
  return await Ejecutar(async()=>{
   if(string.IsNullOrWhiteSpace(comentario)||comentario.Length>1000)throw new ReglaThException("Registra un comentario de hasta 1000 caracteres.");var c=await Db.ThCandidatos.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Candidato no encontrado.");Th.Version(c,version);
   var permitidas=ReglasCandidatos.Siguientes(c.Etapa);
   if(!permitidas.Contains(etapa))throw new ReglaThException("La transición no es válida para la etapa actual.");Db.ThMovimientosCandidato.Add(new(){CandidatoId=c.Id,EtapaAnterior=c.Etapa,EtapaNueva=etapa,Comentario=comentario,Fecha=RelojTh.Ahora,UsuarioId=Nav.UsuarioId});c.Etapa=etapa;await Db.SaveChangesAsync();},"Etapa actualizada.","Detalle",new{id});
 }
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(11*1024*1024)]public Task<IActionResult>SubirCV(int id,IFormFile? archivo)=>Ejecutar(async()=>{
  if(archivo==null||!await Db.ThCandidatos.AnyAsync(c=>c.Id==id))throw new ReglaThException("Selecciona un candidato y un archivo.");var d=await archivos.Guardar(archivo,"Hoja de vida","HojaDeVida",Nav.UsuarioId,null,id);try{d.Estado=EstadoDocumento.Aprobado;Db.ThDocumentos.Add(d);await Db.SaveChangesAsync();}catch{archivos.Descartar(d);throw;}},"Archivo del candidato guardado.","Detalle",new{id});
 [HttpGet]public async Task<IActionResult>Descargar(int id,int documentoId){var d=await Db.ThDocumentos.AsNoTracking().SingleOrDefaultAsync(d=>d.Id==documentoId&&d.CandidatoId==id&&d.Estado!=EstadoDocumento.Anulado);if(d==null)return NotFound();Response.Headers.CacheControl="private, no-store";Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(d),d.TipoContenido,d.NombreOriginal);}
 private async Task<ReporteInstitucional>Datos(){var r=await Th.Reporte("Seguimiento de candidatos");r.Columnas=["Candidato","Correo","Vacante","Etapa","Registro"];r.Filas=(await Db.ThCandidatos.AsNoTracking().Include(c=>c.Vacante).OrderBy(c=>c.VacanteId).Take(10001).ToListAsync()).Select(c=>new List<string>{c.Nombre,c.Email,c.Vacante.Titulo,c.Etapa.Texto(),RelojTh.Fecha(c.Fecha)}).ToList();return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte()=>Imprimir(await Datos());
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar()=>await Excel(await Datos(),"Candidatos");
}

