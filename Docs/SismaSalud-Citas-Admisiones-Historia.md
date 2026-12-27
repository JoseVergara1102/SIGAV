# SismaSalud: citas, admisiones e historia clínica

Estudio del 25-12-2026, **solo lectura**, sobre el código de `ips` y la copia local (CARDIO PRUEBA). No se consultó producción ni se cambió nada. Solo se usaron totales: no se leyó ni se copió contenido clínico ni datos de pacientes. Amplía [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md).

Las cifras son de atenciones de enero a octubre de 2026, salvo que se indique otra cosa.

## 1. Idea central

```mermaid
flowchart LR
  C[Cita<br/>citas] -->|confirmar| I[Ingreso<br/>ingresos]
  I --> E[Estudio o cuenta<br/>sis_maes]
  E --> H[Historia clínica<br/>hcingres]
  E --> K[Cargos<br/>sis_deta]
  H --> O[Órdenes y medicamentos]
  O --> K
  K --> F[Factura]
```

**La confirmación de la cita es el punto que une lo asistencial con lo económico**: crea el ingreso, la cuenta y, según el servicio, la historia y los cargos.

El **estudio** (`sis_maes.con_estudio`) es la llave que comparten historia, órdenes, cargos, factura y consumo de farmacia.

| Identificador | Qué es |
|---|---|
| `citas.id` | La cita |
| `ingresos.id` | El episodio de atención |
| `sis_maes.con_estudio` | La cuenta o estudio; se une al ingreso por `ingresos_deta` |
| `sis_paci.autoid` | El paciente |
| `citas.id_sede` | El **punto de atención**, no la sede institucional |

En `ordenes`, `orden_med` y `nueva_evolucion`, la columna `ingreso` guarda el **estudio**, no `ingresos.id` (comprobado con los registros de septiembre de 2026). En `hcingres`, `ingreso` es un número propio de la historia y el estudio está en `con_estudio`. Es una trampa fácil al cruzar datos.

## 2. Citas

### 2.1 Flujo y estados

| Estado | Significado | Citas | % |
|---|---|---:|---:|
| P | Apartada; sigue pendiente aunque la fecha pasó | 3.893 | 6 % |
| CC | Confirmada: ya tiene ingreso y cuenta | 10.659 | 16 % |
| A | Atendida | 37.267 | 56 % |
| C | Cancelada | 14.921 | 22 % |
| I | Incumplida | 1 | 0 % |
| **Total** | | **66.741** | |

- Al apartar se validan contrato activo, cupos, festivos y choque de horario. No se crea cuenta.
- Al confirmar se crean ingreso y estudio (`spAdmitir`), y se generan cargos según la configuración.
- Aplazar mueve la misma cita y deja un registro en `log_citas`.
- **Cancelar** conserva la cita; **anular** la copia al registro y la borra de `citas`.

El flujo detallado ya está documentado en `SismaSalud/Database/Documentacion/Citas/README.md`.

### 2.2 Lo que funciona

- Toda cita atendida o confirmada tiene estudio, y prácticamente todas tienen cargos (3 sin ellos).
- Casi todas las cuentas de citas atendidas están cerradas (63 abiertas).
- Las consultas médicas revisadas casi siempre tienen historia.

### 2.3 Puntos débiles

- **La inasistencia está escondida.** Solo 1 cita figura como incumplida, pero 4.314 se cancelaron con motivo «No asistió». Con las 3.893 pendientes de fecha pasada, la inasistencia podría llegar al 12 %, aunque parte de esas pendientes puede ser solo falta de registro.
- **«Otro» es el motivo de más de la mitad de las cancelaciones** (8.095).
- **«Confirmada» no siempre es «pendiente de atender».** Casi todas las tomografías y resonancias se quedan en CC. Contar solo las atendidas deja por fuera esos estudios.
- **La fecha deseada no se registra de verdad:** es igual a la fecha de solicitud en 66.675 de 66.741 citas. Los indicadores de oportunidad solo miden desde la solicitud.
- **Esperas largas desde la solicitud:** primera vez de cardiología, 56 días en promedio; cirugía vascular, 67. En controles la espera puede ser la programada por el médico.
- **Muchos aplazamientos:** 28.289 eventos en 19.344 citas.
- **Posibles citas repetidas:** 1.341 del mismo paciente, asunto y día. Algunas pueden ser válidas, como varias imágenes.
- **Agenda:** la mitad de los 65.693 espacios tiene cita y el 9 % está bloqueado.
- `log_citas.fecha_evento` es texto, no fecha: no sirve para ordenar ni filtrar sin convertirla.

## 3. Admisiones

### 3.1 Reglas

- `spAdmitir` exige paciente, sede, contrato, médico, unidad funcional, causa externa, vía, fecha y usuario válidos.
- Para **cerrar** la cuenta exige contrato activo, fecha y diagnóstico de egreso, y saldo en cero; según configuración, también autorización.
- En esta copia se permiten varios ingresos abiertos por paciente y citas con ingreso abierto.
- La cama se ocupa al crear la historia hospitalaria (`spCama`) y genera la estancia. El traslado valida que ambas camas cobren estancia o que ninguna lo haga.
- El **corte de pacientes** de evento a PGP crea otro ingreso, otra cuenta y otra historia, sin copiar textos ni cargos. Está instalado solo en la base de prueba: un paciente puede tener dos cuentas para una misma estancia.

### 3.2 Medido

| Comprobación | Resultado |
|---|---|
| Ingresos | 49.063, cada uno con un solo estudio |
| Cuentas ambulatorias cerradas | 47.131 |
| Hospitalizaciones cerradas | 947; estancia promedio de 6 días |
| Cuentas anuladas | 3.238 |
| Pacientes repetidos con igual tipo y número de documento | 0 |
| Números de documento registrados con más de un tipo | 643 |
| Urgencias o triage en 2026 | Sin registros |

### 3.3 Puntos débiles

- **Ingresos abiertos olvidados:** 696 abiertos, de ellos 481 anteriores a 2026 y ninguno de esos con cama asignada.
- **Vía de ingreso en 0** en 893 de 947 hospitalizaciones. Hay que comparar ese valor con el catálogo y con lo que se envía en RIPS.
- **Diagnóstico de egreso igual al de ingreso** en 99 % de lo ambulatorio y 47 % de lo hospitalario. En hospitalización vale la pena una revisión por muestra.
- **Posible paciente duplicado** cuando cambia el tipo de documento, por ejemplo de tarjeta de identidad a cédula.
- `sis_cama` tiene marcadores en `paciente` aun en camas libres: para saber si está ocupada hay que comprobar `estudio_paciente`.

## 4. Historia clínica

### 4.1 Estructura

| Tabla | Contenido |
|---|---|
| `hcingres` | Encabezado: estudio, tipo, médico, fechas y estado |
| `detalleshc_AAAA` | Respuestas del formulario, una fila por campo; una tabla por año |
| `hctiphis`, `titulosh` | Tipos de historia y definición de campos |
| `nueva_evolucion`, `notas_enfermeria` | Evoluciones y notas |
| `ordenes`, `ordenes_detalle` | Procedimientos, paraclínicos e interconsultas |
| `orden_med`, `dosis_orden_med` | Medicamentos y su administración |
| `zs_epicrisis` | Epicrisis |

Las historias son formularios configurables. Una respuesta solo se entiende junto con la definición del campo.

### 4.2 Reglas

- Se crea por estudio, con ingreso y cuenta abiertos. No permite dos historias abiertas del mismo tipo para un paciente.
- Al **cerrar**, guarda el documento y la edad del paciente, deja traza y puede generar cargos o cerrar ingreso y cuenta.
- **Reabrir** deja traza. **Anular** exige motivo; si ya está diligenciada, solo puede hacerlo el médico que la registró, y una historia cerrada no se anula.

### 4.3 Medido

| Comprobación | Resultado |
|---|---|
| Historias creadas | 20.319 |
| Todavía abiertas | 883; 872 de ellas con ingreso cerrado |
| Ambulatorias cerradas después de 7 días | 602 |
| Historias cerradas sin contenido (febrero–octubre) | 1 |
| Con cambios de contenido después del cierre (febrero–octubre) | 3 |
| Reaperturas en 2026 | 98 |
| Hospitalizaciones sin epicrisis (enero–septiembre) | 5 de 835 |
| Hospitalizaciones sin evolución médica | 10 de 835 |
| Evoluciones registradas al día siguiente o después | 1.564 de 24.751 (6 %) |

El registro clínico es bastante completo y casi no cambia después del cierre.

### 4.4 Puntos débiles

- **Facturadas con historia abierta:** de las 872 historias abiertas con ingreso cerrado, 836 ya tienen factura. Las más frecuentes son de consulta externa.
- **Se pierde la versión anterior mientras está abierta.** Al guardar, la pantalla borra las respuestas y las inserta de nuevo. No se encontró una tabla que conserve la versión previa.
- **Error al cambiar de año.** El guardado borra e inserta en la tabla del año *actual*. Si una historia empezada en 2025 se guarda en 2026, quedan las dos versiones: se encontraron **19 historias con 2.359 campos repetidos**. En enero de 2027 puede repetirse con las que sigan abiertas.
- **Sin registro de consultas:** no se identificó una tabla que diga quién *vio* una historia.
- **Eliminar evoluciones está habilitado** por configuración. Hay 139 anuladas con traza; falta comprobar si también se pueden borrar.
- Las consultas se arman uniendo texto en PHP. Conviene una revisión de seguridad de esas pantallas.

### 4.5 Envío al Ministerio (IHCE/RDA)

- Hay generación de resumen para consulta, hospitalización y urgencias, con cola nocturna, tres intentos y registro.
- En esta copia **casi no se ha usado**: 27 envíos en cola desde mayo, 20 fallidos.
- Errores frecuentes: falta zona de residencia, falta grupo étnico, falta grupo de servicio y fallas de acceso. Los primeros son **datos de admisión incompletos**, no fallas del envío.
- Hay que comprobar el estado real en producción y el plazo que aplica a la clínica.

## 5. Qué significa para SIGAV

**No copiar la historia clínica.** SIGAV no la necesita para inventario ni contabilidad, y copiarla multiplica el riesgo sobre datos reservados. Basta con identificadores y totales.

| Módulo de SIGAV | Qué usar | Para qué |
|---|---|---|
| Inventario | Estudio, ingreso, unidad funcional y contrato | Atribuir el consumo a la atención |
| Contabilidad | Estudio, factura y centro de costo | Seguir de la atención al asiento |
| Talento Humano | Médico y agenda | Avisar si hay citas durante vacaciones, permisos o un contrato vencido |
| Calidad | Totales por mes y servicio | Inasistencia, oportunidad, historias abiertas y epicrisis faltantes |
| Activo Fijo | Agenda de imágenes por servicio | Programar mantenimientos con menos impacto |

Reglas de diseño:

1. Usar el **estudio** como llave externa y guardar también el ingreso.
2. Leer mediante vistas o un servicio con las columnas mínimas, sin nombre, documento ni diagnóstico.
3. No crear, confirmar ni cancelar citas desde SIGAV: esas acciones generan cuentas y cargos.
4. Tener en cuenta que una estancia puede tener más de una cuenta.
5. Para medir atención, sumar A y CC según el servicio.

**Primer paso sugerido:** un tablero de Calidad con totales. Es de solo lectura, no usa datos personales y sirve para probar la conexión.

## 6. Preguntas para el equipo

1. ¿Por qué la inasistencia se registra como cancelación? ¿Se puede usar «Incumplida»?
2. ¿Quién cierra las historias abiertas y es correcto facturarlas antes?
3. ¿Quién revisa los ingresos abiertos de años anteriores?
4. ¿Qué significa la vía de ingreso 0 y cómo sale en RIPS?
5. ¿Está activo el envío RDA en producción y con qué resultado?
6. ¿Se pueden cerrar las historias pendientes antes del 1 de enero para evitar la duplicación por cambio de año?
7. ¿Qué indicadores de Calidad se calculan hoy a mano?

## 7. Límites

- La copia es una base de prueba. Diciembre está incompleto y no se usó en las cifras; los saldos de ingresos abiertos sí corresponden al estado de la copia.
- No se probó ninguna pantalla: el error de cambio de año se dedujo del código y se confirmó con los datos repetidos.
- No se evaluó la calidad clínica ni el cumplimiento normativo.
- No se revisaron a fondo cirugía, enfermería, laboratorio ni imágenes.
