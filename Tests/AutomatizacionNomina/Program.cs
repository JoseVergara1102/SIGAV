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
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5216");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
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
    Check(nov.Single(n=>(string)n["Codigo"]=="DV55")["Valor"].Equals(128516.40m)&&nov.Single(n=>(string)n["Codigo"]=="DV50")["Valor"].Equals(192774.60m),"Los días 1 y 2 van a la empresa y los siguientes a la EPS");
    Check(nov.Count(n=>(string)n["Codigo"]=="DX05")==2&&nov.Any(n=>(int)n["ContratoId"]==contratos[1]&&n["Valor"].Equals(38555m)),"La solidaridad aplica desde cuatro mínimos y excluye al pensionado");
    Check(D(x[contratos[3]],"Ibc")==8771244.3m&&D(x[contratos[3]],"Prest")==0&&D(x[contratos[3]],"Transporte")==0,"El salario integral cotiza sobre el 70 % y no forma prestaciones");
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
    if(args.Contains("--servir"))
    {
        var carpeta=Path.Combine(root,"artifacts","automatizacion-ui");Directory.CreateDirectory(carpeta);var detener=Path.Combine(carpeta,"detener");
        await File.WriteAllTextAsync(Path.Combine(carpeta,"sesion.json"),System.Text.Json.JsonSerializer.Serialize(new{Cookie=cliente.DefaultRequestHeaders.GetValues("Cookie").First(),PeriodoId=periodos[0].Id,ContratoId=contratos[1],EmpresaId=empresaId}));
        for(var n=0;n<480&&!File.Exists(detener);n++)await Task.Delay(250);
        File.Delete(detener);File.Delete(Path.Combine(carpeta,"sesion.json"));
    }
    // UVT artificial dentro de una transacción que siempre se revierte.
    await using(var cn=new SqlConnection(db.Database.GetConnectionString()))
    {
        await cn.OpenAsync();await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        try
        {
            async Task<object?> Sql(string t,params SqlParameter[] p){await using var cmd=new SqlCommand(t,cn,tx);cmd.Parameters.AddRange(p);return await cmd.ExecuteScalarAsync();}
            await Sql("UPDATE dbo.NmParametroAnual SET Uvt=10000 WHERE Anio=2027");var ids=new List<int>();
            foreach(var p in periodos)ids.Add(Convert.ToInt32(await Sql("DECLARE @v binary(8)=(SELECT Version FROM dbo.NmPeriodo WHERE Id=@p);EXEC dbo.usp_Nm_Liquidar @u,@p,@v,@s,1;",P("@u",SqlDbType.Int,admin.idCliente),P("@p",SqlDbType.Int,p.Id),P("@s",SqlDbType.UniqueIdentifier,Guid.NewGuid()))));
            async Task<decimal> L(int q,int c,string codigo)=>Convert.ToDecimal(await Sql("SELECT ISNULL(SUM(l.Valor),-1) FROM dbo.NmLiquidacionLinea l JOIN dbo.NmLiquidacionEmpleado e ON e.Id=l.LiquidacionEmpleadoId WHERE e.LiquidacionId=@l AND e.ContratoId=@c AND l.Codigo=@k",P("@l",SqlDbType.Int,ids[q]),P("@c",SqlDbType.Int,contratos[c]),P("@k",SqlDbType.NVarChar,codigo,30)));
            async Task Igual(decimal esperado,int q,int c,string codigo,string texto){var v=await L(q,c,codigo);Check(v==esperado,$"{texto} ({codigo}={v}, esperado {esperado})");}
            await Igual(642582m,0,0,"DV01","Sueldo de los días trabajados");await Igual(98084.67m,0,0,"DV03","Transporte sin los días de incapacidad");await Igual(15653.30m,0,0,"AP-ARL","ARL de clase III sobre tiempo laborado");await Igual(25703.28m,0,0,"AP-CAJA","Caja sin incapacidades");
            await Igual(0,0,2,"DX03","El pensionado no aporta pensión");await Igual(0,0,2,"AP-PENSION","La empresa no aporta pensión del pensionado");await Igual(174000m,0,2,"AP-ARL","ARL de clase V");await Igual(208333.35m,0,2,"PR-VACACIONES","Vacaciones dobles por alto riesgo");
            await Igual(0,0,3,"PR-PRIMA","El integral no provisiona prima");await Igual(173497.14m,0,1,"DX02","Salud inicial con el rango de cuatro mínimos");
            await Igual(458987.14m,1,1,"DV08","Horas extra por cantidad y factor");await Igual(Math.Round(8169971.14m*.055m,2)-173497.14m,1,1,"DX02","La segunda quincena ajusta la salud del mes completo");await Igual(43145m,1,1,"DX05","La solidaridad completa el valor del mes");
            await Igual(Math.Round(4*minimo/2*.04m,2),0,1,"DX03","Pensión ordinaria del trabajador");
            var bloqueado=false;try{await Sql("DECLARE @v binary(8)=(SELECT Version FROM dbo.NmLiquidacion WHERE Id=@l);EXEC dbo.usp_Nm_AccionLiquidacion @u,@l,@v,N'Reversar',N'Prueba',@s;",P("@u",SqlDbType.Int,admin.idCliente),P("@l",SqlDbType.Int,ids[0]),P("@s",SqlDbType.UniqueIdentifier,Guid.NewGuid()));}catch(SqlException ex)when(ex.Number==51007){bloqueado=true;}
            Check(bloqueado,"No se reversa la primera quincena mientras la segunda conserva su ajuste");
        }
        finally{if(tx.Connection!=null)await tx.RollbackAsync();}
    }
    Check((await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027)).Uvt==decretado.Uvt,"La UVT real no cambió");
    Console.WriteLine("RESULTADO: preparación automática, ausencias, condiciones, ajuste mensual, historial y retiro aprobados.");
}
finally
{
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($@"
DELETE d FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId={empresaId};DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId={empresaId};DELETE n FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE FROM dbo.NmPeriodo WHERE EmpresaId={empresaId};DELETE FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId};DELETE a FROM dbo.NmAusencia a JOIN dbo.NmContrato c ON c.Id=a.ContratoId WHERE c.EmpresaId={empresaId};DELETE k FROM dbo.NmCondicionContrato k JOIN dbo.NmContrato c ON c.Id=k.ContratoId WHERE c.EmpresaId={empresaId};
DELETE s FROM dbo.NmSalarioVigencia s JOIN dbo.NmContrato c ON c.Id=s.ContratoId WHERE c.EmpresaId={empresaId};DELETE FROM dbo.NmContrato WHERE EmpresaId={empresaId};DELETE FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId={empresaId};DELETE FROM dbo.NmEmpresa WHERE Id={empresaId};DELETE FROM dbo.NmConceptoBase WHERE ConceptoId={conceptoPrueba};DELETE FROM dbo.NmConcepto WHERE Id={conceptoPrueba};");
    await db.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();if(institucionId>0)await th.Instituciones.Where(i=>i.Id==institucionId).ExecuteDeleteAsync();await app.StopAsync();Console.WriteLine("Escenario ficticio eliminado.");
}
static SqlParameter P(string n,SqlDbType t,object? v,int size=0)=>NominaSp.P(n,t,v,size);
static void Check(bool valor,string texto){if(!valor)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaNominaException){Console.WriteLine("OK: "+texto);return;}throw new Exception("No se rechazó: "+texto);}
