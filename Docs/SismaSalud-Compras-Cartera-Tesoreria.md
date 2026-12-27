# Compras, entradas, cartera y tesorería en Sisma

Ampliación de [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md). Estudio del 25-12-2026, de solo lectura, sobre las copias locales de `SismaInventario` y `SismaContabilidad` (datos hasta el 13-11-2026). No se ejecutaron operaciones ni se consultó producción.

Se leyó el SQL de los procesos principales y se contrastó con los datos. No incluye importes financieros: este repositorio tiene remoto en GitHub.

## 1. Lo que se usa y lo que no

Una tabla vacía en la copia local indica que la pantalla existe pero no se ha usado. Conviene confirmarlo con los usuarios antes de excluirla del alcance.

| Área | En uso | Existe, pero sin datos |
|---|---|---|
| Compras | Orden de compra, aprobación, entrada con orden, entrada exprés, consignación, factura por remisión, devolución a proveedor | Cotización, solicitud de reposición, límite de compra por grupo, restricción de artículos por bodega, tablas propias de consignación |
| Compras, uso parcial | Solicitud de compra: casi nunca se enlaza con la orden (34 de 7.283 líneas) | |
| Cuentas por pagar | Causación de bienes y servicios, documento soporte, RADIAN | Orden de servicio, condiciones de pago, pronto pago |
| Tesorería | Egresos, recaudos, consignaciones, chequeras | Programación de pagos, archivos planos de banco, conciliación bancaria, módulo de caja menor, movimiento de caja, cruce de cuentas |
| Cartera | Radicación, glosas, giros y su legalización | Recaudo masivo, gestión de cobro, módulo de deterioro |

Implicación: SIGAV no necesita copiar todas las pantallas. Primero debe cubrir la columna «En uso» y averiguar cómo se hace hoy, fuera del sistema, lo de la columna derecha.

## 2. Compras y entradas

### Flujo

```mermaid
flowchart TD
  SC[Solicitud de compra] -. enlace casi sin uso .-> OC[Orden de compra OC]
  OC --> AP{Aprobación}
  AP -->|aprobada| EN[Entrada 34 o 53]
  AP -->|rechazada| X[Fin]
  EX[Entrada exprés 56, sin orden] --> INV
  EN --> INV[(existencia, costo, causación)]
  CO[Consignación 51, tipo RM] --> INV
  CO --> PU[Cuenta puente de remisionados]
  PU -->|factura del proveedor| RF[Factura por remisión RF]
  RF --> CXP[Proveedores por pagar]
  EN --> CXP
  EX --> CXP
  DV[Devolución a proveedor 35] --> INV
```

### Procedimientos y estados

| Paso | Procedimiento | Estados |
|---|---|---|
| Solicitud | `Sp_SolicitudCompra` | 0 pendiente, 1 ordenada, 3 anulada, 5 liquidada |
| Orden | `Sp_orden_compra_expres` | `estado`: 0 sin aprobar, 1 aprobada, 2 rechazada, 4 anulada. `estado_entrada`: 0 sin recibir, 1 completa, 2 parcial |
| Aprobar, revertir, rechazar | `Sp_solicitud_pendiente` | Revertir solo si no se ha recibido nada |
| Entrada con orden | `Sp_entrada_mercancia_nuevo` | `entrada.estado`: 0 vigente, 1 anulada |
| Exprés, consignación y anulación | `Sp_entrada_mercancia_expres` | `estado_remision`: 0 pendiente, 1 facturada en parte, 2 facturada |
| Factura por remisión | `Sp_entrada_factura_remisiones` | 0 vigente, 1 anulada |
| Devolución a proveedor | `Sp_Devolucion_mercancia` | 0 vigente, 1 anulada |

La aplicación .NET llama además a `Sp_Monitor_solicitud` y `Sp_SolicitudesCompras`, que **no existen en la base local**. Puede que la aplicación recuperada y la base sean de versiones distintas; hay que revisarlo en producción.

### Qué hace una entrada, en una sola transacción

1. Valida calendario de inventario (módulo 2) en la fecha de entrada y en la de factura.
2. Toma consecutivo y graba `entrada` y `entrada_detalle` (artículo, bodega, ubicación, lote, vencimiento).
3. Recalcula el costo promedio en `costo`: (existencia × costo anterior + valor de la entrada + IVA mayor valor) ÷ cantidad total. La existencia usada es la de **todas las bodegas**; si es cero o negativa, se toma como cero.
4. Suma lo recibido a la orden (`total_entregado`) y registra `entrada_orden`. El parámetro 50 está activo y permite **recibir más de lo pedido** (`extra_pedido`).
5. Arma el asiento: inventario por grupo, IVA descontable, retefuente, reteIVA, reteICA, conceptos adicionales y contrapartida del proveedor.
6. Actualiza existencias (`Sp_GenerarExistencias_Nuevo`) y contabiliza (`Sp_NotaContable`).

Las retenciones salen de la ficha del proveedor (`clienteyproveedor`: base, cuenta y porcentaje). En remisiones no se calculan al entrar, sino al facturar.

### Consignación y remisiones

Es el circuito más delicado, porque el inventario entra antes de que exista la factura.

- Entrada 51: débito a inventario y crédito a la cuenta puente de productos remisionados (2106010603).
- Factura RF: débito a la puente y crédito a proveedores (2106010601), con descuentos y retenciones.
- Devolución 35 de una consignación: débito a la puente y crédito a inventario.
- La línea devuelta **no cambia `estado_remision`**. Para saber qué falta por facturar hay que restar las devoluciones; contar solo el estado casi duplica el pendiente.

Con esa resta, el detalle de inventario y el saldo de la puente coinciden con una diferencia del 0,2 %. Es un buen control para el tablero de conciliación de la fase 1.

### Anulación

Se rechaza si ya se consumieron cantidades, si la entrada está en una factura por remisión o si el costo quedaría negativo. Si procede, revierte existencias y costo y genera un documento contable inverso.

### Debilidades

| Observación | Evidencia |
|---|---|
| Quien crea la orden también la aprueba | 77,6 % de las órdenes aprobadas (952 de 1.227); `Aprobar_orden` no lo impide |
| Control de factura repetida ineficaz en RF | Busca `estado = 1` (anulada) sin cabecera de anulación, combinación que no se da en los datos. No hay repetidas vigentes en `remisiones_factura` |
| Facturas de proveedor repetidas | Ninguna entre entradas y facturas RF vigentes. En contabilidad hay 19 combinaciones con más de un documento; todas son de inventario, por lo que apuntan a entradas anuladas y vueltas a registrar |
| Los descuentos no reducen el costo | Van a ingresos (4211) en compras y RF. Es una decisión contable por confirmar |
| Compras sin orden | Las entradas exprés (56) y la consignación (51) no exigen orden |

## 3. Cuentas por pagar y tesorería

```mermaid
flowchart LR
  A[Compras 34, 53, 56, RF] --> P[(Saldo por factura y proveedor)]
  B[Causación de servicios 23] --> P
  C[Documento soporte 41] --> P
  C --> D[DIAN]
  N[Nómina 12, 28, 29] --> E
  P --> E[Egreso 02: Sp_Pagos]
  E --> K[Banco o caja]
```

- **Causación** (`Sp_Radicacion`, tipos 23 y 41): valida que no se repita factura y proveedor, calcula conceptos y contabiliza. Una causación ya enviada a la DIAN no se puede editar.
- **Egreso** (`Sp_Pagos`, tipo 02): guarda cabecera (`pagos`), detalle contable (`detalle_pagos`), salida de dinero (`ingreso_pagos`) y facturas pagadas (`cartera_pagos`), y contabiliza todo junto. El 97 % sale por transferencia.
- El mismo egreso paga proveedores, honorarios, **nómina**, cesantías, seguridad social, libranzas y servicios públicos. Es el punto de cierre de la nómina que SIGAV va a causar.
- Los servicios públicos se cargan a menudo directo al gasto en el egreso, sin causación previa.
- **RADIAN**: `radicacion_radian` guarda acuse, recibo del bien y aceptación por CUFE.
- Caja menor (03), notas bancarias (04) y consignaciones (06) sí tienen movimiento contable, aunque sus módulos dedicados estén vacíos.

## 4. Cartera

### Ciclo

| Etapa | Documento | Débito | Crédito |
|---|---|---|---|
| Factura | FE | 130125 por radicar | 41 ingresos |
| Radicación ante la EPS | 16 | 130126 radicada | 130125 |
| Glosa y conciliación | 19, 20, NA | Subcuentas de glosa; lo aceptado pasa por 8303 y luego a gasto 5136 | 130126 |
| Llega el giro | 38 | Banco | 2501060601 giros pendientes por aplicar |
| Se identifican las facturas pagadas | 07 | 2501060601, retenciones y descuentos | 130126 y glosas |
| Deterioro | DT | 5121 | 1320 |

**El giro y su aplicación son dos momentos distintos.** Hasta que se legaliza (07), el dinero está en banco y la factura sigue abierta. Por eso la cartera bruta **no** es lo que realmente deben: hay que mostrarla junto a los giros pendientes por aplicar.

### Saldo por factura

`saldo_facturas` = apertura (`saldo_facturas_acumulado`) + movimientos de `causacion` con número de factura. La llave es tercero + cuenta + número de factura. Como radicar y glosar cambia la cuenta, para ver el saldo total de una factura hay que sumar todas sus cuentas de cartera.

Reglas para calcularlo bien:

- Usar una sola apertura: la `AAAA00` del año consultado, más los movimientos de ese año.
- `causacion` incluye documentos anulados **y** sus reversos. Se compensan; no filtrar solo uno de los dos.
- La edad se calcula con `fecha_vcto`, pero no es estable: las glosas la calculan desde la radicación y no desde la factura. Fijar una sola base (ver [SismaSalud-Facturacion-Radicacion-Glosas.md](SismaSalud-Facturacion-Radicacion-Glosas.md)).

`Sp_ValidarDatos` impide pagar o recaudar más que el saldo, exige factura y fechas en cuentas por cobrar y pagar, y exige medio de pago en caja y bancos.

### Deterioro

`Sp_Deteriorar` limita a 33,33 % anual por tercero y 100 % por factura, pero sus tablas están vacías: los asientos DT se cargan por otra vía. Esos topes, por tanto, no se están aplicando.

## 5. Riesgos técnicos comunes

- **Edición de documentos contabilizados.** Con permiso, `Sp_NotaContable` borra y reescribe `causacion`. En 2026 hubo 107 documentos de tesorería, causación y notas modificados en un mes posterior al suyo. SIGAV debería corregir con reverso.
- **Validación de periodo al editar.** Se valida la fecha nueva; no se encontró validación de la fecha original del documento.
- **Conciliación bancaria.** Si se activa el parámetro 23, `Sp_ConciliacionBancaria` mueve al mes siguiente la fecha contable de las partidas sin conciliar. Está desactivado; no debe activarse ni copiarse.
- **Consecutivos.** `SpGetConsecutivo` lee y luego actualiza sin bloqueo explícito, con riesgo de repetición si hay concurrencia. No hay números repetidos vigentes en los datos.
- **Módulos sin uso con errores.** `Sp_Caja_menor` (anular) y `Sp_CruceCuentas` (guardar) actualizan tablas de otros procesos (`radicacion` y `pagos`). Corregir antes de estrenarlos.

## 6. Qué implica para SIGAV

**SIGAV Inventario**

1. Orden con aprobador distinto del creador, montos por nivel y solicitud enlazada.
2. Recepción parcial y tolerancia de excedente configurable, no abierta.
3. Consignación con saldo propio por línea: recibido, devuelto, facturado y pendiente.
4. Unicidad de factura por proveedor garantizada con índice único en la base.
5. Costo promedio con la misma fórmula durante la convivencia; si cambia, habrá diferencias.

**SIGAV Contabilidad**

1. Primera entrega de consulta: cartera por edades con giros sin aplicar, cuentas por pagar y conciliación de la cuenta puente.
2. Aplicación de giros a facturas asistida, con carga masiva.
3. Conciliación bancaria y programación de pagos: hoy sin uso en Sisma, son oportunidad clara para SIGAV sin duplicar nada.
4. Documentos inmutables: corrección solo por reverso.
5. Antes de migrar saldos, depurar partidas antiguas y giros sin aplicar.

## 7. Preguntas para los usuarios

- Compras: ¿por qué no se enlaza la solicitud con la orden? ¿Quién debería aprobar?
- Farmacia y cirugía: ¿cómo se sabe hoy qué consignación falta por facturar?
- Tesorería: ¿dónde se hace la conciliación bancaria y cómo se programan los pagos?
- Cartera: ¿por qué quedan giros sin aplicar: falta el detalle de la EPS o falta tiempo para cargarlo?
- Contabilidad: ¿cómo se calcula y carga el deterioro? ¿Los descuentos deben ir a ingreso o a menor costo?
