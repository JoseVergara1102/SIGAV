using System.Data;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;
using Sigav.Services.Contabilidad;

// Facturas inventadas. Solo se ejecuta sobre la copia (localdb)\SigavEnsayo.
static class XmlRadian
{
 const string Ns="xmlns:cac=\"urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2\" xmlns:cbc=\"urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2\"";
 public static string Cufe(int n)=>n.ToString("x").PadLeft(96,'a');
 static string Parte(string rol,string nit,string nombre)=>$"<cac:Accounting{rol}Party><cac:Party><cac:PhysicalLocation><cac:Address><cbc:CityName>Medellín</cbc:CityName></cac:Address></cac:PhysicalLocation><cac:PartyTaxScheme><cbc:RegistrationName>{nombre}</cbc:RegistrationName><cbc:CompanyID schemeID=\"9\">{nit}</cbc:CompanyID></cac:PartyTaxScheme><cac:Contact><cbc:ElectronicMail>facturas@ejemplo.test</cbc:ElectronicMail></cac:Contact></cac:Party></cac:Accounting{rol}Party>";
 public static string Factura(int n,string empresa,string numero,string clase="Invoice",string? afecta=null,string nit="900111222",string total="1190.00")
 {
  var linea=clase=="Invoice"?"Invoice":"CreditNote";var cant=clase=="Invoice"?"Invoiced":"Credited";
  string L(int i,string d,string c,string p,string v)=>$"<cac:{linea}Line><cbc:ID>{i}</cbc:ID><cbc:{cant}Quantity unitCode=\"94\">{c}</cbc:{cant}Quantity><cbc:LineExtensionAmount currencyID=\"COP\">{v}</cbc:LineExtensionAmount><cac:TaxTotal><cac:TaxSubtotal><cac:TaxCategory><cbc:Percent>19.00</cbc:Percent><cac:TaxScheme><cbc:ID>01</cbc:ID></cac:TaxScheme></cac:TaxCategory></cac:TaxSubtotal></cac:TaxTotal><cac:Item><cbc:Description>{d}</cbc:Description><cac:SellersItemIdentification><cbc:ID>A{i}</cbc:ID></cac:SellersItemIdentification></cac:Item><cac:Price><cbc:PriceAmount currencyID=\"COP\">{p}</cbc:PriceAmount></cac:Price></cac:{linea}Line>";
  return $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"no\"?><{clase} xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:{clase}-2\" {Ns}><cbc:ID>{numero}</cbc:ID><cbc:UUID schemeName=\"CUFE-SHA384\">{Cufe(n).ToUpperInvariant()}</cbc:UUID><cbc:IssueDate>2026-12-20</cbc:IssueDate><cbc:IssueTime>08:15:00-05:00</cbc:IssueTime>{(clase=="Invoice"?"<cbc:DueDate>2027-01-19</cbc:DueDate><cbc:InvoiceTypeCode>01</cbc:InvoiceTypeCode>":"")}<cbc:Note>Entrega en farmacia</cbc:Note><cbc:DocumentCurrencyCode>COP</cbc:DocumentCurrencyCode><cac:OrderReference><cbc:ID>OC-77</cbc:ID></cac:OrderReference>{(afecta==null?"":$"<cac:BillingReference><cac:InvoiceDocumentReference><cbc:ID>{afecta}</cbc:ID><cbc:UUID>{Cufe(1)}</cbc:UUID></cac:InvoiceDocumentReference></cac:BillingReference>")}{Parte("Supplier",nit,"Suministros Ñandú &amp; Cía S.A.S.")}{Parte("Customer",empresa,"Clínica")}<cac:PaymentMeans><cbc:ID>2</cbc:ID></cac:PaymentMeans><cac:TaxTotal><cbc:TaxAmount>190.00</cbc:TaxAmount><cac:TaxSubtotal><cbc:TaxableAmount>1000.00</cbc:TaxableAmount><cbc:TaxAmount>190.00</cbc:TaxAmount><cac:TaxCategory><cbc:Percent>19.00</cbc:Percent><cac:TaxScheme><cbc:ID>01</cbc:ID><cbc:Name>IVA</cbc:Name></cac:TaxScheme></cac:TaxCategory></cac:TaxSubtotal></cac:TaxTotal><cac:LegalMonetaryTotal><cbc:LineExtensionAmount>1000.00</cbc:LineExtensionAmount><cbc:PayableAmount>{total}</cbc:PayableAmount></cac:LegalMonetaryTotal>{L(1,"Guante de nitrilo talla M","2.000000","250.00","500.00")}{L(2,"Jeringa 5 ml","100","5","500.00")}</{clase}>";
 }
 public static string Respuesta(int n,string codigo="02")=>$"<?xml version=\"1.0\" encoding=\"utf-8\"?><ApplicationResponse xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2\" {Ns}><cbc:IssueDate>2026-12-20</cbc:IssueDate><cac:DocumentResponse><cac:Response><cbc:ResponseCode>{codigo}</cbc:ResponseCode><cbc:Description>Documento validado por la DIAN</cbc:Description></cac:Response><cac:DocumentReference><cbc:UUID>{Cufe(n)}</cbc:UUID></cac:DocumentReference></cac:DocumentResponse></ApplicationResponse>";
 public static string Contenedor(string doc,string? resp)=>$"\uFEFF<?xml version=\"1.0\" encoding=\"utf-8\"?><AttachedDocument xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:AttachedDocument-2\" {Ns}><cbc:ID>1</cbc:ID><cac:Attachment><cac:ExternalReference><cbc:MimeCode>text/xml</cbc:MimeCode><cbc:Description><![CDATA[{doc}]]></cbc:Description></cac:ExternalReference></cac:Attachment>{(resp==null?"":$"<cac:ParentDocumentLineReference><cac:DocumentReference><cac:Attachment><cac:ExternalReference><cbc:Description><![CDATA[{resp}]]></cbc:Description></cac:ExternalReference></cac:Attachment><cac:ResultOfVerification><cbc:ValidationResultCode>02</cbc:ValidationResultCode></cac:ResultOfVerification></cac:DocumentReference></cac:ParentDocumentLineReference>")}</AttachedDocument>";
 public static byte[] Pdf(string t="a")=>Encoding.Latin1.GetBytes("%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj 2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj 3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 200]>>endobj\ntrailer<</Root 1 0 R>>\n%"+t);
 public static byte[] Zip(params (string,byte[])[] a){using var m=new MemoryStream();using(var z=new ZipArchive(m,ZipArchiveMode.Create,true))foreach(var (n,c) in a){using var s=z.CreateEntry(n).Open();s.Write(c);}return m.ToArray();}
 public static byte[] B(string s)=>Encoding.UTF8.GetBytes(s);
}

// Servidor IMAP mínimo: guarda las órdenes recibidas para demostrar que la lectura no altera el buzón.
sealed class ImapFalso:IDisposable
{
 public record Msj(int Uid,string Asunto,string Archivo,byte[] Contenido,string Fecha="28-Dec-2026 10:00:00 -0500");
 public List<Msj> Mensajes=[];public List<string> Ordenes=[];public int Validez=7;public string Clave="secreta";public int? Falla;
 readonly TcpListener l=new(IPAddress.Loopback,0);public int Puerto=>((IPEndPoint)l.LocalEndpoint).Port;
 public ImapFalso(){l.Start();_=Task.Run(async()=>{while(true){TcpClient c;try{c=await l.AcceptTcpClientAsync();}catch{return;}_=Task.Run(()=>Atender(c));}});}
 public void Dispose()=>l.Stop();
 static byte[] Eml(Msj m)=>Encoding.ASCII.GetBytes($"From: Proveedor <facturas@ejemplo.test>\r\nSubject: {m.Asunto}\r\nMessage-Id: <m{m.Uid}@ejemplo.test>\r\nMIME-Version: 1.0\r\nContent-Type: multipart/mixed; boundary=\"zz\"\r\n\r\n--zz\r\nContent-Type: text/plain\r\n\r\nHola\r\n"+(m.Archivo==""?"":$"--zz\r\nContent-Type: application/octet-stream; name=\"{m.Archivo}\"\r\nContent-Transfer-Encoding: base64\r\nContent-Disposition: attachment; filename=\"{m.Archivo}\"\r\n\r\n{Convert.ToBase64String(m.Contenido,Base64FormattingOptions.InsertLineBreaks)}\r\n")+"--zz--\r\n");
 async Task Atender(TcpClient c)
 {
  try{using var _=c;using var s=c.GetStream();using var r=new StreamReader(s,Encoding.Latin1);async Task W(string t)=>await s.WriteAsync(Encoding.Latin1.GetBytes(t+"\r\n"));
  await W("* OK [CAPABILITY IMAP4rev1] listo");
  while(await r.ReadLineAsync() is string linea)
  {
   var p=linea.Split(' ',3);var tag=p[0];var o=p[1].ToUpperInvariant();var a=p.Length>2?p[2]:"";lock(Ordenes)Ordenes.Add(o=="LOGIN"?"LOGIN":o+" "+a);
   switch(o)
   {
    case "CAPABILITY":await W("* CAPABILITY IMAP4rev1");break;
    case "LOGIN":if(!a.Contains(Clave)){await W(tag+" NO [AUTHENTICATIONFAILED] credenciales");continue;}break;
    case "LIST":if(a.Contains("INBOX"))await W("* LIST (\\HasNoChildren) \"/\" \"INBOX\"");else if(a.Trim()=="\"\" \"\"")await W("* LIST (\\Noselect) \"/\" \"\"");break;
    case "EXAMINE":await W($"* {Mensajes.Count} EXISTS");await W($"* OK [UIDVALIDITY {Validez}] ok");await W("* FLAGS (\\Seen)");await W(tag+" OK [READ-ONLY] listo");continue;
    case "LOGOUT":await W("* BYE");await W(tag+" OK");return;
    case "UID" when a.StartsWith("SEARCH"):
     {var m=Regex.Match(a,@"UID (\d+):");var min=m.Success?long.Parse(m.Groups[1].Value):0;var u=Mensajes.Where(x=>x.Uid>=min).Select(x=>x.Uid).ToList();if(m.Success&&u.Count==0&&Mensajes.Count>0)u.Add(Mensajes[^1].Uid);await W("* SEARCH "+string.Join(' ',u));break;}
    case "UID" when a.StartsWith("FETCH"):
     {
      var ids=new HashSet<int>();foreach(var x in a.Split(' ')[1].Split(',')){var q=x.Split(':');var h=q.Length>1?(q[1]=="*"?int.MaxValue:int.Parse(q[1])):int.Parse(q[0]);foreach(var y in Mensajes.Where(y=>y.Uid>=int.Parse(q[0])&&y.Uid<=h))ids.Add(y.Uid);}
      var mal=false;
      foreach(var (x,i) in Mensajes.Select((x,i)=>(x,i+1)).Where(x=>ids.Contains(x.x.Uid)))
      {
       var e=Eml(x);
       if(a.Contains("BODY.PEEK[]")||a.Contains("BODY[]")){if(Falla==x.Uid){mal=true;continue;}await W($"* {i} FETCH (UID {x.Uid} BODY[] {{{e.Length}}}");await s.WriteAsync(e);await W(")");}
       else{const string t="(\"TEXT\" \"PLAIN\" NIL NIL NIL \"7BIT\" 4 1 NIL NIL NIL NIL)";var adj=x.Archivo==""?"":$"(\"APPLICATION\" \"OCTET-STREAM\" (\"NAME\" \"{x.Archivo}\") NIL NIL \"BASE64\" {x.Contenido.Length} NIL (\"ATTACHMENT\" (\"FILENAME\" \"{x.Archivo}\")) NIL NIL)";await W($"* {i} FETCH (UID {x.Uid} INTERNALDATE \"{x.Fecha}\" RFC822.SIZE {e.Length} ENVELOPE (NIL \"{x.Asunto}\" ((\"Proveedor\" NIL \"facturas\" \"ejemplo.test\")) NIL NIL NIL NIL NIL NIL \"<m{x.Uid}@ejemplo.test>\") BODYSTRUCTURE ({t}{adj} \"MIXED\" (\"BOUNDARY\" \"zz\") NIL NIL NIL))");}
      }
      if(mal){await W(tag+" NO no disponible");continue;}break;
     }
   }
   await W(tag+" OK listo");
  }}catch(Exception ex)when(ex is IOException or ObjectDisposedException){}
 }
}
sealed class ImapSinTls():BuzonImap(NullLogger<BuzonImap>.Instance){protected override SecureSocketOptions Opcion(string s)=>SecureSocketOptions.None;}

// HttpContextAccessor comparte su contexto entre instancias; este siempre está vacío, como en la lectura programada.
sealed class SinUsuario:IHttpContextAccessor{public HttpContext? HttpContext{get=>null;set{}}}

static class PruebasRadian
{
 public const string Cs="Server=(localdb)\\SigavEnsayo;Database=SigavContabilidad;Trusted_Connection=True;TrustServerCertificate=True";
 public static async Task<int> Ejecutar(string root)
 {
  int ok=0,mal=0;void C(bool c,string t){if(c)ok++;else mal++;Console.WriteLine((c?"OK: ":"FALLA: ")+t);}
  await using var cn=new SqlConnection(Cs);await cn.OpenAsync();
  async Task<T> U<T>(string q){await using var x=new SqlCommand(q,cn){CommandTimeout=60};var v=await x.ExecuteScalarAsync();return v is null or DBNull?default!:(T)v;}
  async Task N(string q){await using var x=new SqlCommand(q,cn);await x.ExecuteNonQueryAsync();}
  async Task<string> F(Func<Task> f){try{await f();return "";}catch(ReglaContabilidadException e){return e.Message;}}
  await N("DELETE CnRadianEvento;DELETE CnRadianRecepcionFactura;DELETE CnRadianArchivo;DELETE CnRadianLinea;DELETE CnRadianImpuesto;DELETE CnRadianFactura;DELETE CnRadianRecepcion;DELETE CnRadianBuzon;UPDATE CnTercero SET Identificacion=CONCAT('ZR',Id) WHERE Identificacion='900111222';");
  var corte=await U<long>("SELECT ISNULL(MAX(Id),0) FROM CnAuditoria");
  var admin=await U<int>("SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario='admin'");var empresa=await U<string>("SELECT dbo.fn_Cn_Parametro('EmpresaNit')");
  var acceso=new HttpContextAccessor{HttpContext=new DefaultHttpContext{User=new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier,admin.ToString())]))}};
  await using var db=new SigavContabilidadContext(new DbContextOptionsBuilder<SigavContabilidadContext>().UseSqlServer(Cs).Options);
  var s=new ContabilidadService(db,acceso);var prot=new EphemeralDataProtectionProvider();var rad=new RadianService(s,new ImapSinTls(),prot,NullLogger<RadianService>.Instance);
  byte[] B(string x)=>XmlRadian.B(x);var F1=XmlRadian.Factura(1,empresa,"FE-100");var zip1=XmlRadian.Zip(("ad100.xml",B(XmlRadian.Contenedor(F1,XmlRadian.Respuesta(1)))),("FE100.pdf",XmlRadian.Pdf()));

  // Extractor
  var bomba=XmlRadian.Zip(("gran.xml",new byte[30*1024*1024]));
  C(ExtractorRadian.Cargados([("b.zip",bomba)]) is{Archivos.Count:0,Aviso:not null},"Un ZIP que se infla más de lo permitido no se abre");
  C(ExtractorRadian.Cargados([("d.zip",zip1[..200])]).Aviso!.Contains("dañado"),"Un ZIP dañado se informa");
  C(ExtractorRadian.Cargados([("m.pdf",XmlRadian.Pdf())]) is{Archivos.Count:0,Aviso:null},"Un PDF suelto no es factura electrónica");
  C(ExtractorRadian.Cargados([("f.rar",[1,2,3,4,5])]).Aviso!.Contains("ZIP"),"Un RAR se explica");
  var ani=ExtractorRadian.Cargados([("x.zip",XmlRadian.Zip(("../../a/i.zip",zip1)))]).Archivos;C(ani.Count==2&&ani.All(a=>!a.Nombre.Contains('/')),"Lee un ZIP dentro de otro y descarta las rutas");

  // Carga manual
  var r=await rad.Cargar([("fe100.zip",zip1)]);var id=r.I("FacturaId");C(r.S("Estado")=="Procesado"&&r.I("Nuevas")==1,"Carga una factura en su contenedor · "+r.S("Detalle"));
  var d=await s.Radian("Factura",id);var f=d.Tables[0].Rows[0];
  C(f.S("Numero")=="FE-100"&&f.S("EmisorNombre")=="Suministros Ñandú & Cía S.A.S."&&f.S("EmisorNit")=="900111222"&&f.S("EmisorDv")=="9"&&f.S("AdquirenteNit")==empresa,"Proveedor, número y comprador con tildes correctas");
  C(f.D("Subtotal")==1000&&f.D("Impuestos")==190&&f.D("Total")==1190&&f.S("FormaPago")=="Crédito"&&f.S("OrdenCompra")=="OC-77"&&Convert.ToDateTime(f["Vence"])==new DateTime(2027,1,19),"Valores, vencimiento, forma de pago y orden");
  C(f.S("Cufe")==XmlRadian.Cufe(1)&&f.S("ValidacionCodigo")=="02"&&f.S("Situacion")=="Recibida","CUFE, validación y estado");
  C(d.Tables[1].Rows.Count==2&&d.Tables[1].Rows[0].D("Cantidad")==2&&d.Tables[1].Rows[0].D("Precio")==250&&d.Tables[1].Rows[0].D("Iva")==19&&d.Tables[2].Rows.Count==1&&d.Tables[2].Rows[0].D("Base")==1000,"Artículos e impuestos");
  C(d.Tables[3].Rows.Count==2,"Guarda el XML y el PDF");
  foreach(DataRow a in d.Tables[3].Rows){var b=(byte[])(await s.Radian("Archivo",a.I("Id"))).Tables[0].Rows[0]["Contenido"];C(a.S("Tipo")=="pdf"?b.SequenceEqual(XmlRadian.Pdf()):Encoding.UTF8.GetString(b).Contains("FE-100")&&b.Length==a.I("Tamano"),"El "+a.S("Tipo")+" se recupera igual");}
  r=await rad.Cargar([("otra vez.zip",zip1)]);C(r.S("Estado")=="Repetido"&&r.I("Nuevas")==0&&await U<int>("SELECT COUNT(*) FROM CnRadianFactura")==1&&await U<int>("SELECT COUNT(*) FROM CnRadianArchivo")==2,"Repetirla no duplica nada");
  r=await rad.Cargar([("s.xml",B(XmlRadian.Factura(2,empresa,"FE-101")))]);C((await s.Radian("Factura",r.I("FacturaId"))).Tables[0].Rows[0].S("Problema").Contains("validación"),"Sin validación de la DIAN queda por revisar");
  await rad.Cargar([("v.zip",XmlRadian.Zip(("f.xml",B(XmlRadian.Factura(2,empresa,"FE-101"))),("r.xml",B(XmlRadian.Respuesta(2)))))]);C((await s.Radian("Factura",r.I("FacturaId"))).Tables[0].Rows[0].S("Situacion")=="Recibida","La validación que llega después completa la factura");
  r=await rad.Cargar([("o.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(3,"800000000","FE-102"),XmlRadian.Respuesta(3))))]);C((await s.Radian("Factura",r.I("FacturaId"))).Tables[0].Rows[0].S("Problema").Contains("otro NIT"),"Una factura de otra empresa queda por revisar");
  r=await rad.Cargar([("x.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(4,empresa,"FE-103"),XmlRadian.Respuesta(4,"04"))))]);C((await s.Radian("Factura",r.I("FacturaId"))).Tables[0].Rows[0].S("Problema").Contains("no la aprobó"),"El rechazo de la DIAN queda por revisar");
  r=await rad.Cargar([("y.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(5,empresa,"FE-104"),XmlRadian.Respuesta(99))))]);C((await s.Radian("Factura",r.I("FacturaId"))).Tables[0].Rows[0].S("Problema").Contains("otro documento"),"Una validación ajena queda por revisar");
  r=await rad.Cargar([("nc.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(6,empresa,"NC-1","CreditNote","FE-100"),XmlRadian.Respuesta(6))))]);d=await s.Radian("Factura",r.I("FacturaId"));C(d.Tables[0].Rows[0].S("Situacion")=="Nota recibida"&&d.Tables[1].Rows.Count==2&&d.Tables[6].Rows.Count==1&&d.Tables[6].Rows[0].S("Numero")=="FE-100","La nota crédito se enlaza con su factura");
  r=await rad.Cargar([("e.xml",B(XmlRadian.Respuesta(1)))]);C(r.S("Estado")=="Sin factura"&&r.S("Detalle").Contains("evento"),"Un evento no se confunde con una factura");
  r=await rad.Cargar([("m.xml",B("<?xml version=\"1.0\"?><Invoice><sin cerrar"))]);C(r.S("Estado")=="Error"&&r.S("Detalle").Contains("válido"),"Un XML dañado se señala");
  r=await rad.Cargar([("xxe.xml",B("<?xml version=\"1.0\"?><!DOCTYPE a [<!ENTITY x SYSTEM \"file:///c:/windows/win.ini\">]><Invoice>&x;</Invoice>"))]);C(r.S("Estado")=="Error"&&r.I("Nuevas")==0,"Un XML con entidades externas se rechaza");
  r=await rad.Cargar([("t.xml",B(XmlRadian.Factura(7,empresa,"FE-105",total:"abc")))]);C(r.S("Estado")=="Error"&&r.S("Detalle").Contains("total"),"Sin total no se registra y se explica");
  r=await rad.Cargar([("dos.zip",XmlRadian.Zip(("a.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(8,empresa,"FE-8"),XmlRadian.Respuesta(8)))),("b.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(9,empresa,"FE-88"),XmlRadian.Respuesta(9)))),("FE8.pdf",XmlRadian.Pdf("8")),("FE88.pdf",XmlRadian.Pdf("88"))))]);
  C(r.I("Nuevas")==2&&await U<string>("SELECT STRING_AGG(f.Numero+'='+a.Nombre,',') WITHIN GROUP(ORDER BY f.Id) FROM CnRadianFactura f JOIN CnRadianArchivo a ON a.FacturaId=f.Id AND a.Tipo='pdf' WHERE f.Numero IN('FE-8','FE-88')")=="FE-8=FE8.pdf,FE-88=FE88.pdf","Dos facturas en un ZIP reciben cada una su PDF");

  // Buzón
  using var imap=new ImapFalso();var hoy=new DateOnly(2026,12,1);
  Task G(string? v,string? clave,bool activo=true,string usuario="facturas@ejemplo.test",int minutos=15)=>rad.Guardar(v,clave,activo,"127.0.0.1",imap.Puerto,"SslOnConnect",usuario,"INBOX",hoy,minutos);
  async Task<string> V()=>(await s.Radian("Buzon")).Tables[0].Rows[0].Version();
  C((await F(()=>rad.Leer(false,default))).Contains("Configura primero"),"Sin configurar no lee");C(await rad.Leer(true,default)==null,"La lectura programada espera sin error");
  C((await F(()=>G(null,null))).Contains("contraseña"),"Exige la contraseña la primera vez");await G(null,"secreta");
  var prote=await U<string>("SELECT ClaveProtegida FROM CnRadianBuzon");C(!prote.Contains("secreta")&&await U<int>("SELECT COUNT(*) FROM CnAuditoria WHERE Entidad='RadianBuzon' AND (Detalle LIKE '%secreta%' OR Detalle LIKE '%'+LEFT((SELECT ClaveProtegida FROM CnRadianBuzon),30)+'%')")==0,"La contraseña queda cifrada y fuera de la auditoría");
  C(!(await s.Radian("Buzon")).Tables[0].Columns.Contains("ClaveProtegida"),"La pantalla no recibe la contraseña");
  C((await F(()=>G("AAAAAAAAAAA=",null))).Contains("cambió"),"Una versión vieja no sobrescribe");C((await F(async()=>await G(await V(),null,usuario:"otra@ejemplo.test"))).Contains("contraseña"),"Cambiar de cuenta pide la contraseña");C((await F(async()=>await G(await V(),null,minutos:1))).Contains("entre 5"),"El intervalo tiene mínimo");
  C(await F(()=>rad.Probar(default))=="","Comprueba la conexión");imap.Clave="otra";C((await F(()=>rad.Probar(default))).Contains("rechazó"),"Explica la contraseña rechazada");imap.Clave="secreta";
  imap.Mensajes=[new(3,"Factura 200","f200.zip",XmlRadian.Zip(("a.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(200,empresa,"FE-200"),XmlRadian.Respuesta(200)))),("a.pdf",XmlRadian.Pdf("200")))),new(4,"Saludo","",[]),new(5,"Factura repetida","fe100.zip",zip1),new(6,"Danado","x.zip",zip1[..150]),new(7,"Vieja","v.zip",zip1,"10-Nov-2026 10:00:00 -0500"),new(8,"No baja","n.zip",zip1),new(9,"Factura 201","f201.zip",XmlRadian.Zip(("a.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(201,empresa,"FE-201"),XmlRadian.Respuesta(201))))))];imap.Falla=8;
  var t=await rad.Leer(false,default);Console.WriteLine("   "+t);C(t!.StartsWith("7 correo(s) revisados, 2 documento(s) nuevos, 2 correo(s) con error"),"Lee el buzón completo aunque dos correos fallen");
  C(await U<string>("SELECT STRING_AGG(CONCAT(Uid,':',Estado),',') WITHIN GROUP(ORDER BY Uid) FROM CnRadianRecepcion WHERE Uid IS NOT NULL")=="3:Procesado,5:Repetido,6:Error,8:Error,9:Procesado","Cada correo con adjuntos queda con su resultado; los demás no se guardan");
  C(await U<long>("SELECT UltimoUid FROM CnRadianBuzon")==9&&await U<Guid?>("SELECT Turno FROM CnRadianBuzon")==null,"Recuerda el último correo y suelta el turno");
  C(imap.Ordenes.All(o=>Regex.IsMatch(o,"^(CAPABILITY|LOGIN|LIST|LSUB|NAMESPACE|EXAMINE|UID SEARCH|UID FETCH|LOGOUT|ID|NOOP|XLIST)"))&&!imap.Ordenes.Any(o=>o.Contains("BODY[]")),"Solo usó órdenes de lectura y no marcó correos: "+string.Join(", ",imap.Ordenes.Select(o=>o.Split(' ')[0]).Distinct()));
  t=await rad.Leer(false,default);C(t!.StartsWith("0 correo(s)"),"La segunda lectura no repite");C(await rad.Leer(true,default)==null,"La programada respeta el intervalo");
  imap.Mensajes.Add(new(10,"Factura 202","f.zip",XmlRadian.Zip(("a.xml",B(XmlRadian.Contenedor(XmlRadian.Factura(202,empresa,"FE-202"),XmlRadian.Respuesta(202)))))));await N("UPDATE CnRadianBuzon SET Proxima=DATEADD(minute,-1,SYSDATETIMEOFFSET())");
  var auto=new RadianService(new ContabilidadService(db,new SinUsuario()),new ImapSinTls(),prot,NullLogger<RadianService>.Instance);t=await auto.Leer(true,default);C(t!=null&&t.StartsWith("1 correo(s) revisados, 1 documento"),"La lectura programada funciona sin usuario");
  C((await F(()=>auto.Leer(false,default))).Contains("permiso"),"Sin usuario no se puede leer a pedido");
  await N("UPDATE CnRadianBuzon SET Turno=NEWID(),TurnoDesde=SYSDATETIMEOFFSET(),Proxima=SYSDATETIMEOFFSET()");C((await F(()=>rad.Leer(false,default))).Contains("en este momento")&&await auto.Leer(true,default)==null,"No hay dos lecturas a la vez");
  await N("UPDATE CnRadianBuzon SET TurnoDesde=DATEADD(minute,-11,SYSDATETIMEOFFSET())");imap.Validez=8;var antes=await U<int>("SELECT COUNT(*) FROM CnRadianFactura");t=await rad.Leer(false,default);C(t!.StartsWith("8 correo(s) revisados, 0 documento")&&await U<int>("SELECT COUNT(*) FROM CnRadianFactura")==antes,"Si el servidor renumera, relee sin duplicar y recupera un turno abandonado");
  imap.Clave="otra";for(var i=0;i<2;i++)await F(()=>rad.Leer(false,default));C(await U<string>("SELECT UltimoError FROM CnRadianBuzon") is{} err&&err.Contains("rechazó")&&await U<int>("SELECT COUNT(*) FROM CnAuditoria WHERE Entidad='RadianBuzon' AND Operacion='Error' AND Motivo LIKE '%rechaz%' AND Id>"+corte)==1,"El error queda en la base una sola vez");
  imap.Clave="secreta";await rad.Leer(false,default);C(await U<string>("SELECT UltimoError FROM CnRadianBuzon")==null,"El error se limpia al volver a leer");

  // Monitor
  var m=await s.Radian("Monitor");C(m.Tables[1].Rows[0].I("Total")==await U<int>("SELECT COUNT(*) FROM CnRadianFactura")&&m.Tables[2].Rows[0].I("PorRevisar")==3,"El monitor cuenta las facturas y las que hay que revisar");
  C((await s.Radian("Monitor",q:"nitrilo")).Tables[0].Rows.Count>0&&(await s.Radian("Monitor",q:"100%")).Tables[0].Rows.Count==0&&(await s.Radian("Monitor",clase:"Nota crédito")).Tables[0].Rows.Count==1,"Busca por artículo y filtra por clase");
  C((await F(()=>s.Radian("Monitor",estado:"X"))).Contains("estado")&&(await F(()=>s.Radian("Monitor",desde:new(2026,12,2),hasta:new(2026,12,1)))).Contains("fecha"),"Rechaza filtros inválidos");
  // Eventos simulados
  C((await F(()=>s.RadianSimular(id,"Acuse",null,null))).Contains("es real")&&await U<int>("SELECT COUNT(*) FROM CnRadianEvento")==0,"Una factura real no admite eventos ni simulados");
  await N($"UPDATE CnRadianFactura SET Ficticia=1 WHERE Id={id}");C((await F(()=>s.RadianSimular(id,"Aceptar",null,null))).Contains("Falta el acuse")&&(await F(()=>s.RadianSimular(id,"Inventado",null,null))).Contains("no es válido"),"Respeta el orden y rechaza eventos desconocidos");
  await s.RadianSimular(id,"Acuse",null,null);C((await F(()=>s.RadianSimular(id,"Acuse",null,null))).Contains("ya está")&&(await F(()=>s.RadianSimular(id,"Reclamar","Servicio no prestado",null))).Contains("Falta el recibo"),"No repite ni salta pasos");
  await s.RadianSimular(id,"Recibo",null,null);C((await F(()=>s.RadianSimular(id,"Reclamar",null,null))).Contains("motivo"),"El reclamo exige motivo");await s.RadianSimular(id,"Aceptar",null,null);C((await F(()=>s.RadianSimular(id,"Reclamar","Servicio no prestado",null))).Contains("ya fue aceptada"),"Aceptada no se reclama");
  await s.RadianSimular(id,"Reiniciar",null,null);await N($"UPDATE CnRadianFactura SET Ficticia=0 WHERE Id={id}");
  // Causada: movimiento por pagar con el mismo proveedor y número, aunque el guion difiera.
  await N("""
   SET XACT_ABORT ON;BEGIN TRAN;IF NOT EXISTS(SELECT 1 FROM CnTercero WHERE Identificacion='900111222') INSERT CnTercero(TipoIdentificacion,Identificacion,Nombre) VALUES('NIT','900111222','Suministros');
   DECLARE @T int=(SELECT Id FROM CnTercero WHERE Identificacion='900111222'),@K int=(SELECT TOP(1) Id FROM CnCuenta WHERE Tipo='PorPagar' AND Detalle=1),@D int;
   INSERT CnDocumento(TipoId,Numero,PeriodoId,Fecha,TerceroId,Detalle,Estado,UsuarioId) VALUES((SELECT TOP(1) Id FROM CnTipoDocumento ORDER BY Id),'ZZ'+RIGHT(CONVERT(varchar(20),ABS(CHECKSUM(NEWID()))),8),202612,'2026-12-28',@T,'Ensayo','Contabilizado',1);SET @D=SCOPE_IDENTITY();
   INSERT CnMovimiento(DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,Valor,DocRef) VALUES(@D,1,'2026-12-28',202612,@K,@T,-1190,'FE100');COMMIT;
   """);
  f=(await s.Radian("Factura",id)).Tables[0].Rows[0];C(f.S("Situacion")=="Causada"&&f.S("Comprobante")!="","Al causarla en SIGAV, el monitor la muestra causada con su comprobante "+f.S("Comprobante"));
  C((await s.Radian("Monitor",estado:"Causada")).Tables[1].Rows[0].I("Total")==1,"Filtra las causadas");
  foreach(var forma in new[]{"FE-200","FE200","FE 200","FE20"}){await N($"DISABLE TRIGGER ALL ON CnMovimiento;UPDATE CnMovimiento SET DocRef='{forma}' WHERE Id=(SELECT MAX(m.Id) FROM CnMovimiento m JOIN CnTercero t ON t.Id=m.TerceroId WHERE t.Identificacion='900111222');ENABLE TRIGGER ALL ON CnMovimiento;");C(await U<string>("SELECT Situacion FROM vw_Cn_Radian WHERE Numero='FE-200'")==(forma=="FE20"?"Recibida":"Causada"),$"Causada como «{forma}»: "+(forma=="FE20"?"no se confunde":"se reconoce"));}
  Console.WriteLine($"RESULTADO RADIAN: {ok} aprobadas, {mal} con falla.");return mal==0?0:1;
 }
}
