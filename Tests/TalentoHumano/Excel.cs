using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 public async Task Excel()
 {
  var response=await Admin.GetAsync("/TalentoHumano/Ausentismo/Plantilla");Check(response.StatusCode==HttpStatusCode.OK,"Plantilla XLSX descargable");var template=await response.Content.ReadAsByteArrayAsync();
  using(var zip=new ZipArchive(new MemoryStream(template))){var text=ArchivoThService.XmlSeguro(zip.GetEntry("xl/worksheets/sheet1.xml")!).ToString();Check(text.Contains(Identity["Nombre"])&&text.Contains(Identity["CodigoPrestador"])&&text.Contains(Identity["Direccion"])&&zip.GetEntry("xl/media/logo.png")!=null,"Excel incorpora datos institucionales y logo embebido");}
  byte[] Libro(string document,bool formula=false)
  {
   using var ms=new MemoryStream();ms.Write(template);ms.Position=0;using(var z=new ZipArchive(ms,ZipArchiveMode.Update,true))
   {
    var entry=z.GetEntry("xl/worksheets/sheet1.xml")!;var doc=ArchivoThService.XmlSeguro(entry);XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";var data=doc.Root!.Element(ns+"sheetData")!;data.Elements(ns+"row").Where(r=>(int?)r.Attribute("r")>=9).Remove();
    var ini=Hoy.AddDays(4).ToDateTime(new TimeOnly(8,0));var values=new[]{"CC",document,ini.ToString("yyyy-MM-dd HH:mm"),ini.AddHours(3).ToString("yyyy-MM-dd HH:mm"),"PERMISO","3",Prefix};var row=new XElement(ns+"row",new XAttribute("r",9));
    for(int n=0;n<values.Length;n++){var cell=new XElement(ns+"c",new XAttribute("r",((char)('A'+n)).ToString()+"9"),new XAttribute("t","inlineStr"),new XElement(ns+"is",new XElement(ns+"t",values[n])));if(formula&&n==5)cell.Add(new XElement(ns+"f","1+1"));row.Add(cell);}data.Add(row);entry.Delete();using var s=z.CreateEntry("xl/worksheets/sheet1.xml").Open();doc.Save(s);
   }return ms.ToArray();
  }
  var invalid=await Upload(Admin,"/TalentoHumano/Ausentismo/Importar",new(),Libro("NO_EXISTE"),"errores.xlsx","archivo");await Redirigir(invalid,"Archivo inválido llega a vista previa sin insertar novedades");var invalidId=Guid.Parse(Regex.Match(invalid.Headers.Location!.ToString(),@"[a-f0-9-]{36}").Value);Importaciones.Add(invalidId);Check(WebUtility.HtmlDecode(await Admin.GetStringAsync(invalid.Headers.Location)).Contains("No existe un colaborador"),"Vista previa identifica errores por fila");
  var formula=await Upload(Admin,"/TalentoHumano/Ausentismo/Importar",new(),Libro(DocB,true),"formulas.xlsx","archivo");Check(formula.StatusCode==HttpStatusCode.OK&&(await Html(formula)).Contains("no admite fórmulas"),"Excel con fórmulas rechazado");
  var valid=await Upload(Admin,"/TalentoHumano/Ausentismo/Importar",new(),Libro(DocB),"novedades.xlsx","archivo");await Redirigir(valid,"Archivo válido previsualizado");var id=Guid.Parse(Regex.Match(valid.Headers.Location!.ToString(),@"[a-f0-9-]{36}").Value);Importaciones.Add(id);
  await Redirigir(await Post(Admin,"/TalentoHumano/Ausentismo/Confirmar",new(){["id"]=id.ToString()}),"Importación confirmada de forma atómica");Check(await Db.ThAusencias.CountAsync(x=>x.ImportacionId==id)==1,"Una fila insertada en el lote");await Post(Admin,"/TalentoHumano/Ausentismo/Confirmar",new(){["id"]=id.ToString()});Check(await Db.ThAusencias.CountAsync(x=>x.ImportacionId==id)==1,"Repetir confirmación no duplica datos");await Redirigir(await Post(Admin,"/TalentoHumano/Ausentismo/AprobarLote",new(){["id"]=id.ToString()}),"Aprobación de lote disponible");
 }
}
