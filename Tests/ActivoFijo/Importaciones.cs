using System.IO.Compression;
using System.Net;
using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 private static byte[] Libro(byte[] plantilla,List<Dictionary<string,string>> filas,string[]? columnas=null)
 {
  columnas??=ImportacionActivoService.Columnas;using var mem=new MemoryStream();mem.Write(plantilla);mem.Position=0;using(var zip=new ZipArchive(mem,ZipArchiveMode.Update,true))
  {
   XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";var entry=zip.GetEntry("xl/worksheets/sheet1.xml")!;XDocument xml;using(var stream=entry.Open())xml=XDocument.Load(stream);var data=xml.Root!.Element(ns+"sheetData")!;data.Elements(ns+"row").Where(r=>(int)r.Attribute("r")!>=9).Remove();
   string Col(int n){var s="";do{s=(char)('A'+n%26)+s;n=n/26-1;}while(n>=0);return s;}int line=9;foreach(var f in filas){var row=new XElement(ns+"row",new XAttribute("r",line));for(int col=0;col<columnas.Length;col++){var val=f.GetValueOrDefault(columnas[col],"");row.Add(new XElement(ns+"c",new XAttribute("r",Col(col)+line),new XAttribute("t","inlineStr"),new XElement(ns+"is",new XElement(ns+"t",val))));}data.Add(row);line++;}entry.Delete();using var target=zip.CreateEntry("xl/worksheets/sheet1.xml").Open();xml.Save(target);
  }return mem.ToArray();
 }
 private async Task<Guid> Subir(byte[] bytes)
 {
  using var form=new MultipartFormDataContent();form.Add(new StringContent(Input(await Get("/ActivoFijo/Importaciones"),"__RequestVerificationToken")),"__RequestVerificationToken");form.Add(new ByteArrayContent(bytes),"archivo","Prueba-"+Tag+".xlsx");var r=await A.PostAsync("/ActivoFijo/Importaciones/Previa",form);await Redirect(r,"Validación de Excel");var location=r.Headers.Location!.ToString();return Guid.Parse(location.Split('/').Last().Split('?').Last().Replace("id=",""));
 }
 private async Task Importaciones()
 {
  var plantilla=await A.GetByteArrayAsync("/ActivoFijo/Importaciones/Plantilla");Check(plantilla[0]=='P'&&plantilla[1]=='K',"Plantilla XLSX descargable");var refs=await A.GetByteArrayAsync("/ActivoFijo/Importaciones/Referencias");Check(refs[0]=='P',"Referencias de catálogos descargables");
  Dictionary<string,string> Datos(string sufijo)=>new(){["Nombre"]=Prefix+" masivo "+sufijo,["Marca"]="Prueba",["Modelo"]="Masivo",["Serie"]=Prefix+sufijo,["CategoriaId"]=Categoria.ToString(),["UbicacionId"]=U1.ToString(),["Costo"]="1250000.25",["VidaUtilMeses"]="48"};
  var f=Datos("error");f["Ip"]="999.1.2.3";var id=await Subir(Libro(plantilla,[f]));Check((await Get("/ActivoFijo/Importaciones/Previa/"+id)).Contains("IP"),"Vista previa muestra errores de datos");await Post("/ActivoFijo/Importaciones/Confirmar",new(){["id"]=id.ToString()});Check(!await Db.AfEquipos.AnyAsync(e=>e.Nombre==Prefix+" masivo error"),"Excel inválido no crea activos");
  var bytes=Libro(plantilla,Enumerable.Range(1,25).Select(n=>Datos(n.ToString())).ToList());id=await Subir(bytes);await Post("/ActivoFijo/Importaciones/Confirmar",new(){["id"]=id.ToString()});Check(await Db.AfEquipos.CountAsync(e=>e.Nombre.StartsWith(Prefix+" masivo "))==25,"Carga masiva de 25 equipos con códigos automáticos");await Post("/ActivoFijo/Importaciones/Confirmar",new(){["id"]=id.ToString()});Check(await Db.AfEquipos.CountAsync(e=>e.Nombre.StartsWith(Prefix+" masivo "))==25,"Confirmación no permite duplicar el lote");var other=await B.GetAsync("/ActivoFijo/Importaciones/Previa/"+id);Check(other.StatusCode!=HttpStatusCode.OK,"Vista previa protegida por rol");
 }
}
