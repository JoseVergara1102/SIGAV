# SismaSalud: caja, honorarios médicos y nómina

Estudio del 25-12-2026, **solo lectura**, sobre el código y las copias locales de las bases. No se consultó producción ni se cambió nada. Amplía [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md). No incluye importes ni datos personales.

## 1. Idea central

| Proceso | Dónde se opera | Cómo llega a contabilidad |
|---|---|---|
| Caja (copagos y cuotas moderadoras) | SismaSalud | Automático: cada recibo genera su asiento en el mismo momento |
| Honorarios médicos | Directamente en SismaContabilidad | Manual; el módulo de honorarios de SismaSalud existe, pero está vacío |
| Nómina | Un sistema de nómina externo a SismaSalud, probablemente Nómina de Zeus | Tres comprobantes por quincena; la vía exacta está por confirmar |

La base local `Sisma_Nomina` **no es la fuente de la nómina contabilizada**: está conectada a `SismaContabilidad_test` (sección 4).

## 2. Caja

### 2.1 Flujo

```mermaid
flowchart LR
  A[Admisión abierta] --> R[Recibo de caja<br/>pagos]
  R -->|documento 01| C[Db Caja general<br/>Cr Depósito copago o cuota]
  C --> F[Factura FE<br/>aplica el depósito]
  C --> B[Documentos 38, 06 y 05<br/>paso de caja a banco]
  R -->|Anular| X[Documento ANR]
```

- Tabla: `pagos`. Procedimientos: `spReciboCaja`, `contabilizarRecibo`, `spAnticipoPctes`, `contabilizarPagoParticular`, `Sp_RevertirReciboGL`.
- Pantallas: `ips/App/Vistas/Caja`.
- `FormaContabilizacionRecibos` = LINEA: recibo y asiento van en la misma transacción.

### 2.2 Cuentas

| Tipo de recaudo | Documento | Débito | Crédito |
|---|---|---|---|
| Copago | 01 | 1101010601 Caja general | 2502080601 |
| Cuota moderadora | 01 | 1101010601 | 2502080603 |
| Pago particular | ZX | 1101010601 | 2501060601 |

El copago no es ingreso al recibirlo: queda como depósito y la factura lo aplica después.

### 2.3 Reglas

- La admisión no puede estar cerrada, anulada ni devuelta.
- Caja y tipo de pago deben existir, el valor debe ser distinto de cero y el número de recibo, único.
- Se valida el recibo contra el saldo de la factura.
- Si el tercero no existe en contabilidad, se crea.
- El pago con tarjeta exige cuenta, retención y comisión configuradas.
- Para anular se exige motivo, estudio abierto y ausencia de recibos dependientes de un anticipo. El recibo queda con `activo = 0` y `valor = 0`; el importe original pasa a `valor_anulado`.

### 2.4 Medido en 2026

| Comprobación | Resultado |
|---|---|
| Recibos vigentes (hasta el 1 de diciembre) | 7.097: 5.352 cuotas moderadoras, 1.735 copagos y 10 particulares |
| Recibos anulados | 38 (cerca del 0,5 %) |
| Números de recibo repetidos o faltantes | Ninguno |
| Copagos y cuotas sin documento contable (6.736 recibos, hasta el 12 de noviembre) | 0 |
| De ellos, vigentes con valor distinto al contable | 0 |
| Medio de pago registrado | 100 % efectivo; ninguno con tarjeta |
| Salida de caja a banco | Casi toda por documento 38; caja queda cerca de cero cada mes |

**La interfaz de caja es la más limpia de las estudiadas.**

### 2.5 Puntos débiles

- **No se encontró arqueo ni cierre de caja.** `spRptCuadreCaja` es un informe por fechas, y no hay tablas de arqueo o cierre. No queda registro de lo contado, la diferencia ni quién entregó.
- El informe de cuadre solo incluye recibos activos: las anulaciones no aparecen en él.
- El 100 % en efectivo puede ser real o indicar que las transferencias y tarjetas se registran como efectivo.
- El depósito de copagos y cuotas mantiene un saldo casi constante, equivalente a unos cuatro meses de recaudo. Conviene revisar qué partidas antiguas siguen sin aplicar.
- El traslado al banco agrupa recaudos por texto («COPAGO MES…»), sin enlace a los recibos que lo componen.

## 3. Honorarios médicos

### 3.1 Lo que el sistema prevé

Al facturar, `spDctoHonorariosMedicosFromFactura` debería crear una cuenta por pagar por médico a partir de los cargos (`sis_deta`); luego se audita, se radica (`radicadoMedico`) y se contabiliza.

### 3.2 Por qué no opera

| Requisito | Estado |
|---|---|
| Valor de producción por cargo (`vlr_produccion > 0`) | 0 de 17.149 servicios de octubre |
| Médicos enlazados a un tercero contable | 0 de 352 registrados |
| Médicos con manual de pago | 0 de 352 registrados |
| Tarifas en `pago_medicos` | 95, todas de un solo médico |
| Fuentes y cuentas contables de honorarios y provisión | Vacías |
| Documentos generados y filas en `radicadoMedico` | 0 |

Además, el 16 % de los servicios de octubre (2.783) no tiene médico en el cargo. Parte puede ser normal, como laboratorio o estancia.

### 3.3 Cómo se hace en la práctica

```mermaid
flowchart LR
  P[Documento 42<br/>provisión del mes] --> V[Mes siguiente<br/>se reversa la provisión]
  V --> C[Documento 23 o soporte 41<br/>causación y retención]
  C --> E[Egreso 02<br/>pago]
```

- Honorarios por pagar: 2121040601. Provisión: 2402030601. Retención: 2201030601.
- La provisión está bien llevada: de enero a octubre, cada mes se descarga exactamente la del mes anterior.
- La cuenta 2121040601 **no es solo de médicos**: incluye asesoría jurídica, revisoría fiscal y otros servicios.
- El costo se registra por servicio (tomografía, vascular, etc.) con centro de costo.
- De lo causado en 2026, 353 facturas están pagadas, 6 parciales y 52 pendientes. Entre causación y pago pasan 24 días en promedio.
- Cerca del **93 % del saldo por pagar corresponde a facturas anteriores a 2026**, sobre todo de 2023 y 2024, y un solo tercero concentra cerca del 47 % del saldo.

### 3.4 Riesgo principal

No existe enlace entre el servicio realizado, la factura al pagador y el honorario pagado. Con estos datos el sistema no puede detectar un honorario cobrado dos veces, uno por un servicio no facturado ni el margen por procedimiento.

## 4. Nómina

### 4.1 Qué hay en cada base

| Fuente | Qué contiene | Lectura |
|---|---|---|
| `SismaContabilidad` | 60 comprobantes de cada tipo (12, 28 y 29), 202401–202610 | Es la nómina contable real |
| `Sisma_FacturacionElectronica` | 98 a 103 nóminas electrónicas al mes en 2026, hasta noviembre, sin rechazos ni CUNE faltante | Es la nómina electrónica real |
| `Sisma_Nomina` | 20 quincenas de 2026, contratos y conceptos | Copia de pruebas o en implantación |

**Por qué `Sisma_Nomina` no es la fuente:**

- Su interfaz contable apunta a `SismaContabilidad_test`.
- Los identificadores contables que guarda corresponden, en la contabilidad real, a recibos y facturas.
- Sus quincenas se crearon meses después del periodo.
- Solo 5 de 20 quincenas figuran pagadas.
- El neto coincide con contabilidad en 4 quincenas; en 15 es menor entre 0,3 % y 6,4 %, y en la última es un 27 % menor.

**Por qué probablemente es Zeus:** la nómina electrónica lee por servidor vinculado la base `Nomina_ZeusSalud`. Esto prueba el origen de la nómina electrónica, no el de los comprobantes contables. Ningún procedimiento de `SismaContabilidad` ni de SismaSalud contiene el texto de esos comprobantes, así que los genera otra aplicación o una carga externa.

### 4.2 Comprobantes reales

| Documento | Contenido | Contrapartida principal |
|---|---|---|
| 12 Nómina | Sueldos, recargos, auxilio, vacaciones y primas | 2301010601 Salarios por pagar, salud, pensión, libranzas y retención |
| 28 Prestaciones | Cesantías, intereses, prima y vacaciones | 2301020601 y siguientes |
| 29 Parafiscales y seguridad social | Pensión, ARL, caja y aportes | 230110, 230120 y 230122 |

- Dos juegos por mes, sin anulados en 2026.
- El gasto lleva centro de costo en todas sus líneas; los pasivos, ninguno.
- Se registran entre 2 y 20 días después del fin de la quincena; la primera de agosto entró en septiembre.
- El pago se hace aparte, con egresos 02 por quincena o por liquidación de contrato.

### 4.3 Cómo funciona `Sisma_Nomina`

1. Contratos, novedades, ausencias y descuentos.
2. Apertura de la quincena y cálculo de conceptos.
3. Cierre (`Sp_Cerrar_nomina`), que se puede reabrir mientras no esté pagada.
4. Pago (`Sp_pago_nomina`), que también descuenta cuotas de préstamos y embargos.
5. Contabilización separada de salarios, provisiones y parafiscales.
6. Reverso con motivo obligatorio, mediante un documento de anulación.

Controles útiles como referencia: se detiene si falta tercero, centro de costo, auxiliar o fuente contable. En esta copia no están configuradas la fuente ni la cuenta del comprobante de egreso, por lo que ese paso fallaría.

### 4.4 Relación con SIGAV Nómina

SIGAV ya importó contratos e históricos de un origen con la estructura de `Sisma_Nomina` (ver [Nomina-OrigenRemoto.md](Nomina-OrigenRemoto.md)). **Antes de usar esos históricos como saldos hay que confirmar si ese origen es el oficial o la implantación en paralelo**, porque la copia local no cuadra con la contabilidad. No se consultó el servidor remoto.

## 5. Qué significa para SIGAV

**Caja**
- Recibir el recibo ya contabilizado; no volver a generar el asiento.
- Identificador único: base de origen + `pagos.id`, con el número de documento contable como verificación.
- Tratar la anulación como evento propio, porque el recibo original queda en cero.
- Valor nuevo posible: arqueo por cajero y turno, y consignación enlazada a sus recibos.

**Honorarios**
- No hay módulo que integrar. Primero hacen falta médico–tercero, tarifas y médico en el cargo.
- Un control inicial sencillo: relacionar la cuenta de cobro con la lista de servicios que incluye.
- Mantener la provisión y su reverso mensual.

**Nómina**
- Elegir una sola fuente oficial. Dos sistemas contabilizando la misma quincena duplicarían el gasto.
- Conservar los tres comprobantes (12, 28 y 29) y el centro de costo en el gasto.
- Impedir contabilizar dos veces la misma quincena y tipo.
- Antes de cualquier cambio, cuadrar al menos dos quincenas y un mes de seguridad social contra contabilidad.

## 6. Preguntas para el equipo

1. ¿Qué sistema liquida hoy la nómina oficial y quién sube los comprobantes 12, 28 y 29?
2. ¿`Sisma_Nomina` está en implantación o se abandonó? ¿SIGAV importó del oficial?
3. ¿Dónde se registra el arqueo diario de caja?
4. ¿Todo el recaudo es en efectivo o también se reciben transferencias y tarjetas?
5. ¿Cómo se verifica que un honorario corresponde a servicios prestados y no pagados antes?
6. ¿Los honorarios pendientes de 2023 y 2024 son deuda vigente, acuerdos de pago o partidas por depurar?

## 7. Límites

- Las copias tienen cortes distintos: contabilidad llega a principios de noviembre; caja, a principios de diciembre.
- No se probó ningún proceso ni se revisó si las liquidaciones de nómina cumplen la norma.
- Las antigüedades de honorarios se calcularon por tercero y número de factura; un número mal digitado las altera.
