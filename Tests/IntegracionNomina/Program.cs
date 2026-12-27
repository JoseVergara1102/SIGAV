using System.Data;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Services.Nomina;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name });
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5207");
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();
app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();
var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var nomina=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
var admin=await db.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext { User=actor };
var integracion=scope.ServiceProvider.GetRequiredService<IntegracionTalentoService>();
var procesos=scope.ServiceProvider.GetRequiredService<NominaSp>();
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var client=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false }) { BaseAddress=new Uri("http://127.0.0.1:5207") };
client.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties { ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10) },CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="NMIT"+Guid.NewGuid().ToString("N")[..10];
var tipo=await db.TiposIdentificacion.FirstAsync(t=>t.codigo=="CC");
var cargo=new ThCargo { Codigo=tag,Nombre="Cargo temporal "+tag };
var persona=new ThEmpleado { TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=tag,Nombres="Integración",Apellidos=tag,Cargo=cargo,FechaIngreso=new(2092,1,1),FechaRegistro=DateTimeOffset.UtcNow };
int nominaId=0;
try
{
    db.Add(persona);await db.SaveChangesAsync();
    nominaId=persona.Id;
    var servicio=scope.ServiceProvider.GetRequiredService<NominaService>();
    var centro=new Sigav.Areas.Nomina.Models.NmCatalogo{Tipo="centros-costo",Codigo=tag,Nombre=tag};
    await servicio.Guardar(centro,false);
    var contrato=new Sigav.Areas.Nomina.Models.NmContrato{EmpleadoId=persona.Id,Numero=tag,EmpresaId=await nomina.Empresas.Where(e=>e.Activa).Select(e=>e.Id).FirstAsync(),CargoId=cargo.Id,CentroCostoId=centro.Id,TipoContratoId=await nomina.Catalogos.Where(c=>c.Tipo=="tipos-contrato"&&c.Codigo=="IND").Select(c=>c.Id).FirstAsync(),Inicio=new(2092,1,1),Salario=1500000,HorasMes=210};
    await servicio.Guardar(contrato,false);
    var html=await client.GetStringAsync("/Nomina/Talento?q="+tag);
    Check(html.Contains(tag)&&!html.Contains("Incorporar datos disponibles"),"Listado presenta el maestro compartido sin solicitar otra incorporación");
    Check(await nomina.Empleados.AnyAsync(e=>e.Id==persona.Id&&e.Identificacion==tag),"Talento Humano y Nómina comparten la misma identidad");
    var compatibilidad=await integracion.Incorporar(persona.Id);
    Check((int)compatibilidad.Tables[0].Rows[0]["Empleados"]==0&&(int)compatibilidad.Tables[0].Rows[0]["Catalogos"]==0,"El acceso anterior de incorporación conserva el maestro único sin insertar copias");
    var enlace=await client.GetAsync($"/Nomina/Contratos/DesdeTalento?empleadoId={persona.Id}&contratoId={contrato.Id}");
    Check(enlace.StatusCode==HttpStatusCode.Redirect&&enlace.Headers.Location!.ToString().Contains("/Editar/"+contrato.Id),"El acceso contractual abre el contrato compartido existente");
    Check(await nomina.Contratos.CountAsync(c=>c.EmpleadoId==persona.Id)==1,"Consultar el contrato no crea otra ficha contractual");
    var motivo=await db.ThMotivos.FirstAsync();
    var ausencia=new ThAusencia { EmpleadoId=persona.Id,MotivoId=motivo.Id,Inicio=new DateTimeOffset(2092,1,10,7,0,0,TimeSpan.FromHours(-5)),Fin=new DateTimeOffset(2092,1,10,15,0,0,TimeSpan.FromHours(-5)),Horas=8,Estado=EstadoNovedad.Pendiente,RegistradoPorId=admin.idCliente };
    db.Add(ausencia);await db.SaveChangesAsync();
    Check((await integracion.Consultar(empleadoId:persona.Id)).Tables[3].Rows.Count==0,"Excluye ausencias pendientes");
    ausencia.Estado=EstadoNovedad.Aprobada;await db.SaveChangesAsync();
    Check((await integracion.Consultar(empleadoId:persona.Id)).Tables[3].Rows.Count==1,"Incluye soportes aprobados");
    ausencia.Estado=EstadoNovedad.Anulada;await db.SaveChangesAsync();
    Check((await integracion.Consultar(empleadoId:persona.Id)).Tables[3].Rows.Count==0,"La consulta refleja la anulación del origen");
    var vacacion=new ThVacacion { EmpleadoId=persona.Id,CausacionInicio=new(2091,1,1),CausacionFin=new(2091,12,31),Inicio=new(2092,2,1),Fin=new(2092,2,10),Reintegro=new(2092,2,11),DiasHabiles=7,Estado=EstadoNovedad.Pendiente,RegistradoPorId=admin.idCliente,Fecha=DateTimeOffset.UtcNow };
    var prestamo=new ThPrestamo { EmpleadoId=persona.Id,Tipo=TipoObligacion.Libranza,Entidad=tag,Referencia=tag,MontoTotal=1000,ValorCuota=100,Cuotas=10,InicioDescuento=new(2092,1,1),Estado=EstadoNovedad.Pendiente,RegistradoPorId=admin.idCliente,Fecha=DateTimeOffset.UtcNow };
    db.AddRange(vacacion,prestamo);await db.SaveChangesAsync();
    var soportes=await integracion.Consultar(empleadoId:persona.Id);
    Check(soportes.Tables[4].Rows.Count==0&&soportes.Tables[5].Rows.Count==0,"Excluye vacaciones y obligaciones pendientes");
    vacacion.Estado=EstadoNovedad.Aprobada;prestamo.Estado=EstadoNovedad.Aprobada;
    db.AddRange(new ThAbonoPrestamo { PrestamoId=prestamo.Id,FechaPago=new(2092,1,15),Valor=100,Referencia=tag+"1",RegistradoPorId=admin.idCliente },new ThAbonoPrestamo { PrestamoId=prestamo.Id,FechaPago=new(2092,1,16),Valor=200,Referencia=tag+"2",Anulado=true,RegistradoPorId=admin.idCliente });
    await db.SaveChangesAsync();soportes=await integracion.Consultar(empleadoId:persona.Id);
    Check(soportes.Tables[4].Rows.Count==1&&(decimal)soportes.Tables[5].Rows[0]["Saldo"]==900,"Incluye vacaciones aprobadas y concilia el saldo sin abonos anulados");
    var detalle=await client.GetStringAsync("/Nomina/Talento?empleadoId="+persona.Id);
    Check(WebUtility.HtmlDecode(detalle).Contains("Préstamos y libranzas aprobados")&&detalle.Contains("Salario de referencia"),"Detalle MVC presenta todos los soportes");
    Check((await client.GetAsync("/Nomina/Talento?pagina=100001")).StatusCode==HttpStatusCode.BadRequest,"Valida paginación");
    scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext();
    await Rechaza(()=>integracion.Consultar(),"SQL exige usuario autorizado");
    using var anonimo=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false }) { BaseAddress=client.BaseAddress };
    Check((await anonimo.GetAsync("/Nomina/Talento")).StatusCode==HttpStatusCode.Redirect,"Vista exige autenticación");
    Console.WriteLine("RESULTADO: integración de Talento Humano y Nómina aprobada.");
}
finally
{
    await nomina.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.NmTrazaProceso WHERE (Entidad=N'NmEmpleado' AND RegistroId={nominaId}) OR (Entidad=N'NmCatalogo' AND RegistroId IN(SELECT Id FROM dbo.NmCatalogo WHERE Codigo={tag})); DELETE dbo.NmAuditoria WHERE (Entidad=N'NmEmpleado' AND RegistroId={nominaId}) OR (Entidad=N'NmCatalogo' AND RegistroId IN(SELECT Id FROM dbo.NmCatalogo WHERE Codigo={tag}))");
    await db.ThAusencias.Where(a=>a.EmpleadoId==persona.Id).ExecuteDeleteAsync();
    await db.ThVacaciones.Where(a=>a.EmpleadoId==persona.Id).ExecuteDeleteAsync();
    await db.ThAbonosPrestamo.Where(a=>a.Prestamo.EmpleadoId==persona.Id).ExecuteDeleteAsync();
    await db.ThPrestamos.Where(a=>a.EmpleadoId==persona.Id).ExecuteDeleteAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.ThSalario WHERE EmpleadoId={persona.Id}");
    await db.ThContratos.Where(c=>c.EmpleadoId==persona.Id).ExecuteDeleteAsync();
    await db.Set<ThTrayectoriaColaborador>().Where(e=>e.EmpleadoId==persona.Id).ExecuteDeleteAsync();
    await db.ThEmpleados.Where(e=>e.Id==persona.Id).ExecuteDeleteAsync();await nomina.Catalogos.Where(c=>c.Codigo==tag).ExecuteDeleteAsync();
    await app.StopAsync();
}
static void Check(bool valor,string mensaje){if(!valor)throw new Exception(mensaje);Console.WriteLine("OK: "+mensaje);}
static async Task Rechaza(Func<Task> accion,string mensaje){try{await accion();}catch(ReglaNominaException){Console.WriteLine("OK: "+mensaje);return;}throw new Exception("No se rechazó: "+mensaje);}
