# SismaSalud: cirugía, enfermería, laboratorio e imágenes

Fecha del estudio: 25-12-2026. Solo lectura sobre el código de `ips` y la base local `SismaSalud`. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md).

Salvo que se indique otra cosa, las cifras son de enero a octubre de 2026. Solo se usan totales, sin datos de pacientes ni de profesionales.

## 1. Idea central

Estas áreas originan el consumo y el cargo, pero no los contabilizan. Para SIGAV importan tres hechos:

1. qué artículo se usó o se devolvió, y en qué servicio;
2. qué actividad se realizó;
3. qué cargo la respalda.

El resultado clínico, la nota y la descripción quirúrgica se quedan en SismaSalud.

```mermaid
flowchart LR
  P[Programación de cirugía] --> C[Canasta entregada]
  C --> U[Usado: transacción 22]
  C --> D[Devuelto: transacción 14]
  P --> H[Descripción quirúrgica]
  H --> F[Cargo en sis_deta]
  U --> F
  O[Orden médica] --> A[Dosis administrada o no administrada]
  A --> F
  O --> T[sis_deta_temp: laboratorio e imágenes]
  T --> F
  T --> R[Resultado]
```

## 2. Cirugía

### Tablas

| Tabla | Contenido |
|---|---|
| `quirofanos_asignados` | Programación. Estados: P pendiente, CC confirmada, A atendida, C cancelada |
| `quirofanos_procedimientos`, `quirofanos_canastas` | Procedimientos y canastas de cada programación |
| `hoja_cirugia`, `hoja_cirugia_deta` | Descripción quirúrgica, equipo, horas y procedimientos realizados |
| `Documento_CanastasProgramacion` | Relación entre programación y documentos de canasta |
| `cirugias` | **Es un tarifario** por manual y componente, no una lista de cirugías hechas |

### Ciclo de la canasta

Los documentos usan `Concepto = '16'`.

| Transacción | Papel en la canasta |
|---:|---|
| 4 | Solicitud |
| 10 | Traslado |
| 9 | Consumo ligado al traslado |
| 21 | Canasta a cargo del paciente |
| 22 | Artículo realmente usado (hoja de gasto) |
| 14 | Solicitud de devolución de lo no usado |

- Al cancelar una cirugía, `spSolDevCancelaCirugia` genera la solicitud de devolución. La rechaza si ya hay artículos administrados.
- **El consumo de inventario (9) nace con toda la canasta, antes de saber qué se usó.** El uso real es la transacción 22.

### Cifras

| Medida | Resultado |
|---|---:|
| Cirugías programadas | 513 |
| Atendidas / canceladas / confirmadas / pendientes | 489 / 17 / 3 / 4 |
| Atendidas con descripción quirúrgica en el estudio | 486 de 489 |
| Atendidas con canasta asignada | 455 de 489 |
| Descripciones vigentes | 503 |
| Descripciones con un cargo del mismo procedimiento | 480 de 503 |
| Descripciones sin hora inicial o final | 77 de 504 |
| Descripciones sin anestesiólogo / sin instrumentador | 166 / 119 de 504 |
| Descripciones con casa comercial | 0 |
| Duración media programada / registrada | 25 / 105 minutos |

**Canastas:** se entregaron 42.154,0 unidades; se usaron 25.755,7 (61 %) y se devolvieron 16.397,2 (39 %). Queda un saldo de 1,1 unidades en dos renglones. Las cantidades cuadran.

### Observaciones

- Las 23 descripciones sin cargo del mismo código **no son necesariamente cobros perdidos**: pueden estar en un paquete o con otro código. De ellas, 21 están en cuentas cerradas y conviene revisarlas.
- La falta de anestesiólogo puede ser válida según el tipo de anestesia.
- La duración programada no sirve para medir la ocupación: es una cuarta parte de la registrada.
- `LQ_Automatica` está en 0 en todas las descripciones: no hay rastro de liquidación automática.
- Solo «Quirófano 1» está activo. Hemodinamia y electrofisiología existen como salas inactivas; su actividad entra como cargos de las fuentes 58 (904 cargos, 397 estudios) y 52 (231 cargos, 121 estudios). **Contar solo la agenda del quirófano deja fuera esos servicios.**
- `casa_comercial` no se usa. No se encontró ahí la trazabilidad de implantes o consignación.

## 3. Enfermería

### Dosis

Cada dosis de `orden_med` es una fila de `dosis_orden_med`.

| Situación | Dosis | % |
|---|---:|---:|
| Aplicadas | 53.722 | 61,7 |
| No aplicadas, con observación y causa | 29.822 | 34,3 |
| De órdenes anuladas | 3.486 | 4,0 |
| **Total** | **87.030** | **100** |

Todas las dosis tienen un cierre explicable. Las causas más frecuentes son:

| Causa | Dosis |
|---|---:|
| Devolución de medicamentos e insumos | 9.383 |
| Paciente trasladado a otro servicio | 8.374 |
| Dosis incorrecta | 7.429 |
| Medicamento suspendido | 2.169 |
| Paciente dado de alta | 1.967 |

«Dosis incorrecta» es la cuarta parte de las no aplicadas. Hay que confirmar si significa error clínico o se usa para corregir la orden. **No debe leerse como evento adverso sin esa aclaración.**

### Oportunidad del registro

| Diferencia entre hora programada y registro | Dosis aplicadas |
|---|---:|
| Hasta 1 hora | 12.834 (24 %) |
| De 1 a 4 horas | 26.519 (49 %) |
| De 4 a 24 horas | 12.939 (24 %) |
| Más de 24 horas | 1.429 (3 %) |

`fecha_admin` es la hora en que se **registra**, no necesariamente la de aplicación. Mide el retraso del registro, que también es el retraso del cargo, porque se cobra al administrar.

### Campos de las dosis que no se deben usar

- `inventariado` está en 0 e `id_sisdeta` vacío en todas las aplicadas. El inventario ya salió en la entrega; estos campos no indican faltantes.
- `orden_anulada` está en 0 aunque la orden esté anulada. La anulación se consulta en `orden_med.anulada`.

### Notas, escalas y otros registros

- 55.101 notas en 1.107 estudios; 41.000 son solo de signos vitales. En 1.593 el registro es de un día posterior a la fecha de la nota.
- Ninguna nota aparece cerrada ni inactiva, y los parámetros permiten editarlas y eliminarlas. Conviene confirmar qué traza queda.
- De 947 hospitalizaciones cerradas, 886 tienen escala de Braden y 884 riesgo de caída. En el primer día la tienen 673 y 671.
- Hay 8.873 registros de oxígeno. Interesan a Inventario si el gas se controla por consumo.

## 4. Laboratorio

- Las órdenes pasan a `sis_deta_temp` (fuente 7). `estado_res`: 0 pendiente, 1 con resultado, 2 eliminado.
- La interfaz Baxlab está activa; Annarlab está apagada y su vista está vacía.

| Medida | Resultado |
|---|---:|
| Exámenes | 61.890 |
| Con resultado | 54.267 (88 %) |
| Eliminados | 7.076 (11 %) |
| Pendientes | 547 (1 %) |
| Tiempo medio hasta el resultado | 0,36 días |
| Con resultado y cargo del mismo código en el estudio | 54.174 de 54.267 |
| Eliminados con cargo del mismo código en el estudio | 3.500 |

- El cobro es muy consistente: solo 93 exámenes con resultado no tienen un cargo del mismo código.
- Los 3.500 eliminados con cargo son una pista, no un hallazgo: el cargo puede ser de otra toma del mismo examen.
- El consumo de reactivos no está ligado a cada examen. En la fase de farmacia se vio como documento contable aparte (53, «Insumos laboratorio»), así que **hoy no se obtiene costo por prueba**.

## 5. Imágenes y ayudas diagnósticas

| Servicio (fuente) | Órdenes | Con resultado en Sisma |
|---|---:|---:|
| Ecocardiogramas (8) | 10.496 | 8.661 |
| Radiografías (21) | 6.766 | 1 |
| Tomografías (22) | 5.911 | 3 |
| Resonancias (32) | 5.022 | 0 |
| Holter (45) | 3.277 | 2.126 |
| Ecografías (47) | 2.652 | 2.353 |
| Monitoreo de presión (51) | 2.495 | 1.774 |

### Hallazgo principal: el resultado de radiología no vuelve

- SismaSalud **sí envía** a GoTelemedicina: 28.796 servicios, de los que 491 (1,7 %) nunca tuvieron un envío aceptado y 2.032 tuvieron más de uno aceptado.
- La última respuesta registrada es del **9 de abril de 2024**. Desde entonces, radiografías, tomografías y resonancias quedan pendientes casi en su totalidad: 17.688 en 2026, de las que 16.925 tienen cargo.
- Supuesto por confirmar: los informes se consultan directamente en la plataforma externa. **No significa que los estudios carezcan de lectura.**
- El receptor `Sp_ReceiveGotTelemedicina` guarda siempre en `detalleshc_2024`, aunque cambie el año. Si se reactiva, hay que corregirlo antes.
- El envío ocurre dentro de SQL Server mediante CLR. Si CLR se desactiva, falla la confirmación de la cita; ya ocurrió y está documentado.
- ImexHS está desactivado.

**Consecuencia:** para radiología, `estado_res = 1` no sirve como prueba de servicio prestado. Sirven la cita atendida y el cargo.

### Identificadores que chocan

En 32 órdenes, el `id` de `sis_deta_temp` coincide con un cargo de otro estudio. El equipo ya corrigió en producción un fallo de este tipo y agregó `IdCargoParaclinico`, que en esta copia está vacío en las órdenes de enero a octubre. La integración debe validar siempre `id` **y** estudio.

### Contraste y notas

- En la fase de farmacia, el 46 % de los consumos de tomografía no tenía cargo. Puede estar incluido en la tarifa.
- La nota de atención de imágenes es documental: no crea cargo ni consumo. En esta copia no hay ninguna.

## 6. Qué significa para SIGAV

| Módulo | Qué tomar | Regla |
|---|---|---|
| Inventario | Canastas | Usar entregado − devuelto, y comprobar contra lo usado (22) |
| Inventario | Dosis | Mover en la entrega y en la devolución, nunca otra vez al administrar |
| Inventario | Reactivos | Consumo por servicio; el costo por examen exigiría definir fórmulas |
| Contabilidad | Costo de cirugía | Costo neto de la canasta por estudio y centro de costo |
| Contabilidad | Hemodinamia y electrofisiología | Tomar las fuentes 58 y 52, no la agenda del quirófano |
| Activo Fijo | Equipos biomédicos | Ya admite especialidades; faltaría cargar los equipos y relacionarlos con el servicio |
| Calidad | Indicadores | Cancelación, registro tardío de dosis y escalas del primer día, solo con totales |

Reglas de diseño:

1. No copiar notas, resultados, imágenes ni descripciones quirúrgicas a SIGAV.
2. Usar el estudio como llave y conservar el documento de origen para no duplicar.
3. Tratar cada devolución como un movimiento propio, no como edición de la entrega.
4. No contabilizar al recibir la canasta completa como costo definitivo: el 39 % vuelve.

## 7. Preguntas para el equipo

1. ¿Dónde se consultan hoy los informes de radiografía, tomografía y resonancia? ¿Se quiere recuperar el retorno a SismaSalud?
2. ¿Qué significa en la práctica la causa «Dosis incorrecta»?
3. ¿Cómo se controlan los implantes y el material en consignación?
4. ¿Los insumos de hemodinamia siguen el circuito de canastas o se cargan directamente?
5. ¿Se quiere costo por examen de laboratorio o basta el costo por servicio?
6. ¿Por qué se elimina el 11 % de los exámenes de laboratorio?
7. ¿El contraste está incluido en la tarifa de tomografía?

## 8. Límites

- Base local de prueba; producción puede diferir, sobre todo en la interfaz de imágenes y en `IdCargoParaclinico`.
- Los cruces de cargos son por estudio y código: no reconocen paquetes ni códigos equivalentes.
- No se leyeron resultados, notas ni mensajes XML, porque contienen datos de pacientes.
- No se ejecutó ningún procedimiento, envío ni interfaz.
