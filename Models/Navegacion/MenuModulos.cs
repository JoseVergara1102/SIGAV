namespace Sigav.Models.Navegacion;

public static class MenuModulos
{
 private record Seccion(string Codigo,string Nombre,string Icono,string Descripcion,params string[] Funciones);
 private static readonly Dictionary<string,Seccion[]> Areas=new()
 {
  ["inv"]=
  [
   new("resumen","Resumen y artículos","layout-dashboard","Inicio y consulta integral del catálogo","panel","consulta"),
   new("preparacion","Preparación","package","Artículos y datos de referencia","catalogos"),
   new("abastecimiento","Abastecimiento","shopping-cart","Compras, consignación, presupuesto y proveedores","compras","historico","consignacion","notas","presupuesto","proveedores","solicitudes","proyeccion","reposicion"),
   new("operacion","Operación de bodegas","arrow-left-right","Documentos, existencias y conteos físicos","movimientos","existencias","conteos"),
   new("control","Control y análisis","history","Alertas, ambiente, indicadores y trazabilidad","alertas","ambiental","indicadores","periodos","auditoria","guia")
  ],
  ["con"]=
  [
   new("resumen","Resumen e informes","layout-dashboard","Saldos, libros y estados financieros","panel","reportes"),
   new("operacion","Registro contable","file-text","Comprobantes, facturas, recaudos y pagos","comprobantes","nomina","radian","causacion","pagos","tesoreria","diferidos"),
   new("seguimiento","Cartera, bancos e impuestos","landmark","Saldos por edades, conciliación y retenciones","cartera","bancos","impuestos"),
   new("maestros","Cuentas y catálogos","list-tree","Plan de cuentas, terceros y parámetros","cuentas","terceros","catalogos"),
   new("control","Cierre y control","shield-check","Periodos, integración y trazabilidad","periodos","integracion","auditoria","guia")
  ],
  ["nom"]=
  [
   new("preparacion","Preparación de nómina","sliders-horizontal","Empresa y datos de referencia","empresas","catalogos","parametros","conceptos"),
   new("personas","Personas y contratos","users-round","Vinculación y condiciones laborales","empleados","contratos","talento"),
   new("operacion","Operación","calendar-days","Calendario y captura de novedades","periodos","ausencias","novedades","horas-extras"),
   new("liquidacion","Liquidación","calculator","Reglas, bases y resultados versionados","condiciones","reglas","bases","liquidaciones"),
   new("saldos","Obligaciones y saldos","wallet","Cuotas, movimientos y solicitudes","obligaciones","saldos","vacaciones","prestaciones","retiro"),
   new("salidas","Salidas y conciliación","file-text","Comprobantes, pagos, aportes y contabilidad","comprobantes","pagos","aportes","contabilidad"),
   new("control","Consultas y control","chart-no-axes-combined","Reportes, preparación para producción y guía del sistema","reportes","comparativos","historial","origen-importado","produccion","guia")
  ],
  ["cfg"]=
  [
   new("acceso","Acceso y seguridad","shield-check","Cuentas, roles y autorizaciones","usuarios","roles","permisos","ticketroles","tipos"),
   new("organizacion","Organización institucional","building-2","Datos institucionales, sedes y dependencias","institucion","sedes","dependencias"),
   new("servicios","Servicios y comunicación","users-round","Mesa de servicio y avisos institucionales","tickets","avisos"),
   new("plataforma","Plataforma y parámetros","sliders-horizontal","Módulos y configuración general","modulos","submodulos","parametros"),
   new("control","Auditoría y control","history","Trazabilidad de las operaciones","auditoria")
  ],
  ["th"]=
  [
   new("personas","Personas y vinculación","users","Selección, colaboradores y contratos","candidatos","empleados","organigrama","contratos","retiros"),
   new("laboral","Gestión laboral","calendar-days","Jornadas, ausencias y novedades","turnos","asistencia","ausentismo","vacaciones","novedades","nomina","prestamos","certificados","dimensionamiento"),
   new("desarrollo","Desarrollo y bienestar","users-round","Formación y participación del personal","induccion","formacion","capacitaciones","evaluaciones","bienestar","elecciones","votacion"),
   new("cumplimiento","Seguimiento y cumplimiento","shield-check","Requisitos, alertas y procesos especiales","integral","habilitacion","privilegios","sst","disciplinarios","alertas","vencimientos"),
   new("informacion","Documentación y reportes","folder","Expedientes, informes y manuales","documentos","reportes","documentacion"),
   new("direccion","Dirección de proyectos","chart-no-axes-combined","Reportes que las áreas envían a Dirección","direccion.indicadores"),
   new("administracion","Administración","sliders-horizontal","Cargos y catálogos de personal","cargos","administracion","configuracion")
  ],
  ["cal"]=
  [
   new("procesos","Procesos y documentación","list-tree","Documentos, normas y protocolos","procesos","documentos","normativa","guias","documentacion"),
   new("cumplimiento","Cumplimiento y habilitación","building-2","Estándares y control sanitario","habilitacion","acreditacion","vigilancia","riesgos","continuidad"),
   new("evaluacion","Evaluación y mejora","circle-check","Auditorías, hallazgos e indicadores","pamec","auditorias","hallazgos","mejoramiento","indicadores","reportes"),
   new("paciente","Paciente y experiencia","heart-pulse","Seguridad y atención al usuario","seguridad","pqrsf","humanizacion"),
   new("direccion","Dirección y seguimiento","calendar-days","Compromisos y gestión institucional","integracion","agenda","direccion","cambios","comites","capacitaciones"),
   new("administracion","Administración","sliders-horizontal","Parámetros del sistema de calidad","configuracion","administracion")
  ],
  ["af.mantenimiento"]=Activos(false),
  ["af.biomedica"]=Activos(true)
 };
 private static Seccion[] Activos(bool biomedica)=>
 [
  new("activos","Inventario y activos","package","Equipos, custodia y disposición","inventario","movimientos","salidas","conteos","etiquetas","bajas"),
  new("operacion","Mantenimiento y operación","wrench","Planes, órdenes y solicitudes","mantenimientos","incidencias","delegacion"),
  new("seguridad",biomedica?"Metrología y seguridad":"Inspecciones y seguridad","shield-check",biomedica?"Calibración y tecnovigilancia":"Verificaciones y control técnico","controles","tecnovigilancia","verificacion"),
  new("recursos","Recursos y proveedores","users-round","Repuestos, contratos y formación","repuestos","contratos","capacitaciones"),
  new("informacion","Informes y documentación","chart-no-axes-combined","Indicadores y evidencias de los activos","reportes","documentos","documentacion","renovacion"),
  new("administracion","Administración","sliders-horizontal","Catálogos e importación de inventario","catalogos","importacion","administracion")
 ];
 private static readonly Dictionary<string,string> Nombres=new()
 {
  ["dashboard"]="Vista general",["portal"]="Mi portal",["empleados"]="Colaboradores y hojas de vida",
  ["formacion"]="Formación y competencias",["asistencia"]="Asistencia y horarios",["documentacion"]="Guía del módulo",
  ["th.administracion"]="Administración de registros",["cal.configuracion"]="Configuración de Calidad",
  ["humanizacion"]="Humanización y experiencia",["capacitaciones"]="Capacitaciones",["importacion"]="Importar inventario",
  ["movimientos"]="Custodia y traslados",["mantenimientos"]="Planes y órdenes de mantenimiento",
  ["controles"]="Inspecciones y controles",["af.biomedica.controles"]="Calibración y metrología",
  ["catalogos"]="Catálogos del área",["bajas"]="Bajas y disposición final"
 };

 /// <summary>Icono del menú: si el área conserva uno genérico, usa el que la distingue de las demás.</summary>
 public static string Icono(Modulo m)=>m.Icono is not ("folder" or "package")?m.Icono:m.Codigo switch{"af.sistemas"=>"panels-top-left","af.mantenimiento"=>"wrench","af.biomedica"=>"heart-pulse","af"=>"building-2",_=>m.Icono};

 // Solo reorganiza nodos que la navegación ya autorizó para el usuario.
 public static List<NodoMenu> Organizar(List<NodoMenu> nodos,string? raiz=null)
 {
  if(raiz=="af.sistemas")return MenuSistemas.Organizar(nodos,true);
  if(raiz!=null&&Areas.TryGetValue(raiz,out var secciones))return Agrupar(nodos,raiz,secciones);
  return nodos.Select(n=>
  {
   if(n.Modulo.Codigo=="af.sistemas")return MenuSistemas.Organizar([n])[0];
   if(Areas.TryGetValue(n.Modulo.Codigo,out var grupos))return new NodoMenu{Modulo=n.Modulo,NombrePresentacion=n.Modulo.Codigo=="cfg"?"Usuarios, roles y configuración":n.NombrePresentacion,PuedeAbrir=n.PuedeAbrir,Seleccionado=n.Seleccionado,Hijos=Agrupar(n.Hijos,n.Modulo.Codigo,grupos)};
   if(n.Hijos.Count==0)return n;
   return new NodoMenu{Modulo=n.Modulo,NombrePresentacion=n.NombrePresentacion,PuedeAbrir=n.PuedeAbrir,Seleccionado=n.Seleccionado,Hijos=Organizar(n.Hijos)};
  }).ToList();
 }
 private static List<NodoMenu> Agrupar(List<NodoMenu> nodos,string raiz,Seccion[] secciones)
 {
  var funciones=nodos.SelectMany(n=>n.Descendientes).Where(n=>n.PuedeAbrir||n.Hijos.Count==0&&!n.Modulo.Codigo.StartsWith(raiz+".nav.")).ToList();
  var pendientes=new HashSet<NodoMenu>(funciones);
  var resultado=new List<NodoMenu>();
  // El inicio del área queda arriba; Inventario y Contabilidad ya lo muestran en su primer grupo.
  foreach(var codigo in raiz=="nom"?new[]{"panel"}:["dashboard","portal"])
   foreach(var nodo in funciones.Where(n=>n.Modulo.Codigo==raiz+"."+codigo)){resultado.Add(Enlace(nodo,raiz));pendientes.Remove(nodo);}
  foreach(var seccion in secciones)
  {
   var hijos=seccion.Funciones.SelectMany(c=>funciones.Where(n=>n.Modulo.Codigo==raiz+"."+c)).ToList();
   if(hijos.Count==0)continue;
   foreach(var hijo in hijos)pendientes.Remove(hijo);
   resultado.Add(Grupo(raiz,seccion,hijos));
  }
  if(pendientes.Count>0)resultado.Add(Grupo(raiz,new("otros","Otras funciones","ellipsis","Más herramientas del área"),funciones.Where(pendientes.Contains).ToList()));
  return resultado;
 }
 private static NodoMenu Grupo(string raiz,Seccion seccion,List<NodoMenu> hijos)=>new()
 {
  EsSeccion=true,Modulo=new(){Codigo=raiz+".menu."+seccion.Codigo,Nombre=seccion.Nombre,Icono=seccion.Icono,Descripcion=seccion.Descripcion,Implementado=true},
  Hijos=hijos.Select(n=>Enlace(n,raiz)).ToList()
 };
 private static NodoMenu Enlace(NodoMenu nodo,string raiz)=>new()
 {
  Modulo=nodo.Modulo,PuedeAbrir=nodo.PuedeAbrir,Seleccionado=nodo.Seleccionado,
  NombrePresentacion=Nombres.GetValueOrDefault(nodo.Modulo.Codigo,Nombres.GetValueOrDefault(nodo.Modulo.Codigo.StartsWith(raiz+".")?nodo.Modulo.Codigo[(raiz.Length+1)..]:"",nodo.Nombre))
 };
}
