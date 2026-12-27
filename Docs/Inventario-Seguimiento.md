# Consulta integral y seguimiento operativo

Se contrastaron los procesos del proyecto de referencia de solo lectura con la operación autónoma de SIGAV. Se estudiaron las consultas integrales, el rastreo de artículos, la semaforización de existencias y las capturas de temperatura y humedad. Se desarrollaron procesos propios con las tablas locales ya existentes; no se ejecutó código del proyecto de referencia ni se crearon conexiones de integración.

## Ficha integral del artículo

Disponible desde **Inventario → Catálogos → Ficha integral**. Reúne identidad, fabricante, presentación, unidad base, clasificación, datos sanitarios y controles físicos. La fecha asociada al registro se muestra separada de su vigencia: no se deduce el vencimiento a partir de una fecha ambigua.

Los totales físicos y valorizados incluyen todas las posiciones del artículo. La existencia utilizable excluye cantidades vencidas por fecha; no equivale a una liberación sanitaria ni considera una cuarentena. La pantalla muestra hasta 100 posiciones con existencia ordenadas por vencimiento, los últimos 20 movimientos, hasta diez precios de referencia y diez órdenes aprobadas o parciales con cantidades pendientes. Los enlaces de existencias, kardex y órdenes permiten continuar la consulta.

Los precios son referencias conservadas, no ofertas comerciales vigentes. No cambian el costo del inventario ni se asignan automáticamente a una compra. Las cantidades pendientes descuentan únicamente documentos aplicados; los borradores no simulan atención.

## Centro de alertas

Disponible en **Inventario → Alertas**. Los filtros por texto, tipo, bodega y prioridad actualizan los resultados mientras se escribe.

| Control | Criterio operativo |
|---|---|
| Vencimientos | Lotes con existencia y fecha hasta 90 días: vencidos críticos, próximos a 30 días de prioridad alta, restantes de prioridad media. |
| Reposición | Mínimos institucionales y reglas activas por bodega y artículo. Se excluye el inventario vencido; una existencia utilizable en cero tiene prioridad alta. |
| Registro sanitario | Vigencia explícita de la ficha vencida o próxima a 90 días. Una fecha de registro no se interpreta como vigencia. |
| Condiciones ambientales | Lecturas fuera de los límites del punto y con seguimiento pendiente. |

Son controles de seguimiento. No bloquean ni ajustan existencias por sí solos. Las prioridades y ventanas temporales son criterios de esta aplicación, no una afirmación de cumplimiento normativo.

## Control ambiental por bodega

Disponible en **Inventario → Control ambiental**.

1. Crear un punto e indicar su bodega, identificación y límites de temperatura y humedad. No se precargan rangos operativos; debe establecerlos la institución según sus productos y procedimientos.
2. Registrar fecha y hora de Colombia, temperatura, humedad, instrumento y observaciones. Antes de guardar se muestra la comparación con los límites del punto; el servidor vuelve a validar todos los valores.
3. Si alguna medición está fuera de los límites inclusivos, se crea una desviación pendiente y aparece en Alertas.
4. Documentar evaluación y acciones correctivas para resolver una desviación. Una medición normal no necesita resolución.
5. Una captura errónea se anula con motivo; no se edita ni elimina su medición original. Una corrección posterior se registra como nueva lectura.

Cada lectura conserva una fotografía de los límites usados al registrarse, su responsable, instrumento e identificador de solicitud. Cambiar la configuración no reclasifica el historial. Un punto con lecturas conserva su nombre y bodega; para cambiar de ubicación se crea otro. Pueden desactivarse puntos que dejan de utilizarse.

La lectura admite hasta dos decimales, temperatura entre -100 y 150 °C y humedad entre 0 y 100 %. Son límites técnicos de captura; no son rangos de almacenamiento aceptables por defecto. Se rechazan fechas futuras, puntos o bodegas inactivos, valores incompletos, solicitudes repetidas con datos distintos y versiones antiguas.

La repetición de una solicitud idéntica devuelve el registro original sin duplicar la medición ni su auditoría. Los rangos y las gestiones usan versiones de concurrencia y validaciones de permisos en el controlador y el procedimiento. Resolver requiere permiso de aprobación; anular requiere permiso de anulación. Las acciones quedan en la auditoría.

El registro ambiental no implementa sensores automáticos, certificación de instrumentos, recepción técnica por factura, cuarentena, liberación de lotes ni seguimiento ambiental por unidad de producto. No modifica cantidades o costos ni se comunica con sistemas asistenciales.

## Panel e instalación

El panel muestra prioridades, faltantes por bodega y una distribución visual del valor real de las seis bodegas con mayor inventario. Sin existencias aplicadas se presenta un estado vacío; no se inventan indicadores.

`InventarioSeguimiento.sql` agrega `IvRangoAmbiental`, `IvLecturaAmbiental`, `vw_Iv_Alertas` y los procedimientos `usp_Iv_RangoAmbiental`, `usp_Iv_LecturaAmbiental`, `usp_Iv_Seguimiento`. El inicializador local los instala de forma aditiva. La navegación y los permisos utilizan la base central existente; no se duplican usuarios, sedes o dependencias.

## Verificación

Las pruebas de negocio contienen 75 escenarios transaccionales. Los 25 escenarios nuevos verifican captura, límites inclusivos, fotografías históricas, precisión, fechas, estado de bodegas y puntos, concurrencia, reintentos, resolución, anulación, permisos, alertas y consistencia de la consulta integral.

`node Tests/Inventario/Interfaz.cjs --seguimiento` verifica panel, ficha integral, creación y cambio de un punto, captura normal y desviada, comparación inmediata, resolución, anulación, búsqueda en vivo y presentación móvil. El host aislado identifica y elimina sus registros sintéticos al terminar.
