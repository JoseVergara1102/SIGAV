# Nómina: obligaciones, saldos y salidas internas

La lógica de negocio, los saldos, las validaciones y las transacciones se ejecutan en procedimientos almacenados de `sigavnomina`. C# transporta parámetros y presenta resultados. Los usuarios, roles y permisos siguen en `SigavSeguridad`; únicamente `admin` con rol `Administrador` tiene acceso a Nómina.

## Funciones implementadas

| Pantalla | Comportamiento |
| --- | --- |
| Obligaciones | Préstamos, libranzas y embargos con tercero, referencia, capital, cuota, vigencia y soporte. |
| Detalle de obligación | Programación de cuotas por periodo, reserva de saldo, novedad de deducción, cancelación de cuotas sin abonos y abonos documentados. |
| Saldos | Movimientos por contrato de vacaciones en días y prima, cesantías e intereses en dinero; consulta por fecha de corte; movimientos inversos con motivo. |
| Vacaciones | Solicitud con fechas y días revisados; control de cruces; aprobación contra saldo y cancelación con movimiento inverso. |
| Comprobantes | Consulta individual o de toda la liquidación desde resultados históricos, impresión y CSV de totales. |
| Contabilidad | Cuentas por empresa y concepto, cuenta de netos por pagar, asiento interno balanceado, consulta, CSV y reverso conjunto con la liquidación. |

La Guía del sistema incluye el orden de preparación y los pasos de cada pantalla.

## Instalación

`dotnet run -- --preparar-base-nomina` instala de forma aditiva `NominaProcesos.sql`, `NominaLiquidacion.sql` y `NominaGestion.sql`, en ese orden y en una transacción. Después actualiza accesos en la base de seguridad. Repetir la instalación conserva registros. No importa personal ni cambia credenciales.

La primera instalación exige que ya exista la estructura base; `--generar-base-nomina --preparar-base-nomina` genera e instala esa estructura.

## Procedimientos públicos nuevos

| Procedimiento | Operación |
| --- | --- |
| `usp_Nm_RegistrarObligacion` | Registrar principal, cuota y soporte. |
| `usp_Nm_ProgramarCuota` | Reservar saldo y generar una novedad mediante el SP de maestros. |
| `usp_Nm_AbonarObligacion` | Registrar evidencia de un abono libre o asociado a una cuota. |
| `usp_Nm_CancelarCuota` | Conservar la cuota cancelada y retirar su novedad si no hay abonos ni resultados vigentes. |
| `usp_Nm_RegistrarSaldo` | Registrar un movimiento soportado, sin permitir saldos negativos. |
| `usp_Nm_ReversarSaldo` | Registrar el inverso de un movimiento manual original. |
| `usp_Nm_SolicitarVacaciones` | Registrar solicitud, comprobar fechas y cruces. |
| `usp_Nm_AccionVacaciones` | Aprobar o cancelar con versión actual y motivo. |
| `usp_Nm_GuardarMapaContable` | Crear o editar cuentas por empresa y concepto con concurrencia. |
| `usp_Nm_GenerarAsiento` | Crear un solo asiento desde una liquidación aprobada o cerrada. |
| `usp_Nm_Comprobante` | Consultar cabecera y resultados históricos por empleado. |
| `usp_Nm_ConsultarGestion` | Consultar listados y detalles de estas funciones. |

`usp_Nm_MoverSaldoInterno` y `usp_Nm_ReversarAsientoInterno` son auxiliares que exigen una transacción existente; no se les concede ejecución directa al rol `NmEjecutorProcesos`. El rol concede ejecución de los procedimientos públicos específicos y no se vincula automáticamente a ninguna cuenta.

## Controles de integridad

- Las escrituras comparten el bloqueo de aplicación de Nómina y transacciones SQL.
- Las claves de solicitud permiten reintentar cuotas, abonos, movimientos y solicitudes sin duplicar contenido. Reutilizarlas para otro contenido se rechaza. Aprobar o cancelar exige la versión actual: un formulario obsoleto debe volver a consultarse.
- Una cuota solo se programa una vez por obligación y periodo. Cancelarla conserva esa referencia; una corrección posterior requiere otra obligación soportada.
- Disponible = capital menos abonos documentados menos cuotas pendientes reservadas. Un abono libre no consume saldo reservado; debe asociarse a la cuota correspondiente.
- La cuota pasa a aplicada solo cuando sus abonos documentados completan su valor. Terminar de abonar el capital desactiva la obligación.
- Una novedad de cuota se corrige desde Obligaciones; su edición manual se rechaza. Para calcularla se necesita una regla vigente de tipo `Novedad`.
- Cancelar una cuota requiere captura abierta, ausencia de abonos y reverso previo de cualquier resultado vigente del periodo.
- Los movimientos de saldo se ordenan por fecha e identificador. Un registro retroactivo también se rechaza si provoca saldo negativo en cualquier fecha posterior.
- Las vacaciones usan el saldo documentado de días. Aprobar consume en la fecha inicial; cancelar una aprobación genera el inverso en la fecha inicial o en la fecha actual de Colombia si aquella ya pasó.
- El asiento exige todas las cuentas, débitos iguales a créditos y una liquidación aprobada o cerrada. Repetirlo devuelve el mismo asiento. Cambiar un mapa no modifica las líneas ya generadas.
- Reversar la liquidación y su asiento ocurre en una sola transacción. Las líneas históricas se conservan.
- La auditoría identifica al actor autenticado y conserva registros, versiones y motivos. Los formularios requieren token antifalsificación.

## Límites de producción

Estas funciones completan gestión administrativa y salidas **internas**. El motor conserva el bloqueo de liquidación oficial (`@EsPrueba=0`). Los comprobantes llevan la marca «NO ACREDITA PAGO» incluso al imprimirlos.

No se calculan intereses de obligaciones, prioridades ni límites legales de embargos; tampoco causación automática de prestaciones, días hábiles del calendario ni remuneración de vacaciones. Los abonos requieren evidencia: aprobar o cerrar una liquidación interna no confirma recaudos ni pagos.

Los asientos no se envían a otro sistema contable. El CSV exige un formato acordado, aceptación externa y conciliación antes de contabilizarse. Los comprobantes no son documentos DIAN ni existe todavía un portal de empleados. Faltan los procesos legales completos del régimen, retención, liquidaciones definitivas y las integraciones bancarias, PILA y DIAN.

El inventario de pendientes y condiciones de aceptación está en [Nómina y producción](Nomina-Produccion.md).

## Verificación

`Tests/BaseNomina` comprueba vistas y formularios, reglas SQL, capital y reservas, idempotencia, abonos parciales, cancelaciones, saldos por corte, movimientos retroactivos, vacaciones, resultados históricos, asientos balanceados y reversos conjuntos. Usa registros `NMTEST` y los elimina al terminar. `Tests/InicioNomina` comprueba selector, conexiones, exclusividad de admin y acceso a Tickets.

Si la aplicación está abierta y bloquea la salida habitual, compila las pruebas con `-p:UseAppHost=false -o artifacts/nomina-tests` y ejecuta la DLL desde esa carpeta. No es necesario detener la sesión para verificar.
