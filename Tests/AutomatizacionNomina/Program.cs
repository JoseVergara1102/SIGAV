using System.Data;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Services.Nomina;

var root=Path.GetFullPath(args.FirstOrDefault()??".");var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();if(Environment.GetEnvironmentVariable("VERLOG")=="1")builder.Logging.AddConsole();builder.WebHost.UseUrls("http://127.0.0.1:5216");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;var th=sp.GetRequiredService<SigavSeguridadContext>();var db=sp.GetRequiredService<SigavNominaContext>();var sql=sp.GetRequiredService<NominaSp>();var servicio=sp.GetRequiredService<NominaService>();
var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));sp.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5216")};cliente.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="NMAU"+Guid.NewGuid().ToString("N")[..8];int empresaId=0,institucionId=0;var empleados=new List<int>();var contratos=new List<int>();var catalogos=new List<int>();var minimo=1927746m;
async Task<DataSet> Proceso(string nombre,params SqlParameter[] p)=>await sql.Ejecutar(nombre,p);
async Task<NmCatalogo> Catalogo(string tipo){var x=new NmCatalogo{Tipo=tipo,Codigo=tag,Nombre="Prueba normativa "+tag};await servicio.Guardar(x,false);catalogos.Add(x.Id);return x;}
var decretado=await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027);var conceptoPrueba=0;
async Task<DataSet> Propuesta(int id)=>await Proceso("usp_Nm_PropuestaPeriodo",P("@PeriodoId",SqlDbType.Int,id));
async Task<string> Token(string ruta){var html=await cliente.GetStringAsync(ruta);return WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);}
async Task<HttpStatusCode> Enviar(string origen,string destino,Dictionary<string,string> datos){datos["__RequestVerificationToken"]=await Token(origen);return (await cliente.PostAsync(destino,new FormUrlEncodedContent(datos))).StatusCode;}
async Task RetirarRetiro()=>await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE c SET Fin=pe.FinAnterior,Activo=1,RetiroId=NULL FROM dbo.NmContrato c JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=c.RetiroId AND pe.ContratoId=c.Id WHERE c.EmpresaId={empresaId};DELETE l FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId JOIN dbo.NmPrestacion p ON p.Id=e.PrestacionId WHERE p.EmpresaId={empresaId};DELETE e FROM dbo.NmPrestacionEmpleado e JOIN dbo.NmPrestacion p ON p.Id=e.PrestacionId WHERE p.EmpresaId={empresaId};DELETE dbo.NmPrestacion WHERE EmpresaId={empresaId};");
async Task RetirarCalculos()=>await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @L TABLE(Id int);INSERT @L SELECT l.Id FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};DELETE dbo.NmAccionLiquidacion WHERE LiquidacionId IN(SELECT Id FROM @L);DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId IN(SELECT Id FROM @L);DELETE dbo.NmLiquidacionEmpleado WHERE LiquidacionId IN(SELECT Id FROM @L);DELETE dbo.NmLiquidacion WHERE Id IN(SELECT Id FROM @L);");
decimal D(DataRow r,string c)=>Convert.ToDecimal(r[c]);
try
{
    var institucion=new Sigav.Models.Navegacion.Institucion{Nit=tag,Nombre="Clínica automática "+tag,Sigla=tag};th.Instituciones.Add(institucion);await th.SaveChangesAsync();institucionId=institucion.Id;
    await Proceso("usp_Nm_VincularOrganizacion");empresaId=await db.Empresas.Where(e=>e.InstitucionId==institucion.Id).Select(e=>e.Id).SingleAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.NmPerfilLegalEmpresa(EmpresaId,Regimen,Exonerado1141,Soporte) VALUES({empresaId},N'Privado',1,N'Prueba')");
    var cargo=await Catalogo("cargos");var centro=await Catalogo("centros-costo");var tipo=await db.Catalogos.FirstAsync(c=>c.Tipo=="tipos-contrato"&&c.Codigo=="IND");
    var salarios=new[]{1750905m,4*minimo,5000000m,13*minimo};
    for(var i=0;i<4;i++){var e=new NmEmpleado{Identificacion=tag+i,Nombres="Prueba automática "+i,Apellidos=tag};await servicio.Guardar(e,false);empleados.Add(e.Id);var c=new NmContrato{EmpleadoId=e.Id,EmpresaId=empresaId,Numero=tag+i,TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=centro.Id,Inicio=new(2026,1,1),Salario=salarios[i],TipoSalario=i==3?"Integral":"Ordinario",HorasMes=210,Periodicidad="Quincenal"};await servicio.Guardar(c,false);contratos.Add(c.Id);}
    await Rechaza(()=>Proceso("usp_Nm_CompletarReglas2027",P("@EmpresaId",SqlDbType.Int,empresaId)),"Las reglas automáticas exigen preparar antes la normativa");
    await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));
    Check((int)(await Proceso("usp_Nm_CompletarReglas2027",P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[0].Rows[0]["Creadas"]>20,"Se crean los aportes, provisiones, recargos y conceptos por valor");
    Check((int)(await Proceso("usp_Nm_CompletarReglas2027",P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[0].Rows[0]["Creadas"]==0,"Repetir la operación no duplica reglas");
    await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));
    var clases=new[]{3,1,5,1};
    for(var i=0;i<4;i++)Check(await Enviar("/Nomina/Condiciones?empresaId="+empresaId,"/Nomina/Condiciones/Contrato",new(){{"empresaId",empresaId.ToString()},{"contratoId",contratos[i].ToString()},{"cotizaPension",(i!=2).ToString().ToLower()},{"riesgoArl",clases[i].ToString()},{"altoRiesgo",(i==2).ToString().ToLower()},{"fuente","Soporte ficticio"}})==HttpStatusCode.Redirect,"Condición del contrato "+i+" enviada");
    var condiciones=(await Proceso("usp_Nm_ConsultarCondiciones",P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[1].Rows.Cast<DataRow>().ToDictionary(r=>(int)r["Id"]);
    Check(!(bool)condiciones[contratos[2]]["CotizaPension"]&&(bool)condiciones[contratos[2]]["AltoRiesgo"]&&D(condiciones[contratos[0]],"TarifaArl")==2.436m,"Las condiciones guardadas definen pensión y tarifa ARL legal");
    var concepto=new NmConcepto{Codigo=tag,Nombre="Devengo de prueba",Naturaleza="Devengo",Unidad="Valor"};await servicio.Guardar(concepto,false);conceptoPrueba=concepto.Id;
    await Enviar("/Nomina/Condiciones?empresaId="+empresaId,"/Nomina/Condiciones/Concepto",new(){{"empresaId",empresaId.ToString()},{"conceptoId",concepto.Id.ToString()},{"ibc","33.33"},{"parafiscal","0"},{"prestaciones","50.5"},{"vacaciones","0"},{"arl","0"},{"fuente","Soporte ficticio"}});
    Check((await Proceso("usp_Nm_ConsultarCondiciones",P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[2].Rows.Cast<DataRow>().Single(r=>(int)r["Id"]==concepto.Id) is var fila&&D(fila,"Ibc")==33.33m&&D(fila,"Prestaciones")==50.5m,"Las bases con decimales se guardan sin alterarse");

    var periodos=new List<NmPeriodo>();for(var q=0;q<2;q++){var p=new NmPeriodo{EmpresaId=empresaId,Codigo=tag+q,Nombre="Quincena "+q,Inicio=new(2027,1,q==0?1:16),Fin=new(2027,1,q==0?15:31),Pago=new(2027,1,q==0?15:31),Periodicidad="Quincenal"};await servicio.Guardar(p,false);await servicio.CambiarPeriodo(p.Id,p.Version,"abrir");periodos.Add(p);}
    Check(await Enviar("/Nomina/Ausencias","/Nomina/Ausencias/Registrar",new(){{"contratoId",contratos[0].ToString()},{"tipo","IncapacidadGeneral"},{"inicio","2027-01-05"},{"fin","2027-01-09"},{"diasPrevios","0"},{"soporte","INC-1"},{"solicitud",Guid.NewGuid().ToString()}})==HttpStatusCode.Redirect,"La incapacidad se registra desde el formulario");
    async Task Ausencia(int c,string t,DateTime a,DateTime b,int previos=0)=>await Proceso("usp_Nm_RegistrarAusencia",P("@ContratoId",SqlDbType.Int,c),P("@Tipo",SqlDbType.NVarChar,t,30),P("@Inicio",SqlDbType.Date,a),P("@Fin",SqlDbType.Date,b),P("@DiasPrevios",SqlDbType.Int,previos),P("@Soporte",SqlDbType.NVarChar,"Soporte",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));
    await Rechaza(()=>Ausencia(contratos[0],"Luto",new(2027,1,9),new(2027,1,12)),"Dos ausencias no pueden cruzarse");
    await Rechaza(()=>Ausencia(contratos[0],"Otra",new(2027,1,12),new(2027,1,12)),"Un tipo desconocido se rechaza");
    var previa=await Propuesta(periodos[0].Id);var x=previa.Tables[1].Rows.Cast<DataRow>().ToDictionary(r=>(int)r["ContratoId"]);
    Check(D(x[contratos[0]],"DiasSalario")==10&&D(x[contratos[0]],"DiasPagados")==5&&D(x[contratos[0]],"Ibc")==963873m&&D(x[contratos[0]],"Paraf")==642582m,"La incapacidad descuenta días, respeta el piso del mínimo y sale de la base parafiscal");
    var nov=previa.Tables[2].Rows.Cast<DataRow>().ToList();
    Check(nov.Single(n=>(string)n["Codigo"]=="DV55")["Valor"].Equals(128516m)&&nov.Single(n=>(string)n["Codigo"]=="DV50")["Valor"].Equals(192775m),"Los días 1 y 2 van a la empresa y los siguientes a la EPS");
    Check(nov.Count(n=>(string)n["Codigo"]=="DX05")==2&&nov.Any(n=>(int)n["ContratoId"]==contratos[1]&&n["Valor"].Equals(38555m)),"La solidaridad aplica desde cuatro mínimos y excluye al pensionado");
    Check(D(x[contratos[3]],"Ibc")==8771244m&&D(x[contratos[3]],"Prest")==0&&D(x[contratos[3]],"Transporte")==0,"El salario integral cotiza sobre el 70 % y no forma prestaciones");
    async Task Aplicar(DataSet d)=>await Proceso("usp_Nm_PropuestaPeriodo",P("@PeriodoId",SqlDbType.Int,d.Tables[0].Rows[0]["Id"]),P("@Aplicar",SqlDbType.Bit,true),P("@Version",SqlDbType.Binary,d.Tables[0].Rows[0]["Version"],8),P("@Huella",SqlDbType.VarChar,d.Tables[0].Rows[0]["Huella"],64),P("@Fuente",SqlDbType.NVarChar,"Revisión ficticia",1000));
    var vieja=await Propuesta(periodos[1].Id);
    var extra=await db.Conceptos.SingleAsync(c=>c.Codigo=="DV08");await servicio.Guardar(new NmNovedad{PeriodoId=periodos[1].Id,ContratoId=contratos[1],ConceptoId=extra.Id,Fecha=new(2027,1,20),Cantidad=10,Valor=1,Referencia=tag},false);
    await Rechaza(()=>Aplicar(vieja),"Una vista previa desactualizada no se aplica");
    var html=await cliente.GetStringAsync("/Nomina/Automatica?periodoId="+periodos[0].Id);string Campo(string n)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+n+"\" value=\"([^\"]*)\"").Groups[1].Value);
    Check(await Enviar("/Nomina/Automatica?periodoId="+periodos[0].Id,"/Nomina/Automatica/Aplicar",new(){{"periodoId",periodos[0].Id.ToString()},{"version",Campo("version")},{"huella",Campo("huella")},{"fuente","Revisión ficticia"}})==HttpStatusCode.Redirect,"La propuesta se aplica desde la pantalla");
    Check(await db.Novedades.CountAsync(n=>n.PeriodoId==periodos[0].Id)==4,"La primera quincena recibe sus cuatro novedades automáticas");
    await Aplicar(await Propuesta(periodos[0].Id));Check(await db.Novedades.CountAsync(n=>n.PeriodoId==periodos[0].Id)==4,"Aplicar de nuevo reemplaza sin duplicar");
    await Aplicar(await Propuesta(periodos[1].Id));
    foreach(var p in periodos){var a=await db.Periodos.AsNoTracking().SingleAsync(q=>q.Id==p.Id);await servicio.CambiarPeriodo(a.Id,a.Version,"bloquear");}
    foreach(var ruta in new[]{"/Nomina/Automatica?periodoId="+periodos[0].Id,"/Nomina/Condiciones","/Nomina/Ausencias","/Nomina/Historial","/Nomina/Historial/Detalle/18","/Nomina/Retiro",$"/Nomina/Retiro?contratoId={contratos[1]}&retiro=2027-06-30&causa=SinJustaCausa",$"/Nomina/Liquidaciones?empresaId={empresaId}&mes=2027-01"})Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.OK,"Pantalla disponible: "+ruta.Split('?')[0]);
    using(var anonimo=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=cliente.BaseAddress})foreach(var m in new[]{"Condiciones","Ausencias","Historial","Retiro"})Check((await anonimo.GetAsync("/Nomina/"+m)).StatusCode==HttpStatusCode.Redirect,m+" exige autenticación");
    var retiro=await Proceso("usp_Nm_SimularRetiro",P("@ContratoId",SqlDbType.Int,contratos[1]),P("@Retiro",SqlDbType.Date,new DateTime(2027,6,30)),P("@Causa",SqlDbType.NVarChar,"SinJustaCausa",30),P("@DiasVacaciones",SqlDbType.Decimal,22.5m));
    Check(retiro.Tables[2].Rows.Cast<DataRow>().Select(r=>Math.Round(Convert.ToDecimal(r["Valor"]))).SequenceEqual(new[]{3855492m,3855492m,231330m,5783238m,10281312m}),"El retiro calcula prima, cesantías, intereses, vacaciones e indemnización");
    await Rechaza(()=>Proceso("usp_Nm_SimularRetiro",P("@ContratoId",SqlDbType.Int,contratos[1]),P("@Retiro",SqlDbType.Date,new DateTime(2025,6,30)),P("@Causa",SqlDbType.NVarChar,"Voluntario",30)),"Un retiro anterior al ingreso se rechaza");
    // Fechas del contrato, periodos de vacaciones y liquidación rápida.
    string Ventana(string accion,int i,string extra="")=>$"/Nomina/Contratos/{accion}/{contratos[i]}{extra}";
    async Task<DataSet> Fechas(int i)=>await Proceso("usp_Nm_ConsultarContratoFechas",P("@ContratoId",SqlDbType.Int,contratos[i]));
    async Task<string> Mandar(string origen,string destino,Dictionary<string,string> datos){datos["__RequestVerificationToken"]=await Token(origen);using var r=await cliente.PostAsync(destino,new FormUrlEncodedContent(datos));return WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());}
    async Task<DataSet> Retiro(int i,DateTime d)=>await Proceso("usp_Nm_SimularRetiro",P("@ContratoId",SqlDbType.Int,contratos[i]),P("@Retiro",SqlDbType.Date,d),P("@Causa",SqlDbType.NVarChar,"Voluntario",30));
    decimal Dias(DataSet d,string concepto)=>d.Tables[2].Rows.Cast<DataRow>().Where(r=>(string)r["Concepto"]==concepto).Sum(r=>(decimal)r["Dias"]);
    string Sello(DataRow r)=>r["Version"] is byte[] v?Convert.ToBase64String(v):"";
    await db.Contratos.Where(c=>c.Id==contratos[2]).ExecuteUpdateAsync(s=>s.SetProperty(c=>c.Inicio,new DateOnly(2023,3,1)));
    var corte=new DateTime(2026,12,31);var antes=await Retiro(2,corte);Check(Dias(antes,"Prima de servicios")==180&&Dias(antes,"Cesantías")==360&&antes.Tables[1].Rows[0]["DiasVacaciones"].Equals(30m),"Sin fechas registradas se propone el semestre, el año y un tope de vacaciones");
    var guardada=await Mandar(Ventana("Actualizar",2),Ventana("Actualizar",2),new(){{"ultimaPrima","2026-10-31"},{"ultimaCesantia","2026-11-30"},{"vacacionesHasta","2024-02-29"},{"provision","1500.50"},{"generar","true"}});
    Check(guardada.Contains("Periodos generados: 2")&&guardada.Contains("01/03/2024")&&!guardada.Contains("<html"),"Guardar las fechas genera los periodos completos y los muestra en la misma ventana");
    var despues=await Retiro(2,corte);Check(Dias(despues,"Prima de servicios")==60&&Dias(despues,"Cesantías")==30&&Dias(despues,"Intereses sobre cesantías")==30,"La liquidación parte del día siguiente al último pago");
    Check(despues.Tables[1].Rows[0]["DiasVacaciones"].Equals(42.5m)&&((string)despues.Tables[1].Rows[0]["Avisos"]).Contains("1.501"),"Las vacaciones suman periodos completos y proporcionales, y se avisa la provisión");
    var cabeza=(await Fechas(2)).Tables[0].Rows[0];var periodo=(await Fechas(2)).Tables[1].Rows[1];
    async Task<string> Editar(string d,string c,string sello)=>await Mandar(Ventana("PeriodosVacaciones",2,"?editar="+periodo["Id"]),Ventana("GuardarPeriodo",2),new(){{"periodoId",periodo["Id"].ToString()!},{"dias","15"},{"disfrutados",d},{"compensados",c},{"version",sello}});
    Check((await Editar("10","6",Sello(periodo))).Contains("no pueden sumar más"),"Un periodo no admite más días tomados que los suyos");
    Check((await Editar("10","2.5",Sello(periodo))).Contains("Periodo actualizado")&&(await Retiro(2,corte)).Tables[1].Rows[0]["DiasVacaciones"].Equals(30m),"Los días disfrutados y compensados bajan lo pendiente");
    Check((await Editar("1","0",Sello(periodo))).Contains("El periodo cambió"),"Una edición desactualizada del periodo se rechaza");
    await Mandar(Ventana("Actualizar",2),Ventana("Actualizar",2),new(){{"generar","true"},{"version",Sello(cabeza)}});var otra=await Fechas(2);
    Check(otra.Tables[1].Rows.Count==2&&otra.Tables[1].Rows[1]["Disfrutados"].Equals(10m)&&((DateTime)otra.Tables[0].Rows[0]["UltimaPrima"])==new DateTime(2026,10,31),"Generar de nuevo conserva los días tomados y las fechas vacías no borran");
    Check((await Mandar(Ventana("Actualizar",2),Ventana("Actualizar",2),new(){{"ultimaPrima","2026-12-01"},{"version",Sello(cabeza)}})).Contains("Las fechas del contrato cambiaron"),"Unas fechas desactualizadas se rechazan");
    Check((await Mandar(Ventana("Actualizar",2),Ventana("Actualizar",2),new(){{"ultimaPrima","2020-01-01"},{"version",Sello(otra.Tables[0].Rows[0])}})).Contains("anterior al ingreso"),"Una fecha anterior al ingreso se rechaza");
    await db.Database.ExecuteSqlAsync($"UPDATE dbo.NmContratoFechas SET UltimaPrima='20261231' WHERE ContratoId={contratos[2]}");Check(Dias(await Retiro(2,corte),"Prima de servicios")==0,"Una prima ya pagada hasta el retiro no se repite");
    var rapida=WebUtility.HtmlDecode(await cliente.GetStringAsync(Ventana("Liquidar",2,"?Fecha=2026-12-31&Causa=SinJustaCausa&DiasVacaciones=3.5")));Check(rapida.Contains("Total de la liquidación")&&rapida.Contains("Indemnización")&&rapida.Contains("3,5")&&!rapida.Contains("prueba")&&rapida.Contains("Registrar liquidación"),"La ventana calcula la liquidación con los ajustes escritos");
    Check(WebUtility.HtmlDecode(await cliente.GetStringAsync(Ventana("Liquidar",2,"?Fecha=2020-01-01"))).Contains("dentro de la vigencia"),"Una fecha de retiro inválida se explica en la ventana");
    Check(await Enviar(Ventana("Liquidar",2,"?Fecha=2026-12-31"),"/Nomina/Prestaciones/Registrar",new(){{"Solicitud",Guid.NewGuid().ToString()},{"EmpresaId",empresaId.ToString()},{"Tipo","Retiro"},{"ContratoId",contratos[2].ToString()},{"Hasta","2026-12-31"},{"Causa","Voluntario"},{"DiasVacaciones",""},{"Soporte","Carta ficticia"}})==HttpStatusCode.Redirect,"La liquidación se registra desde la ventana");
    var retirada=await Fechas(2);Check(retirada.Tables[0].Rows[0]["RetiroEstado"].Equals("Calculada")&&!(bool)retirada.Tables[0].Rows[0]["Activo"],"Queda calculada y el contrato se desactiva de inmediato");
    Check((await cliente.GetStringAsync(Ventana("Liquidar",2))).Contains("RevertirLiquidacion"),"Un contrato ya liquidado muestra su liquidación y cómo revertirla");
    Check((await cliente.GetStringAsync("/Nomina/Contratos?q="+tag+2)) is var lista&&WebUtility.HtmlDecode(lista).Contains("Revertir liquidación")&&!WebUtility.HtmlDecode(lista).Contains("Liquidar contrato"),"Un contrato liquidado ofrece revertir en lugar de liquidar");
    await RetirarRetiro();await db.Contratos.Where(c=>c.Id==contratos[2]).ExecuteUpdateAsync(s=>s.SetProperty(c=>c.Inicio,new DateOnly(2026,1,1)));
    // Conceptos del contrato y cálculo de 2026 para validar meses anteriores.
    Check(await Enviar("/Nomina/Condiciones?empresaId="+empresaId,"/Nomina/Condiciones/Reglas2026",new(){{"empresaId",empresaId.ToString()}})==HttpStatusCode.Redirect,"Las reglas de 2026 se preparan desde la pantalla");
    Check((int)(await Proceso("usp_Nm_PrepararReglas2026",P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[0].Rows[0]["Creadas"]==0,"Repetir las reglas de 2026 no las duplica");
    async Task<decimal> Factor(DateOnly d)=>await db.Database.SqlQuery<decimal>($"SELECT r.Factor Value FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId={empresaId} AND c.Codigo=N'DV06' AND r.Desde<={d} AND r.Hasta>={d}").SingleAsync();
    Check(await Factor(new(2026,6,30))==0.80m&&await Factor(new(2026,7,1))==0.90m,"El recargo dominical cambia el 1 de julio de 2026");
    var seguro=await db.Conceptos.SingleAsync(q=>q.Codigo=="DX11");var transporte=await db.Conceptos.SingleAsync(q=>q.Codigo=="DV03");var salud=await db.Conceptos.SingleAsync(q=>q.Codigo=="DX02");
    string Pantalla(int i)=>"/Nomina/Contratos/Conceptos/"+contratos[i];
    async Task<DataRow> Asignado(int i,string codigo)=>(await Proceso("usp_Nm_ConceptosContrato",P("@ContratoId",SqlDbType.Int,contratos[i]))).Tables[1].Rows.Cast<DataRow>().Single(r=>(string)r["Codigo"]==codigo);
    Check(await Enviar(Pantalla(1),"/Nomina/Contratos/GuardarConcepto/"+contratos[1],new(){{"conceptoId",seguro.Id.ToString()},{"valor","25000.50"},{"aplica","Ultimo"},{"activo","true"}})==HttpStatusCode.Redirect&&D(await Asignado(1,"DX11"),"Valor")==25001m,"Un descuento fijo se agrega al contrato");
    await Enviar(Pantalla(0),"/Nomina/Contratos/GuardarConcepto/"+contratos[0],new(){{"conceptoId",transporte.Id.ToString()},{"aplica","Todos"},{"activo","false"}});Check(!(bool)(await Asignado(0,"DV03"))["Activo"],"El transporte puede dejar de aplicarse a un contrato");
    Check(!(bool)(await Asignado(2,"DX03"))["Activo"],"La pensión refleja las condiciones de cotización");
    async Task Asignar(int i,int concepto,decimal? valor,object? version=null)=>await Proceso("usp_Nm_GuardarConceptoContrato",P("@ContratoId",SqlDbType.Int,contratos[i]),P("@ConceptoId",SqlDbType.Int,concepto),P("@Valor",SqlDbType.Decimal,valor),P("@Version",SqlDbType.Binary,version,8));
    await Rechaza(()=>Asignar(0,salud.Id,1000),"La salud no se puede reemplazar por un valor fijo");await Rechaza(()=>Asignar(0,extra.Id,1000),"Las horas extra se registran como novedad");await Rechaza(()=>Asignar(0,seguro.Id,null),"Un concepto fijo exige su valor");await Rechaza(()=>Asignar(1,seguro.Id,1000),"Cambiar un concepto exige su versión vigente");
    Check((await cliente.GetStringAsync("/Nomina/Contratos/Resumen/"+contratos[1])).Contains("Conceptos que se le pagan"),"La ficha del contrato muestra sus conceptos");
    var julioPrima=0;var julio=new List<NmPeriodo>();for(var q=0;q<2;q++){var p=new NmPeriodo{EmpresaId=empresaId,Codigo=tag+"J"+q,Nombre="Julio "+q,Inicio=new(2026,7,q==0?1:16),Fin=new(2026,7,q==0?15:31),Pago=new(2026,7,q==0?15:31),Periodicidad="Quincenal"};await servicio.Guardar(p,false);await servicio.CambiarPeriodo(p.Id,p.Version,"abrir");julio.Add(p);
        await servicio.Guardar(new NmNovedad{PeriodoId=p.Id,ContratoId=contratos[1],ConceptoId=extra.Id,Fecha=p.Inicio,Cantidad=10,Valor=1,Referencia=tag},false);await Aplicar(await Propuesta(p.Id));
        if(q==0){await Asignar(0,transporte.Id,null,(await Asignado(0,"DV03"))["Version"]);var prima=await db.Conceptos.SingleAsync(k=>k.Codigo=="DV28");julioPrima=prima.Id;}}
    await servicio.Guardar(new NmNovedad{PeriodoId=julio[1].Id,ContratoId=contratos[0],ConceptoId=julioPrima,Fecha=new(2026,7,20),Cantidad=1,Valor=5000000,Referencia=tag},false);
    Check(await db.Novedades.CountAsync(n=>n.PeriodoId==julio[0].Id&&n.ConceptoId==seguro.Id)==0&&await db.Novedades.CountAsync(n=>n.PeriodoId==julio[1].Id&&n.ConceptoId==seguro.Id&&n.Valor==25001m)==1,"El descuento fijo entra solo en la segunda quincena");
    await servicio.Guardar(new NmNovedad{PeriodoId=julio[1].Id,ContratoId=contratos[1],ConceptoId=seguro.Id,Fecha=new(2026,7,20),Cantidad=1,Valor=30000,Referencia=tag},false);await Aplicar(await Propuesta(julio[1].Id));
    Check(await db.Novedades.Where(n=>n.PeriodoId==julio[1].Id&&n.ConceptoId==seguro.Id).SumAsync(n=>n.Valor)==30000,"Una novedad capturada reemplaza el valor fijo");
    await Rechaza(()=>Proceso("usp_Nm_TraerNovedadesOrigen",P("@PeriodoId",SqlDbType.Int,periodos[0].Id)),"No se traen novedades a un periodo sin nómina anterior");
    Check((int)(await Proceso("usp_Nm_TraerNovedadesOrigen",P("@PeriodoId",SqlDbType.Int,julio[0].Id))).Tables[0].Rows[0]["Novedades"]==0,"Una empresa sin contratos de origen no recibe novedades ajenas");
    foreach(var p in julio){var a=await db.Periodos.AsNoTracking().SingleAsync(q=>q.Id==p.Id);await servicio.CambiarPeriodo(a.Id,a.Version,"bloquear");}
    foreach(var ruta in new[]{Pantalla(1),"/Nomina/Historial/Validar",$"/Nomina/Historial/Validar?empresaId={empresaId}&mes=2026-07","/Nomina/Historial/Validar?mes=2026-10","/Nomina/Automatica?periodoId="+julio[0].Id,$"/Nomina/Liquidaciones?empresaId={empresaId}&mes=2026-07"})Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.OK,"Pantalla disponible: "+ruta);
    // Un cálculo confirmado para ver la comparación en pantalla; se retira antes de seguir.
    var enJulio=await db.Periodos.AsNoTracking().SingleAsync(q=>q.Id==julio[0].Id);await Proceso("usp_Nm_Liquidar",P("@PeriodoId",SqlDbType.Int,enJulio.Id),P("@Version",SqlDbType.Binary,enJulio.Version,8),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));
    using var comparacion=await cliente.GetAsync($"/Nomina/Historial/Validar?empresaId={empresaId}&mes=2026-07");var comparada=await comparacion.Content.ReadAsStringAsync();if(!comparacion.IsSuccessStatusCode)throw new Exception(comparada[..Math.Min(900,comparada.Length)]);
    Check(comparada.Contains("id=\"nm-validar\"")&&comparada.Contains("Prueba automática 1".Replace("á","&#xE1;"))&&comparada.Contains("Comparaci"),"La comparación del mes muestra cada colaborador y sus diferencias");
    foreach(var tipo2 in new[]{"contratoId="+contratos[1],"origen="})
    {
        var ruta=WebUtility.HtmlDecode(Regex.Matches(comparada,"data-ficha=\"([^\"]*Comparar[^\"]*)\"").Select(m=>m.Groups[1].Value).First(v=>v.Contains(tipo2)));
        var ficha=await cliente.GetAsync(ruta);Check(ficha.StatusCode==HttpStatusCode.OK&&(await ficha.Content.ReadAsStringAsync()).Contains("Neto en Sisma"),"La ventana compara los conceptos ("+tipo2.Split('=')[0]+")");
    }
    var mesPersona=await cliente.GetAsync($"/Nomina/Liquidaciones/EmpleadoMes?empleadoId={empleados[1]}&empresaId={empresaId}&anio=2026&mes=7");Check(mesPersona.StatusCode==HttpStatusCode.OK&&await mesPersona.Content.ReadAsStringAsync() is var fichaMes&&fichaMes.Contains("<h3>Devengos</h3>")&&fichaMes.Contains("<h3>Descuentos</h3>"),"La ventana del mes muestra lo devengado y descontado a la persona");
    Check((await cliente.GetAsync($"/Nomina/Liquidaciones/EmpleadoMes?empleadoId={empleados[1]}&empresaId={empresaId}&anio=2026&mes=8")).StatusCode==HttpStatusCode.NotFound,"Un mes sin resultado responde 404");
    Check((await cliente.GetAsync("/Nomina/Historial/Empleado?id=18&contrato=0")).StatusCode==HttpStatusCode.NotFound,"Un contrato ajeno a la quincena importada responde 404");
    if(args.Contains("--servir"))
    {
        var carpeta=Path.Combine(root,"artifacts","automatizacion-ui");Directory.CreateDirectory(carpeta);var detener=Path.Combine(carpeta,"detener");
        await File.WriteAllTextAsync(Path.Combine(carpeta,"sesion.json"),System.Text.Json.JsonSerializer.Serialize(new{Cookie=cliente.DefaultRequestHeaders.GetValues("Cookie").First(),PeriodoId=periodos[0].Id,ContratoId=contratos[1],EmpresaId=empresaId}));
        for(var n=0;n<480&&!File.Exists(detener);n++)await Task.Delay(250);
        File.Delete(detener);File.Delete(Path.Combine(carpeta,"sesion.json"));
    }
    await RetirarCalculos();
    // UVT artificial dentro de una transacción que siempre se revierte.
    await using(var cn=new SqlConnection(db.Database.GetConnectionString()))
    {
        await cn.OpenAsync();await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        try
        {
            async Task<object?> Sql(string t,params SqlParameter[] p){await using var cmd=new SqlCommand(t,cn,tx);cmd.Parameters.AddRange(p);return await cmd.ExecuteScalarAsync();}
            await Sql("UPDATE dbo.NmParametroAnual SET Uvt=10000 WHERE Anio=2027;UPDATE dbo.NmParametroAnual SET DescuentaAmbosPeriodos=N'S' WHERE Anio IN(2026,2027);");var ids=new List<int>();
            foreach(var p in periodos)ids.Add(Convert.ToInt32(await Sql("DECLARE @v binary(8)=(SELECT Version FROM dbo.NmPeriodo WHERE Id=@p);EXEC dbo.usp_Nm_Liquidar @u,@p,@v,@s;",P("@u",SqlDbType.Int,admin.idCliente),P("@p",SqlDbType.Int,p.Id),P("@s",SqlDbType.UniqueIdentifier,Guid.NewGuid()))));
            async Task<decimal> L(int q,int c,string codigo)=>Convert.ToDecimal(await Sql("SELECT ISNULL(SUM(l.Valor),-1) FROM dbo.NmLiquidacionLinea l JOIN dbo.NmLiquidacionEmpleado e ON e.Id=l.LiquidacionEmpleadoId WHERE e.LiquidacionId=@l AND e.ContratoId=@c AND l.Codigo=@k",P("@l",SqlDbType.Int,ids[q]),P("@c",SqlDbType.Int,contratos[c]),P("@k",SqlDbType.NVarChar,codigo,30)));
            async Task Igual(decimal esperado,int q,int c,string codigo,string texto){var v=await L(q,c,codigo);Check(v==esperado,$"{texto} ({codigo}={v}, esperado {esperado})");}
            await Igual(642582m,0,0,"DV01","Sueldo de los días trabajados");await Igual(98085m,0,0,"DV03","Transporte sin los días de incapacidad");await Igual(15653m,0,0,"AP-ARL","ARL de clase III sobre tiempo laborado");await Igual(25703m,0,0,"AP-CAJA","Caja sin incapacidades");
            await Igual(0,0,2,"DX03","El pensionado no aporta pensión");await Igual(0,0,2,"AP-PENSION","La empresa no aporta pensión del pensionado");await Igual(174000m,0,2,"AP-ARL","ARL de clase V");await Igual(208333m,0,2,"PR-VACACIONES","Vacaciones dobles por alto riesgo");
            await Igual(0,0,3,"PR-PRIMA","El integral no provisiona prima");await Igual(173497m,0,1,"DX02","Salud inicial con el rango de cuatro mínimos");
            await Igual(458987m,1,1,"DV08","Horas extra por cantidad y factor");await Igual(Math.Round(8169971m*.055m,0)-173497m,1,1,"DX02","La segunda quincena ajusta la salud del mes completo");await Igual(43145m,1,1,"DX05","La solidaridad completa el valor del mes");
            await Igual(Math.Round(4*minimo/2*.04m,0),0,1,"DX03","Pensión ordinaria del trabajador");
            var inicio=ids.Count;foreach(var p in julio)ids.Add(Convert.ToInt32(await Sql("DECLARE @v binary(8)=(SELECT Version FROM dbo.NmPeriodo WHERE Id=@p);EXEC dbo.usp_Nm_Liquidar @u,@p,@v,@s;",P("@u",SqlDbType.Int,admin.idCliente),P("@p",SqlDbType.Int,p.Id),P("@s",SqlDbType.UniqueIdentifier,Guid.NewGuid()))));
            var h220=Math.Round(4*minimo/220*1.25m*10,0);var h210=Math.Round(4*minimo/210*1.25m*10,0);
            await Igual(h220,inicio,1,"DV08","Hasta el 14 de julio de 2026 la hora se calcula sobre 220");await Igual(h210,inicio+1,1,"DV08","Desde el 15 de julio de 2026 la hora se calcula sobre 210");
            await Igual(Math.Round((2*minimo+h220)*.04m,0),inicio,1,"DX02","En 2026 la salud es 4 % para todos");await Igual(0,inicio,1,"AP-SALUD","En 2026 la exoneración llega hasta 10 mínimos");await Igual(745556m,inicio,3,"AP-SALUD","Desde 10 mínimos la empresa aporta 8,5 % en 2026");
            await Igual(0,inicio,0,"DV03","El contrato sin transporte no lo recibe");await Igual(124548m,inicio+1,0,"DV03","La prima no quita el transporte");await Igual(30000,inicio+1,1,"DX11","El descuento del contrato llega a la liquidación");
            // Con el parámetro en N la primera quincena se paga plena y la segunda descuenta lo mismo que sumaban las dos.
            var reparto=new Dictionary<string,decimal>();foreach(var k in new[]{"DX02","DX03","DX05","DX11"})reparto[k]=await L(inicio,1,k)+await L(inicio+1,1,k);
            await Sql("UPDATE dbo.NmParametroAnual SET DescuentaAmbosPeriodos=N'N' WHERE Anio IN(2026,2027);");foreach(var i in new[]{inicio,inicio+1})await Sql("UPDATE dbo.NmLiquidacion SET Estado=N'Sustituida' WHERE Id=@l",P("@l",SqlDbType.Int,ids[i]));
            var plena=ids.Count;foreach(var p in julio)ids.Add(Convert.ToInt32(await Sql("DECLARE @v binary(8)=(SELECT Version FROM dbo.NmPeriodo WHERE Id=@p);EXEC dbo.usp_Nm_Liquidar @u,@p,@v,@s;",P("@u",SqlDbType.Int,admin.idCliente),P("@p",SqlDbType.Int,p.Id),P("@s",SqlDbType.UniqueIdentifier,Guid.NewGuid()))));
            Check(Convert.ToInt32(await Sql("SELECT COUNT(*) FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@l AND (Deducciones<>0 OR Neto<>Devengos)",P("@l",SqlDbType.Int,ids[plena])))==0,"Con el parámetro en N la primera quincena se paga plena");
            foreach(var (k,total) in reparto)await Igual(total,plena+1,1,k,"La segunda quincena descuenta todo el mes");
            var bloqueado=false;try{await Sql("DECLARE @v binary(8)=(SELECT Version FROM dbo.NmLiquidacion WHERE Id=@l);EXEC dbo.usp_Nm_AccionLiquidacion @u,@l,@v,N'Reversar',N'Prueba',@s;",P("@u",SqlDbType.Int,admin.idCliente),P("@l",SqlDbType.Int,ids[0]),P("@s",SqlDbType.UniqueIdentifier,Guid.NewGuid()));}catch(SqlException ex)when(ex.Number==51007){bloqueado=true;}
            Check(bloqueado,"No se reversa la primera quincena mientras la segunda conserva su ajuste");
        }
        finally{if(tx.Connection!=null)await tx.RollbackAsync();}
    }
    Check((await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027)).Uvt==decretado.Uvt,"La UVT real no cambió");
    // Talento Humano, recálculo y simulación sobre julio de 2026.
    int Per(int q)=>julio[q].Id;var persona=empleados[1];var idJ=julio.Select(p=>p.Id).ToArray();int idJ0=idJ[0],idJ1=idJ[1];var contrato=contratos[1];
    async Task<byte[]> Marca(int q){var id=Per(q);return (await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==id)).Version;}
    async Task<DataSet> Simular(string? turnos=null){var d=await Proceso("usp_Nm_SimularMes",P("@ContratoId",SqlDbType.Int,contrato),P("@Anio",SqlDbType.Int,2026),P("@Mes",SqlDbType.Int,7),P("@Turnos",SqlDbType.NVarChar,turnos,-1));return d;}
    static List<DataRow> Pagos(DataSet d)=>d.Tables[d.Tables.Count-3].Rows.Cast<DataRow>().ToList();static List<DataRow> Avisos(DataSet d)=>d.Tables[d.Tables.Count-1].Rows.Cast<DataRow>().ToList();
    async Task<decimal> Numero(FormattableString s)=>await db.Database.SqlQuery<decimal>(s).SingleAsync();
    async Task<decimal> Neto(int q)=>await Numero($"SELECT ISNULL(SUM(e.Neto),0) Value FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId WHERE l.PeriodoId={idJ[q]} AND e.ContratoId={contrato} AND l.Estado NOT IN(N'Reversada',N'Sustituida')");
    async Task<decimal> Linea(int q,string codigo)=>await Numero($"SELECT ISNULL(SUM(d.Valor),0) Value FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId WHERE l.PeriodoId={idJ[q]} AND e.ContratoId={contrato} AND d.Codigo={codigo} AND l.Estado NOT IN(N'Reversada',N'Sustituida')");
    async Task<List<DataRow>> Alineado(int q)=>(await Proceso("usp_Nm_ConsultarAlineacion",P("@PeriodoId",SqlDbType.Int,Per(q)))).Tables[1].Rows.Cast<DataRow>().ToList();
    async Task Falta(string motivo,string inicio,string fin,decimal horas,string estado)=>await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.ThAusencia(EmpleadoId,MotivoId,Inicio,Fin,Horas,Observacion,Estado,RegistradoPorId) SELECT {persona},Id,{inicio}+'T00:00:00-05:00',{fin}+'T00:00:00-05:00',{horas},{tag},{estado},{admin.idCliente} FROM dbo.ThMotivoAusencia WHERE Codigo={motivo}");
    async Task<DataRow> Recalcular(int q,Guid solicitud,byte[]? version=null,string? turnos=null){var d=await Proceso("usp_Nm_RecalcularPeriodo",P("@PeriodoId",SqlDbType.Int,Per(q)),P("@Version",SqlDbType.Binary,version??await Marca(q),8),P("@Motivo",SqlDbType.NVarChar,"Faltaba una novedad",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),P("@Turnos",SqlDbType.NVarChar,turnos,-1));return d.Tables[d.Tables.Count-1].Rows[0];}
    var novedadesAntes=await db.Novedades.CountAsync(n=>n.PeriodoId==julio[0].Id||n.PeriodoId==julio[1].Id);var marcaAntes=await Marca(0);
    var simulado=Pagos(await Simular());Check(simulado.Count==2&&simulado.All(r=>(bool)r["Simulado"]&&D(r,"Neto")>0),"La simulación calcula las dos quincenas del mes");
    Check(await db.Novedades.CountAsync(n=>n.PeriodoId==julio[0].Id||n.PeriodoId==julio[1].Id)==novedadesAntes&&(await Marca(0)).SequenceEqual(marcaAntes)&&await Numero($"SELECT CONVERT(decimal,COUNT(*)) Value FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId}")==0,"La simulación no guarda ni cambia nada");
    for(var q=0;q<2;q++)await Recalcular(q,Guid.NewGuid());
    Check(await Neto(0)==D(simulado[0],"Neto")&&await Neto(1)==D(simulado[1],"Neto"),"La simulación da el mismo neto que la nómina calculada");
    Check(Pagos(await Simular()).All(r=>!(bool)r["Simulado"]),"Un mes calculado muestra su resultado real");
    // Tres días de incapacidad aprobada, una pendiente y un motivo sin definir.
    await Falta("INCAPACIDAD","2026-07-06","2026-07-09",24,"Pendiente");Check((await Alineado(0)).Single()["Resultado"].ToString()=="No se aplica","Una ausencia pendiente de aprobar se avisa y no se aplica");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ThAusencia SET Estado=N'Aprobada' WHERE EmpleadoId={persona}");await Falta("OTRO","2026-07-13","2026-07-14",8,"Aprobada");
    var faltantes=await Alineado(0);Check(faltantes.Count(r=>(bool)r["Diferente"])==1&&faltantes.Single(r=>(bool)r["Diferente"])["Resultado"].ToString()=="Falta en la nómina"&&faltantes.Any(r=>r["Resultado"].ToString()=="No se aplica"&&r["Situacion"].ToString()!.Contains("Define")),"Se detecta la incapacidad que falta y el motivo sin definir");
    var liq0=await db.Database.SqlQuery<int>($"SELECT MAX(Id) Value FROM dbo.NmLiquidacion WHERE PeriodoId={idJ0}").SingleAsync();
    var paginaDetalle=await cliente.GetAsync("/Nomina/Liquidaciones/Detalle/"+liq0);Check(paginaDetalle.StatusCode==HttpStatusCode.OK&&(await paginaDetalle.Content.ReadAsStringAsync()).Contains("Revisar y recalcular"),"La liquidación avisa que no tiene todo lo de Talento Humano");
    foreach(var ruta in new[]{"/Nomina/Liquidaciones/Detalle/"+liq0,$"/Nomina/Liquidaciones?empresaId={empresaId}&mes=2026-07"}){var pagina210=await cliente.GetStringAsync(ruta);Check(new[]{"panel-nomina","panel-provisiones","panel-parafiscales","-provisiones\"","-aportes\"","Seguridad social"}.All(pagina210.Contains),"La liquidación se divide en nómina, provisiones y parafiscales: "+ruta.Split('?')[0]);}
    var sueldo=await Linea(0,"DV01");var huerfana=await Marca(0);var ventana=await cliente.GetAsync("/Nomina/Liquidaciones/Recalcular?periodoId="+Per(0));Check(ventana.StatusCode==HttpStatusCode.OK&&(await ventana.Content.ReadAsStringAsync()).Contains("Falta en la n"),"La ventana de recálculo muestra lo que falta");
    Check(await Enviar("/Nomina/Liquidaciones","/Nomina/Liquidaciones/Recalcular",new(){{"periodoId",Per(0).ToString()},{"version",Convert.ToBase64String(huerfana)},{"motivo","Faltaba una incapacidad"},{"solicitud",Guid.NewGuid().ToString()}})==HttpStatusCode.Redirect,"El recálculo se envía desde la ventana");
    Check(await Linea(0,"DV01")==Math.Round(4*minimo*12/30,0)&&sueldo==4*minimo/2,"El recálculo descuenta los tres días de incapacidad del sueldo");
    Check((await Alineado(0)).All(r=>!(bool)r["Diferente"])&&await Neto(1)>0,"Después del recálculo no queda nada pendiente y la segunda quincena también se recalculó");
    Check(await Numero($"SELECT CONVERT(decimal,COUNT(*)) Value FROM dbo.NmLiquidacion WHERE PeriodoId IN({idJ0},{idJ1}) AND Estado=N'Reversada'")==2,"Las versiones anteriores quedan en el historial");
    await Rechaza(()=>Recalcular(0,Guid.NewGuid(),huerfana),"Un periodo que cambió no se recalcula con datos viejos");
    // Un permiso sin pago de tres horas descuenta solo esa parte del día.
    await Falta("PERMISO_NO_REMUNERADO","2026-07-20","2026-07-21",3,"Pendiente");await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ThAusencia SET Fin='2026-07-20T03:00:00-05:00',Estado=N'Aprobada' WHERE EmpleadoId={persona} AND Horas=3");
    var solicitudR=Guid.NewGuid();var r1=await Recalcular(1,solicitudR);var esperadoHoras=Math.Round(4*minimo*(15-3*30m/210)/30,0);Check(Math.Abs(await Linea(1,"DV01")-esperadoHoras)<=50,"El permiso sin pago por horas descuenta tres horas de sueldo");
    Check((int)(await Recalcular(1,solicitudR))["Id"]==(int)r1["Id"],"Repetir el envío no crea otra versión");
    // Vacaciones aprobadas en Talento Humano.
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.ThVacacion(EmpleadoId,CausacionInicio,CausacionFin,Inicio,Fin,Reintegro,DiasHabiles,Estado,RegistradoPorId,Fecha) VALUES({persona},'2026-01-01','2026-12-31','2026-07-22','2026-07-28','2026-07-29',5,N'Aprobada',{admin.idCliente},SYSDATETIMEOFFSET())");
    var conVacaciones=Avisos(await Simular());Check(conVacaciones.Any(r=>r["Motivo"].ToString()=="Vacaciones"&&r["Situacion"] is DBNull),"La simulación muestra las vacaciones aprobadas");
    await Recalcular(1,Guid.NewGuid());Check(await Linea(1,"DV25")==Math.Round(4*minimo*7/30,0),"Las vacaciones aprobadas en Talento Humano se pagan en la nómina");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ThVacacion SET Estado=N'Anulada' WHERE EmpleadoId={persona}");Check((await Alineado(1)).Any(r=>r["Resultado"].ToString()=="Ya no aplica"),"Anular las vacaciones después del cálculo se avisa");
    // Horas del cuadro de turnos: solo entran si se piden.
    var horasJson=$"[{{\"Inicio\":\"2026-07-16\",\"EmpleadoId\":{persona},\"Codigo\":\"DV05\",\"Cantidad\":2}}]";await Recalcular(1,Guid.NewGuid());var extras=await Linea(1,"DV05");await Recalcular(1,Guid.NewGuid(),null,horasJson);
    Check(await Linea(1,"DV05")>extras&&await db.Novedades.CountAsync(n=>n.PeriodoId==julio[1].Id&&n.Referencia.StartsWith("TURNOS-"))==1,"El recálculo suma las horas de turnos indicadas");
    // El mismo paso desde la pantalla, con un turno nocturno programado en Talento Humano.
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.ThTurno(EmpleadoId,Inicio,Fin,DescansoMinutos,Tipo,Anulado) VALUES({persona},'2026-07-21T19:00:00-05:00','2026-07-22T07:00:00-05:00',0,N'Noche ficticia',0)");
    var conTurno=await cliente.GetStringAsync("/Nomina/Liquidaciones/Recalcular?periodoId="+Per(1));var huellaTurnos=Regex.Match(conTurno,"name=\"turnos\" value=\"([^\"]+)\"").Groups[1].Value;Check(huellaTurnos!="","La ventana ofrece incluir las horas del cuadro de turnos");
    foreach(var (marca,texto) in new[]{("otra","Un cuadro de turnos que cambió no se aplica"),(WebUtility.HtmlDecode(huellaTurnos),"El recálculo desde la ventana paga las horas nocturnas del turno")})
    {
        await Enviar("/Nomina/Liquidaciones","/Nomina/Liquidaciones/Recalcular",new(){{"periodoId",Per(1).ToString()},{"version",Convert.ToBase64String(await Marca(1))},{"motivo","Faltaba un turno"},{"solicitud",Guid.NewGuid().ToString()},{"turnos",marca}});
        var nocturnas=await Numero($"SELECT ISNULL(SUM(n.Cantidad),0) Value FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.PeriodoId={idJ1} AND n.ContratoId={contrato} AND c.Codigo=N'DV05'");Check(marca=="otra"?nocturnas==2:nocturnas>2,texto+$" ({nocturnas} horas)");
    }
    Check(!(await cliente.GetStringAsync("/Nomina/Liquidaciones/Recalcular?periodoId="+Per(1))).Contains("name=\"turnos\""),"Con las horas aplicadas ya no queda nada pendiente de turnos");
    // Con y sin extras: rehace también lo ya calculado y no guarda nada.
    async Task<DataSet> SimularHoras(string horas,string? turnos=null)=>await Proceso("usp_Nm_SimularMes",P("@ContratoId",SqlDbType.Int,contrato),P("@Anio",SqlDbType.Int,2026),P("@Mes",SqlDbType.Int,7),P("@Turnos",SqlDbType.NVarChar,turnos,-1),P("@Horas",SqlDbType.NVarChar,horas,3));
    static List<DataRow> DeHoras(DataSet d)=>d.Tables[d.Tables.Count-2].Rows.Cast<DataRow>().Where(r=>new[]{"DV05","DV06","DV07","DV08","DV09","DV10","DV11"}.Contains((string)r["Codigo"])).ToList();
    var horasAntes=await db.Novedades.CountAsync(n=>n.PeriodoId==idJ0||n.PeriodoId==idJ1);var netosAntes=(await Neto(0),await Neto(1));var marcasAntes=(await Marca(0),await Marca(1));
    var conH=await SimularHoras("Con");var sinH=await SimularHoras("Sin");var conP=Pagos(conH);var sinP=Pagos(sinH);
    Check(DeHoras(conH).Count>0&&DeHoras(sinH).Count==0&&conP.Sum(r=>D(r,"Devengos"))-sinP.Sum(r=>D(r,"Devengos"))>=DeHoras(conH).Sum(r=>D(r,"Valor"))-1,"Sin extras quita las horas extras y recargos del pago");
    Check(conP.Zip(new[]{netosAntes.Item1,netosAntes.Item2}).All(x=>x.First["NetoNomina"] is decimal n&&n==x.Second)&&conP.All(r=>(bool)r["Simulado"]),"La consulta con extras muestra también el neto ya calculado en la nómina");
    var cuadroH=$"[{{\"Inicio\":\"2026-07-16\",\"EmpleadoId\":{persona},\"Codigo\":\"DV05\",\"Cantidad\":3}},{{\"Inicio\":\"2026-07-16\",\"EmpleadoId\":{persona},\"Codigo\":\"DV09\",\"Cantidad\":4}}]";var conC=await SimularHoras("Con",cuadroH);var segunda=(int)Pagos(conC)[1]["Id"];
    Check(DeHoras(conC).Where(r=>(int)r["LiquidacionEmpleadoId"]==segunda).Select(r=>((string)r["Codigo"],D(r,"Cantidad"))).OrderBy(x=>x.Item1).SequenceEqual(new[]{("DV05",3m),("DV09",4m)})&&Pagos(conC)[1]["FuenteHoras"].ToString()=="Cuadro","Las horas del cuadro reemplazan las registradas y las extras entran aunque falte decidirlas");
    Check(await db.Novedades.CountAsync(n=>n.PeriodoId==idJ0||n.PeriodoId==idJ1)==horasAntes&&(await Neto(0),await Neto(1))==netosAntes&&(await Marca(0)).SequenceEqual(marcasAntes.Item1)&&(await Marca(1)).SequenceEqual(marcasAntes.Item2),"Comparar con y sin extras no cambia la nómina calculada");
    await Rechaza(()=>SimularHoras("Tal"),"La opción de horas solo admite con o sin");
    foreach(var (op,texto) in new[]{("con","Con extras"),("sin","sin horas extras ni recargos")})Check((await cliente.GetStringAsync($"/Nomina/Contratos/Simular/{contrato}?mes=2026-07&extras={op}")).Contains(texto),"La ventana simula el pago "+op+" extras");
    var liqCon=WebUtility.HtmlDecode(await cliente.GetStringAsync($"/Nomina/Contratos/Liquidar/{contrato}?Fecha=2026-07-31&Causa=Voluntario"));var liqSin=WebUtility.HtmlDecode(await cliente.GetStringAsync($"/Nomina/Contratos/Liquidar/{contrato}?Fecha=2026-07-31&Causa=Voluntario&Extras=sin"));
    Check(liqCon.Contains("Registrar liquidación</button>")&&liqSin.Contains("No incluido")&&!liqSin.Contains("Registrar liquidación</button>"),"La liquidación del contrato compara con y sin extras y solo se registra con ellas");
    if(Environment.GetEnvironmentVariable("VERHTML") is{ Length:>0} carpetaVer)foreach(var (n,ruta) in new[]{("con","Simular/131?mes=2026-12&extras=con"),("sin","Simular/131?mes=2026-12&extras=sin"),("nov","Simular/131?mes=2026-11"),("lab","Simular/142?mes=2026-12"),("aux","Simular/130?mes=2026-12"),("liq","Liquidar/131?Fecha=2026-12-30&Causa=Voluntario"),("liqsin","Liquidar/131?Fecha=2026-12-30&Causa=Voluntario&Extras=sin")})await File.WriteAllTextAsync(Path.Combine(carpetaVer,n+".html"),await (await cliente.GetAsync("/Nomina/Contratos/"+ruta)).Content.ReadAsStringAsync());
    Check(await Enviar("/Nomina/Liquidaciones","/Nomina/Liquidaciones/Recalcular",new(){{"periodoId",Per(0).ToString()},{"version",Convert.ToBase64String(await Marca(0))},{"motivo","Corregir a mano"},{"solicitud",Guid.NewGuid().ToString()},{"soloReabrir","true"}})==HttpStatusCode.Redirect&&await db.Periodos.CountAsync(p=>(p.Id==julio[0].Id||p.Id==julio[1].Id)&&p.Estado=="Abierto")==2&&await Neto(0)==0,"Solo reabrir deja abiertas las dos capturas sin calcular");
    var ventanaSim=await cliente.GetAsync($"/Nomina/Contratos/Simular/{contrato}?mes=2026-07");Check(ventanaSim.StatusCode==HttpStatusCode.OK&&(await ventanaSim.Content.ReadAsStringAsync()).Contains("en el mes"),"La ventana del contrato simula el mes elegido");
    var fueraMes=await cliente.GetAsync($"/Nomina/Contratos/Simular/{contrato}?mes=2025-07");Check((await fueraMes.Content.ReadAsStringAsync()).Contains("vigente en ese mes"),"Un mes fuera del contrato explica por qué no se puede");
    var motivoOtro=await db.Database.SqlQuery<int>($"SELECT Id Value FROM dbo.ThMotivoAusencia WHERE Codigo=N'OTRO'").SingleAsync();await Rechaza(()=>Proceso("usp_Nm_GuardarMotivoAusencia",P("@MotivoId",SqlDbType.Int,motivoOtro),P("@Tipo",SqlDbType.NVarChar,"Inventado",30)),"Un tipo de nómina desconocido se rechaza");
    Check((await cliente.GetAsync("/Nomina/Ausencias")).StatusCode==HttpStatusCode.OK,"Las ausencias muestran lo de Talento Humano y sus motivos");
    // Pago de horas extras: 18 diurnas de lunes a viernes y 8 en domingo.
    int trabajador=empleados[2],contratoX=contratos[2];await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.ThTurno(EmpleadoId,Inicio,Fin,DescansoMinutos,Tipo,Anulado) SELECT {trabajador},v.D+'T07:00:00-05:00',v.D+v.H,0,N'Día ficticio',0 FROM(VALUES('2026-07-06','T19:00:00-05:00'),('2026-07-07','T19:00:00-05:00'),('2026-07-08','T19:00:00-05:00'),('2026-07-09','T19:00:00-05:00'),('2026-07-10','T19:00:00-05:00'),('2026-07-12','T15:00:00-05:00'))v(D,H)");
    var paginaX="/Nomina/HorasExtras?periodoId="+Per(0);async Task<string> HuellaX()=>WebUtility.HtmlDecode(Regex.Match(await cliente.GetStringAsync(paginaX),"name=\"huella\" value=\"([^\"]+)\"").Groups[1].Value);
    async Task DecidirX(string accion,string? huella=null)=>await Enviar(paginaX,"/Nomina/HorasExtras/Decidir",new(){{"periodoId",Per(0).ToString()},{"huella",huella??await HuellaX()},{"accion",accion},{"empleados",trabajador.ToString()}});
    async Task<decimal> HorasX(string codigo)=>await Numero($"SELECT ISNULL(SUM(n.Cantidad),0) Value FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.PeriodoId={idJ0} AND n.ContratoId={contratoX} AND c.Codigo={codigo}");
    async Task<decimal> LineaX(int c,int q,string codigo)=>await Numero($"SELECT ISNULL(SUM(d.Valor),0) Value FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId WHERE l.PeriodoId={idJ[q]} AND e.ContratoId={c} AND d.Codigo={codigo} AND l.Estado NOT IN(N'Reversada',N'Sustituida')");
    var listaX=WebUtility.HtmlDecode(await cliente.GetStringAsync(paginaX));Check(listaX.Contains("Prueba automática 2")&&listaX.Contains("Por decidir")&&listaX.Contains("18 h")&&listaX.Contains("8 h"),"El módulo muestra las horas extras diurnas y dominicales de cada colaborador");
    Check((await cliente.GetStringAsync("/Nomina/Liquidaciones/Recalcular?periodoId="+Per(0))).Contains("sin decidir"),"El recálculo avisa que hay horas extras sin decidir");
    var viejaX=await HuellaX();await DecidirX("Pago");Check(await HorasX("DV08")==18&&await HorasX("DV10")==8,"Pagar suma las horas extras a la nómina abierta");
    await DecidirX("Compensatorio",viejaX);Check(await HorasX("DV08")==18,"Una página vieja no cambia la decisión");
    await DecidirX("Compensatorio:"+trabajador);Check(await HorasX("DV08")==18,"Una decisión tomada queda bloqueada");
    listaX=WebUtility.HtmlDecode(await cliente.GetStringAsync(paginaX));Check(listaX.Contains("Revertida:"+trabajador)&&!listaX.Contains("hx-uno\" name"),"Una persona decidida ofrece revertir y ya no se puede marcar");
    await DecidirX("Revertida:"+trabajador);Check(await HorasX("DV08")==0&&(await cliente.GetStringAsync(paginaX)).Contains("Revertida, por decidir"),"Revertir saca las horas de la nómina abierta y permite decidir de nuevo");
    await DecidirX("Compensatorio:"+trabajador);Check(await HorasX("DV08")+await HorasX("DV10")==0,"Compensar retira las horas extras de la nómina");
    await DecidirX("Revertida:"+trabajador);await DecidirX("Pago:"+trabajador);await Recalcular(0,Guid.NewGuid());Check(await LineaX(contratoX,0,"DV08")>0&&await LineaX(contratoX,0,"DV10")>0,"Las horas extras decididas se pagan en la liquidación");
    await DecidirX("Revertida:"+trabajador);await DecidirX("Compensatorio");Check(await LineaX(contratoX,0,"DV08")>0&&(await cliente.GetStringAsync(paginaX)).Contains("Ir a recalcular"),"Con la nómina calculada, el cambio pide recalcular");
    var decisionX=(await Proceso("usp_Nm_ConsultarHorasTurnos",P("@Desde",SqlDbType.Date,new DateTime(2026,7,1)),P("@Hasta",SqlDbType.Date,new DateTime(2026,7,15)))).Tables[4].Rows.Cast<DataRow>().Single(r=>(int)r["EmpleadoId"]==trabajador);
    Check((await cliente.GetStringAsync(paginaX)).Contains("NmDecisionHoras"),"Con el parámetro en S, el Administrador ve el icono de eliminar");
    await Enviar(paginaX,"/Nomina/Eliminacion/Eliminar",new(){{"entidad","NmDecisionHoras"},{"id",decisionX["Id"].ToString()!},{"version",Convert.ToBase64String((byte[])decisionX["Version"])},{"volver",paginaX}});var sinX=await cliente.GetStringAsync(paginaX);Check(!sinX.Contains("NmDecisionHoras")&&sinX.Contains("Por decidir"),"Eliminar borra la decisión y las horas del cuadro se conservan");
    await DecidirX("Compensatorio");
    // Retención y valores exactos del mes: la suma de las quincenas da el valor mensual.
    foreach(var (valor,nombre) in new[]{(10661661m,"salario"),(1750905m,"mínimo de 2026"),(249095m,"auxilio de transporte"),(1927746m,"mínimo de 2027")}){var partes=await Numero($"SELECT dbo.fn_Nm_ValorDias({valor},0,15,1,30) Value");partes+=await Numero($"SELECT dbo.fn_Nm_ValorDias({valor},15,15,1,30) Value");Check(partes==valor,$"Las dos quincenas suman exactamente el {nombre} de {valor:N0}");}
    DataRow[] Retenido(DataSet p)=>p.Tables[2].Rows.Cast<DataRow>().Where(r=>(string)r["Codigo"]=="DX01").ToArray();var q1=await Propuesta(Per(0));var q2=await Propuesta(Per(1));
    Check(Retenido(q1).Length==0,"La primera quincena no descuenta retención");
    foreach(var r in q2.Tables[1].Rows.Cast<DataRow>()){var ingreso=D(r,"IngresoRet");var norenta=D(r,"NoRenta");var uvt=Math.Round((ingreso-norenta-Math.Round((ingreso-norenta)*0.25m,0,MidpointRounding.AwayFromZero))/52374m,2,MidpointRounding.AwayFromZero);var debida=uvt<=95?0:uvt<=150?(uvt-95)*0.19m:(uvt-150)*0.28m+10;debida=Math.Round(Math.Round(debida,2,MidpointRounding.AwayFromZero)*52374m/1000m,0,MidpointRounding.AwayFromZero)*1000m;
     var puesta=Retenido(q2).Where(n=>(int)n["ContratoId"]==(int)r["ContratoId"]).Sum(n=>D(n,"Valor"));Check(puesta==debida,$"Retención del mes en la última quincena: ingreso {ingreso:N0}, {uvt} UVT, {puesta:N0}");}
    var ventanaX=await cliente.GetStringAsync("/Nomina/Liquidaciones/Recalcular?periodoId="+Per(0));await Enviar("/Nomina/Liquidaciones","/Nomina/Liquidaciones/Recalcular",new(){{"periodoId",Per(0).ToString()},{"version",Convert.ToBase64String(await Marca(0))},{"motivo","Horas compensadas"},{"solicitud",Guid.NewGuid().ToString()},{"turnos",WebUtility.HtmlDecode(Regex.Match(ventanaX,"name=\"turnos\" value=\"([^\"]+)\"").Groups[1].Value)}});
    Check(await LineaX(contratoX,0,"DV08")==0&&await LineaX(contratoX,0,"DV01")>0,"Al recalcular, las horas compensadas salen del pago");
    // Préstamo aprobado en Talento Humano.
    int deudor=empleados[0],contratoP=contratos[0];var altaP=await cliente.PostAsync("/TalentoHumano/Prestamos/Registrar",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",await Token("/TalentoHumano/Prestamos/Registrar")},{"EmpleadoId",deudor.ToString()},{"Tipo","Prestamo"},{"Entidad",tag},{"Referencia",tag},{"MontoTotal","100000"},{"Cuotas","2"},{"ValorCuota","60000"},{"InicioDescuento","2026-07-01"},{"Frecuencia","CadaNomina"}}));Check(altaP.StatusCode==HttpStatusCode.Redirect,"El préstamo se registra en Talento Humano"+(altaP.StatusCode==HttpStatusCode.Redirect?"":": "+altaP.StatusCode+" "+string.Join(" · ",Regex.Matches(WebUtility.HtmlDecode(await altaP.Content.ReadAsStringAsync()),"(?s)<li>(.*?)</li>|alert-danger[^>]*>(.*?)<").Select(m=>m.Value).TakeLast(6))));
    async Task<(int Id,string Version,string Estado)> PrestamoP(){var p=await th.ThPrestamos.AsNoTracking().SingleAsync(p=>p.EmpleadoId==deudor);return(p.Id,Convert.ToBase64String(p.Version),p.Estado.ToString());}
    async Task<decimal> AbonadoTh(bool deNomina)=>await Numero($"SELECT ISNULL(SUM(a.Valor),0) Value FROM dbo.ThAbonoPrestamo a JOIN dbo.ThPrestamo p ON p.Id=a.PrestamoId WHERE p.EmpleadoId={deudor} AND a.Anulado=0 AND a.DeNomina={deNomina}");
    async Task<decimal> Saldo()=>await Numero($"SELECT o.Capital-ISNULL((SELECT SUM(Valor) FROM dbo.NmAbonoObligacion WHERE ObligacionId=o.Id),0) Value FROM dbo.NmObligacion o WHERE o.ContratoId={contratoP}");
    Check(await Numero($"SELECT CONVERT(decimal,COUNT(*)) Value FROM dbo.NmObligacion WHERE ContratoId={contratoP}")==0,"Un préstamo pendiente no llega a Nómina");
    var pP=await PrestamoP();await Enviar("/TalentoHumano/Prestamos","/TalentoHumano/Prestamos/Aprobar",new(){{"id",pP.Id.ToString()},{"version",pP.Version}});Check(await Saldo()==100000m,"Aprobar en Talento Humano crea el descuento en Nómina");
    for(var q=0;q<2;q++)await Recalcular(q,Guid.NewGuid());Check(await LineaX(contratoP,0,"DX63")==0&&await LineaX(contratoP,1,"DX63")==100000m,"Las cuotas entran solas y se descuentan en la segunda quincena");
    pP=await PrestamoP();await Enviar("/TalentoHumano/Prestamos","/TalentoHumano/Prestamos/Anular",new(){{"id",pP.Id.ToString()},{"version",pP.Version}});Check((await PrestamoP()).Estado=="Aprobada","No se anula un préstamo que ya está en una nómina calculada");
    async Task AbonarTh(int valor,string referencia)=>await Enviar("/TalentoHumano/Prestamos/Detalle/"+pP.Id,"/TalentoHumano/Prestamos/Abonar",new(){{"id",pP.Id.ToString()},{"FechaPago","2026-07-05"},{"Valor",valor.ToString()},{"Referencia",referencia}});
    await AbonarTh(10000,"CAJA-1");Check(await AbonadoTh(false)==0,"No se abona un saldo que la nómina ya está descontando");
    foreach(var periodoP in new[]{idJ0,idJ1}){var liqP=await db.Database.SqlQuery<int>($"SELECT MAX(Id) Value FROM dbo.NmLiquidacion WHERE PeriodoId={periodoP}").SingleAsync();
    foreach(var paso in new[]{"Revisar","Aprobar"}){var marcaL=await db.Database.SqlQuery<byte[]>($"SELECT CONVERT(varbinary(8),Version) Value FROM dbo.NmLiquidacion WHERE Id={liqP}").SingleAsync();await Proceso("usp_Nm_AccionLiquidacion",P("@Id",SqlDbType.Int,liqP),P("@Version",SqlDbType.Binary,marcaL,8),P("@Accion",SqlDbType.NVarChar,paso,20),P("@Motivo",SqlDbType.NVarChar,"Ficticio",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));}
    if(periodoP==idJ0)Check(await AbonadoTh(true)==0&&await Saldo()==100000m,"Aprobar la quincena plena no abona el préstamo");}
    Check(await AbonadoTh(true)==100000m&&await Saldo()==0,"Aprobar la quincena que descuenta registra los abonos en Talento Humano");
    var detalleP=WebUtility.HtmlDecode(await cliente.GetStringAsync("/TalentoHumano/Prestamos/Detalle/"+pP.Id));Check(detalleP.Contains("Descontada")&&detalleP.Contains("Desde Nómina"),"El préstamo muestra las cuotas descontadas en Nómina");
    await Proceso("usp_Nm_RecalcularPeriodo",P("@PeriodoId",SqlDbType.Int,Per(0)),P("@Version",SqlDbType.Binary,await Marca(0),8),P("@Motivo",SqlDbType.NVarChar,"Reabrir",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()),P("@SoloReabrir",SqlDbType.Bit,true));
    Check(await AbonadoTh(true)==0&&await Saldo()==100000m,"Reversar la nómina devuelve el saldo en los dos lados");
    await AbonarTh(10000,"CAJA-1");Check(await AbonadoTh(false)==10000m&&await Saldo()==90000m,"Un abono en Talento Humano baja el saldo de Nómina");
    for(var q=0;q<2;q++)await Recalcular(q,Guid.NewGuid());Check(await LineaX(contratoP,0,"DX63")==0&&await LineaX(contratoP,1,"DX63")==90000m,"Las cuotas se ajustan al nuevo saldo");
    Console.WriteLine("RESULTADO: preparación automática, ausencias, condiciones, ajuste mensual, historial y retiro aprobados.");
}
finally
{
    await db.Database.ExecuteSqlInterpolatedAsync($"DELETE t FROM dbo.ThTurno t JOIN dbo.NmEmpleado e ON e.Id=t.EmpleadoId WHERE e.Identificacion LIKE {tag}+'%';DELETE a FROM dbo.ThAusencia a JOIN dbo.NmEmpleado e ON e.Id=a.EmpleadoId WHERE e.Identificacion LIKE {tag}+'%';DELETE v FROM dbo.ThVacacion v JOIN dbo.NmEmpleado e ON e.Id=v.EmpleadoId WHERE e.Identificacion LIKE {tag}+'%'");
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($"DELETE a FROM dbo.ThAbonoPrestamo a JOIN dbo.ThPrestamo p ON p.Id=a.PrestamoId WHERE p.EmpleadoId IN(SELECT EmpleadoId FROM dbo.NmContrato WHERE EmpresaId={empresaId});DELETE dbo.ThPrestamo WHERE EmpleadoId IN(SELECT EmpleadoId FROM dbo.NmContrato WHERE EmpresaId={empresaId});DECLARE @O TABLE(Id int);INSERT @O SELECT o.Id FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId WHERE c.EmpresaId={empresaId};DELETE dbo.NmAbonoObligacion WHERE ObligacionId IN(SELECT Id FROM @O);DELETE dbo.NmCuotaPeriodo WHERE ObligacionId IN(SELECT Id FROM @O);DELETE dbo.NmObligacion WHERE Id IN(SELECT Id FROM @O);DELETE m FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId} AND m.ReversaDeId IS NOT NULL;DELETE m FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId};");
    if(empresaId>0){await RetirarRetiro();await RetirarCalculos();}
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($@"
DELETE d FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId={empresaId};DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId={empresaId};DELETE n FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE FROM dbo.NmPeriodo WHERE EmpresaId={empresaId};DELETE FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId};DELETE a FROM dbo.NmAusencia a JOIN dbo.NmContrato c ON c.Id=a.ContratoId WHERE c.EmpresaId={empresaId};DELETE k FROM dbo.NmCondicionContrato k JOIN dbo.NmContrato c ON c.Id=k.ContratoId WHERE c.EmpresaId={empresaId};
DELETE s FROM dbo.NmSalarioVigencia s JOIN dbo.NmContrato c ON c.Id=s.ContratoId WHERE c.EmpresaId={empresaId};DELETE FROM dbo.NmContrato WHERE EmpresaId={empresaId};DELETE FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId={empresaId};DELETE FROM dbo.NmEmpresa WHERE Id={empresaId};DELETE FROM dbo.NmConceptoBase WHERE ConceptoId={conceptoPrueba};DELETE FROM dbo.NmConcepto WHERE Id={conceptoPrueba};");
    await db.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();if(institucionId>0)await th.Instituciones.Where(i=>i.Id==institucionId).ExecuteDeleteAsync();await app.StopAsync();Console.WriteLine("Escenario ficticio eliminado.");
}
static SqlParameter P(string n,SqlDbType t,object? v,int size=0)=>NominaSp.P(n,t,v,size);
static void Check(bool valor,string texto){if(!valor)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaNominaException){Console.WriteLine("OK: "+texto);return;}throw new Exception("No se rechazó: "+texto);}
