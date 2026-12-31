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

// Recalcula la planeación en memoria, desde los archivos de carga, y la compara con el procedimiento.
var root=Path.GetFullPath(args.FirstOrDefault()??".");var carga=Path.Combine(root,"artifacts","carga-existencias");var archivo=Path.Combine(carga,"referencias-abastecimiento.json");
using var json=JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(carga,"existencias-movimientos.json")));using var json2=JsonDocument.Parse(await File.ReadAllBytesAsync(archivo));
var corte=DateOnly.Parse(json.RootElement.GetProperty("Corte").GetString()!);
var articulos=json.RootElement.GetProperty("Articulos").EnumerateArray().Where(a=>a.GetProperty("GrupoId").ValueKind!=JsonValueKind.Null&&a.GetProperty("FabricanteId").ValueKind!=JsonValueKind.Null).ToDictionary(a=>a.GetProperty("Id").GetInt32(),a=>a.GetProperty("Activo").GetBoolean());
var posiciones=json.RootElement.GetProperty("Posiciones").EnumerateArray().Select(p=>new Pos(p.GetProperty("Id").GetInt32(),p.GetProperty("ArticuloId").GetInt32(),p.GetProperty("BodegaId").GetInt32(),DateOnly.Parse(p.GetProperty("Vence").GetString()!))).Where(p=>articulos.ContainsKey(p.Articulo)).ToDictionary(p=>p.Id);
var movs=json.RootElement.GetProperty("Movimientos").EnumerateArray().Where(m=>posiciones.ContainsKey(m[0].GetInt32())).Select(m=>new Mov(posiciones[m[0].GetInt32()],DateOnly.Parse(m[1].GetString()!),m[2].GetInt32(),m[3].GetDecimal(),m[4].GetDecimal())).ToList();
var costos=json2.RootElement.GetProperty("Costos").EnumerateArray().GroupBy(c=>c[0].GetInt32()).ToDictionary(g=>g.Key,g=>g.Select(c=>(Fecha:DateOnly.Parse(c[1].GetString()!),Costo:c[2].GetDecimal())).OrderBy(c=>c.Fecha).ToList());
var entregas=json2.RootElement.GetProperty("Entregas").EnumerateArray().Select(e=>(Articulo:e[1].GetInt32(),Bodega:e[2].GetInt32(),Recibido:DateOnly.Parse(e[4].GetString()!),Dias:DateOnly.Parse(e[4].GetString()!).DayNumber-DateOnly.Parse(e[3].GetString()!).DayNumber)).Where(e=>e.Dias is >=0 and <=180).ToList();
decimal? Costo(int articulo,DateOnly fecha){if(!costos.TryGetValue(articulo,out var l))return null;var i=l.FindLastIndex(c=>c.Fecha<=fecha);return i<0?null:l[i].Costo;}
var sinFecha=new DateOnly(1900,1,1);

var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5249");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();foreach(var b in new[]{"Seguridad","Inventario","Contabilidad"})builder.Configuration[$"ConnectionStrings:Sigav{b}Context"]=$"Server=(localdb)\\SigavEnsayo;Database=Sigav{b};Trusted_Connection=True;TrustServerCertificate=True";builder.Services.AddSeguridadSigav(builder.Configuration);
foreach(var worker in builder.Services.Where(s=>s.ServiceType==typeof(IHostedService)&&s.ImplementationType==typeof(Sigav.Services.TalentoHumano.ComunicacionesTalentoWorker)).ToArray())builder.Services.Remove(worker);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavInventarioContext>();var cs=db.Database.GetConnectionString()!;
if(!cs.Contains("SigavEnsayo"))throw new Exception("Se requiere la copia aislada SigavEnsayo.");
var admin=await scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>().Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin"&&u.estado);
scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"PruebaLocal"))};
var servicio=scope.ServiceProvider.GetRequiredService<InventarioService>();var pruebas=0;
void Check(bool ok,string mensaje){if(!ok)throw new Exception("FALLÓ: "+mensaje);Console.WriteLine("OK: "+mensaje);pruebas++;}
async Task<string> Escalar(string q){await using var cn=new SqlConnection(cs);await cn.OpenAsync();await using var cmd=new SqlCommand(q,cn);return Convert.ToString(await cmd.ExecuteScalarAsync())??"";}
async Task Rechaza(Func<Task> accion,string mensaje){try{await accion();}catch(Exception e)when(e is ReglaInventarioException||e is SqlException s&&s.Number is >=51200 and <=51299){Check(true,mensaje);return;}throw new Exception("FALLÓ: "+mensaje);}
static bool Cerca(double a,decimal b,double tolerancia=0.011)=>Math.Abs(a-(double)b)<=tolerancia;
List<DataRow> Filas(DataSet ds)=>ds.Tables[0].Rows.Cast<DataRow>().ToList();
static double Desv(List<double> x)=>x.Count<2?0:Math.Sqrt(x.Sum(v=>Math.Pow(v-x.Average(),2))/(x.Count-1));

async Task Pedido(FiltroProyeccionIv f,string nombre)
{
 var fin=f.Corte??corte;var inicio=fin.AddMonths(-f.Meses).AddDays(1);var rango=fin.DayNumber-inicio.DayNumber+1;var porBodega=f.Nivel=="bodega"||f.BodegaId!=null;
 var filas=Filas(await servicio.Proyeccion("Pedido",f,true)).ToDictionary(r=>(r.I("ArticuloId"),r.I("BodegaId")));
 var general=entregas.Where(e=>e.Recibido<=fin).Select(e=>(double)e.Dias).ToList();var esperadas=0;var errores=new List<string>();
 foreach(var g in movs.Where(m=>m.Fecha<=fin&&(f.BodegaId==null||m.P.Bodega==f.BodegaId)).GroupBy(m=>(m.P.Articulo,porBodega?m.P.Bodega:0)))
 {
  var saldos=g.GroupBy(m=>m.P).Select(p=>(p.Key.Vence,Q:p.Sum(m=>m.Entrada-m.Salida))).Where(p=>p.Q>0).ToList();var util=saldos.Where(p=>p.Vence==sinFecha||p.Vence>=fin).Sum(p=>p.Q);var vencida=saldos.Sum(p=>p.Q)-util;
  var dias=g.Where(m=>m.Fecha>=inicio&&(m.Tipo is 2 or 4 or 23||f.Traslados&&porBodega&&m.Tipo==6)).GroupBy(m=>m.Fecha).Select(d=>(double)d.Sum(m=>m.Salida-m.Entrada)).ToList();var consumo=dias.Sum();var activo=articulos[g.Key.Articulo];
  if(!(consumo>0&&(activo||util>0)||util+vencida>0))continue;esperadas++;
  if(!filas.TryGetValue(g.Key,out var r)){errores.Add("falta "+g.Key);continue;}
  var edad=fin.DayNumber-g.Min(m=>m.Fecha).DayNumber+1;var n=edad>=rango||rango<=30?rango:Math.Max(30,edad);var d=consumo>0?consumo/n:0;var var2=d>0?Math.Max(0,(dias.Sum(x=>x*x)-n*d*d)/(n-1)):0;
  var propias=entregas.Where(e=>e.Recibido<=fin&&e.Articulo==g.Key.Articulo).ToList();var muestra=propias.Where(e=>e.Bodega==g.Key.Item2).Select(e=>(double)e.Dias).ToList();if(muestra.Count==0)muestra=propias.Select(e=>(double)e.Dias).ToList();if(muestra.Count==0)muestra=general;
  var entrega=muestra.Average();var reserva=d>0?1.65*Math.Sqrt(entrega*var2+d*d*Math.Pow(Desv(muestra),2)):0;var rop=d*entrega+reserva;var u=(double)util;
  var estado=d<=0?"sinconsumo":u<=0?"agotado":u<=d*entrega?"critico":u<=rop?"reordenar":u>d*(entrega+180)?"exceso":"adecuado";var sugerido=activo&&d>0&&u<=rop?Math.Ceiling(Math.Round(d*(entrega+f.DiasPedido)+reserva-u,6)):0;
  if(r.D("Utilizable")!=util||r.D("Vencida")!=vencida||!Cerca(consumo,r.D("Consumo"))||!Cerca(d*30,r.D("Mensual"))||!Cerca(reserva,r.D("Seguridad"))||!Cerca(rop,r.D("Reorden"))||r.S("Estado")!=estado||!Cerca(sugerido,r.D("Sugerido"))||r.B("Esporadico")!=(consumo>0&&dias.Count(x=>x>0)<2*f.Meses))errores.Add($"{g.Key}: {estado}/{r.S("Estado")} {sugerido}/{r.D("Sugerido")} {rop:N3}/{r.D("Reorden")}");
 }
 foreach(var e in errores.Take(5))Console.WriteLine("  "+e);
 Check(errores.Count==0&&esperadas==filas.Count,$"Pedido {nombre}: {esperadas} líneas iguales al recálculo independiente");
}
var propioAntes=await Escalar("SELECT CONCAT((SELECT COUNT(*) FROM dbo.IvSaldo),':',(SELECT COUNT(*) FROM dbo.IvMovimiento),':',(SELECT COUNT(*) FROM dbo.IvOrden));");
var carpeta=Path.Combine(root,"artifacts","proyeccion-ui");Directory.CreateDirectory(carpeta);
try
{
 await Pedido(new(),"institucional");await Pedido(new(){Nivel="bodega",Traslados=true,Meses=6,DiasPedido=45},"por bodega con traslados");await Pedido(new(){Corte=new DateOnly(2025,8,17),Meses=1},"histórico a mitad de mes");
 var bodega=movs.Where(m=>m.Tipo==2).GroupBy(m=>m.P.Bodega).OrderByDescending(g=>g.Count()).First().Key;await Pedido(new(){BodegaId=bodega},"de una bodega");
 var todos=await servicio.Proyeccion("Pedido",new());var s=todos.Tables[2].Rows[0];Check(new[]{"Agotado","Critico","Reordenar","Adecuado","Exceso","SinConsumo"}.Sum(c=>s.I(c))==s.I("Lineas")&&todos.Tables[1].Rows[0].I("Total")==s.I("Lineas")&&todos.Tables[0].Rows.Count==20,"Los estados suman todas las líneas y la página trae 20");
 foreach(var (estado,campo) in new[]{("agotado","Agotado"),("pedir","Pedir"),("exceso","Exceso")})Check((await servicio.Proyeccion("Pedido",new(){Estado=estado})).Tables[1].Rows[0].I("Total")==s.I(campo),"El filtro de estado coincide con su contador: "+estado);
 var clases=Filas(await servicio.Proyeccion("Pedido",new(),true)).Where(r=>r.D("ValorConsumo")>0).OrderByDescending(r=>r.D("ValorConsumo")).ToList();Check(clases.First().S("Clase")=="A"&&clases.Last().S("Clase")=="C"&&clases.Zip(clases.Skip(1)).All(p=>string.CompareOrdinal(p.First.S("Clase"),p.Second.S("Clase"))<=0),"La clasificación ABC sigue el valor consumido");

 // Vencimientos: simulación lote a lote del consumo por orden de vencimiento.
 var venc=Filas(await servicio.Proyeccion("Vencimientos",new(),true)).ToDictionary(r=>r.I("PosicionId"));var ini=corte.AddMonths(-3).AddDays(1);var base3=corte.DayNumber-ini.DayNumber+1;var mal=0;var total=0;
 foreach(var g in movs.Where(m=>m.Fecha<=corte).GroupBy(m=>m.P.Articulo))
 {
  var d=Math.Max(0,(double)g.Where(m=>m.Fecha>=ini&&m.Tipo is 2 or 4 or 23&&m.Fecha>=ini).Sum(m=>m.Salida-m.Entrada))/base3;double consumido=0;
  foreach(var l in g.GroupBy(m=>m.P).Select(p=>(P:p.Key,Q:(double)p.Sum(m=>m.Entrada-m.Salida))).Where(p=>p.Q>0&&p.P.Vence!=sinFecha).OrderBy(p=>p.P.Vence).ThenBy(p=>p.P.Id))
  {
   total++;var dias=l.P.Vence.DayNumber-corte.DayNumber;var usado=dias<0?0:Math.Clamp(d*dias-consumido,0,l.Q);consumido+=usado;
   if(!venc.TryGetValue(l.P.Id,out var r)||!Cerca(l.Q-usado,r.D("Riesgo"))||!Cerca(l.Q,r.D("Cantidad"))){if(mal++<5)Console.WriteLine($"  {l.P}: {l.Q-usado:N3}/{r?.D("Riesgo")}");}
  }
 }
 Check(mal==0&&total==venc.Count,$"Riesgo de vencimiento: {total} lotes iguales a la simulación lote a lote");
 var rangos=(await servicio.Proyeccion("Vencimientos",new())).Tables[3].Rows.Cast<DataRow>().ToList();Check(rangos.Count==5&&rangos.Sum(r=>r.I("Lotes"))==total&&rangos[0].I("Lotes")==venc.Values.Count(r=>DateOnly.FromDateTime((DateTime)r["Vence"])<corte),"Los rangos cubren todos los lotes y separan los vencidos");
 Check((await servicio.Proyeccion("Vencimientos",new(){BodegaId=bodega},true)).Tables[0].Rows.Cast<DataRow>().All(r=>r.I("BodegaId")==bodega&&r.D("Riesgo")==venc[r.I("PosicionId")].D("Riesgo")),"Filtrar por bodega no cambia el riesgo institucional de cada lote");

 var quietos=movs.Where(m=>m.Fecha<=corte).GroupBy(m=>(m.P.Articulo,m.P.Bodega)).Select(g=>(g.Key,Q:g.GroupBy(m=>m.P).Select(p=>p.Sum(m=>m.Entrada-m.Salida)).Where(q=>q>0).Sum(),Dias:corte.DayNumber-g.Where(m=>m.Tipo is 1 or 2 or 5 or 6 or 8 or 10 or 11 or 12 or 14 or 23).Select(m=>m.Fecha).Append(g.Min(m=>m.Fecha)).Max().DayNumber)).Where(x=>x.Q>0&&x.Dias>=90).ToDictionary(x=>x.Key,x=>x);
 var sin=Filas(await servicio.Proyeccion("SinMovimiento",new(),true));Check(sin.Count==quietos.Count&&sin.All(r=>quietos.TryGetValue((r.I("ArticuloId"),r.I("BodegaId")),out var q)&&q.Q==r.D("Cantidad")&&q.Dias==r.I("DiasSin")),$"Existencias detenidas: {sin.Count} posiciones iguales al recálculo");

 var valores=movs.Where(m=>m.Fecha<=corte).GroupBy(m=>m.P).Select(p=>(p.Key,Q:p.Sum(m=>m.Entrada-m.Salida))).Where(p=>p.Q>0).ToList();var valor=valores.Sum(p=>p.Q*(Costo(p.Key.Articulo,corte)??0));var consumoValor=movs.Where(m=>m.Fecha>=ini&&m.Fecha<=corte&&m.Tipo is 2 or 4 or 23).Where(m=>m.Fecha>=ini&&m.Fecha<=corte).Sum(m=>(m.Salida-m.Entrada)*(Costo(m.P.Articulo,m.Fecha)??0));
 foreach(var nivel in new[]{"grupo","bodega","articulo"}){var r=(await servicio.Proyeccion("Valorizacion",new(){Nivel=nivel})).Tables[2].Rows[0];Check(Math.Abs(r.D("Valor")-valor)<1&&Math.Abs(r.D("ValorConsumo")-consumoValor)<1&&r.D("Cantidad")==valores.Sum(p=>p.Q),$"Valorización por {nivel}: {r.D("Valor"):N2} y consumo {r.D("ValorConsumo"):N2} concilian");}
 Check(Math.Abs(valor-json2.RootElement.GetProperty("Control").GetProperty("Valor").GetDecimal())<0.01m,"El valor coincide con el control calculado en el origen");
 var exist=(await servicio.ExistenciasCargadas(new(){Corte=corte})).Tables[0].Rows[0];Check(exist.D("CantidadTotal")==valores.Sum(p=>p.Q),"La planeación parte de la misma existencia que la consulta principal");

 await Rechaza(()=>servicio.Proyeccion("Pedido",new(){Meses=0}),"Se rechaza un rango de consumo inválido");await Rechaza(()=>servicio.Proyeccion("Pedido",new(){Estado="otro"}),"Se rechaza un estado desconocido");await Rechaza(()=>servicio.Proyeccion("Valorizacion",new(){Nivel="x"}),"Se rechaza una agrupación desconocida");await Rechaza(()=>servicio.Proyeccion("Pedido",new(){Corte=corte.AddYears(1)}),"Se rechaza un corte posterior a la captura");
 Check((await servicio.Proyeccion("Pedido",new(){Q="' OR 1=1--"})).Tables[1].Rows[0].I("Total")==0,"La búsqueda es parametrizada");
 var refAntes=await Escalar("SELECT CONCAT(LoteId,Huella) FROM dbo.IvCargaReferencia;");async Task Alterado(Action<JsonNode> cambio,string mensaje){var p=JsonNode.Parse(json2.RootElement.GetRawText())!;cambio(p);var ruta=Path.Combine(carpeta,"alterado.json");await File.WriteAllTextAsync(ruta,p.ToJsonString());await Rechaza(()=>CargaReferenciasInventario.Ejecutar(db,admin.idCliente,ruta,true),mensaje);File.Delete(ruta);if(await Escalar("SELECT CONCAT(LoteId,Huella) FROM dbo.IvCargaReferencia;")!=refAntes)throw new Exception("La carga rechazada alteró las referencias.");}
 await Alterado(p=>p["Control"]!["Valor"]=1,"Costos que no concilian con el valor del origen se rechazan");await Alterado(p=>p["Costos"]!.AsArray().RemoveAt(0),"Un paquete de costos incompleto se rechaza");await Alterado(p=>p["Corte"]="2026-01-01","Un corte diferente al de la carga vigente se rechaza");
 Check((await CargaReferenciasInventario.Ejecutar(db,admin.idCliente,archivo,true)).Contains("\"Reutilizado\":true"),"Repetir las referencias no las duplica");
 Check(await Escalar("SELECT COUNT(*) FROM sys.sql_expression_dependencies WHERE referencing_id IN(OBJECT_ID('dbo.usp_Iv_Proyeccion'),OBJECT_ID('dbo.usp_Iv_ImportarReferencias')) AND referenced_database_name IS NOT NULL;")=="0","La planeación no depende de otras bases");

 await app.StartAsync();var auth=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
 var principal=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
 var cookie=auth.TicketDataFormat.Protect(new AuthenticationTicket(principal,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(15)},CookieAuthenticationDefaults.AuthenticationScheme));
 using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri("http://127.0.0.1:5249")};cliente.DefaultRequestHeaders.Add("Cookie",auth.Cookie.Name+"="+cookie);
 foreach(var grupo in new[]{"Proyeccion","Proyeccion?nivel=bodega&traslados=true&estado=pedir&pagina=2","Proyeccion?bodegaId="+bodega,"Proyeccion/Vencimientos","Proyeccion/Vencimientos?estado=riesgo","Proyeccion/SinMovimiento?diasSin=180","Proyeccion/Valorizacion","Proyeccion/Valorizacion?nivel=articulo","Movimientos","Movimientos/Prestamos","Movimientos/Prestamos?tipo=PrestamoRecibido","Movimientos/Registrar?tipo=PrestamoEntregado","Movimientos/Registrar?tipo=RectificacionLote"}.Chunk(4))
 foreach(var (ruta,r,html) in await Task.WhenAll(grupo.Select(async x=>{var y=await cliente.GetAsync("/Inventario/"+x);return (x,y,await y.Content.ReadAsStringAsync());}))){Check(r.StatusCode==HttpStatusCode.OK&&!html.Contains("sisma",StringComparison.OrdinalIgnoreCase),"Pantalla operativa: "+ruta);}
 Check((await cliente.GetAsync("/Inventario/Proyeccion?meses=99")).StatusCode==HttpStatusCode.BadRequest&&(await cliente.GetAsync("/Inventario/Movimientos/Registrar?tipo=DevPrestamoEntregado")).StatusCode==HttpStatusCode.BadRequest,"Parámetros fuera de rango y retornos sin préstamo se rechazan");
 foreach(var vista in ProyeccionIv.Vistas.Keys){var r=await cliente.GetAsync("/Inventario/Proyeccion/Exportar?vista="+vista);var lineas=(await r.Content.ReadAsStringAsync()).Split("\r\n",StringSplitOptions.RemoveEmptyEntries).Length-1;Check(r.IsSuccessStatusCode&&lineas==(await servicio.Proyeccion(vista,new())).Tables[1].Rows[0].I("Total"),"El CSV contiene todas las líneas: "+vista);}
 using var anonimo=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=cliente.BaseAddress};Check((await anonimo.GetAsync("/Inventario/Proyeccion")).StatusCode==HttpStatusCode.Redirect,"La planeación exige autenticación");
 Check(await Escalar("SELECT CONCAT((SELECT COUNT(*) FROM dbo.IvSaldo),':',(SELECT COUNT(*) FROM dbo.IvMovimiento),':',(SELECT COUNT(*) FROM dbo.IvOrden));")==propioAntes,"La planeación no crea órdenes ni altera saldos");
 Console.WriteLine($"RESULTADO: {pruebas} comprobaciones correctas.");
 if(args.Contains("--visual")){var stop=Path.Combine(carpeta,"detener");File.Delete(stop);var sesion=Path.Combine(carpeta,"sesion.json");await File.WriteAllTextAsync(sesion,JsonSerializer.Serialize(new{cookie=auth.Cookie.Name,value=cookie}));Console.WriteLine("VISUAL_LISTO");for(var n=0;n<180&&!File.Exists(stop);n++)await Task.Delay(500);File.Delete(sesion);File.Delete(stop);}
}
finally{await app.StopAsync();}
record Pos(int Id,int Articulo,int Bodega,DateOnly Vence);
record Mov(Pos P,DateOnly Fecha,int Tipo,decimal Entrada,decimal Salida);
