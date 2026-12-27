# Integración de inventario: detalle de las fases 0 y 1

Fecha: 25-12-2026. Estado: **diseño, sin implementar**. Desarrolla la [propuesta de integración](SismaSalud-Propuesta-Integracion-Inventario.md).
Lo marcado como «medido» se comprobó en las copias locales. Producción no se consultó. Los nombres de tablas, permisos y pantallas nuevas son propuestas.

## 1. Resultado esperado

- **Fase 0:** se puede leer Sisma con seguridad y se conocen las diferencias entre producción y la copia local.
- **Fase 1:** SIGAV tiene una copia diaria, completa y comprobable del inventario de Sisma, con historial de cambios.

En ninguna de las dos se escribe en Sisma ni se modifican `IvDocumento`, `IvMovimiento` o `IvSaldo`.

---

# Fase 0. Preparación

## 2. Tareas

| N.º | Tarea | Responsable sugerido | Evidencia |
|---|---|---|---|
| 0.1 | Guardar SIGAV Inventario en un commit | Desarrollo | Commit |
| 0.2 | Aprobar las decisiones de la propuesta | Dirección, farmacia, contabilidad | Acta |
| 0.3 | Crear la cuenta de solo lectura | Administrador de la base | Prueba de permisos |
| 0.4 | Comparar producción con la copia local | Desarrollo y administrador de la base | Informe de diferencias |
| 0.5 | Actualizar equivalencias | Desarrollo y farmacia | Cero movimientos sin equivalencia |
| 0.6 | Relacionar usuarios | Sistemas | Lista aprobada |
| 0.7 | Abrir permisos por rol | Desarrollo | Prueba por rol |
| 0.8 | Definir responsables de las diferencias | Farmacia y contabilidad | Nombres y suplentes |

## 3. Cuenta de lectura (0.3)

- Cuenta exclusiva para esta integración. **No usar `sa`** ni la cuenta actual de SIGAV.
- `SELECT` únicamente sobre las tablas de la sección 8. Sin permiso para ejecutar, insertar, actualizar ni borrar.
- En `SismaSalud.Documento`, solo estas columnas: `id`, `usuario`, `tipo_transaccion`, `cons_zeus_inven`, `documentoReferencia` y `FechaRegistro`. No conceder acceso a `observacion`.
- No conceder `xml_salud` en las tablas de inventario, porque puede traer datos de pacientes.
- Contraseña fuera del repositorio, protegida como ya se hace con el origen de Nómina (`OrigenNominaService`).

**Prueba:** un intento de `UPDATE` y otro de `EXEC` deben ser rechazados. Se hace en la copia local, nunca en producción.

## 4. Comparación con producción (0.4)

| Qué revisar | Valor en la copia local (medido) | Si es distinto |
|---|---|---|
| Lecturas sin bloqueo en `SismaInventario` (`READ_COMMITTED_SNAPSHOT` y `ALLOW_SNAPSHOT_ISOLATION`) | Activas las dos | No iniciar; rediseñar la lectura. No activarlas sin autorización |
| Lo mismo en `SismaSalud` | Apagadas | Mantener las lecturas por `id` |
| Columnas de las tablas de la sección 8 | Las descritas aquí | Ajustar el lector |
| Índice por `cons_zeus_inven` en `Documento` | Existe | Sin él, no buscar por esa columna |
| Triggers en `SismaInventario` | Ninguno | Estudiarlos |
| Versión de los procedimientos que mueven existencias | La estudiada | Repetir la prueba de signos |
| Artículos | 2.673; la carga de SIGAV trajo 2.685 | Tomar producción como referencia |

## 5. Equivalencias (0.5)

SIGAV ya las guarda en `IvReferenciaMaestro` (origen, entidad, clave y registro). La clave es el `id` de Sisma, **no el código**: hay códigos repetidos.

| Entidad | Estado medido |
|---|---|
| Artículos con movimiento en 2026 | 924, todos con equivalencia |
| Bodegas con consumo registrado | 29, todas con equivalencia |
| Proveedores con entradas en 2026 | 43, todos con equivalencia |

Reglas:

1. **Artículo inactivo:** se acepta su movimiento y se conserva inactivo. Hay 35 casos.
2. **Artículo, bodega o proveedor nuevo:** el movimiento se guarda igual, con equivalencia pendiente. Nunca se descarta.
3. **Cambio de nombre o estado en Sisma:** se registra y se muestra. No pisa lo que alguien haya editado en SIGAV.

## 6. Usuarios y permisos (0.6 y 0.7)

**Responsable de cada movimiento**

| Movimiento | Dónde está | Cobertura medida |
|---|---|---|
| Salida originada en salud | `salida.numero_referencia_salud` = `Documento.id` | 29.118 de 29.118 |
| Traslado con usuario genérico | `Documento.cons_zeus_inven` = `traslado_bodegas.id`, tipo 10 | 31.286 de 31.286 |
| Movimiento hecho en inventario | `id_usuario` de la cabecera | Por relacionar con el nombre |
| Devolución de consumo | **Por confirmar**; en 2026 no trae referencia de salud | — |

Se guardan siempre los dos: el usuario que registró Sisma y el responsable encontrado. Si no aparece, queda «sin identificar»; no se supone.

**Permisos de SIGAV.** Hoy la restricción a `admin` está en dos sitios: `Security/AccesoModulosReservados.cs` y `usp_Iv_Acceso`. Hay que cambiar ambos o seguirá bloqueado.

| Permiso nuevo | Permite | Roles sugeridos |
|---|---|---|
| `inv.origen` | Consultar la copia, los cambios y las lecturas | Farmacia, almacén, contabilidad |
| `inv.origen.control` | Pausar, reanudar y pedir una relectura | Sistemas |

La reserva general de `inv` se conserva para lo demás: abrir la consulta no debe abrir la creación de documentos.

## 7. Criterios de salida de la fase 0

- [ ] Código respaldado y decisiones aprobadas.
- [ ] La cuenta lee y no puede escribir ni ejecutar.
- [ ] Diferencias con producción revisadas.
- [ ] Ningún movimiento de 2026 sin equivalencia.
- [ ] Origen del responsable de las devoluciones confirmado.
- [ ] Permisos probados con un usuario distinto de `admin`.

---

# Fase 1. Copia de Sisma en SIGAV

## 8. Qué se lee y cómo afecta la existencia

| Movimiento | Cabecera / detalle en `SismaInventario` | Efecto | Se considera anulado si |
|---|---|---|---|
| Entrada | `entrada` / `entrada_detalle` | + | `id_cabecera_anulado` tiene valor |
| Salida | `salida` / `salida_detalle` | − | `estado` = 1 |
| Traslado | `traslado_bodegas` / `detalle_traslado_bodegas` | − origen, + destino | `estado` = 1 |
| Devolución de consumo | `devolucion_salida` / `devolucion_salida_detalle` | + | `anulado` = 1 |
| Devolución a proveedor | `devolucion` / `devolucion_detalle` | − | `estado` = 1 |
| Ajuste | `ajustes` / `ajustes_detalle` | El signo de la cantidad | `id_cabecera_anulado` tiene valor |
| Préstamo, tipos 1 y 2 | `prestamos` / `prestamos_detalle` | Tipo 1: +; tipo 2: − | `anulado` = 1 |
| Devolución de préstamo, tipos 3 y 4 | `prestamos` / `prestamos_devolucion_detalle` | Tipo 3: +; tipo 4: − | `anulado` = 1 |
| Cambio de lote | `cabecera_movimientos_rectificacion` / `traslados_de_lotes` | − lote anterior, + lote nuevo | Sin señal conocida |
| Conteo | `conteo_fisico` / `conteo_fisico_detalle` | `diferencia_final` | Solo cuenta si la línea tiene `id_cabecera` |

También se leen `existencia` (saldos), `costo` (costo promedio), `calendario` (días abiertos) y los maestros de artículos, bodegas y proveedores.

### Prueba de estas reglas (medido)

Se reconstruyó el neto de 2026 por artículo, bodega, lote y vencimiento, y se comparó con `existencia`:

| Nivel | Iguales | Distintas |
|---|---:|---:|
| Artículo, bodega, lote y vencimiento | 12.913 | 4 |
| Artículo y bodega | 4.344 | 2 |

Los signos de préstamos, conteos y ajustes coincidieron en todos los casos. De las 4 diferencias, 2 involucran un cambio de lote. **No se investigó su causa**; serán los primeros casos de la conciliación.

## 9. Tablas nuevas en `SigavInventario`

Usan el prefijo `IvOrigen`, para mantener la nomenclatura neutral del módulo.

| Tabla | Guarda | Llave única |
|---|---|---|
| `IvOrigenControl` | Último `id` leído por movimiento, estado y pausa | Tipo |
| `IvOrigenLectura` | Cada ejecución: inicio, fin, cantidades y error | `Id` |
| `IvOrigenDocumento` | Cabecera: número, fecha, fecha de registro, usuario, responsable, anulado, huella | Origen + tipo + `id` |
| `IvOrigenLinea` | Artículo, bodega, lote, vencimiento, cantidad con signo y costo | Origen + tipo + `id` de línea + sentido |
| `IvOrigenCambio` | Valor anterior y nuevo de cada cambio detectado | `Id`; solo admite inserciones |
| `IvOrigenCosto` | Historial de costo por artículo | Origen + `id` |
| `IvOrigenExistencia` | Foto por fecha: artículo, bodega, lote, cantidad y costo | Fecha + artículo + bodega + lote + vencimiento |
| `IvOrigenIncidencia` | Equivalencias pendientes y datos que no se pudieron interpretar | Tipo + clave + motivo |

- «Sentido» separa las dos partes de un traslado o cambio de lote.
- Cada línea conserva el `id` de Sisma y, si existe, el registro equivalente de SIGAV.
- La huella resume los campos importantes. Si cambia, hubo una modificación.
- Nada se borra. Lo que desaparece en Sisma queda marcado «no encontrado en origen».

## 10. Cómo trabaja el lector

Un servicio en segundo plano dentro de SIGAV, con el mismo patrón de `ComunicacionesTalentoWorker`.

```mermaid
flowchart TD
  A[Cada 5 minutos] --> B{¿Pausado o ya hay otra lectura?}
  B -->|Sí| Z[Terminar]
  B -->|No| C[Leer cabeceras y líneas nuevas por id]
  C --> D[Buscar responsable y equivalencias]
  D --> E[Guardar en una transacción de SIGAV]
  E --> F[Comparar huellas y anotar cambios]
  F --> G[Avanzar el último id]
  G --> H[Cerrar el registro de lectura]
```

### Reglas

1. **Una sola lectura a la vez,** con un bloqueo propio. No usa `SIGAV.Inventario.Operacion`, para no detener a los usuarios del módulo.
2. **Misma fotografía:** cabeceras y líneas se leen con aislamiento `SNAPSHOT` en `SismaInventario`. Así no queda un documento a medias.
3. **Por `id`, en bloques de hasta 500.** Las líneas se piden por su propio `id`, no por el documento: 16 páginas leídas frente a 6.753 (medido), porque Sisma no tiene ese índice.
4. **Relectura de 30 minutos hacia atrás.** Una operación puede recibir su `id` antes y confirmarse después. Se han visto huecos en la numeración.
5. **En `SismaSalud`,** solo búsquedas por `id` o `cons_zeus_inven`, con espera máxima de 2 segundos. Si no responde, el responsable queda pendiente y se reintenta.
6. **Primero guardar y después avanzar,** en la misma transacción. Un corte repite el bloque sin duplicarlo.
7. **Tres errores seguidos** pausan el lector y avisan a Sistemas.

### Repasos

| Cuándo | Qué hace | Qué detecta |
|---|---|---|
| Cada 5 minutos | Lo nuevo y los últimos 30 minutos | Movimientos y cambios recientes |
| Cada noche | Relee completos los meses abiertos; compara totales y huella de los cerrados | Anulaciones y correcciones tardías |
| Cada noche | Toma la foto de existencias y compara con los movimientos | Faltantes |
| Fin de mes | Conserva la foto del cierre | Cambios posteriores al cierre |

Si un mes cerrado cambia, se relee completo, se anotan las diferencias y se genera una alerta. La huella del mes debe incluir lote y vencimiento, porque `Sp_Rectificar_lote` cambia esos datos sin cambiar las cantidades.

**Publicación en IIS:** el sitio debe permanecer siempre activo. Si se suspende por inactividad, el lector también se detiene; al volver se pone al día.

## 11. Carga inicial

1. Tomar el saldo al 31-12-2025: suma de `existencia` de todos los periodos anteriores a `202601`.
2. Cargar los movimientos de 2026 por bloques, fuera del horario de mayor uso (entre 8 a. m. y 12 m. está el pico).
3. Cargar el historial de `costo` de 2026 y el último valor anterior de cada artículo.
4. Comparar saldo inicial + movimientos con `existencia`.
5. Activar la lectura periódica solo si el resultado coincide con lo esperado.

Se ensaya primero con la copia local. Para 2026 son unas 72.700 cabeceras y 315.000 líneas, antes de separar los traslados en dos sentidos y sin contar préstamos, cambios de lote ni conteos.

## 12. Registro de cambios

| Dato | Ejemplo |
|---|---|
| Movimiento | Entrada, `id` de Sisma, número |
| Clase | Nuevo, modificado, anulado, no encontrado, equivalencia corregida |
| Campo, antes y después | `lote`: A123 → A132 |
| Responsable y su fuente | Usuario de salud, usuario de inventario o sin identificar |
| Momento del hecho y de la detección | Dos fechas distintas |
| Lectura que lo encontró | Enlace a `IvOrigenLectura` |

Las acciones de personas (pausar, releer o corregir una equivalencia) van a `IvAuditoria`, con motivo, antes y después. El permiso de base de datos de SIGAV no debe permitir modificar ni borrar `IvOrigenCambio`.

## 13. Pantallas

| Pantalla | Contenido |
|---|---|
| Existencias en Sisma | Saldo por bodega y lote, costo y hora de la última lectura |
| Kardex en Sisma | Movimientos con documento, responsable y anulaciones |
| Cambios detectados | Historial con filtros por fecha, movimiento y responsable |
| Estado de la lectura | Atraso, errores, pausa y relectura |

Todas dicen **«Información de Sisma, solo consulta»** e indican su atraso. No se mezclan con las existencias propias, el panel ni los indicadores actuales.

## 14. Pruebas

| Prueba | Resultado esperado |
|---|---|
| Leer dos veces el mismo bloque | Sin duplicados |
| Cortar el proceso a mitad de un bloque | Continúa sin perder ni repetir |
| Dos lectores al tiempo | Solo trabaja uno |
| Entrada anulada después de leída | Una anulación en la bitácora y saldo corregido |
| Operación con `id` menor confirmada tarde | La recupera la relectura |
| Artículo inactivo, sin equivalencia o vencido | Se guarda y, si corresponde, crea incidencia |
| Documento con varias bodegas | Cada línea conserva la suya |
| Préstamos tipos 1 a 4, conteo y cambio de lote | Signo correcto |
| Mes cerrado con un lote reescrito | Alerta y diferencia anotada |
| Sisma sin conexión | SIGAV sigue funcionando y muestra el atraso |
| Intento de escritura con la cuenta de lectura | Rechazado |

Las anulaciones y los cortes se simulan con datos de prueba en una copia separada, no en las bases de trabajo de Sisma.

## 15. Criterios de salida de la fase 1

Durante un mes completo, incluido su cierre:

- [ ] Ningún documento faltante ni duplicado frente a Sisma.
- [ ] Existencias iguales a las de Sisma, salvo diferencias identificadas una por una.
- [ ] Todas las anulaciones del mes aparecen en la bitácora.
- [ ] Atraso normal menor de 10 minutos en horario de operación.
- [ ] Ningún bloqueo ni error en Sisma atribuible al lector.
- [ ] Prueba de pausa y recuperación aprobada.
- [ ] Farmacia y contabilidad revisaron una muestra y la aceptaron.

## 16. Cómo volver atrás

1. Pausar el lector.
2. Ocultar las pantallas nuevas.
3. Deshabilitar la cuenta de lectura.

Sisma no requiere ningún cambio, porque no se le instaló nada. Las tablas `IvOrigen` pueden conservarse como evidencia.

## 17. Pendientes

- Causa de las 4 diferencias encontradas.
- Responsable real de las devoluciones de consumo.
- Señal de anulación de los cambios de lote, si existe.
- Configuración y volumen de producción.
- Si «Nueva Farmacia» se usa en producción y cómo registra sus movimientos.
