using System.Text.RegularExpressions;
using System.Net;
using Microsoft.EntityFrameworkCore;
public partial class EscenarioAf
{
 // La cuenta temporal toma cada rol institucional; los roles y sus permisos solo se consultan.
 public async Task IngresoRoles()
 {
  await Preparar();
  // Identificaciones válidas para el formulario de usuarios.
  await Db.Usuarios.Where(u=>u.idCliente==Usr||u.idCliente==UsrB).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.numeroIdentificacion,u=>u.numeroIdentificacion.Replace("_","-")));
  async Task<HttpClient> Entrar(string rol)
  {
   var idRol=await Db.Roles.Where(r=>r.nombre==rol).Select(r=>r.idRol).SingleAsync();await Db.Usuarios.Where(u=>u.idCliente==UsrB).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,idRol));
   var c=Cliente();var r=await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},c,"/Cuenta/Login");if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception("Ingreso "+rol);return c;
  }
  async Task<(string Ruta,string Html)> Seguir(HttpClient c,string ruta)
  {
   for(var n=0;n<6;n++){var r=await c.GetAsync(ruta);if(r.StatusCode==HttpStatusCode.Redirect){ruta=r.Headers.Location!.ToString();continue;}if(r.StatusCode!=HttpStatusCode.OK)throw new Exception(ruta+" "+r.StatusCode);return(ruta,WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));}
   throw new Exception("Redirección sin fin: "+ruta);
  }
  async Task<string> HuellaAdministrador()=>string.Join("|",(await Db.Permisos.AsNoTracking().Where(p=>p.Rol.nombre=="Administrador").OrderBy(p=>p.Id).ToListAsync()).Select(p=>p.ModuloId+":"+V(p.Version)));
  foreach(var (rol,modulo,destino) in new[]{
   ("Administrador","af","/ActivoFijo/Sistemas"),("Sistemas","af","/ActivoFijo/Sistemas"),("Coordinador de Sistemas","af","/ActivoFijo/Sistemas"),("Auxiliar de Sistemas","af","/ActivoFijo/Sistemas"),
   ("Mantenimiento","af","/ActivoFijo/Mantenimiento"),("Biomédica","af","/ActivoFijo/Biomedica"),
   ("Calidad","cal","/Calidad/Panel"),("Talento Humano","th","/TalentoHumano/Panel"),("Administrador","tk","/Tickets/Panel")})
  {
   var c=await Entrar(rol);var (ruta,html)=await Seguir(c,"/Home/Abrir?modulo="+modulo);
   if(ruta.Trim((char)47).Split((char)47).Length==1)ruta+="/Panel"; // Ruta corta del panel del área.
   Check(ruta==destino,$"{rol} entra a {modulo} en {destino} (obtuvo {ruta})");
   if(modulo!="af")continue;
   Check(!html.Contains("data-code=\"af.dashboard\""),rol+": el menú no muestra el dashboard de Activo fijo");
   Check((await Seguir(c,"/ActivoFijo/Panel")).Ruta==destino,rol+": el enlace anterior abre su propio panel");
   var idCoordinador=await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync();var administra=rol is "Administrador" or "Coordinador de Sistemas";
   Check(html.Contains("accesosConfiguracion")==administra&&html.Contains("data-code=\"cfg.usuarios\"")==administra,rol+(administra?": usuarios y roles visibles en Sistemas":": sin permisos no se muestra Configuración"));
   var usuarios=await c.GetAsync("/Configuracion/Usuarios");
   Check(administra?usuarios.StatusCode==HttpStatusCode.OK:usuarios.StatusCode!=HttpStatusCode.OK,rol+(administra?": abre Usuarios":": no abre Usuarios"));
   if(administra){var pagina=WebUtility.HtmlDecode(await usuarios.Content.ReadAsStringAsync());Check(pagina.Contains("data-module=\"af\"")&&pagina.Contains("Usuarios, roles y configuración"),"Usuarios se abre dentro de Activo fijo");Check(await Db.Modulos.Where(m=>m.Codigo=="cfg"||m.Codigo=="af.sistemas"||m.Codigo=="af.mantenimiento"||m.Codigo=="af.biomedica").Select(m=>m.PadreId).Distinct().CountAsync()==1&&!Regex.IsMatch(html,"data-node=\"af\\.sistemas\"(?:(?!</details>).)*data-node=\"cfg\"",RegexOptions.Singleline)&&html.Contains("data-node=\"cfg\""),rol+": Configuración al mismo nivel de Sistemas, Mantenimiento y Biomédica");var opciones=Regex.Matches(Regex.Match(html,"<div class=\"module-switch-list\">(.*?)</div>",RegexOptions.Singleline).Groups[1].Value,"</svg>\\s*<span>([^<]+)</span>").Select(m=>m.Groups[1].Value).ToList();Check(opciones.Count>1&&opciones[0]=="Inicio"&&opciones.Skip(1).SequenceEqual(opciones.Skip(1).Order(StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("es-CO"),true))),rol+": módulos de la A a la Z después de Inicio: "+string.Join(", ",opciones));
    if(rol!="Administrador")
    {
     foreach(var p in new[]{"Usuarios/Registrar","Roles","Roles/Registrar","Permisos","Institucion","Parametros","Sedes","Dependencias","MesaServicio","AccesosTickets","Auditoria"})Check((await c.GetAsync("/Configuracion/"+p)).StatusCode==HttpStatusCode.OK,rol+": abre "+p);
     Check((await c.GetAsync("/Configuracion/Roles/Editar/1")).StatusCode!=HttpStatusCode.OK,rol+": modificar roles sigue reservado al Administrador");
     var alta=WebUtility.HtmlDecode(await c.GetStringAsync("/Configuracion/Usuarios/Registrar"));Check(alta.Contains(">Biomédica</option>")&&!alta.Contains(">Administrador</option>"),rol+": crea cuentas sin poder asignar el rol Administrador");
     // Usr es la otra cuenta temporal (rol Sistemas). Los intentos sobre admin llevan una versión inválida para no poder alterarla.
     var adminId=await Db.Usuarios.Where(u=>u.usuario=="admin").Select(u=>u.idCliente).SingleAsync();var rolAdmin=await Db.Roles.Where(r=>r.nombre=="Administrador").Select(r=>r.idRol).SingleAsync();
     bool Negado(HttpResponseMessage r)=>r.StatusCode==HttpStatusCode.Forbidden||r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado");
     async Task<Dictionary<string,string>> Ficha(int id){var f=await c.GetStringAsync("/Configuracion/Usuarios/Editar/"+id);var u=await Db.Usuarios.AsNoTracking().SingleAsync(u=>u.idCliente==id);return new(){["idCliente"]=id.ToString(),["Version"]=Input(f,"Version"),["usuario"]=u.usuario,["nombre"]=u.nombre!,["idTipoIdentificacion"]=u.idTipoIdentificacion.ToString(),["numeroIdentificacion"]=u.numeroIdentificacion,["idRol"]=u.idRol.ToString(),["estado"]=u.estado?"true":"false"};}
     var datos=await Ficha(Usr);datos["nombre"]=Prefix+" editado";await Redirect(await Post("/Configuracion/Usuarios/Editar",datos,c),rol+": edita una cuenta existente");
     Check(await Db.Usuarios.AnyAsync(u=>u.idCliente==Usr&&u.nombre==Prefix+" editado"),rol+": el cambio queda guardado");
     datos=await Ficha(Usr);datos["estado"]="false";await Redirect(await Post("/Configuracion/Usuarios/Editar",datos,c),rol+": desactiva una cuenta");Check(!await Db.Usuarios.Where(u=>u.idCliente==Usr).Select(u=>u.estado).SingleAsync(),rol+": la cuenta queda inactiva");
     var lista=await c.GetStringAsync("/Configuracion/Usuarios?q="+Usuario);var fila=Regex.Match(lista,"name=\"id\" value=\""+Usr+"\"/?>\\s*<input type=\"hidden\" name=\"version\" value=\"([^\"]+)\"").Groups[1].Value;
     await Redirect(await Post("/Configuracion/Usuarios/Estado",new(){["id"]=Usr.ToString(),["version"]=fila,["habilitar"]="true"},c),rol+": usa el botón Habilitar");Check(await Db.Usuarios.Where(u=>u.idCliente==Usr).Select(u=>u.estado).SingleAsync(),rol+": la cuenta vuelve a estar activa");
     datos=await Ficha(Usr);datos["idRol"]=rolAdmin.ToString();var motivo=WebUtility.HtmlDecode(await (await Post("/Configuracion/Usuarios/Editar",datos,c)).Content.ReadAsStringAsync());Check(motivo.Contains("Solo un administrador puede asignar")&&await Db.Usuarios.Where(u=>u.idCliente==Usr).Select(u=>u.idRol).SingleAsync()!=rolAdmin,rol+": no asciende a nadie a Administrador");
     var propia=await Ficha(UsrB);propia["idRol"]=(await Db.Usuarios.Where(u=>u.idCliente==Usr).Select(u=>u.idRol).SingleAsync()).ToString();motivo=WebUtility.HtmlDecode(await (await Post("/Configuracion/Usuarios/Editar",propia,c)).Content.ReadAsStringAsync());Check(motivo.Contains("cambiar tu propio rol")&&await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync()==idCoordinador,rol+": no cambia su propio rol");
     propia=await Ficha(UsrB);propia["estado"]="false";motivo=WebUtility.HtmlDecode(await (await Post("/Configuracion/Usuarios/Editar",propia,c)).Content.ReadAsStringAsync());Check(motivo.Contains("No puedes desactivar tu propia cuenta")&&await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.estado).SingleAsync(),rol+": no desactiva su propia cuenta");
     Check(Negado(await c.GetAsync("/Configuracion/Usuarios/Editar/"+adminId)),rol+": no abre la ficha de un Administrador");
     Check(Negado(await Post("/Configuracion/Usuarios/Estado",new(){["id"]=adminId.ToString(),["version"]="invalida",["habilitar"]="false"},c)),rol+": no inhabilita a un Administrador");
     Check(Negado(await Post("/Configuracion/Usuarios/Editar",new(){["idCliente"]=adminId.ToString(),["Version"]="invalida",["usuario"]="admin",["nombre"]="x",["idTipoIdentificacion"]="1",["numeroIdentificacion"]="1",["idRol"]="1",["estado"]="false"},c)),rol+": no edita a un Administrador");
     Check(Negado(await c.GetAsync("/Configuracion/Usuarios/Eliminar/"+Usr)),rol+": eliminar cuentas sigue reservado al Administrador");
     Check(WebUtility.HtmlDecode(await c.GetStringAsync("/Configuracion/Usuarios?q=admin")).Contains("Solo Administrador"),rol+": la lista señala las cuentas reservadas");
     // Envíos incompletos a propósito: si faltara la protección serían rechazados por datos, nunca aplicados.
     var antes=await HuellaAdministrador();var idModulo=await Db.Modulos.Where(m=>m.Codigo=="cfg.permisos").Select(m=>m.Id).SingleAsync();
     Check(Negado(await Post("/Configuracion/Permisos/GuardarAccesos",new(){["RolId"]=rolAdmin.ToString()},c)),rol+": no cambia los módulos del rol Administrador");
     Check(Negado(await c.GetAsync($"/Configuracion/Permisos/Editar?rolId={rolAdmin}&moduloId={idModulo}")),rol+": no abre los permisos del rol Administrador para editar");
     Check(Negado(await Post("/Configuracion/Permisos/Editar",new(){["RolId"]=rolAdmin.ToString(),["ModuloId"]=idModulo.ToString(),["Version"]="invalida",["Consultar"]="false"},c)),rol+": no retira permisos al rol Administrador");
     Check(Negado(await Post("/Configuracion/AccesosTickets/Guardar",new(){["RolId"]=rolAdmin.ToString()},c)),rol+": no cambia los accesos de tickets del rol Administrador");
     Check(antes==await HuellaAdministrador(),"Los permisos del rol Administrador quedan intactos");
     var solo=WebUtility.HtmlDecode(await c.GetStringAsync("/Configuracion/Permisos?rolId="+rolAdmin));Check(solo.Contains(Sigav.Security.RolProtegido.Mensaje)&&!solo.Contains("Guardar accesos")&&!solo.Contains("Editar acciones"),rol+": consulta el rol Administrador en solo lectura");
     var otroId=await Db.Roles.Where(r=>r.nombre==Prefix).Select(r=>r.idRol).SingleAsync();Check(!(await c.GetStringAsync("/Configuracion/AccesosTickets?rolId="+rolAdmin)).Contains("Guardar accesos del rol")&&(await c.GetStringAsync("/Configuracion/AccesosTickets?rolId="+otroId)).Contains("Guardar accesos del rol"),rol+": accesos de tickets del Administrador en solo lectura");
     var otro=await Db.Roles.Where(r=>r.nombre==Prefix).Select(r=>r.idRol).SingleAsync();
     await Redirect(await Post("/Configuracion/Permisos/Editar",new(){["RolId"]=otro.ToString(),["ModuloId"]=idModulo.ToString(),["Version"]="",["Consultar"]="true"},c),rol+": sigue asignando permisos a otros roles");
     Check(await Db.Permisos.AnyAsync(p=>p.RolId==otro&&p.ModuloId==idModulo&&p.Consultar),rol+": el permiso del otro rol queda guardado");await Db.Permisos.Where(p=>p.RolId==otro).ExecuteDeleteAsync();
     continue;
    }
    var mio=await Db.Roles.Where(r=>r.nombre=="Administrador").Select(r=>r.idRol).SingleAsync();Check((await c.GetStringAsync("/Configuracion/Permisos?rolId="+mio)).Contains("Guardar accesos"),"El Administrador conserva la edición de su rol");
    foreach(var area in new[]{"Mantenimiento","Biomedica"})Check((await Seguir(c,"/ActivoFijo/"+area)).Ruta=="/ActivoFijo/"+area,"Administrador conserva el acceso a "+area);
    var carpeta=Path.Combine(Root,"artifacts","ingreso-roles");Directory.CreateDirectory(carpeta);await File.WriteAllTextAsync(Path.Combine(carpeta,"sistemas.html"),html);}
  }
  // Rol propio con una sola área de Activo fijo.
  var propio=await Db.Roles.SingleAsync(r=>r.nombre==Prefix);var af=await Db.Modulos.SingleAsync(m=>m.Codigo=="af.biomedica");
  var permiso=new Sigav.Models.Navegacion.PermisoRol{RolId=propio.idRol,ModuloId=af.Id,Consultar=true};Db.Permisos.Add(permiso);await Db.SaveChangesAsync();
  try{Check((await Seguir(await Entrar(Prefix),"/Home/Abrir?modulo=af")).Ruta=="/ActivoFijo/Biomedica","Un rol nuevo entra al panel de la única área que tiene autorizada");}
  finally{await Db.Permisos.Where(p=>p.RolId==propio.idRol).ExecuteDeleteAsync();await Db.Usuarios.Where(u=>u.idCliente==UsrB).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,propio.idRol));}
 }
}
