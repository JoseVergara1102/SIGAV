using Microsoft.EntityFrameworkCore;
using Sigav.Models.Navegacion;
using System.Net;
using System.Text.RegularExpressions;
public partial class EscenarioAf
{
 public async Task MenusModulos()
 {
  foreach(var raiz in new[]{"th","cal","af.mantenimiento","af.biomedica","af.sistemas"})
  {
   var codigo=raiz=="th"?"empleados":raiz=="cal"?"procesos":"inventario";
   var actual=new NodoMenu{Modulo=new(){Id=1,Codigo=raiz+"."+codigo,Nombre="Proceso",Controlador="Proceso",Accion="Index",Implementado=true},PuedeAbrir=true,Seleccionado=true};
   var personalizado=new NodoMenu{Modulo=new(){Id=2,Codigo=raiz+".personalizado",Nombre="Función personalizada",Controlador="Otra",Accion="Index",Implementado=true},PuedeAbrir=true};
   var contenedor=new NodoMenu{Modulo=new(){Codigo=raiz+".nav.anterior"},Hijos=[actual,personalizado]};
   var organizado=Sigav.Models.Navegacion.MenuModulos.Organizar([contenedor],raiz);
   var enlaces=organizado.SelectMany(n=>n.Descendientes).Where(n=>n.PuedeAbrir).ToList();
   Check(enlaces.Select(n=>n.Modulo.Id).Order().SequenceEqual(new[]{1,2}),raiz+": conserva funciones autorizadas y personalizadas sin duplicados");
   Check(organizado.Where(n=>n.EsSeccion).All(n=>n.Hijos.Count>0),raiz+": no agrega grupos vacíos");
   Check(organizado.Single(n=>n.Descendientes.Any(h=>h.Seleccionado)).Expandido,raiz+": conserva selección y expansión");
   Check(contenedor.Hijos.Count==2&&actual.Modulo.Nombre=="Proceso",raiz+": conserva catálogo y jerarquía de permisos");
   Check(Sigav.Models.Navegacion.MenuModulos.Organizar([],raiz).Count==0,raiz+": sin permisos no crea funciones");
  }
  await Preparar();
  var rol=await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync();
  var modulos=await Db.Modulos.AsNoTracking().Where(m=>m.Codigo=="th"||m.Codigo.StartsWith("th.")||m.Codigo=="cal"||m.Codigo.StartsWith("cal.")||m.Codigo=="af"||m.Codigo.StartsWith("af.")).ToListAsync();
  // Con acceso a todo, cada función del área tiene su grupo, una sola vez, y ningún grupo se vuelve interminable ni queda con una sola opción.
  foreach(var raiz in new[]{"th","cal","af.mantenimiento","af.biomedica","af.sistemas"})
  {
   var funciones=modulos.Where(m=>m.Codigo.StartsWith(raiz+".")&&m.Controlador!=null).ToList();
   var menu=Sigav.Models.Navegacion.MenuModulos.Organizar(funciones.Select(m=>new NodoMenu{Modulo=m,PuedeAbrir=true}).ToList(),raiz);
   var sueltas=menu.Where(n=>n.Modulo.Codigo.EndsWith(".menu.otros")).SelectMany(n=>n.Hijos).Select(n=>n.Modulo.Codigo).ToList();
   Check(sueltas.Count==0,raiz+": ninguna función queda sin grupo "+string.Join(", ",sueltas));
   Check(menu.SelectMany(n=>n.Descendientes).Where(n=>n.PuedeAbrir).Select(n=>n.Modulo.Id).Order().SequenceEqual(funciones.Select(m=>m.Id).Order()),raiz+": están todas las funciones, sin repetir");
   Check(menu.Where(n=>n.EsSeccion).All(n=>n.Hijos.Count(h=>h.Modulo.Visible) is >=2 and <=6),raiz+": grupos de dos a seis opciones");
  }
  Db.Permisos.AddRange(modulos.Select(m=>new PermisoRol{RolId=rol,ModuloId=m.Id,Consultar=true}));await Db.SaveChangesAsync();
  try
  {
   foreach(var (ruta,raiz,seccion) in new[]{
    ("/TalentoHumano/Empleados","th","personas"),
    ("/Calidad/Procesos","cal","procesos"),
    ("/ActivoFijo/EquiposMantenimiento","af.mantenimiento","activos"),
    ("/ActivoFijo/EquiposBiomedica","af.biomedica","activos"),
    ("/ActivoFijo/Equipos","af.sistemas","activos")})
   {
    var respuesta=await B.GetAsync(ruta);Check(respuesta.IsSuccessStatusCode,"Página operativa: "+ruta);
    var html=WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());
    Check(html.Contains("nav-process-section")&&html.Contains("nav-section-caption"),raiz+": aplica el diseño de secciones");
    Check(Regex.IsMatch(html,"<details[^>]*has-current[^>]*data-node=\""+Regex.Escape(raiz+".menu."+seccion)+"\"[^>]*open"),raiz+": abre el grupo de la página actual");
    Check(html.Contains("id=\"moduleSearch\"")&&html.Contains("navPaneFavorites"),raiz+": conserva búsqueda y favoritos");
    var codigos=Regex.Matches(html,"<li class=\"nav-node\"[^>]*data-code=\"([^\"]+)\"").Select(m=>m.Groups[1].Value).ToList();
    Check(codigos.Distinct().Count()==codigos.Count,raiz+": menú sin funciones duplicadas");
   }
  }
  finally{await Db.Permisos.Where(p=>p.RolId==rol).ExecuteDeleteAsync();}
 }
}
