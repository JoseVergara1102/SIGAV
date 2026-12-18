using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;

[AccesoSesion]
public class FormatosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,
 GestionIntegralThService expedientes,TalentoIntegralService integral,IWebHostEnvironment env,ILogger<FormatosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q,string? grupo)
 {
  if(!ModelState.IsValid||q?.Length>120||grupo?.Length>80)return BadRequest();
  var permitidos=new List<FormatoInstitucionalTh>();
  foreach(var f in FormatosInstitucionalesTh.Todos)if(await Nav.PuedeAsync(f.Modulo))permitidos.Add(f);
  if(permitidos.Count==0)return Forbid();
  ViewBag.Grupos=permitidos.Select(f=>f.Grupo).Distinct().Order().ToArray();ViewBag.Q=q;ViewBag.Grupo=grupo;
  var palabras=(q??"").Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries);
  return View(permitidos.Where(f=>(string.IsNullOrEmpty(grupo)||f.Grupo==grupo)&&palabras.All(p=>(f.Codigo+" "+f.Nombre+" "+f.Grupo).Contains(p,StringComparison.CurrentCultureIgnoreCase))).OrderBy(f=>f.Grupo).ThenBy(f=>f.Nombre).ToList());
 }
 [HttpGet]public async Task<IActionResult> Original(string id)
 {
  var f=FormatosInstitucionalesTh.Obtener(id);await integral.Exigir(f.Modulo,AccionPermiso.Exportar);
  var manifest=JsonSerializer.Deserialize<Dictionary<string,OriginalFormatoTh>>(await System.IO.File.ReadAllTextAsync(Path.Combine(env.ContentRootPath,"Content","FormatosTH","manifest.json")))!;
  if(!manifest.TryGetValue(f.Id,out var original))return NotFound();
  var ext=Path.GetExtension(original.Archivo).ToLowerInvariant();
  if(original.Archivo!=f.Id+ext||ext is not (".doc" or ".docx" or ".xls" or ".xlsx"))return NotFound();
  var ruta=Path.Combine(env.ContentRootPath,"Content","FormatosTH",original.Archivo);
  if(!System.IO.File.Exists(ruta))return NotFound();
  var bytes=await System.IO.File.ReadAllBytesAsync(ruta);
  if(bytes.LongLength!=original.Longitud||Convert.ToHexString(SHA256.HashData(bytes))!=original.Sha256)throw new ReglaThException("La plantilla no coincide con el original validado. Solicita su revisión.");
  await integral.Auditar("ThFormatoInstitucional","DescargaOriginal",f.Id);
  Response.Headers["X-Content-Type-Options"]="nosniff";
  var mime=ext switch{".doc"=>"application/msword",".xls"=>"application/vnd.ms-excel",".docx"=>"application/vnd.openxmlformats-officedocument.wordprocessingml.document",_=>"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"};
  return File(bytes,mime,Path.GetFileNameWithoutExtension(original.NombreOriginal)+ext);
 }
 [HttpGet]public async Task<IActionResult> Imprimir(string id,int? registro)
 {
  if(!ModelState.IsValid)return BadRequest();
  var f=FormatosInstitucionalesTh.Obtener(id);await integral.Exigir(f.Modulo,AccionPermiso.Imprimir);
  var g=registro.HasValue?await expedientes.Obtener(registro.Value):null;
  if(g!=null&&g.Proceso!=f.Proceso.Codigo)return NotFound();
  var r=await Th.Reporte(f.Nombre,$"{f.Codigo} · {f.Version}"+(g==null?" · Formato en blanco":$" · TH-{g.Id:D6} · {ProcesosTalentoIntegral.Estado(g.Estado)}"));
  r.Columnas=["Campo","Información"];
  r.Filas.Add(["Fecha",g?.Fecha.ToString("dd/MM/yyyy")??"________________"]);
  r.Filas.Add(["Titular",g?.Empleado==null?"________________":g.Empleado.NombreCompleto+" · "+g.Empleado.NumeroIdentificacion]);
  if(g!=null){r.Filas.Add(["Responsable",g.Responsable]);r.Filas.Add(["Alcance",g.Descripcion]);}
  foreach(var c in f.Campos)r.Filas.Add([c.Nombre,g==null?(c.Tipo.StartsWith("select:")?string.Join(" / ",c.Tipo[7..].Split('|'))+"\n":"")+"________________________________________________":g.Datos.GetValueOrDefault(c.Clave)??""]);
  if(g!=null){r.Parrafos.Add($"Registro por usuario {g.RegistradoPorId} · Aprobación: {(g.AprobadoPorId.HasValue?"usuario "+g.AprobadoPorId:"pendiente")} · Soportes: {g.Evidencias.Count}.");
   foreach(var s in g.Seguimientos.OrderBy(s=>s.Fecha))r.Filas.Add(["Actuación · "+RelojTh.Fecha(s.Fecha),$"{ProcesosTalentoIntegral.Estado(s.Estado)} · Usuario {s.UsuarioId}: {s.Nota}"]);
   foreach(var e in g.Evidencias)r.Filas.Add(["Soporte · "+e.NombreOriginal,$"{RelojTh.Fecha(e.Fecha)} · Usuario {e.UsuarioId} · SHA-256 {e.Sha256}"]);
  }
  r.Nota="Elaboró / entregó: ____________________   Recibió / titular: ____________________   Revisó / aprobó: ____________________. Conservar el soporte firmado en el expediente. Este registro documental requiere las actuaciones correspondientes en el proceso operativo.";
  if(!string.IsNullOrEmpty(f.Observacion))r.Parrafos.Add(f.Observacion);
  await integral.Auditar("ThFormatoInstitucional","Impresion",$"{f.Id}/registro:{registro?.ToString()??"blanco"}");
  return View("Imprimir",r);
 }
 public sealed record OriginalFormatoTh(string NombreOriginal,string Archivo,string Sha256,long Longitud);
}
