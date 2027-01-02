# Nómina, prestaciones, pagos y entrega a Contabilidad

Instalación: `Database/NominaOperacion.sql`, después de `NominaGestion.sql` y `NominaAutomatizacion.sql` y antes de `NominaEliminacion.sql`. `Database/NominaElectronica.sql` se instala enseguida de `NominaOperacion.sql`. En Contabilidad: `ContabilidadIntegracion.sql` y `ContabilidadValidacion.sql`. `ActualizarPublicacion.ps1` ya incluye la parte de Nómina.

## Recorrido

1. **Normativa y vigencias:** se confirma el tratamiento tributario y la UVT del año. Todo cálculo es real; no hay modalidad de ensayo.
2. **Contabilidad / Revisión:** se cargan las cuentas sugeridas (solo las que faltan) y se corrigen los pendientes. Los descuentos que se pagan a una entidad usan tercero «Fijo» con su NIT. Si se cambia ese tercero cuando el asiento ya está preparado, `usp_Nm_ActualizarTercerosAsiento` lo actualiza sin cambiar valores, siempre que no esté contabilizado.
3. **Obligaciones:** se programan en una acción las cuotas del periodo.
4. **Liquidación:** se calcula, se revisa y se aprueba. La aprobación causa prima, cesantías, intereses y días de vacaciones, y abona las cuotas.
5. **Contabilidad:** el asiento se separa en nómina, provisiones y aportes, cada uno balanceado.
6. **Prestaciones y retiros:** prima, intereses, cesantías al fondo o liquidación definitiva.
7. **Pagos:** relación para el banco y confirmación con referencia.
8. **SIGAV Contabilidad / Integración:** se buscan los hechos de Nómina y se contabilizan.

## Reglas

- Mientras una liquidación esté calculada o revisada no mueve saldos, cuotas, contratos, pagos ni contabilidad. Eso ocurre al aprobarla.
- No se reversa un resultado con pagos vigentes. No se paga dos veces a la misma persona por el mismo resultado.
- Al aprobar una prestación se cancela lo provisionado y la diferencia va al gasto. Las vacaciones se controlan en días: su pasivo en pesos se concilia en Contabilidad.
- Al registrar un retiro, el contrato queda inactivo de inmediato y termina en la fecha de retiro (`NmContrato.RetiroId` guarda la liquidación que lo cerró). La nómina de ese periodo lo sigue incluyendo hasta esa fecha: paga los últimos días y no vuelve a provisionar.
- **Revertir liquidación** (Contratos o Prestaciones y retiros) deja el contrato activo con la fecha final que tenía, devuelve los saldos, reversa el asiento y anula el pago preparado. No procede si el pago ya se realizó, si una nómina se calculó después con ese retiro o si la persona tiene otro contrato activo que se cruza: el mensaje indica qué corregir primero.
- Un contrato liquidado no se edita ni se activa a mano. Eliminar una liquidación calculada también restaura el contrato.
- La prima no descuenta licencias no remuneradas ni suspensiones; cesantías e intereses sí. La base revisada por el responsable prevalece y queda en la traza.

## Días laborados en la liquidación del contrato

Al liquidar un contrato SIGAV pregunta «¿Incluir días laborados?» y no calcula hasta que se responde.

- **Sí**: la liquidación paga el sueldo de los días, el auxilio de transporte y las novedades del mes, y descuenta salud, pensión y lo programado. `usp_Nm_DiasLaborados` corre el cálculo real de la nómina con el contrato terminado en esa fecha y lo deshace; el detalle queda en `NmPrestacionDias`. La nómina conserva bases, aportes y provisiones de esos días, y guarda en `Pagado` lo ya reconocido para no pagarlo otra vez.
- **No**: la liquidación solo trae las prestaciones y la nómina del periodo paga los días con su comprobante.

Si la nómina se calculó antes de liquidar, no se deja revisar ni aprobar hasta recalcularla. Los periodos ya aprobados con esos días no se vuelven a pagar.

## Captura de novedades

`Nómina > Operación > Captura de novedades`: se elige el periodo, se busca al colaborador, se cambia un valor o se agrega un concepto, y se escribe el motivo. El valor queda en `NmValorManual` y la nómina se recalcula en el acto. Un devengo cambiado mueve sus bases, salud y pensión. En la liquidación aparece con otro color y muestra lo que daba la fórmula (`NmLiquidacionLinea.ValorCalculado`). «Recalcular» quita los cambios de esa persona en ese periodo. No admite cambios si ese periodo o uno posterior del mes está aprobado.

## Archivos

- **Horizontal y vertical**: Excel de una liquidación o del mes, con una fila por persona o una por persona y concepto. Los valores cambiados a mano van en amarillo.
- **Banco**: en el detalle del pago, archivo plano PAB de Bancolombia con la misma estructura que generaba Sisma. La cuenta, la clase de transacción, los textos y el orden de fecha y referencia se configuran allí mismo (`NmFormatoBanco`). El código del banco sale de «Código oficial» del catálogo o, si está vacío, del código. SIGAV no transfiere dinero; el primer archivo debe validarse con el banco.

## Comprobantes del mes y nómina electrónica

**Salidas y conciliación / Comprobantes de nómina** busca por mes y lista a cada contrato con sus dos quincenas y sus prestaciones aprobadas (`usp_Nm_ComprobantesMes`). En cada fila se imprime el comprobante final, se envía al correo y se descarga el XML.

- **Correo:** sale desde la cuenta de Talento Humano, con el PDF adjunto. Exige la nómina aprobada mientras el parámetro `ExigeAprobada` esté en S. Cada intento queda en `NmComprobanteEnvio`.
- **XML:** `usp_Nm_PrepararNominaElectronica` arma un documento por contrato y mes, lo numera con el prefijo de SIGAV y lo guarda en `NmDocumentoElectronico`. Volver a generarlo conserva el número. **No se transmite nada a la DIAN.**
- **Dos versiones, como en Sisma:** `Xml` es el documento pendiente, sin espacios de nombres y con software, código QR y CUNE vacíos. `XmlFirmado` es el mismo con esos datos y la firma XAdES-EPES. La descarga entrega el firmado cuando existe. Si cambia la nómina, el documento vuelve a pendiente y se firma de nuevo.
- **Firmar XML** exige el software, el PIN y el certificado en Configuración (se guardan cifrados en `NmFirmaElectronica`) y la nómina aprobada, según el mismo parámetro del correo. Firmar no transmite.
- Las cesantías consignadas al fondo se informan en el XML del mes de su corte, normalmente diciembre; no salen en el comprobante impreso porque no se pagan al colaborador.
- **Configuración:** prefijo, siguiente número, ambiente, municipio, método de pago, mensaje del correo y clasificación DIAN de los conceptos.

Antes de transmitir a la DIAN falta:

- registrar el certificado, el identificador y el PIN del software, y contrastar un CUNE de SIGAV con uno de Sisma;
- el servicio de envío y la lectura de la respuesta de la DIAN;
- notas de ajuste;
- contrastar los porcentajes de recargo de SIGAV con la tabla vigente de la DIAN;
- acordar con Sisma cuál de los dos programas emite cada mes, para no reportar dos veces.

## Hechos que recibe Contabilidad

| Hecho | Reversión | Tipo de documento |
| --- | --- | --- |
| Liquidacion | Reversion | 12 |
| Provision | RevProvision | 28 |
| Aportes | RevAportes | 29 |
| Prestacion | RevPrestacion | 12 |
| Pago | RevPago | 02 |

Contabilidad lee `vw_Nm_HechoContable`, `vw_Nm_HechoContableLinea` y `vw_Nm_TerceroContable`. Las cuentas que exigen auxiliar reciben uno con la referencia del documento (`NOM-`, `PRO-`, `APO-`, `PRE-`, `PAG-`).

## Fuera del alcance

Archivo oficial PILA, transmisión de la nómina electrónica a la DIAN, formato propio de cada banco, transferencia de dinero y depuración personal de la retención.

## Prueba

`dotnet run --project Tests/OperacionNomina -- .` crea una empresa ficticia, recorre todo el proceso y la elimina. La parte de Contabilidad se ejecuta en una transacción que se revierte.
