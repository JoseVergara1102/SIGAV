using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Calidad;
namespace Sigav.Areas.Calidad.Controllers;
public abstract partial class GestionCalidadController
{
 private IntegracionCalidadService Integracion=>HttpContext.RequestServices.GetRequiredService<IntegracionCalidadService>();
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Vincular(int id,string? fuente,string? buscar)
 {
  if(!ModelState.IsValid||buscar?.Length>120)return BadRequest("La búsqueda admite hasta 120 caracteres.");
  var r=await Consulta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);if(r==null)return NotFound();if(r.Estado is "Cerrado" or "Anulado")return BadRequest("El registro ya está finalizado.");
  var fuentes=await Integracion.FuentesPermitidas();if(fuente!=null&&!fuentes.Any(f=>f.Codigo==fuente))return Forbid();
  return View(Carpeta+"Vincular.cshtml",new CalVinculacion(r,fuentes,fuente==null?[]:await Integracion.Buscar(fuente,buscar,id),fuente,buscar));
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> AgregarVinculo(int id,string fuente,int origenId,string justificacion,byte[] version)
 {
  if(!ModelState.IsValid||string.IsNullOrWhiteSpace(justificacion)||justificacion.Length>500)return BadRequest("Describe la relación con el proceso, hasta 500 caracteres.");
  var r=await Consulta.SingleOrDefaultAsync(x=>x.Id==id);if(r==null)return NotFound();if(!PuedeModificar(r,version))return BadRequest("Registro finalizado o versión inválida.");
  if(fuente=="calidad"&&origenId==id)return BadRequest("Un registro no puede vincularse consigo mismo.");
  var origen=await Integracion.Obtener(fuente,origenId);if(origen==null)return NotFound("Origen no disponible o sin autorización.");
  if(await db.CalVinculos.CountAsync(x=>x.RegistroId==id)>=60||await db.CalVinculos.CountAsync(x=>x.RegistroId==id&&!x.Retirado)>=30)return BadRequest("Límite de 30 vínculos activos o 60 históricos alcanzado.");
  if(await db.CalVinculos.AnyAsync(x=>x.RegistroId==id&&x.Fuente==fuente&&x.OrigenId==origenId&&!x.Retirado))return BadRequest("Este origen ya está vinculado.");
  Tocar(r,version);db.CalVinculos.Add(new(){RegistroId=id,Fuente=fuente,OrigenId=origenId,Justificacion=justificacion.Trim(),Usuario=User.Identity!.Name??"Usuario"});
  Anotar(r,$"Origen vinculado: {fuente} #{origenId}. La consulta del origen requiere sus permisos actuales.");
  try{return await GuardarActividad(id);}catch(DbUpdateException ex)when(Duplicado(ex)){return Conflict("El origen ya fue vinculado. Recarga la ficha.");}
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> RetirarVinculo(int id,int vinculoId,string motivo,byte[] version)
 {
  if(!ModelState.IsValid||string.IsNullOrWhiteSpace(motivo)||motivo.Length>500)return BadRequest("Indica el motivo del retiro, hasta 500 caracteres.");
  var r=await Consulta.SingleOrDefaultAsync(x=>x.Id==id);if(r==null)return NotFound();if(!PuedeModificar(r,version))return BadRequest("Registro finalizado o versión inválida.");
  var v=await db.CalVinculos.SingleOrDefaultAsync(x=>x.Id==vinculoId&&x.RegistroId==id&&!x.Retirado);if(v==null)return NotFound();
  if(v.Sincronizar)return BadRequest("Este vínculo sincroniza la atención del ticket y se conserva como trazabilidad operativa. Finaliza o anula la gestión mediante sus acciones autorizadas.");
  Tocar(r,version);v.Retirado=true;v.MotivoRetiro=motivo.Trim();v.RetiradoPor=User.Identity!.Name??"Usuario";v.RetiradoEn=DateTimeOffset.UtcNow;
  Anotar(r,$"Vínculo #{vinculoId} retirado de la consulta activa. Se conserva su trazabilidad.");return await GuardarActividad(id);
 }
}
