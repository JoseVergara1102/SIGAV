# Formatos institucionales de Talento Humano

Se revisaron los 28 archivos de `Downloads/THUMANO/FORMATOS` y se incorporaron al catálogo `/TalentoHumano/Formatos`. El botón **Formatos institucionales** aparece en las herramientas de Talento Humano cuando el usuario tiene acceso a alguno de los procesos relacionados.

Cada formato permite diligenciar un expediente, adjuntar evidencias, registrar actuaciones, enviar a revisión, aprobar con otro responsable, anular y finalizar mediante el flujo existente. Se puede imprimir el formato en blanco o diligenciado, generar su PDF y descargar el archivo original. Los listados de participantes, elementos, verificaciones y tareas se registran con una fila por línea; se adjunta el documento firmado como evidencia. Las escalas definidas se muestran como selectores cuando su interpretación es inequívoca.

## Hallazgos documentales

| Archivo o grupo | Hallazgo | Implementación |
| --- | --- | --- |
| GH-F-01 Requisición / Evaluación de desempeño | Código compartido entre documentos diferentes | Identificadores digitales distintos; se conserva el código de referencia junto al título. |
| GH-F-05 Selección | Contiene encabezado de GH-F-04 | Se identifica digitalmente como informe de selección GH-F-05. |
| GH-F-10 Inducción | Encabezados mezclados con GH-F-01 | Se identifica como GH-F-10. |
| GH-F-14 Permisos | Incluye un encabezado de dotación GH-F-13 | Se identifica como solicitud de permisos GH-F-14. |
| Vacaciones | El DOCX contiene una imagen; el nombre dice GH-FOR-19 y la imagen GT-FOR-19 | Campos transcritos de la imagen, con ambas referencias documentales. |
| EVALUACION DE COMPETENCIA.doc | Contenido Office Open XML con extensión DOC | Se distribuyen los mismos bytes con extensión DOCX; SHA-256 conserva la identidad del archivo recibido. |
| GH-F-03 Entrevista | Opcionado y Descartado se superponen en 6 | Se conserva concepto humano sustentado; no se aplica una clasificación automática ambigua. |
| Evaluación ponderada de competencias | El texto declara divisor 29 para competencias organizacionales | Se registra el resultado verificado por el evaluador; no se impone ese divisor sin revisión. |
| Competencias por comportamientos | Sin clasificación explícita para cero cumplimientos | Se registra calificación con evidencias y conclusión del evaluador. |
| GH-F-11 Inducción | Escala explícita 1, 3 y 5 | Selectores limitados a esos valores en los 28 comportamientos. |
| GH-F-09 Base de personal | Contiene nombres y datos diligenciados; no es una plantilla vacía | Se conserva bajo permiso de exportación de colaboradores. El formulario digital empieza vacío y no importa automáticamente el listado histórico. |
| GH-F-15 Matriz de capacitaciones | Incluye programación de 2017 e instructores diligenciados | Se conserva como original histórico; no crea actividades ni asignaciones actuales. |
| GH-FOR-20 Prueba | Cuatro categorías de valoración | Selectores Excelente, Buena, Regular y Mala en los diez factores. |
| Acta de entrega y paz y salvo | Solicitan claves de acceso | Referencias de transferencia o revocación; sin campo de contraseña. El acta de usuario de Sistemas sí la recibe: se guarda cifrada y la ve quien puede editar o imprimir el formato. |
| Dotación, convenio y paz y salvo | Fechas y nombres de responsables fijos | Campos diligenciables con responsables actuales y soportes autorizados. |
| Convenio de inducción | Contiene condiciones contractuales y personas prefijadas | Registro de condiciones revisadas y documento institucional autorizado; no genera esas cláusulas automáticamente. |
| Remisión ocupacional | Información administrativa del examen | Permiso específico SST; sin registro de historia clínica en el formulario. |
| Orden de compra | GC-FOR-06 vigente y una versión anterior en Biomédica | Una hoja para Sistemas, Mantenimiento y Biomédica; la versión anterior se conserva como formato propio de Biomédica. |
| Biomédica | GBIO-FOR-05, 06 y 07 repetidos en hojas distintas | Se imprimen como vienen; cada formato tiene su propio identificador. |
| Calidad y SST | SST-FOR-22, 23, 24, 26 y 38 repetidos; plan de auditoría y mediciones sin código | Se imprimen como vienen; la observación aparece en el catálogo. |
| Investigación de accidentes | El archivo recibido está diligenciado con un caso real | No se digitalizó. Falta una copia en blanco. |

La revisión es técnica y documental. No certifica vigencia jurídica de cláusulas o normas citadas en los originales. Los archivos fuente se conservan como referencia histórica sin modificar su contenido.

## Datos y permisos

Se utilizan `ThGestionIntegral`, `ThSeguimientoIntegral` y `ThEvidenciaIntegral`, sin crear tablas ni duplicar colaboradores. Los procesos documentales tienen código `fmt-<identificador>` y heredan el módulo operativo correspondiente. Consulta, creación, edición, aprobación, anulación, impresión y exportación exigen el permiso del proceso. Las evidencias conservan el acceso privado, control de concurrencia y auditoría existentes.

El controlador de gestión verifica los permisos de cada proceso en el servicio. El buscador recibe el módulo del proceso para permitir seleccionar colaboradores sin exigir un permiso adicional de gestión integral. Los originales están fuera de `wwwroot`, se descargan por un controlador autorizado y se comprueban contra el manifiesto SHA-256 antes de entregarlos.

La aprobación documental no registra automáticamente vacaciones, novedades de nómina, turnos, entrega de activos, creación de cuentas, verificaciones externas ni cambios contractuales. El catálogo ofrece acceso al módulo operativo para registrar esas actuaciones. Los formularios de aspirantes conservan su identificación y la referencia de vacante/candidato en los datos del expediente; no requieren crear una ficha laboral.

## Distribución y verificación

Publicar la aplicación con `Content/FormatosTH` y su `manifest.json` (incluidos en el proyecto). Esta entrega no requiere SQL adicional si la gestión integral ya está instalada. Reiniciar la aplicación para cargar la versión compilada. Si se trata de una instalación sin gestión integral, seguir primero `TalentoIntegral-Instrucciones.txt`.

Verificación reproducible sin modificar SQL Server:

```powershell
dotnet build SigavCCV.csproj --no-restore
dotnet run --project Tests/TalentoHumano/TalentoHumanoTests.csproj -- --formatos .
dotnet run --project Tests/TalentoHumano/TalentoHumanoTests.csproj -- --integral-catalogo
```

El primer conjunto comprueba integridad de los 28 originales, campos obligatorios, fechas, escalas, rechazo de campos ajenos, renderizado de los 28 formularios, permisos antes de descargar o persistir y PDF de muestra. Las salidas visuales quedan en `artifacts/validacion-formatos-th`. La generación PDF utiliza la configuración de Chrome/Edge ya existente; el host aislado de pruebas activa `Impresion:DesactivarSandbox` solamente en Development, igual que `EscenarioTh`.

Verificación realizada: compilación correcta, catálogo, 28 formularios Razor con buscador, reglas de diligenciamiento e integridad, denegación sin permisos, PDF de muestra y regresión de Gestión Integral. No se modificó SQL Server ni se ejecutó una prueba de persistencia contra una base real en esta entrega.

## Hojas de Sistemas

Diez formatos de Sistemas se diligencian y se imprimen sobre la misma plantilla (`Areas/TalentoHumano/Views/Formatos/Hojas`), con las medidas, los textos y los colores de los archivos originales. `FormatosSistemas.sql` (repetible) crea las listas y sus tres procedimientos; debe instalarse antes de publicar esta versión.

La prueba de punta a punta guarda registros, por eso solo acepta una copia de la base en LocalDB:

```powershell
$env:SIGAV_ENSAYO = 'Server=(localdb)\SigavEnsayo;Database=SigavSeguridad;Integrated Security=true;TrustServerCertificate=true'
dotnet run --project Tests/TalentoHumano/TalentoHumanoTests.csproj -- --hojas .
```
