# Nómina, prestaciones, pagos y entrega a Contabilidad

Instalación: `Database/NominaOperacion.sql`, después de `NominaGestion.sql` y `NominaAutomatizacion.sql` y antes de `NominaEliminacion.sql`. En Contabilidad: `ContabilidadIntegracion.sql` y `ContabilidadValidacion.sql`. `ActualizarPublicacion.ps1` ya incluye la parte de Nómina.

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

Archivo oficial PILA, nómina electrónica DIAN, formato propio de cada banco, transferencia de dinero y depuración personal de la retención.

## Prueba

`dotnet run --project Tests/OperacionNomina -- .` crea una empresa ficticia, recorre todo el proceso y la elimina. La parte de Contabilidad se ejecuta en una transacción que se revierte.
