using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Areas.Calidad.Models;
using Sigav.Services.Calidad;
public static class CalidadIntegralPruebas
{
 public static async Task Validar(HttpClient admin,SigavSeguridadContext db,string tag,string root,Func<string,Dictionary<string,string>,string,Task<HttpResponseMessage>> post,Action<bool,string> check)
 {
  var riesgo=await db.CalRegistros.AsNoTracking().SingleAsync(r=>r.Codigo==tag+"-riesgos");var doc=await db.CalRegistros.AsNoTracking().SingleAsync(r=>r.Codigo==tag+"-documentos");
  async Task<CalRegistro> Actual()=>await db.CalRegistros.AsNoTracking().SingleAsync(r=>r.Id==riesgo.Id);
  string V(CalRegistro r)=>Convert.ToBase64String(r.Version);
  Task<HttpResponseMessage> Post(string action,Dictionary<string,string> x)=>post("/Calidad/Riesgos/"+action+"/"+riesgo.Id,x,"/Calidad/Panel");
  check((await admin.GetAsync("/Calidad/Integracion")).StatusCode==HttpStatusCode.OK,"Control integrado consulta fuentes reales autorizadas");
  check((await admin.GetAsync("/Calidad/Agenda")).StatusCode==HttpStatusCode.OK,"Agenda de compromisos disponible");
  check((await admin.GetAsync("/Calidad/Riesgos/Vincular/"+riesgo.Id+"?fuente=calidad&buscar="+tag)).StatusCode==HttpStatusCode.OK,"Buscador de orígenes autorizados");
  check((await Post("AgregarVinculo",new(){["fuente"]="sst",["origenId"]="1",["justificacion"]="Prueba",["version"]=V(riesgo)})).StatusCode==HttpStatusCode.NotFound,"Fuente fuera del catálogo rechazada");
  check((await Post("AgregarVinculo",new(){["fuente"]="calidad",["origenId"]=riesgo.Id.ToString(),["justificacion"]="Prueba",["version"]=V(riesgo)})).StatusCode==HttpStatusCode.BadRequest,"Autovínculo rechazado");
  var values=new Dictionary<string,string>{["fuente"]="calidad",["origenId"]=doc.Id.ToString(),["justificacion"]="Fuente de prueba para verificar trazabilidad",["version"]=V(riesgo)};
  check((await Post("AgregarVinculo",values)).StatusCode==HttpStatusCode.Redirect,"Vínculo persistido con historial y control de versión");
  var stale=V(riesgo);riesgo=await Actual();values["version"]=V(riesgo);check((await Post("AgregarVinculo",values)).StatusCode==HttpStatusCode.BadRequest,"Vínculo activo duplicado rechazado");
  var vinculo=await db.CalVinculos.AsNoTracking().SingleAsync(x=>x.RegistroId==riesgo.Id&&!x.Retirado);
  check((await Post("RetirarVinculo",new(){["vinculoId"]=vinculo.Id.ToString(),["motivo"]="Corrección de referencia",["version"]=stale})).StatusCode==HttpStatusCode.Conflict,"Vínculo respeta concurrencia del expediente");
  check((await Post("RetirarVinculo",new(){["vinculoId"]=vinculo.Id.ToString(),["motivo"]="Corrección de referencia",["version"]=V(riesgo)})).StatusCode==HttpStatusCode.Redirect,"Retiro conserva el vínculo y el motivo");
  check(await db.CalVinculos.AnyAsync(x=>x.Id==vinculo.Id&&x.Retirado&&x.RetiradoPor!=null&&x.RetiradoEn!=null),"Trazabilidad de retiro persistente");
  riesgo=await Actual();values["version"]=V(riesgo);check((await Post("AgregarVinculo",values)).StatusCode==HttpStatusCode.Redirect,"Nuevo vínculo permitido tras retiro con historia conservada");
  var man=await admin.GetAsync("/Calidad/Documentacion");check(man.StatusCode==HttpStatusCode.OK&&(await man.Content.ReadAsStringAsync()).Contains("30 de 30"),"Manual de 30 guías disponible");
  foreach(var t in DocumentacionCalidad.Temas())check((await admin.GetAsync("/Calidad/Documentacion/Tema/"+t.Id)).StatusCode==HttpStatusCode.OK,"Guía renderizada: "+t.Id);
  check((await admin.GetAsync("/Calidad/Documentacion?grupo=inexistente")).StatusCode==HttpStatusCode.BadRequest,"Filtro de manual inválido rechazado");
  check((await admin.GetAsync("/Calidad/Documentacion/Tema/inexistente")).StatusCode==HttpStatusCode.NotFound,"Tema inexistente devuelve 404");
  var output=Path.Combine(root,"artifacts","calidad-integral");Directory.CreateDirectory(output);
  foreach(var (url,file) in new[]{("/Calidad/Documentacion/Imprimir?pdf=1&descargar=1","Manual-Calidad.pdf"),("/Calidad/Documentacion/Imprimir?tema=continuidad&pdf=1&descargar=1","Guia-Continuidad.pdf"),("/Calidad/Riesgos/Expediente/"+riesgo.Id+"?pdf=1&descargar=1","Expediente-Prueba.pdf")})
  {
   var pdf=await admin.GetAsync(url);var bytes=await pdf.Content.ReadAsByteArrayAsync();
   check(pdf.StatusCode==HttpStatusCode.OK&&pdf.Content.Headers.ContentType?.MediaType=="application/pdf"&&pdf.Content.Headers.ContentDisposition?.DispositionType=="attachment"&&bytes.AsSpan().StartsWith("%PDF-"u8),"Descarga PDF real: "+file);
   await File.WriteAllBytesAsync(Path.Combine(output,file),bytes);
  }
  foreach(var tipo in new[]{"hallazgos","cambios","continuidad","direccion"})
  {
   var r=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Codigo==tag+"-"+tipo);r.CargarCampos();
   var faltante=tipo switch{"hallazgos"=>"eficacia","cambios"=>"resultado","continuidad"=>"resultado",_=>"evaluacion"};r.Campos[faltante]="";
   // Se elimina solo el resultado de cierre: los campos de creación siguen siendo válidos.
   db.ChangeTracker.Clear();var entidad=await db.CalRegistros.SingleAsync(x=>x.Id==r.Id);entidad.DatosJson=JsonSerializer.Serialize(r.Campos);entidad.Estado="En revisión";await db.SaveChangesAsync();
   check((await post("/Calidad/"+char.ToUpperInvariant(tipo[0])+tipo[1..]+"/Cerrar/"+r.Id,new(){["nota"]="Cierre incompleto",["version"]=V(entidad)},"/Calidad/Panel")).StatusCode==HttpStatusCode.BadRequest,"Cierre bloqueado sin resultado: "+tipo);
  }
 }
}
