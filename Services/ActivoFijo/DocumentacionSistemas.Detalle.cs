using Sigav.Areas.ActivoFijo.Models;
namespace Sigav.Services.ActivoFijo;
public static partial class DocumentacionSistemas
{
 public static GuiaProceso Profundizar(string id)=>id switch
 {
 "inicio"=>new(
 "Define quién registra activos, quién recibe la custodia y quién autoriza intervenciones y retiros. Reúne facturas, seriales, ubicaciones y responsables; identifica la información que aún falta verificar.",
 "La identidad del equipo permanece durante su ciclo de vida. Ubicación indica dónde está; responsable identifica a quién está asignado. Estado y condición describen conceptos distintos: un equipo físicamente bueno puede estar temporalmente fuera de servicio.",
 "Llega un computador nuevo: se registra con su proveedor, se adjunta la factura, se asigna al colaborador mediante un movimiento y posteriormente se documentan sus mantenimientos. Si termina su uso, se solicita la baja conservando ese expediente.",
 "Confirma que el equipo aparezca una sola vez, que su custodio y ubicación coincidan con la entrega real y que las evidencias puedan abrirse desde la ficha.",
 "No crees otro activo para registrar un traslado o una reparación. No sustituyas una fecha desconocida por la fecha actual: esa decisión altera antigüedad, garantías y análisis económico."),
 "panel"=>new(
 "Para interpretar el panel, primero revisa que el inventario esté actualizado y que tu rol tenga acceso a los módulos que originan los indicadores. Los módulos no autorizados no representan necesariamente cantidades en cero.",
 "Equipos vigentes excluye bajas y desactivados. Disponibilidad registrada usa equipos disponibles y asignados frente al total vigente. La cobertura de antivirus toma categorías de cómputo; diferencia instalación confirmada, ausencia confirmada y falta de verificación.",
 "Si hay 10 computadores, 6 con antivirus, 2 sin antivirus y 2 sin verificar, la cobertura registrada es 60 %. No es correcto reportar los cuatro restantes como ausencia confirmada.",
 "Abre una categoría, ubicación o responsable desde su distribución y contrasta los equipos. Para analizar una alerta de mantenimiento, revisa las fechas y estados de las órdenes que la originan.",
 "Los periféricos asociados no aumentan el total de activos con registro propio. La disponibilidad no mide minutos de operación ni caída real. Que no exista una alerta no acredita que se hayan completado datos de garantía o mantenimiento."),
 "catalogos"=>new(
 "Comprueba que la sede y dependencia existan y estén activas. Antes de crear una categoría o proveedor, busca variantes del mismo nombre para evitar duplicados administrativos.",
 "La categoría clasifica el activo para agrupaciones e indicadores. El proveedor identifica al tercero de adquisición o servicio. La ubicación combina sede, dependencia y un nombre local; dos ubicaciones de nombre similar pueden pertenecer a dependencias diferentes.",
 "Para registrar una UPS de Imágenes, selecciona la categoría UPS y la ubicación de Imágenes correspondiente. No crees otra categoría llamada UPS Imágenes: la separación física se obtiene con ubicación.",
 "Vuelve al registro de equipos y confirma que la opción creada aparezca en el selector. Revisa que su nombre sea claro para quienes consultarán reportes.",
 "No utilices categorías para representar colaboradores o sedes. Desactivar una opción puede retirarla de los selectores de nuevos registros, pero no debe interpretarse como eliminación de los equipos ya relacionados."),
 "registro"=>new(
 "Ten a mano identificación física, serial, ubicación y datos del colaborador. Si no puedes confirmar un dato técnico, inspecciona el equipo antes de registrarlo; conserva la distinción entre desconocido y ausente.",
 "Nombre facilita identificar el uso del activo; marca y modelo describen el equipo, no su monitor. Serie identifica la unidad física. Hostname es nombre de red; IP y MAC corresponden a conectividad. Propiedad distingue propio, arrendado o comodato. Compra y puesta en servicio pueden tener fechas distintas.",
 "Para un computador de Facturación, registra la torre con su serial, 8 GB de RAM y SSD de 256 GB. En Monitor asociado registra el serial de la pantalla, y marca teclado y mouse si se entregaron. Selecciona antivirus según la revisión realizada.",
 "Después de guardar, abre la hoja de vida y contrasta identificación, categoría, ubicación, responsable, especificaciones y costo. Comprueba que las fechas y seriales coincidan con los documentos.",
 "No confundas el serial de la torre con el de la pantalla. No uses el mismo serial para varias unidades. La IP ofrece direcciones de 192.168.1.2 a 192.168.1.199, sin certificar que estén libres. Los buscadores de sistema operativo, procesador y almacenamiento permiten filtrar opciones y usar otro valor escrito. Licencia de Windows registra Sí, No o Sin verificar / no aplica; es una declaración verificada, no activación automática ni almacenamiento de claves. Costo cero indica ausencia de costo registrado o un valor que debe aclararse; no demuestra que el activo no tenga valor."),
 "monitor"=>new(
 "Inspecciona la etiqueta del monitor externo y verifica qué pantalla corresponde al equipo. Para un portátil, esta sección describe un monitor externo asociado, no obliga a registrar la pantalla integrada como otro periférico.",
 "Marca y modelo identifican el fabricante y referencia. Serial identifica la pantalla específica. Tamaño se expresa en pulgadas; resolución representa píxeles. Conexión indica HDMI, DisplayPort, VGA, DVI, USB-C u otra conexión real. Observaciones permite dejar constancia de rayones, fallas o estado físico.",
 "Un monitor de 24 pulgadas y 1920 x 1080 conectado por HDMI se registra con esos datos y su propio serial. Si tiene una línea vertical en la imagen, descríbela y adjunta una fotografía como evidencia del equipo.",
 "Revisa la sección Monitor asociado en la hoja de vida. Verifica que las marcas de teclado y mouse correspondan a periféricos realmente entregados y que un componente retirado ya no figure instalado.",
 "El formulario tiene un monitor asociado por equipo. Los componentes adicionales pueden documentarse como accesorios, pero no se suman automáticamente al indicador de monitores. Vaciar datos de un monitor exige verificar que ya no esté asociado y conservar evidencia del cambio cuando aplique."),
 "consulta"=>new(
 "Define si necesitas el inventario completo o un grupo específico. Un equipo puede no aparecer por la combinación de filtros, aunque exista y puedas consultarlo con otra búsqueda.",
 "Código es la referencia institucional; nombre describe el uso; serie identifica la unidad; hostname permite localizarla por nombre de red. Ubicación, categoría, estado y responsable se combinan: el resultado debe cumplir todos los filtros activos.",
 "Selecciona Imágenes, Computador de escritorio y un responsable para listar únicamente sus computadores en esa ubicación. Si el resultado queda vacío, quita responsable o usa Limpiar filtros para ampliar el alcance.",
 "Revisa el número de equipos encontrados y recorre las páginas. La ficha organiza el detalle técnico, componentes, documentos e historial en pestañas: selecciona una para consultar su contenido. Las flechas del teclado cambian de pestaña; la impresión conserva todas las secciones.",
 "No confundas el número de filas de una página con el total del resultado. Una búsqueda con varios filtros no suma sus resultados: los intersecta. Para cambiar custodia usa el campo Responsable de la ficha, no una modificación del nombre del equipo."),
 "anexos"=>new(
 "Antes de cargar una imagen, revisa su vista previa y nombre; todavía no está guardada hasta enviar el formulario. El selector advierte si el archivo supera 10 MB. Guarda archivos legibles, identifica el equipo correcto y confirma que no contengan información ajena al activo. Fotografías de estado deben permitir reconocer el equipo o el daño que se quiere documentar.",
 "Categoría documental describe la finalidad: fotografía, factura, garantía, mantenimiento, autorización, acta u otro. El contenido PNG o JPG se reconoce como imagen para la miniatura aunque su categoría sea Otra. Un documento PDF o DOCX cuenta entre los otros archivos.",
 "Tras recibir un equipo con una carcasa rota, adjunta una foto general y una imagen del daño, con nombres reconocibles. El inventario mostrará dos imágenes y una miniatura de la más reciente; Ver anexos permite consultar ambas.",
 "Abre la imagen desde la miniatura y comprueba que corresponda al activo. En Ver anexos revisa nombre, categoría y estado. La columna solo cuenta archivos vigentes, no anulados.",
 "No deduzcas el estado operativo únicamente de la miniatura: puede ser una evidencia anterior. Adjuntar una foto no cambia automáticamente la condición física de la ficha. Anular conserva trazabilidad, pero retira el soporte del conteo y del acceso normal."),
 "movimientos"=>new(
 "Confirma el equipo físico, la ubicación de origen y el responsable actual antes de registrar el cambio. Verifica que la persona que recibirá el activo sea la correcta en el buscador.",
 "Al cambiar el responsable en la ficha se registra una asignación; al quitarlo, una devolución. Ambas conservan acta e historial. El traslado cambia la ubicación y su motivo debe explicar la causa concreta. La versión del registro impide sobrescribir un cambio reciente de otra sesión.",
 "Un computador pasa de Administración a Imágenes y cambia de custodio: registra el traslado, cambia el responsable en la ficha, revisa cada resultado y genera el acta disponible para entrega y recepción.",
 "Consulta el último movimiento y la cabecera de la hoja de vida. El destino y custodio finales deben coincidir con la entrega física. El acta debe identificar correctamente el equipo y el motivo.",
 "No registres una devolución solo para ocultar un responsable inactivo: verifica primero la entrega real. El acta generada no demuestra una firma ni aceptación digital si estas no se han realizado por un mecanismo institucional."),
 "mantenimiento"=>new(
 "Revisa el estado del activo, sus garantías, antecedentes y planes. Diferencia una actividad prevista de una intervención efectivamente iniciada o finalizada. Al programar selecciona Interno y el auxiliar activo vinculado a su cuenta, o Externo y el proveedor activo. El nombre y cuenta seleccionados quedan vinculados a la orden interna. El coordinador puede delegar o reasignar una orden programada desde su detalle, indicando instrucciones. El auxiliar programa órdenes internas para su propia cuenta y atiende las que le deleguen; software, licencias y gestión de información corresponden al coordinador. El técnico la recibe en Notificaciones y Mis órdenes asignadas: abrirla no la inicia. Puede confirmar recepción, iniciar, guardar avances y completar comprobaciones, diagnóstico, trabajo, repuestos y pruebas. Solo la cuenta asignada registra ejecución. Si no se realizó, debe indicar el motivo y se conserva como cancelada con resultado no realizado. Las notificaciones se actualizan al consultar la aplicación. Marcar como leída la retira del desplegable solo para tu cuenta; no confirma recepción, no inicia ni cierra la orden. Puedes recuperarla desde Mis órdenes asignadas. Si cambia la fecha programada, se genera un nuevo aviso.",
 "Un plan define frecuencia y actividades; la orden representa una intervención concreta. Preventivo conserva funcionamiento; correctivo atiende fallas. Programada, inicio y cierre describen momentos distintos. Diagnóstico explica lo encontrado; trabajo indica lo realizado; pruebas sustentan el resultado.",
 "Una limpieza preventiva programada para el viernes se inicia cuando comienza el trabajo. Se verifican actividades, se documenta el resultado y se cierra con costo y pruebas. Si se cambia la fecha, se registra una reprogramación con motivo.",
 "Las comprobaciones pueden guardarse individualmente con Guardar resultado o juntas con Guardar todas las comprobaciones. El guardado conjunto exige todos los resultados y observaciones para no cumple o no aplica; si alguna falla no se guardan parcialmente las demás. Antes de cerrar, confirma que las comprobaciones, diagnóstico, trabajo y pruebas estén diligenciados. Después revisa la hoja de vida, el estado operativo y el informe de la orden.",
 "No cierres trabajos solo para mejorar el indicador. Repuestos descritos en texto no prueban salida de almacén. Los costos documentados acumulan órdenes finalizadas con cierre válido; pendientes y canceladas no deben presentarse como gasto ejecutado."),
 "incidencias"=>new(
 "Localiza el activo y describe lo observado sin anticipar una causa no comprobada. Define prioridad con base en el impacto real del servicio.",
 "Tipo clasifica hardware, software, red u otra falla. Reportante identifica a quien informa. Técnico es quien atiende; solución documenta la corrección. Resuelta y cerrada son momentos diferentes dentro del seguimiento y requieren las acciones autorizadas.",
 "Una impresora no imprime: registra el mensaje de error y servicio afectado. El técnico atiende y documenta pruebas. Si requiere reparación, genera la orden correctiva vinculada con permisos de creación en incidencias y mantenimiento.",
 "Verifica el estado del caso, la solución y el vínculo con la orden si existe. Confirma con el usuario o mediante pruebas que el servicio se recuperó antes del cierre autorizado.",
 "No registres cada seguimiento como una incidencia nueva de la misma falla. Resolver un caso no cierra automáticamente su orden de trabajo. La mesa institucional de Tickets tiene su propio flujo y no debe confundirse con el registro de incidencias del activo."),
 "salidas"=>new(
 "Comprueba serial, accesorios entregados, cobertura de garantía y proveedor receptor. Antes de enviarlo, conserva evidencia de su estado y aplica las medidas institucionales sobre información almacenada.",
 "Destino identifica a dónde se envía; motivo explica la necesidad; condiciones de salida y accesorios delimitan lo entregado. Retorno previsto permite detectar retrasos. Fecha y condiciones de retorno documentan lo recibido.",
 "Una UPS se envía a reparación con su cable de alimentación. Registra el serial de la UPS, el accesorio y el proveedor. Si vuelve sin el cable o con otra carcasa, deja constancia al recibir antes de liberar su uso.",
 "Revisa el acta de salida, las firmas gestionadas por la institución y la recepción. Contrasta el serial y accesorios del retorno; solicita validación técnica si hubo intervención.",
 "No cambies el serial del activo para hacerlo coincidir con una sustitución no documentada. Registrar una recepción no demuestra que el equipo esté reparado ni que una garantía cubra el servicio."),
 "licencias"=>new(
 "Reúne producto, referencia, modalidad, cantidad contratada y fechas de vigencia. Identifica los equipos en que realmente está instalado el software.",
 "Cupos expresa el límite de uso según lo registrado; las instalaciones vigentes consumen asignaciones en el control. Referencia identifica el registro documental de la licencia y no debe utilizarse para divulgar secretos. Retirar instalación libera su asignación registrada.",
 "Se adquieren cinco cupos y se documentan cuatro instalaciones. Antes de agregar otra, revisa disponibilidad y vencimiento. Si un equipo se retira, registra también el retiro de su instalación cuando corresponda.",
 "Compara instalaciones vigentes con lo adquirido y la documentación contractual. Revisa el software de la hoja de vida y las alertas de licencias vencidas.",
 "Una licencia registrada no demuestra activación técnica ni cumplimiento contractual de todas sus condiciones. Los conteos dependen de asignaciones manuales, no de un escaneo automático de la red."),
 "conteos"=>new(
 "Define alcance y fecha de verificación. Asegura que quienes realizan el conteo puedan identificar activos por código y serial, evitando registrar la misma observación varias veces.",
 "La ubicación esperada corresponde al inventario de la jornada; la encontrada es la constatada físicamente. Encontrado o no encontrado expresa el resultado de esa verificación, no una decisión patrimonial.",
 "El listado espera un computador en Administración, pero se encuentra en Imágenes. Registra el hallazgo con ubicación real y tramita el traslado autorizado si se confirma que el inventario debe corregirse.",
 "Antes del cierre, revisa pendientes, no encontrados y cambios de ubicación. Después conserva el resultado y consulta los movimientos de ajuste que se tramiten.",
 "No marques encontrado sin inspección. No conviertas un no encontrado directamente en baja: primero investiga su localización y sigue el proceso de autorización que corresponda."),
 "importacion"=>new(
 "Descarga una plantilla reciente y las referencias. Prepara primero categorías, proveedores y ubicaciones; revisa seriales duplicados en la fuente y en SIGAV.",
 "La plantilla usa identificadores de catálogo, no cualquier texto equivalente. Los encabezados y la fila inicial son parte del formato. La vista previa valida filas y debe revisarse antes de confirmar el lote.",
 "Para incorporar diez computadores, completa una fila por unidad con su serial y referencias válidas. Si una fila usa una ubicación inexistente, corrige la fuente y vuelve a revisar la previa; no confirmes un lote con errores.",
 "Contrasta las altas confirmadas con el archivo y revisa varias hojas de vida. Completa monitor, antivirus y periféricos desde las fichas, porque no están en las columnas actuales de la plantilla.",
 "No dupliques filas para representar monitor o mouse asociados a un computador. No reemplaces encabezados por otros nombres. Confirmar varias veces o reutilizar seriales puede generar rechazo por duplicidad."),
 "etiquetas"=>new(
 "Confirma código, nombre y unidad física antes de imprimir. Selecciona el equipo concreto o la ubicación que define el lote de etiquetas.",
 "El código permanente es la referencia que conecta etiqueta e inventario; el código de barras representa esa identificación. La impresión tiene un límite de lote y requiere permiso.",
 "Imprime las etiquetas de una ubicación, contrasta cada código con el serial de la unidad y solo después adhiérela. Si un nombre está equivocado, corrige la ficha antes de reimprimir.",
 "Prueba legibilidad con el método de identificación disponible y verifica que el código escrito coincida con la hoja de vida.",
 "No presentes el código de barras como un QR con navegación móvil. Reimprimir no crea un nuevo activo ni cambia su código; no adhieras dos códigos de equipos distintos a una misma unidad."),
 "costos"=>new(
 "Revisa costos de adquisición y órdenes cerradas con valores comprobados. Para consultar este análisis necesitas lectura de inventario y mantenimiento, además del acceso a reportes.",
 "Costo parcial documentado suma adquisición registrada más mantenimiento finalizado hasta el corte. La relación mantenimiento/adquisición divide mantenimiento acumulado entre costo base y se muestra sin cálculo cuando la adquisición es cero.",
 "Un equipo registra adquisición de 2.000.000 COP y dos órdenes finalizadas de 100.000 y 150.000 COP. El parcial es 2.250.000 COP y la relación de mantenimiento es 12,5 %. Una orden pendiente de 80.000 COP no se suma.",
 "Contrasta la suma de órdenes incluidas y su fecha de cierre. Revisa los activos con costo cero y consulta la distribución por ubicación actual antes de interpretar qué servicio concentra costos.",
 "No llames TCO completo a este parcial: faltan costos operativos, licencias y otros conceptos no registrados. No es saldo oficial de contabilidad. Las señales de renovación orientan una evaluación y no autorizan compra ni baja."),
 "reportes"=>new(
 "Define la pregunta que necesitas responder: cantidades vigentes, detalle histórico, ubicación, custodia, seguridad, evidencia documental o costo. Elige el reporte adecuado antes de aplicar filtros. La pantalla muestra su alcance y solo habilita los filtros que corresponden al informe.",
 "Ubicación limita el origen cuando corresponde; categoría y responsable se aplican a informes de inventario y costos. La fecha de referencia no convierte todos los reportes en un inventario histórico: su significado depende del informe.",
 "Para conocer computadores de Imágenes asignados a una persona, usa el informe de inventario con esos tres filtros. Para total por categoría usa Cantidades; para monitores asociados usa Monitores.",
 "Revisa título, columnas, totales y notas del documento generado. Comprueba que el alcance y filtros coincidan con lo que vas a compartir. Puedes cambiar el reporte y descargar nuevamente sin reingresar.",
 "No compares directamente inventario detallado con cantidades vigentes sin revisar bajas y desactivados. La depreciación es una referencia basada en fechas y valores registrados; no implica capitalización, aprobación contable ni generación de comprobantes."),
 "backups"=>new(
 "Configura cada copia programada con los días y la hora en que corre, y sus destinos. Define qué evidencia usará el responsable para confirmar ejecución, existencia de copia, verificación y prueba de restauración.",
 "Realizada y existe copia responden preguntas distintas. Destinos NAS, nube, equipo y servidor local describen dónde hay respaldo. Verificación revisa lo indicado en el control; prueba documenta una prueba efectuada con fecha y resultado. Retención no significa eliminación ejecutada.",
 "La tarea automática puede haber generado la copia sin que el archivo esté en el NAS: regístrala como Generada, falta subirla y márcala cuando la subas. Si haces una prueba de restauración, documenta cuándo y qué resultado obtuviste.",
 "Consulta origen y fecha del control, rutas y destinos, observaciones y resultados. Conserva evidencia institucional para respaldar una declaración de copia verificada.",
 "No marques restauración exitosa por la sola existencia de un archivo. SIGAV no ejecuta el backup desde este registro. No documentes una eliminación como completada si solamente estaba programada."),
 "gestion"=>new(
 "Identifica el proceso y el compromiso concreto: planeación, respaldos, formación, hardware/software, plataformas, innovación, seguridad o mejora. Define responsable y fechas realistas.",
 "La actividad registra el trabajo comprometido; los seguimientos narran avances; las evidencias sustentan lo realizado. Programado, en curso, finalizado y anulado son estados de gestión distintos.",
 "Programa una inducción de seguridad, inicia cuando comienza la preparación, agrega avances y adjunta evidencia de ejecución. Finaliza con resultado real para que el informe mensual no confunda planeación con cumplimiento.",
 "Revisa la agenda del período, compromisos vencidos, historial, resultado y archivos. Confirma que informe mensual y plan anual describan el período y proceso seleccionados.",
 "No finalices actividades sin resultado ni evidencia requerida. Los registros finalizados o anulados tienen restricciones de edición. Un seguimiento escrito no demuestra que se haya enviado una comunicación por correo o ejecutado una tarea externa."),
 "indicadores"=>new(
 "Reúne las cantidades del mes con su soporte: equipos programados y atendidos, usuarios creados y desactivados frente a lo notificado por Talento Humano, y tickets recibidos, resueltos y sus días de respuesta.",
 "Cada indicador divide una cantidad entre otra. En los de porcentaje, cumplir es llegar a la meta o superarla; en el tiempo de espera, cumplir es no pasar de la meta. La ficha guarda objetivo, meta, fuente e interesados.",
 "En un mes ingresaron 6 personas que necesitaban usuario y se crearon 5: el resultado es 83,3 % y no cumple una meta de 100 %. El análisis explica el caso pendiente y el plan indica quién lo resuelve y para cuándo.",
 "Compara las cantidades con sus soportes, revisa que cada incumplimiento tenga análisis y abre la vista de impresión antes de presentar el mes.",
 "No escribas el porcentaje en lugar de las cantidades. No cambies la meta para que un mes cumpla: los meses guardados conservan la suya. Presentar no significa que Dirección de Proyectos ya lo recibió."),
 "formatos"=>new(
 "Ten a la mano los datos del equipo, la persona o el servicio y confirma cuál formato corresponde. Varios comparten código, por eso cada uno muestra también su nombre.",
 "Cada formato conserva las secciones del documento institucional. El registro guarda responsable, fechas, contenido, soportes y seguimiento; la impresión usa los datos vigentes de la empresa.",
 "Al entregar un portátil se diligencia el acta con equipo, serie y estado, se imprime, firman quien entrega y quien recibe, y el archivo firmado se adjunta al mismo registro.",
 "Revisa la vista de impresión, las filas de las tablas y que el soporte adjunto corresponda al registro. Consulta después el formato en Registros.",
 "No uses el acta en lugar de Asignaciones y traslados cuando el equipo ya está inventariado. No adjuntes documentos con contraseñas ni datos de otras personas."),
 "bajas"=>new(
 "Reúne diagnóstico, soporte de daño o evaluación técnica, identificación del activo y motivo de retiro. Verifica garantías y alternativas institucionales antes de solicitar la decisión.",
 "La solicitud registra la necesidad; aprobar o rechazar es una decisión de un usuario autorizado. Disposición y saneamiento de datos deben reflejar acciones y referencias documentadas del retiro.",
 "Un computador irreparable tiene diagnóstico y evidencia. Se solicita baja, el usuario autorizado revisa y decide. Después se conserva el expediente con la disposición realizada y la constancia de saneamiento según el procedimiento institucional.",
 "Revisa estado de la solicitud, concepto y decisión. Si fue aprobada, comprueba su exclusión de equipos vigentes y conserva trazabilidad y soportes.",
 "No confundas desactivar un registro con aprobar una baja. La decisión técnica no ejecuta por sí misma una baja contable. Solicitar no equivale a aprobar ni demuestra entrega a un gestor de disposición final."),
 "seguridad"=>new(
 "Identifica el rol con que trabajas y el alcance de tu responsabilidad. Si falta una función, pide revisión del permiso concreto; no uses otra cuenta para evitar una restricción.",
 "Consultar permite lectura; crear incorpora registros; editar corrige datos; aprobar decide procesos; anular conserva registro con estado de anulación; exportar e imprimir producen salidas. Los permisos no son intercambiables.",
 "Un técnico puede registrar una intervención, mientras el cierre requiere la autorización configurada. Si otra persona editó el activo, la versión evita sobrescribirlo: recarga, compara y vuelve a evaluar el cambio.",
 "Consulta historial y usuario asociado a las operaciones. En administración avanzada, reservada al Administrador, revisa tipo de registro, datos, advertencias y confirmación antes de modificar, desactivar o solicitar eliminación.",
 "No elimines registros para corregir un proceso que requiere movimiento, anulación o baja. La administración avanzada dispone de controles de referencias y auditoría; su existencia no autoriza omitir la segregación de funciones."),
 "alcance"=>new(
 "Antes de usar una función como evidencia institucional, confirma que exista en la pantalla y que cuente con datos verificados. La propuesta de evolución y la implementación actual son documentos de alcances diferentes.",
 "Valores de referencia, indicadores registrados y automatizaciones reales deben distinguirse. Un dato guardado acredita lo declarado por un usuario; no sustituye una verificación técnica ni una integración con otro sistema.",
 "El informe puede mostrar depreciación calculada como referencia, pero eso no demuestra que ORIGEN haya recibido un comprobante ni que Contabilidad haya cerrado el período. Esa integración requiere definición e implementación específicas.",
 "Contrasta las funciones con esta guía y solicita que toda ampliación incluya pasos, permisos, evidencias, limitaciones y sus pruebas de funcionamiento.",
 "No afirmes monitoreo en tiempo real, descubrimiento automático, contabilidad oficial o notificación externa basándote únicamente en una propuesta o en un campo visible."),
 _=>throw new ArgumentOutOfRangeException(nameof(id),id,"Tema sin documentación detallada.")
 };
}