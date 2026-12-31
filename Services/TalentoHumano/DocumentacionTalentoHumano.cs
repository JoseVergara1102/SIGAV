using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.ActivoFijo;
namespace Sigav.Services.TalentoHumano;
public static partial class DocumentacionTalentoHumano
{
 private static TemaManualTh D(string id,string grupo,string titulo,string modulo,string controlador,string accion,string datos,string[] funciones,string antes,string verificar,string errores,string ejemplo,string estados,string responsables,string alcance,bool colaborador=false,string[]? pasos=null)
 {
  var guia=GuiaInstitucional.Describir(new(){Codigo=modulo,Nombre=titulo,Area=modulo.StartsWith("cfg.")?"Configuracion":"TalentoHumano",Controlador=controlador,Accion=accion});
  var objetivo=id switch{
   "dashboard"=>"Consolidar el estado de la gestión del personal e identificar prioridades a partir de los registros autorizados.",
   "organigrama"=>"Consultar la estructura de cargos, dependencias y jefaturas registrada en las fichas activas.",
   "vigencias" or "cursos-normativos"=>"Controlar las fechas de vencimiento y los avisos de pólizas o certificaciones registradas.",
   "prestamos"=>"Dar seguimiento a obligaciones autorizadas, abonos y saldos documentados por colaborador.",
   "importacion"=>"Incorporar datos revisados mediante plantillas y lotes validados sin duplicar registros existentes.",
   "elecciones"=>"Administrar la preparación, publicación y cierre de elecciones internas con participación controlada.",
   "votacion"=>"Permitir la participación personal en elecciones publicadas dentro del período y reglas configurados.",
   "reportes"=>"Producir información institucional verificable con filtros, fecha de corte y fuentes de cada proceso.",
   "cargos"=>"Mantener una nomenclatura consistente de cargos para fichas, vacantes y requisitos.",
   "sedes"=>"Organizar la identificación y disponibilidad de las sedes institucionales compartidas.",
   "dependencias"=>"Relacionar unidades y servicios con su sede para organizar personas, programación y requisitos.",
   "motivos"=>"Clasificar las ausencias con motivos institucionales consistentes para su revisión y análisis.",
   "administracion"=>"Realizar correcciones administrativas autorizadas con análisis de relaciones y control de concurrencia.",
   "seguridad"=>"Aplicar las responsabilidades de acceso, confidencialidad y trazabilidad durante el uso de Talento Humano.",
   "flujo-integral"=>"Coordinar expedientes desde la programación hasta la revisión, aprobación y cierre con evidencia.",
   "cuentas"=>"Vincular la identidad laboral con una cuenta personal de autoservicio y gestionar la generación autorizada.",
   _=>guia.Objetivo};
  var evidencias=id switch{"organigrama"=>"Fichas activas, cargos, dependencias y referencias de jefatura.","reportes"=>"Archivo generado, filtros, corte y referencia a los registros de origen.","cuentas"=>"Ficha vinculada, resultado de generación y trazabilidad de la administración de acceso.",_=>guia.Evidencia};
  return new(id,grupo,titulo,modulo,controlador,accion,objetivo,responsables,antes,datos,funciones,pasos??guia.Pasos,estados,evidencias,verificar,errores,ejemplo,alcance,colaborador);
 }
 public static List<TemaManualTh> Temas()
 {
  var temas=Fundamentos();temas.AddRange(Operacion());temas.AddRange(Desarrollo());temas.AddRange(Integrales());temas.AddRange(Transversales());return temas.OrderBy(t=>t.Grupo,StringComparer.Ordinal).ToList();
 }
 public static ManualTalentoHumanoVista Consultar(string? q=null,string? grupo=null,bool colaborador=false,string? tema=null)
 {
  q=string.IsNullOrWhiteSpace(q)?null:q.Trim();grupo=string.IsNullOrWhiteSpace(grupo)?null:grupo.Trim();
  if(q?.Length>120||grupo?.Length>80||tema?.Length>80)throw new ReglaThException("La búsqueda admite hasta 120 caracteres; revisa el grupo o tema seleccionado.");
  var todos=Temas();if(grupo!=null&&!todos.Any(t=>t.Grupo==grupo))throw new ReglaThException("Selecciona un grupo del manual.");
  if(tema!=null&&!todos.Any(t=>t.Id==tema))throw new ReglaThException("El tema solicitado no pertenece al manual.");
  var palabras=DocumentacionSistemas.Normalizar(q??"").Split(' ',StringSplitOptions.RemoveEmptyEntries);
  return new(){Q=q,Grupo=grupo,SoloColaborador=colaborador,Total=todos.Count,Grupos=todos.Select(t=>t.Grupo).Distinct().ToList(),Temas=todos.Where(t=>(grupo==null||t.Grupo==grupo)&&(!colaborador||t.Colaborador)&&(tema==null||t.Id==tema)&&palabras.All(p=>DocumentacionSistemas.Normalizar(t.TextoBusqueda).Contains(p))).ToList()};
 }
 private static List<TemaManualTh> Fundamentos()=>[
  D("dashboard","1. Dirección y personas","Dashboard de Talento Humano","th.dashboard","Panel","Index",
   "Los indicadores corresponden a los registros disponibles al consultar. Contratos por vencer utiliza la ventana definida en Parámetros generales; las alertas tienen su propia parametrización. El ausentismo compara horas aprobadas con horas programadas.",
   ["Consultar colaboradores y contratos activos según permisos.","Identificar documentos pendientes, vacantes abiertas, evaluaciones e inducciones pendientes.","Acceder a fichas, organigrama, matriz de requisitos y procesos.","Revisar prioridades y abrir el módulo que origina cada dato."],
   "Verifica las fechas de ingreso, estados, contratos y turnos antes de interpretar los indicadores.",
   "Compara una tarjeta con el listado que abre y revisa su fecha de corte. Una cantidad de documentos pendientes expresa revisión, no ausencia de todos los documentos exigidos.",
   "Confundir empleados con contratos; sumar tarjetas que pueden referirse al mismo registro; interpretar una base de cálculo vacía como 0 % de ausentismo.",
   "Ejemplo ilustrativo: una tarjeta de contratos próximos conduce a revisar vigencias y decisiones de renovación, mientras una evaluación pendiente requiere gestionar la asignación y el período.",
   "Cada tarjeta conserva los estados de su proceso de origen; el dashboard no cambia registros.","Talento Humano y responsables con permiso de consulta.","Los indicadores usan datos reales de SIGAV; esta pantalla no es un pronóstico automático de personal.",pasos:["Consulta el corte del panel.","Revisa primero vencimientos y compromisos pendientes.","Abre la herramienta asociada al indicador.","Gestiona el registro y vuelve al panel para verificar el resultado."]),
  D("colaboradores","1. Dirección y personas","Gestión de colaboradores","th.empleados","Empleados","Index",
   "Identificación, nombres, apellidos, nacimiento, ingreso, correo, teléfono, residencia, cargo, dependencia, estado y cuenta del portal. La cuenta debe corresponder al mismo tipo y número de identificación.",
   ["Buscar por nombre o identificación y filtrar por cargo o vinculación de cuenta.","Registrar y editar los datos básicos del trabajador.","Vincular una cuenta existente o generar usuarios cuando la configuración lo permite.","Abrir la ficha integral, cargar firma e importar colaboradores.","Deshabilitar la ficha conservando la cuenta y el historial."],
   "Confirma identificación, fecha de ingreso, cargo y unidad. Configura previamente los catálogos y verifica si ya existe una ficha.",
   "Busca la identificación después de guardar y revisa cargo, dependencia y cuenta vinculada. Si se genera usuario, comprueba que la ficha quedó asociada y que se solicita el cambio de contraseña inicial.",
   "Crear una segunda ficha para corregir datos; vincular otra identificación; confundir deshabilitar la ficha con retirar al trabajador o cerrar su cuenta.",
   "Ejemplo ilustrativo: Talento Humano registra un ingreso, vincula su cuenta coincidente y abre la ficha para completar afiliaciones y trayectoria.",
   "Activo permite las operaciones personales y asignaciones que exigen una ficha activa. Inactivo conserva la historia y limita el portal por esa ficha.","Talento Humano registra; el administrador asigna los permisos técnicos.","Una cuenta de acceso y una ficha laboral tienen funciones distintas; las decisiones de retiro se documentan en su proceso.",true),
  D("ficha-integral","1. Dirección y personas","Ficha integral y hoja de vida digital","th.empleados","Empleados","Index",
   "Perfil ampliado: profesión, especialidad, vinculación, centro de costos, jefe inmediato, contacto de emergencia, EPS, ARL, AFP y caja. La fotografía se selecciona entre imágenes aprobadas del expediente.",
   ["Consultar datos básicos, contratos, documentos, requisitos, inducción, vacaciones y turnos desde una misma ficha.","Registrar formación, experiencia, vínculos familiares y movimientos internos.","Consultar la trayectoria por fecha y conservar los cambios de cargo o dependencia.","Relacionar una fotografía aprobada y una jefatura sin ciclos."],
   "La ficha debe existir. Prepara los datos del perfil y carga previamente la fotografía en Documentos si vas a utilizarla.",
   "Abre cada sección y comprueba la coherencia de las fechas y relaciones. Verifica que el jefe sea otro colaborador activo y que los soportes correspondan al titular.",
   "Tomar una imagen de otra ficha; registrar al propio colaborador como jefe; guardar un ciclo de jefaturas; incluir información clínica en los datos administrativos.",
   "Ejemplo ilustrativo: se agrega una especialización a Formación y se relaciona la profesión del perfil para que la matriz aplique los requisitos correspondientes.",
   "Cada sección muestra el estado de sus registros vinculados. La trayectoria conserva entradas; los cambios administrativos no equivalen a aprobar un contrato o requisito.","Talento Humano mantiene los datos; el colaborador consulta su ficha desde el portal.","El acceso a contratos, documentos y requisitos respeta los permisos. Los expedientes SST y disciplinarios se gestionan por separado.",true,
   ["Busca al colaborador y pulsa Ficha integral.","Revisa Datos y vinculación y utiliza Editar perfil ampliado cuando corresponda.","Agrega la trayectoria con tipo, título, institución, fechas y detalle.","Consulta contratos, expediente, requisitos y programación relacionados.","Verifica la información guardada en la ficha y en los módulos de origen."]),
  D("organigrama","1. Dirección y personas","Organigrama institucional","th.organigrama","Ficha","Organigrama",
   "La estructura utiliza colaboradores activos, cargos, dependencias y el jefe inmediato del perfil ampliado. No reemplaza un perfil de funciones ni el registro de vacantes.",
   ["Consultar colaboradores agrupados por dependencia.","Identificar cargo y jefatura registrada.","Localizar fichas para revisar relaciones institucionales."],
   "Actualiza cargos, dependencias y jefes en las fichas. Resuelve las asignaciones pendientes antes de usar el organigrama como referencia institucional.",
   "Contrasta la unidad y el jefe de cada persona con su perfil. La ausencia de jefe se muestra como dato no registrado.",
   "Interpretar falta de jefatura como autorización institucional; mantener dependencias o cargos desactualizados.",
   "Ejemplo ilustrativo: un cambio de dependencia requiere revisar la ficha y su jefe, y después consultar de nuevo la estructura.",
   "La consulta refleja las fichas activas al momento de abrirla.","Talento Humano mantiene la estructura; los líderes validan las relaciones.","La asignación de jefatura rechaza ciclos. El organigrama no calcula automáticamente vacantes ni necesidades de contratación.",pasos:["Abre Organigrama institucional.","Localiza la dependencia y el cargo.","Contrasta la jefatura con la ficha.","Gestiona las correcciones con el responsable autorizado."]),
  D("seleccion","1. Dirección y personas","Selección y contratación","th.candidatos","Candidatos","Index",
   "Vacante: cargo, título, descripción y fechas. Candidato: nombre, correo, teléfono y etapa. Cada cambio de etapa conserva usuario, fecha y comentario.",
   ["Crear vacantes y registrar candidatos sin duplicar el mismo correo en una vacante.","Adjuntar documentos del candidato y consultar el historial.","Registrar el avance por revisión, entrevista, selección y vinculación o descarte.","Generar reportes del proceso según permisos."],
   "Define el cargo y los requisitos de la vacante. Reúne los soportes de entrevistas y verificaciones que exija la institución.",
   "Comprueba que el candidato pertenece a la vacante correcta y que el historial justifica la etapa actual. Contrasta los documentos antes de una decisión de vinculación.",
   "Marcar Contratado como sustituto de crear la ficha y el contrato; registrar verificaciones que todavía no se han realizado; cargar documentos en otro candidato.",
   "Ejemplo ilustrativo: después de una entrevista se cambia la etapa y se registra el resultado con referencia al soporte, conservando el paso anterior.",
   "Postulado, Revisión, Entrevista, Seleccionado, Contratado y Descartado identifican el avance registrado.","Talento Humano gestiona; los responsables institucionales adoptan la decisión de selección.","Las entrevistas, pruebas y validación de títulos se documentan como actuaciones y soportes. No hay evaluación psicotécnica ni aprobación gerencial automática integrada."),
  D("contratos","1. Dirección y personas","Gestión contractual","th.contratos","Contratos","Index",
   "Colaborador, número institucional, tipo, inicio, fin y objeto. Un contrato fijo exige fecha final. El sistema valida el orden de fechas y superposiciones de contratos activos.",
   ["Consultar y filtrar contratos por colaborador y estado.","Abrir el detalle del contrato específico desde una alerta o el listado.","Registrar y ajustar datos contractuales con autorización.","Finalizar o anular mediante acciones separadas y consultar reportes."],
   "Revisa la ficha del colaborador, el documento contractual y el período autorizado. Conserva el archivo firmado en el expediente administrativo.",
   "Verifica número, persona, tipo y fechas en el detalle. El aviso puede quedar visto mientras el contrato conserva su estado y una fecha final vencida.",
   "Renovar solo marcando la alerta como vista; finalizar para ocultar un contador; confundir el registro administrativo con la generación de un documento legal firmado.",
   "Ejemplo ilustrativo: al abrir un contrato próximo se revisa su objeto y fecha final; si cambia la vigencia, se registra la actuación autorizada y se conserva el soporte correspondiente.",
   "Activo, Finalizado y Anulado son estados contractuales. Visto o Por revisar son estados personales del aviso y no modifican el contrato.","Talento Humano registra; el responsable institucional autoriza la actuación contractual.","El módulo no liquida nómina ni incorpora un generador completo de otrosíes o historial salarial. Las modificaciones deben sustentarse documentalmente.",true),
  D("documentos","2. Expediente y cumplimiento","Gestión documental del colaborador","th.documentos","Documentos","Index",
   "Titular, título, categoría, nombre del archivo y estado. Cada carga conserva autor, fecha, tamaño y huella de integridad. Los archivos se almacenan fuera del directorio público.",
   ["Cargar PDF, PNG, JPG, DOCX y XLSX permitidos de hasta 10 MB.","Revisar, aprobar, rechazar o anular documentos con permisos específicos.","Consultar documentos por colaborador y atender solicitudes del portal.","Vincular documentos aprobados a verificaciones de requisitos."],
   "Identifica al titular y la finalidad del archivo. Verifica legibilidad, integridad y clasificación; utiliza los procesos restringidos para soportes ocupacionales o disciplinarios.",
   "Confirma que el archivo se puede descargar, corresponde al titular y tiene el resultado de revisión correcto. En solicitudes, verifica que la respuesta o archivo pertenece a la misma persona.",
   "Aprobar sin revisar; reutilizar un archivo de otra ficha; asumir que una carga reciente ya está validada; borrar un soporte para simular una nueva versión.",
   "Ejemplo ilustrativo: el colaborador carga un diploma; Talento Humano revisa el archivo y, tras aprobarlo, lo relaciona con una verificación del requisito aplicable.",
   "Pendiente exige revisión. Aprobado habilita su uso como soporte verificado. Rechazado conserva observaciones; Anulado conserva trazabilidad y limita su descarga normal.","El colaborador aporta archivos propios; Talento Humano verifica y responde.","Una nueva carga es un documento adicional; no hay un editor completo de versiones de archivo. No deben guardarse contraseñas ni información clínica en el expediente general.",true),
  D("habilitacion","2. Expediente y cumplimiento","Habilitación y matriz de cumplimiento","th.habilitacion","Habilitacion","Index",
   "Requisito: código, categoría, fuente, cargo, servicio, profesión, vencimiento y anticipación. Verificación: persona, fecha, conformidad, referencia y documento aprobado opcional. Los filtros de aplicabilidad se combinan.",
   ["Crear requisitos parametrizables sin cambiar el código de la aplicación.","Registrar verificaciones con autor e historial.","Consultar la matriz por persona y distinguir faltantes, vigencias y no conformidades.","Exportar la página consultada e identificar el corte.","Abrir desde una alerta la matriz del colaborador correspondiente."],
   "Define los requisitos efectivamente aplicables con su fuente institucional. Completa cargo, dependencia y profesión de la ficha y prepara soportes o referencias de consulta verificables.",
   "Revisa aplicabilidad antes del porcentaje. Por vencer sigue vigente y se identifica por separado. Comprueba el documento aprobado, la fecha y la referencia de cada verificación.",
   "Registrar RETHUS como comprobado sin realizar la consulta; usar requisitos universales para cargos que no corresponden; informar 100 % cuando no hay reglas aplicables.",
   "Ejemplo ilustrativo: se configura una certificación para un cargo y servicio, con aviso 30 días antes; una verificación vigente dentro de esa ventana aparece Por vencer.",
   "Faltante: sin verificación. No cumple: no conforme o soporte inválido. Vencido: fecha superada. Por vencer: vigente dentro de la alerta. Cumple: verificación conforme fuera de esa ventana.","Talento Humano o Dirección Médica con autorización de verificación.","La matriz registra comprobaciones del personal autorizado. No consulta RETHUS automáticamente ni declara una habilitación externa; la institución determina la norma y política aplicables.",true),
  D("vigencias","2. Expediente y cumplimiento","Pólizas y vencimientos","th.vencimientos","Vencimientos","Index",
   "Tipo, concepto, colaborador opcional, vencimiento, días de anticipación, observación y estado activo. Una póliza puede ser institucional; los cursos normativos requieren colaborador.",
   ["Registrar controles de vencimiento y sus observaciones.","Abrir el detalle exacto desde el centro de alertas.","Editar o renovar fechas y consultar reportes.","Mantener controles inactivos sin tratarlos como avisos vigentes."],
   "Confirma el documento de respaldo, la persona o alcance institucional y la fecha real de vencimiento.",
   "Compara detalle, anticipación y documento. Si se cambia la fecha de un vencimiento que genera alerta, se crea un aviso para la nueva situación.",
   "Tomar la anticipación como fecha de vencimiento; marcar visto como renovación; dejar activo un control que ya no corresponde sin documentar la razón.",
   "Ejemplo ilustrativo: una póliza se registra con aviso anticipado y, después de su renovación documentada, se actualiza la fecha.",
   "Activo o Inactivo expresa el control; Vigente o Vencido expresa la fecha. La lectura del aviso es independiente.","Talento Humano y responsables de los soportes o pólizas.","El registro controla fechas; no contrata, paga ni valida una póliza ante un tercero.")
 ];
}
