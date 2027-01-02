using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public class ExcelThService(ArchivoThService archivos)
{
 private static readonly XNamespace S="http://schemas.openxmlformats.org/spreadsheetml/2006/main",R="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
 public List<(int Fila,Dictionary<string,string> Valores)> Leer(byte[] bytes,string[]? columnas=null)
 {
  using var zip=ArchivoThService.AbrirExcel(bytes);var wb=zip.GetEntry("xl/workbook.xml")??throw new ReglaThException("Falta el libro de Excel.");
  var workbook=ArchivoThService.XmlSeguro(wb);var sheet=workbook.Descendants(S+"sheet").FirstOrDefault()??throw new ReglaThException("El libro no contiene hojas.");
  var rels=ArchivoThService.XmlSeguro(zip.GetEntry("xl/_rels/workbook.xml.rels")??throw new ReglaThException("No se encontraron las hojas."));
  var target=(string?)rels.Descendants().FirstOrDefault(e=>(string?)e.Attribute("Id")== (string?)sheet.Attribute(R+"id"))?.Attribute("Target");
  if(target==null||target.Contains(".."))throw new ReglaThException("La hoja no tiene una relación válida.");
  var path=target.StartsWith('/')?target.TrimStart('/'):"xl/"+target;var xml=ArchivoThService.XmlSeguro(zip.GetEntry(path)??throw new ReglaThException("No se encontró la primera hoja."));
  if(xml.Descendants(S+"f").Any())throw new ReglaThException("La importación no admite fórmulas. Pega los datos como valores.");
  var shared=zip.GetEntry("xl/sharedStrings.xml");var strings=shared==null?[]:ArchivoThService.XmlSeguro(shared).Descendants(S+"si").Select(e=>string.Concat(e.Descendants(S+"t").Select(x=>x.Value))).ToList();
  if(strings.Count>50000)throw new ReglaThException("El archivo contiene demasiados textos.");
  bool base1904=(string?)workbook.Root?.Element(S+"workbookPr")?.Attribute("date1904") is "1" or "true";
  var requeridos=columnas??["TIPOIDENTIFICACION","NUMEROIDENTIFICACION","INICIO","FIN","MOTIVO","HORAS","OBSERVACION"];
  Dictionary<int,string>? headers=null;var result=new List<(int,Dictionary<string,string>)>();int seen=0;
  foreach(var row in xml.Descendants(S+"row"))
  {
   seen++;if(seen>1100)throw new ReglaThException("La carga admite hasta 1000 registros por archivo.");
   var values=new Dictionary<int,(string Valor,bool Numero)>();
   foreach(var c in row.Elements(S+"c"))
   {
    var reference=(string?)c.Attribute("r")??"";var letters=new string(reference.TakeWhile(char.IsLetter).ToArray());int col=0;foreach(var letter in letters)col=col*26+(char.ToUpperInvariant(letter)-'A'+1);if(col<1||col>100)continue;
    var type=(string?)c.Attribute("t");var value=type=="inlineStr"?string.Concat(c.Descendants(S+"t").Select(x=>x.Value)):c.Element(S+"v")?.Value??"";
    if(type=="s"){if(!int.TryParse(value,out var index)||index<0||index>=strings.Count)throw new ReglaThException("La tabla de textos está dañada.");value=strings[index];}
    values[col]=(value.Trim(),type==null||type=="n");
   }
   if(headers==null)
   {
    var names=values.ToDictionary(p=>p.Key,p=>RelojTh.Normalizar(p.Value.Valor).Replace(" ","").Replace("_",""));
    if(requeridos.All(n=>names.Values.Contains(n))){if(names.Values.Where(requeridos.Contains).GroupBy(n=>n).Any(g=>g.Count()>1))throw new ReglaThException("La plantilla contiene encabezados duplicados.");headers=names.Where(p=>requeridos.Contains(p.Value)).ToDictionary();}
    else if(seen>50)throw new ReglaThException("No se encontraron las columnas de la plantilla.");
    continue;
   }
   var record=new Dictionary<string,string>();
   foreach(var h in headers)
   {
    var cell=values.GetValueOrDefault(h.Key);var value=cell.Valor??"";
    if(h.Value is "INICIO" or "FIN" or "FECHAINGRESO" or "FECHANACIMIENTO"&&cell.Numero&&double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var serial)&&serial>=2&&serial<2958466)
    {try{value=(base1904?new DateTime(1904,1,1).AddDays(serial):DateTime.FromOADate(serial)).ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture);}catch(ArgumentException){throw new ReglaThException("Una fecha de Excel está fuera de rango.");}}
    record[h.Value]=value;
   }
   if(record.Values.All(string.IsNullOrWhiteSpace))continue;
   if(result.Count>=1000)throw new ReglaThException("La carga admite hasta 1000 registros por archivo.");
   result.Add((int.TryParse((string?)row.Attribute("r"),out var number)?number:seen,record));
  }
  if(headers==null||result.Count==0)throw new ReglaThException("No hay datos para importar. Usa la plantilla y completa al menos una fila.");return result;
 }
 private static string Texto(string? value)=>new((value??"").Where(c=>c>=32||c is '\t' or '\n' or '\r').Take(32767).ToArray());
 private static string Columna(int index){var name="";do{name=(char)('A'+index%26)+name;index=index/26-1;}while(index>=0);return name;}
 public async Task<byte[]> Crear(ReporteInstitucional reporte,bool plantilla=false,bool columnasTexto=false)
 {
  if(reporte.Filas.Count>10000)throw new ReglaThException("Refina el período antes de exportar más de 10000 filas.");
  var logo=await archivos.Logo(reporte.Institucion.Logo);using var output=new MemoryStream();
  using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true))
  {
   void Xml(string name,XDocument doc){var e=zip.CreateEntry(name,CompressionLevel.Fastest);using var stream=e.Open();using var writer=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=false});doc.Save(writer);}
   XElement Cell(int r,int c,string? text,int style=0,bool number=false)=>new(S+"c",new XAttribute("r",Columna(c)+r),new XAttribute("s",style),number?null:new XAttribute("t","inlineStr"),number?new XElement(S+"v",text):new XElement(S+"is",new XElement(S+"t",new XAttribute(XNamespace.Xml+"space","preserve"),Texto(text))));
   var data=new XElement(S+"sheetData");var institution=reporte.Institucion;int width=Math.Max(7,reporte.Columnas.Count);
   var lines=new[]{institution.Nombre,$"NIT: {institution.Nit??"Sin registrar"} · Código prestador: {institution.CodigoPrestador??"Sin registrar"}",$"Dirección: {institution.Direccion??""}",$"Teléfono: {institution.Telefono??""} · Página web: {institution.Web??""} · Correo: {institution.Email??""}",reporte.Titulo,reporte.Subtitulo??"",$"Generado: {RelojTh.Fecha(reporte.Fecha)} · {reporte.Usuario}"};
   for(int i=0;i<lines.Length;i++)data.Add(new XElement(S+"row",new XAttribute("r",i+1),new XAttribute("ht",Math.Clamp((lines[i].Length/100+1)*20,i==0?30:20,80)),new XAttribute("customHeight",1),Cell(i+1,1,lines[i],i is 0 or 4?1:0)));
   if(logo==null)data.Element(S+"row")!.AddFirst(Cell(1,0,"Logo no registrado",0));
   data.Add(new XElement(S+"row",new XAttribute("r",8),new XAttribute("ht",26),new XAttribute("customHeight",1),reporte.Columnas.Select((c,i)=>Cell(8,i,c,2))));
   int row=9;foreach(var line in reporte.Filas){var fila=row-9;data.Add(new XElement(S+"row",new XAttribute("r",row),line.Select((value,col)=>{var marcada=reporte.Resaltadas.Contains((fila,col));if(reporte.Numericas.Contains(col)&&decimal.TryParse(value,NumberStyles.Number,CultureInfo.InvariantCulture,out var n))return Cell(row,col,value,marcada?7:n==decimal.Truncate(n)?6:4,true);if(marcada)return Cell(row,col,value,8);bool number=col<reporte.Columnas.Count&&new[]{"HORAS","PUNTAJE","VOTOS","CANTIDAD","PORCENTAJE"}.Any(n=>RelojTh.Normalizar(reporte.Columnas[col]).Contains(n))&&decimal.TryParse(value,NumberStyles.Number,CultureInfo.InvariantCulture,out _);return Cell(row,col,value,number?4:0,number);})));row++;}
   if(plantilla)data.Add(new XElement(S+"row",new XAttribute("r",9),Enumerable.Range(0,reporte.Columnas.Count).Select(c=>Cell(9,c,"",columnasTexto?5:c is 2 or 3?3:c==1?5:c==5?4:0))));
   var merges=new XElement(S+"mergeCells",new XAttribute("count",7),Enumerable.Range(1,7).Select(r=>new XElement(S+"mergeCell",new XAttribute("ref",$"B{r}:{Columna(width-1)}{r}"))));
   var finalDatos=Math.Max(9,row-1);row=Math.Max(10,row+1);
   foreach(var nota in reporte.Parrafos.Concat(string.IsNullOrEmpty(reporte.Nota)?[]:new[]{reporte.Nota}))
   {
    data.Add(new XElement(S+"row",new XAttribute("r",row),new XAttribute("ht",Math.Clamp((nota.Length/100+1)*18,24,100)),new XAttribute("customHeight",1),Cell(row,0,nota)));
    merges.Add(new XElement(S+"mergeCell",new XAttribute("ref",$"A{row}:{Columna(width-1)}{row}")));row++;
   }
   merges.SetAttributeValue("count",merges.Elements().Count());
   var worksheet=new XDocument(new XElement(S+"worksheet",new XAttribute(XNamespace.Xmlns+"r",R),new XElement(S+"sheetViews",new XElement(S+"sheetView",new XAttribute("workbookViewId",0),new XElement(S+"pane",new XAttribute("ySplit",8),new XAttribute("topLeftCell","A9"),new XAttribute("activePane","bottomLeft"),new XAttribute("state","frozen")))),new XElement(S+"cols",Enumerable.Range(0,width).Select(c=>new XElement(S+"col",new XAttribute("min",c+1),new XAttribute("max",c+1),new XAttribute("width",c is 2 or 3?24:25),new XAttribute("customWidth",1)))),data,new XElement(S+"autoFilter",new XAttribute("ref",$"A8:{Columna(width-1)}{finalDatos}")),merges,new XElement(S+"printOptions",new XAttribute("horizontalCentered",1)),new XElement(S+"pageMargins",new XAttribute("left",.3),new XAttribute("right",.3),new XAttribute("top",.4),new XAttribute("bottom",.4),new XAttribute("header",.2),new XAttribute("footer",.2)),new XElement(S+"pageSetup",new XAttribute("paperSize",9),new XAttribute("orientation","landscape"),new XAttribute("fitToWidth",1),new XAttribute("fitToHeight",0)),logo==null?null:new XElement(S+"drawing",new XAttribute(R+"id","rIdDrawing"))));
   Xml("xl/worksheets/sheet1.xml",worksheet);
   var relNs=(XNamespace)"http://schemas.openxmlformats.org/package/2006/relationships";
   XElement Rel(string id,string type,string target)=>new(relNs+"Relationship",new XAttribute("Id",id),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/"+type),new XAttribute("Target",target));
   Xml("_rels/.rels",new(new XElement(relNs+"Relationships",Rel("rId1","officeDocument","xl/workbook.xml"))));
   Xml("xl/workbook.xml",new(new XElement(S+"workbook",new XAttribute(XNamespace.Xmlns+"r",R),new XElement(S+"sheets",new XElement(S+"sheet",new XAttribute("name","Datos"),new XAttribute("sheetId",1),new XAttribute(R+"id","rId1"))),new XElement(S+"definedNames",new XElement(S+"definedName",new XAttribute("name","_xlnm.Print_Titles"),new XAttribute("localSheetId",0),"'Datos'!$1:$8")))));
   Xml("xl/_rels/workbook.xml.rels",new(new XElement(relNs+"Relationships",Rel("rId1","worksheet","worksheets/sheet1.xml"),Rel("rId2","styles","styles.xml"))));
   var rgb=System.Text.RegularExpressions.Regex.IsMatch(institution.ColorPrimario,"^#[a-fA-F0-9]{6}$")?institution.ColorPrimario[1..]:"176B87";
   Xml("xl/styles.xml",XDocument.Parse($"<styleSheet xmlns='{S}'><numFmts count='1'><numFmt numFmtId='164' formatCode='yyyy-mm-dd hh:mm'/></numFmts><fonts count='3'><font><sz val='11'/><name val='Calibri'/></font><font><b/><sz val='14'/><name val='Calibri'/></font><font><b/><color rgb='FFFFFFFF'/><sz val='11'/><name val='Calibri'/></font></fonts><fills count='4'><fill><patternFill patternType='none'/></fill><fill><patternFill patternType='gray125'/></fill><fill><patternFill patternType='solid'><fgColor rgb='FF{rgb}'/><bgColor indexed='64'/></patternFill></fill><fill><patternFill patternType='solid'><fgColor rgb='FFFFE08A'/><bgColor indexed='64'/></patternFill></fill></fills><borders count='1'><border/></borders><cellStyleXfs count='1'><xf numFmtId='0' fontId='0' fillId='0' borderId='0'/></cellStyleXfs><cellXfs count='9'><xf numFmtId='0' fontId='0' fillId='0' borderId='0' xfId='0'><alignment vertical='center' wrapText='1'/></xf><xf numFmtId='0' fontId='1' fillId='0' borderId='0' xfId='0'><alignment wrapText='1'/></xf><xf numFmtId='0' fontId='2' fillId='2' borderId='0' xfId='0'><alignment vertical='center' wrapText='1'/></xf><xf numFmtId='164' fontId='0' fillId='0' borderId='0' xfId='0' applyNumberFormat='1'/><xf numFmtId='2' fontId='0' fillId='0' borderId='0' xfId='0' applyNumberFormat='1'/><xf numFmtId='49' fontId='0' fillId='0' borderId='0' xfId='0' applyNumberFormat='1'/><xf numFmtId='3' fontId='0' fillId='0' borderId='0' xfId='0' applyNumberFormat='1'/><xf numFmtId='3' fontId='0' fillId='3' borderId='0' xfId='0' applyNumberFormat='1' applyFill='1'/><xf numFmtId='0' fontId='0' fillId='3' borderId='0' xfId='0' applyFill='1'><alignment vertical='center' wrapText='1'/></xf></cellXfs><cellStyles count='1'><cellStyle name='Normal' xfId='0' builtinId='0'/></cellStyles></styleSheet>"));
   var ct=(XNamespace)"http://schemas.openxmlformats.org/package/2006/content-types";
   XElement Override(string part,string type)=>new(ct+"Override",new XAttribute("PartName","/"+part),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml."+type+"+xml"));
   var types=new XElement(ct+"Types",new XElement(ct+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),new XElement(ct+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),Override("xl/workbook.xml","sheet.main"),Override("xl/worksheets/sheet1.xml","worksheet"),Override("xl/styles.xml","styles"));
   if(logo!=null)
   {
    var ext=logo.Value.Extension.TrimStart('.');var content=ext=="svg"?"image/svg+xml":ext=="png"?"image/png":"image/jpeg";
    types.Add(new XElement(ct+"Default",new XAttribute("Extension",ext),new XAttribute("ContentType",content)),new XElement(ct+"Override",new XAttribute("PartName","/xl/drawings/drawing1.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.drawing+xml")));
    var image=zip.CreateEntry("xl/media/logo."+ext,CompressionLevel.NoCompression);using(var stream=image.Open())stream.Write(logo.Value.Bytes);
    Xml("xl/worksheets/_rels/sheet1.xml.rels",new(new XElement(relNs+"Relationships",Rel("rIdDrawing","drawing","../drawings/drawing1.xml"))));
    Xml("xl/drawings/_rels/drawing1.xml.rels",new(new XElement(relNs+"Relationships",Rel("rIdLogo","image","../media/logo."+ext))));
    XNamespace xdr="http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing",a="http://schemas.openxmlformats.org/drawingml/2006/main",asvg="http://schemas.microsoft.com/office/drawing/2016/SVG/main";
    var blip=new XElement(a+"blip",ext=="svg"?new XElement(a+"extLst",new XElement(a+"ext",new XAttribute("uri","{96DAC541-7B7A-43D3-8B79-37D633B846F1}"),new XElement(asvg+"svgBlip",new XAttribute(R+"embed","rIdLogo")))):new XAttribute(R+"embed","rIdLogo"));
    Xml("xl/drawings/drawing1.xml",new(new XElement(xdr+"wsDr",new XAttribute(XNamespace.Xmlns+"a",a),new XAttribute(XNamespace.Xmlns+"r",R),new XElement(xdr+"oneCellAnchor",new XElement(xdr+"from",new XElement(xdr+"col",0),new XElement(xdr+"colOff",50000),new XElement(xdr+"row",0),new XElement(xdr+"rowOff",50000)),new XElement(xdr+"ext",new XAttribute("cx",1100000),new XAttribute("cy",1000000)),new XElement(xdr+"pic",new XElement(xdr+"nvPicPr",new XElement(xdr+"cNvPr",new XAttribute("id",1),new XAttribute("name","Logo institucional")),new XElement(xdr+"cNvPicPr",new XElement(a+"picLocks",new XAttribute("noChangeAspect",1)))),new XElement(xdr+"blipFill",blip,new XElement(a+"stretch",new XElement(a+"fillRect"))),new XElement(xdr+"spPr",new XElement(a+"prstGeom",new XAttribute("prst","rect"),new XElement(a+"avLst")))),new XElement(xdr+"clientData")))));
   }
   Xml("[Content_Types].xml",new(types));
  }
  return output.ToArray();
 }
}

