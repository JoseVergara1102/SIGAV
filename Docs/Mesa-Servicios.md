# Ticketera y mesa de servicios

La atención transversal de Sistemas, Talento Humano, Calidad, Mantenimiento y Biomédica se describe en [Integración de las cinco áreas](Mesa-Servicios-Integracion.md).

La ampliación conserva la radicación, conversación, adjuntos, permisos por área, solicitudes de Talento Humano y órdenes correctivas de Sistemas. Las nuevas funciones se encuentran en **Tickets → Bandeja → Tablero Kanban**, en **Base de conocimiento** y en **Configuración → Mesa de servicio → Tipos, prioridades y acuerdos**.

## Operación

- El panel de tickets utiliza las áreas de consulta de la bandeja del rol. Sus totales, vencimientos, actividad reciente y seguimiento comparten ese alcance; por ejemplo, el Coordinador de Sistemas ve únicamente Sistemas si esa es su área autorizada. Las solicitudes personales a otras áreas se consultan en **Mis solicitudes**. Para cuentas sin acceso a la bandeja, el panel conserva solo sus solicitudes. La administración global requiere tanto el permiso de módulo como la política global explícita. El panel muestra su alcance junto al encabezado.

- Al radicar se indican el alcance de afectación (1: persona o actividad, 2: área o servicio, 3: varios servicios u operación crítica), el estado del servicio y si existe una alternativa. Urgencia, prioridad y tiempos se calculan automáticamente, sin elegir esos resultados manualmente. Cambiar área, categoría, tipo, alcance, estado, alternativa o riesgo actualiza el resumen y las fechas estimadas. El asunto y la descripción documentan el caso; la clasificación se basa en los hechos indicados en estos campos.
- Urgencia alta: riesgo asistencial, tipo Emergencia o servicio detenido sin alternativa. Urgencia media: servicio detenido con alternativa o parcialmente afectado sin alternativa. Urgencia baja: servicio operativo o parcialmente afectado con alternativa. Riesgo y Emergencia siempre utilizan la prioridad activa de mayor nivel; Emergencia no implica por sí sola riesgo asistencial.
- La matriz institucional activa determina la prioridad según impacto y urgencia. Sin regla, la referencia automática usa su suma: 2–3 corresponde a baja, 4 a normal, 5 a alta y 6 a crítica, adaptada a las prioridades activas ordenadas por nivel. La edición manual autorizada y las integraciones anteriores conservan su contrato de prioridad de referencia.
- Los acuerdos se configuran en minutos por área, prioridad y, opcionalmente, servicio. Un acuerdo específico prevalece sobre el general. Si no existe ninguno, se aplica el SLA anterior en horas. Los plazos corren de manera continua desde la radicación; no hay calendario laboral ni pausa automática en espera.
- Confirmar recepción registra fecha y responsable y toma el caso cuando está libre. La recepción se mide por separado de la primera respuesta pública.
- Coordinación puede reevaluar el servicio con motivo obligatorio. Recalcula vencimientos desde la radicación original. Cambiar la configuración por sí solo conserva los vencimientos de los casos ya creados.
- Kanban muestra los estados existentes, con hasta 30 tarjetas por columna, ordenadas por riesgo, prioridad y vencimiento. La lista permite consultar los demás casos. Área, búsqueda y «Asignados a mí» se conservan al pasar del tablero a la lista. Los avisos de la campana mantienen su propio alcance.
- Vincular casos exige coordinación en ambas áreas. Las dependencias obligatorias deben quedar resueltas o cerradas antes de resolver o cerrar el principal. Se rechazan ciclos y la reapertura de una dependencia cuyo principal siga finalizado. El retiro exige motivo y conserva trazabilidad. Los vínculos solo se muestran cuando la cuenta puede consultar ambos casos.
- Coordinación administra artículos en borrador, publicados o archivados. Los solicitantes consultan únicamente los publicados de sus áreas autorizadas. El contenido se representa como texto; los cambios concurrentes se rechazan para evitar sobrescrituras.

Las operaciones conservan control de versión, validación de permisos en servidor y protección antifalsificación. Las dependencias también se comprueban al finalizar solicitudes documentales y mantenimientos vinculados.

La vista previa consulta las reglas del servidor sin enviar el texto del asunto o la descripción. Si falla, retira los resultados anteriores. Al guardar se repite el cálculo con los datos y acuerdos vigentes y se fijan los vencimientos desde la radicación real. El historial conserva estado del servicio, alternativa, impacto, urgencia, prioridad, motivo y plazos. No se requieren tablas ni columnas nuevas para esta ampliación.

## Preparación local

El esquema adicional y sus procedimientos se preparan con `--preparar-mesa-servicios`; `--actualizar-tickets` también lo incluye. El inicializador restringe la actualización a `SigavSeguridad` en `DESKTOP-1PSCFFQ`. No instala reglas de prioridad o SLA institucionales de ejemplo ni modifica los casos existentes. La instalación del esquema no publica la aplicación.

```powershell
dotnet build SigavCCV.csproj --no-restore -o artifacts/mesa-servicios-app
dotnet artifacts/mesa-servicios-app/SigavCCV.dll --preparar-mesa-servicios
```

Reiniciar la instancia de la aplicación después de actualizar sus binarios. Si está abierta desde Visual Studio, detener la depuración y volver a iniciarla.

## Verificación

```powershell
dotnet build Tests/MesaServicios/MesaServiciosTests.csproj --no-restore -o artifacts/mesa-servicios-cierre
dotnet artifacts/mesa-servicios-cierre/MesaServiciosTests.dll .
dotnet build Tests/IntegracionTickets/IntegracionTicketsTests.csproj --no-restore -o artifacts/integracion-tickets-cierre
dotnet artifacts/integracion-tickets-cierre/IntegracionTicketsTests.dll .
node Tests/IntegracionTickets/verificar-formulario.cjs
```

Para comprobar el cálculo en el formulario real:

```powershell
dotnet artifacts/mesa-servicios-cierre/MesaServiciosTests.dll . --visual
# En otra terminal, mientras el host temporal esté listo:
node Tests/MesaServicios/Formulario.cjs
```

La prueba de navegador consulta el cálculo, cambia las condiciones, verifica errores de conexión y anchos móviles, y cierra el host temporal al terminar. No envía el formulario ni radica casos desde Chrome.

La primera suite utiliza cuentas, roles y áreas temporales en la base local, los retira al terminar y comprueba que los casos, SLA y permisos anteriores se conservan; la auditoría permanece. La suite de integración revierte su transacción y exporta el formulario Razor para comprobarlo en Chrome sin radicar tickets ni enviar correos. El navegador verifica los campos de Talento Humano, el cambio a Sistemas y la inicialización de formularios tras una actualización parcial; la prioridad se comprueba contra el servidor en la primera suite.

Verificación del 26 de diciembre de 2026: 57 comprobaciones funcionales de mesa de servicios, suite de integración aprobada y 9 comprobaciones del formulario en Chrome. La compilación de MesaServiciosTests terminó sin errores ni advertencias. La compilación de la suite anterior de integración terminó sin errores, con advertencia NU1900 por falta de acceso al índice de vulnerabilidades de NuGet.

La verificación posterior del panel por áreas amplía la suite a 74 comprobaciones aprobadas: valida todas las cifras, los listados de seguimiento y actividad reciente, coordinación de varias áreas, agente de una sola área, solicitantes, solicitudes personales a otras áreas y activación y retiro de administración global. Conserva los tickets, SLA y permisos institucionales existentes y retira los registros temporales de prueba.

La ampliación de radicación automática pasa 101 comprobaciones de servidor y 10 de navegador. Incluye estados y alternativas con los tres alcances de impacto, precedencia de matriz institucional, riesgo y emergencia, validación de acceso y valores, recálculo ante resultados enviados incorrectamente, trazabilidad, cambios rápidos, recuperación de errores y adaptación móvil.
