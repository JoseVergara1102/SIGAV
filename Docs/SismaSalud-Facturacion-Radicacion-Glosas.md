# Facturación, radicación y glosas en SismaSalud

Ampliación de [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md). Estudio del 25-12-2026, de solo lectura, sobre copias locales: contabilidad hasta el 13-11-2026 y SismaSalud hasta comienzos de diciembre. No se ejecutaron operaciones ni se consultó producción.

Se leyó el SQL de los pasos principales y se contrastó con los datos. No se siguieron línea a línea la liquidación de tarifas ni el armado completo del RIPS. Sin importes financieros, porque el repositorio tiene remoto en GitHub.

## 1. Recorrido completo

```mermaid
flowchart TD
  A[Admisión: sis_maes estado A] --> B[Cargos: sis_deta]
  B --> C[Cierre del plan: spAdmitir CerrarPlan]
  C --> D[Número de factura y asiento FE]
  C --> E[Cola de factura electrónica DIAN]
  E --> F[RIPS JSON y CUV del Ministerio]
  F --> G[Remisión y radicación ante la EPS: doc. 16]
  G --> H{¿Glosa?}
  H -->|no| P[Pago]
  H -->|sí| I[Radicar glosa: doc. 19]
  I --> J[Respuesta o conciliación: doc. 20]
  J -->|aceptada| K[Se pierde ese valor y nota crédito DIAN]
  J -->|levantada| P
  D -->|error antes de radicar| R[Reversión: doc. DV y nueva factura]
  G -->|error después de radicar| S[Reversar radicación: doc. 36] --> R
```

## 2. Datos clave

| Concepto | Dónde está |
|---|---|
| Cuenta o plan de facturación | `sis_maes.con_estudio` |
| Factura | `Prefijo` + `NumeroFactura`. **Varias cuentas pueden compartir una factura** (cápita y consolidada) |
| Factura agrupada | `relgrup`; su valor está en `neto`, no en `sis_maes.vlr_neto` |
| Estado de la cuenta | `A` abierta, `C` cerrada, `D` devuelta, `N` anulada |
| Asiento de la factura | `FUENTE` + `NUMDOCTRA`, `fecha_contabilizado` |
| Radicación | `radicado`, `fecha_radicado`, `FUENTE_RDO` + `NUMDOCTRA_RDO` |
| Impuestos de la factura | `facturasImpuestos` |
| Factura electrónica y CUFE | `Sisma_FacturacionElectronica.Procesados`. El campo `sis_maes.cufe` está vacío |
| RIPS y CUV | `SismaSalud.RipsElectronicos.ripsJson` (esquema distinto de `dbo`) |
| Glosa | `glosas_radicadas`, con detalle en `GlosasRadicadasConceptos` |
| Respuesta y conciliación | `GlosasSeguimiento`, `notas_dc`, `notas_dc_deta` |

El prefijo cambia entre bases: la factura `CCV136558` en salud y DIAN es `FE0000136558` como documento contable. Se relacionan por el número.

### Tipos de contrato

| Tipo | Modalidad | Cómo factura |
|---:|---|---|
| 1 | Capitado | Muchas cuentas en una sola factura, por valor pactado |
| 3 | Evento | Una factura por cuenta; es la gran mayoría |
| 4 | Consolidado | Muchas cuentas en una factura |
| 5 | Particular | El tercero contable es el paciente o su responsable |

## 3. Facturación

### Cierre de la cuenta (`spAdmitir`, `CerrarPlan`)

En una sola transacción:

1. Valida cuenta abierta, contrato activo, copago pagado, diagnóstico de egreso, autorización y valor mayor que cero. Varias validaciones dependen de parámetros.
2. Recalcula totales y pide el número (`spNumeroFactura`), que sale del consecutivo de **contabilidad**.
3. Marca la cuenta como cerrada y asigna la resolución.
4. Contabiliza (`ContabilizarFactSisma` → `Sp_NotaContable`).
5. Envía la factura a la cola electrónica (`SpEnviarFacturaElectronica`), que exige que los ítems sumen lo mismo que la factura.

Si la contabilidad o la cola fallan, no se cierra la cuenta. En cápita y consolidado, la cuenta se cierra sin número y la factura se genera después (`spGenerarFacturaAgrupada`).

Un detalle a no copiar: si un cargo tiene fecha fuera de la estancia, el cierre **le cambia la fecha** a la de egreso sin avisar.

### Reversión (`spRevertirFactura`)

- Requiere permiso y que la factura no esté radicada, auditada ni incluida en RIPS (`remision`).
- Las facturas de cápita y consolidadas no se revierten por esta vía.
- La cuenta vuelve a `A` y se crea otra en `N` que conserva el número anterior. Al contar facturas hay que excluir `N`.
- Genera un documento contable DV y una nota crédito electrónica.

### Factura electrónica y RIPS

- De 29.639 facturas contables de 2026, solo 2 no aparecen en la base electrónica.
- 860 facturas electrónicas de 2026 no tienen CUFE en `Procesados`; 849 son de septiembre. Las de septiembre figuran como «Procesado Correctamente», así que puede faltar solo el dato. Conviene verificarlas en la DIAN.
- El mensaje «Regla 90, documento procesado anteriormente» es frecuente y corresponde sobre todo a reenvíos: no equivale a una factura rechazada.
- De las facturas de 2026 ya radicadas, 176 no tienen CUV registrado en esta base (menos del 1 %).

## 4. Radicación

`SpRadicacionDeFacturas` recibe las facturas, valida y genera un documento 16 que pasa cada una de «por radicar» (130125) a «radicada» (130126). El valor es el neto más notas débito menos notas crédito.

Exige: factura contabilizada, no radicada, con fecha no posterior a la radicación, y contrato con cuenta de radicación y días de vencimiento.

- Tiempo medio entre factura y radicación en 2026: entre 13 y 49 días según el mes.
- Salud y contabilidad coinciden: solo 4 facturas sin radicar en salud tienen saldo como radicadas en contabilidad.
- La reversión usa el documento 36 y deja registro en `ReversionRadicacion`.

Debilidad: las validaciones de fecha, duplicado y contabilización solo revisan las facturas de la **primera remisión** del envío. Si se mezclan remisiones, las demás no se comprueban.

## 5. Glosas

### Asientos

| Paso | Documento | Débito | Crédito |
|---|---|---|---|
| Radicar glosa | 19 | Glosa por conciliar 130126061x | Radicada 130126060x |
| Parte aceptada | 20 | 8303 acta por auditoría | Glosa por conciliar |
| Parte levantada | 20 | 1301250610 o 1301260621 | Glosa por conciliar |
| Cierre mensual de lo aceptado | NA | Gasto 5136 | 8303 |
| Anular respuesta | 100 | Inverso del 20 | |

Las cuentas salen del contrato (`CuentaObjecion`, `CuentaConciliacion`) y del concepto de glosa (`glosas.Cuenta`). También se ajusta la autorretención.

La cuenta 1301250610 está en la familia «por radicar», aunque la factura siga radicada. Al calcular saldos por etapa hay que tratarla aparte.

### Reglas

- La factura debe estar cerrada, radicada y con saldo suficiente en contabilidad.
- No se mezclan conceptos de devolución (8, DE) con otros en la misma glosa.
- No se puede modificar una glosa ya respondida, ni una respuesta ya contabilizada.
- Aceptar parte de la glosa genera nota crédito electrónica.
- Si la respuesta acepta todo desde el primer seguimiento, la conciliación se crea sola.
- `estado`: 0 pendiente, 1 respondida. `EsDVFactura` marca las devoluciones de factura.

### Situación encontrada

| Indicador | Resultado |
|---|---|
| Glosas (sin devoluciones) pendientes | 6.988 |
| De ellas, sin ninguna respuesta registrada | 6.654 (95 %) |
| Glosas de 2025 y 2026 respondidas | 641 de 4.461 (14 %) |
| Vencidas entre las pendientes | Casi todas; el plazo registrado es de unos 20 días |
| Valor aceptado en las respondidas de 2025 y 2026 | Cerca del 22 % |
| Principal causa desde 2025 | Tarifas: 75 % del valor glosado |
| Devoluciones de factura pendientes | 1.193, casi todas anteriores a 2025 |

Que no haya respuesta en el sistema no prueba que no se haya contestado: puede hacerse por el portal de la EPS u otro medio sin registrarlo aquí.

### Conciliación entre salud y contabilidad

Comparadas por factura al 13-11-2026:

| Facturas con glosa pendiente en salud | Cantidad |
|---|---:|
| Mismo valor en contabilidad | 5.902 (85 %) |
| Saldo cero en contabilidad | 838 (12 %) |
| Contabilidad con menor saldo | 167 (2 %) |

Las 1.005 últimas están total o parcialmente resueltas en contabilidad (por ejemplo, al aplicar un giro) y salud no se enteró. **El flujo va solo de salud a contabilidad; no hay retorno.** A la inversa, 74 facturas tienen saldo de glosa en contabilidad sin glosa pendiente en salud.

## 6. Refacturación masiva de octubre de 2026

En octubre se registraron 2.212 reversiones de radicación y 2.155 documentos DV, cuando lo normal son menos de 20 al mes. El motivo escrito más repetido es «error en CUCON» (código del contrato). Además, 2.056 facturas del periodo de junio figuran anuladas en contabilidad.

Consecuencias:

- Los ingresos y devoluciones de octubre no son comparables con otros meses.
- La antigüedad de esa cartera se reinicia con la nueva factura.
- Un dato mal escrito en el contrato obligó a rehacer unas 2.000 facturas. SIGAV debería validar el CUCON antes de facturar.

## 7. Qué implica para SIGAV

SismaSalud seguiría siendo dueño de facturar, radicar y glosar. SIGAV Contabilidad debería:

1. **Recibir, no recalcular.** Tomar los documentos FE, DV, 16, 36, 19, 20 y 100 con su referencia de salud.
2. **Mostrar la factura completa:** cuentas, asiento, DIAN, CUV, radicación, glosas y pagos en una sola consulta.
3. **Avisar diferencias a diario:** factura sin DIAN o sin CUV, radicada sin asiento, glosa pendiente con saldo cero.
4. **Devolver información a salud:** cuando contabilidad cierre una glosa, salud debería saberlo.
5. **Alertar vencimientos de glosa,** con responsable y fecha límite.
6. **Validar antes de facturar:** CUCON, tarifas y cuentas del contrato.

Si SIGAV reemplaza el motor contable, debe cumplir lo que hoy espera salud: consecutivo de factura, `Sp_NotaContable`, vista `saldoFacturas`, terceros, cuentas, centros de costo y calendario. Sin ellos no se puede cerrar una cuenta.

Reglas para consultar:

- Contar facturas por prefijo y número, nunca por filas de `sis_maes`.
- Usar `relgrup.neto` en las agrupadas.
- Excluir estado `N` y considerar DV.
- La fecha base del vencimiento cambia: al facturar y radicar es la fecha de factura; al glosar, la de radicación. Para la edad de cartera conviene fijar una sola.

## 8. Preguntas para los usuarios

- Auditoría: ¿dónde se responden las glosas y por qué no queda registro en SismaSalud?
- Auditoría y contratación: ¿qué origina las glosas por tarifa? ¿Manuales tarifarios desactualizados?
- Cartera: ¿quién avisa a auditoría cuando una glosa se paga o se depura?
- Facturación: ¿qué falló en el CUCON y cómo se evita ahora?
- Sistemas: ¿las 849 facturas de septiembre tienen CUFE en la DIAN?
