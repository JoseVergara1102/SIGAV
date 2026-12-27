# SismaSalud: reportes, indicadores y tableros gerenciales

Fecha del estudio: 25-12-2026. Solo lectura sobre el código activo de `ips`, las bases locales y el código de SIGAV. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md). La seguridad y el funcionamiento interno de los reportes están en [SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md](SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md).

Sin importes ni datos de personas: las comparaciones de dinero van en porcentaje.

## 1. Idea central

- Sisma tiene muchos reportes, pero **pocos indicadores confiables**. Varios muestran cero o un valor equivocado sin ningún aviso.
- El caso más claro es la **ocupación hospitalaria**: muestra cerca de 27 %, una cifra creíble pero mal calculada.
- El reporte gerencial y la contabilidad son cercanos en el acumulado de diez meses (94 %), pero **no coinciden por mes**: junio da 33 % y octubre 156 %.
- Para SIGAV conviene definir unos pocos indicadores, cada uno con fórmula, fuente, fecha base y responsable, en lugar de copiar los de Sisma.

```mermaid
flowchart LR
  S[(SismaSalud)] --> R[242 reportes activos]
  S --> A[Indicadores de atención]
  S --> G[Movimiento gerencial]
  I[(SismaInventario)] --> F[Reportes de inventario]
  C[(SismaContabilidad)] --> E[Estados financieros]
  C -.pagos.-> G
  V[(SIGAV)] --> P[Paneles por módulo]
```

No hay un almacén de datos ni cierres de indicadores. Todo se calcula en el momento sobre las tablas de operación, por lo que **un mes pasado puede cambiar** si se corrige una factura.

## 2. Qué existe en Sisma

| Familia | Dónde | Estado |
|---|---|---|
| Informes y Estadísticas | `rep_informe` y `rep_cliente_informe` | 136 + 106 activos |
| Consolidados | `Vistas/Estadisticas/CtrlGrupo.php` | En uso |
| Indicadores de atención | `Enfermeria/IndicadoresAtencion.php` y siete procedimientos | Parte sin datos |
| Movimiento gerencial | `spRptMovimientoGerencial` y su versión diaria | Funciona, lento |
| Reporte gerencial general | `spReporteGerencialGeneral` | Listas operativas: admisiones, egresos, camas y pedidos |
| Indicadores («Salud Gestor») | `ips/Reportes/App`, tablas `*_ZSE` | 53 definidos; sin uso en 2026 |
| Contabilidad e inventario | Plantillas FastReport de los módulos .NET | Balance, resultados, flujo de caja, impuestos y otros |

### Uso real

El registro de menús guarda la apertura del módulo, no el reporte elegido.

| Opción | Aperturas en 2026 | Usuarios |
|---|---:|---:|
| Consolidados | 171 | 23 |
| Informes y Estadísticas | 139 | 22 |
| Censo estadístico | 1 | 1 |
| Indicadores («Salud Gestor») | 0 (última: diciembre de 2025) | — |

El uso es bajo para 242 reportes. No se ve el uso de las opciones internas, como los indicadores de atención y el movimiento gerencial.

## 3. Indicadores de atención: qué tan confiables son

Se ejecutaron o se revisaron contra los datos de 2026.

| Indicador | Resultado | Por qué |
|---|---|---|
| Ocupación hospitalaria | **Equivocado** | Ver abajo |
| Ocupación, estancia, giro y mortalidad en UCI de adultos | **Siempre cero** | Ningún pabellón está marcado como UCI (`EsUciAdulto`, `EsCuidadoIntensivo`, `EsCuidadoIntermedio`) |
| Reingreso | **Siempre cero** | La marca `reingreso` no está puesta en ninguna de las 48.158 admisiones de enero a octubre |
| Flebitis | **Siempre cero** | `CateterPeriferico` está vacía. Además, el rótulo dice «días» y el cálculo suma horas |
| Úlceras por presión en UCI | **Siempre cero** | Depende de la marca de UCI; el último registro es de julio de 2024 |
| Triage y mortalidad neonatal | **Prácticamente sin datos** | `nuevo_triage`, la tabla que consulta el indicador de triage, tiene 1 registro; `neonatos` está vacía |
| Oportunidad de citas | **Subestimado** | Ver abajo |
| Admisiones facturadas | Utilizable | Cuenta las admisiones del mes que ya tienen factura; los meses recientes siempre salen más bajos |

Un cero en estos casos significa «no hay dato», no «no hubo eventos». Es un riesgo si se informa a un ente de control.

### Ocupación hospitalaria

Son dos errores que se compensan en parte:

1. Los días ocupados están en **días**, pero las camas disponibles están en **horas**. Eso divide el resultado entre 24.
2. Solo cuentan las camas con fecha de creación. **76 de las 81 camas no la tienen**, así que el cálculo toma unas 3 camas.

El resultado (20 % a 30 % según el mes) parece normal y por eso puede pasar inadvertido. También incluye cirugía como hospitalización y deja fuera los pabellones UCI 2, que no están marcados y no tienen camas activas.

No se propone una cifra correcta: antes hay que acordar qué camas cuentan y revisar los movimientos sin salida.

### Oportunidad de citas

Suma los días de espera solo de las citas atendidas, pero divide entre **todas**, incluidas las canceladas.

| Mes de 2026 | Reporte de Sisma | Solo citas atendidas |
|---|---:|---:|
| Enero | 32,8 días | 48,1 días |
| Octubre | 23,6 días | 30,6 días |

La segunda columna mide de la solicitud a la fecha de la cita. Las citas de control programadas a varios meses suben el promedio, así que conviene separarlas de las de primera vez.

## 4. Movimiento gerencial

| Columna | Fecha que usa | Observación |
|---|---|---|
| Vendido | Fecha del servicio | Incluye cuentas abiertas |
| Facturado | `fecha_egreso`, que en la práctica es la fecha de contabilización | Factura vigente |
| Radicado | Fecha de radicación | — |
| Por radicar | `fecha_egreso` | — |
| Glosado | Fecha de radicación de la glosa | — |
| Devuelto | Fecha de la nota | — |
| Conciliado | Fecha del servicio | — |
| Pagado y Por cobrar | — | **Fijos en cero** en la vista resumida por periodo |

Cada columna usa una fecha distinta. Por eso, una fila mensual **no sigue las mismas facturas** y no debe leerse como un embudo.

### Contra la contabilidad (cuentas 41)

| Mes de 2026 | Facturado gerencial / ingreso contable |
|---|---:|
| Enero a mayo | 93 % a 96 % |
| Junio | **33 %** |
| Julio a septiembre | 90 % a 95 % |
| Octubre | **156 %** |
| Enero a octubre | 94 % |

**Por qué junio y octubre:** entre las admisiones facturadas en octubre hay 1.690 que ingresaron en junio y 1.468 en septiembre. Todo indica que se volvieron a facturar. Su fecha cambió en salud, pero el ingreso contable quedó en el mes original.

La diferencia del acumulado se explica en parte porque el reporte excluye los contratos de tipo 1 y la contabilidad no. No se concilió factura por factura.

### Otros puntos

- La vista resumida anual **no terminó en 58 segundos** en esta copia.
- El cálculo de glosas compara el número de factura consigo mismo y une el contrato solo por sede. Hoy **no altera el resultado**: las 1.915 glosas de 2026 quedan incluidas igual. Fallaría si se mezclan tipos de contrato.

## 5. Otros hallazgos

- **Permisos:** hay 3.210 asignaciones de reportes a 36 niveles de acceso, y 11 niveles tienen más de 140 reportes. El permiso solo filtra la **lista** (`spInformes`). Al abrir `reporte_dinamico.php` no se vio que se valide de nuevo, así que quien conozca la dirección podría abrir un reporte no asignado. No se probó.
- **Reportes parecidos:** existen al menos cuatro de admisiones o egresos con nombres casi iguales, y dos «Análisis de costos».
- **Nombres dañados:** varios títulos tienen tildes ilegibles.
- **Indicadores ajenos a la clínica:** la lista de 53 incluye cataratas, reemplazo de cadera, odontología y programas de afiliados.
- **Contabilidad:** es la familia más completa: balance, resultados por centro de costo, cambios en el patrimonio y flujo de caja. Hereda las reservas ya halladas en los centros de costo de las bodegas.
- **No se encontró un tablero que una** facturación, costos y contabilidad.

## 6. Lo que ya tiene SIGAV

| Módulo | Contenido | Observación |
|---|---|---|
| Inventario | Rotación, días de inventario, cobertura, valor vencido, compras y consumo por mes, Pareto ABC | Fórmulas explicadas en pantalla. Sin movimientos todavía |
| Calidad | Panel, indicadores de gestión con meta, resultado, fuente y frecuencia | Buena estructura; sin registros aún |
| Tickets | Cumplimiento por área y exportación de casos | Muestra la fecha y hora de corte |
| Talento Humano | Personal, contratos por vencer, ausentismo y alertas | Cada dato respeta el permiso del usuario |
| Activos | Costos, renovación y mantenimiento | — |
| Nómina | Consultas y reportes | — |

**Lo que SIGAV hace mejor:** separa ver de exportar, muestra la fecha de corte en Tickets y explica las fórmulas en Inventario.

**Lo que falta:** un catálogo único de indicadores, un cierre mensual que congele los valores y un tablero que reúna varios módulos.

## 7. Qué significa para SIGAV

1. **Ficha única por indicador:** nombre, fórmula, fuente, fecha base, inclusiones, meta, responsable y versión. Calidad ya tiene la mayoría de estos campos.
2. **Cierre mensual:** guardar el valor, la fecha de corte y la versión de la fórmula. Una corrección posterior crea un valor nuevo, sin borrar el anterior.
3. **«Sin dato» no es cero:** mostrarlo aparte e indicar cuántos registros faltan.
4. **Separar dos preguntas:** cuánto pasó en el mes y qué ocurrió con las facturas de ese mes.
5. **Acceso al detalle:** cada cifra debe abrir los registros que la forman, según el permiso.
6. **No calcular sobre la base de operación** en horas de trabajo: usar una copia o una carga nocturna.
7. **Datos clínicos en Sisma:** SIGAV recibe solo totales.

### Tablero gerencial propuesto para empezar

| Indicador | Fuente | Condición previa |
|---|---|---|
| Facturado, radicado y por radicar | SismaSalud | Fijar la fecha base y tratar la refacturación |
| Ingreso, costo y resultado | SismaContabilidad | Periodo cerrado |
| Glosa inicial y aceptada | SismaSalud | — |
| Cartera por edad y recaudo | SismaContabilidad | Fijar la fecha de vencimiento |
| Valor de inventario, rotación y vencidos | Inventario | Conciliar con contabilidad |
| Costo por centro | Contabilidad | Corregir los centros de las bodegas |
| Diferencia salud, inventario y contabilidad | Las tres | Es el control de la integración |
| Personal y ausentismo | SIGAV | Ya disponible |

Ocupación, reingreso y UCI deben esperar a que se corrijan los datos en Sisma.

## 8. Preguntas para el equipo

1. ¿Alguien informa la ocupación, el reingreso o los indicadores de UCI con estas pantallas? ¿De dónde sale la cifra oficial?
2. ¿Qué ocurrió con las facturas de junio y septiembre que se volvieron a emitir en octubre?
3. ¿Qué fecha define «facturado» para la gerencia?
4. ¿Cuáles son los diez indicadores que revisa la gerencia cada mes, y en qué formato?
5. ¿Se puede retirar «Salud Gestor»?
6. ¿Qué camas cuentan para la ocupación y cuáles pabellones son UCI?
7. ¿Quién aprueba la fórmula de cada indicador?

## 9. Límites

- La copia de salud llega a mediados de diciembre y la contabilidad a noviembre. Las comparaciones usan enero a octubre.
- Se ejecutaron la ocupación hospitalaria y la de UCI. El movimiento gerencial no terminó, así que se midieron sus partes con consultas equivalentes. El resto se evaluó por su código y los datos que necesita.
- No se revisaron uno por uno los 242 reportes ni las plantillas FastReport.
- La refacturación de octubre se deduce de las fechas; no se confirmó factura por factura.
- No se cambió nada en Sisma, en SIGAV ni en las bases.
