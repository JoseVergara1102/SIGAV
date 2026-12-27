# SIGAV Inventario

El módulo utiliza la conexión independiente `SigavInventarioContext` y la base `SigavInventario` en la instancia local configurada en el proyecto. No utiliza la base de Nómina para guardar operaciones. Usuarios, roles, permisos, sedes y dependencias se consultan en `SigavSeguridad`; no se duplican esos maestros. La integración con sistemas asistenciales y la contabilización quedan para una etapa posterior.

## Preparación

La [consulta local de existencias](Inventario-Existencias.md) incorpora información histórica desde un archivo verificado y ofrece filtros por unidad, fabricante, grupo, bodega, ubicación, lote y corte, con totales y exportación. Todas esas consultas se resuelven en `SigavInventario`; no requieren conexiones al origen. Los movimientos propios y su valoración se conservan separados.

Ejecutar la aplicación con `--preparar-inventario` desde la carpeta del proyecto y con el entorno de configuración correspondiente. El inicializador comprueba tanto la conexión como el servidor real, crea la base independiente si no existe e instala los scripts de forma aditiva. No modifica bases de origen externas.

Los scripts `Inventario.sql`, `InventarioConsultas.sql` e `InventarioConteos.sql` pertenecen a `SigavInventario`. `InventarioNavegacion.sql` pertenece a `SigavSeguridad`. La instalación inicial agrega unidades y categorías genéricas, pero no crea artículos, proveedores, bodegas, compras ni existencias de ejemplo.

Se conserva la restricción de acceso existente para los módulos nuevos: cuenta `admin` con rol `Administrador`, usuario y rol activos, módulo habilitado y permiso de la operación. Los controladores comprueban permisos y antifalsificación, y los procedimientos verifican nuevamente el usuario y la acción.

## Procesos disponibles

- Catálogos: artículos, unidades base, categorías, bodegas y proveedores. Las bodegas enlazan las sedes y dependencias existentes. Un artículo con documentos conserva su unidad y manejo de lote y vencimiento.
- Compras: borrador, aprobación y recepción parcial o completa. Cada recepción conserva su relación con la línea de la orden y no puede sobrepasar su cantidad pendiente.
- Solicitudes internas: solicitud por dependencia, aprobación y entregas parciales desde una bodega.
- Documentos: saldo inicial, entrada de compra, salida de consumo, traslado, ajustes de entrada y salida, devolución a proveedor y devolución de consumo. Las devoluciones se preparan desde el documento original aplicado.
- Existencias: saldos valorizados por artículo, bodega, lote y vencimiento, filtros por vencidos o próximos a vencer y exportación CSV.
- Kardex: movimientos en orden de registro, referencia del documento, usuario y saldo resultante por lote. Incluye originales y contrapartidas de reversión.
- Conteos físicos: fotografía de los saldos con existencia, captura de cantidades físicas y aplicación de diferencias. Un cambio posterior del saldo, o un nuevo saldo con existencia en la bodega, impide aplicar una fotografía desactualizada.
- Auditoría: registro de guardados, aprobaciones, confirmaciones, anulaciones, reversiones y conteos. Se conservan las evidencias de los documentos y sus referencias.

## Valoración y estados

Guardar un borrador no altera las existencias. Confirmar aplica todas sus líneas dentro de una transacción, con bloqueo de operación para impedir sobreconsumos concurrentes. Se comprueban versiones de registros para rechazar ediciones o confirmaciones sobre una pantalla desactualizada. Un identificador único de envío impide duplicar borradores por reenvío.

Las cantidades tienen cuatro decimales y el costo unitario seis. Los valores de saldo, detalle y kardex conservan seis decimales. Las entradas reciben el costo unitario neto suministrado por el usuario. Las salidas, incluidos los traslados y devoluciones a proveedor, utilizan el promedio del saldo seleccionado. Las devoluciones de consumo utilizan el costo de la salida original. Una salida total lleva cantidad y valor a cero. La base de valoración corresponde a cada combinación de artículo, bodega, lote y vencimiento.

La orden de compra es un documento operativo con costos estimados. No liquida IVA, retenciones, cuentas por pagar ni facturas electrónicas. El costo neto registrado debe reflejar la base de valoración que corresponda al producto; no se calcula automáticamente una política tributaria.

Los documentos aplicados no se editan. La reversión crea un documento y movimientos contrarios, conserva el original con estado `Revertido` y exige resolver primero los documentos posteriores que dependen de sus saldos o referencias. El borrador se puede anular sin modificar existencias. Los conteos aplicados se corrigen mediante un nuevo conteo.

No se permiten cantidades negativas en saldo, devoluciones superiores a su origen, recepciones mayores al pendiente ni una confirmación repetida. Los productos vencidos solo pueden salir mediante devolución a proveedor o ajuste de salida; no se pueden ingresar, trasladar o consumir. Las fechas de aplicación no pueden preceder a movimientos ya registrados para el mismo saldo. La fecha del documento y la fecha real de registro permanecen diferenciadas en el kardex.

Los mínimos y máximos del artículo son institucionales; el panel compara el mínimo con el total de existencias. Los conteos incluyen los saldos con existencia al abrirlos: los artículos o lotes no registrados se incorporan mediante una entrada o ajuste soportado.

## Controles de preparación operativa

`InventarioPlanificacion.sql` agrega niveles de reposición por artículo y bodega, y periodos de inventario. Reposición muestra cantidades físicas, vencidas y utilizables y calcula un sugerido cuando falta inventario. La sugerencia no genera compras ni reservas. Los mínimos institucionales de la ficha del artículo continúan siendo independientes de estas reglas.

Los cierres mensuales protegen meses finalizados y conservan fotografías de saldos. Se rechazan borradores pendientes al cerrar y operaciones que afecten un mes cerrado o una fecha anterior a otro cierre vigente. La reapertura requiere resolver primero cierres posteriores y conserva auditoría. No se cierra automáticamente ningún periodo durante la instalación.

La ficha técnica incorpora fabricante, presentación, concentración, principio activo, ATC, refrigeración y vigencia del registro. Son datos descriptivos: no convierten unidades ni implementan la recepción técnica o el control ambiental.

La especificación de procesos, decisiones y alcance pendiente se conserva en [Preparación de procesos](Inventario-Preparacion-Procesos.md). La fase posterior de carga manual de maestros se describe en [Carga de maestros](Inventario-Carga-Maestros.md). El módulo funciona con su propia base y no incorpora conexiones de intercambio.

## Verificación

La entrada de remisiones completas en consignación, la consulta integral de artículos, la clonación de compras, las evaluaciones, el presupuesto y los indicadores ABC se detallan en [Abastecimiento y análisis](Inventario-Abastecimiento-Analisis.md). Las entradas consignadas conservan propiedad del proveedor y no se mezclan con el inventario propio.

La consulta integral, el centro de alertas, las mejoras del panel y el flujo de control ambiental se describen en [Seguimiento operativo](Inventario-Seguimiento.md). El control ambiental tiene rangos configurables por punto, mediciones con fotografía histórica de sus límites y seguimiento auditado de desviaciones. La recepción técnica y la cuarentena siguen siendo procesos independientes pendientes.

`dotnet run --project Tests/Inventario/InventarioTests.csproj -- .` ejecuta escenarios de negocio con fixtures dentro de transacciones que se revierten. Comprueba separación de bases, valoración, saldos negativos, lotes, vencimientos, recepciones parciales, solicitudes, devoluciones, reversiones, conteos y permisos.

Para interfaz, ejecutar el mismo proyecto con `. --servidor`. Se inicia una instancia aislada en el puerto 5218 y se crean fixtures identificados. `node Tests/Inventario/Interfaz.cjs` usa un navegador aislado con depuración en el puerto 9237. Al terminar escribe una señal de cierre; el host elimina sus documentos, saldos, auditoría y maestros sintéticos, además de la sesión temporal. Si la prueba falla, el host permite inspección durante un máximo de 25 minutos y también se puede cerrar creando `artifacts/inventario-interfaz/detener`.
