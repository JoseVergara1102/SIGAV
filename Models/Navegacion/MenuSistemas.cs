namespace Sigav.Models.Navegacion;

public static class MenuSistemas
{
 private record Seccion(string Codigo,string Nombre,string Icono,string Descripcion,string[] Funciones);
 private static readonly Seccion[] Secciones=
 [
  new("activos","Inventario y activos","package","Equipos, accesorios y movimientos",["inventario","movimientos","salidas","conteos","etiquetas","bajas"]),
  new("soporte","Soporte técnico","settings","Atención y mantenimiento",["incidencias","mantenimientos","delegacion","controles","repuestos","contratos","capacitaciones"]),
  new("seguridad","Seguridad y continuidad","shield-check","Software y protección de la información",["licencias","backups","tecnovigilancia","verificacion"]),
  new("planeacion","Planeación y control","calendar-days","Planes, tareas y seguimiento",["plan","gestion","control","revision","cierres","renovacion"]),
  new("informacion","Reportes y documentación","chart-no-axes-combined","Indicadores, archivos y guías",["reportes","documentos","documentacion"]),
  new("administracion","Administración","sliders-horizontal","Catálogos y carga de información",["catalogos","importacion","administracion"])
 ];
 private static readonly Dictionary<string,string> Nombres=new()
 {
  ["inventario"]="Equipos y hojas de vida",["movimientos"]="Asignaciones y traslados",["salidas"]="Salidas a proveedores",
  ["conteos"]="Inventario físico",["etiquetas"]="Etiquetas de activos",["bajas"]="Bajas de equipos y accesorios",
  ["incidencias"]="Incidencias y soporte",["mantenimientos"]="Mantenimientos",["delegacion"]="Asignación de tareas",
  ["licencias"]="Software y licencias",["backups"]="Copias de seguridad",["plan"]="Plan de trabajo",
  ["gestion"]="Gestión de la información",["control"]="Control y seguimiento",["revision"]="Revisión del trabajo técnico",
  ["reportes"]="Reportes e indicadores",["documentos"]="Documentos de equipos",["documentacion"]="Guía del módulo",
  ["catalogos"]="Catálogos de Sistemas",["importacion"]="Importar inventario",["administracion"]="Administración de registros"
 };

 // Recibe exclusivamente el árbol ya filtrado por permisos; no crea accesos nuevos.
 public static List<NodoMenu> Organizar(List<NodoMenu> nodos,bool raizSistemas=false)=>raizSistemas?Agrupar(nodos):nodos.Select(n=>n.Modulo.Codigo=="af.sistemas"
  ?new NodoMenu{Modulo=n.Modulo,Seleccionado=n.Seleccionado,PuedeAbrir=n.PuedeAbrir,Hijos=Agrupar(n.Hijos)}
  :n.Hijos.Any(h=>h.Descendientes.Any(d=>d.Modulo.Codigo=="af.sistemas"))
   ?new NodoMenu{Modulo=n.Modulo,Seleccionado=n.Seleccionado,PuedeAbrir=n.PuedeAbrir,Hijos=Organizar(n.Hijos)}:n).ToList();

 private static List<NodoMenu> Agrupar(List<NodoMenu> nodos)
 {
  var configuracion=nodos.Where(n=>n.Modulo.Codigo=="cfg").ToList();
  nodos=nodos.Except(configuracion).ToList();
  var funciones=nodos.SelectMany(n=>n.Descendientes).Where(n=>n.PuedeAbrir||n.Hijos.Count==0).ToList();
  var pendientes=new HashSet<NodoMenu>(funciones);
  var resultado=new List<NodoMenu>();
  foreach(var seccion in Secciones)
  {
   var hijos=seccion.Funciones.SelectMany(c=>funciones.Where(n=>n.Modulo.Codigo=="af.sistemas."+c)).ToList();
   if(hijos.Count==0)continue;
   foreach(var hijo in hijos)pendientes.Remove(hijo);
   resultado.Add(Grupo(seccion,hijos));
  }
  if(pendientes.Count>0)resultado.Add(Grupo(new("otros","Otras funciones","folder","Más herramientas de Sistemas",[]),funciones.Where(pendientes.Contains).ToList()));
  foreach(var nodo in MenuModulos.Organizar(configuracion)){nodo.NombrePresentacion="Usuarios, roles y configuración";resultado.Insert(0,nodo);}
  return resultado;
 }
 private static NodoMenu Grupo(Seccion seccion,List<NodoMenu> hijos)=>new()
 {
  EsSeccion=true,
  Modulo=new(){Codigo="af.sistemas.menu."+seccion.Codigo,Nombre=seccion.Nombre,Descripcion=seccion.Descripcion,Icono=seccion.Icono,Implementado=true},
  Hijos=hijos.Select(n=>new NodoMenu{Modulo=n.Modulo,Seleccionado=n.Seleccionado,PuedeAbrir=n.PuedeAbrir,NombrePresentacion=n.Modulo.Codigo.StartsWith("af.sistemas.")?Nombres.GetValueOrDefault(n.Modulo.Codigo["af.sistemas.".Length..],n.Modulo.Nombre):n.Modulo.Nombre}).ToList()
 };
}
