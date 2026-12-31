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
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5217");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;var th=sp.GetRequiredService<SigavSeguridadContext>();var db=sp.GetRequiredService<SigavNominaContext>();var sql=sp.GetRequiredService<NominaSp>();var servicio=sp.GetRequiredService<NominaService>();
var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));sp.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5217")};cliente.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
// Huella de los documentos reales de Nómina en Contabilidad: la prueba no debe cambiarlos.
const string hechosReales="SELECT CONCAT(COUNT(*),'/',CHECKSUM_AGG(CHECKSUM(Id,Estado,DocumentoId,Clave))) FROM SigavContabilidad.dbo.CnHecho WHERE Origen=N'Nomina'";var hechosAntes="";
var tag="NMOP"+Guid.NewGuid().ToString("N")[..8];var nit="99"+Random.Shared.Next(1000000,9999999);int empresaId=0,institucionId=0;var empleados=new List<int>();var contratos=new List<int>();var catalogos=new List<int>();var minimo=1927746m;
async Task<DataSet> Proceso(string nombre,params SqlParameter[] p)=>await sql.Ejecutar(nombre,p);
async Task<T> Uno<T>(string consulta){await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();await using var q=new SqlCommand(consulta,cn);return (T)Convert.ChangeType((await q.ExecuteScalarAsync())!,typeof(T));}
async Task<string> Token(string ruta){var html=await cliente.GetStringAsync(ruta);return WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);}
// Envía el formulario y devuelve la página siguiente, para comprobar el mensaje que ve el usuario.
async Task<string> Enviar(string origen,string destino,Dictionary<string,string> datos)
{
    datos["__RequestVerificationToken"]=await Token(origen);var r=await cliente.PostAsync(destino,new FormUrlEncodedContent(datos));
    if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception($"{destino} respondió {(int)r.StatusCode}: {(await r.Content.ReadAsStringAsync())[..Math.Min(400,(int)(r.Content.Headers.ContentLength??400))]}");
    var pedido=new HttpRequestMessage(HttpMethod.Get,r.Headers.Location);var s=await cliente.SendAsync(pedido);s.EnsureSuccessStatusCode();return WebUtility.HtmlDecode(await s.Content.ReadAsStringAsync());
}
async Task<string> Version(string tabla,int id,string clave="Id")=>Convert.ToBase64String((byte[])(await db.Database.SqlQueryRaw<byte[]>($"SELECT CONVERT(varbinary(8),Version) Value FROM dbo.{tabla} WHERE {clave}={id}").ToListAsync()).Single());
async Task<decimal> Saldo(int contrato,string tipo)=>await Uno<decimal>($"SELECT ISNULL(SUM(Valor),0) FROM dbo.NmMovimientoSaldo WHERE ContratoId={contrato} AND Tipo=N'{tipo}'");
async Task Liquidacion(int id,string accion)=>await Proceso("usp_Nm_AccionLiquidacion",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmLiquidacion",id)),8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Motivo",SqlDbType.NVarChar,"Autorización ficticia",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));
async Task<int> Periodo(int mes)
{
    var fin=new DateOnly(2027,mes,1).AddMonths(1).AddDays(-1);var p=new NmPeriodo{EmpresaId=empresaId,Codigo=tag+mes,Nombre="Mes "+mes,Inicio=new(2027,mes,1),Fin=fin,Pago=fin,Periodicidad="Mensual"};await servicio.Guardar(p,false);await servicio.CambiarPeriodo(p.Id,p.Version,"abrir");return p.Id;
}
async Task Preparar(int periodo)
{
    var d=await Proceso("usp_Nm_PropuestaPeriodo",P("@PeriodoId",SqlDbType.Int,periodo));var c=d.Tables[0].Rows[0];
    await Proceso("usp_Nm_PropuestaPeriodo",P("@PeriodoId",SqlDbType.Int,periodo),P("@Aplicar",SqlDbType.Bit,true),P("@Version",SqlDbType.Binary,c["Version"],8),P("@Huella",SqlDbType.VarChar,c["Huella"],64),P("@Fuente",SqlDbType.NVarChar,"Revisión ficticia",1000));
    await servicio.CambiarPeriodo(periodo,Convert.FromBase64String(await Version("NmPeriodo",periodo)),"bloquear");
}
async Task<int> Calcular(int periodo)=>(int)(await Proceso("usp_Nm_Liquidar",P("@PeriodoId",SqlDbType.Int,periodo),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmPeriodo",periodo)),8),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()))).Tables[0].Rows[0]["Id"];
async Task<int> Prestacion(string tipo,DateTime hasta,int? contrato=null,string? causa=null,decimal? vacaciones=null)=>(int)(await Proceso("usp_Nm_CalcularPrestaciones",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Tipo",SqlDbType.NVarChar,tipo,20),P("@Hasta",SqlDbType.Date,hasta),P("@ContratoId",SqlDbType.Int,contrato),P("@Causa",SqlDbType.NVarChar,causa,30),P("@DiasVacaciones",SqlDbType.Decimal,vacaciones),P("@Soporte",SqlDbType.NVarChar,"Soporte ficticio",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()))).Tables[0].Rows[0]["Id"];
async Task AccionPrestacion(int id,string accion)=>await Proceso("usp_Nm_AccionPrestacion",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmPrestacion",id)),8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Motivo",SqlDbType.NVarChar,"Autorización ficticia",1000));
async Task<int> Pagar(string origen,int id,string forma)=>(int)(await Proceso("usp_Nm_PrepararPago",P("@Origen",SqlDbType.NVarChar,origen,20),P("@OrigenId",SqlDbType.Int,id),P("@Forma",SqlDbType.NVarChar,forma,20),P("@Fecha",SqlDbType.Date,DateTime.Today),P("@CuentaBanco",SqlDbType.NVarChar,"1101040601",30),P("@Soporte",SqlDbType.NVarChar,"Autorización ficticia",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()))).Tables[0].Rows[0]["Id"];
async Task AccionPago(int id,string accion)=>await Proceso("usp_Nm_AccionPago",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmPago",id)),8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Fecha",SqlDbType.Date,DateTime.Today),P("@Referencia",SqlDbType.NVarChar,"REF-"+tag,60),P("@Motivo",SqlDbType.NVarChar,"Soporte ficticio",1000));
try
{
    hechosAntes=await Uno<string>(hechosReales);var institucion=new Sigav.Models.Navegacion.Institucion{Nit=nit,Nombre="Clínica operación "+tag,Sigla=tag};th.Instituciones.Add(institucion);await th.SaveChangesAsync();institucionId=institucion.Id;
    await Proceso("usp_Nm_VincularOrganizacion");empresaId=await db.Empresas.Where(e=>e.InstitucionId==institucion.Id).Select(e=>e.Id).SingleAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.NmPerfilLegalEmpresa(EmpresaId,Regimen,Exonerado1141,Soporte) VALUES({empresaId},N'Privado',1,N'Prueba')");
    var cargo=new NmCatalogo{Tipo="cargos",Codigo=tag,Nombre="Cargo "+tag};await servicio.Guardar(cargo,false);catalogos.Add(cargo.Id);
    async Task<NmCatalogo> Real(string tipo,string? codigo=null)=>await db.Catalogos.AsNoTracking().Where(c=>c.Tipo==tipo&&c.Activo&&(codigo==null?c.Nit!=null&&c.Nit!="":c.Codigo==codigo)).OrderBy(c=>c.Id).FirstAsync();
    var eps=await Real("eps");var pension=await Real("pensiones");var arl=await Real("arl");var caja=await Real("cajas");var fondo=await Real("cesantias");var uci=await Real("centros-costo","02");var admisiones=await Real("centros-costo","1106");var banco=await db.Catalogos.AsNoTracking().FirstAsync(c=>c.Tipo=="bancos"&&c.Activo);var indefinido=await Real("tipos-contrato","IND");
    var salarios=new[]{2*minimo,3000000m,4*minimo};
    for(var i=0;i<3;i++)
    {
        var e=new NmEmpleado{Identificacion=nit+i,Nombres="Persona ficticia "+i,Apellidos=tag};await servicio.Guardar(e,false);empleados.Add(e.Id);
        var c=new NmContrato{EmpleadoId=e.Id,EmpresaId=empresaId,Numero=tag+i,TipoContratoId=indefinido.Id,CargoId=cargo.Id,CentroCostoId=(i==0?uci:admisiones).Id,Inicio=new(2027,1,1),Salario=salarios[i],HorasMes=210,Periodicidad="Mensual",EpsId=eps.Id,PensionId=pension.Id,ArlId=arl.Id,CajaId=caja.Id,CesantiasId=fondo.Id,BancoId=i==2?null:banco.Id,TipoCuenta=i==2?null:"Ahorros",Cuenta=i==2?null:"000"+i};await servicio.Guardar(c,false);contratos.Add(c.Id);
        await Proceso("usp_Nm_GuardarCondicion",P("@ContratoId",SqlDbType.Int,c.Id),P("@CotizaPension",SqlDbType.Bit,true),P("@RiesgoArl",SqlDbType.Int,i==0?3:1),P("@AltoRiesgo",SqlDbType.Bit,false),P("@Fuente",SqlDbType.NVarChar,"Soporte ficticio",1000));
    }
    await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));await Proceso("usp_Nm_CompletarReglas2027",P("@EmpresaId",SqlDbType.Int,empresaId));

    Console.WriteLine("-- Habilitación y cuentas");
    var enero=await Periodo(1);
    var html=await Enviar("/Nomina/Contabilidad/Revision?empresaId="+empresaId,"/Nomina/Contabilidad/Sugeridas",new(){{"empresaId",empresaId.ToString()},{"soporte","Contador ficticio"}});
    var mapas=await Uno<int>($"SELECT COUNT(*) FROM dbo.NmMapaContable WHERE EmpresaId={empresaId}");Check(mapas>=45,"Las cuentas sugeridas se cargan desde la pantalla ("+mapas+" conceptos)");
    Check((int)(await Proceso("usp_Nm_CargarCuentasSugeridas",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Soporte",SqlDbType.NVarChar,"Repetición",1000))).Tables[0].Rows[0]["Conceptos"]==0,"Repetir la carga de cuentas no cambia las existentes");
    var mapaSalario=await Uno<int>($"SELECT m.Id FROM dbo.NmMapaContable m JOIN dbo.NmConcepto c ON c.Id=m.ConceptoId WHERE m.EmpresaId={empresaId} AND c.Codigo=N'DV01'");
    await Enviar("/Nomina/Contabilidad/Revision","/Nomina/Contabilidad/Centro",new(){{"mapaId",mapaSalario.ToString()},{"centroCostoId",uci.Id.ToString()},{"cuentaDebito","6101030698"+"01"},{"motivo","Revisión ficticia"}});
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmMapaContableCentro WHERE MapaId={mapaSalario} AND CentroCostoId={uci.Id}")==1,"La cuenta por centro se reemplaza sin duplicarse");

    Console.WriteLine("-- Cuotas del periodo");
    var descuento=await db.Conceptos.AsNoTracking().SingleAsync(c=>c.Codigo=="DX61");
    await Proceso("usp_Nm_RegistrarObligacion",P("@ContratoId",SqlDbType.Int,contratos[1]),P("@ConceptoId",SqlDbType.Int,descuento.Id),P("@Tipo",SqlDbType.NVarChar,await Uno<string>("SELECT TOP(1) v FROM(VALUES(N'Prestamo'))t(v)"),20),P("@Tercero",SqlDbType.NVarChar,"Empresa",150),P("@Referencia",SqlDbType.NVarChar,tag,100),P("@Capital",SqlDbType.Decimal,100000m),P("@Cuota",SqlDbType.Decimal,100000m),P("@Desde",SqlDbType.Date,new DateTime(2027,1,1)),P("@Soporte",SqlDbType.NVarChar,"Autorización ficticia",1000));
    html=await Enviar("/Nomina/Obligaciones","/Nomina/Obligaciones/ProgramarPeriodo",new(){{"periodoId",enero.ToString()}});
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmCuotaPeriodo WHERE PeriodoId={enero}")==1,"Las cuotas del periodo se programan en una sola acción");
    Check((int)(await Proceso("usp_Nm_ProgramarCuotasPeriodo",P("@PeriodoId",SqlDbType.Int,enero))).Tables[0].Rows[0]["Programadas"]==0,"Volver a programar no duplica cuotas");
    // Retención con base y tasa, e incapacidad por cobrar con auxiliar: cuentas con exigencias propias en Contabilidad.
    await servicio.Guardar(new NmNovedad{PeriodoId=enero,ContratoId=contratos[2],ConceptoId=(await db.Conceptos.AsNoTracking().SingleAsync(c=>c.Codigo=="DX01")).Id,Fecha=new(2027,1,30),Cantidad=1,Valor=300000m,Referencia=tag},false);
    await Proceso("usp_Nm_RegistrarAusencia",P("@ContratoId",SqlDbType.Int,contratos[1]),P("@Tipo",SqlDbType.NVarChar,"IncapacidadGeneral",30),P("@Inicio",SqlDbType.Date,new DateTime(2027,1,5)),P("@Fin",SqlDbType.Date,new DateTime(2027,1,9)),P("@DiasPrevios",SqlDbType.Int,0),P("@Soporte",SqlDbType.NVarChar,"INC-1",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));
    await Preparar(enero);

    var ensayo=await Calcular(enero);await Liquidacion(ensayo,"Revisar");
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId}")==0&&await Uno<string>($"SELECT Estado FROM dbo.NmCuotaPeriodo WHERE PeriodoId={enero}")=="Reservada","Antes de aprobar no se mueven saldos ni cuotas");
    await Rechaza(()=>Pagar("Liquidacion",ensayo,"Todos"),"Sin aprobar no se paga");await Liquidacion(ensayo,"Reversar");

    Console.WriteLine("-- Liquidación oficial, saldos y asiento");
    html=await cliente.GetStringAsync($"/Nomina/Liquidaciones?empresaId={empresaId}&mes=2027-01");
    // El ensayo reversado deja el periodo disponible para el cálculo oficial.
    await Enviar("/Nomina/Liquidaciones","/Nomina/Liquidaciones/Calcular",new(){{"periodoId",enero.ToString()},{"version",await Version("NmPeriodo",enero)},{"solicitud",Guid.NewGuid().ToString()}});
    var oficial=await Uno<int>($"SELECT ISNULL(MAX(Id),0) FROM dbo.NmLiquidacion WHERE PeriodoId={enero} AND EsPrueba=0");Check(oficial>0,"El cálculo oficial se ejecuta desde la pantalla");Check(html.Contains("Calcular liquidación")&&!html.Contains("prueba"),"Liquidaciones calcula sin modalidades");
    await Liquidacion(oficial,"Revisar");await Liquidacion(oficial,"Aprobar");
    async Task<decimal> Linea(int liquidacion,int contrato,string codigo)=>await Uno<decimal>($"SELECT ISNULL(SUM(d.Valor),0) FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId={liquidacion} AND e.ContratoId={contrato} AND d.Codigo=N'{codigo}'");
    foreach(var c in contratos)Check(await Saldo(c,"Prima")==await Linea(oficial,c,"PR-PRIMA")&&await Saldo(c,"Cesantias")==await Linea(oficial,c,"PR-CESANTIAS")&&await Saldo(c,"InteresesCesantias")==await Linea(oficial,c,"PR-INTCES")&&await Saldo(c,"VacacionesDias")==1.25m,"Aprobar causa prima, cesantías, intereses y 1,25 días de vacaciones");
    Check(await Linea(oficial,contratos[1],"DX61")==100000m&&await Uno<string>($"SELECT Estado FROM dbo.NmCuotaPeriodo WHERE PeriodoId={enero}")=="Aplicada"&&await Uno<int>($"SELECT CONVERT(int,Activa) FROM dbo.NmObligacion WHERE ContratoId={contratos[1]}")==0,"La cuota descontada se abona y cancela la obligación");
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.ThPrestamo p JOIN dbo.NmObligacion o ON o.PrestamoId=p.Id JOIN dbo.ThAbonoPrestamo a ON a.PrestamoId=p.Id AND a.DeNomina=1 AND a.Anulado=0 AND a.Valor=100000 WHERE o.ContratoId={contratos[1]} AND p.Estado=N'Aprobada'")==1,"El préstamo registrado en Nómina y su descuento aparecen en Talento Humano");
    await Proceso("usp_Nm_GenerarAsiento",P("@LiquidacionId",SqlDbType.Int,oficial),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmLiquidacion",oficial)),8));var asiento=await Uno<int>($"SELECT Id FROM dbo.NmAsientoInterno WHERE LiquidacionId={oficial}");
    Check(await Uno<int>($"SELECT COUNT(*) FROM(SELECT Comprobante FROM dbo.NmAsientoLinea WHERE AsientoId={asiento} GROUP BY Comprobante HAVING SUM(Debito)=SUM(Credito) AND SUM(Debito)>0)x")==3,"Nómina, provisiones y aportes quedan en tres comprobantes balanceados");
    Check(await Uno<decimal>($"SELECT SUM(Debito) FROM dbo.NmAsientoLinea WHERE AsientoId={asiento} AND Cuenta=N'610103069801'")==salarios[0],"El salario de UCI usa la cuenta de costo de su centro");
    Check(await Uno<decimal>($"SELECT SUM(Credito) FROM dbo.NmAsientoLinea WHERE AsientoId={asiento} AND Cuenta=N'2301210601' AND Identificacion=dbo.fn_Nm_NitBase(N'{eps.Nit}')")==await Uno<decimal>($"SELECT SUM(d.Valor) FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId={oficial} AND d.Codigo IN(N'DX02',N'AP-SALUD')"),"La salud por pagar queda a nombre de la EPS");
    Check(await Uno<decimal>($"SELECT SUM(Credito) FROM dbo.NmAsientoLinea WHERE AsientoId={asiento} AND Cuenta=N'2301010601'")==await Uno<decimal>($"SELECT Neto FROM dbo.NmLiquidacion WHERE Id={oficial}"),"El neto por pagar coincide con la liquidación");

    Console.WriteLine("-- Pagos");
    var conCuenta=await Pagar("Liquidacion",oficial,"ConCuenta");Check(await Uno<int>($"SELECT Personas FROM dbo.NmPago WHERE Id={conCuenta}")==2,"El pago con cuenta reúne solo a quienes tienen banco");
    await Rechaza(()=>Pagar("Liquidacion",oficial,"ConCuenta"),"No se prepara dos veces el pago de las mismas personas");await Rechaza(()=>Liquidacion(oficial,"Reversar"),"No se reversa una nómina con pagos vigentes");
    html=await Enviar("/Nomina/Pagos/Detalle/"+conCuenta,"/Nomina/Pagos/Accion",new(){{"id",conCuenta.ToString()},{"version",await Version("NmPago",conCuenta)},{"operacion","Pagar"},{"fecha",DateTime.Today.ToString("yyyy-MM-dd")},{"referencia","REF-1"},{"motivo","Soporte ficticio"}});
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmPago g WHERE g.Id={conCuenta} AND g.Estado=N'Pagado' AND g.Total=(SELECT SUM(Debito) FROM dbo.NmDocumentoAsiento WHERE Origen=N'Pago' AND OrigenId=g.Id) AND g.Total=(SELECT SUM(Credito) FROM dbo.NmDocumentoAsiento WHERE Origen=N'Pago' AND OrigenId=g.Id)")==1,"Confirmar el pago desde la pantalla prepara su egreso balanceado");
    await Rechaza(()=>AccionPago(conCuenta,"Pagar"),"Un pago confirmado no se confirma otra vez");
    var sinCuenta=await Pagar("Liquidacion",oficial,"SinCuenta");await Rechaza(()=>Pagar("Liquidacion",oficial,"Todos"),"Cubiertos todos, no quedan pagos por preparar");await AccionPago(sinCuenta,"Anular");
    await Proceso("usp_Nm_EliminarRegistro",P("@Entidad",SqlDbType.NVarChar,"NmPago",80),P("@Id",SqlDbType.Int,sinCuenta),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmPago",sinCuenta)),8));Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmPago WHERE Id={sinCuenta}")==0,"Una relación sin efectos se puede eliminar");
    await Rechaza(async()=>await Proceso("usp_Nm_EliminarRegistro",P("@Entidad",SqlDbType.NVarChar,"NmPago",80),P("@Id",SqlDbType.Int,conCuenta),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmPago",conCuenta)),8)),"Un pago confirmado no se elimina");
    Check((await cliente.GetStringAsync("/Nomina/Pagos/Exportar/"+conCuenta)).Split('\n',StringSplitOptions.RemoveEmptyEntries).Length==3,"La relación para el banco se exporta con sus dos personas");

    Console.WriteLine("-- Prestaciones");
    var prima=await Prestacion("Prima",new(2027,1,31));var auxilio=await Uno<decimal>("SELECT AuxilioTransporte FROM dbo.NmParametroAnual WHERE Anio=2027");
    Check(await Uno<decimal>($"SELECT Neto FROM dbo.NmPrestacionEmpleado WHERE PrestacionId={prima} AND ContratoId={contratos[0]}")==Math.Round((salarios[0]+auxilio)*30/360,0),"La prima usa salario, transporte y treinta días");
    Check(await Uno<decimal>($"SELECT Neto FROM dbo.NmPrestacionEmpleado WHERE PrestacionId={prima} AND ContratoId={contratos[2]}")==Math.Round(salarios[2]*30/360,0),"Sobre dos mínimos no se suma transporte");
    await Rechaza(()=>Prestacion("Prima",new(2027,1,31)),"El mismo lapso no se liquida dos veces");
    var filaPrima=await Uno<int>($"SELECT Id FROM dbo.NmPrestacionEmpleado WHERE PrestacionId={prima} AND ContratoId={contratos[1]}");
    await Enviar("/Nomina/Prestaciones/Detalle/"+prima,"/Nomina/Prestaciones/Ajustar",new(){{"empleadoId",filaPrima.ToString()},{"version",await Version("NmPrestacion",prima)},{"baseRevisada","3600000"},{"conceptoId",descuento.Id.ToString()},{"valor","50000"},{"motivo","Autorización ficticia"}});
    Check(await Uno<decimal>($"SELECT Neto FROM dbo.NmPrestacionEmpleado WHERE Id={filaPrima}")==250000m,"La base revisada y el descuento autorizado se aplican desde la pantalla");
    await AccionPrestacion(prima,"Aprobar");Check(await Saldo(contratos[0],"Prima")==0&&await Uno<decimal>($"SELECT SUM(Debito)-SUM(Credito) FROM dbo.NmDocumentoAsiento WHERE Origen=N'Prestacion' AND OrigenId={prima}")==0,"Aprobar la prima cancela lo provisionado con asiento balanceado");
    var cesantias=await Prestacion("Cesantias",new(2027,1,31));await AccionPrestacion(cesantias,"Aprobar");Check(await Uno<decimal>($"SELECT SUM(Credito) FROM dbo.NmDocumentoAsiento WHERE Origen=N'Prestacion' AND OrigenId={cesantias} AND Cuenta=N'2301020601' AND Identificacion=dbo.fn_Nm_NitBase(N'{fondo.Nit}')")==await Uno<decimal>($"SELECT Neto FROM dbo.NmPrestacion WHERE Id={cesantias}"),"Las cesantías quedan por consignar a nombre del fondo");
    var pagoFondo=await Pagar("Prestacion",cesantias,"Todos");await AccionPago(pagoFondo,"Pagar");await Rechaza(()=>AccionPrestacion(cesantias,"Anular"),"No se anulan cesantías ya consignadas");await AccionPago(pagoFondo,"Anular");await AccionPrestacion(cesantias,"Anular");
    Check(await Saldo(contratos[0],"Cesantias")==await Linea(oficial,contratos[0],"PR-CESANTIAS"),"Anular las cesantías restituye el saldo provisionado");

    Console.WriteLine("-- Retiro y nómina final");
    var retiro=await Prestacion("Retiro",new(2027,2,15),contratos[0],"Voluntario");
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId={retiro} AND l.Orden=1 AND l.Dias=15")==1,"El retiro liquida solo la prima posterior a la ya reconocida");
    async Task<bool> Cerrado(int id)=>await Uno<int>($"SELECT COUNT(*) FROM dbo.NmContrato WHERE Id={contratos[0]} AND Fin='20270215' AND Activo=0 AND RetiroId={id}")==1;async Task<bool> Abierto()=>await Uno<int>($"SELECT COUNT(*) FROM dbo.NmContrato WHERE Id={contratos[0]} AND Fin IS NULL AND Activo=1 AND RetiroId IS NULL")==1;
    Check(await Cerrado(retiro),"Liquidar el contrato lo desactiva de inmediato en la fecha de retiro");
    var lista=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Contratos?q="+tag+"0"));Check(lista.Contains("Revertir liquidación")&&!lista.Contains("Liquidar contrato"),"El listado ofrece revertir la liquidación del contrato");
    Check(WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Contratos/Liquidar/"+contratos[0])).Contains("name=\"retiroId\"")&&WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Contratos/Resumen/"+contratos[0])).Contains("Revertir liquidación"),"La ventana y el resumen permiten revertirla");
    var revertida=await Enviar("/Nomina/Contratos","/Nomina/Contratos/RevertirLiquidacion",new(){{"retiroId",retiro.ToString()},{"version",await Version("NmPrestacion",retiro)},{"motivo","Registro equivocado"},{"volver","/Nomina/Contratos?q="+tag+"0"}});
    Check(revertida.Contains("Liquidación revertida")&&revertida.Contains("Liquidar contrato")&&await Abierto(),"Revertir desde Contratos lo deja activo y sin fecha final");
    var saldosAntes=await Saldo(contratos[0],"Cesantias");retiro=await Prestacion("Retiro",new(2027,2,15),contratos[0],"Voluntario");await AccionPrestacion(retiro,"Aprobar");var pagoRetiro=await Pagar("Prestacion",retiro,"Todos");await AccionPrestacion(retiro,"Anular");
    Check(await Abierto()&&await Saldo(contratos[0],"Cesantias")==saldosAntes&&await Uno<string>($"SELECT Estado FROM dbo.NmPago WHERE Id={pagoRetiro}")=="Anulado","Revertir una liquidación aprobada devuelve saldos y anula el pago preparado");
    retiro=await Prestacion("Retiro",new(2027,2,15),contratos[0],"Voluntario");await AccionPrestacion(retiro,"Aprobar");pagoRetiro=await Pagar("Prestacion",retiro,"Todos");await AccionPago(pagoRetiro,"Pagar");await Rechaza(()=>AccionPrestacion(retiro,"Anular"),"Una liquidación pagada no se revierte");await AccionPago(pagoRetiro,"Anular");
    Check(await Cerrado(retiro),"El retiro aprobado mantiene el contrato inactivo");
    var febrero=await Periodo(2);await Preparar(febrero);var final=await Calcular(febrero);await Liquidacion(final,"Revisar");await Liquidacion(final,"Aprobar");
    Check(await Linea(final,contratos[0],"DV01")==salarios[0]/2&&await Linea(final,contratos[0],"PR-PRIMA")==0&&await Linea(final,contratos[1],"PR-PRIMA")>0,"La nómina final paga quince días y no provisiona de nuevo lo liquidado");
    foreach(var s in new[]{"Prima","Cesantias","InteresesCesantias","VacacionesDias"})Check(await Saldo(contratos[0],s)==0,"El contrato retirado queda sin saldo: "+s);
    Check(await Uno<int>($"SELECT CONVERT(int,Activo) FROM dbo.NmContrato WHERE Id={contratos[0]}")==0,"El contrato sigue inactivo después de la nómina final");await Rechaza(()=>AccionPrestacion(retiro,"Anular"),"El retiro no se anula mientras la nómina final dependa de él");
    await Proceso("usp_Nm_GenerarAsiento",P("@LiquidacionId",SqlDbType.Int,final),P("@Version",SqlDbType.Binary,Convert.FromBase64String(await Version("NmLiquidacion",final)),8));

    Console.WriteLine("-- Aportes, comparativos y pantallas");
    var aportes=await Proceso("usp_Nm_ConsultarAportes",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2027),P("@Mes",SqlDbType.Int,2));
    var esperado=await Uno<decimal>($"SELECT SUM(d.Valor) FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId={final} AND d.Codigo IN(N'DX02',N'DX03',N'DX05',N'AP-SALUD',N'AP-PENSION',N'AP-ARL',N'AP-CAJA',N'AP-ICBF',N'AP-SENA')");
    Check((decimal)aportes.Tables[1].Rows[0]["Total"]==esperado&&aportes.Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Total"])==esperado&&aportes.Tables[3].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Total"])==esperado,"Los aportes coinciden por entidad, por persona y con la liquidación");
    var retirado=aportes.Tables[3].Rows.Cast<DataRow>().Single(r=>string.Equals((string)r["Contrato"],tag+"0",StringComparison.OrdinalIgnoreCase));Check(retirado["Novedades"].ToString()!.Contains("RET")&&Convert.ToInt32(retirado["Dias"])==15,"El retiro aparece con su novedad y sus quince días");
    var comparativo=await Proceso("usp_Nm_ConsultarComparativo",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2027),P("@Mes",SqlDbType.Int,2));
    Check(comparativo.Tables[3].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Neto"])==await Uno<decimal>($"SELECT SUM(Neto) FROM dbo.NmLiquidacion WHERE Id IN({oficial},{final})")&&comparativo.Tables[2].Rows.Cast<DataRow>().Any(r=>r["Alerta"].ToString()!.Contains("20 %")),"El acumulado suma los meses y alerta cambios importantes");
    Check(await Uno<int>($"SELECT COUNT(*) FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId IN({oficial},{final}) AND(d.Valor<>ROUND(d.Valor,0) OR e.IBC<>ROUND(e.IBC,0) OR e.BasePrestaciones<>ROUND(e.BasePrestaciones,0))")==0&&await Uno<int>($"SELECT COUNT(*) FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId} AND m.Tipo<>N'VacacionesDias' AND m.Valor<>ROUND(m.Valor,0)")==0,"La nómina, sus bases y sus saldos no tienen centavos");
    // Comprobantes impresos: solo lo del colaborador, valor en letras, forma de pago y aviso si falta aprobar.
    var carpetaHojas=Environment.GetEnvironmentVariable("SIGAV_HOJAS");
    async Task<string> Hoja(string ruta,string nombre){var texto=await cliente.GetStringAsync(ruta);if(carpetaHojas!=null)await File.WriteAllTextAsync(Path.Combine(carpetaHojas,nombre+".html"),texto);return WebUtility.HtmlDecode(texto);}
    int Hojas(string texto)=>Regex.Matches(texto,"class=\"cp-hoja\"").Count;
    var hoja=await Hoja("/Nomina/Comprobantes/Detalle?liquidacionId="+oficial,"nomina");
    Check(Hojas(hoja)==contratos.Count&&hoja.Contains("Pagado el")&&hoja.Contains("REF-1")&&hoja.Contains("Neto a pagar"),"El comprobante muestra una hoja por contrato y su estado de pago");
    Check(!Regex.IsMatch(hoja,"Provisión|a cargo del empleador")&&!hoja.Contains("SIN APROBAR")&&hoja.Contains("M/CTE"),"La hoja del colaborador no incluye costos de la empresa y escribe el neto en letras");
    var hojaRetiro=await Hoja("/Nomina/Prestaciones/Comprobante/"+retiro,"retiro");Check(Hojas(hojaRetiro)==1&&hojaRetiro.Contains("Liquidación definitiva del contrato")&&hojaRetiro.Contains("Renuncia o mutuo acuerdo")&&hojaRetiro.Contains("Retiro el 15/02/2027"),"La liquidación del contrato tiene su comprobante con fecha y causa");
    Check(Hojas(await Hoja("/Nomina/Prestaciones/Comprobante/"+prima,"prima"))>1&&(await Hoja("/Nomina/Prestaciones/Comprobante/"+cesantias,"cesantias")).Contains("ANULADO"),"Prima y cesantías comparten el formato y lo anulado queda marcado");
    hoja=await Hoja("/Nomina/Pagos/Detalle/"+conCuenta,"pago");Check(hoja.Contains("Relación de pago")&&hoja.Contains("Son:")&&hoja.Contains("Tesorería"),"La relación de pago se imprime con membrete, total en letras y firmas");
    Check((await cliente.GetAsync("/Nomina/Prestaciones/Comprobante/2147483647")).StatusCode==HttpStatusCode.NotFound,"Un comprobante inexistente no se muestra");
    foreach(var (valor,letras) in new[]{(1m,"Un peso M/CTE"),(100m,"Cien pesos M/CTE"),(1000m,"Mil pesos M/CTE"),(21031.05m,"Veintiún mil treinta y un pesos con 05/100 M/CTE"),(1000000m,"Un millón de pesos M/CTE"),(2516101m,"Dos millones quinientos dieciséis mil ciento un pesos M/CTE"),(0m,"Cero pesos M/CTE")})
        Check(Sigav.Areas.Nomina.Models.ComprobantePago.EnLetras(valor)==letras,"En letras: "+letras);

    var resultado=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Liquidaciones/Detalle/"+oficial));Check(resultado.Contains("Contabilización de nómina")&&resultado.Contains("Contabilización de provisiones")&&resultado.Contains("Contabilización de parafiscales")&&!resultado.Contains("name=\"parte\""),"Cada pestaña muestra su contabilización y no ofrece el botón si el NIT es de otra empresa");
    await cliente.PostAsync("/Nomina/Liquidaciones/Contabilizar",new FormUrlEncodedContent(new Dictionary<string,string>{["parte"]="Liquidacion",["empresaId"]=empresaId.ToString(),["anio"]="2027",["mes"]="1",["liquidacionId"]=oficial.ToString(),["__RequestVerificationToken"]=await Token("/Nomina/Liquidaciones")}));
    Check(WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Liquidaciones/Detalle/"+oficial)).Contains("NIT de otra empresa")&&await Uno<int>("SELECT COUNT(*) FROM SigavContabilidad.dbo.CnHecho WHERE Origen=N'Nomina' AND Clave=N'"+asiento+"'")==0,"No se contabiliza en el libro de otra empresa");
    await cliente.PostAsync("/Nomina/Liquidaciones/RevertirContabilizacion",new FormUrlEncodedContent(new Dictionary<string,string>{["parte"]="Liquidacion",["empresaId"]=empresaId.ToString(),["anio"]="2027",["mes"]="1",["liquidacionId"]=oficial.ToString(),["motivo"]="Corrección",["__RequestVerificationToken"]=await Token("/Nomina/Liquidaciones/Detalle/"+oficial)}));
    Check(WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Liquidaciones/Detalle/"+oficial)).Contains("No hay comprobantes en Contabilidad para revertir"),"Sin comprobantes no hay nada que revertir");
    var conjunto=await Hoja("/Nomina/Liquidaciones/ReporteContable?liquidacionId="+oficial,"reporte-contable");Check(conjunto.Contains("Total nómina")&&conjunto.Contains("Total provisiones")&&conjunto.Contains("Total parafiscales")&&conjunto.Contains("Total conjunto"),"El reporte contable reúne nómina, provisiones y parafiscales");
    Check((await cliente.GetStringAsync("/Nomina/Liquidaciones/ExportarReporteContable?liquidacionId="+oficial)).Contains("Parafiscales"),"El reporte contable se exporta");Check((await cliente.GetAsync("/Nomina/Liquidaciones/ReporteContable?liquidacionId=2147483647")).StatusCode==HttpStatusCode.NotFound,"Un reporte inexistente no se muestra");
    foreach(var ruta in new[]{"/Nomina/Prestaciones","/Nomina/Prestaciones/Registrar","/Nomina/Prestaciones/Detalle/"+retiro,"/Nomina/Prestaciones/Detalle/"+prima,"/Nomina/Prestaciones/Exportar/"+prima,"/Nomina/Pagos","/Nomina/Pagos/Detalle/"+conCuenta,$"/Nomina/Aportes?empresaId={empresaId}&mes=2027-02",$"/Nomina/Aportes/Exportar?empresaId={empresaId}&mes=2027-02&tabla=3",$"/Nomina/Comparativos?empresaId={empresaId}&mes=2027-02",$"/Nomina/Comparativos/Exportar?empresaId={empresaId}&mes=2027-02&tabla=1","/Nomina/Contabilidad","/Nomina/Contabilidad/Revision?empresaId="+empresaId,"/Nomina/Contabilidad/Detalle/"+asiento,"/Nomina/Liquidaciones/Detalle/"+oficial,"/Nomina/Obligaciones","/Nomina/Normativa?empresaId="+empresaId,"/Nomina"})Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.OK,"Pantalla disponible: "+ruta.Split('?')[0]);
    Check((await cliente.GetAsync("/Nomina/Aportes?mes=2027-99")).StatusCode==HttpStatusCode.BadRequest,"Un mes inválido se rechaza");
    using(var anonimo=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=cliente.BaseAddress})foreach(var m in new[]{"Prestaciones","Pagos","Aportes","Comparativos"})Check((await anonimo.GetAsync("/Nomina/"+m)).StatusCode==HttpStatusCode.Redirect,m+" exige autenticación");
    if(args.Contains("--servir"))
    {
        var carpeta=Path.Combine(root,"artifacts","operacion-ui");Directory.CreateDirectory(carpeta);var detener=Path.Combine(carpeta,"detener");
        await File.WriteAllTextAsync(Path.Combine(carpeta,"sesion.json"),System.Text.Json.JsonSerializer.Serialize(new{Cookie=cliente.DefaultRequestHeaders.GetValues("Cookie").First(),EmpresaId=empresaId,Prima=prima,Retiro=retiro,Pago=conCuenta,Oficial=oficial,Asiento=asiento}));
        for(var n=0;n<600&&!File.Exists(detener);n++)await Task.Delay(250);
        File.Delete(detener);File.Delete(Path.Combine(carpeta,"sesion.json"));
    }

    Console.WriteLine("-- Contabilidad (transacción que siempre se revierte)");
    await using(var cn=new SqlConnection(db.Database.GetConnectionString()))
    {
        await cn.OpenAsync();await cn.ChangeDatabaseAsync("SigavContabilidad");await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        try
        {
            var previo=await Uno<int>("SELECT ISNULL(MAX(Id),0) FROM SigavContabilidad.dbo.CnHecho");
            // {H} limita las consultas a los documentos que recibe esta prueba.
            async Task<T> C<T>(string t){t=t.Replace("{H}"," AND Id>"+previo).Replace("{h}"," AND h.Id>"+previo);t="IF @@TRANCOUNT=0 THROW 51000,N'La transacción de la prueba terminó antes de tiempo.',1;"+t;await using var q=new SqlCommand(t,cn,tx){CommandTimeout=120};return (T)Convert.ChangeType((await q.ExecuteScalarAsync())??0,typeof(T));}
            var u=admin.idCliente;async Task Traer()=>await C<int>($"EXEC dbo.usp_Cn_TraerHechos {u},N'Nomina'");// Solo procesa documentos de esta prueba: con Id 0 también tomaría los reales, y un rechazo deshace la transacción que los protege.
            async Task Procesar(){while(await C<int>("SELECT ISNULL(MIN(Id),0) FROM dbo.CnHecho WHERE Origen=N'Nomina'{H} AND Estado=N'Pendiente'") is var h&&h>0){if(h<=previo)throw new Exception("Documento ajeno a la prueba.");await C<int>($"EXEC dbo.usp_Cn_ProcesarHechos {u},{h}");}}
            await C<int>($"UPDATE dbo.CnParametro SET Valor=N'{nit}' WHERE Clave=N'EmpresaNit';INSERT dbo.CnPeriodo(Id) SELECT v FROM(VALUES(202612),(202701),(202702))x(v) WHERE NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=v);UPDATE dbo.CnPeriodo SET Estado=N'Abierto' WHERE Id IN(202612,202701,202702);SELECT 0");
            await Traer();var hechos=await C<string>("SELECT STRING_AGG(CONCAT(Hecho,'=',N),',') WITHIN GROUP(ORDER BY Hecho) FROM(SELECT Hecho,COUNT(*) N FROM dbo.CnHecho WHERE Origen=N'Nomina'{H} GROUP BY Hecho)x");
            Check(hechos=="Aportes=2,Liquidacion=2,Pago=1,Prestacion=2,Provision=2","Contabilidad recibe cada documento oficial una vez ("+hechos+")");
            async Task<string> EstadoContable(){var ds=new DataSet();await using(var q=new SqlCommand($"EXEC SigavSeguridad.dbo.usp_Nm_EstadoContable @UsuarioId={u},@LiquidacionId={oficial}",cn,tx))using(var a=new SqlDataAdapter(q))a.Fill(ds);
                Check((bool)ds.Tables[0].Rows[0]["EmpresaCoincide"]&&(int)ds.Tables[0].Rows[0]["SinAprobar"]==0,"La liquidación aprobada está lista para contabilizar");Check(ds.Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Debito"]-(decimal)r["Credito"])==0&&ds.Tables[2].Rows.Cast<DataRow>().Select(r=>r["Hecho"]).Distinct().Count()==3,"El reporte conjunto reúne las tres partes balanceadas");
                return string.Join(",",ds.Tables[1].Rows.Cast<DataRow>().Select(r=>$"{r["Hecho"]}={r["Estado"]}"+(r["Documento"] is string?"*":"")));}
            Check(await EstadoContable()=="Liquidacion=Listo,Provision=Listo,Aportes=Listo","Las tres partes esperan su contabilización");
            async Task<DataTable> Contabilizar(string parte){var ds=new DataSet();await using(var q=new SqlCommand($"EXEC SigavSeguridad.dbo.usp_Nm_ContabilizarParte @UsuarioId={u},@Parte=N'{parte}',@LiquidacionId={oficial}",cn,tx))using(var a=new SqlDataAdapter(q))a.Fill(ds);return ds.Tables[ds.Tables.Count-1];}
            var provisiones=await Contabilizar("Provision");Check(provisiones.Rows.Count==1&&(bool)provisiones.Rows[0]["Contabilizado"]&&(string)provisiones.Rows[0]["Documento"]!="","El procedimiento contabiliza solo las provisiones y devuelve su comprobante");
            var primero=(string)provisiones.Rows[0]["Documento"];Check((string)(await Contabilizar("Provision")).Rows[0]["Documento"]==primero,"Repetir la contabilización no duplica el comprobante");
            var parcial=await EstadoContable();Check(parcial=="Liquidacion=Listo,Provision=Contabilizado*,Aportes=Listo","Contabilizar provisiones no afecta nómina ni parafiscales ("+parcial+")");
            async Task Revertir(string parte){var ds=new DataSet();await using(var q=new SqlCommand($"EXEC SigavSeguridad.dbo.usp_Nm_RevertirContabilizacion @UsuarioId={u},@Parte=N'{parte}',@Motivo=N'Corrección',@LiquidacionId={oficial}",cn,tx))using(var a=new SqlDataAdapter(q))a.Fill(ds);}
            var docProvision=await C<int>($"SELECT h.DocumentoId FROM dbo.CnHecho h JOIN dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId WHERE h.Origen=N'Nomina'{{h}} AND h.Hecho=N'Provision' AND d.Codigo=N'{primero}'");await Revertir("Provision");
            Check(await EstadoContable()=="Liquidacion=Listo,Provision=Listo,Aportes=Listo"&&await C<int>($"SELECT COUNT(*) FROM dbo.CnMovimiento WHERE DocumentoId={docProvision}")==0&&await C<int>($"SELECT COUNT(*) FROM dbo.CnDocumento WHERE Id={docProvision}")==0&&await C<int>($"SELECT COUNT(*) FROM dbo.CnAuditoria WHERE Entidad=N'Documento' AND RegistroId={docProvision} AND Operacion=N'Quitar del libro' AND JSON_VALUE(Detalle,'$.Lineas[0].Cuenta') IS NOT NULL")==1,"Revertir desde Nómina elimina el comprobante y sus movimientos, con copia en la auditoría");
            var segundo=(string)(await Contabilizar("Provision")).Rows[0]["Documento"];Check(segundo!=""&&segundo!=primero,"Después de revertir se contabiliza de nuevo con otro número ("+segundo+")");
            docProvision=await C<int>($"SELECT Id FROM dbo.vw_Cn_Documento WHERE Codigo=N'{segundo}'");await C<int>($"DECLARE @n int;EXEC dbo.usp_Cn_Reversar {u},{docProvision},'2027-01-31',N'Prueba',@n OUTPUT;");Check((await EstadoContable()).Contains("Provision=Reversado"),"Nómina ve la reversión hecha en Contabilidad");
            await Revertir("Provision");Check((await EstadoContable()).Contains("Provision=Listo")&&await C<int>($"SELECT COUNT(*) FROM dbo.CnDocumento WHERE Id={docProvision} OR ReversaDeId={docProvision} OR Detalle LIKE N'Reversión de {segundo}.%'")==0,"Revertir también quita un comprobante ya reversado en Contabilidad y su contraasiento");
            await Procesar();Check(await EstadoContable()=="Liquidacion=Contabilizado*,Provision=Contabilizado*,Aportes=Contabilizado*","Cada parte termina con su propio comprobante");
            var errores=await C<string>("SELECT ISNULL(STRING_AGG(CONVERT(nvarchar(max),CONCAT(Hecho,' ',Clave,': ',Mensaje)),' | '),'') FROM dbo.CnHecho WHERE Origen=N'Nomina'{H} AND Estado<>N'Contabilizado'");Check(errores=="","Todos los documentos se contabilizan "+errores);
            Check(await C<int>("SELECT COUNT(*) FROM(SELECT m.DocumentoId FROM dbo.CnMovimiento m JOIN dbo.CnHecho h ON h.DocumentoId=m.DocumentoId WHERE h.Origen=N'Nomina'{h} GROUP BY m.DocumentoId HAVING SUM(m.Valor)<>0)x")==0,"Los comprobantes quedan balanceados en el libro");
            Check(await C<decimal>("SELECT SUM(m.Valor) FROM dbo.CnMovimiento m JOIN dbo.CnHecho h ON h.DocumentoId=m.DocumentoId JOIN dbo.CnCuenta k ON k.Id=m.CuentaId WHERE h.Origen=N'Nomina'{h} AND k.Codigo=N'2301010601'")==-await Uno<decimal>($"SELECT (SELECT SUM(Neto) FROM dbo.NmLiquidacion WHERE Id IN({oficial},{final}))+(SELECT SUM(Neto) FROM dbo.NmPrestacion WHERE Id IN({prima},{retiro}))-(SELECT Total FROM dbo.NmPago WHERE Id={conCuenta})"),"El saldo contable de nómina por pagar es lo liquidado menos lo pagado");
            Check(await C<int>("SELECT COUNT(*) FROM dbo.CnMovimiento m JOIN dbo.CnHecho h ON h.DocumentoId=m.DocumentoId JOIN dbo.CnCuenta k ON k.Id=m.CuentaId WHERE h.Origen=N'Nomina'{h} AND k.Codigo=N'2201010601' AND m.Valor=-300000 AND m.Base>0 AND m.Tasa>0")==1,"La retención llega con su base y su tarifa");
            Check(await C<int>("SELECT COUNT(*) FROM dbo.CnMovimiento m JOIN dbo.CnHecho h ON h.DocumentoId=m.DocumentoId JOIN dbo.CnCuenta k ON k.Id=m.CuentaId WHERE h.Origen=N'Nomina'{h} AND k.Codigo=N'1315040606' AND m.AuxiliarId IS NOT NULL")==1,"La incapacidad por cobrar llega con su auxiliar");
            await Traer();Check(await C<int>("SELECT COUNT(*) FROM dbo.CnHecho WHERE Origen=N'Nomina'{H}")==9,"Buscar de nuevo no duplica documentos");
            async Task<string> V(string tabla,int id)=>await C<string>($"SELECT CONVERT(varchar(20),CONVERT(binary(8),Version),1) FROM SigavSeguridad.dbo.{tabla} WHERE Id={id}");
            await C<int>($"DECLARE @s uniqueidentifier=NEWID();EXEC SigavSeguridad.dbo.usp_Nm_AccionLiquidacion {u},{final},{await V("NmLiquidacion",final)},N'Reversar',N'Prueba',@s;");
            await C<int>($"EXEC SigavSeguridad.dbo.usp_Nm_AccionPrestacion {u},{retiro},{await V("NmPrestacion",retiro)},N'Anular',N'Prueba';");await C<int>($"EXEC SigavSeguridad.dbo.usp_Nm_AccionPago {u},{conCuenta},{await V("NmPago",conCuenta)},N'Anular',NULL,NULL,N'Prueba';");
            Check(await C<int>($"SELECT COUNT(*) FROM SigavSeguridad.dbo.NmContrato WHERE Id={contratos[0]} AND Activo=1 AND Fin IS NULL")==1,"Reversar la nómina final y anular el retiro reabre el contrato");
            await Traer();await Procesar();errores=await C<string>("SELECT ISNULL(STRING_AGG(CONVERT(nvarchar(max),CONCAT(Hecho,' ',Clave,': ',Estado,' ',Mensaje)),' | '),'') FROM dbo.CnHecho WHERE Origen=N'Nomina'{H} AND Estado IN(N'Pendiente',N'Error')");Check(errores=="","Las reversiones llegan al libro "+errores);
            Check(await C<int>("SELECT COUNT(*) FROM dbo.CnHecho WHERE Origen=N'Nomina'{H} AND Hecho IN(N'Reversion',N'RevProvision',N'RevAportes',N'RevPrestacion',N'RevPago') AND Estado=N'Contabilizado'")==5,"Nómina, provisión, aportes, retiro y pago tienen su reversión");
            Check(await C<decimal>("SELECT SUM(m.Valor) FROM dbo.CnMovimiento m JOIN dbo.CnHecho h ON h.DocumentoId=m.DocumentoId OR EXISTS(SELECT 1 FROM dbo.CnDocumento d WHERE d.Id=m.DocumentoId AND d.Id=h.DocumentoId) JOIN dbo.CnCuenta k ON k.Id=m.CuentaId WHERE h.Origen=N'Nomina'{h} AND k.Codigo LIKE N'1101%'")==0,"El banco vuelve a cero al anular el pago");
        }
        finally{if(tx.Connection!=null)await tx.RollbackAsync();}
    }
    Check(await Uno<string>("SELECT Valor FROM SigavContabilidad.dbo.CnParametro WHERE Clave=N'EmpresaNit'")!=nit&&await Uno<string>(hechosReales)==hechosAntes,"La prueba contable no dejó cambios");
    Console.WriteLine("RESULTADO: nómina oficial, cuotas, asientos, pagos, prestaciones, retiros, aportes, comparativos y Contabilidad aprobados.");
}
finally
{
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @E int={empresaId};DECLARE @C TABLE(Id int PRIMARY KEY);INSERT @C SELECT Id FROM dbo.NmContrato WHERE EmpresaId=@E;DECLARE @L TABLE(Id int PRIMARY KEY);INSERT @L SELECT l.Id FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@E;
DELETE d FROM dbo.NmDocumentoAsiento d WHERE (d.Origen=N'Pago' AND d.OrigenId IN(SELECT Id FROM dbo.NmPago WHERE EmpresaId=@E)) OR (d.Origen=N'Prestacion' AND d.OrigenId IN(SELECT Id FROM dbo.NmPrestacion WHERE EmpresaId=@E));
DELETE d FROM dbo.NmPagoDetalle d JOIN dbo.NmPago g ON g.Id=d.PagoId WHERE g.EmpresaId=@E;DELETE dbo.NmPago WHERE EmpresaId=@E;
DELETE l FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId JOIN dbo.NmPrestacion p ON p.Id=e.PrestacionId WHERE p.EmpresaId=@E;DELETE e FROM dbo.NmPrestacionEmpleado e JOIN dbo.NmPrestacion p ON p.Id=e.PrestacionId WHERE p.EmpresaId=@E;DELETE dbo.NmPrestacion WHERE EmpresaId=@E;
DELETE d FROM dbo.NmAsientoLinea d JOIN dbo.NmAsientoInterno a ON a.Id=d.AsientoId WHERE a.LiquidacionId IN(SELECT Id FROM @L);DELETE dbo.NmAsientoInterno WHERE LiquidacionId IN(SELECT Id FROM @L);
DELETE a FROM dbo.ThAbonoPrestamo a JOIN dbo.ThPrestamo p ON p.Id=a.PrestamoId WHERE p.EmpleadoId IN(SELECT EmpleadoId FROM dbo.NmContrato WHERE Id IN(SELECT Id FROM @C));DELETE dbo.ThPrestamo WHERE EmpleadoId IN(SELECT EmpleadoId FROM dbo.NmContrato WHERE Id IN(SELECT Id FROM @C));
DELETE a FROM dbo.NmAbonoObligacion a JOIN dbo.NmObligacion o ON o.Id=a.ObligacionId WHERE o.ContratoId IN(SELECT Id FROM @C);DELETE q FROM dbo.NmCuotaPeriodo q JOIN dbo.NmObligacion o ON o.Id=q.ObligacionId WHERE o.ContratoId IN(SELECT Id FROM @C);DELETE dbo.NmObligacion WHERE ContratoId IN(SELECT Id FROM @C);
DELETE dbo.NmMovimientoSaldo WHERE ContratoId IN(SELECT Id FROM @C) AND ReversaDeId IS NOT NULL;DELETE dbo.NmMovimientoSaldo WHERE ContratoId IN(SELECT Id FROM @C);
DELETE dbo.NmAccionLiquidacion WHERE LiquidacionId IN(SELECT Id FROM @L);DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId IN(SELECT Id FROM @L);DELETE dbo.NmLiquidacionEmpleado WHERE LiquidacionId IN(SELECT Id FROM @L);DELETE dbo.NmLiquidacion WHERE Id IN(SELECT Id FROM @L);
DELETE x FROM dbo.NmMapaContableCentro x JOIN dbo.NmMapaContable m ON m.Id=x.MapaId WHERE m.EmpresaId=@E;DELETE dbo.NmMapaContable WHERE EmpresaId=@E;
DELETE d FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId=@E;DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId=@E;DELETE n FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId WHERE p.EmpresaId=@E;
DELETE dbo.NmPeriodo WHERE EmpresaId=@E;DELETE dbo.NmReglaCalculo WHERE EmpresaId=@E;DELETE dbo.NmAusencia WHERE ContratoId IN(SELECT Id FROM @C);DELETE dbo.NmCondicionContrato WHERE ContratoId IN(SELECT Id FROM @C);DELETE dbo.NmSalarioVigencia WHERE ContratoId IN(SELECT Id FROM @C);DELETE dbo.NmContrato WHERE EmpresaId=@E;DELETE dbo.NmPerfilLegalEmpresa WHERE EmpresaId=@E;DELETE dbo.NmEmpresa WHERE Id=@E;");
    await db.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();if(institucionId>0)await th.Instituciones.Where(i=>i.Id==institucionId).ExecuteDeleteAsync();await app.StopAsync();Console.WriteLine("Escenario ficticio eliminado.");
}
static SqlParameter P(string n,SqlDbType t,object? v,int size=0)=>NominaSp.P(n,t,v,size);
static void Check(bool valor,string texto){if(!valor)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaNominaException ex){Console.WriteLine("OK: "+texto+" ["+ex.Message+"]");return;}throw new Exception("No se rechazó: "+texto);}
