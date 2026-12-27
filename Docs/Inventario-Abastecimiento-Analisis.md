# Consignación, compras, presupuesto y análisis

Los procesos funcionan en `SigavInventario` con la conexión local del proyecto. Usuarios, permisos y navegación usan la seguridad central existente. No se agregaron conexiones ni se efectuaron cambios en sistemas externos.

## Entrada de mercancía en consignación

En **Inventario → Consignación → Ingresar remisión** se registra una cabecera con proveedor propietario, bodega de custodia, fecha, número de remisión y observaciones. Una sola remisión admite hasta 1.000 renglones; cada renglón conserva artículo, cantidad, lote, vencimiento y valor unitario de referencia. Se admiten varios renglones del mismo artículo y lote, conservando sus referencias individuales y precios.

Los productos pueden agregarse uno a uno con búsqueda mientras se escribe o pegarse desde una hoja de cálculo. El formato por fila, separado por tabulaciones, es:

```text
Código interno    Cantidad    Valor unitario de referencia    Lote    Vencimiento AAAA-MM-DD
```

Se usan decimales con punto, sin separadores de miles ni encabezados. El valor de referencia puede ser cero si no fue informado. Lote y vencimiento se dejan vacíos cuando no aplican al artículo. La identificación de los códigos se valida en una consulta local; si falta un código o tiene varias fichas de referencia posibles, no se agrega parcialmente esa carga. Un código ambiguo debe sustituirse por el código interno que distingue fabricante y presentación.

Guardar conserva un borrador y no registra custodia. Confirmar aplica todos sus renglones en una transacción, comprueba proveedor y bodega activos, artículos, lotes, fechas y cierre de periodos. No se permite duplicar una remisión vigente de entrada para el mismo proveedor. La solicitud de guardado es idempotente: el mismo identificador con el mismo contenido devuelve el documento existente; contenido distinto se rechaza.

La mercancía del proveedor se registra en tablas de consignación y no aumenta saldos, costos, activos ni presupuesto del inventario propio. Su valor referido es informativo; los renglones sin valor se identifican por separado.

Desde una entrada aplicada se prepara una devolución parcial o total. Cada renglón conserva su referencia original y su valor unitario, y solo puede descontarse la cantidad todavía disponible de ese renglón. Un artículo que se inactivó posteriormente puede devolverse. Se permite anular borradores y revertir operaciones aplicadas con motivo. Para revertir una entrada primero deben resolverse las devoluciones vinculadas. Los registros y su auditoría se conservan.

Esta entrega implementa entrada, custodia, consulta y devolución. No implementa consumo de consignación, adquisición de la mercancía, facturación del proveedor ni contabilización. El consumo propio no puede utilizar automáticamente mercancía consignada.

## Consulta integral de artículos

En **Inventario → Consulta integral** se filtra por texto, fabricante, código interno o de referencia, categoría, bodega, estado y propiedad. Las filas distinguen cantidad propia, utilizable por vencimiento, vencida, valor propio, cantidad consignada y valor referido consignado. No se suman cantidades de artículos con diferentes unidades en los indicadores globales.

La ficha integral conserva su consulta técnica, movimientos, órdenes y precios y agrega las primeras 20 posiciones de custodia por proveedor y remisión, enlazadas a su documento. Los saldos mostrados en la consulta integral son actuales; no son una fotografía histórica de consignación.

## Clonar órdenes de compra

**Compras → Abrir orden → Clonar orden de compra** crea una orden nueva en borrador con todos los artículos, cantidades y costos estimados originales, fecha actual y referencia a la orden de origen. No hereda aprobaciones, recepciones, documentos, atención ni reservas de presupuesto. Se pueden clonar compras históricas que mantengan proveedor, bodega y artículos activos; una solicitud interna no se convierte en compra mediante este proceso.

La copia exige la versión vigente y tiene identificador de solicitud para evitar duplicados por reintentos. Su aprobación posterior vuelve a comprobar el presupuesto vigente del nuevo mes.

## Evaluación de proveedores

En **Inventario → Proveedores** se consultan proveedores calificados y pendientes de evaluación. Cada evaluación registra fecha, referencia, observaciones y cinco criterios de 1 a 5: calidad, cumplimiento, documentación, servicio y precio. Tienen igual peso; el puntaje sobre 100 es cuatro veces la suma de los criterios. Los criterios son evaluaciones del usuario, no medidas automáticas de puntualidad.

La evaluación puede ser general o asociarse a una orden del proveedor con recepción aplicada y fecha no posterior a la evaluación. Solo se permite una evaluación vigente por orden. Los resultados se muestran como Excelente desde 90, Bueno desde 75, Seguimiento desde 60 y Requiere mejora por debajo de 60. Son criterios operativos de la aplicación, no una certificación del proveedor.

El promedio del proveedor usa sus evaluaciones vigentes. Sin evaluaciones se presenta **Sin calificar**, no una calificación cero. No se editan evaluaciones aplicadas: se anulan con motivo y se conserva la evidencia original, su responsable y auditoría. La anulación retira su puntaje del promedio y permite registrar una corrección.

## Control del presupuesto

En **Inventario → Presupuesto** se asigna un cupo mensual por bodega. El control se aplica donde existe un cupo configurado; no se presume un presupuesto para meses o bodegas sin configurar. Un monto cero es un cupo configurado que impide nuevas compras.

| Componente | Regla |
|---|---|
| Autorizado | Monto del mes y bodega, con justificación auditada. |
| Comprometido | Cantidades pendientes por recibir de órdenes de compra aprobadas o parciales, multiplicadas por su costo estimado. |
| Ejecutado | Valor real de entradas aplicadas, menos devoluciones aplicadas valoradas proporcionalmente al costo de compra original de sus renglones. |
| Disponible | Autorizado menos comprometido y ejecutado neto. |

Una recepción ligada a una orden conserva el mes presupuestal de esa orden, aunque se reciba en otro mes. Las entradas sin orden se imputan al mes de su documento. Cada recepción sustituye el compromiso recibido por el costo real, evitando contabilizar ambos valores a la vez. La consignación, los saldos iniciales, ajustes y traslados no ejecutan compras.

La comprobación del cupo está dentro de las transacciones que aprueban órdenes y procesan entradas, devoluciones o reversiones. Si una recepción más costosa supera el disponible, se revierte toda la operación. La reversión de una devolución también puede requerir ampliación si el cupo liberado ya se utilizó. Anular una orden sin recepciones libera su compromiso.

Las devoluciones liberan cupo al valor proporcional de la recepción original, no al costo promedio que tenga el kardex posteriormente. Así, un cambio del promedio no libera más presupuesto que el correspondiente a la compra devuelta. Las ampliaciones y reducciones requieren motivo; el monto no puede quedar por debajo de la exposición existente. El mes y la bodega de un presupuesto no cambian mediante edición. Los importes se expresan en COP; el control no calcula impuestos, obligaciones de pago ni asientos contables.

## Indicadores de inventario

**Inventario → Indicadores y Pareto** permite seleccionar periodo, bodega y categoría. Los movimientos y sus reversiones se clasifican por su documento de origen y conservan su signo y fecha documental.

- Inventario propio al corte y al inicio del periodo.
- Compras netas de entradas y devoluciones al proveedor.
- Costo de consumo neto de salidas y devoluciones de consumo.
- Inventario promedio como media de los valores de apertura y cierre.
- Rotación como consumo neto dividido por inventario promedio.
- Días de inventario como promedio dividido por consumo neto, multiplicado por los días del periodo.
- Cobertura del catálogo: artículos actualmente activos con existencia utilizable al corte frente al catálogo activo actual. No representa nivel de servicio clínico.
- Valor vencido al corte, movimiento mensual de costos, órdenes del periodo completadas y disponibilidad de presupuestos configurados.

Rotación y días se muestran sin resultado cuando no hay consumo neto o promedio positivos. No se crean muestras de actividad para llenar gráficos vacíos. Los traslados no duplican compras ni consumo. Órdenes y presupuestos abarcan todas las categorías de las bodegas seleccionadas, y se identifican así en pantalla.

## Pareto por costo

Disponible dentro de Indicadores, con bases separadas de consumo, compras o valor de existencias al corte. Se ordenan artículos por costo monetario, no por cantidades de unidades diferentes. La curva acumula el costo positivo de toda la consulta, aunque la tabla esté paginada o el gráfico muestre solo los primeros 12 artículos.

La clase A incluye los artículos hasta cruzar el 80 %; B hasta cruzar el 95 %; C el resto. El artículo que cruza un umbral permanece en la clase que venía acumulando. Los costos netos cero o negativos no se distribuyen en la curva; el neto negativo excluido se informa por separado. Los filtros modifican el conjunto y su denominador global de forma consistente.

## Objetos y verificación

`InventarioAbastecimiento.sql` instala consignación, presupuestos, evaluaciones y sus procesos auditados. `InventarioAnalitica.sql` agrega consultas integrales e indicadores. El inicializador local los incluye de forma aditiva. No hay dependencias de bases externas ni copias nuevas de usuarios, sedes, dependencias o proveedores.

La batería de inventario tiene 121 escenarios de negocio, incluidos 46 nuevos de remisiones completas, mil renglones, custodia separada, devoluciones, reintentos, clonación, cupos, evaluaciones, consulta integral, costos netos, rotación y ABC. Los datos sintéticos se revierten.

`node Tests/Inventario/Interfaz.cjs --gestion` verifica las pantallas y el flujo completo de remisión, devolución parcial, clonación, aprobación con y sin cupo, recepción, evaluación, consumo, indicadores, Pareto, filtros en vivo y presentación móvil. `--remision-grande` prueba la carga y el guardado de 1.000 renglones por el formulario web. El host aislado limpia sus documentos, presupuestos, evaluaciones, custodia y demás fixtures al finalizar.
