using Microsoft.EntityFrameworkCore;
using Sigav.Models.Navegacion;
using System.Net;
public partial class EscenarioAf
{
 public async Task ConfiguracionOrganizacion()
 {
  await Preparar();
  var rol=await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync();
  var anteriores=await Db.Modulos.Where(m=>m.Codigo=="th.sedes"||m.Codigo=="th.dependencias").ToListAsync();
  Db.Permisos.AddRange(anteriores.Select(m=>new PermisoRol{RolId=rol,ModuloId=m.Id,Consultar=true,Crear=m.Codigo=="th.sedes",Editar=m.Codigo=="th.dependencias"}));
  Db.Favoritos.Add(new Favorito{UsuarioId=UsrB,ModuloId=anteriores.Single(m=>m.Codigo=="th.sedes").Id});await Db.SaveChangesAsync();
  var sql=await File.ReadAllTextAsync(Path.Combine(Root,"Database","TrasladarOrganizacionConfiguracion.sql"));
  var sedes=await Db.Sedes.CountAsync();var dependencias=await Db.Dependencias.CountAsync();
  // La versión de prueba permite verificar la primera migración sin alterar la marca instalada.
  await using(var tx=await Db.Database.BeginTransactionAsync())
  {
   var prueba=sql.Replace("CONFIGURACION-ORGANIZACION-2026-01","CONFIGURACION-ORGANIZACION-TEST-"+Tag);
   await Db.Database.ExecuteSqlRawAsync(prueba);
   var permisos=await Db.Permisos.AsNoTracking().Include(p=>p.Modulo).Where(p=>p.RolId==rol&&p.Modulo.Codigo.StartsWith("cfg.")).ToListAsync();
   Check(permisos.Single(p=>p.Modulo.Codigo=="cfg.sedes") is {Consultar:true,Crear:true,Editar:false},"Traslada exactamente los permisos de Sedes");
   var dependencia=permisos.Single(p=>p.Modulo.Codigo=="cfg.dependencias");
   Check(dependencia is {Consultar:true,Crear:false,Editar:true},"Traslada exactamente los permisos de Dependencias");
   Check(await Db.Favoritos.AnyAsync(f=>f.UsuarioId==UsrB&&f.Modulo.Codigo=="cfg.sedes"),"Traslada favoritos al acceso de Configuración");
   await Db.Permisos.Where(p=>p.Id==dependencia.Id).ExecuteUpdateAsync(s=>s.SetProperty(p=>p.Editar,false));
   await Db.Database.ExecuteSqlRawAsync(prueba);
   Check(!await Db.Permisos.AnyAsync(p=>p.Id==dependencia.Id&&p.Editar),"Repetir la migración conserva las revocaciones posteriores");
   await tx.RollbackAsync();
  }
  Db.ChangeTracker.Clear();await Db.Database.ExecuteSqlRawAsync(sql);await Db.Database.ExecuteSqlRawAsync(sql);
  Check(await Db.Sedes.CountAsync()==sedes&&await Db.Dependencias.CountAsync()==dependencias,"El traslado conserva los registros y sus relaciones");
  Check(!await Db.Modulos.AnyAsync(m=>(m.Codigo=="th.sedes"||m.Codigo=="th.dependencias")&&m.Visible),"Sedes y Dependencias dejan de aparecer en Talento Humano");
  // Permisos limitados del rol temporal para comprobar las pantallas y los grupos del menú.
  var cfg=await Db.Modulos.Where(m=>m.Codigo.StartsWith("cfg.")||m.Codigo=="th.empleados").ToListAsync();
  foreach(var modulo in cfg)
  {
   var permiso=await Db.Permisos.SingleOrDefaultAsync(p=>p.RolId==rol&&p.ModuloId==modulo.Id);
   if(permiso==null)Db.Permisos.Add(new(){RolId=rol,ModuloId=modulo.Id,Consultar=true});
   else{permiso.Consultar=true;permiso.Crear=false;permiso.Editar=false;}
  }
  await Db.SaveChangesAsync();
  try
  {
   var respuesta=await B.GetAsync("/Configuracion/Sedes");Check(respuesta.IsSuccessStatusCode,"Sedes se consulta desde Configuración");
   var html=WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());
   foreach(var grupo in new[]{"Acceso y seguridad","Organización institucional","Servicios y comunicación","Plataforma y parámetros","Auditoría y control"})Check(html.Contains(grupo),"Menú de Configuración: "+grupo);
   Check(html.Contains("nav-process-section")&&html.Contains("data-node=\"cfg.menu.organizacion\" open"),"Usa el mismo diseño y abre Organización institucional");
   Check((await B.GetAsync("/Configuracion/Dependencias")).IsSuccessStatusCode,"Dependencias se consulta desde Configuración");
   foreach(var tipo in new[]{"Sedes","Dependencias"})
   {
    var antigua=await B.GetAsync("/TalentoHumano/Catalogos/"+tipo);
    Check(antigua.StatusCode==HttpStatusCode.Redirect&&antigua.Headers.Location!.ToString().StartsWith("/Configuracion/"+tipo),"Enlace antiguo redirige: "+tipo);
   }
   var talento=WebUtility.HtmlDecode(await B.GetStringAsync("/TalentoHumano/Empleados"));
   Check(!talento.Contains("data-code=\"th.sedes\"")&&!talento.Contains("data-code=\"th.dependencias\""),"El menú de Talento Humano no duplica los catálogos");
   var sinPermiso=await A.GetAsync("/Configuracion/Sedes");Check(sinPermiso.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"El traslado no concede acceso a usuarios sin permiso");
   var crear=await B.GetAsync("/Configuracion/Sedes/Registrar");Check(crear.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"Consultar Sedes no permite crear registros");
  }
  finally{await Db.Permisos.Where(p=>p.RolId==rol).ExecuteDeleteAsync();}
 }
}
