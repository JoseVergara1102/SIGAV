using System.Data;
using System.Net;
using System.Security.Claims;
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
using Microsoft.Extensions.Hosting;
using System.Text.Json;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Services.Nomina;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5212");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;var th=sp.GetRequiredService<SigavSeguridadContext>();var db=sp.GetRequiredService<SigavNominaContext>();
var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
sp.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};var sql=sp.GetRequiredService<NominaSp>();var servicio=sp.GetRequiredService<NominaService>();
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5212")};
cliente.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="NMUI"+Guid.NewGuid().ToString("N")[..8];int empresaId=0,institucionId=0;var empleados=new List<int>();var catalogos=new List<int>();var conceptos=new List<int>();int parametroId=0;
async Task<DataSet> Proceso(string nombre,params SqlParameter[] parametros)=>await sql.Ejecutar(nombre,parametros);
async Task<NmCatalogo> Catalogo(string tipo){var c=new NmCatalogo{Tipo=tipo,Codigo=tag,Nombre="Temporal "+tag};await servicio.Guardar(c,false);catalogos.Add(c.Id);return c;}
async Task<NmConcepto> Concepto(string sufijo,string naturaleza){var c=new NmConcepto{Codigo=tag+sufijo,Nombre="Prueba "+sufijo,Naturaleza=naturaleza,Unidad="Valor"};await servicio.Guardar(c,false);conceptos.Add(c.Id);return c;}
async Task Regla(NmConcepto c,string metodo,decimal factor,decimal divisor)=>_ = await Proceso("usp_Nm_GuardarRegla",P("@EmpresaId",SqlDbType.Int,empresaId),P("@ConceptoId",SqlDbType.Int,c.Id),P("@Desde",SqlDbType.Date,new DateTime(2094,1,1)),P("@Metodo",SqlDbType.NVarChar,metodo,40),P("@Factor",SqlDbType.Decimal,factor),P("@Divisor",SqlDbType.Decimal,divisor),P("@Fuente",SqlDbType.NVarChar,"Valores artificiales de prueba",1000));
async Task<DataSet> Mes()=>await Proceso("usp_Nm_ConsultarMes",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2094),P("@Mes",SqlDbType.Int,2));
async Task<DataSet> Preparar(int id)=>await Proceso("usp_Nm_PrepararPeriodo",P("@PeriodoId",SqlDbType.Int,id));
List<BasePeriodoFila> Filas(DataSet datos)=>datos.Tables[1].Rows.Cast<DataRow>().Select(r=>new BasePeriodoFila{Id=(int)r["Id"],ContratoId=(int)r["ContratoId"],ContratoVersion=(string)r["ContratoVersion"],BaseVersion=r["BaseVersion"] as string,DiasSalario=(decimal)r["DiasSalario"],IBC=(decimal)r["IBC"],BasePrestaciones=(decimal)r["BasePrestaciones"]}).ToList();
async Task GuardarBases(DataSet datos,List<BasePeriodoFila>? filas=null)=>_ = await Proceso("usp_Nm_GuardarBasesLote",P("@PeriodoId",SqlDbType.Int,datos.Tables[0].Rows[0]["Id"]),P("@Version",SqlDbType.Binary,datos.Tables[0].Rows[0]["Version"],8),P("@Filas",SqlDbType.NVarChar,NominaSp.Json(filas??Filas(datos)),-1),P("@Fuente",SqlDbType.NVarChar,"Asistencia y novedades ficticias revisadas",1000));
async Task Estado(int id,string accion){var p=await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==id);await servicio.CambiarPeriodo(id,p.Version,accion);}
async Task<int> Calcular(int id){var p=await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==id);return (int)(await Proceso("usp_Nm_Liquidar",P("@PeriodoId",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,p.Version,8),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()))).Tables[0].Rows[0]["Id"];}
try
{
    var institucion=new Sigav.Models.Navegacion.Institucion{Nit=tag,Nombre="Empresa prueba mensual "+tag,Sigla=tag};th.Instituciones.Add(institucion);await th.SaveChangesAsync();institucionId=institucion.Id;
    await Proceso("usp_Nm_VincularOrganizacion");empresaId=await db.Empresas.Where(e=>e.InstitucionId==institucion.Id).Select(e=>e.Id).SingleAsync();
    if(!await db.Parametros.AnyAsync(p=>p.Anio==2094)){var parametro=new NmParametroAnual{Anio=2094,SalarioMinimo=1,Uvt=1,DescuentaAmbosPeriodos="S",Fuente="Prueba temporal sin valores normativos"};await servicio.Guardar(parametro,false);parametroId=parametro.Id;}
    var cargo=await Catalogo("cargos");var centro=await Catalogo("centros-costo");var tipo=await db.Catalogos.FirstAsync(c=>c.Tipo=="tipos-contrato"&&c.Codigo=="IND");
    for(var i=0;i<2;i++){var e=new NmEmpleado{Identificacion=tag+i,Nombres="Colaborador "+i,Apellidos=tag};await servicio.Guardar(e,false);empleados.Add(e.Id);await servicio.Guardar(new NmContrato{EmpleadoId=e.Id,EmpresaId=empresaId,Numero=tag+i,TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=centro.Id,Inicio=i==0?new(2094,1,1):new(2094,2,20),Salario=3000000,HorasMes=210,Periodicidad="Quincenal"},false);}
    var salario=await Concepto("S","Devengo");var descuento=await Concepto("D","Deduccion");var novedad=await Concepto("N","Devengo");await Regla(salario,"Salario",1,30);await Regla(descuento,"PorcentajeIBC",4,1);await Regla(novedad,"Novedad",1,1);
    var calendario=await Proceso("usp_Nm_CrearCalendarioMes",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2094),P("@Mes",SqlDbType.Int,2));
    Check((int)calendario.Tables[0].Rows[0]["Creados"]==2,"El calendario genera ambas quincenas según los contratos");
    Check((int)(await Proceso("usp_Nm_CrearCalendarioMes",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2094),P("@Mes",SqlDbType.Int,2))).Tables[0].Rows[0]["Creados"]==0,"Repetir el calendario no duplica periodos");
    var periodos=await db.Periodos.AsNoTracking().Where(p=>p.EmpresaId==empresaId).OrderBy(p=>p.Inicio).ToListAsync();
    Check(periodos.Select(p=>p.Codigo).SequenceEqual(["209402-1","209402-2"])&&periodos[0].Nombre=="Febrero 2094 · primera quincena","El código y el nombre de cada quincena salen de sus fechas");
    // Apertura rápida: marzo se previsualiza sin guardar, se crea por partes y se abre en un solo paso.
    SqlParameter[] Marzo(params SqlParameter[] mas)=>[P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2094),P("@Mes",SqlDbType.Int,3),..mas];
    var plan=(await Proceso("usp_Nm_CrearCalendarioMes",Marzo(P("@Simular",SqlDbType.Bit,true)))).Tables[0];Check(plan.Rows.Count==2&&(string)plan.Rows[1]["Codigo"]=="209403-2"&&(int)plan.Rows[0]["Contratos"]==2&&await db.Periodos.CountAsync(p=>p.EmpresaId==empresaId)==2,"La vista previa muestra lo que se creará y no guarda nada");
    await Proceso("usp_Nm_CrearCalendarioMes",Marzo(P("@Parte",SqlDbType.TinyInt,1)));var marzo=await db.Periodos.AsNoTracking().SingleAsync(p=>p.EmpresaId==empresaId&&p.Codigo=="209403-1");Check(marzo.Estado=="Borrador","Se puede crear una sola quincena y dejarla en borrador");
    var paso=(await Proceso("usp_Nm_CrearCalendarioMes",Marzo(P("@Abrir",SqlDbType.Bit,true)))).Tables[0].Rows[0];Check((int)paso["Creados"]==1&&(int)paso["Abiertos"]==2&&await db.Periodos.CountAsync(p=>p.EmpresaId==empresaId&&p.Codigo.StartsWith("209403")&&p.Estado=="Abierto")==2,"Un paso crea lo que falta y abre el mes completo");
    var especial=new NmPeriodo{EmpresaId=empresaId,Periodicidad="Mensual",Inicio=new(2094,4,1),Fin=new(2094,4,10),Pago=new(2094,4,10)};await servicio.Guardar(especial,false);var otro=new NmPeriodo{EmpresaId=empresaId,Periodicidad="Mensual",Inicio=new(2094,4,11),Fin=new(2094,4,30),Pago=new(2094,4,30)};await servicio.Guardar(otro,false);var semana=new NmPeriodo{EmpresaId=empresaId,Periodicidad="Semanal",Inicio=new(2094,4,8),Fin=new(2094,4,14),Pago=new(2094,4,14)};await servicio.Guardar(semana,false);
    async Task<string> CodigoDe(int id)=>await db.Periodos.Where(p=>p.Id==id).Select(p=>p.Codigo).SingleAsync();Check(await CodigoDe(especial.Id)=="209404"&&await CodigoDe(otro.Id)=="209404.2"&&await CodigoDe(semana.Id)=="209404-S2","Mensual 209404, repetido 209404.2 y semanal 209404-S2");
    semana.Codigo=semana.Nombre="";semana.Inicio=new(2094,5,1);semana.Fin=semana.Pago=new(2094,5,7);await servicio.Guardar(semana,true);Check(await CodigoDe(semana.Id)=="209405-S1","Al cambiar las fechas de un borrador su código se actualiza");
    await db.Periodos.Where(p=>p.EmpresaId==empresaId&&p.Inicio>=new DateOnly(2094,3,1)).ExecuteDeleteAsync();
    foreach(var p in periodos)await Estado(p.Id,"abrir");
    var primera=await Preparar(periodos[0].Id);var segunda=await Preparar(periodos[1].Id);
    Check(primera.Tables[1].Rows.Count==1&&segunda.Tables[1].Rows.Count==2,"La preparación respeta los ingresos durante el periodo");
    Check((decimal)primera.Tables[1].Rows[0]["DiasSalario"]==15&&(decimal)segunda.Tables[1].Rows.Cast<DataRow>().Single(r=>(string)r["Identificacion"]==tag+1)["DiasSalario"]==11,"La propuesta de febrero aplica el criterio de 30 días y respeta el ingreso parcial");
    await GuardarBases(primera);await GuardarBases(segunda);
    await Rechaza(()=>GuardarBases(primera),"Una consulta anterior no sobrescribe las bases revisadas");
    var actual=await Preparar(periodos[1].Id);var erroneas=Filas(actual);erroneas[0].DiasSalario=8;erroneas[1].IBC=-1;
    await Rechaza(()=>GuardarBases(actual,erroneas),"Un valor inválido revierte el lote completo");
    Check((decimal)(await Preparar(periodos[1].Id)).Tables[1].Rows[0]["DiasSalario"]==15,"La primera fila conserva su valor después de revertir el lote");
    var contrato=await db.Contratos.AsNoTracking().SingleAsync(c=>c.EmpleadoId==empleados[0]);
    await servicio.Guardar(new NmNovedad{PeriodoId=periodos[0].Id,ContratoId=contrato.Id,ConceptoId=novedad.Id,Fecha=new(2094,2,10),Cantidad=1,Valor=100000,Referencia=tag},false);
    var html=await cliente.GetStringAsync("/Nomina/Liquidaciones/Preparar?periodoId="+periodos[0].Id);Check(html.Contains("data-nm-bases")&&html.Contains("Filas[0].IBC"),"El formulario prepara todas las bases con control de versión");
    foreach(var p in periodos)await Estado(p.Id,"bloquear");
    var id=await Calcular(periodos[0].Id);await Calcular(periodos[0].Id);await Calcular(periodos[1].Id);
    var mes=await Mes();Check(mes.Tables[2].Rows.Count==2,"El resumen agrupa las quincenas por colaborador sin duplicarlos");
    Check(mes.Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Neto"])==4036000,"El neto mensual incluye salario proporcional, novedades y descuentos");
    Check(mes.Tables[1].Rows.Count==2&&mes.Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["NetoAprobado"])==0,"La versión sustituida no suma y los resultados calculados aún no están aprobados");
    html=await cliente.GetStringAsync($"/Nomina/Liquidaciones?empresaId={empresaId}&mes=2094-02");Check(html.Contains("4036000")==false&&html.Contains("nm-pagos-mes")&&html.Contains(tag),"La vista mensual presenta importes formateados y el detalle por empleado");
    Check((await cliente.GetAsync($"/Nomina/Liquidaciones/ExportarMes?empresaId={empresaId}&anio=2094&mes=2")).StatusCode==HttpStatusCode.OK,"La exportación mensual entrega los resultados consolidados");
    Check((await cliente.GetAsync("/Nomina/Empleados?estado=activo&q="+tag)).StatusCode==HttpStatusCode.OK,"La nueva vista de colaboradores admite filtros de estado");
    Check((await cliente.GetAsync("/Nomina/Liquidaciones/Historial")).StatusCode==HttpStatusCode.OK,"El historial conserva el acceso a las versiones anteriores de liquidación");
    var respuesta=await cliente.PostAsync("/Nomina/Periodos/Abrir",new FormUrlEncodedContent(new Dictionary<string,string>{{"empresaId",empresaId.ToString()},{"mes","2094-03"},{"parte","0"},{"abrir","true"}}));Check(respuesta.StatusCode==HttpStatusCode.BadRequest,"La apertura rápida exige el token del formulario");
    var abrir=WebUtility.HtmlDecode(await cliente.GetStringAsync($"/Nomina/Periodos/Abrir?empresaId={empresaId}&mes=2094-03"));Check(abrir.Contains("209403-1")&&abrir.Contains("Abrir los 2 periodos")&&!abrir.Contains("name=\"Codigo\""),"La pantalla propone las dos quincenas y no pide código");
    Check((await cliente.PostAsync("/Nomina/Liquidaciones/CrearCalendario",new FormUrlEncodedContent(new Dictionary<string,string>{{"empresaId",empresaId.ToString()},{"anio","2094"},{"mes","2"}}))).StatusCode==HttpStatusCode.BadRequest,"Las operaciones requieren token antifalsificación");
    using var anonimo=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=cliente.BaseAddress};Check((await anonimo.GetAsync("/Nomina/Liquidaciones")).StatusCode==HttpStatusCode.Redirect,"El resumen de pagos exige autenticación");
    Check((await cliente.GetAsync("/Nomina/Liquidaciones?mes=2094-13")).StatusCode==HttpStatusCode.BadRequest,"El selector mensual rechaza fechas inválidas");
    async Task Actuar(int liquidacionId,string accion)
    {
        var detalle=await Proceso("usp_Nm_ConsultarProceso",P("@Vista",SqlDbType.NVarChar,"Detalle",30),P("@Id",SqlDbType.Int,liquidacionId));
        await Proceso("usp_Nm_AccionLiquidacion",P("@Id",SqlDbType.Int,liquidacionId),P("@Version",SqlDbType.Binary,detalle.Tables[0].Rows[0]["Version"],8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Motivo",SqlDbType.NVarChar,"Revisión temporal de prueba",1000),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));
    }
    var segundaId=(int)(await Mes()).Tables[1].Rows.Cast<DataRow>().Single(r=>(int)r["Id"]==periodos[1].Id)["LiquidacionId"];
    await Actuar(segundaId,"Revisar");await Actuar(segundaId,"Aprobar");
    Check((await Mes()).Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["NetoAprobado"])==2496000,"El neto aprobado incluye únicamente los periodos revisados y aprobados");
    await Actuar(segundaId,"Reversar");
    Check((await Mes()).Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Neto"])==1540000,"Una liquidación reversada deja de sumar al mes");
    await Calcular(periodos[1].Id);
    var vigentes=(await Mes()).Tables[1].Rows.Cast<DataRow>().Select(r=>(int)r["LiquidacionId"]).ToList();
    var delMes=await Proceso("usp_Nm_Comprobante",P("@LiquidacionId",SqlDbType.Int,vigentes[0]),P("@DelMes",SqlDbType.Bit,true));var unidas=ComprobantePago.Nomina(delMes,true);var unida=unidas.Single(h=>h.Nombre.StartsWith("Colaborador 0",StringComparison.OrdinalIgnoreCase));
    Check(delMes.Tables[0].Rows.Count==2&&unidas.Count==2&&unidas.Sum(h=>h.Neto)==(await Mes()).Tables[2].Rows.Cast<DataRow>().Sum(r=>(decimal)r["Neto"]),"El comprobante del mes une las dos quincenas vigentes en una hoja por contrato");
    Check(unida.Devengos.Count(l=>l.Codigo==(tag+"S").ToUpperInvariant())==1&&unida.Devengos.Any(l=>l.Cantidad=="30 días"&&l.Valor==3000000m)&&unida.Deducciones.Single() is {Cantidad:"4 %",Valor:120000m},"El mes muestra un solo sueldo con treinta días y el 4 % sobre toda la base");
    var hojaMes=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Nomina/Comprobantes/Mes?liquidacionId="+vigentes[0]));Check(hojaMes.Contains("Comprobante de pago del mes")&&hojaMes.Contains("4 %")&&hojaMes.Contains("SIN APROBAR"),"La hoja unificada se muestra y avisa si falta aprobar");
    Check((await cliente.GetAsync("/Nomina/Comprobantes/Mes?liquidacionId=2147483647")).StatusCode==HttpStatusCode.NotFound&&(await cliente.GetAsync("/Nomina/Comprobantes/Exportar?delMes=true&liquidacionId="+vigentes[0])).StatusCode==HttpStatusCode.OK,"El mes se exporta y uno inexistente no se muestra");
    if(args.Contains("--servir"))
    {
        var carpeta=Path.Combine(root,"artifacts","nomina-ui");Directory.CreateDirectory(carpeta);
        await File.WriteAllTextAsync(Path.Combine(carpeta,"sesion.json"),JsonSerializer.Serialize(new{Cookie=options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)),EmpresaId=empresaId,PeriodoId=periodos[0].Id,LiquidacionId=id,Tag=tag}));
        Console.WriteLine("Interfaz de pruebas disponible en http://127.0.0.1:5212. Datos de sesión guardados localmente.");
        var detener=Path.Combine(carpeta,"detener");
        while(!File.Exists(detener)&&!app.Lifetime.ApplicationStopping.IsCancellationRequested)await Task.Delay(250);
        if(File.Exists(detener))File.Delete(detener);
    }
    Console.WriteLine("RESULTADO: calendario, preparación, concurrencia, cálculo, consolidación mensual, exportación y permisos aprobados.");
}
finally
{
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($@"
DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE a FROM dbo.NmAccionLiquidacion a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE e FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE l FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE n FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE FROM dbo.NmPeriodo WHERE EmpresaId={empresaId};DELETE FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId};DELETE m FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId} AND m.ReversaDeId IS NOT NULL;DELETE m FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId};DELETE FROM dbo.NmContrato WHERE EmpresaId={empresaId};DELETE FROM dbo.NmEmpresa WHERE Id={empresaId};");
    await db.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();await db.Conceptos.Where(c=>conceptos.Contains(c.Id)).ExecuteDeleteAsync();
    if(parametroId>0)await db.Parametros.Where(p=>p.Id==parametroId).ExecuteDeleteAsync();if(institucionId>0)await th.Instituciones.Where(i=>i.Id==institucionId).ExecuteDeleteAsync();
    await app.StopAsync();Console.WriteLine("Registros temporales eliminados. La información real permanece intacta.");
    var sesionTemporal=Path.Combine(root,"artifacts","nomina-ui","sesion.json");if(File.Exists(sesionTemporal))File.Delete(sesionTemporal);
}
static SqlParameter P(string n,SqlDbType t,object? v,int size=0)=>NominaSp.P(n,t,v,size);
static void Check(bool condicion,string texto){if(!condicion)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaNominaException){Console.WriteLine("OK: "+texto);return;}throw new Exception("No se rechazó: "+texto);}
