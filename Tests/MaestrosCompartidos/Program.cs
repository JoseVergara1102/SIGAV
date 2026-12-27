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
using Sigav.Areas.Nomina.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Services.Nomina;
using Sigav.Services.TalentoHumano;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5211");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var servicios=scope.ServiceProvider;
var th=servicios.GetRequiredService<SigavSeguridadContext>();var nm=servicios.GetRequiredService<SigavNominaContext>();var nomina=servicios.GetRequiredService<NominaService>();var talento=servicios.GetRequiredService<TalentoHumanoService>();
var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
servicios.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri("http://127.0.0.1:5211")};
cliente.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(15)},CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="MC"+Guid.NewGuid().ToString("N")[..12];var catalogos=new List<int>();var empleados=new List<int>();int usuarioId=0,contratoId=0;
async Task<NmCatalogo> Catalogo(string tipo){var c=new NmCatalogo{Tipo=tipo,Codigo=tag+catalogos.Count,Nombre="Prueba compartida "+tag};await nomina.Guardar(c,false);catalogos.Add(c.Id);return c;}
try
{
    Check(await th.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.views WHERE name IN(N'ThEmpleado',N'ThContrato',N'ThCargo')").SingleAsync()==3,"Los antiguos maestros de Talento Humano son vistas");
    Check(await th.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name IN(N'ThEmpleado',N'ThContrato',N'ThCargo')").SingleAsync()==0,"No existen tablas duplicadas de colaboradores, contratos ni cargos");
    Check(await nm.Empleados.CountAsync()==await th.ThEmpleados.CountAsync()&&await nm.Contratos.CountAsync()==await th.ThContratos.CountAsync(),"Ambos módulos consultan los mismos maestros");
    var cargo=await Catalogo("cargos");var costo=await Catalogo("centros-costo");
    var persona=new NmEmpleado{Identificacion=tag,Nombres="Nombre desde Nómina",Apellidos=tag};await nomina.Guardar(persona,false);empleados.Add(persona.Id);
    var vista=await th.ThEmpleados.AsNoTracking().SingleAsync(e=>e.Id==persona.Id);
    Check(vista.Nombres==persona.Nombres&&vista.NumeroIdentificacion==tag,"Un alta de Nómina aparece en Talento Humano sin copiarla");
    Check(vista.FechaIngreso is null,"No se inventa una fecha de ingreso para una ficha sin contrato");
    var tipo=await th.TiposIdentificacion.SingleAsync(t=>t.codigo=="CC");var rol=await th.Roles.FirstAsync(r=>r.nombre=="Usuario");
    var usuario=new Sigav.Models.Usuario{usuario=tag,nombre="Prueba compartida",numeroIdentificacion=tag,idTipoIdentificacion=tipo.idTipoIdentificacion,idRol=rol.idRol,pass="no-utilizable-en-pruebas",estado=true};th.Usuarios.Add(usuario);await th.SaveChangesAsync();usuarioId=usuario.idCliente;
    vista.UsuarioId=usuarioId;vista.CargoId=cargo.Id;vista.FechaIngreso=new(2020,1,1);vista.Email="personal@example.test";
    await talento.GuardarEmpleado(vista,true,(new byte[]{137,80,78,71},"image/png"));
    Check(await nm.Empleados.AnyAsync(e=>e.Id==persona.Id&&e.Correo=="personal@example.test"),"La edición de Talento Humano modifica el mismo registro de Nómina");
    var editar=await nm.Empleados.AsNoTracking().SingleAsync(e=>e.Id==persona.Id);editar.Nombres="Nombre actualizado";editar.Telefono="3001234567";await nomina.Guardar(editar,true);
    var conservada=await th.ThEmpleados.AsNoTracking().SingleAsync(e=>e.Id==persona.Id);
    Check(conservada.Nombres==editar.Nombres&&conservada.UsuarioId==usuarioId&&conservada.FirmaImagen is {Length:4}&&conservada.CargoId==cargo.Id,"Editar en Nómina conserva cuenta, cargo administrativo y firma de Talento Humano");
    var nueva=new ThEmpleado{TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=tag+"TH",Nombres="Alta desde Talento",Apellidos=tag,FechaIngreso=new(2021,1,1),FechaRegistro=RelojTh.Ahora};
    await talento.GuardarEmpleado(nueva,false);empleados.Add(nueva.Id);
    Check(await nm.Empleados.AnyAsync(e=>e.Id==nueva.Id&&e.Identificacion==tag+"TH"),"El alta desde Talento Humano también crea un único registro compartido");
    var empresa=await nm.Empresas.FirstAsync(e=>e.Activa);var tipoContrato=await nm.Catalogos.FirstAsync(c=>c.Tipo=="tipos-contrato"&&c.Codigo=="IND");
    var contrato=new NmContrato{Numero=tag,EmpresaId=empresa.Id,EmpleadoId=persona.Id,TipoContratoId=tipoContrato.Id,CargoId=cargo.Id,CentroCostoId=costo.Id,Inicio=new(2090,1,1),Salario=2500000,HorasMes=210};await nomina.Guardar(contrato,false);contratoId=contrato.Id;
    var contratoTh=await th.ThContratos.AsNoTracking().SingleAsync(c=>c.Id==contrato.Id);
    Check(contratoTh.EmpleadoId==persona.Id&&contratoTh.Numero==tag.ToUpperInvariant()&&contratoTh.Tipo==TipoContrato.Indefinido,"El contrato de Nómina se consulta con el mismo identificador en Talento Humano");
    contratoTh.Objeto="Objeto compartido";await talento.GuardarContrato(contratoTh,true);
    Check(await th.ThContratos.AnyAsync(c=>c.Id==contrato.Id&&c.Objeto=="Objeto compartido")&&(await nm.Contratos.AsNoTracking().SingleAsync(c=>c.Id==contrato.Id)).Salario==2500000,"La gestión contractual comparte el registro y conserva las condiciones salariales");
    var motivo=await th.ThMotivos.FirstAsync();
    var ausencia=new ThAusencia{EmpleadoId=nueva.Id,MotivoId=motivo.Id,Inicio=DateTimeOffset.UtcNow,Fin=DateTimeOffset.UtcNow.AddHours(1),Horas=1,RegistradoPorId=admin.idCliente};th.Add(ausencia);await th.SaveChangesAsync();
    await Rechaza(()=>nm.Empleados.Where(e=>e.Id==nueva.Id).ExecuteDeleteAsync(),"No se elimina un colaborador con procesos de Talento Humano asociados");
    th.ChangeTracker.Clear();
    var invalida=new ThAusencia{EmpleadoId=int.MaxValue,MotivoId=motivo.Id,Inicio=DateTimeOffset.UtcNow,Fin=DateTimeOffset.UtcNow.AddHours(1),Horas=1,RegistradoPorId=admin.idCliente};th.Add(invalida);
    await Rechaza(()=>th.SaveChangesAsync(),"No se crean procesos con un colaborador inexistente");th.ChangeTracker.Clear();
    var respuesta=await cliente.GetAsync("/TalentoHumano/Contratos/Registrar?empleadoId="+persona.Id);
    Check(respuesta.StatusCode==HttpStatusCode.Redirect&&respuesta.Headers.Location!.ToString().Contains("/Nomina/Contratos/Registrar"),"Los contratos nuevos se registran en el formulario completo de Nómina");
    Check((await cliente.GetAsync("/TalentoHumano/Empleados")).StatusCode==HttpStatusCode.OK&&(await cliente.GetAsync("/TalentoHumano/Contratos")).StatusCode==HttpStatusCode.OK,"Las pantallas de Talento Humano funcionan con los maestros compartidos");
    Console.WriteLine("RESULTADO: maestro único, edición compartida, firmas, cuentas, contratos y referencias aprobados.");
}
finally
{
    th.ChangeTracker.Clear();
    await th.ThAusencias.Where(a=>empleados.Contains(a.EmpleadoId)).ExecuteDeleteAsync();
    await th.Set<ThTrayectoriaColaborador>().Where(a=>empleados.Contains(a.EmpleadoId)).ExecuteDeleteAsync();
    if(contratoId>0)await nm.Contratos.Where(c=>c.Id==contratoId).ExecuteDeleteAsync();
    await nm.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();
    await nm.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();
    if(usuarioId>0)await th.Usuarios.Where(u=>u.idCliente==usuarioId).ExecuteDeleteAsync();
    await app.StopAsync();
}
static void Check(bool valor,string mensaje){if(!valor)throw new Exception(mensaje);Console.WriteLine("OK: "+mensaje);}
static async Task Rechaza(Func<Task> accion,string mensaje){try{await accion();}catch(Exception ex)when(ErroresDatos.EsError(ex)){Console.WriteLine("OK: "+mensaje);return;}throw new Exception("No se rechazó: "+mensaje);}
