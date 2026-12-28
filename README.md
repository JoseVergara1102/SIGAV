# SIGAV

La [ticketera y mesa de servicios](Docs/Mesa-Servicios.md) incluye tablero Kanban, recepción, evaluación de prioridad, acuerdos en minutos, dependencias entre casos y base de conocimiento, con permisos por área e integración con Talento Humano y Sistemas.

La [consulta de existencias](Docs/Inventario-Existencias.md) utiliza cargas verificadas en `SigavInventario`, con filtros por artículo, fabricante, unidad, bodega, ubicación, lote y fecha de corte, totales completos y exportación CSV.

Sistema Integral de Gestion Administrativa, desarrollado con ASP.NET Core y .NET 10.

## Configuracion

Instala el SDK de .NET 10 y configura la conexion a SQL Server mediante la variable de entorno ConnectionStrings__SigavSeguridadContext. Consulta los scripts y las instrucciones de Database para preparar la base de datos.

### Inicio por módulos y bases de datos

La conexión `SigavSeguridadContext` apunta a `SigavSeguridad`: usuarios, contraseñas, roles, permisos, navegación, Talento Humano, Nómina (tablas `Nm*`) y los demás módulos. Solo Inventario (`SigavInventarioContext`) y Contabilidad (`SigavContabilidadContext`) tienen base propia. Cada una se configura mediante `ConnectionStrings__<nombre>`. La clase `SigavNominaContext` agrupa el modelo de Nómina, pero usa la conexión de `SigavSeguridad`; la base `SigavNomina` ya no se utiliza ([traslado](Docs/Nomina-Traslado-Seguridad.md)). La conexión `OrigenNomina` utilizada para importaciones de Talento Humano sigue siendo un origen externo distinto.

Ejecuta `dotnet run -- --preparar-modulos` para agregar la navegación y los permisos de los nuevos módulos en `SigavSeguridad`, y ubicar Configuraciones en Activo Fijo → Sistemas. Este comando no crea cuentas y no cambia contraseñas ni datos de los módulos existentes. El alias `--preparar-sigav-nomina` ejecuta esta misma actualización de navegación.

Al abrir `/` se dirige a `/Cuenta/Login`. Tras validar las credenciales, el rol `USUARIO` entra directamente a Tickets; los demás roles ven un modal en `/Cuenta/SeleccionarModulo` con los módulos operativos autorizados para su cuenta. La selección se realiza después del login, incluso cuando solo hay un módulo disponible. El cambio obligatorio de contraseña tiene prioridad. Una sesión vigente conserva su autenticación al cambiar de módulo. El panel institucional se conserva en `/Home/Panel`.

Por ahora, Nómina, Contabilidad e Inventario están reservados exclusivamente a la cuenta `admin` con rol `Administrador`. Otras cuentas con ese mismo rol también quedan bloqueadas en esos módulos. La regla se conserva en el selector autenticado, la navegación y las rutas del servidor; los permisos por rol no permiten eludirla. No se muestran tarjetas de módulos sin autorización o de procesos futuros. La actualización de módulos retira permisos previos de estos módulos a otros roles y el editor rechaza nuevas asignaciones a esos roles.

Verificación del inicio: `dotnet run --project Tests/InicioSesion -- .`. Comprueba login, modal, roles, accesos y cierre de sesión mediante cuentas temporales en `SigavSeguridad` que se eliminan al terminar. El flujo se detalla en [Inicio de sesión y módulos](Docs/Inicio-Sesion-Modulos.md).

### Base operativa del módulo de Nómina

El inicio de Nómina contiene Empresas, Catálogos, Parámetros, Conceptos, Empleados, Contratos, Periodos, Novedades, Reglas, Bases, Liquidaciones internas, Obligaciones, Saldos, Vacaciones, Comprobantes, Preparación contable, Reportes, Preparación para producción y Guía del sistema. Los registros se guardan en tablas `Nm*` de `SigavSeguridad`, con procedimientos de escritura y consulta, versiones de concurrencia e historial. Los accesos siguen reservados a `admin` con rol `Administrador`.

Preparación: `dotnet run -- --generar-base-nomina --preparar-base-nomina`. El comando genera `Database/BaseNomina.sql`, instala las tablas de forma aditiva y agrega los accesos al menú. Se puede repetir; no importa empleados ni datos de Origen y no crea cuentas. Solo se incluyen nombres iniciales para tipos de contrato y medios de pago. No se precargan valores normativos ni empresas o empleados de ejemplo.

La estructura funcional toma como referencia los controladores de `AplicacionNominaAnterior/Nomina`: Empleado, Contrato, Periodos_nomina, Apertura_periodo, Concepto, Parametros_Anuales y Captura_de_novedades. Se conserva la separación entre identificación del empleado, condiciones del contrato, calendarios y captura de novedades. La [organización institucional](Docs/Nomina-OrganizacionInstitucional.md) se consulta directamente desde Configuración: Nómina utiliza esa ficha empresarial en contratos, periodos y consultas, sin mantener un formulario empresarial independiente. La [integración con Talento Humano](Docs/Nomina-TalentoHumano.md) utiliza un maestro único de colaboradores, contratos y cargos en Nómina, mediante vistas en Talento Humano, y consulta sus soportes aprobados. No existe sincronización automática con el origen externo `OrigenNomina`.

La captura de novedades requiere un periodo abierto y un contrato de la misma empresa, grupo y periodicidad. Bloquear el periodo impide modificar sus novedades; reabrir habilita correcciones. Se conservan los datos salariales del contrato y la naturaleza de los conceptos cuando ya tienen novedades. Las operaciones se registran junto con la fecha, usuario y registro afectado. No se ofrecen eliminaciones desde las pantallas para conservar las referencias.

Los [conceptos del origen de nómina](Docs/Nomina-ConceptosOrigen.md) se incorporan con `--importar-conceptos-origen`. Se conservan códigos, nombres, naturaleza e indicador salarial del origen y se archiva su configuración completa. Las coincidencias existentes no se sobrescriben; las unidades, bases y fórmulas requieren revisión antes de liquidar.

La [importación del ORIGEN remoto](Docs/Nomina-OrigenRemoto.md) utiliza `26.1.90.101\SRVCCVC / nomina_externa` exclusivamente en lectura. Incorpora empleados, contratos, catálogos y parámetros compatibles, y conserva préstamos, vacaciones, resultados y acumulados como históricos consultables desde **Información importada del origen de nómina**. Se ejecuta con `--importar-origen-remoto`; no activa pagos ni fórmulas del origen.

Esta etapa administra información base, importes manuales y cálculos internos por reglas SQL configuradas. Incluye obligaciones y cuotas, abonos documentales, saldos por fecha de corte, vacaciones administrativas, comprobantes históricos imprimibles y asientos internos balanceados con CSV y reverso. Todo el procesamiento se ejecuta en procedimientos almacenados. El alcance y los controles están en [Gestión y salidas SQL](Docs/Nomina-Gestion-SQL.md).

No hay liquidación oficial validada, depuración legal automática de bases o retención, pagos, PILA, integración contable ni nómina electrónica. Los comprobantes internos no acreditan pago; los CSV de maestros y novedades representan datos de entrada.

Pruebas: `dotnet run --project Tests/BaseNomina`. Verifica los formularios, duplicados, fechas, relaciones entre empresas, apertura y bloqueo, concurrencia, reportes, historial y protección de formularios. Crea registros temporales identificados con `NMTEST` y los elimina al finalizar; no cambia las credenciales de `admin`.

### Guía, producción y acceso a Tickets

Después del login, el rol `USUARIO` entra directamente a Tickets y los demás roles pueden elegir Tickets en el modal si tienen acceso. Se reutilizan los permisos `tk.*`: el ingreso inicial no concede permisos nuevos y dirige a la primera función autorizada, incluso cuando la cuenta solo tiene acceso a sus propias solicitudes.

Nómina incorpora **Guía del sistema** (`/Nomina/Guia`) y **Preparación para producción** (`/Nomina/Produccion`). La Guía describe uso, errores, responsables, evidencias de aceptación y fuentes oficiales. La preparación consulta empresa y vigencia, comprueba datos registrados y muestra los procesos que faltan. Estas comprobaciones no certifican cálculos, pagos ni cumplimiento normativo y no habilitan funciones que todavía no existen.

El inventario funcional completo se conserva en [Docs/Nomina-Produccion.md](Docs/Nomina-Produccion.md), generado con `dotnet run -- --documentar-nomina`. Incluye las diferencias entre la base operativa actual y una nómina de producción, además de casos de aceptación y secuencia de puesta en marcha. El alcance depende del régimen del empleador y requiere confirmar banco, operador PILA, modalidad de nómina electrónica, interfaces e históricos.

### Procesos almacenados de Nómina

Las reglas de guardado y cambios de periodo, el diagnóstico y el cálculo interno se ejecutan en SQL Server. C# transporta parámetros y presenta resultados. `SigavNominaContext.SaveChanges` está bloqueado para evitar escrituras alternativas. Los scripts y el alcance están descritos en [Docs/Nomina-Procesos-SQL.md](Docs/Nomina-Procesos-SQL.md).

Se incorporan **Reglas de cálculo**, **Días y bases** y **Liquidaciones internas**. El motor SQL conserva versiones de reglas, insumos, líneas y totales; permite revisión, aprobación, cierre y reversos internos. Evita operaciones duplicadas y bloquea la reapertura de captura con resultados vigentes. Actualmente solo admite pruebas internas y requiere bases explícitas; no constituye una liquidación oficial completa ni habilita pagos o reportes a terceros.

Ejecuta dotnet restore y dotnet run desde la carpeta del proyecto.

## Presentación y navegación

El panel principal organiza la lectura en **Prioriza, Gestiona y Evalúa**. El explorador permite desplegar los procesos de cada área, buscar sin distinguir tildes y filtrar favoritos. Los accesos corresponden a los permisos de la sesión.

En los paneles, **Con pendientes** concentra la consulta en indicadores con registros pendientes. Las etiquetas distinguen revisión prioritaria, seguimiento y ausencia de pendientes en cada indicador; las cifras de diferentes tarjetas no deben sumarse.

El botón **Presentar** de la barra superior amplía el contenido y conserva la vista al navegar durante la sesión de la pestaña. Se sale con **Esc** o **Volver a la vista de trabajo**. La guía de ayuda explica el propósito, los pasos, las evidencias y las responsabilidades de cada proceso, agrupados por área.

Las pruebas de interfaz existentes están en `Tests/InterfazUsuarios/DashboardsBrowserTests.cjs`. Después de ellas, `ExperienciaBrowserTests.cjs` comprueba exploración, filtros, presentación, ayuda, movimiento reducido y anchos de 320, 390 y 1440 píxeles. Ambas utilizan un host local de pruebas y Chromium con CDP; las capturas se guardan en `artifacts/experiencia-institucional`.

## Procesos de Sistemas y Talento Humano

Desde la ficha de un colaborador, los accesos de continuidad abren contratos, documentos, certificados, vacaciones, novedades, turnos, cursos y préstamos con la persona seleccionada. Al guardar datos básicos se puede continuar directamente al contrato, al expediente o a la ficha. La cuenta de portal se propone automáticamente cuando existe una única coincidencia con la identificación; la vinculación se realiza al guardar.

En la carga administrativa de documentos, un archivo idéntico del mismo colaborador y categoría reutiliza el registro pendiente o aprobado. Se conservan su título y revisión y se descarta la copia física del intento repetido. Los documentos rechazados o anulados no bloquean una nueva carga.

Los formularios POST bloquean el segundo envío mientras se procesa el primero, incluidos los botones de continuidad y guardado parcial. Las descargas y los formularios que cancelan la navegación para usar AJAX mantienen su comportamiento.

En Sistemas, iniciar una orden asignada al usuario registra también su recepción. Un reenvío idéntico de programación reutiliza una orden abierta del mismo autor, equipo, tipo, fecha, técnico, proveedor y descripción. Las comprobaciones y el cierre técnico se completan en un formulario y se guardan en una transacción. **Guardar avance** conserva también las comprobaciones parciales; los errores de cierre muestran el formulario con los datos introducidos.

Cuando el cierre deja el equipo operativo, las incidencias abiertas o en atención vinculadas a esa orden pasan a resueltas y remiten al informe técnico. Se conservan las soluciones anteriores. Un resultado fuera de servicio mantiene pendiente la incidencia; el cierre definitivo del caso y la revisión del coordinador siguen siendo decisiones autorizadas.

Validación de estos flujos con datos temporales y limpieza automática:

```powershell
dotnet run --project Tests/TalentoHumano/TalentoHumanoTests.csproj -- . --agilidad
dotnet run --project Tests/ActivoFijo/ActivoFijoTests.csproj -- . --agilidad
node Tests/InterfazUsuarios/EnviosFormularioTests.cjs
```

## Correos personalizados de Talento Humano

Las comunicaciones nuevas incorporan automáticamente el saludo con el nombre completo de cada colaborador. Al seleccionar un destinatario, la vista previa consulta su nombre y correo desde la ficha. Los grupos conservan mensajes individuales y permiten revisar cada destinatario en el detalle del borrador.

El período es opcional y libre: el formulario sugiere enero a diciembre y admite textos como `Enero 2027` o `Primera quincena de febrero`. Se incorpora al asunto y al mensaje; al editarlo se reemplaza el período anterior conservando el contenido. Las plantillas nuevas no contienen campos entre corchetes. Las comunicaciones anteriores siguen reconociendo el marcador de nombre sin distinguir mayúsculas; los marcadores pendientes se bloquean antes de autorizar y antes de contactar el servidor de correo.

Pruebas con transporte simulado, sin enviar correos reales:

```powershell
dotnet run --project Tests/ComunicacionesTalento/ComunicacionesTalentoTests.csproj -- . --integracion
node Tests/ComunicacionesTalento/EditorTests.cjs
```

## Colaboradores nuevos desde el origen de nómina

En Talento Humano / Colaboradores / Importar, la consulta del origen de nómina omite documentos que ya están registrados en SIGAV. Consulta el último contrato antes de evaluar su estado: los contratos liquidados no recuperan por error un contrato activo anterior. Por defecto incluye solo activos; la opción de inactivos y retirados permite revisar el histórico. Cada fila válida puede seleccionarse antes de confirmar. La confirmación vuelve a verificar los documentos y conserva las fichas que aparecieron desde la vista previa.

El catálogo de identificación se lee desde nómina y se convierte a los códigos de SIGAV, incluidos CC y TI. Un tipo ausente o inactivo en SIGAV queda señalado para corregirlo, sin bloquear la incorporación de las otras filas válidas. La consulta no cambia datos en Nómina externa ni crea automáticamente cuentas, cargos o tipos de identificación.

El origen puede establecerse mediante `ConnectionStrings__OrigenNomina`. Alternativamente, el comando `--configurar-origen-nomina` toma la conexión de la variable temporal `SIGAV_NOMINA_CONNECTION`, comprueba el acceso y la guarda protegida en `App_Data/Nomina`, fuera del control de versiones. En Windows las claves quedan protegidas para la cuenta que ejecuta la aplicación; debe configurarse bajo esa misma cuenta. No se incluyen credenciales en el código.

`--revisar-origen-nomina` genera un resumen y los Excel de faltantes en `artifacts/nomina-validacion`, sin insertar colaboradores. Las pruebas de confirmación usan datos temporales:

```powershell
dotnet run --project Tests/TalentoHumano/TalentoHumanoTests.csproj -- . --nomina
```

## Información salarial

La sección **Talento Humano / Salarios de colaboradores** muestra el salario base en COP, la fecha de vigencia, el origen y el historial. También aparece en la ficha integral a los perfiles con permiso `th.salarios`. Los permisos iniciales se asignan a Administrador y Talento Humano; el portal del colaborador y los demás roles no reciben acceso administrativo.

La actualización desde el origen de nómina cruza tipo y número de identificación con el último contrato y consulta `sueldo_basico`. La fecha se toma del último aumento registrado o, si falta, del inicio del contrato. Se conservan los valores manuales; las coincidencias ambiguas, importes inválidos y fechas futuras quedan pendientes de revisión. Un dato ausente permanece sin registrar. La auditoría general conserva la trazabilidad sin publicar los importes; el historial salarial requiere el permiso del módulo.

Instalación aditiva y pruebas con datos temporales:

```powershell
dotnet run -- --actualizar-salarios-th
dotnet run --project Tests/TalentoHumano/TalentoHumanoTests.csproj -- . --salarios
```

La instalación crea las tablas, procedimientos y permisos mediante `Database/ActualizarSalariosTalento.sql` y `Database/SalariosTalento-Navegacion.sql`. La incorporación de colaboradores puede participar en una transacción externa para que el alta, sus prerrequisitos y la carga salarial se confirmen o reviertan juntos.

La [liquidación mensual](Docs/Nomina-Liquidacion-Mensual.md) agrupa quincenas y presenta devengos, deducciones y neto por colaborador. Incluye calendario, preparación de bases por lote, revisión, comprobantes y exportación. Requiere la matriz de reglas vigente de la empresa.
