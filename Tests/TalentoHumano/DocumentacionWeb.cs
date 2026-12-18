using System.Net;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 public async Task DocumentacionWeb()
 {
  await Redirigir(await Login(Admin,"admin"),"Acceso autenticado al manual");
  var index=await Admin.GetAsync("/TalentoHumano/Documentacion");
  var html=await Html(index);
  Check(index.StatusCode==HttpStatusCode.OK&&html.Contains("41 de 41")&&html.Contains("Descargar PDF"),"Índice completo, navegación y descarga disponibles");
  foreach(var t in DocumentacionTalentoHumano.Temas())
  {
   var r=await Admin.GetAsync("/TalentoHumano/Documentacion/Tema/"+t.Id);
   Check(r.StatusCode==HttpStatusCode.OK&&(await Html(r)).Contains(t.Titulo),"Guía individual renderizada: "+t.Id);
  }
  var search=await Admin.GetAsync("/TalentoHumano/Documentacion?q=reinduccion");
  Check(search.StatusCode==HttpStatusCode.OK&&(await Html(search)).Contains("Inducción"),"Búsqueda del manual renderizada");
  Check((await Admin.GetAsync("/TalentoHumano/Documentacion/Tema/inexistente")).StatusCode==HttpStatusCode.NotFound,"Tema inexistente devuelve 404");
  Check((await Admin.GetAsync("/TalentoHumano/Documentacion?grupo=inexistente")).StatusCode==HttpStatusCode.BadRequest,"Grupo inválido devuelve 400");
  var filtered=await Admin.GetAsync("/TalentoHumano/Documentacion/Imprimir?colaborador=true");
  Check(filtered.StatusCode==HttpStatusCode.OK&&(await Html(filtered)).Contains("Interés del colaborador"),"Vista de impresión filtrada");
  var pdf=await Admin.GetAsync("/TalentoHumano/Documentacion/Imprimir?tema=contratos&pdf=1&descargar=1");
  Check(pdf.StatusCode==HttpStatusCode.OK&&pdf.Content.Headers.ContentType?.MediaType=="application/pdf"&&pdf.Content.Headers.ContentDisposition?.DispositionType=="attachment"&&(await pdf.Content.ReadAsByteArrayAsync()).AsSpan().StartsWith("%PDF-"u8),"Descarga PDF por HTTP con autenticación y permiso de impresión");
  Console.WriteLine("RESULTADO: las 41 guías, búsqueda, filtros, errores y descarga real aprobados.");
 }
}
