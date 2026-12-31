# Parámetros generales de contratos, turnos y activos

Configuración · Parámetros generales. Se guardan en `SistemaParametros`.

| Parámetro | Columna | Inicial | Efecto |
|---|---|---|---|
| Maneja Nómina en contratos | `ManejaNominaContratos` | `N` | Con `S`, Talento Humano · Contratos muestra la vista de Nómina: simular el pago, actualizar y liquidar. Con `N`, conserva la vista de Talento Humano. |
| Contratos por vencer (días) | `DiasContratosPorVencer` | 90 | Ventana del panel de Talento Humano y del tablero de Calidad. |
| Contratos por vencer en el inicio (días) | `DiasContratosInicio` | 30 | Ventana de «Próximos vencimientos» en el dashboard general. |
| Semanas en que se promedian las horas | `SemanasCicloTurnos` | 3 | Ciclo del cuadro de turnos. Máximo legal: 3 semanas. |
| Las vacaciones y ausencias bajan las horas del ciclo | `AusenciasBajanMeta` | `S` | Cada día de vacaciones o ausencia resta una jornada a las horas ordinarias del ciclo. |
| Al registrar vacaciones, el sábado aparece como laboral | `SabadoHabilVacaciones` | `S` | Valor inicial de la casilla «El sábado es laboral». Cada registro guarda el suyo, y con él se calculan los días hábiles, sin domingos ni festivos. |
| Vencimientos próximos de equipos (días) | `DiasVencimientosActivos` | 30 | Garantías, controles, contratos de servicio y órdenes de Activo Fijo. |
| Aviso de renovación de licencias (días) | `DiasAvisoLicencias` | 90 | Desde cuándo una licencia aparece por vencer. |

## Quién ve la vista de Nómina en contratos

`NavegacionService.NominaEnContratosAsync` exige el valor `S` y permiso sobre `nom.contratos`. Quien no lo tiene conserva la vista de Talento Humano aunque el parámetro esté en `S`. Al guardar o volver desde esa vista se llega a Nómina · Contratos.

Cambiar las semanas del ciclo recalcula las horas extras del cuadro; lo ya enviado a Nómina no cambia.

Instalación repetible: `Database/ActualizarCuentasBuscadores.sql` y `Database/ProcedimientosSistema.sql`.
