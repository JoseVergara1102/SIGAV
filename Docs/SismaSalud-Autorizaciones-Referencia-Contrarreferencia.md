# SismaSalud: autorizaciones, referencia y contrarreferencia

Fecha del estudio: 25-12-2026. Solo lectura sobre el código activo de `ips`, las bases locales y el código de SIGAV. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md) y amplía la sección 4 de [SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md](SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md), donde está el análisis de la autorización en el RIPS.

Sin importes ni datos de pacientes.

## 1. Idea central

- La autorización existe en Sisma como un **número en la cuenta**. No hay trámite: no se sabe cuándo se pidió, quién la dio, qué cubre ni cuándo vence.
- En las **citas** el número nunca queda guardado: el campo contiene la palabra «null».
- La **referencia** se registra poco y la **contrarreferencia** no se registra.
- Las pantallas de la norma nueva (Resolución 2335) existen, pero **no tienen ningún registro** en esta copia.

```mermaid
flowchart LR
  O[Orden o cita] -.sin número.-> C[Confirmación o admisión]
  C --> M[Autorización en la cuenta]
  A3[Solicitud: Anexo 3] -.sin enlace.-> M
  M --> D[Cargo]
  D --> R[RIPS y factura]
  R --> G[Glosa por autorización]
  H[Hospitalización] --> A9[Referencia: Anexo 9]
  A9 -.sin respuesta registrada.-> X[Otra institución]
  X -.sin uso.-> A10[Contrarreferencia: Anexo 10]
```

## 2. Autorizaciones

### Dónde queda el número

| Momento | Campo | Estado |
|---|---|---|
| Orden médica | `ordenes.autorizacion` | Vacío en las 54.499 órdenes de enero a octubre de 2026 |
| Cita | `citas.autorizacion` | Nunca hay un número: vacío o el texto «null» desde 2019 |
| Programación de cirugía | `quirofanos_procedimientos.autorizacion` | Vacío en los 11.665 registros |
| Cuenta | `sis_maes.nro_autoriza` | **Aquí está el dato** |
| Cargo | `sis_deta.autorizacion` | Vacío en el 88 % de los cargos de septiembre y octubre |

El «null» de las citas **no pasó** a las cuentas ni al RIPS: la pantalla de confirmación lo descarta y pide el número de nuevo. El efecto práctico es que, al asignar la cita, nadie puede saber si ya está autorizada.

### Cuentas sin autorización (enero a octubre de 2026)

| Unidad | Cuentas | Sin autorización |
|---|---:|---:|
| Apoyo terapéutico | 6.410 | 4.651 (73 %) |
| Cuidados intermedios | 16 | 8 |
| Cuidados intensivos | 37 | 8 (22 %) |
| Cirugía | 252 | 52 (21 %) |
| Hospitalización | 885 | 90 (10 %) |
| Apoyo diagnóstico | 26.037 | 1.590 (6 %) |
| Consulta externa | 14.521 | 493 (3 %) |

Apoyo terapéutico concentra dos de cada tres casos. Puede ser normal si el contrato no la exige; hay que confirmarlo.

### Controles

| Control | Cómo está |
|---|---|
| Autorización obligatoria en citas | Desactivada (`AutorizacionObligatoriaCitas = N`) |
| Número repetido con la misma entidad | Activo al confirmar la cita. Solo 11 números están repetidos en 2026 (22 cuentas) |
| Servicios que requieren autorización | Solo 9 de 22.064 están marcados |
| Contratos con autorización externa | Ninguno de los 83 |
| Cantidad, vigencia y saldo | No existen |

El sistema no puede avisar que falta una autorización, porque casi nada está configurado como obligatorio.

El módulo formal (`SolicitudAutorizacion`, `AutorizacionesEPS`, bitácora y estados) está pensado para una aseguradora y está vacío. Sus seis estados (pendiente, aprobada, negada, devuelta, aprobada por EPS y anulada) sirven como referencia de diseño.

### Solicitudes formales: Anexo 3

- 45 solicitudes en 2026: 38 de hospitalización y 7 de cuidados intensivos.
- De 885 cuentas de hospitalización, solo 32 tienen solicitud. El resto se tramita por otro medio o no la requiere.
- 10 de las 45 siguen sin número de autorización en la cuenta.
- La solicitud guarda servicio, prioridad y justificación, pero **no la respuesta** de la entidad ni la hora en que llegó. No se puede demostrar un incumplimiento de plazo.

### Glosas por autorización (radicadas en 2026)

| Causa | Facturas | Parte del valor glosado | Aceptado por la clínica |
|---|---:|---:|---:|
| Tarifas | 1.657 | 90,4 % | 5 % |
| **Autorización** | **134** | **1,2 %** | **27 %** |
| Cobertura | 109 | 5,8 % | 0,2 % |
| Pertinencia | 15 | 1,4 % | 2 % |
| Facturación | 53 | 0,9 % | 6 % |
| Soportes | 18 | 0,2 % | 4 % |

Pesan poco en valor, pero son **las que más se pierden**: cuando la autorización falta, es difícil defenderse. De las 213 cuentas de esas facturas, 72 (34 %) no tienen número. Las otras 141 sí lo tienen, así que la glosa también llega por cantidad, servicio adicional o tecnología distinta.

## 3. Referencia (pacientes que se envían)

| Medida | Resultado |
|---|---|
| Registros en `Anexo9` | 228 en total |
| Con fecha en 2025 y 2026 | 33 y 15 |
| Sin fecha del documento | 90, todos creados entre 2022 y 2024 |
| Con estado «Pendiente» | Los 92 que tienen estado: nunca se cierran |
| Con motivo de rechazo o respuesta | No hay un paso en uso para registrarlo |

Los motivos disponibles son portafolio, falta de camas y administrativa. El estado, el motivo y la fecha de solicitud solo se guardaron entre julio de 2022 y noviembre de 2024. El procedimiento actual no los incluye al crear el registro. **Por eso los indicadores de referencia de 2025 y 2026 no pueden mostrar datos.**

### Egreso por remisión

- Desde 2025 hay 15 egresos con motivo 4 (remisión). Los 13 de hospitalización y cuidados tienen Anexo 9; los 2 de cirugía no.
- También hay unos 31 pacientes con Anexo 9 y otro motivo de egreso. Pueden ser traslados que no se concretaron o que se registraron mal.
- **Trampa del catálogo:** el código 2 significa «orden médica» en una lista y «remisión a otro nivel» en otras dos. Los datos indican que se usa como orden médica. Un reporte que tome la lista equivocada contaría unas 2.270 remisiones que no existieron.
- `EstudiosTraslado` no trata de pacientes: guarda **cargos movidos de una cuenta a otra**.

## 4. Pacientes recibidos y contrarreferencia

- `Anexo10` está vacía. No hay solicitudes recibidas, aceptadas ni rechazadas.
- La vía de ingreso «Remitido» aparece en **1 sola** admisión de 2026. En hospitalización, la vía casi siempre queda vacía.
- El tiempo de respuesta a referencias y los rechazos por portafolio o camas **no se pueden medir**.
- `Anexo10` se usa en los indicadores como si fuera la *solicitud recibida*, no la contrarreferencia. Conviene separar los dos conceptos.

Para una clínica que recibe pacientes, este es el vacío más importante: no se conoce la demanda rechazada ni su causa.

## 5. Norma aplicable

Lectura de apoyo, no concepto jurídico. Debe confirmarla el área jurídica.

- La **Resolución 2335 de 2023** regula estos trámites. Según la **Resolución 1886 de 2024**, se aplica por grupos desde el 1 de febrero (alta complejidad y pagadores), el 1 de abril (mediana) y el 1 de junio de 2025 (baja y otros).
- La misma norma deroga la **3047 de 2008** y sus modificatorias desde el **1 de abril de 2026**.
- El Anexo Técnico 1 reúne solicitud, respuesta, referencia, contrarreferencia e informe de urgencias.
- Plazos leídos para la atención posterior a urgencias: el prestador solicita en 4 horas y la entidad responde en 2. Si no responde, se factura con la evidencia del envío.

**En Sisma:** el menú «Resolución 2335» existe con seis formularios, y sus seis tablas están vacías. Los formatos anteriores se siguieron usando después del 1 de abril de 2026: 36 solicitudes (Anexo 3) y 12 referencias (Anexo 9). No se sabe si los trámites se hacen en los portales de las entidades.

Fuentes: [Resolución 2335 de 2023](https://normograma.supersalud.gov.co/compilacion/docs/resolucion_minsaludps_2335_2023.htm) y [Resolución 1886 de 2024](https://normograma.supersalud.gov.co/compilacion/docs/resolucion_minsaludps_1886_2024.htm). No se comprobó si hubo cambios posteriores.

## 6. Qué significa para SIGAV

SIGAV no tiene hoy un módulo de autorizaciones ni de referencia. No es necesario para integrar Inventario y Contabilidad, pero afecta la glosa y el recaudo.

1. **Primera etapa, solo lectura:** una lista diaria de cuentas sin autorización, según el contrato, antes de facturar. Es lo de mayor beneficio con menor esfuerzo.
2. **No tomar el número de citas, órdenes ni cirugías.** Usar la cuenta y el cargo.
3. **Tratar «null», vacío y NULL como «sin dato».**
4. **Si se construye un trámite propio**, guardar solicitud, envío, respuesta, número, servicio, cantidad autorizada, cantidad usada, vigencia, soporte y responsable, cada paso con fecha y hora.
5. **Regla por contrato y servicio** que indique cuándo se exige la autorización.
6. **Referencia:** separar *enviada* y *recibida*, con estado, motivo de rechazo y horas de solicitud, respuesta y traslado.
7. **Dispositivos y medicamentos de alto costo:** enlazar la autorización con el artículo usado, para detectar consumos sin respaldo antes de facturar. Es el punto de contacto con Inventario.
8. **Datos clínicos en Sisma:** SIGAV guarda solo el número de cuenta, el estado y las fechas.

## 7. Preguntas para el equipo

1. ¿Dónde se tramitan hoy las autorizaciones: portales, correo o teléfono?
2. ¿Qué contratos y servicios la exigen? ¿Apoyo terapéutico está exento?
3. ¿Ya se usa la Resolución 2335 por otro medio?
4. ¿Dónde se registran los pacientes que piden recibir y los que se rechazan?
5. ¿Quién revisa las cuentas sin autorización antes de facturar?
6. ¿Por qué se acepta más de la cuarta parte de lo glosado por autorización?
7. ¿El código 2 de egreso se usa siempre como «orden médica»?

## 8. Límites

- «Aceptado por la clínica» usa el valor aceptado registrado hasta la fecha de la copia; las glosas sin responder bajan ese porcentaje.
- No se determinó qué cuentas requerían autorización: depende de cada contrato.
- No se leyó la información clínica de los anexos ni se probaron las pantallas.
- De la Resolución 2335 no se pudo leer el detalle de los campos ni confirmar los plazos de la referencia.
- No se cambió nada en Sisma, en SIGAV ni en las bases.
