using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sigav.Areas.TalentoHumano.Controllers;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;

var root = Path.GetFullPath(args.FirstOrDefault() ?? ".");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root, EnvironmentName = "Development" });
builder.Logging.ClearProviders(); builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app = builder.Build(); using var scope = app.Services.CreateScope(); var sp = scope.ServiceProvider;
var db = sp.GetRequiredService<SigavSeguridadContext>();
void Check(bool ok, string texto) { if (!ok) throw new Exception(texto); Console.WriteLine("OK: " + texto); }
int BitsArea(TkRolArea a) => (a.PuedeCrear ? 1 : 0) | (a.PuedeAsignar ? 2 : 0) | (a.PuedeTransferir ? 4 : 0) | (a.VerInternos ? 8 : 0) | (a.VerIndicadores ? 16 : 0) | (a.Exportar ? 32 : 0) | (a.Cancelar ? 64 : 0);
await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
try
{
 var fuente = await db.Roles.SingleAsync(r => r.nombre == "Usuario");
 var permisosFuente = await db.Permisos.AsNoTracking().Where(p => p.RolId == fuente.idRol).ToListAsync();
 var areasFuente = await db.TkRolesAreas.AsNoTracking().Where(p => p.RolId == fuente.idRol).ToListAsync();
 var areasActivas = await db.TkAreas.AsNoTracking().Where(a => a.Activa).ToListAsync();
 var adicional = new Rol { nombre = "PruebaBase_" + Guid.NewGuid().ToString("N")[..10] };
 db.Roles.Add(adicional); await db.SaveChangesAsync();
 var especial = await db.Modulos.SingleAsync(m => m.Codigo == "cfg.roles");
 db.Permisos.Add(new() { RolId = adicional.idRol, ModuloId = especial.Id, Consultar = true, Editar = true, Imprimir = true });
 db.TkPoliticasRol.Add(new() { RolId = adicional.idRol, Configurado = true });
 db.TkRolesAreas.Add(new() { RolId = adicional.idRol, AreaId = areasActivas[0].Id, Perfil = PerfilesTicket.Agente, VerInternos = true, VerIndicadores = true, Exportar = true });
 await db.SaveChangesAsync();
 var permisosAntes = await db.Permisos.AsNoTracking().ToListAsync();
 var areasAntes = await db.TkRolesAreas.AsNoTracking().ToListAsync();
 var globalesAntes = await db.TkPoliticasRol.AsNoTracking().ToDictionaryAsync(p => p.RolId, p => p.AdministradorGlobal);
 var usuariosAntes = await db.Usuarios.AsNoTracking().ToDictionaryAsync(u => u.idCliente, u => u.idRol);
 var servicio = sp.GetRequiredService<AccesosUsuarioService>();
 var resultado = await servicio.Aplicar();
 var permisosDespues = await db.Permisos.AsNoTracking().ToListAsync();
 var areasDespues = await db.TkRolesAreas.AsNoTracking().ToListAsync();
 var roles = await db.Roles.AsNoTracking().ToListAsync();
 Check(resultado.Roles == roles.Count - 1, "Se incluyen todos los roles, también los administrativos");
 Check(permisosAntes.All(a => permisosDespues.Any(p => p.Id == a.Id && (AccesosUsuarioService.Mascara(p) & AccesosUsuarioService.Mascara(a)) == AccesosUsuarioService.Mascara(a))), "No se retira ninguna acción previamente asignada");
 Check(areasAntes.All(a => areasDespues.Any(p => p.Id == a.Id && Array.IndexOf(PerfilesTicket.Todos, p.Perfil) >= Array.IndexOf(PerfilesTicket.Todos, a.Perfil) && (BitsArea(p) & BitsArea(a)) == BitsArea(a))), "Se conservan perfiles de atención, permisos de agentes y administradores");
 foreach (var rol in roles)
 {
  Check(permisosFuente.Where(p => p.Consultar).All(f => permisosDespues.Any(p => p.RolId == rol.idRol && p.ModuloId == f.ModuloId && (AccesosUsuarioService.Mascara(p) & AccesosUsuarioService.Mascara(f)) == AccesosUsuarioService.Mascara(f))), rol.nombre + ": tiene todos los permisos básicos de Usuario");
  Check(areasFuente.Where(a => a.Perfil != PerfilesTicket.Ninguno).All(f => areasDespues.Any(a => a.RolId == rol.idRol && a.AreaId == f.AreaId && a.PuedeCrear && a.Perfil != PerfilesTicket.Ninguno)), rol.nombre + ": puede radicar en las áreas del Usuario");
 }
 Check(permisosFuente.All(a => permisosDespues.Single(p => p.Id == a.Id).Version.SequenceEqual(a.Version)), "La configuración fuente de Usuario permanece intacta");
 var globalesDespues = await db.TkPoliticasRol.AsNoTracking().ToDictionaryAsync(p => p.RolId, p => p.AdministradorGlobal);
 Check(globalesAntes.All(a => globalesDespues[a.Key] == a.Value), "La administración global no cambia");
 Check(usuariosAntes.All(a => db.Usuarios.AsNoTracking().Any(u => u.idCliente == a.Key && u.idRol == a.Value)), "Los usuarios conservan sus roles asignados");
 var segunda = await servicio.Aplicar();
 Check(segunda.PermisosAgregados + segunda.PermisosAmpliados + segunda.AreasAgregadas + segunda.AreasAmpliadas == 0, "La segunda ejecución no modifica permisos ni áreas");
 var nuevo = new Rol { nombre = "NuevoBase_" + Guid.NewGuid().ToString("N")[..10] }; db.Roles.Add(nuevo); await db.SaveChangesAsync();
 var nuevoResultado = await servicio.Aplicar(nuevo.idRol);
 Check(nuevoResultado.Roles == 1 && await db.Permisos.AnyAsync(p => p.RolId == nuevo.idRol && p.Modulo.Codigo == "th.votacion" && p.Crear), "Un rol nuevo recibe el acceso básico al registrarlo");

 var tipo = await db.TiposIdentificacion.Select(t => t.idTipoIdentificacion).FirstAsync();
 var datos = new List<(Rol Rol, Usuario Usuario, ThEmpleado Empleado)>();
 foreach (var rol in roles.Append(nuevo))
 {
  var token = "BASE" + Guid.NewGuid().ToString("N")[..15];
  var u = new Usuario { usuario = token, nombre = "Prueba " + rol.nombre, numeroIdentificacion = token, idTipoIdentificacion = tipo, idRol = rol.idRol, pass = "credencial-inutilizada-para-prueba", estado = true };
  var e = new ThEmpleado { Usuario = u, TipoIdentificacionId = tipo, NumeroIdentificacion = token, Nombres = "Prueba", Apellidos = rol.nombre, FechaIngreso = RelojTh.Hoy, FechaRegistro = RelojTh.Ahora };
  db.ThEmpleados.Add(e); datos.Add((rol, u, e));
 }
 var parametros = await db.ParametrosSistema.SingleAsync(); parametros.RecibirTickets = true;
 await db.SaveChangesAsync();
 var eleccion = new ThEleccion { Titulo = "Votación de prueba", Inicio = RelojTh.Hoy, Fin = RelojTh.Hoy.AddDays(1), Estado = EstadoProceso.Abierto, PermitirAutovoto = true };
 db.ThElecciones.Add(eleccion); await db.SaveChangesAsync();
 db.ThPostulaciones.AddRange(new ThPostulacion { EleccionId = eleccion.Id, EmpleadoId = datos[0].Empleado.Id }, new ThPostulacion { EleccionId = eleccion.Id, EmpleadoId = datos[1].Empleado.Id }); await db.SaveChangesAsync();
 var prioridad = await db.TkPrioridades.Where(p => p.Activa).OrderBy(p => p.Nivel).Select(p => p.Id).FirstAsync();
 var creados = new List<int>();
 foreach (var d in datos)
 {
  var http = new DefaultHttpContext { RequestServices = sp, User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, d.Usuario.idCliente.ToString()), new Claim(ClaimTypes.Name, d.Usuario.usuario)], "Prueba")) };
  sp.GetRequiredService<IHttpContextAccessor>().HttpContext = http;
  var nav = new NavegacionService(db, sp.GetRequiredService<IHttpContextAccessor>());
  var tickets = new TicketsService(db, nav, sp.GetRequiredService<IWebHostEnvironment>());
  Check(await nav.PuedeAsync("tk.mis", AccionPermiso.Crear) && await nav.PuedeAsync("th.portal") && await nav.PuedeAsync("th.votacion", AccionPermiso.Crear), d.Rol.nombre + ": autorización real de tickets, portal y votación");
  foreach (var area in areasActivas)
  {
   var categoria = await db.TkCategorias.Where(c => c.AreaId == area.Id && c.Activa).Select(c => c.Id).FirstAsync();
   var id = await tickets.Crear(new TicketEntrada { Titulo = "Prueba de accesos básicos", Descripcion = "Ticket temporal con transacción revertida.", AreaId = area.Id, CategoriaId = categoria, PrioridadId = prioridad });
   creados.Add(id);
   Check((await tickets.Obtener(id)).SolicitanteId == d.Usuario.idCliente, d.Rol.nombre + ": crea y consulta su ticket en " + area.Nombre);
  }
  var th = new TalentoHumanoService(db, nav);
  Check((await th.ExigirMiEmpleado()).Id == d.Empleado.Id, d.Rol.nombre + ": el portal usa su propia ficha");
  var elecciones = new EleccionesController(db, nav, th, NullLogger<EleccionesController>.Instance) { ControllerContext = new ControllerContext { HttpContext = http } };
  var vista = await elecciones.Participar(eleccion.Id) as ViewResult;
  Check(vista?.Model is EleccionDetalle detalle && detalle.MiEmpleadoId == d.Empleado.Id, d.Rol.nombre + ": abre la participación en una elección activa");
 }
 var sinAtencion = datos.Single(d => d.Rol.idRol == nuevo.idRol);
 sp.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, sinAtencion.Usuario.idCliente.ToString())], "Prueba")) };
 var propioNav = new NavegacionService(db, sp.GetRequiredService<IHttpContextAccessor>());
 var propioServicio = new TicketsService(db, propioNav, sp.GetRequiredService<IWebHostEnvironment>());
 Check(!await propioNav.PuedeAsync("tk.bandeja") && !await propioNav.PuedeAsync("cfg.roles") && !await propioNav.PuedeAsync("th.elecciones"), "El acceso básico no concede administración de tickets, roles o elecciones");
 Check(!await (await propioServicio.Consulta()).AnyAsync(t => creados.Contains(t.Id) && t.SolicitanteId != sinAtencion.Usuario.idCliente), "El solicitante básico no consulta tickets ajenos");
 Console.WriteLine("Pruebas aprobadas: permisos preservados, creación de tickets y participación electoral para todos los roles. Datos de prueba revertidos.");
}
finally { await tx.RollbackAsync(); }
