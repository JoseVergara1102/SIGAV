# Atención integrada de las cinco áreas

La ticketera centraliza la radicación, la prioridad automática, los acuerdos de servicio, la conversación y el seguimiento de Sistemas, Talento Humano, Calidad, Mantenimiento y Biomédica. Los expedientes técnicos, laborales y de Calidad conservan sus propias validaciones y permisos.

## Recorrido único de un caso

Todas las áreas usan las mismas cinco etapas: **Radicado → Recibido → En gestión → Resuelto → Cerrado**. El detalle del ticket muestra en cuál está y cuál es el siguiente paso.

1. **Reportar:** desde la ticketera o con **Reportar novedad o problema** en los paneles de Calidad, Talento Humano y Activo Fijo. La ficha de un equipo ofrece **Reportar problema a la mesa** y conserva su código para vincularlo al atender.
2. **Gestionar:** el área crea desde el ticket su orden técnica, expediente de Calidad o registro laboral.
3. **Pedir apoyo:** **Pedir apoyo a otra área** radica un caso vinculado en la otra área. Si se marca como obligatorio, el caso de origen no puede resolverse hasta que termine. La descripción y los soportes no se copian. Los trámites personales, como vacaciones o permisos, no se pueden derivar.
4. **Seguir:** **Tickets → Seguimiento de casos** resume por área lo que está por recibir, en gestión, en espera y por confirmar, los plazos vencidos y el proceso que atiende cada caso. Solo muestra las áreas autorizadas.

## Accesos y configuración

- El panel y las listas de cada módulo muestran únicamente los tickets de las áreas autorizadas. Tener acceso a un módulo técnico o de Calidad no concede acceso a los tickets de otras áreas.
- Las cinco áreas tienen su dependencia institucional vinculada. Al radicar, el servidor impone esa sede y dependencia de atención. Si otra instalación no tiene una dependencia identificable, debe configurarla en Mesa de servicio.
- Calidad tiene una nueva área de atención, seis categorías y acuerdos iniciales heredados de los SLA ya configurados en la institución. Se conservan los vencimientos de casos existentes.
- Los roles institucionales reciben un perfil de atención de su propia área solo cuando no existe una configuración previa. No se convierten en administradores globales. Las configuraciones previas se conservan.
- La instalación no cambia los permisos existentes de aprobación ni los permisos de creación de los módulos de Calidad. Si un rol solo tiene consulta, puede atender sus tickets, pero necesita el permiso de creación del proceso para iniciar un expediente de Calidad desde el ticket.

## Sistemas, Mantenimiento y Biomédica

En **Tickets → Detalle → Gestión del área** se puede buscar y vincular un activo de la misma especialidad, asociar una orden vigente del activo o crear una orden correctiva. El responsable debe tener acceso a la bandeja del área y a la ejecución de sus mantenimientos, estar activo y disponible. La delegación de Sistemas exige su permiso específico.

Crear una orden sincroniza la asignación del ticket. La recepción desde la orden confirma el ticket; recibir desde el ticket confirma la orden cuando corresponde a su técnico asignado y este tiene permiso de edición. La recepción se mide separadamente de la primera respuesta. El inicio real de la intervención informa la atención en el ticket. Las órdenes muestran enlaces de regreso a los tickets que el usuario puede consultar.

- **Mantenimiento y Biomédica:** finalizar la intervención con pruebas conformes y el activo operativo resuelve la atención; el solicitante puede confirmar el cierre. Se respetan las restricciones existentes de calibración, controles no conformes e inmovilización.
- **Sistemas:** la finalización técnica deja el ticket en atención hasta que otra cuenta autorizada apruebe el informe y sus evidencias. Una devolución mantiene el caso pendiente.
- Un activo fuera de servicio conserva el caso pendiente. Cancelar una orden conserva la solicitud para su revisión. Una nueva intervención puede reemplazar la referencia operativa después de terminar o cancelar la anterior; el historial técnico y la auditoría se conservan.
- Reprogramar una orden informa la nueva fecha en el ticket y conserva sus SLA originales. No se permite eliminar administrativamente una orden vinculada; se debe utilizar la cancelación con motivo.
- Las órdenes activas impiden desvincular el activo o cancelar/trasladar el caso. La reasignación manual del ticket debe coincidir con la cuenta responsable de la orden. La delegación técnica actualiza el ticket y solicita nueva recepción.

## Calidad

La coordinación autorizada puede crear desde un ticket de Calidad un borrador de PQRSF, seguridad del paciente, hallazgos, mejoramiento, riesgos o documentación. El borrador contiene una referencia al ticket; no copia su descripción ni anexos sensibles. La ficha del proceso debe completarse en Calidad.

El seguimiento y envío a revisión actualizan el estado de atención. El cierre aprobado, después de las validaciones, compromisos y ficha requeridos, resuelve el ticket. La anulación del expediente conserva la solicitud pendiente. Los mensajes públicos describen el avance sin publicar análisis ni controles privados.

Los vínculos de evidencia anteriores siguen siendo referencias y no cambian estados. Solo los vínculos operativos creados explícitamente desde la ticketera sincronizan la atención y se conservan como trazabilidad.

## Talento Humano y dependencias entre casos

Se conserva la integración del portal del colaborador y sus solicitudes documentales: radicación, respuesta, documento aprobado, reapertura, cancelación y traslado. Radicar vacaciones o una novedad laboral inicia su revisión; no aprueba automáticamente el trámite.

Desde un ticket de Talento Humano se registra el permiso, la incapacidad, la novedad o las vacaciones, con el colaborador y las fechas de la solicitud ya cargados. El registro queda pendiente en su módulo. Aprobarlo resuelve el ticket; anularlo conserva la solicitud pendiente de respuesta. Mientras esté pendiente no se puede resolver, cerrar, cancelar ni trasladar el ticket, ni eliminar el registro. La observación laboral no se publica en la conversación.

La novedad reportada en el portal del colaborador también radica un ticket cuando la cuenta puede crear casos en Talento Humano. En caso contrario conserva el registro directo.

Las dependencias obligatorias pendientes bloquean tanto la resolución manual como el cierre de la gestión integrada. Los cambios de la orden o expediente y el ticket se guardan en la misma transacción. Los casos ya resueltos, cerrados o cancelados no se reabren desde otro módulo: la reapertura sigue su acción autorizada.

## Actualización y verificación local

La actualización de tickets incluye la configuración transversal cuando Calidad está instalado. También se puede ejecutar:

```powershell
dotnet run --project SigavCCV.csproj -- --preparar-integracion-servicios
```

Este comando está limitado a la base local `SigavSeguridad`. Es repetible, añade la tabla `TkGestionLaboral`, `CalVinculos.Sincronizar`, su índice de unicidad y actualiza los procedimientos de persistencia de esos vínculos. No consulta bases externas ni modifica información de origen.

Pruebas: `Tests/IntegracionMesa` verifica los flujos técnicos reales, Calidad, Talento Humano, el apoyo entre áreas, el seguimiento, aislamiento, duplicados, asignaciones, recepción y bloqueo por dependencias dentro de una transacción que se revierte. `Tests/MesaServicios` comprueba por HTTP el comportamiento general y `Tests/IntegracionTickets` conserva la regresión laboral.

Verificación local del 26 de diciembre de 2026: compilación sin errores ni advertencias; 107 comprobaciones transversales, 104 comprobaciones HTTP de la ticketera, 31 de integración laboral y 6 de interfaz en Chrome aprobadas. También terminaron correctamente las suites de Calidad y Talento Humano. La suite de Activo Fijo se detiene en la programación de mantenimiento y `Tests/TalentoHumano --administracion` en la creación directa de contratos, que ahora corresponde a Nómina; ambas quedan pendientes de actualizar. La prueba visual utiliza la vista Razor real y respuestas controladas de búsqueda; el aislamiento de datos se verifica contra los servicios reales de la base local. La configuración transversal quedó aplicada en `SigavSeguridad`. La ejecución abierta en Visual Studio debe detenerse y volver a iniciarse para cargar el código actualizado.
