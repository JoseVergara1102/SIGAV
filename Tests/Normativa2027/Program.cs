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
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5214");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;var th=sp.GetRequiredService<SigavSeguridadContext>();var db=sp.GetRequiredService<SigavNominaContext>();var sql=sp.GetRequiredService<NominaSp>();var servicio=sp.GetRequiredService<NominaService>();
var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));sp.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5214")};cliente.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="NL27"+Guid.NewGuid().ToString("N")[..8];int empresaId=0,institucionId=0;var empleados=new List<int>();var contratos=new List<int>();var catalogos=new List<int>();var minimo=1927746m;
async Task<DataSet> Proceso(string nombre,params SqlParameter[] p)=>await sql.Ejecutar(nombre,p);
async Task<NmCatalogo> Catalogo(string tipo){var x=new NmCatalogo{Tipo=tipo,Codigo=tag,Nombre="Prueba normativa "+tag};await servicio.Guardar(x,false);catalogos.Add(x.Id);return x;}
async Task<DataSet> Consulta(string texto){await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();await using var cmd=new SqlCommand(texto,cn);await using var rd=await cmd.ExecuteReaderAsync();var ds=new DataSet();do{if(rd.FieldCount==0)continue;var t=new DataTable();for(var i=0;i<rd.FieldCount;i++)t.Columns.Add(rd.GetName(i),rd.GetFieldType(i));while(await rd.ReadAsync()){var v=new object[rd.FieldCount];rd.GetValues(v);t.Rows.Add(v);}ds.Tables.Add(t);}while(await rd.NextResultAsync());return ds;}
try
{
    var parametros=await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027);Check(parametros.SalarioMinimo==minimo&&parametros.AuxilioTransporte==294254,"Los parámetros de 2027 coinciden con los decretos oficiales");
    var funciones=await Consulta("SELECT dbo.fn_Nm_SaludDependiente2027(100,1927746*3,1927746) T3,dbo.fn_Nm_SaludDependiente2027(100,1927746*3+1,1927746) T3Mas,dbo.fn_Nm_SaludDependiente2027(100,1927746*4+1,1927746) T4Mas,dbo.fn_Nm_SaludDependiente2027(100,1927746*10+1,1927746) T10Mas,dbo.fn_Nm_SaludDependiente2027(100,1927746*20+1,1927746) T20Mas;SELECT dbo.fn_Nm_AuxilioTransporte2027(30,1927746*2,1927746,294254) Tope,dbo.fn_Nm_AuxilioTransporte2027(30,1927746*2+1,1927746,294254) Superior,dbo.fn_Nm_AuxilioTransporte2027(15,1927746,1927746,294254) Quincena;SELECT dbo.fn_Nm_RetencionUvt2027(65) R65,dbo.fn_Nm_RetencionUvt2027(80) R80,dbo.fn_Nm_RetencionUvt2027(100) R100,dbo.fn_Nm_RetencionUvt2027(700) R700;");
    Check(funciones.Tables[0].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{4m,4.5m,5.5m,6m,6.5m}),"La salud dependiente distingue todos los tramos de la Ley 2646");
    Check(funciones.Tables[1].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{294254m,0m,147127m}),"El transporte respeta el tope inclusivo de dos mínimos y los días reconocidos");
    Check(funciones.Tables[2].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{0m,1.35m,3.95m,185m}),"La tabla de retención aplica el umbral y las constantes del texto sancionado");
    var patronal=await Consulta("SELECT dbo.fn_Nm_Patronal2027(100,1927746*4,1927746*4,1927746,1,N'Salud') Salud,dbo.fn_Nm_Patronal2027(100,1927746*4,1927746*4,1927746,1,N'ICBF') Icbf,dbo.fn_Nm_Patronal2027(100,1927746*4,1927746*4,1927746,1,N'SENA') Sena,dbo.fn_Nm_Patronal2027(100,1927746*4,1927746*4,1927746,0,N'Salud') General;SELECT dbo.fn_Nm_AuxilioTransporte2027(31,1927746,1927746,294254) DiasInvalidos,dbo.fn_Nm_Patronal2027(100,1927746*4,1927746*4,1927746,NULL,N'Salud') PerfilPendiente;");
    Check(patronal.Tables[0].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{3.75m,1.25m,.75m,8.5m}),"El aporte patronal distingue tarifas marginales de las generales sin exoneración");
    Check(patronal.Tables[1].Rows[0].ItemArray.All(v=>v is DBNull),"Los días fuera del límite y el perfil sin confirmar no producen importes válidos");
    if(parametros.Uvt==null)await Rechaza(()=>Proceso("usp_Nm_ConsultarRetencion2027",P("@BaseMensual",SqlDbType.Decimal,7000000m)),"La retención en pesos se bloquea mientras no exista UVT oficial verificada");
    var institucion=new Sigav.Models.Navegacion.Institucion{Nit=tag,Nombre="Clínica ficticia "+tag,Sigla=tag};th.Instituciones.Add(institucion);await th.SaveChangesAsync();institucionId=institucion.Id;
    await Proceso("usp_Nm_VincularOrganizacion");empresaId=await db.Empresas.Where(e=>e.InstitucionId==institucion.Id).Select(e=>e.Id).SingleAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.NmPerfilLegalEmpresa(EmpresaId,Regimen) VALUES({empresaId},N'Privado')");
    var cargo=await Catalogo("cargos");var centro=await Catalogo("centros-costo");var tipo=await db.Catalogos.FirstAsync(c=>c.Tipo=="tipos-contrato"&&c.Codigo=="IND");
    for(var i=0;i<2;i++){var e=new NmEmpleado{Identificacion=tag+i,Nombres="Prueba legal "+i,Apellidos=tag};await servicio.Guardar(e,false);empleados.Add(e.Id);var c=new NmContrato{EmpleadoId=e.Id,EmpresaId=empresaId,Numero=tag+i,TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=centro.Id,Inicio=new(2026,1,1),Salario=i==0?1750905:4*minimo,HorasMes=210,Periodicidad="Quincenal"};await servicio.Guardar(c,false);contratos.Add(c.Id);}
    await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));
    Check(await db.Contratos.AsNoTracking().AnyAsync(c=>c.Id==contratos[0]&&c.Salario==1750905),"El ajuste del mínimo conserva el salario contractual de 2026");
    var normativa=await Proceso("usp_Nm_ConsultarNormativa",P("@EmpresaId",SqlDbType.Int,empresaId));Check((decimal)normativa.Tables[3].Rows.Cast<DataRow>().Single(r=>(int)r["Id"]==contratos[0])["Salario2027"]==minimo,"El salario vigente de enero aplica el mínimo de 2027");
    Check(normativa.Tables[4].Rows.Count==10,"Repetir la configuración no duplica las reglas");
    var periodo=new NmPeriodo{EmpresaId=empresaId,Codigo=tag,Nombre="Escenario interno enero 2027",Inicio=new(2027,1,1),Fin=new(2027,1,15),Pago=new(2027,1,15),Periodicidad="Quincenal"};await servicio.Guardar(periodo,false);
    await servicio.CambiarPeriodo(periodo.Id,periodo.Version,"abrir");
    Check(await db.Periodos.AsNoTracking().AnyAsync(p=>p.Id==periodo.Id&&p.Estado=="Abierto"),"La captura se puede preparar mientras se verifica la UVT, sin generar resultados");
    var preparar=await Proceso("usp_Nm_PrepararPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id));Check((decimal)preparar.Tables[1].Rows.Cast<DataRow>().Single(r=>(int)r["ContratoId"]==contratos[0])["Salario"]==minimo,"La preparación propone bases a partir del salario fechado de 2027");
    for(var i=0;i<2;i++){var mensual=i==0?minimo:4*minimo;await Proceso("usp_Nm_GuardarBase",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[i]),P("@DiasSalario",SqlDbType.Decimal,15),P("@IBC",SqlDbType.Decimal,mensual/2),P("@BasePrestaciones",SqlDbType.Decimal,mensual/2+(i==0?147127:0)),P("@Fuente",SqlDbType.NVarChar,"Base ficticia revisada",1000));}
    var legal=await Proceso("usp_Nm_ConsultarLegalPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[0]));var baseVersion=(byte[])legal.Tables[0].Rows[0]["BaseVersion"];
    var ruta=$"/Nomina/Normativa/Revisar?periodoId={periodo.Id}&contratoId={contratos[0]}";var html=await cliente.GetStringAsync(ruta);var token=Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    var respuesta=await cliente.PostAsync("/Nomina/Normativa/Revisar",new FormUrlEncodedContent(new Dictionary<string,string>{{"PeriodoId",periodo.Id.ToString()},{"ContratoId",contratos[0].ToString()},{"BaseVersion",Convert.ToBase64String(baseVersion)},{"DiasTransporte","15"},{"DevengoMensual",minimo.ToString("0")},{"IbcMensual",minimo.ToString("0")},{"BaseParafiscal",(minimo/2).ToString("0")},{"BaseParafiscalMensual",minimo.ToString("0")},{"Fuente","Soportes ficticios de asistencia"},{"__RequestVerificationToken",WebUtility.HtmlDecode(token)}}));
    Check(respuesta.StatusCode==HttpStatusCode.Redirect,"La revisión legal se guarda desde el formulario MVC con antifalsificación");
    legal=await Proceso("usp_Nm_ConsultarLegalPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[1]));
    await Proceso("usp_Nm_DatoLegalPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[1]),P("@DiasTransporte",SqlDbType.Decimal,0),P("@DevengoMensual",SqlDbType.Decimal,4*minimo),P("@IbcMensual",SqlDbType.Decimal,4*minimo),P("@BaseParafiscal",SqlDbType.Decimal,2*minimo),P("@BaseParafiscalMensual",SqlDbType.Decimal,4*minimo),P("@Fuente",SqlDbType.NVarChar,"Bases ficticias mensuales conjuntas",1000),P("@BaseVersion",SqlDbType.Binary,legal.Tables[0].Rows[0]["BaseVersion"],8));
    var pActual=await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==periodo.Id);await servicio.CambiarPeriodo(pActual.Id,pActual.Version,"bloquear");pActual=await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==periodo.Id);
    async Task<DataSet> Calcular()=>await Proceso("usp_Nm_Liquidar",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@Version",SqlDbType.Binary,pActual.Version,8),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()),P("@EsPrueba",SqlDbType.Bit,true));
    await Rechaza(Calcular,"Los aportes patronales exigen confirmar la calidad tributaria del empleador");
    normativa=await Proceso("usp_Nm_ConsultarNormativa",P("@EmpresaId",SqlDbType.Int,empresaId));await Proceso("usp_Nm_PerfilLegal",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Exonerado",SqlDbType.Bit,true),P("@Soporte",SqlDbType.NVarChar,"Clasificación tributaria ficticia",1000),P("@Version",SqlDbType.Binary,normativa.Tables[1].Rows[0]["Version"],8));
    if(parametros.Uvt==null)await Rechaza(Calcular,"El neto no se presenta como completo mientras falta la UVT oficial");
    // Valor artificial aislado en una transacción no confirmada: nunca se publica como UVT oficial.
    DataSet detalle;
    await using(var cn=new SqlConnection(db.Database.GetConnectionString()))
    {
        await cn.OpenAsync();await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        try
        {
            await using var cmd=new SqlCommand("UPDATE dbo.NmParametroAnual SET Uvt=10000 WHERE Anio=2027; EXEC dbo.usp_Nm_Liquidar @UsuarioId,@PeriodoId,@Version,@Solicitud,1;",cn,tx);
            cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,admin.idCliente));cmd.Parameters.Add(P("@PeriodoId",SqlDbType.Int,periodo.Id));cmd.Parameters.Add(P("@Version",SqlDbType.Binary,pActual.Version,8));cmd.Parameters.Add(P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));var id=Convert.ToInt32(await cmd.ExecuteScalarAsync());
            cmd.Parameters.Clear();cmd.CommandText="EXEC dbo.usp_Nm_ConsultarProceso @UsuarioId,N'Detalle',@Id";cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,admin.idCliente));cmd.Parameters.Add(P("@Id",SqlDbType.Int,id));
            await using var rd=await cmd.ExecuteReaderAsync();detalle=new DataSet();do{if(rd.FieldCount==0)continue;var tabla=new DataTable();for(var n=0;n<rd.FieldCount;n++)tabla.Columns.Add(rd.GetName(n),rd.GetFieldType(n));while(await rd.ReadAsync()){var valores=new object[rd.FieldCount];rd.GetValues(valores);tabla.Rows.Add(valores);}detalle.Tables.Add(tabla);}while(await rd.NextResultAsync());
        }
        finally{await tx.RollbackAsync();}
    }
    decimal Linea(string codigo,int persona)=>detalle.Tables[2].Rows.Cast<DataRow>().Where(r=>(string)r["Codigo"]==codigo&&r["Contrato"].ToString()==(tag+persona).ToUpperInvariant()).Sum(r=>(decimal)r["Valor"]);
    Check(Linea("DV01",0)==963873&&Linea("DV03",0)==147127&&Linea("DX02",0)==38554.92m&&Linea("DX03",0)==38554.92m,"El motor integra mínimo, transporte, salud y pensión de la quincena");
    Check(Linea("DX02",1)==173497.14m&&Linea("AP-SALUD",1)==144580.95m&&Linea("AP-ICBF",1)==48193.65m&&Linea("AP-SENA",1)==28916.19m,"Las tarifas de rescate usan el rango mensual y el exceso proporcional de cada base");
    Check(Linea("AP-SALUD",0)==0&&Linea("AP-ICBF",0)==0&&Linea("AP-SENA",0)==0,"La exoneración del empleador se aplica al caso inferior a tres mínimos");
    Check((await cliente.GetAsync("/Nomina/Normativa?empresaId="+empresaId)).StatusCode==HttpStatusCode.OK,"La pantalla de normativa presenta los parámetros y las vigencias");
    var resumen=await Proceso("usp_Nm_ConsultarMes",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2027),P("@Mes",SqlDbType.Int,1));
    Check((bool)resumen.Tables[1].Rows[0]["RequiereLegal"]&&!(bool)resumen.Tables[1].Rows[0]["ConfigLegal"],"El resumen mensual identifica la configuración legal pendiente antes de habilitar el cálculo");
    Check((await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027)).Uvt==parametros.Uvt,"La UVT de prueba y sus resultados se revierten sin alterar los parámetros reales");
    Console.WriteLine("RESULTADO: normativa 2027, límites, vigencias, régimen tributario y cálculo integrado aprobados.");
}
finally
{
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($@"
DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE a FROM dbo.NmAccionLiquidacion a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE e FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE l FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE d FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId={empresaId};DELETE FROM dbo.NmPeriodo WHERE EmpresaId={empresaId};DELETE FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId};
DELETE s FROM dbo.NmSalarioVigencia s JOIN dbo.NmContrato c ON c.Id=s.ContratoId WHERE c.EmpresaId={empresaId};DELETE FROM dbo.NmContrato WHERE EmpresaId={empresaId};DELETE FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId={empresaId};DELETE FROM dbo.NmEmpresa WHERE Id={empresaId};");
    await db.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();if(institucionId>0)await th.Instituciones.Where(i=>i.Id==institucionId).ExecuteDeleteAsync();await app.StopAsync();Console.WriteLine("Escenario ficticio eliminado. Se conservan los parámetros oficiales y los datos reales.");
}
static SqlParameter P(string n,SqlDbType t,object? v,int size=0)=>NominaSp.P(n,t,v,size);
static void Check(bool valor,string texto){if(!valor)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaNominaException){Console.WriteLine("OK: "+texto);return;}throw new Exception("No se rechazó: "+texto);}
