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
   new("operacion","Operación","calendar-days","Calendario y captura de novedades","periodos","ausencias","captura","novedades","horas-extras"),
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
  // Sigue el recorrido del colaborador: quién es, cómo entra y sale, cuándo trabaja, cuánto gana, cómo crece y qué se controla.
  ["th"]=
  [
   new("personas","Colaboradores","users","Hojas de vida, documentos y estructura","empleados","documentos","certificados","organigrama","cargos","dependencias","sedes"),
   new("vinculacion","Ingreso, contratos y retiro","file-text","De la selección al paz y salvo","candidatos","contratos","induccion","retiros"),
   new("jornada","Turnos y ausencias","calendar-days","Programación, asistencia y permisos","turnos","asistencia","novedades","vacaciones","ausentismo","dimensionamiento"),
   new("compensacion","Salarios y nómina","wallet","Salarios, novedades de pago y préstamos","salarios","nomina","prestamos"),
   new("desarrollo","Formación y desempeño","badge-check","Capacitación, cursos y evaluaciones","formacion","capacitaciones","evaluaciones"),
   new("bienestar","Bienestar y participación","heart-pulse","Salud en el trabajo, actividades y votaciones","sst","bienestar","comunicaciones","elecciones","votacion"),
   new("cumplimiento","Habilitación y cumplimiento","shield-check","Requisitos, vigencias y disciplina","habilitacion","privilegios","vencimientos","disciplinarios"),
   new("seguimiento","Seguimiento y reportes","chart-no-axes-combined","Alertas, compromisos e indicadores","alertas","integral","reportes","direccion.indicadores"),
   new("administracion","Administración y ayuda","sliders-horizontal","Corrección de registros y guía","administracion","configuracion","documentacion")
  ],
  // Primero lo que se consulta y diligencia a diario; al final, la administración.
  ["cal"]=
  [
   new("procesos","Documentos y formatos","file-text","Procesos, formatos, normas y protocolos","documentos","formatos","procesos","normativa","guias"),
   new("cumplimiento","Habilitación y acreditación","building-2","Estándares, PAMEC y control sanitario","habilitacion","acreditacion","pamec","vigilancia"),
   new("evaluacion","Auditoría y mejora","circle-check","Auditorías, hallazgos, planes y cambios","auditorias","hallazgos","mejoramiento","cambios"),
   new("paciente","Paciente y riesgos","heart-pulse","Seguridad, atención al usuario y continuidad","seguridad","pqrsf","humanizacion","riesgos","continuidad"),
   new("seguimiento","Indicadores e informes","chart-no-axes-combined","Resultados y control integrado","tablero","indicadores","reportes","integracion"),
   new("direccion","Comités y compromisos","calendar-days","Agenda, comités, capacitaciones y dirección","agenda","comites","capacitaciones","direccion"),
   new("administracion","Administración y ayuda","sliders-horizontal","Parámetros y guía del módulo","configuracion","administracion","documentacion")
  ],
  ["af.mantenimiento"]=Activos(false),
  ["af.biomedica"]=Activos(true)
 };
 // Biomédica, Mantenimiento y Sistemas comparten el orden: activos, trabajo técnico, compras, información y administración.
 private static Seccion[] Activos(bool biomedica)=>
 [
  new("activos","Inventario y activos","package","Equipos, custodia y disposición","inventario","movimientos","salidas","conteos","etiquetas","bajas"),
  biomedica
   ?new("operacion","Mantenimiento y soporte","wrench","Solicitudes, planes y órdenes","incidencias","mantenimientos","delegacion")
   :new("operacion","Mantenimiento y soporte","wrench","Solicitudes, planes, órdenes e inspecciones","incidencias","mantenimientos","delegacion","controles","tecnovigilancia","verificacion"),
  ..biomedica?new[]{new Seccion("seguridad","Metrología y seguridad","shield-check","Calibración y tecnovigilancia","controles","tecnovigilancia","verificacion")}:[],
  new("recursos","Compras y recursos","shopping-cart","Compras, repuestos, contratos y formación","compras","repuestos","contratos","capacitaciones"),
  new("informacion","Formatos e informes","file-text","Formatos, documentos y resultados","formatos","documentos","reportes","documentacion","renovacion"),
  new("administracion","Administración","sliders-horizontal","Catálogos e importación de inventario","catalogos","importacion","administracion")
 ];
 // Mismos nombres en Biomédica y Mantenimiento.
 private static readonly Dictionary<string,string> NombresActivos=new()
 {
  ["inventario"]="Equipos y hojas de vida",["salidas"]="Salidas a proveedores",["conteos"]="Inventarios físicos",["etiquetas"]="Etiquetas de activos",
  ["incidencias"]="Solicitudes e incidencias",["compras"]="Órdenes de compra",["repuestos"]="Almacén de repuestos",["formatos"]="Formatos del área",
  ["documentos"]="Documentos de equipos",["reportes"]="Reportes e indicadores"
 };
 private static readonly Dictionary<string,string> Nombres=new()
 {
  ["dashboard"]="Vista general",["portal"]="Mi portal",["empleados"]="Colaboradores y hojas de vida",
  ["formacion"]="Formación y competencias",["asistencia"]="Asistencia y horarios",["documentacion"]="Guía del módulo",
  ["th.administracion"]="Administración de registros",
  ["th.documentos"]="Documentos y solicitudes",["th.organigrama"]="Organigrama",["th.candidatos"]="Selección de candidatos",["th.induccion"]="Inducción",
  ["th.vacaciones"]="Vacaciones",["th.ausentismo"]="Indicadores de ausentismo",["th.novedades"]="Permisos e incapacidades",["th.salarios"]="Salarios",
  ["th.capacitaciones"]="Cursos normativos",["th.integral"]="Procesos y compromisos",["th.direccion.indicadores"]="Indicadores para Dirección de Proyectos",
  ["th.comunicaciones"]="Correos al personal",["th.vencimientos"]="Pólizas y vencimientos",["cal.configuracion"]="Configuración de Calidad",["cal.tablero"]="Tablero de indicadores SST",["cal.dashboard"]="Vista general",
  ["cal.formatos"]="Formatos de Calidad y SST",["cal.integracion"]="Control integrado",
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
  NombrePresentacion=Nombre(nodo,raiz)
 };
 private static string Nombre(NodoMenu nodo,string raiz)
 {
  var codigo=nodo.Modulo.Codigo;var corto=codigo.StartsWith(raiz+".")?codigo[(raiz.Length+1)..]:"";
  if(Nombres.TryGetValue(codigo,out var nombre)||raiz.StartsWith("af.")&&NombresActivos.TryGetValue(corto,out nombre)||Nombres.TryGetValue(corto,out nombre))return nombre;
  return nodo.Nombre;
 }
}
