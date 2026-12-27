# Inventario: conocimiento operativo para el desarrollo

## Alcance y evidencia

Este documento registra el estudio inicial. Las etapas posteriores incorporaron una [carga manual de maestros](Inventario-Carga-Maestros.md) y la [consulta integral y el seguimiento ambiental](Inventario-Seguimiento.md). Esas etapas no activan integración ni trasladan saldos históricos; sus alcances actuales se detallan en los documentos vinculados.

La entrega de [abastecimiento y análisis](Inventario-Abastecimiento-Analisis.md) incorpora entrada y devolución de consignación, consulta integral ampliada, clonación de compras, evaluación de proveedores, control del presupuesto e indicadores con Pareto. Las prioridades indicadas más adelante corresponden al diagnóstico inicial y deben contrastarse con esa entrega.

Se estudió la base operativa de inventario disponible en la instancia de lectura autorizada, además de contrastar su catálogo con la copia local. La revisión usó consultas de metadatos, lectura de definiciones y cifras agregadas. No se ejecutaron procedimientos del origen, no se modificaron sus bases y no se trasladaron artículos, proveedores, pacientes, existencias ni documentos a SIGAV.

El inventario de metadatos identificó 160 tablas, 1.696 columnas de tablas, 270 objetos entre procedimientos, vistas, funciones y triggers, y 179 relaciones de columnas de claves foráneas. Se consultaron 18 definiciones seleccionadas; se examinaron parámetros y ramas relevantes de compras, recepción, salidas, traslados, devoluciones, conteos, calendario, reposición y costos. Esto no equivale a una auditoría funcional completa de todos los objetos.

La consulta agregada encontró 2.685 artículos, de los cuales 2.508 manejan lote y 2.505 son perecederos. De 87.569 salidas, 85.245 conservan fuente, referencia y detalle asistencial. También se verificaron 1.584 líneas de facturación de recepciones vinculadas a 501 documentos y 61.058 líneas de devoluciones múltiples vinculadas a 15.158 salidas originales. Son cifras de la lectura realizada, no datos precargados en SIGAV. Los conteos de `sys.partitions` se trataron como estimaciones y se distinguieron de los conteos directos.

## Modelo funcional esencial

| Proceso | Aprendizaje operativo | Tratamiento en SIGAV |
|---|---|---|
| Maestro de artículos | Código interno, unidad, presentación, fabricante, clasificación, identificación sanitaria, lote y perecibilidad son datos distintos. | Unidad base y controles de lote permanecen estables cuando hay documentos. La ficha técnica agrega fabricante, presentación, concentración, principio activo, ATC, refrigeración y vigencia del registro. |
| Solicitud de compra | Una necesidad puede convertirse en órdenes y atenderse parcialmente; requiere conservar referencias entre líneas. | La orden de compra y su recepción parcial funcionan. La solicitud de abastecimiento previa a la compra y la distribución entre proveedores se dejan para una fase posterior. No confundir con la solicitud interna de consumo existente. |
| Proveedores y precios | La relación artículo–fabricante–proveedor puede tener precios e historial propios. | El catálogo de proveedores es independiente de los documentos. Listas de precios, cotización y comparación de proveedores quedan documentadas para desarrollo posterior. |
| Recepción física | Una entrada puede proceder de una orden; sus cantidades y lotes deben quedar identificados por detalle. | Las líneas de recepción conservan la referencia a la orden y controlan el pendiente por cantidad. Se pueden dividir por lote. |
| Remisión y factura posterior | Recibir mercancía y facturar esa recepción son hechos diferentes. La factura puede cubrir cantidades de varias líneas ya recibidas. | Queda especificado un documento administrativo sin nueva entrada de existencias. Todavía no se implementó la facturación parcial de remisiones. La referencia libre de una entrada actual no sustituye ese proceso. |
| Solicitud, traslado y consumo | La solicitud, la entrega física, la distribución y el consumo son etapas diferentes con cantidades pendientes propias. | Los traslados registran salida y entrada en una transacción. Las solicitudes internas se atienden parcialmente mediante salidas. Distribución asistencial, reserva y administración clínica quedan fuera de la operación autónoma actual. |
| Devolución al proveedor | Debe relacionarse con la recepción original y sus lotes. Una devolución física no demuestra que exista una nota fiscal o su conciliación. | Se valida la referencia a cada línea recibida y el máximo a devolver. La conciliación fiscal posterior no se genera automáticamente. |
| Devolución de consumo | Puede recuperar cantidades procedentes de una o varias salidas; debe conservar las cantidades ya devueltas por origen. | La devolución de una salida está implementada. La devolución consolidada contra varias salidas debe conservar una relación por línea; sigue pendiente. |
| Existencias y ubicaciones | Artículo, bodega, ubicación, lote y vencimiento identifican dimensiones diferentes. | El saldo actual se identifica por artículo, bodega, lote y vencimiento. Las ubicaciones internas y la custodia de mercancía de terceros deben añadirse con movimientos y reglas completos, no con campos decorativos. |
| Reposición | El mínimo y máximo pueden variar entre bodegas. Un saldo vencido no cubre una necesidad de suministro. | Se agregan reglas por artículo y bodega, separando físico, vencido y utilizable; el sugerido es informativo y no genera órdenes ni reservas. |
| Conteo físico | Existen múltiples capturas y conciliación de diferencias; el resultado debe compararse con una fotografía consistente. | El conteo actual conserva su fotografía y rechaza movimientos posteriores o nuevos saldos. Segundo conteo, conteo ciego y resolución de diferencias entre capturas quedan para otra fase. |
| Periodos | Las fechas operativas pueden estar cerradas por proceso. Es necesario proteger el historial de cantidades y costos. | Se agregan cierres mensuales de meses finalizados con fotografía de saldos, motivo y reapertura auditada. El calendario diario por proceso no se replica en esta fase. |
| Recepción técnica | Temperatura, humedad, presentación, fabricante y registro sanitario acompañan la recepción de productos. | La ficha del producto prepara la identificación. Inspección de recepción, cuarentena, liberación y seguimiento de temperatura requieren un flujo específico todavía pendiente. |
| Contabilidad | La causación y el documento financiero tienen su propio ciclo, referencias y anulaciones. | El kardex mantiene valoración de inventario. No se emiten comprobantes contables, impuestos ni documentos electrónicos desde esta preparación. |

## Decisiones de cantidades, costos y trazabilidad

1. Las cantidades se registran en una unidad base. La presentación comercial es descriptiva; una caja no se convierte automáticamente en unidades y una dosis clínica no se interpreta como un movimiento físico. Las equivalencias futuras exigirán factores explícitos y pruebas de redondeo.
2. La selección de lotes prioriza el vencimiento más próximo entre existencias utilizables. Los lotes vencidos no se ofrecen para consumo o traslado. Para el ajuste de salida se permite identificarlos y retirarlos mediante el flujo autorizado. La selección no equivale a una reserva automática ni impone una dispensación clínica.
3. La base estudiada mantiene historial de costo por artículo y contiene circuitos de costo con impuestos incorporables. SIGAV conserva su valoración documentada por artículo, bodega, lote y vencimiento con seis decimales. No se copiaron fórmulas históricas, redondeos ni reglas fiscales. Un futuro traslado de saldos necesitará una conciliación explícita de ambas políticas de valoración.
4. La devolución física, su nota administrativa, la nota fiscal y la contrapartida contable no deben darse por equivalentes. Deben conservarse relaciones y estados independientes.
5. Los cierres mensuales conservan el último saldo de cada combinación al fin del periodo. Una operación de un periodo cerrado, o anterior a otro cierre vigente, se rechaza. La reapertura de cierres posteriores debe resolverse primero para no invalidar fotografías ya protegidas.
6. Un documento aplicado conserva sus líneas y movimientos. Corregir requiere reversión o un proceso de ajuste con soporte; no se elimina historia para cuadrar un saldo.
7. Las señales de refrigeración y vigencia de la ficha son información operativa. Todavía no certifican condiciones de almacenamiento ni sustituyen una revisión sanitaria o de recepción técnica.

## Preparación conceptual para una etapa futura

La operación asistencial conserva el documento, la fuente y el detalle original. Antes de construir un intercambio se necesitará definir un contrato neutral con un identificador de evento, tipo de operación, documento y línea de referencia, artículo, unidad y cantidad, bodegas, lote, vencimiento, fecha, responsable, estado y referencia de devolución o reversión. La identidad de un ingreso y la de una cuenta de facturación deben mantenerse separadas.

Ese contrato tendrá que resolver entregas parciales, reintentos sin duplicación, movimientos fuera de orden, devoluciones parciales y totales, anulación, conciliación de cantidades y conservación del costo. Las solicitudes no deben descontar inventario por sí mismas; una factura posterior no debe repetir una recepción física.

Esta sección es especificación de preparación. No se crearon conectores, API de intercambio, tareas programadas, colas, conexiones a fuentes externas ni tablas de importación. La nomenclatura de SIGAV permanece neutral, con objetos `Iv...` y procedimientos `usp_Iv_...`.

## Prioridades posteriores

1. Recepción por remisión y asociación parcial de facturas, conservando la cantidad física y evitando el doble ingreso.
2. Recepción técnica, decisión de aceptación, cuarentena/liberación y seguimiento ambiental según las necesidades institucionales.
3. Equivalencias de presentación y unidad, con política de precisión y validación por producto.
4. Solicitud de abastecimiento previa a compra, cotizaciones y listas de precios por proveedor.
5. Devoluciones consolidadas contra varias salidas, con tope y costo por línea original.
6. Ubicaciones internas, mercancía de terceros y permisos por bodega, con reglas completas de custodia y valoración.
7. Conteo ciego y capturas de recuento antes de aplicar diferencias.
8. Conciliación y preparación contable, antes de habilitar cualquier intercambio externo.

La implementación debe conservar esta distinción entre procesos operativos disponibles y procesos pendientes. La presencia de un campo descriptivo o una referencia no significa que el flujo correspondiente ya esté implementado.
