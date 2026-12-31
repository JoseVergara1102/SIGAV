# Nómina: preparación automática, condiciones, ausencias, historial y retiro

Instalación: `--preparar-base-nomina` (tablas, procedimientos y accesos) y `--ajustar-nomina-2027` (reglas de 2027). Script: `Database/NominaAutomatizacion.sql`. Nada de esto paga, transmite PILA ni envía documentos a la DIAN.

## Orden de trabajo

1. **Condiciones de cotización**: pensión, clase de riesgo ARL y alto riesgo por contrato; porcentaje de cada devengo en cada base; botón para completar las reglas de 2027.
2. **Ausencias e incapacidades**: tipo, fechas, prórroga y número de soporte, sin diagnóstico. Las vacaciones aprobadas entran desde su módulo.
3. **Novedades**: horas extra y recargos se capturan por cantidad; el valor lo calcula la regla.
4. **Liquidación → Preparar automáticamente**: vista previa y aplicación. Si algo cambia entre la vista previa y la aplicación, se rechaza.
5. Bloquear la captura, calcular la primera quincena, después la segunda.

## Reglas aplicadas

| Tema | Regla |
| --- | --- |
| Días | Mes de 30; el día 31 no suma ni resta |
| Incapacidad general | Días 1–2 empresa y 3–90 al 66,67 %; 91–180 al 50 %; nunca menos del mínimo diario |
| IBC | Mínimo proporcional, tope de 25 mínimos; integral sobre el 70 % |
| Pensión | 4 % y 12 %; cero en contratos marcados como «no cotiza» |
| ARL | 0,522 · 1,044 · 2,436 · 4,35 · 6,96 % sobre el tiempo laborado |
| Caja | 4 % de la base parafiscal |
| Provisiones | Prima y cesantías 8,3333 %, intereses 1 %, vacaciones 4,1667 % (doble en alto riesgo) |
| Dominical y festivo | 90 % hasta el 30/06/2027 y 100 % desde el 01/07/2027 |
| Solidaridad | Ley 100 hasta marzo de 2027; desde abril solo avisa |

**Ajuste del mes.** Salud, ICBF, SENA y transporte dependen del total mensual. Si una novedad de la segunda quincena cambia ese total, se liquida el mes completo menos lo ya calculado. Mientras exista ese ajuste no se puede recalcular ni reversar la primera quincena.

## Conceptos por contrato

`NmContratoConcepto` guarda los valores fijos que se pagan o descuentan en cada contrato (pantalla Contratos → Conceptos). Se sembró una vez con los 64 valores fijos del origen, aplicados en la segunda quincena. Salario, salud, pensión y solidaridad son automáticos; el transporte puede dejar de aplicarse. Al preparar el periodo entran como novedades `AUTO-CTO-…`; una novedad capturada del mismo concepto los reemplaza.

## Validación con 2026

`usp_Nm_PrepararReglas2026` crea las reglas de 2026: salud 4 %, exoneración por debajo de 10 mínimos, dominical 0,80 hasta junio y 0,90 desde julio, y 220 horas al mes hasta el 14 de julio (210 después). Se revisó de octubre a diciembre; los meses anteriores no se conciliaron.

Historial → Validar un mes trae las novedades de una quincena cerrada del origen (`ORIGEN-…`) y compara el neto del mes completo por contrato. Noviembre y diciembre de 2026 no tienen nómina cerrada importada. Un salario inferior al mínimo impide calcular.

## Diferencias deliberadas con el origen

- Tarifa ARL de las clases II a V: el origen la guarda multiplicada por 10.
- Indicador «constituye salario»: el origen lo guarda invertido.
- Base de prestaciones: se incluyen recargo nocturno festivo, extras festivas, horas adicionales y retroactivo, que el origen omite.
- Licencia no remunerada: no paga ni forma IBC.

## Pendiente de decisión o de norma

- UVT de 2027: $ 55.673, Resolución DIAN 000045 del 23/12/2026. Se tomó de publicaciones tributarias; falta contrastarla con el texto oficial.
- Ley 2381 de 2024: vigencia desde el 01/04/2027. Confirmar tabla de solidaridad y reparto de la cotización.
- Alto riesgo: los 10 puntos adicionales de pensión se avisan, no se calculan.
- Días sin pago: los aportes del empleador durante licencias no remuneradas y suspensiones se avisan, no se calculan.
- Saldos iniciales de vacaciones: sin registrar; el simulador de retiro los estima y propone como máximo 30 días.

## Pruebas

`Tests/AutomatizacionNomina`: 50 comprobaciones con importes calculados a mano y `Interfaz.cjs` para Chrome (escritorio y móvil, con `--servir`).

## Fechas del contrato y liquidación rápida

En **Contratos**, cada contrato activo tiene dos botones que abren una ventana flotante.

- **Actualizar contrato** (`NmContratoFechas`): cesantías e intereses pagados hasta, vacaciones cubiertas hasta, último aumento, último pago de prima y provisión de descuentos por vacaciones. Lo vacío conserva su valor. «Generar los periodos de vacaciones» rehace los periodos anuales completos que no tienen días tomados. «Ver detalle de periodos» (`NmPeriodoVacacional`) permite corregir días del periodo, disfrutados y compensados.
- **Liquidar contrato**: calcula con `usp_Nm_SimularRetiro` y registra con `usp_Nm_CalcularPrestaciones`. No cambia el contrato hasta aprobar la liquidación.

La prima y las cesantías se causan desde el día siguiente al último pago registrado (o aprobado en SIGAV, si es posterior). Si esa fecha es anterior al semestre o al año en curso, se usa el inicio del semestre o el 1 de enero y se avisa. Los días de vacaciones salen de los periodos completos menos lo tomado, más la parte proporcional; sin periodos, del saldo documentado.

Las fechas y los periodos se sembraron una sola vez desde Sisma (`contratos` y `dias_disfrute_pendiente_por_empleado`), solo con lectura.
