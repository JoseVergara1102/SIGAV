using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;

[AccesoSesion]
public class FormatosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,
 GestionIntegralThService expedientes,TalentoIntegralService integral,FormatosSistemasService formatos,IWebHostEnvironment env,ILogger<FormatosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public Task<IActionResult> Index(string? q,string? grupo,string? modulo)=>Listado(q,grupo,modulo,"Talento Humano");
 [HttpGet,Modulo("af.sistemas.formatos")]public Task<IActionResult> Sistemas(string? q,string? grupo,string? modulo)=>Listado(q,grupo,modulo,"Sistemas");
 [HttpGet,Modulo("af.biomedica.formatos")]public Task<IActionResult> Biomedica(string? q,string? grupo,string? modulo)=>Listado(q,grupo,modulo,"Biomédica");
 [HttpGet,Modulo(FormatosInstitucionalesTh.Cal)]public Task<IActionResult> Calidad(string? q,string? grupo,string? modulo)=>Listado(q,grupo,modulo,"Calidad");
 // Entradas del menú de cada área: los registros de sus órdenes. El permiso lo exige la lista.
 [HttpGet,Modulo("af.sistemas.compras")]public IActionResult ComprasSistemas()=>Compras("orden-compra");
 [HttpGet,Modulo("af.mantenimiento.compras")]public IActionResult ComprasMantenimiento()=>Compras("orden-compra-mantenimiento");
 [HttpGet,Modulo("af.biomedica.compras")]public IActionResult ComprasBiomedica()=>Compras("orden-compra-biomedica");
 private IActionResult Compras(string id)=>RedirectToAction("Index","GestionIntegral",new{proceso=FormatosInstitucionalesTh.Obtener(id).Proceso.Codigo});
 private async Task<IActionResult> Listado(string? q,string? grupo,string? modulo,string area)
 {
  if(!ModelState.IsValid||q?.Length>120||grupo?.Length>80||modulo?.Length>80)return BadRequest();
  var permitidos=new List<FormatoInstitucionalTh>();var procedimientos=new List<ProcedimientoTh>();
  foreach(var f in FormatosInstitucionalesTh.Todos.Where(f=>f.NombreArea==area&&!(area=="Biomédica"&&f.DeCompras)&&(modulo==null||f.En(modulo))))if(await Nav.PuedeAsync(f.Modulo))permitidos.Add(f);
  foreach(var p in ProcedimientosTh.Todos.Where(p=>modulo==null?area=="Talento Humano":p.En(modulo)))if(await Nav.PuedeAsync(p.Modulo))procedimientos.Add(p);
  if(permitidos.Count==0&&procedimientos.Count==0)return Forbid();
  var propio=area switch{"Sistemas"=>"af.sistemas.formatos","Biomédica"=>"af.biomedica.formatos","Calidad"=>FormatosInstitucionalesTh.Cal,_=>null};if(propio!=null)HttpContext.Items["Sigav.ModuloActual"]=propio;
  ViewBag.Grupos=permitidos.Select(f=>f.Grupo).Distinct().Order().ToArray();ViewBag.Q=q;ViewBag.Grupo=grupo;ViewBag.Modulo=modulo;ViewBag.Area=area;ViewBag.Propio=propio;
  ViewBag.Originales=(await Manifiesto("FormatosTH")).Keys.ToHashSet();
  var palabras=(q??"").Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries);bool Coincide(string texto)=>palabras.All(p=>RelojTh.Normalizar(texto).Contains(RelojTh.Normalizar(p)));
  ViewBag.Procedimientos=string.IsNullOrEmpty(grupo)?procedimientos.Where(p=>Coincide(p.Codigo+" "+p.Nombre)).ToList():[];
  return View("Index",permitidos.Where(f=>(string.IsNullOrEmpty(grupo)||f.Grupo==grupo)&&Coincide(f.Codigo+" "+f.Nombre+" "+f.Grupo)).OrderBy(f=>f.Grupo).ThenBy(f=>f.Nombre).ToList());
 }
 private async Task<Dictionary<string,OriginalFormatoTh>> Manifiesto(string carpeta)=>JsonSerializer.Deserialize<Dictionary<string,OriginalFormatoTh>>(await System.IO.File.ReadAllTextAsync(Path.Combine(env.ContentRootPath,"Content",carpeta,"manifest.json")))!;
 [HttpGet]public async Task<IActionResult> Procedimiento(string id)
 {
  var p=ProcedimientosTh.Obtener(id);await integral.Exigir(p.Modulo,AccionPermiso.Consultar);HttpContext.Items["Sigav.ModuloActual"]=p.Modulo;
  var formatos=new List<FormatoInstitucionalTh>();foreach(var f in p.Formatos.Select(FormatosInstitucionalesTh.Obtener))if(await Nav.PuedeAsync(f.Modulo))formatos.Add(f);
  ViewBag.Formatos=formatos;return View(new ProcedimientoVista(p,await ProcedimientosTh.Leer(env.ContentRootPath,p.Id)));
 }
 [HttpGet]public async Task<IActionResult> ProcedimientoImprimir(string id)
 {
  var p=ProcedimientosTh.Obtener(id);await integral.Exigir(p.Modulo,AccionPermiso.Imprimir);
  var r=await Th.Reporte(p.Nombre,$"{p.Codigo} · {p.Estado}");ViewData["Procedimiento"]=new ProcedimientoVista(p,await ProcedimientosTh.Leer(env.ContentRootPath,p.Id));
  await integral.Auditar("ThProcedimiento","Impresion",p.Id);return View(r);
 }
 [HttpGet]public async Task<IActionResult> ProcedimientoOriginal(string id)
 {
  var p=ProcedimientosTh.Obtener(id);await integral.Exigir(p.Modulo,AccionPermiso.Exportar);return await Archivo("ProcedimientosTH",p.Id,"ThProcedimiento");
 }
 [HttpGet]public async Task<IActionResult> Original(string id)
 {
  var f=FormatosInstitucionalesTh.Obtener(id);await integral.Exigir(f.Modulo,AccionPermiso.Exportar);
  return await Archivo("FormatosTH",f.Id,"ThFormatoInstitucional");
 }
 private async Task<IActionResult> Archivo(string carpeta,string id,string entidad)
 {
  var manifest=await Manifiesto(carpeta);
  if(!manifest.TryGetValue(id,out var original))return NotFound();
  var ext=Path.GetExtension(original.Archivo).ToLowerInvariant();
  if(original.Archivo!=id+ext||ext is not (".doc" or ".docx" or ".xls" or ".xlsx"))return NotFound();
  var ruta=Path.Combine(env.ContentRootPath,"Content",carpeta,original.Archivo);
  if(!System.IO.File.Exists(ruta))return NotFound();
  var bytes=await System.IO.File.ReadAllBytesAsync(ruta);
  if(bytes.LongLength!=original.Longitud||Convert.ToHexString(SHA256.HashData(bytes))!=original.Sha256)throw new ReglaThException("La plantilla no coincide con el original validado. Solicita su revisión.");
  await integral.Auditar(entidad,"DescargaOriginal",id);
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
  if(f.Hoja!=null)
  {
   var datos=FormatosInstitucionalesTh.Compatibles(f,g?.Datos??f.Iniciales.Where(p=>f.Campos.Any(c=>c.Clave==p.Key&&c.Columnas.Length>0)).ToDictionary(),g?.Fecha??RelojTh.Hoy);if(g==null)datos.Remove("fecha");
   if(g==null&&f.Id=="acta-equipos")datos["movimiento"]="ENTREGA";
   var hoja=await Th.Reporte(f.Nombre);ViewData["Hoja"]=new HojaFormato(f,datos,false);if(g==null&&f.Id=="desempeno-biomedica"&&await Nav.PuedeAsync(f.Modulo,AccionPermiso.Crear)){var d=await formatos.Datos(AccionPermiso.Crear,f.Modulo);var parametros=FormatosSistemasService.ParametrosDesempeno(d);FormatosInstitucionalesTh.AplicarPlantilla(datos,parametros,Request.Query["plantilla"].FirstOrDefault()??parametros.FirstOrDefault()?[0]);}ViewData["Registro"]=g?.Id;ViewData["NombrePdf"]=$"{f.Id}-{(g==null?"en-blanco":"TH-"+g.Id.ToString("D6"))}.pdf";
   ViewData["PuedeCrear"]=await Nav.PuedeAsync(f.Modulo,AccionPermiso.Crear);ViewData["Editable"]=g?.Estado is EstadoGestionTh.Programado or EstadoGestionTh.EnCurso&&await Nav.PuedeAsync(f.Modulo,AccionPermiso.Editar);
   await integral.Auditar("ThFormatoInstitucional","Impresion",$"{f.Id}/registro:{registro?.ToString()??"blanco"}");Response.Headers.CacheControl="private, no-store";return View("Hoja",hoja);
  }
  var r=await Th.Reporte(f.Nombre,$"{f.Codigo} · {f.Version}"+(g==null?" · Formato en blanco":$" · TH-{g.Id:D6} · {ProcesosTalentoIntegral.Estado(g.Estado)}"));
  r.Columnas=["Campo","Información"];
  r.Filas.Add(["Fecha",g?.Fecha.ToString("dd/MM/yyyy")??"________________"]);
  r.Filas.Add(["Titular",g?.Empleado==null?"________________":g.Empleado.NombreCompleto+" · "+g.Empleado.NumeroIdentificacion]);
  if(g!=null){r.Filas.Add(["Responsable",g.Responsable]);r.Filas.Add(["Alcance",g.Descripcion]);}
  var tablas=new Dictionary<int,(string[] Columnas,string[][] Filas)>();var seccion="";
  foreach(var c in f.Campos)
  {
   if(c.Seccion!=seccion){seccion=c.Seccion;if(seccion.Length>0)r.Filas.Add([seccion]);}
   var valor=g?.Datos.GetValueOrDefault(c.Clave)??"";
   if(c.Columnas.Length>0)tablas[r.Filas.Count]=(c.Columnas,g==null&&!f.Iniciales.ContainsKey(c.Clave)?Enumerable.Range(0,8).Select(_=>new string[c.Columnas.Length]).ToArray():c.Filas(g==null?f.Iniciales[c.Clave]:valor));
   r.Filas.Add([c.Nombre,c.Tipo=="checkbox"?(g==null?"☐":valor=="true"?"☑ Verificado":"☐ Pendiente"):g==null?(c.Tipo.StartsWith("select:")?string.Join("\n",c.Tipo[7..].Split('|').Select(o=>"☐ "+o)):"________________________________________________"):valor]);
  }
  if(g!=null&&FormatosInstitucionalesTh.Resultado(f.Proceso.Codigo,g.Datos) is {} resultado)r.Filas.Add(["Resultado calculado",resultado]);
  ViewData["Tablas"]=tablas;ViewData["Imagen"]=f.Imagen;
  if(g!=null){r.Parrafos.Add($"Registro por usuario {g.RegistradoPorId} · Aprobación: {(g.AprobadoPorId.HasValue?"usuario "+g.AprobadoPorId:"pendiente")} · Soportes: {g.Evidencias.Count}.");
   foreach(var s in g.Seguimientos.OrderBy(s=>s.Fecha))r.Filas.Add(["Actuación · "+RelojTh.Fecha(s.Fecha),$"{ProcesosTalentoIntegral.Estado(s.Estado)} · Usuario {s.UsuarioId}: {s.Nota}"]);
   foreach(var e in g.Evidencias)r.Filas.Add(["Soporte · "+e.NombreOriginal,$"{RelojTh.Fecha(e.Fecha)} · Usuario {e.UsuarioId} · SHA-256 {e.Sha256}"]);
  }
  r.Nota="Elaboró / entregó: ____________________   Recibió / titular: ____________________   Revisó / aprobó: ____________________. Conservar el soporte firmado en el expediente. Este registro documental requiere las actuaciones correspondientes en el proceso operativo.";
  await integral.Auditar("ThFormatoInstitucional","Impresion",$"{f.Id}/registro:{registro?.ToString()??"blanco"}");
  return View("Imprimir",r);
 }
 [HttpGet,Modulo("af.sistemas.formatos")]public Task<IActionResult> Listas(string? lista)=>VerListas(lista,FormatosSistemasService.Modulo);
 [HttpGet,Modulo("af.biomedica.formatos")]public Task<IActionResult> ListasBiomedica(string? lista)=>VerListas(lista,"af.biomedica.formatos");
 private async Task<IActionResult> VerListas(string? lista,string modulo)
 {
  if(!ModelState.IsValid||lista?.Length>30)return BadRequest();
  HttpContext.Items["Sigav.ModuloActual"]=modulo;ViewBag.Modulo=modulo;ViewBag.Lista=lista??=modulo==FormatosSistemasService.Modulo?"sistemas":FormatosSistemasService.ListaDesempeno;ViewBag.Editar=await Nav.PuedeAsync(modulo,AccionPermiso.Editar);return View("Listas",await formatos.Opciones(lista,modulo));
 }
 // El permiso del área lo exige el procedimiento con el módulo recibido.
 [HttpPost]public Task<IActionResult> GuardarOpcion(int id,string? lista,string? valor,bool activa,string? version,string? modulo)=>Ejecutar(()=>formatos.Guardar(id,lista,valor,activa,version,modulo??FormatosSistemasService.Modulo),"Lista actualizada.",modulo=="af.biomedica.formatos"?nameof(ListasBiomedica):nameof(Listas),new{lista});
 [HttpPost]public async Task<IActionResult> AgregarOpcion(string? lista,string? valor,string? modulo)
 {
  try{return Json(new{valor=await formatos.Guardar(0,lista,valor,true,null,modulo??FormatosSistemasService.Modulo)});}catch(ReglaThException ex){Response.StatusCode=400;return Json(new{error=ex.Message});}
 }
 public sealed record OriginalFormatoTh(string NombreOriginal,string Archivo,string Sha256,long Longitud);
}
