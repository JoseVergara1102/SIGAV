# Revisión funcional de Contabilidad e integración

## Alcance

Revisión del 26 de diciembre de 2026 sobre las bases locales `SigavContabilidad`, `SigavInventario`, `SigavNomina` y la información de activos en `SigavSeguridad`. Se contrastaron los flujos del proyecto local de referencia: consulta de comprobantes, anexo de balance, cartera, validaciones de la nota contable, reversión, centros de costo y cierre. El libro continúa en paralelo; no se cambió su condición de libro oficial ni se contabilizaron operaciones institucionales.

## Correcciones de consulta

- Balance de prueba: cuenta de grupo y subcuentas, tercero, centro y búsqueda delimitan las filas y sus totales. El resumen se calcula sobre las cuentas incluidas y no sobre todo el libro.
- Situación financiera, resultados, mayor, patrimonio, centros, retenciones y consolidado de exógena aplican los filtros contables de su consulta. El mayor incluye también cuentas de detalle cuya jerarquía tiene menos niveles.
- El detalle de cartera totaliza únicamente los documentos buscados. Una búsqueda sin resultados tiene total cero. Las búsquedas SQL tratan porcentajes, corchetes y guiones bajos como texto literal.
- Centros y patrimonio disponen de recuentos y resúmenes coherentes con sus filas. El panel utiliza el mismo corte para saldos e indicadores del ejercicio.
- Comprobantes incorpora selección de tercero y conserva ese filtro al exportar. La paginación conserva los filtros y evita duplicar `Pagina`/`pagina`.
- Fechas invertidas, periodos inexistentes, identificadores desconocidos y filtros con formato inválido tienen respuestas controladas. Las exportaciones que exceden el límite de filas se rechazan con una explicación; no se entrega un archivo parcial silenciosamente.
- Los importes de pantalla conservan sus centavos, incluidos los valores negativos pequeños. Los nuevos planes de diferidos distribuyen centavos y dejan el ajuste en la última cuota; no se modificaron planes existentes.

## Tesorería y formularios

Los otros conceptos de recaudo y pago permiten elegir y enviar su centro de costo, necesario para comisiones, gastos y descuentos. Cambiar o limpiar el tercero retira sus cruces y totales anteriores. Las respuestas de búsqueda o de documentos que llegan tarde se descartan. Los buscadores y las consultas de documentos abiertos no se almacenan en caché.

El servidor rechaza líneas con importes ilegibles, exceso de decimales, fechas inexistentes o códigos demasiado largos. Los errores de datos y las versiones inválidas muestran una respuesta controlada. Se mantienen la inmutabilidad del libro, las restricciones de periodos, las exigencias de cuentas y la protección de comprobantes importados.

## Integración entre módulos

En **Contabilidad → Integración** se añadieron **Validación de módulos** y **Centros**.

La validación muestra documentos de Inventario, asientos reales de Nómina, reglas sin cuentas y datos financieros de activos. Permite buscar, filtrar por módulo/estado/fechas, paginar y exportar. Los enlaces llevan al hecho contable o al registro de origen cuando el usuario tiene permiso. Es una revisión de información y pendientes; no contabiliza automáticamente adquisiciones ni depreciación.

Las equivalencias relacionan los identificadores propios de centros de Nómina y dependencias de bodegas con centros contables activos. Una coincidencia exacta de código puede usarse sin equivalencia explícita. Guardar una equivalencia conserva los catálogos de origen, tiene control de versión y deja auditoría. Para incorporarla a hechos ya recibidos y pendientes se debe volver a buscar hechos; los asientos contabilizados conservan su información.

### Inventario

Se reciben entradas, salidas, devoluciones, ajustes y reversiones aplicadas. El componente se agrupa por categoría y usa las cuentas explícitamente configuradas en la regla. Repetir la recepción no duplica movimientos. La reversión del origen conserva el comprobante original y permite su reversión contable; un hecho reversado no se devuelve automáticamente a pendientes.

La copia consultable de existencias contiene cantidades, no costos. Por ello no permite certificar una conciliación monetaria ni generar una apertura de inventario por sí sola. La validación señala este punto y su corte. Los movimientos operativos propios con costo y reglas contables sí utilizan el circuito de integración.

### Nómina

Se reciben únicamente asientos reales de liquidaciones aprobadas o cerradas correspondientes a la empresa configurada en el libro. Los asientos y liquidaciones de prueba se excluyen. Se incorporan a Contabilidad los terceros necesarios que aún no existen, sin reemplazar sus datos contables anteriores.

La recepción refresca los pendientes cuando cambia su información de centros. La contabilización vuelve a verificar el estado del origen. Si una liquidación se reversó después de recibirla y antes de contabilizarla, se omite sin crear un asiento. Si ya afectó el libro, se recibe una reversión independiente con la fecha de su traza. La validación del periodo sigue vigente: una reversión no se fuerza en un mes cerrado.

### Activo Fijo

Se revisan Sistemas, Mantenimiento y Biomédica. Se señalan costo faltante, residual incompatible, vida útil o fecha faltante y soporte de adquisición incompleto. Los datos correctos quedan disponibles para revisión financiera. No se infieren cuentas ni se duplican compras que ya pudieran estar causadas a un proveedor. La depreciación contable continúa fuera de esta integración automática.

## Configuración pendiente y límites

En la revisión de datos locales se encontraron **2.318.181 movimientos**, neto global **0** y **ningún comprobante descuadrado**. La última carga histórica conserva corte **13-11-2026**, con **0 diferencias** en sus controles. Esto verifica el libro cargado; no extiende su corte hasta el día actual.

Se identificaron **6 reglas activas de Inventario sin cuentas configuradas** y **99 activos vigentes, los 99 sin costo registrado**. La copia de existencias consultable tampoco incluye costos. Son pendientes concretos para preparar la integración financiera; las nuevas pantallas los hacen visibles y no los sustituyen por valores o cuentas supuestos.

Las cuentas de las reglas de Inventario deben ser definidas por Contabilidad; no se inventaron cuentas ni contrapartidas. Las equivalencias de centros y los costos/soportes faltantes de activos se presentan como pendientes verificables. La exógena y los certificados siguen siendo preparatorios y no reemplazan la validación de las obligaciones tributarias aplicables.

Las consultas y procesos normales utilizan las bases propias de SIGAV. El proyecto de referencia se inspeccionó en modo de lectura y no se añadió ninguna conexión operativa a sus bases.

## Verificación

`Tests/Contabilidad` combina la regresión del libro existente con escenarios de importes calculados, filtros, paginación, validación de datos, entradas/reversiones de Inventario, asientos/reversiones de Nómina y activos temporales. Cada escenario usa una transacción que se revierte.

La prueba de Chrome recorre las pantallas y comprueba búsquedas, formularios, filtros, navegación, impresión y adaptación móvil. Los casos de respuestas tardías utilizan respuestas controladas para reproducir la carrera; las búsquedas normales y los procesos contables se prueban contra los servicios reales. El sitio temporal desactiva el trabajador de comunicaciones y retira exclusivamente los borradores de su ejecución.

La vista previa de hechos se verifica expresamente para reversiones: muestra sus líneas y deshace la transacción de simulación. Consultar el detalle no confirma la reversión ni cambia el estado de un hecho existente.
