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

## Diferencias deliberadas con el origen

- Tarifa ARL de las clases II a V: el origen la guarda multiplicada por 10.
- Indicador «constituye salario»: el origen lo guarda invertido.
- Base de prestaciones: se incluyen recargo nocturno festivo, extras festivas, horas adicionales y retroactivo, que el origen omite.
- Licencia no remunerada: no paga ni forma IBC.

## Pendiente de decisión o de norma

- UVT de 2027: a 26/12/2026 solo hay proyecto de resolución ($ 55.673). Sin UVT registrada no se calcula ninguna liquidación de 2027.
- Ley 2381 de 2024: vigencia desde el 01/04/2027. Confirmar tabla de solidaridad y reparto de la cotización.
- Alto riesgo: los 10 puntos adicionales de pensión se avisan, no se calculan.
- Días sin pago: los aportes del empleador durante licencias no remuneradas y suspensiones se avisan, no se calculan.
- Saldos iniciales de vacaciones: sin registrar; el simulador de retiro los estima y propone como máximo 30 días.

## Pruebas

`Tests/AutomatizacionNomina`: 50 comprobaciones con importes calculados a mano y `Interfaz.cjs` para Chrome (escritorio y móvil, con `--servir`).
