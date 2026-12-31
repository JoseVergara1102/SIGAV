using System.Data;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;
using Sigav.Services.Inventario;

var root=Path.GetFullPath(args.FirstOrDefault()??".");var paquete=Path.Combine(root,"artifacts","carga-existencias","existencias-movimientos.json");
using var json=JsonDocument.Parse(await File.ReadAllTextAsync(paquete));var referencia=json.RootElement;
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5247");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();foreach(var b in new[]{"Seguridad","Inventario","Contabilidad"})builder.Configuration[$"ConnectionStrings:Sigav{b}Context"]=$"Server=(localdb)\\SigavEnsayo;Database=Sigav{b};Trusted_Connection=True;TrustServerCertificate=True";builder.Services.AddSeguridadSigav(builder.Configuration);
foreach(var worker in builder.Services.Where(s=>s.ServiceType==typeof(IHostedService)&&s.ImplementationType==typeof(Sigav.Services.TalentoHumano.ComunicacionesTalentoWorker)).ToArray())builder.Services.Remove(worker);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavInventarioContext>();var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
if(destino.InitialCatalog!="SigavInventario"||!destino.DataSource.EndsWith("SigavEnsayo"))throw new Exception("Se requiere la copia aislada SigavEnsayo.");
var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var admin=await seguridad.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin"&&u.estado);
var acceso=scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();acceso.HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"PruebaLocal"))};
var servicio=scope.ServiceProvider.GetRequiredService<InventarioService>();var pruebas=0;
void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);Console.WriteLine("OK: "+mensaje);pruebas++;}
async Task<string> Escalar(string consulta)
{
 await using var cn=new SqlConnection(destino.ConnectionString);await cn.OpenAsync();await using var cmd=new SqlCommand(consulta,cn);return Convert.ToString(await cmd.ExecuteScalarAsync())??"";
}
async Task Rechaza(Func<Task> accion,string mensaje){try{await accion();}catch(Exception e)when(e is ReglaInventarioException or InvalidOperationException||e is SqlException s&&s.Number is >=51200 and <=51299){Check(true,mensaje);return;}throw new Exception(mensaje);}
var corte=DateOnly.Parse(referencia.GetProperty("Corte").GetString()!);
int? Entero(JsonElement e,string campo)=>e.GetProperty(campo).ValueKind==JsonValueKind.Null?null:e.GetProperty(campo).GetInt32();
string? Texto(JsonElement e,string campo)=>e.GetProperty(campo).ValueKind==JsonValueKind.Null?null:e.GetProperty(campo).GetString();
var articulos=referencia.GetProperty("Articulos").EnumerateArray().ToDictionary(e=>e.GetProperty("Id").GetInt32(),e=>e.Clone());
var bodegas=referencia.GetProperty("Bodegas").EnumerateArray().Select(e=>e.GetProperty("Id").GetInt32()).ToHashSet();
var unidades=referencia.GetProperty("Unidades").EnumerateArray().Select(e=>e.GetProperty("Id").GetInt32()).ToHashSet();
var posiciones=referencia.GetProperty("Posiciones").EnumerateArray().ToDictionary(e=>e.GetProperty("Id").GetInt32(),e=>new Posicion(e.GetProperty("UnidadId").GetInt32(),e.GetProperty("ArticuloId").GetInt32(),e.GetProperty("BodegaId").GetInt32(),Entero(e,"UbicacionId"),Texto(e,"Lote"),Texto(e,"Vence") is{} fecha?DateOnly.Parse(fecha):null));
var movimientos=referencia.GetProperty("Movimientos").EnumerateArray().Select(e=>new Movimiento(e[0].GetInt32(),posiciones[e[0].GetInt32()],DateOnly.Parse(e[1].GetString()!),e[2].GetInt32(),e[3].GetDecimal(),e[4].GetDecimal())).ToList();
List<(Posicion Posicion,decimal Cantidad)> Esperados(FiltroExistenciasIv f)
{
 var fecha=f.Corte??corte;
 // Equivalencia de lotes en la intercalación SQL: ignora mayúsculas y espacios finales.
 return movimientos.Where(m=>m.Fecha<=fecha).GroupBy(m=>m.Posicion with{Lote=m.Posicion.Lote?.TrimEnd(' ').ToUpperInvariant()}).Select(g=>(Posicion:g.Key,Cantidad:g.Sum(m=>m.Cantidad))).Where(x=>x.Cantidad>0&&unidades.Contains(x.Posicion.Unidad)&&bodegas.Contains(x.Posicion.Bodega)&&articulos.TryGetValue(x.Posicion.Articulo,out var a)&&Entero(a,"GrupoId")!=null&&Entero(a,"FabricanteId")!=null).Where(x=>
 {
  var p=x.Posicion;var a=articulos[p.Articulo];var fechaVence=p.Vence==new DateOnly(1900,1,1)?null:p.Vence;
  return(f.UnidadId==null||p.Unidad==f.UnidadId)&&(f.BodegaId==null||p.Bodega==f.BodegaId)&&(f.UbicacionId==null||p.Ubicacion==f.UbicacionId)&&(f.ArticuloId==null||p.Articulo==f.ArticuloId)&&(f.GrupoId==null||Entero(a,"GrupoId")==f.GrupoId)&&(f.FabricanteId==null||Entero(a,"FabricanteId")==f.FabricanteId)&&(string.IsNullOrWhiteSpace(f.Lote)||p.Lote==f.Lote)&&(f.Vence==null||p.Vence==f.Vence)&&(string.IsNullOrWhiteSpace(f.Q)||new[]{Texto(a,"Codigo"),Texto(a,"Nombre"),Texto(a,"Fabricante"),p.Lote}.Any(t=>t?.Contains(f.Q,StringComparison.OrdinalIgnoreCase)==true))&&(f.Estado==null||f.Estado=="vencido"&&fechaVence<fecha||f.Estado=="vence"&&fechaVence>=fecha&&fechaVence<=fecha.AddDays(90));
 }).ToList();
}
async Task<DataSet> Verificar(FiltroExistenciasIv f,string mensaje)
{
 var esperado=Esperados(f);var ds=await servicio.ExistenciasCargadas(f);var resumen=ds.Tables[0].Rows[0];
 if(resumen.I("Total")!=esperado.Count||resumen.D("CantidadTotal")!=esperado.Sum(p=>p.Cantidad))Console.WriteLine($"CONTROL: posiciones {resumen.I("Total")} / {esperado.Count}; cantidad {resumen.D("CantidadTotal")} / {esperado.Sum(p=>p.Cantidad)}.");
 Check(resumen.I("Total")==esperado.Count&&resumen.D("CantidadTotal")==esperado.Sum(p=>p.Cantidad)&&resumen.I("Articulos")==esperado.Select(p=>p.Posicion.Articulo).Distinct().Count()&&resumen.I("Bodegas")==esperado.Select(p=>p.Posicion.Bodega).Distinct().Count(),mensaje);
 Check(ds.Tables[0].Rows.Cast<DataRow>().Where(r=>r["Numero"]!=DBNull.Value).All(r=>esperado.Any(e=>e.Posicion.Articulo==r.I("ArticuloId")&&e.Posicion.Bodega==r.I("BodegaId")&&e.Posicion.Unidad==r.I("UnidadId")&&e.Cantidad==r.D("Cantidad"))),"Detalle consistente: "+mensaje);
 var desde=f.Desde??new DateOnly((f.Corte??corte).Year,(f.Corte??corte).Month,1);var hasta=f.Corte??corte;var claves=esperado.Select(e=>e.Posicion).ToHashSet();var incluidos=movimientos.Where(m=>m.Fecha<=hasta&&claves.Contains(m.Posicion with{Lote=m.Posicion.Lote?.TrimEnd(' ').ToUpperInvariant()})).ToList();
 Check(resumen.D("InicialTotal")==incluidos.Where(m=>m.Fecha<desde).Sum(m=>m.Cantidad)&&resumen.D("EntradasTotal")==incluidos.Where(m=>m.Fecha>=desde).Sum(m=>m.Entrada)&&resumen.D("SalidasTotal")==incluidos.Where(m=>m.Fecha>=desde).Sum(m=>m.Salida)&&resumen.D("InicialTotal")+resumen.D("EntradasTotal")-resumen.D("SalidasTotal")==resumen.D("CantidadTotal"),"Saldo inicial + entradas - salidas = existencia: "+mensaje);
 Check(ds.Tables[1].Rows.Cast<DataRow>().Sum(r=>r.D("Entradas"))==resumen.D("EntradasTotal")&&ds.Tables[1].Rows.Cast<DataRow>().Sum(r=>r.D("Salidas"))==resumen.D("SalidasTotal"),"Los tipos de movimiento suman el total: "+mensaje);
 return ds;
}
var propioAntes=await Escalar("SELECT CONCAT((SELECT COUNT(*) FROM dbo.IvSaldo),':',(SELECT COUNT(*) FROM dbo.IvMovimiento),':',(SELECT COUNT(*) FROM dbo.IvDocumento),':',(SELECT ISNULL(SUM(Cantidad),0) FROM dbo.IvSaldo));");
var cargasAntes=await Escalar("SELECT COUNT(*) FROM dbo.IvCargaExistencia;");
var carpeta=Path.Combine(root,"artifacts","existencias-carga-ui");Directory.CreateDirectory(carpeta);
try
{
 var opciones=await servicio.OpcionesExistencias();Check(opciones.Tables.Count==6&&opciones.Tables[0].Rows.Count==1,"La consulta obtiene carga y filtros exclusivamente desde la base local");
 var todo=await Verificar(new(){Corte=corte},"Total y posiciones coinciden con la reconstrucción independiente del archivo");
 Check(todo.Tables[0].Rows[0].I("Total")==referencia.GetProperty("Control").GetProperty("Posiciones").GetInt32()&&todo.Tables[0].Rows[0].D("CantidadTotal")==referencia.GetProperty("Control").GetProperty("Cantidad").GetDecimal(),"La carga concilia exactamente con los controles de extracción");
 // Fin de mes: el neto mensual del origen es un control independiente de los movimientos.
 foreach(var fin in new[]{new DateOnly(2025,12,31),new DateOnly(2026,11,30)})
 {
  var mensual=referencia.GetProperty("Existencias").EnumerateArray().Where(e=>DateOnly.Parse(e.GetProperty("Fecha").GetString()!)<=fin).GroupBy(e=>(e.GetProperty("ArticuloId").GetInt32(),e.GetProperty("BodegaId").GetInt32(),(Texto(e,"Lote")??"").TrimEnd(' ').ToUpperInvariant(),Texto(e,"Vence")??"1900-01-01")).Select(g=>g.Sum(e=>e.GetProperty("Cantidad").GetDecimal())).Where(q=>q>0).ToList();
  var r=(await servicio.ExistenciasCargadas(new(){Corte=fin})).Tables[0].Rows[0];Check(r.D("CantidadTotal")==mensual.Sum()&&r.I("Total")==mensual.Count,"El cierre "+fin.ToString("yyyy-MM-dd")+" coincide con el saldo mensual del origen");
 }
 var muestra=Esperados(new(){Corte=corte}).First();var articulo=articulos[muestra.Posicion.Articulo];
 foreach(var (f,nombre) in new (FiltroExistenciasIv,string)[]{
  (new(){Corte=corte,BodegaId=muestra.Posicion.Bodega},"Bodega"),(new(){Corte=corte,ArticuloId=muestra.Posicion.Articulo},"Artículo por identificador"),
  (new(){Corte=corte,Q=Texto(articulo,"Codigo")},"Búsqueda por código"),(new(){Corte=corte,GrupoId=Entero(articulo,"GrupoId")},"Grupo"),(new(){Corte=corte,FabricanteId=Entero(articulo,"FabricanteId")},"Fabricante"),
  (new(){Corte=corte,Lote=muestra.Posicion.Lote},"Lote exacto"),(new(){Corte=corte,Vence=muestra.Posicion.Vence},"Vencimiento exacto"),(new(){Corte=corte,Estado="vencido"},"Vencidos al corte"),(new(){Corte=corte,Estado="vence"},"Próximos a vencer"),
  (new(){Corte=new DateOnly(2025,12,31)},"Acumulado histórico al corte"),(new(){Corte=new DateOnly(2026,9,15)},"Corte a mitad de mes: solo movimientos hasta la fecha"),(new(){Corte=new DateOnly(2026,12,15),Desde=new DateOnly(2026,12,10)},"Rango dentro del mes"),(new(){Corte=corte,Desde=new DateOnly(2024,1,1)},"Historia completa desde el saldo inicial"),(new(){Corte=corte,Q="%"},"Porcentaje literal"),(new(){Corte=corte,Q="' OR 1=1--"},"Búsqueda parametrizada"),(new(){Corte=corte,BodegaId=int.MaxValue},"Filtro sin resultados")})await Verificar(f,nombre);
 var ultima=await servicio.ExistenciasCargadas(new(){Corte=corte,Pagina=100000});Check(ultima.Tables[0].Rows[0].I("Pagina")==Math.Max(1,(todo.Tables[0].Rows[0].I("Total")+19)/20),"La paginación fuera de rango conserva totales y muestra la última página");
 var exportado=await servicio.ExistenciasCargadas(new(){Corte=corte},true);Check(exportado.Tables[0].Rows.Count==Esperados(new(){Corte=corte}).Count&&exportado.Tables[0].Rows.Cast<DataRow>().Sum(r=>r.D("Cantidad"))==referencia.GetProperty("Control").GetProperty("Cantidad").GetDecimal(),"La exportación contiene todas las posiciones, sin limitarse a la página");
 var ordenado=await servicio.ExistenciasCargadas(new(){Corte=corte,Orden="cantidad"});var cantidades=ordenado.Tables[0].Rows.Cast<DataRow>().Select(r=>r.D("Cantidad")).ToList();Check(cantidades.SequenceEqual(cantidades.OrderDescending()),"Orden por mayor existencia");
 await Rechaza(()=>servicio.ExistenciasCargadas(new(){Corte=corte,Orden="invalido"}),"Se rechazan órdenes no permitidos");
 await Rechaza(()=>servicio.ExistenciasCargadas(new(){Corte=DateOnly.FromDateTime(DateTime.UtcNow.AddYears(2))}),"No se presentan fechas posteriores a la captura como información disponible");
 var reutilizado=await CargaExistenciasInventario.Ejecutar(db,admin.idCliente,paquete,true);Check(reutilizado.Contains("\"Reutilizado\":true")&&await Escalar("SELECT COUNT(*) FROM dbo.IvCargaExistencia;")==cargasAntes,"Repetir el mismo archivo no duplica datos");
 var primera=posiciones.First(p=>p.Value.Articulo==muestra.Posicion.Articulo&&p.Value.Bodega==muestra.Posicion.Bodega&&movimientos.Where(m=>m.PosicionId==p.Key).Sum(m=>m.Cantidad)>0).Key;
 // Kardex de una posición: el saldo final es la existencia y cada fila acumula entradas menos salidas.
 var esperadosKardex=movimientos.Where(m=>m.PosicionId==primera).ToList();var kardex=await servicio.KardexCargado(primera,new DateOnly(2024,1,1),corte);var filasKardex=kardex.Tables[1].Rows.Cast<DataRow>().ToList();
 var saldo=0m;Check(filasKardex.Count==esperadosKardex.Count&&filasKardex.All(r=>(saldo+=r.D("Entrada")-r.D("Salida"))==r.D("Saldo"))&&saldo==esperadosKardex.Sum(m=>m.Cantidad)&&kardex.Tables[0].Rows[0].D("Cantidad")==saldo,"El kardex acumula entradas menos salidas hasta la existencia");
 await Rechaza(()=>servicio.KardexCargado(int.MaxValue,null,null),"Se rechaza una posición inexistente");
 await Rechaza(()=>servicio.ExistenciasCargadas(new(){Corte=corte,Desde=corte.AddDays(1)}),"La fecha inicial no puede superar el corte");
 // Paquete reducido a un artículo: ejerce los controles de la carga sin repetir la importación completa.
 var ids=posiciones.Where(p=>p.Value.Articulo==muestra.Posicion.Articulo).Select(p=>p.Key).ToHashSet();
 JsonObject Reducido()
 {
  JsonArray Filtrar(string tabla,Func<JsonElement,bool> f)=>new(referencia.GetProperty(tabla).EnumerateArray().Where(f).Select(e=>JsonNode.Parse(e.GetRawText())).ToArray());
  var p=new JsonObject{["Formato"]=2,["Origen"]="EXISTENCIAS_OPERATIVAS",["Capturado"]=DateTimeOffset.Parse(referencia.GetProperty("Capturado").GetString()!).AddMilliseconds(1).ToString("o"),["Corte"]=corte.ToString("yyyy-MM-dd")};
  foreach(var t in new[]{"Unidades","Articulos","Bodegas","Ubicaciones"})p[t]=Filtrar(t,_=>true);
  p["Existencias"]=Filtrar("Existencias",e=>e.GetProperty("ArticuloId").GetInt32()==muestra.Posicion.Articulo);p["Posiciones"]=Filtrar("Posiciones",e=>ids.Contains(e.GetProperty("Id").GetInt32()));p["Movimientos"]=Filtrar("Movimientos",e=>ids.Contains(e[0].GetInt32()));
  p["Recuento"]=new JsonObject(new[]{"Unidades","Articulos","Bodegas","Ubicaciones","Existencias","Posiciones","Movimientos"}.Select(t=>KeyValuePair.Create(t,(JsonNode?)p[t]!.AsArray().Count)));
  var e=Esperados(new(){Corte=corte,ArticuloId=muestra.Posicion.Articulo});p["Control"]=new JsonObject{["Posiciones"]=e.Count,["Cantidad"]=e.Sum(x=>x.Cantidad)};return p;
 }
 var prueba=Path.Combine(carpeta,"simulacion.json");
 async Task Importar(JsonObject p,bool aplicar){await File.WriteAllTextAsync(prueba,p.ToJsonString());await CargaExistenciasInventario.Ejecutar(db,admin.idCliente,prueba,aplicar);}
 async Task Rechazado(JsonObject p,string texto,string mensaje)
 {
  try{await Importar(p,true);}catch(Exception e)when(e.Message.Contains(texto)){Check(await Escalar("SELECT COUNT(*) FROM dbo.IvCargaExistencia;")==cargasAntes,mensaje);return;}throw new Exception(mensaje);
 }
 await Importar(Reducido(),false);Check(await Escalar("SELECT COUNT(*) FROM dbo.IvCargaExistencia;")==cargasAntes,"La simulación revierte la carga completa");
 var alterado=Reducido();alterado["Control"]!["Cantidad"]=alterado["Control"]!["Cantidad"]!.GetValue<decimal>()+1;await Rechazado(alterado,"no concilia con el total","Una copia que no concilia con el total es rechazada");
 alterado=Reducido();var fila=alterado["Movimientos"]![0]!;fila[3]=fila[3]!.GetValue<decimal>()+1;await Rechazado(alterado,"saldos mensuales","Una entrada alterada no concilia con el saldo mensual y es rechazada");
 alterado=Reducido();alterado["Movimientos"]!.AsArray().RemoveAt(0);await Rechazado(alterado,"está incompleto","Un paquete con movimientos faltantes es rechazado");
 alterado=Reducido();alterado["Formato"]=1;await Rechazado(alterado,"formato 2","Un paquete sin movimientos (formato 1) es rechazado");File.Delete(prueba);
 Check(await Escalar("SELECT COUNT(*) FROM sys.sql_expression_dependencies WHERE referencing_id IN(OBJECT_ID('dbo.usp_Iv_ExistenciasImportadas'),OBJECT_ID('dbo.usp_Iv_ImportarExistencias')) AND referenced_database_name IS NOT NULL;")=="0","La carga y la consulta no tienen dependencias de bases externas");
 await app.StartAsync();
 var auth=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
 var principal=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
 var cookie=auth.TicketDataFormat.Protect(new AuthenticationTicket(principal,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(15)},CookieAuthenticationDefaults.AuthenticationScheme));
 using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri("http://127.0.0.1:5247")};cliente.DefaultRequestHeaders.Add("Cookie",auth.Cookie.Name+"="+cookie);
 foreach(var ruta in new[]{"/Inventario/Existencias","/Inventario/Existencias?bodegaId="+muestra.Posicion.Bodega,"/Inventario/Existencias?pagina=2","/Inventario/Existencias?origen=local","/Inventario/Existencias/MovimientosCargados/"+primera+"?desde=2024-01-01"})
 {
  var r=await cliente.GetAsync(ruta);var html=await r.Content.ReadAsStringAsync();Check(r.StatusCode==HttpStatusCode.OK,"Pantalla operativa: "+ruta);Check(!html.Contains("sisma",StringComparison.OrdinalIgnoreCase),"La interfaz usa nombres institucionales");
 }
 var filtroHttp=await cliente.GetStringAsync("/Inventario/Existencias?bodegaId="+muestra.Posicion.Bodega);Check(filtroHttp.Contains("<strong>"+Esperados(new(){Corte=corte,BodegaId=muestra.Posicion.Bodega}).Count.ToString("N0")+"</strong>"),"El formulario enlaza los filtros de consulta del servidor");
 var csv=await cliente.GetAsync("/Inventario/Existencias/ExportarCargadas?corte="+corte.ToString("yyyy-MM-dd"));Check(csv.StatusCode==HttpStatusCode.OK&&csv.Content.Headers.ContentType?.MediaType=="text/csv"&&(await csv.Content.ReadAsStringAsync()).Contains("Codigo;Articulo;Fabricante"),"CSV autenticado disponible con los mismos filtros");
 using var anonimo=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=cliente.BaseAddress};Check((await anonimo.GetAsync("/Inventario/Existencias")).StatusCode==HttpStatusCode.Redirect,"La consulta exige autenticación");
 Check(await Escalar("SELECT CONCAT((SELECT COUNT(*) FROM dbo.IvSaldo),':',(SELECT COUNT(*) FROM dbo.IvMovimiento),':',(SELECT COUNT(*) FROM dbo.IvDocumento),':',(SELECT ISNULL(SUM(Cantidad),0) FROM dbo.IvSaldo));")==propioAntes,"La carga no modifica saldos ni documentos propios de SIGAV");
 Console.WriteLine($"RESULTADO: {pruebas} comprobaciones correctas.");
 if(args.Contains("--visual"))
 {
  var stop=Path.Combine(carpeta,"detener");if(File.Exists(stop))File.Delete(stop);await File.WriteAllTextAsync(Path.Combine(carpeta,"sesion.json"),JsonSerializer.Serialize(new{cookie=auth.Cookie.Name,value=cookie,bodega=muestra.Posicion.Bodega,corte=corte.ToString("yyyy-MM-dd")}));Console.WriteLine("VISUAL_LISTO: http://127.0.0.1:5247");
  for(var n=0;n<600&&!File.Exists(stop);n++)await Task.Delay(1000);File.Delete(Path.Combine(carpeta,"sesion.json"));if(File.Exists(stop))File.Delete(stop);
 }
}
finally{await app.StopAsync();}
record Posicion(int Unidad,int Articulo,int Bodega,int? Ubicacion,string? Lote,DateOnly? Vence);
record Movimiento(int PosicionId,Posicion Posicion,DateOnly Fecha,int Tipo,decimal Entrada,decimal Salida){public decimal Cantidad=>Entrada-Salida;}
