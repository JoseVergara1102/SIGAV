using Sigav.Models.Navegacion;
using System.Text.RegularExpressions;
public partial class EscenarioAf
{
 public async Task MenuSistemas()
 {
  NodoMenu Funcion(int id,string codigo,bool actual=false)=>new(){Modulo=new(){Id=id,Codigo="af.sistemas."+codigo,Nombre=codigo,Implementado=true,Controlador=codigo,Accion="Index",Area="ActivoFijo"},PuedeAbrir=true,Seleccionado=actual};
  var inventario=Funcion(1,"inventario",true);var documento=Funcion(2,"documentacion");var plan=Funcion(3,"plan");documento.Hijos.Add(plan);
  var otro=Funcion(4,"personalizado");var sistemas=new NodoMenu{Modulo=new(){Codigo="af.sistemas"},Hijos=[documento,inventario,otro]};
  var origen=new List<NodoMenu>{sistemas};var organizado=Sigav.Models.Navegacion.MenuSistemas.Organizar(origen).Single();
  var enlaces=organizado.Descendientes.Where(n=>n.PuedeAbrir).ToList();
  Check(enlaces.Select(n=>n.Modulo.Id).Order().SequenceEqual(new[]{1,2,3,4}),"Reorganizar conserva cada acceso autorizado una sola vez");
  Check(organizado.Hijos.All(n=>n.Hijos.Count>0),"No muestra categorías vacías");
  Check(organizado.Hijos.Single(n=>n.Modulo.Codigo.EndsWith(".activos")).Expandido,"Abre la categoría del proceso actual");
  Check(documento.Hijos.Single()==plan&&sistemas.Hijos.Count==3,"Conserva el árbol original para permisos y rutas");
  Check(organizado.Hijos.Single(n=>n.Modulo.Codigo.EndsWith(".planeacion")).Hijos.Single().Modulo.Id==plan.Modulo.Id,"Plan de trabajo accesible en Planeación y control");
  var externa=new NodoMenu{Modulo=new(){Codigo="af.biomedica"},Hijos=[inventario]};
  Check(ReferenceEquals(Sigav.Models.Navegacion.MenuSistemas.Organizar([externa])[0],externa),"No reorganiza otras especialidades");
  Check(Sigav.Models.Navegacion.MenuSistemas.Organizar([],true).Count==0,"Sin permisos no agrega funciones");
  await Preparar();
  var html=await Get("/ActivoFijo/Sistemas");
  foreach(var grupo in new[]{"Inventario y activos","Mantenimiento y soporte","Software y seguridad","Planeación e indicadores","Formatos e informes","Compras y administración"})Check(html.Contains(grupo),"Menú renderiza "+grupo);
  Check(html.Contains("Bajas de equipos y accesorios")&&html.Contains("nav-section-caption"),"Nombres claros y descripciones de los grupos");
  var inventarioHtml=await Get("/ActivoFijo/Equipos");
  Check(Regex.IsMatch(inventarioHtml,"<details[^>]*has-current[^>]*data-node=\"af.sistemas.menu.activos\"[^>]*open"),"La categoría actual queda expandida en el HTML");
  Check(inventarioHtml.Contains("/ActivoFijo/Bajas")&&inventarioHtml.Contains("/ActivoFijo/Equipos"),"Mantiene los destinos de las funciones");
  var denegado=await B.GetAsync("/ActivoFijo/Sistemas");Check(denegado.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.Redirect,"Conserva la restricción de acceso a Sistemas");
 }
}
