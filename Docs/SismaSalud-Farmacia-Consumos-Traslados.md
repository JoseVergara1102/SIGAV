# Farmacia, consumos y traslados en SismaSalud

Ampliación de [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md). Estudio del 25-12-2026, de solo lectura, sobre copias locales: inventario hasta el 13-11-2026 y SismaSalud hasta comienzos de diciembre. No se ejecutaron operaciones ni se consultó producción.

Se leyeron los procedimientos principales y se contrastaron con los datos. No se siguieron línea a línea las infusiones, la reutilización de insumos ni la dispensación por receta (esta última no tiene documentos desde 2025). El menú «Nueva Farmacia» apunta a código que no está en esta copia. Sin importes, porque el repositorio tiene remoto en GitHub.

## 1. Idea central

**Para inventario, «consumo» significa entregado por farmacia, no administrado al paciente.** Al entregar un pedido, SismaSalud hace en una sola transacción el traslado de farmacia al servicio y el consumo desde el servicio.

```mermaid
flowchart TD
  O[Orden médica o pedido de enfermería] --> S[Solicitud: tipo 4]
  S --> E[Farmacia entrega]
  E --> T[Traslado farmacia a servicio: tipo 10]
  T --> D[Distribución al paciente: tipo 11]
  D --> C[Consumo desde el servicio: tipo 9]
  C --> K[Asiento de costo: doc. 30]
  D --> A{Enfermería}
  A -->|administra| F[Cargo a la cuenta del paciente: sis_deta]
  A -->|no administra| V[Solicitud de devolución: tipo 14]
  V --> R[Devolución de consumo: tipo 12 y asiento 31]
  R --> B[Traslado servicio a farmacia: tipo 10]
```

Consecuencias:

- El costo se registra al entregar; el ingreso, al administrar (parámetro `facadmofarm` = `AL ADMINISTRAR`). Son dos momentos distintos.
- Las bodegas de medicamentos de UCI, hospitalización, intermedio, cirugía y tomografía son **de paso**: su saldo es cero. En UCI, los 7.473 traslados recibidos de farmacia en 2026 equivalen a 7.473 consumos, con las mismas 25.262 líneas.
- Entregado sin administrar ni devolver significa costo sin cargo. Es el control más importante (sección 5).

## 2. Documentos y procedimientos

Todo pasa por `Documento` y `Documento_Item`, creados con `spDocumentoZS`. El vínculo con inventario es `Documento.cons_zeus_inven`, que guarda el `id` del movimiento.

| Tipo | Qué es | Mueve inventario | Volumen 2026 |
|---:|---|---|---:|
| 4 | Solicitud de traslado | No | 26.740 |
| 10 | Traslado entre bodegas | Sí | 33.017 |
| 11 | Distribución al paciente | No | 23.312 |
| 9 | Consumo directo | Sí, y contabiliza | 30.685 |
| 17 | Asignación desde el stock del servicio | No; genera un tipo 9 | 6.584 |
| 14 | Solicitud de devolución | No | 5.797 |
| 12 | Devolución de consumo | Sí, y contabiliza | 5.872 |
| 20 | Devolución de asignación | Sí, y contabiliza | 370 |
| 21 | Canasta quirúrgica | No por sí sola | 733 |
| 22 | Consumo de canasta (hoja de gasto) | **No**; solo carga al paciente | 13.026 |
| 13 | Liquidación (cierra lo pendiente) | No | 2.798 |

Los nombres de los tipos están en `tipo_transaccion`.

| Paso | Procedimiento |
|---|---|
| Entregar pedido | `spZInterface_Farmacia` (`TrasladarDistribuir`) |
| Repartir dosis e insumos | `spDistribucionMtosInsumos` |
| Asignar desde el stock del servicio | `spAsignarMctosInsumosPctes` |
| Canastas de cirugía | `spCanastasPaciente`, `spGenerarTrasladoCanastaPcte` |
| Administrar y cargar | `spAdministrarMedicamentos`, `spInterfacefactMedZeusSalud` |
| Pedir devolución | `spDevolucionMtosInsumosxEntrega` |
| Puente a inventario | `spTrasladoSismaInventario`, `spConsumoSismaInventario`, `spDevConsumoSismaInventario` |
| Motor de inventario | `Sp_traslado_bodega`, `Sp_salida_mercancia`, `Sp_GenerarExistencias_Nuevo` |

Hay muchas copias (`_prueba`, `_nuevo`, `_KEV`, `_old`). Las de estas tablas son las que invoca la aplicación o las que estas llaman.

## 3. Los cuatro caminos

1. **Pedido por paciente.** El de la sección 1. Es el más usado.
2. **Asignación desde el stock del servicio** (stock UCI, laboratorio, carros de paro). Se consume lo que ya está en el servicio y puede crearse una solicitud de reposición automática a farmacia.
3. **Canasta de cirugía.** Farmacia entrega la canasta completa y se consume al entregar. La hoja de gasto solo registra lo usado y lo carga al paciente. Lo sobrante vuelve con devolución.
4. **Directo en SismaInventario.** No deja documento en SismaSalud: 657 consumos (2 %) y 3.417 traslados (10 %) de 2026, sobre todo de almacén a farmacia y entre bodegas de laboratorio.

SIGAV debe leer inventario y no solo SismaSalud, porque el cuarto camino no aparece allí.

## 4. Reglas del inventario

- **Existencias:** no permite sacar más de lo disponible, comprobado por bodega, lote y vencimiento.
- **Costo:** promedio por artículo, igual para todas las bodegas. Un traslado no cambia el costo.
- **Traslados:** no contabilizan (parámetro 8 en 0). El valor por bodega en inventario no se ve en contabilidad.
- **Consumo:** débito a costo según bodega y grupo; crédito a inventario.
- **Centro de costo:** sale de la bodega. Desde julio de 2026 ninguna línea de consumo trae uno propio.
- **Devolución:** exige el consumo original, con el mismo artículo, lote y vencimiento. No puede superar lo consumido y entra al costo de aquella salida.
- **Periodo cerrado:** bloquea traslados, consumos y devoluciones.
- **Vencimientos:** al entregar se avisa de lotes próximos a vencer (3 meses). Es un aviso; no se identificó un bloqueo.
- **Correcciones:** casi nunca se anula (2 traslados y ningún consumo en 2026). Se corrige con devoluciones, ajustes o rectificación de lote.

## 5. Consumido contra cobrado

Se compararon, por paciente y artículo, los consumos netos con los cargos de las cuentas cerradas con ingreso en agosto de 2026:

| Resultado | Combinaciones |
|---|---:|
| Cantidad igual | 5.392 (89 %) |
| Consumido sin ningún cargo | 556 (9 %) |
| Cargo menor que el consumo | 34 (1 %) |
| Cargo mayor que el consumo | 110 (2 %) |

De las 556 sin cargo, **547 son de la bodega «Medicamentos Tomografía» (18)**. En los demás servicios el cruce es muy bueno.

### Tomografía

De enero a octubre de 2026:

- 11.659 de 11.668 renglones de insumos entregados siguen abiertos: enfermería no registra la administración. En todos los demás servicios juntos hay 326 de 68.777.
- 46 % de las combinaciones paciente-artículo no tiene cargo. Subió del 36 % en enero al 61 % en octubre.
- Lo no cargado es alrededor de la mitad del costo de esa bodega. Casi todo es medio de contraste.

**No equivale necesariamente a dinero perdido.** El contraste puede estar incluido en la tarifa del estudio. Si no lo está, se deja de cobrar. Hay que revisarlo con facturación y contratos.

También hay 862 cargos de farmacia sin consumo con el mismo paciente y artículo, sobre todo insumos quirúrgicos. Pueden venir de cargos manuales, paquetes o códigos distintos; no se investigó la causa.

## 6. Funcionamiento medido

| Indicador | Resultado |
|---|---|
| Solicitudes atendidas (julio a octubre) | 82 % completas, 12 % parciales, 6 % sin entrega |
| Primera entrega | 94 % en menos de 30 minutos, de las que se entregaron |
| Dosis entregadas y administradas (enero a octubre) | 99 % |
| Líneas devueltas | 12 % de las consumidas; 6 % del valor |
| Devoluciones revisadas contra su salida | 18.620; ninguna supera lo consumido |
| Tiempo medio para recibir una devolución | Entre 10 y 17 horas de julio a noviembre |
| Consumos registrados en un mes distinto al de su fecha | 8 en 2026 |

Los servicios suelen registrar los pedidos cerca de la entrega, así que los 30 minutos no prueban por sí solos la rapidez real de farmacia.

## 7. Debilidades encontradas

| Hallazgo | Detalle |
|---|---|
| Administración sin registrar en tomografía | Sección 5 |
| Consignación sin separar | Ninguna de las 53 bodegas está marcada como consignación, ni siquiera «Productos consignación». El motor impide mezclar ambas clases, pero ese control no llega a actuar: hay 49 traslados de esa bodega a farmacia en 2026 |
| Traslados sin registro de envío | `EnvioInventarioLog` guarda consumos y devoluciones, no traslados |
| Rectificaciones de lote frecuentes | 371 en 2026; el motivo suele ser solo «ERROR» |
| Ajustes casi siempre positivos | 98 % de las líneas de 2026, muchas por «aprovechamiento». Reducen el costo: conviene exigir soporte y aprobación |
| Saldos negativos | 4 lotes, de pocas unidades |
| Lotes vencidos con saldo | 16 al 13-11-2026, **dos en carros de paro**. Verificar físicamente |
| Bodegas sin uso | Las canastas COVID siguen activas, sin saldo |

## 8. Qué implica para SIGAV

1. **Conservar la operación atómica.** Si falla el consumo, tampoco debe quedar el traslado. Hoy funciona porque las bases comparten servidor; por una API haría falta otro mecanismo.
2. **Distinguir tres momentos:** entregado, administrado y cobrado. SismaSalud ya tiene los datos; falta verlos juntos.
3. **Alerta diaria de entregado sin administrar ni devolver,** por servicio. Es probablemente la mejora de mayor valor.
4. **No sumar traslado y consumo como dos salidas.** En los indicadores de farmacia, el mismo artículo aparece dos veces.
5. **Mantener la referencia al documento de origen.** Sin ella no se puede devolver.
6. **Tratar las bodegas de paso** aparte de las que guardan existencias reales: farmacia, almacén, electrofisiología, consignación, suturas, laboratorio, stock UCI y carros de paro.
7. **Dejar motivo y responsable** en ajustes y rectificaciones de lote.

Datos mínimos por movimiento: artículo, bodega de origen y destino, lote, vencimiento, cantidad, costo, fecha, usuario, paciente o ingreso, documento de SismaSalud y documento de referencia.

## 9. Preguntas para los usuarios

- Imágenes y facturación: ¿el contraste está incluido en la tarifa del estudio? ¿En qué contratos?
- Imágenes: ¿por qué no se registra la administración?
- Farmacia: ¿qué es exactamente un «aprovechamiento» y quién lo aprueba?
- Farmacia: ¿quién revisa los carros de paro y cada cuánto?
- Cirugía: ¿cómo se controla la consignación desde que llega hasta que se factura?
- Sistemas: ¿se usa «Nueva Farmacia» en producción?
