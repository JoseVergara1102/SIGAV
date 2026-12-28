# Mantenimientos: calendario y programación

Compartido por Sistemas, Mantenimiento y Biomédica. No requiere cambios en la base de datos.

## Calendario

- Vistas de mes, semana y lista. En el teléfono, el mes muestra solo los días con trabajo.
- Filtros por texto, responsable, tipo, estado, ubicación y equipo. Los planes y controles se ocultan si el filtro solo aplica a órdenes.
- Al pulsar una orden aparece su resumen. Una orden programada se reprograma ahí o arrastrándola a otro día; siempre pide motivo y usa el mismo procedimiento que el detalle.
- Una orden en curso solo se pospone desde su detalle, porque deja el equipo fuera de servicio.

## Programar varios equipos

- Solo preventivos, hasta 300 equipos por vez, repartidos por ubicación.
- Nunca usa domingos ni festivos; los sábados son opcionales. Las órdenes ya existentes ocupan cupo del día.
- Omite los equipos con un preventivo pendiente, por lo que repetir el envío no duplica.
- Con varios responsables alterna las órdenes. Quien coordina puede dejarlas «Por asignar».
- Puede crear el plan preventivo periódico de cada equipo.

La vista previa y el guardado usan el mismo cálculo: `ActivoFijoService.DistribuirMasivo`.

## Responsables de Sistemas

Pueden ser responsables los colaboradores activos con cuenta activa y rol Sistemas, Coordinador de Sistemas o Auxiliar de Sistemas (`TecnicosEspecialidad.Sistemas`). Nadie revisa su propia entrega: la de quien coordina la aprueba otra cuenta autorizada.

## Planes preventivos

`PlanPreventivo/{id}` permite editar, activar o desactivar, ver el historial y crear la orden en la fecha elegida. «Generar órdenes» conserva el horizonte de Parámetros generales.

## Pruebas

`ActivoFijoTests . --calendario`; con `--servir` deja datos de muestra para `Tests/ActivoFijo/CalendarioMantenimientosBrowserTests.cjs`. Las suites de Activo Fijo se ejecutan en serie: comparten la base y se bloquean entre sí.
