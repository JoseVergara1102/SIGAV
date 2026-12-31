using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
/// <summary>Formatos de Sistemas de punta a punta. Guarda registros, por eso solo corre sobre una copia en LocalDB: SIGAV_ENSAYO=cadena de conexión.</summary>
public static class FormatosHojas
{
 public static async Task Validar(string root,bool servir,int parte=0)
 {
  // Cada parte usa su puerto y puede correr a la vez que las otras: 1 Sistemas, 2 contraseña, 3 órdenes de compra y Biomédica (comparten usuario, no se separan), 4 Calidad; 0 todas.
  var sitio="http://127.0.0.1:"+(5197+parte);root=Path.GetFullPath(root);void Check(bool ok,string msg){if(!ok)throw new Exception("FALLA: "+msg);Console.WriteLine("OK: "+msg);}
  var cs=Environment.GetEnvironmentVariable("SIGAV_ENSAYO")??"";if(!new SqlConnectionStringBuilder(cs).DataSource.StartsWith("(localdb)",StringComparison.OrdinalIgnoreCase))throw new Exception("Define SIGAV_ENSAYO con una copia en LocalDB; esta prueba guarda registros.");
  var b=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});b.Logging.ClearProviders();b.Logging.AddConsole().AddFilter((_,_,n)=>n>=LogLevel.Error);b.WebHost.UseUrls(sitio);
  foreach(var n in new[]{"Seguridad","Inventario","Contabilidad"})b.Configuration[$"ConnectionStrings:Sigav{n}Context"]=n=="Seguridad"?cs:cs.Replace("SigavSeguridad","Sigav"+n);
  b.Configuration["Impresion:DesactivarSandbox"]="true";b.Services.AddDataProtection().UseEphemeralDataProtectionProvider();b.Services.AddSeguridadSigav(b.Configuration);
  // Sin tareas de fondo: la copia no debe enviar correos ni comunicaciones.
  foreach(var s in b.Services.Where(s=>s.ServiceType==typeof(IHostedService)&&(s.ImplementationType?.Namespace?.StartsWith("Sigav")??false)).ToList())b.Services.Remove(s);
  await using var app=b.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
  const string clave="Ensayo-2026x";string usuario;(string nombre,int id) firmante;
  await using(var scope=app.Services.CreateAsyncScope())
  {
   var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var u=await db.Usuarios.Include(u=>u.Rol).Where(u=>u.estado&&u.Rol.estado&&u.Rol.nombre=="Coordinador de Sistemas").OrderBy(u=>u.idCliente).FirstAsync();usuario=u.usuario;firmante=(u.nombre!,u.idCliente);
   var hash=BCrypt.Net.BCrypt.HashPassword(clave);await db.Database.ExecuteSqlAsync($"UPDATE dbo.Usuarios SET pass={hash},DebeCambiarClave=0 WHERE idCliente={u.idCliente}");
  }
  if(servir){Console.WriteLine($"SERVIDOR {sitio} {usuario}");await app.WaitForShutdownAsync();return;}
  using var web=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new()}){BaseAddress=new(sitio)};
  async Task<string> Get(string url){var r=await web.GetAsync(url);var t=await r.Content.ReadAsStringAsync();if(r.StatusCode!=HttpStatusCode.OK)throw new Exception($"{url}: {(int)r.StatusCode} {t[..Math.Min(1500,t.Length)]}");return t;}
  string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
  var login=await Get("/Cuenta/Login");var entrada=await web.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{["usuario"]=usuario,["pass"]=clave,["__RequestVerificationToken"]=Token(login)}));Check(entrada.StatusCode==HttpStatusCode.Redirect,"Ingreso en la copia");
  if(parte is 0 or 2)await Contrasena(web,Get,Token,app,Check);
  if(parte is 0 or 3)await OrdenesPorArea(app,Check);
  if(parte is 0 or 3)await Biomedica(app,Check,sitio);
  if(parte is 0 or 4)await Calidad(app,Check);
  if(parte>1){Console.WriteLine($"RESULTADO: parte {parte} verificada.");return;}
  string[] Firma(FormatoInstitucionalTh f)=>f.Firma(f.Iniciales) is {} k?[k.Nombre,k.Rol]:[];
  foreach(var f in FormatosInstitucionalesTh.Todos.Where(f=>f.Hoja!=null&&f.NombreArea=="Sistemas"))
  {
   var nuevo=await Get($"/TalentoHumano/GestionIntegral/Nueva?proceso={f.Proceso.Codigo}");
   Check(f.Campos.All(c=>nuevo.Contains($"name=\"Datos[{c.Clave}]\"")),"La hoja pide todos los campos: "+f.Id);
   foreach(var c in f.Campos.Where(c=>c.Tipo.StartsWith("lista:")))Check(Regex.IsMatch(nuevo,$"<select id=\"campo_{c.Clave}\".*?</option><option",RegexOptions.Singleline),$"Se elige de la base: {f.Id}/{c.Clave}");
   var datos=new Dictionary<string,string>{["__RequestVerificationToken"]=Token(nuevo),["Id"]="0",["Proceso"]=f.Proceso.Codigo,["Titulo"]=f.Nombre,["Descripcion"]="Ensayo",["Responsable"]="Sistemas",["Fecha"]="2026-12-30",["Limite"]="2027-01-29",["despues"]="imprimir"};
   foreach(var c in f.Campos)datos[$"Datos[{c.Clave}]"]=f.Id=="orden-compra"&&c.Clave=="items"?"Disco | ADMO | 2 | 100000 | 19 | 1\nCable |  | 1 | 5000 |  | ":f.Id=="orden-compra"&&c.Clave=="descuento"?"20500":f.Id=="orden-compra"&&c.Clave=="iva-utilidad"?"":f.Id=="mapa-ip"&&c.Clave=="direcciones"?f.Iniciales["direcciones"]:c.Tipo switch{"date"=>"2026-12-30","time"=>"14:30","number"=>c.Clave is "reteiva" or "retefuente"?"1000":"3","checkbox"=>"true",_=>c.Columnas.Length>0?string.Join('\n',Enumerable.Range(1,3).Select(n=>string.Join(" | ",c.Columnas.Select((_,i)=>$"F{n}C{i}")))):c.Tipo.StartsWith("select:")?c.Tipo[7..].Split('|')[0]:"VALOR "+c.Clave.ToUpperInvariant()};
   var r=await web.PostAsync("/TalentoHumano/GestionIntegral/Nueva",new FormUrlEncodedContent(datos));var destino=r.Headers.Location?.ToString()??"";
   if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(f.Id+": "+string.Join(" ",Regex.Matches(await r.Content.ReadAsStringAsync(),"<li>(.*?)</li>").Select(m=>m.Groups[1].Value).Take(4)));
   Check(destino.Contains("/Formatos/Imprimir/"+f.Id)&&destino.Contains("auto=1"),"Guarda y pasa a imprimir: "+f.Id);
   var hoja=WebUtility.HtmlDecode(await Get(destino));Check(!hoja.Contains("name=\"Datos[")&&f.Campos.Where(c=>!c.Fuera&&c.Tipo is "linea" or "persona" or "text"&&!c.Fuera).Where(c=>!Firma(f).Contains(c.Clave)).All(c=>hoja.Contains("VALOR "+c.Clave.ToUpperInvariant())),"La impresión lleva lo diligenciado: "+f.Id);
   if(Firma(f).Length>0)Check(hoja.Contains(firmante.nombre)&&hoja.Contains("COORDINADOR DE SISTEMAS")&&!Firma(f).Any(k=>hoja.Contains("VALOR "+k.ToUpperInvariant()+"<")),"Firma quien lo genera, con su rol, aunque se envíe otro nombre: "+f.Id);
   if(f.Id=="orden-compra")Check(new[]{"$ 200.000","$ 205.000","$ 20.500","$ 34.200","$ 217.700"}.All(v=>Regex.Replace(hoja,"<[^>]+>","").Contains(v)),"La orden calcula subtotal, descuento, IVA y neto en el servidor");
   var id=Regex.Match(destino,"registro=(\\d+)").Groups[1].Value;var editar=await Get("/TalentoHumano/GestionIntegral/Editar/"+id);Check(WebUtility.HtmlDecode(editar).Contains("VALOR ")||editar.Contains("F1C0")||f.Id is "mapa-ip","Vuelve a abrir con sus datos: "+f.Id);
   Check((await Get($"/TalentoHumano/GestionIntegral/Nueva?proceso={f.Proceso.Codigo}&desde={id}")).Contains("name=\"Id\" value=\"0\""),"Se puede duplicar: "+f.Id);
   await Get("/TalentoHumano/GestionIntegral/Detalle/"+id);await Get("/TalentoHumano/Formatos/Imprimir/"+f.Id);
  }
  var otros=await Get("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-usuario-sistemas");Check(otros.Contains("<select id=\"campo_tipo-documento\"")&&otros.Contains("hojaDatos"),"El formato sin hoja también se llena por selección");
  Check((await Get("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-videos-cctv")).Contains("PARTICULAR"),"La solicitud de videos admite a un particular");
  var listas=await Get("/TalentoHumano/Formatos/Listas?lista=sistemas");
  async Task<JsonElement> Agregar(string lista,string valor){var r=await web.PostAsync("/TalentoHumano/Formatos/AgregarOpcion",new FormUrlEncodedContent(new Dictionary<string,string>{["lista"]=lista,["valor"]=valor,["__RequestVerificationToken"]=Token(listas)}));return JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;}
  Check((await Agregar("sistemas","ENSAYO <b>"+usuario)).GetProperty("valor").GetString()!.StartsWith("ENSAYO")&&(await Get("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-acta-usuario")).Contains("ENSAYO &lt;b&gt;"),"Una opción nueva queda disponible y escapada");
  Check((await Agregar("no-existe","X")).TryGetProperty("error",out _)&&(await Agregar("sistemas"," ")).TryGetProperty("error",out _),"Rechaza listas y opciones inválidas");
  // El auxiliar genera un acta, el coordinador la corrige: sigue firmando el auxiliar. En la devolución Sistemas recibe.
  var acta=FormatosInstitucionalesTh.Obtener("acta-equipos");var auxiliar=new FirmanteFormato("AUXILIAR PRUEBA","AUXILIAR DE SISTEMAS","");var coordinador=new FirmanteFormato("COORDINADOR PRUEBA","COORDINADOR DE SISTEMAS","");
  var original=new Dictionary<string,string>{["movimiento"]="ENTREGA",["entrega"]="OTRO",["recibe"]="COLABORADOR"};FormatosSistemasService.Firmar(acta,original,auxiliar);
  Check(original["entrega"]=="AUXILIAR PRUEBA"&&original["entrega-cargo"]=="AUXILIAR DE SISTEMAS"&&original["recibe"]=="COLABORADOR","El auxiliar firma la entrega con su rol");
  var corregido=new Dictionary<string,string>{["movimiento"]="DEVOLUCIÓN",["entrega"]="COLABORADOR",["recibe"]="X"};FormatosSistemasService.Firmar(acta,corregido,coordinador,original);
  Check(corregido["recibe"]=="AUXILIAR PRUEBA"&&corregido["recibe-cargo"]=="AUXILIAR DE SISTEMAS"&&corregido["entrega"]=="COLABORADOR","Al corregir se conserva quien lo generó, y en la devolución recibe Sistemas");
  Console.WriteLine("RESULTADO: hojas de Sistemas verificadas de punta a punta.");
 }
 /// <summary>La contraseña se ingresa y se ve en pantalla, en el papel y en el PDF; en la base queda cifrada.</summary>
 private static async Task Contrasena(HttpClient web,Func<string,Task<string>> Get,Func<string,string> Token,WebApplication app,Action<bool,string> Check)
 {
  const string secreto="Ab<9 &z#7 ñ";
  foreach(var (id,campo,valor) in new[]{("acta-usuario","contrasena",secreto),("usuario-sistemas","sistemas","SIGAV | persona | Consulta | "+secreto)})
  {
   var f=FormatosInstitucionalesTh.Obtener(id);var nuevo=await Get("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-"+id);
   var datos=new Dictionary<string,string>{["__RequestVerificationToken"]=Token(nuevo),["Id"]="0",["Proceso"]="fmt-"+id,["Titulo"]=f.Nombre,["Descripcion"]="Ensayo",["Responsable"]="Sistemas",["Fecha"]="2026-12-30",["Limite"]="2027-01-29"};
   foreach(var c in f.Campos)datos[$"Datos[{c.Clave}]"]=c.Clave==campo?valor:c.Tipo=="date"?"2026-12-30":c.Tipo.StartsWith("select:")?c.Tipo[7..].Split('|')[0]:"DATO";
   var r=await web.PostAsync("/TalentoHumano/GestionIntegral/Nueva",new FormUrlEncodedContent(datos));if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(id+": "+string.Join(" ",Regex.Matches(await r.Content.ReadAsStringAsync(),"<li>(.*?)</li>").Select(m=>m.Groups[1].Value).Take(4)));
   var registro=int.Parse(Regex.Match(r.Headers.Location!.ToString(),"(\\d+)$").Groups[1].Value);
   foreach(var url in new[]{"/TalentoHumano/GestionIntegral/Detalle/"+registro,"/TalentoHumano/GestionIntegral/Editar/"+registro,$"/TalentoHumano/Formatos/Imprimir/{id}?registro={registro}"}){var html=await Get(url);Check(WebUtility.HtmlDecode(html).Contains(secreto)&&!html.Contains("Ab<9"),"La contraseña se ve, escapada, en "+url.Split('?')[0]);}
   Check(!WebUtility.HtmlDecode(await Get($"/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-{id}&desde={registro}")).Contains(secreto),"Al duplicar no se copia la contraseña: "+id);
   await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
   var guardado=(await db.Set<Sigav.Areas.TalentoHumano.Models.ThGestionIntegral>().AsNoTracking().SingleAsync(g=>g.Id==registro)).Datos[campo];Check(!guardado.Contains(secreto)&&!guardado.Contains("Ab<9")&&guardado.Contains("cif:"),"En la base queda cifrada: "+id);
   var auditoria=await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM dbo.NavAuditoria WHERE Antes LIKE '%9 &z#7%' OR Despues LIKE '%9 &z#7%' OR Despues LIKE '%9 \\u0026z#7%'").SingleAsync();Check(auditoria==0,"La auditoría no guarda la contraseña: "+id);
   var excel=await web.GetAsync("/TalentoHumano/GestionIntegral/Exportar?proceso=fmt-"+id);Check(excel.StatusCode==HttpStatusCode.OK,"Exporta sin la contraseña: "+id);
   using var zip=new System.IO.Compression.ZipArchive(await excel.Content.ReadAsStreamAsync());foreach(var e in zip.Entries.Where(e=>e.Name.EndsWith(".xml"))){using var l=new StreamReader(e.Open());var t=await l.ReadToEndAsync();if(t.Contains("z#7")||t.Contains("cif:"))throw new Exception("La exportación lleva la contraseña: "+id);}
  }
 }
 /// <summary>Formatos de la carpeta BIOMEDICA: se diligencian, calculan e imprimen; los ve solo su área.</summary>
 /// <summary>Formatos de Calidad y SST: cada hoja pide todos sus campos, guarda, imprime lo diligenciado y vuelve a abrir.</summary>
 private static async Task Calidad(WebApplication app,Action<bool,string> Check)
 {
  const string clave="Ensayo-2026x";string usuario;
  await using(var scope=app.Services.CreateAsyncScope()){var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var u=await db.Usuarios.Where(u=>u.estado&&u.Rol.nombre=="Calidad").OrderBy(u=>u.idCliente).FirstAsync();usuario=u.usuario;var hash=BCrypt.Net.BCrypt.HashPassword(clave);await db.Database.ExecuteSqlAsync($"UPDATE dbo.Usuarios SET pass={hash},DebeCambiarClave=0 WHERE idCliente={u.idCliente}");}
  using var web=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new()}){BaseAddress=new(app.Urls.First())};
  async Task<string> Get(string url){var r=await web.GetAsync(url);var t=await r.Content.ReadAsStringAsync();if(r.StatusCode!=HttpStatusCode.OK)throw new Exception($"{url}: {(int)r.StatusCode} {r.Headers.Location} {t[..Math.Min(1500,t.Length)]}");return WebUtility.HtmlDecode(t);}
  string Token(string html)=>Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
  await web.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{["usuario"]=usuario,["pass"]=clave,["__RequestVerificationToken"]=Token(await Get("/Cuenta/Login"))}));
  var todos=FormatosInstitucionalesTh.Todos.Where(f=>f.DeCalidad).ToArray();var catalogo=await Get("/TalentoHumano/Formatos/Calidad");
  Check(todos.Length==28&&todos.All(f=>catalogo.Contains(f.Nombre)&&catalogo.Contains("fmt-"+f.Id))&&!catalogo.Contains("GI-FOR-02")&&!catalogo.Contains("GBIO-"),"Calidad ve sus 28 formatos y ninguno de otra área");
  Check(todos.All(f=>f.Resumen.All(k=>f.Campos.Any(c=>c.Clave==k))&&f.Campos.All(c=>c.Rellena.Length==0||c.Rellena.Split(',').All(p=>f.Campos.Any(x=>x.Clave==p.Split(':')[1])))),"Los títulos y los datos que se completan solos apuntan a campos de la hoja");
  Check((await web.GetAsync("/TalentoHumano/Formatos/Sistemas")).StatusCode!=HttpStatusCode.OK&&(await web.GetAsync("/TalentoHumano/Formatos/Biomedica")).StatusCode!=HttpStatusCode.OK,"Calidad no abre los formatos de Sistemas ni de Biomédica");
  var salida=Environment.GetEnvironmentVariable("OC_PDF");var pdfs=new List<(string id,string url)>();
  foreach(var f in todos)
  {
   var nuevo=await Get("/TalentoHumano/GestionIntegral/Nueva?proceso="+f.Proceso.Codigo);var sin=f.Campos.Where(c=>!nuevo.Contains($"name=\"Datos[{c.Clave}]\"")).Select(c=>c.Clave).ToArray();
   if(sin.Length>0||nuevo.Contains("{{"))throw new Exception($"{f.Id} no pide: {string.Join(", ",sin)} o deja marcas sin reemplazar");
   var datos=new Dictionary<string,string>{["__RequestVerificationToken"]=Token(nuevo),["Id"]="0",["Proceso"]=f.Proceso.Codigo,["Titulo"]=f.Nombre,["Descripcion"]="Ensayo",["Responsable"]="Calidad",["Fecha"]="2026-12-30",["Limite"]="2027-01-29",["despues"]="imprimir"};
   var orden=0;string Texto(CampoIntegralTh c)=>"Dato "+(++orden);var textos=new Dictionary<string,string>();
   foreach(var c in f.Campos){var v=c.Tipo switch{"date"=>"2026-12-30","time"=>"08:30",_=>c.Columnas.Length>0?string.Join('\n',Enumerable.Range(1,3).Select(n=>string.Join(" | ",c.Columnas.Select((k,i)=>nuevo.Contains($"data-equis")&&Regex.IsMatch(nuevo,$"data-tabla=\"{c.Clave}\" data-col=\"{i}\"[^>]*data-equis")?"X":Regex.IsMatch(nuevo,$"data-tabla=\"{c.Clave}\" data-col=\"{i}\"[^>]*type=\"date\"")?"2026-12-2"+n:$"F{n}C{i}")))):c.Tipo.StartsWith("select:")?c.Tipo[7..].Split('|')[orden++%c.Tipo[7..].Split('|').Length]:Texto(c)};datos[$"Datos[{c.Clave}]"]=v;if(v.StartsWith("Dato "))textos[c.Clave]=v;}
   var r=await web.PostAsync("/TalentoHumano/GestionIntegral/Nueva",new FormUrlEncodedContent(datos));if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(f.Id+": "+string.Join(" ",Regex.Matches(await r.Content.ReadAsStringAsync(),"<li>(.*?)</li>").Select(m=>m.Groups[1].Value).Take(4)));
   var destino=r.Headers.Location!.ToString();var hoja=await Get(destino);
   var faltan=f.Campos.Where(c=>!c.Fuera&&textos.ContainsKey(c.Clave)&&c.Clave is not("evaluados" or "conformes" or "no-conformes" or "cumplimiento")&&!Regex.IsMatch(hoja,Regex.Escape(textos[c.Clave])+"(?!\\d)")).Select(c=>c.Clave).ToArray();
   if(faltan.Length>0||hoja.Contains("{{")||hoja.Contains("name=\"Datos["))throw new Exception($"{f.Id} no imprime: {string.Join(", ",faltan)}");
   foreach(var c in f.Campos.Where(c=>c.Columnas.Length>0))for(var i=0;i<c.Columnas.Length;i++){var esperado=datos[$"Datos[{c.Clave}]"].Split('\n')[2].Split(" | ")[i];if(esperado.StartsWith("F3")&&!hoja.Contains(esperado))throw new Exception($"{f.Id}/{c.Clave}: no imprime la columna {c.Columnas[i]}");}
   if(f.Id=="inspeccion-arnes"){var v=f.Campos.Where(c=>c.Tipo=="select:SI|NC|NA").Select(c=>datos[$"Datos[{c.Clave}]"]).ToArray();int si=v.Count(x=>x=="SI"),no=v.Count(x=>x=="NC");Check(si>0&&no>0&&v.Contains("NA")&&hoja.Contains(decimal.Round(100m*si/(si+no),1,MidpointRounding.AwayFromZero).ToString("0.#",System.Globalization.CultureInfo.GetCultureInfo("es-CO"))+" %"),"El índice de seguridad sale de los ítems evaluados y conformes");}
   var id=Regex.Match(destino,"registro=(\\d+)").Groups[1].Value;var editar=await Get("/TalentoHumano/GestionIntegral/Editar/"+id);await Get("/TalentoHumano/GestionIntegral/Detalle/"+id);var blanco=await Get("/TalentoHumano/Formatos/Imprimir/"+f.Id);
   Check((textos.Count==0||editar.Contains("Dato 1"))&&(f.Campos.All(c=>c.Columnas.Length==0)||editar.Contains("F3C"))&&!blanco.Contains("{{")&&!blanco.Contains("Dato 1"),$"Pide, guarda, imprime y reabre sus {f.Campos.Length} campos: {f.Id}");
   pdfs.Add((f.Id,destino.Replace("auto=1","pdf=1")));
  }
  Check((await Get("/TalentoHumano/GestionIntegral?proceso=fmt-acciones-acpm")).Contains("Calidad",StringComparison.OrdinalIgnoreCase),"Los registros se consultan por formato");
  if(salida!=null)foreach(var (id,url) in pdfs){var pdf=await (await web.GetAsync(url)).Content.ReadAsByteArrayAsync();Check(pdf is [0x25,0x50,0x44,0x46,..],"PDF de "+id);await File.WriteAllBytesAsync($"{salida}-{id}.pdf",pdf);}
 }
 private static async Task Biomedica(WebApplication app,Action<bool,string> Check,string sitio)
 {
  const string clave="Ensayo-2026x";string usuario,nombre;
  await using(var scope=app.Services.CreateAsyncScope()){var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var u=await db.Usuarios.Where(u=>u.estado&&u.Rol.nombre=="Biomédica").OrderBy(u=>u.idCliente).FirstAsync();usuario=u.usuario;nombre=u.nombre??u.usuario;}
  using var web=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new()}){BaseAddress=new(app.Urls.First())};
  async Task<string> Get(string url){var r=await web.GetAsync(url);var t=await r.Content.ReadAsStringAsync();if(r.StatusCode!=HttpStatusCode.OK)throw new Exception($"{url}: {(int)r.StatusCode} {r.Headers.Location} {t[..Math.Min(1500,t.Length)]}");return WebUtility.HtmlDecode(t);}
  string Token(string html)=>Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
  await web.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{["usuario"]=usuario,["pass"]=clave,["__RequestVerificationToken"]=Token(await Get("/Cuenta/Login"))}));
  var todos=FormatosInstitucionalesTh.Todos.Where(f=>f.Modulo=="af.biomedica.formatos").ToArray();var catalogo=await Get("/TalentoHumano/Formatos/Biomedica");
  Check(todos.Length==22&&todos.All(f=>catalogo.Contains(f.Codigo)&&catalogo.Contains("fmt-"+f.Id))&&!catalogo.Contains("GI-FOR-02"),"Biomédica ve sus 22 formatos y ninguno de Sistemas");
  Check((await web.GetAsync("/TalentoHumano/Formatos/Sistemas")).StatusCode!=HttpStatusCode.OK&&(await web.GetAsync("/TalentoHumano/Formatos/Listas")).StatusCode!=HttpStatusCode.OK,"Biomédica no abre los formatos ni las listas de Sistemas");
  var listas=await Get("/TalentoHumano/Formatos/ListasBiomedica");Check(listas.Contains("DESFIBRILADOR ; 01")&&!listas.Contains("Antivirus"),"Biomédica administra sus propias listas");
  var salida=Environment.GetEnvironmentVariable("OC_PDF");var pdfs=new List<(string id,string url)>();
  foreach(var f in todos)
  {
   var nuevo=await Get("/TalentoHumano/GestionIntegral/Nueva?proceso="+f.Proceso.Codigo);Check(f.Campos.All(c=>nuevo.Contains($"name=\"Datos[{c.Clave}]\"")),"La hoja pide todos los campos: "+f.Id);
   var datos=new Dictionary<string,string>{["__RequestVerificationToken"]=Token(nuevo),["Id"]="0",["Proceso"]=f.Proceso.Codigo,["Titulo"]=f.Nombre,["Descripcion"]="Ensayo",["Responsable"]="Biomédica",["Fecha"]="2026-12-30",["Limite"]="2027-01-29",["despues"]="imprimir"};
   foreach(var c in f.Campos)datos[$"Datos[{c.Clave}]"]=c.Clave=="mediciones"?"SIMULADOR A | S1 | BPM | 40 | 1 | 39 | 41 | 40 | 41 | 42 | 9 | X\nSIMULADOR B | S2 | MMHG | 120/80/93 | 3 | 117/77/90 | 123/83/96 | 120/80/93 | 121/82/95 | 122/81/94 |  | \nSIMULADOR B | S2 | TIEMPO DESC | 200J | <11 SEG | N/A | N/A | 12 | 11 | 13 |  | \nSIMULADOR B | S2 | BPM | 80 | 1 | 79 | 81 |  |  |  |  | "
     :c.Tipo switch{"date"=>"2026-12-30","number"=>c.Clave.EndsWith("precio")?"1000":"3","checkbox"=>"true",_=>c.Columnas.Length>0?string.Join('\n',Enumerable.Range(1,3).Select(n=>string.Join(" | ",c.Columnas.Select((k,i)=>k.StartsWith("Fecha")||k.Contains("mantenimiento")&&f.Id!="ronda-diaria-biomedica"?"2026-12-2"+n:$"F{n}C{i}")))):c.Tipo.StartsWith("select:")?c.Tipo[7..].Split('|')[0]:"VALOR "+c.Clave.ToUpperInvariant()};
   var r=await web.PostAsync("/TalentoHumano/GestionIntegral/Nueva",new FormUrlEncodedContent(datos));if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(f.Id+": "+string.Join(" ",Regex.Matches(await r.Content.ReadAsStringAsync(),"<li>(.*?)</li>").Select(m=>m.Groups[1].Value).Take(4)));
   var destino=r.Headers.Location!.ToString();var hoja=await Get(destino);var firma=f.Firma(f.Iniciales);
   var faltan=f.Campos.Where(c=>!c.Fuera&&c.Tipo is "linea" or "persona" or "proveedor" or "text"&&!c.Fuera&&c.Clave!=firma?.Nombre&&c.Clave!=firma?.Rol&&c.Clave!=firma?.Documento&&!hoja.Contains("VALOR "+c.Clave.ToUpperInvariant())).Select(c=>c.Clave).ToArray();
   if(faltan.Length>0)throw new Exception($"{f.Id} no imprime: {string.Join(", ",faltan)}\n{Regex.Replace(Regex.Replace(hoja,"<[^>]+>"," "),"\\s+"," ")}");
   Check(!hoja.Contains("name=\"Datos[")&&(firma==null||hoja.Contains(nombre)),"La impresión lleva lo diligenciado y su firma: "+f.Id);
   foreach(var c in f.Campos.Where(c=>c.Columnas.Length>0&&c.Clave!="mediciones"&&f.Id!="sticker-mantenimiento-biomedica"))Check(c.Columnas.Select((k,i)=>(k,i)).Where(x=>!x.k.StartsWith("Fecha")&&!(x.k.Contains("mantenimiento")&&f.Id!="ronda-diaria-biomedica")).All(x=>hoja.Contains($"F3C{x.i}")),$"Imprime toda la cuadrícula {f.Id}/{c.Clave}");
   var id=Regex.Match(destino,"registro=(\\d+)").Groups[1].Value;Check((await Get("/TalentoHumano/GestionIntegral/Editar/"+id)).Contains("VALOR "),"Vuelve a abrir con sus datos: "+f.Id);await Get("/TalentoHumano/GestionIntegral/Detalle/"+id);await Get("/TalentoHumano/Formatos/Imprimir/"+f.Id);
   var texto=Regex.Replace(hoja,"<[^>]+>"," ");
   if(f.Id=="comparativo-biomedica")Check(texto.Contains("190")&&texto.Contains("1.190"),"El comparativo calcula IVA y total");
   if(f.Id=="desempeno-biomedica")Check(texto.Contains("121/81/94")&&Regex.IsMatch(texto,"(?<!NO )CUMPLE")&&texto.Contains("NO CUMPLE"),"La evaluación promedia y compara con los límites");
   pdfs.Add((f.Id,destino.Replace("auto=1","pdf=1")));
  }
  var mapa=await Get("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-desempeno-biomedica&plantilla=MAPA");Check(mapa.Contains("120/80/93")&&mapa.Contains("JS1511100003"),"La plantilla del equipo trae sus parámetros");
  if(salida!=null)foreach(var (id,url) in pdfs){var pdf=await (await web.GetAsync(url)).Content.ReadAsByteArrayAsync();Check(pdf is [0x25,0x50,0x44,0x46,..],"PDF de "+id);await File.WriteAllBytesAsync($"{salida}-{id}.pdf",pdf);}
 }
 /// <summary>GC-FOR-06 en Mantenimiento y Biomédica: cada área ve y firma solo sus órdenes.</summary>
 private static async Task OrdenesPorArea(WebApplication app,Action<bool,string> Check)
 {
  const string clave="Ensayo-2026x";int ajena=0;
  foreach(var (area,rol,id) in new[]{("mantenimiento","Mantenimiento","orden-compra-mantenimiento"),("biomedica","Biomédica","orden-compra-biomedica")})
  {
   string usuario,nombre;
   await using(var scope=app.Services.CreateAsyncScope())
   {
    var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var hash=BCrypt.Net.BCrypt.HashPassword(clave);
    var rolId=await db.Roles.Where(r=>r.nombre==rol).Select(r=>r.idRol).SingleAsync();var u=await db.Usuarios.Where(u=>u.estado&&u.idRol==rolId).OrderBy(u=>u.idCliente).FirstOrDefaultAsync();
    // En la copia puede no haber cuenta del área: se le presta el rol a otra cuenta activa.
    if(u==null){u=await db.Usuarios.Where(u=>u.estado&&u.Rol.nombre=="Usuario").OrderBy(u=>u.idCliente).FirstAsync();await db.Database.ExecuteSqlAsync($"UPDATE dbo.Usuarios SET idRol={rolId} WHERE idCliente={u.idCliente}");}
    usuario=u.usuario;nombre=u.nombre??u.usuario;await db.Database.ExecuteSqlAsync($"UPDATE dbo.Usuarios SET pass={hash},DebeCambiarClave=0 WHERE idCliente={u.idCliente}");
    var especialidad=area=="biomedica"?"Biomedica":"Mantenimiento";await db.Database.ExecuteSqlAsync($"INSERT dbo.AfProveedor(Nombre,Nit,Contacto,Telefono,Activo,Especialidad) SELECT x.* FROM(VALUES({"PROVEEDOR "+area},{"900-"+area},{"Contacto"},{"300"},1,{especialidad}))x(Nombre,Nit,Contacto,Telefono,Activo,Especialidad) WHERE NOT EXISTS(SELECT 1 FROM dbo.AfProveedor p WHERE p.Nit=x.Nit AND p.Especialidad=x.Especialidad)");
   }
   using var web=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new()}){BaseAddress=new(app.Urls.First())};
   async Task<string> Get(string url){var r=await web.GetAsync(url);var t=await r.Content.ReadAsStringAsync();if(r.StatusCode!=HttpStatusCode.OK)throw new Exception($"{url}: {(int)r.StatusCode} {r.Headers.Location} {t[..Math.Min(1500,t.Length)]}");return WebUtility.HtmlDecode(t);}
   string Token(string html)=>Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
   var entrada=await web.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{["usuario"]=usuario,["pass"]=clave,["__RequestVerificationToken"]=Token(await Get("/Cuenta/Login"))}));Check(entrada.StatusCode==HttpStatusCode.Redirect,"Ingreso de "+rol);
   var menu=await web.GetAsync("/TalentoHumano/Formatos/Compras"+(area=="biomedica"?"Biomedica":"Mantenimiento"));Check(menu.StatusCode==HttpStatusCode.Redirect&&menu.Headers.Location!.ToString().Contains("fmt-"+id),"El menú de "+rol+" abre sus órdenes");
   var lista=await Get(menu.Headers.Location!.ToString());Check(lista.Contains(rol.ToUpperInvariant()+" / GC-FOR-06")&&lista.Contains("/TalentoHumano/Formatos/Compras"),"Listado de órdenes de "+rol+" y acceso en el menú");
   var nuevo=await Get("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-"+id);Check(nuevo.Contains("PROVEEDOR "+area)&&!nuevo.Contains("PROVEEDOR "+(area=="biomedica"?"mantenimiento":"biomedica"))&&nuevo.Contains(">FARM</option>"),rol+" elige sus proveedores y centros de costo");
   var orden=FormatosInstitucionalesTh.Obtener(id);var datos=new Dictionary<string,string>{["__RequestVerificationToken"]=Token(nuevo),["Id"]="0",["Proceso"]=orden.Proceso.Codigo,["Titulo"]="x",["Descripcion"]="Orden de compra de ensayo",["Responsable"]=orden.NombreArea,["Fecha"]="2026-12-30",["Limite"]="2027-01-29",["despues"]="imprimir"};
   foreach(var c in orden.Campos)datos[$"Datos[{c.Clave}]"]=orden.Iniciales.GetValueOrDefault(c.Clave)??"";
   datos["Datos[numero]"]="26-"+area;datos["Datos[proveedor]"]="PROVEEDOR "+area;datos["Datos[nit]"]="900";datos["Datos[fecha]"]="2026-12-30";datos["Datos[items]"]="Repuesto | UCI | 3 | 1000 | 19 | ";datos["Datos[elaboro]"]="OTRO NOMBRE";
   var r=await web.PostAsync("/TalentoHumano/GestionIntegral/Nueva",new FormUrlEncodedContent(datos));if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(id+": "+string.Join(" ",Regex.Matches(await r.Content.ReadAsStringAsync(),"<li>(.*?)</li>").Select(m=>m.Groups[1].Value).Take(4)));
   var destino=r.Headers.Location!.ToString();var hoja=await Get(destino);Check(Regex.Matches(hoja,"Código: GC-FOR-06").Count==2&&Regex.Replace(hoja,"<[^>]+>","").Contains("$ 3.570")&&hoja.Contains(nombre)&&!hoja.Contains("OTRO NOMBRE"),rol+" guarda, calcula y firma su orden, con dos ejemplares por hoja");
   var registro=int.Parse(Regex.Match(destino,"registro=(\\d+)").Groups[1].Value);
   var opcion=await web.PostAsync("/TalentoHumano/Formatos/AgregarOpcion?modulo="+orden.Modulo,new FormUrlEncodedContent(new Dictionary<string,string>{["lista"]="centros-orden",["valor"]="PRUEBA "+area,["__RequestVerificationToken"]=Token(nuevo)}));Check(opcion.StatusCode==HttpStatusCode.OK,rol+" agrega un centro de costo");
   var fuera=await web.PostAsync("/TalentoHumano/Formatos/AgregarOpcion?modulo="+orden.Modulo,new FormUrlEncodedContent(new Dictionary<string,string>{["lista"]="marcas",["valor"]="X",["__RequestVerificationToken"]=Token(nuevo)}));Check(fuera.StatusCode==HttpStatusCode.BadRequest,rol+" no cambia las listas de Sistemas");
   foreach(var otra in new[]{"fmt-orden-compra",area=="biomedica"?"fmt-orden-compra-mantenimiento":"fmt-orden-compra-biomedica","fmt-acta-usuario"})Check((await web.GetAsync("/TalentoHumano/GestionIntegral/Nueva?proceso="+otra)).StatusCode!=HttpStatusCode.OK,rol+" no abre "+otra);
   if(ajena>0)Check((await web.GetAsync("/TalentoHumano/GestionIntegral/Detalle/"+ajena)).StatusCode!=HttpStatusCode.OK,rol+" no ve las órdenes de otra área");ajena=registro;
   var pdf=await web.GetAsync(destino.Replace("auto=1","pdf=1"));var bytes=await pdf.Content.ReadAsByteArrayAsync();Check(bytes is [0x25,0x50,0x44,0x46,..],"PDF de la orden de "+rol);if(Environment.GetEnvironmentVariable("OC_PDF") is {} salida)await File.WriteAllBytesAsync(salida+"-"+area+".pdf",bytes);
  }
 }
}
