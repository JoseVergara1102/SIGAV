# Nómina: procesos almacenados y motor interno

La persistencia y las reglas de los registros base, cambios de periodo, matriz de cálculo, bases y resultados internos se ejecutan en `SigavSeguridad`. C# presenta formularios, transporta parámetros y muestra los resultados. `SigavNominaContext.SaveChanges` queda bloqueado para evitar introducir escrituras alternativas desde EF.

## Instalación

Ejecutar `dotnet run -- --generar-base-nomina --preparar-base-nomina`. El instalador conserva registros, prepara las tablas base, actualiza los accesos en `SigavSeguridad` e instala los dos archivos de procesos en una transacción SQL. Los lotes `GO` se ejecutan con `SqlCommand`, sin interpolar el contenido de los scripts.

Para una instalación manual, preparar primero el esquema base y la infraestructura `ConsultasSistema.sql`; después ejecutar `Database/NominaProcesos.sql` y `Database/NominaLiquidacion.sql` en `SigavSeguridad`. La navegación y permisos se instalan en `SigavSeguridad` mediante el comando de preparación. No se copian cuentas ni datos de otras bases.

## Procesos disponibles

| Procedimiento | Responsabilidad |
| --- | --- |
| `usp_Nm_ExigirAcceso` | Comprueba en SigavSeguridad la cuenta admin, rol activo, permiso y estado de la jerarquía del módulo. |
| `usp_Nm_Bloqueo` | Serializa las operaciones de escritura mediante un bloqueo de aplicación transaccional. |
| `usp_Nm_GuardarRegistro` | Guarda las ocho entidades base con validaciones, control de versión e historial antes/después. |
| `usp_Nm_CambiarPeriodo` | Abre, bloquea y reabre captura aplicando requisitos y transiciones. |
| `usp_Nm_Inicio` | Entrega los indicadores y periodos recientes. |
| `usp_Nm_Preparacion` | Comprueba los datos de empresa y vigencia para el diagnóstico. |
| `usp_Nm_GuardarRegla` | Registra el método y los factores de un concepto por empresa y vigencia. |
| `usp_Nm_FinalizarRegla` | Cambia la fecha final, con motivo y control de versión, sin excluir periodos ya calculados. |
| `usp_Nm_GuardarBase` | Registra o corrige días, IBC y base prestacional de cada contrato en un periodo abierto. |
| `usp_Nm_Liquidar` | Calcula y conserva una versión interna con líneas, totales e insumos. |
| `usp_Nm_AccionLiquidacion` | Registra revisión, aprobación, cierre y reverso de resultados internos. |
| `usp_Nm_ConsultarProceso` | Devuelve reglas, bases, liquidaciones, desglose e historial para las pantallas. |

Las consultas de los maestros que siguen utilizando EF se ejecutan mediante la infraestructura existente `usp_Sigav_Consultar`; no ejecutan cálculos financieros en C#.

## Validaciones de los maestros

- Lista cerrada de entidades y columnas; no se aceptan tablas arbitrarias ni campos desconocidos.
- NIT, identificación y códigos duplicados; texto obligatorio y longitudes de almacenamiento.
- Tipo correcto y estado activo de catálogos y entidades relacionadas.
- Contratos y periodos con vigencias cruzadas; empresa, grupo y periodicidad.
- Fechas de novedades dentro del contrato y periodo; captura abierta y empleado activo.
- Referencias repetidas de novedades y porcentajes o cantidades fuera de rango.
- Conservación de condiciones de contratos y conceptos con novedades o resultados calculados.
- Versiones obsoletas rechazadas en SQL, con escritura e historial en la misma transacción.

El historial detallado está en `NmTrazaProceso`. Contiene valores anteriores y posteriores, actor, operación y motivo. Su acceso debe limitarse porque contiene datos personales de los registros.

## Métodos de cálculo

| Método | Fórmula interna |
| --- | --- |
| Salario | Salario contractual / divisor × días salariales registrados × factor. |
| Horas | Salario contractual / horas pactadas × suma de cantidades de novedades × factor / divisor. |
| Fijo | Factor / divisor. |
| Novedad | Suma de los valores registrados en novedades del concepto. |
| PorcentajeSalario | Salario contractual × factor / 100 / divisor. |
| PorcentajeDevengado | Total de devengos calculados × factor / 100 / divisor. |
| PorcentajeIBC | IBC explícito del contrato y periodo × factor / 100 / divisor. |
| PorcentajePrestaciones | Base prestacional explícita × factor / 100 / divisor. |

Los porcentajes de bases calculadas se aplican después de los devengos y no pueden generar nuevos devengos circulares. Se exige exactamente una regla de salario. Todas las novedades deben corresponder a una regla de horas o de valor; no se ignoran movimientos silenciosamente. Los importes de cada línea se redondean a dos decimales; los totales se obtienen de esas mismas líneas. El neto es devengos menos deducciones; aportes y provisiones se conservan aparte. Se rechazan netos negativos.

No se precargan tasas, divisores normativos, topes, exoneraciones o reglas tributarias. Los días, IBC y base prestacional son entradas revisadas y soportadas. El proceso no determina su aplicabilidad legal ni calcula automáticamente la depuración de esas bases. Un periodo que atraviesa un cambio de reglas debe dividirse antes de calcular.

## Versiones y transiciones

1. Revisar la empresa de Configuración / Organización institucional y preparar empleados, contratos, conceptos, parámetros y reglas. La ficha empresarial se consulta directamente desde Configuración; ver [Organización institucional compartida](Nomina-OrganizacionInstitucional.md).
2. Abrir captura; registrar novedades y bases de todos los contratos elegibles.
3. Bloquear captura y calcular una prueba interna.
4. Consultar las líneas y sus bases, cantidades, factores y divisores.
5. Revisar → aprobar → cerrar el resultado interno, siempre con motivo.
6. Para corregir un resultado vigente, revertirlo y reabrir la captura.

Cada recálculo conserva la versión anterior como sustituida. No puede recalcularse una versión revisada, aprobada o cerrada sin revertirla. Un reverso conserva el resultado y su historial. La clave de solicitud evita duplicar la misma operación y se rechaza reutilizarla para otro contenido.

`NmLiquidacion`, `NmLiquidacionEmpleado`, `NmLiquidacionLinea` y `NmAccionLiquidacion` conservan resultados, condiciones contractuales, reglas e insumos utilizados. La captura no puede reabrirse mientras haya una liquidación vigente; esta protección también se verifica en la base.

## Alcance real y límites de producción

El motor está habilitado para **pruebas internas**. SQL rechaza `@EsPrueba=0`. La revisión, aprobación y cierre actuales son actuaciones internas de prueba, no autorización bancaria ni segregación de funciones: el acceso sigue reservado exclusivamente a admin.

Siguen pendientes la validación e implementación de todos los casos legales del régimen, la retención y bases legales automáticas, límites e intereses de descuentos, causación y pago legal de prestaciones y vacaciones, liquidaciones definitivas, acumulados oficiales, segregación de funciones, pagos bancarios, PILA, integración contable y generación/transmisión DIAN. La existencia de reglas de porcentajes no completa esos procesos.

`NominaGestion.sql` añade obligaciones y cuotas con abonos documentales, libro de saldos por contrato, vacaciones administrativas, comprobantes históricos y asientos internos balanceados con reverso. Consulta [Gestión y salidas internas](Nomina-Gestion-SQL.md) para conocer los procedimientos, controles y límites de estas funciones.

Las integraciones requieren empresa y régimen, banco y formato de dispersión, operador PILA, modalidad o proveedor DIAN, plan de cuentas y evidencias de pruebas reales. No se simulan respuestas de bancos, operadores ni autoridades y no se transmiten documentos desde estos SP.

El rol de base `NmEjecutorProcesos` concede ejecución de los procedimientos específicos. No se vincula automáticamente a usuarios ni se sustituyen credenciales. Para desplegar, configurar una identidad de servicio con permisos mínimos y los permisos necesarios entre las dos bases; el identificador de usuario debe proceder exclusivamente de la sesión validada del servidor. Las credenciales de base no se entregan a los usuarios de la aplicación. Los procedimientos CRUD genéricos de instalaciones anteriores no se usan en el flujo nuevo y no deben concederse a la identidad de servicio.

## Verificación

`dotnet run --project Tests/BaseNomina` prueba formularios y SP, duplicados, relaciones, concurrencia, fórmulas con cantidades artificiales, repetición idempotente, transiciones, cierre, reverso y bloqueo de captura. Los datos temporales se eliminan. `Tests/InicioNomina` verifica la exclusividad de admin y el ingreso a Tickets por permisos.

## Valores en pesos enteros

La nómina no maneja centavos. Cada concepto, base, novedad, saldo y asiento generado por Nómina se redondea al peso, y los totales suman esos valores enteros. Las fórmulas multiplican antes de dividir para que los medios pesos suban siempre. Los días, las horas, las tarifas y los factores conservan sus decimales. Las quincenas de un salario impar pueden sumar un peso más que el valor mensual.

El redondeo se hace sobre el acumulado del mes: cada quincena es el acumulado menos lo anterior (`fn_Nm_ValorDias`, `fn_Nm_DiasPreviosMes`), así las dos suman exactamente el salario, el auxilio y los aportes mensuales.

## Descuentos por quincena

`NmParametroAnual.DescuentaAmbosPeriodos`: con N, `usp_Nm_Liquidar` calcula las deducciones de la primera quincena, las guarda en `NmLiquidacionLinea.Diferido` con valor 0 y marca `NmLiquidacionEmpleado.Diferida`. La última del mes las suma y deja `Diferido` en negativo. Las cuotas de préstamos aplazadas se abonan al aprobar la quincena que las descuenta. Quien termina contrato en la primera quincena no se aplaza.

## Comprobante unificado del mes

`usp_Nm_Comprobante` con `@DelMes=1` devuelve los resultados vigentes de todos los periodos del mes; `ComprobantePago.Nomina(d,true)` los suma en una hoja por contrato. Sin `@DelMes`, la quincena que descuenta lo aplazado muestra la base y la cantidad del mes completo.

## Retención en la fuente

`usp_Nm_PropuestaPeriodo` crea la novedad `AUTO-RETENCION` (DX01) en la última nómina del mes. `NmRetencionMes` guarda la base y la renta exenta usada; los meses anteriores a SIGAV salen del registro importado, con el último cálculo de cada mes. El tope del 25 % es anual (790 UVT). La prima legal no entra en esta base.

## Talento Humano, recálculo y simulación

- `fn_Nm_Ausencias(@Desde,@Hasta)` es la única fuente de ausencias y vacaciones: une `NmAusencia`, `NmSolicitudVacacion`, `ThAusencia` y `ThVacacion`. Solo aplica lo aprobado; lo registrado en Nómina tiene prioridad si las fechas se cruzan.
- `NmMotivoAusencia` define cómo entra cada motivo de Talento Humano. Un motivo sin definir genera un aviso y no se aplica.
- `NmAusenciaPeriodo` guarda lo que tomó cada periodo. `usp_Nm_ConsultarAlineacion` lo compara con lo que hay hoy.
- `usp_Nm_RecalcularPeriodo` reversa, reabre, prepara y calcula en una sola transacción, con las quincenas posteriores del mismo mes. Con `@SoloReabrir=1` deja abierta la captura. El resultado siempre queda Calculada.
- `usp_Nm_SimularMes` ejecuta el cálculo real para una persona y siempre deshace la transacción. Los identificadores consumidos no se reutilizan.
- Una ausencia puede registrarse sobre un periodo calculado; después se recalcula. Solo se bloquea si la liquidación está Cerrada.
- La liquidación se muestra en tres pestañas: Nómina, Provisiones y Parafiscales (seguridad social y parafiscales a cargo de la empresa).
