# SismaSalud: inventario, costos y cierres contables

Fecha del estudio: 25-12-2026. Solo lectura sobre las bases locales y el código de SIGAV. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md), [farmacia, consumos y traslados](SismaSalud-Farmacia-Consumos-Traslados.md), [compras](SismaSalud-Compras-Cartera-Tesoreria.md) y [contabilidad](SismaSalud-Contabilidad-Activos-Presupuesto.md).

Sin importes: solo cantidades de documentos y porcentajes. Salvo indicación, las cifras son de enero a octubre de 2026.

## 1. Idea central

El motor de inventario de Sisma es confiable: el costo se calcula siempre igual y contabilidad recibe lo mismo que registra inventario. Los tres puntos que condicionan la integración son otros:

1. **SIGAV y Sisma no valoran igual.** Sisma usa un costo promedio por artículo para toda la clínica. SIGAV Inventario usa un costo por bodega, lote y vencimiento.
2. **El cierre de Sisma es un calendario de días abiertos y cerrados**, sin fotografía de saldos ni registro de quién lo cambió.
3. **Cerca del 45 % del valor del inventario no ha tenido consumo en seis meses.**

## 2. Recorrido mensual

```mermaid
flowchart LR
  E[Entradas] --> C[Costo promedio]
  C --> S[Consumos y devoluciones]
  S --> A[Asiento: costo 61 / inventario 14]
  F[Conteos y ajustes] --> A
  A --> I[Cierre de inventario: calendario]
  I --> N[Notas y causaciones de fin de mes]
  N --> K[Cierre contable: calendario]
  K --> Y[Cierre anual y apertura]
```

## 3. Existencias

| Dato | Tabla (`SismaInventario`) |
|---|---|
| Saldo por mes, bodega, lote y vencimiento | `existencia` |
| Historial de costo por artículo | `costo` |
| Asiento con detalle de artículo | `cabecera_inventario`, `causacion_inventario` |
| Conteos | `conteo_fisico`, `conteo_fisico_detalle` |
| Ajustes | `ajustes`, `ajustes_detalle` |
| Días abiertos | `calendario` |

`existencia` guarda el **movimiento neto de cada mes**, no el saldo final. Para saber cuánto hay a una fecha se suman todos los meses anteriores.

### ¿Se puede reconstruir el saldo?

Se recalcularon las existencias desde los documentos y se compararon por artículo y bodega:

| Resultado | Combinaciones |
|---|---:|
| Iguales | 7.075 de 7.185 (98,5 %) |
| Distintas, con préstamos de por medio | 39 |
| Distintas, sin explicación | 71 |

El cálculo no incluyó préstamos, así que las 39 primeras son esperables. Las otras 71 se concentran en productos en consignación, farmacia y electrofisiología. **Hay que revisarlas antes de migrar saldos.**

### Riesgo: procedimientos de recálculo

`Sp_GenerarExistencias_Recalculo` borra y rehace `existencia` para un rango de meses. No se encontró que otro procedimiento lo llame. No debe usarse sin una copia y una prueba previa.

## 4. Costos

### Cómo se calculan

- **Fórmula:** (existencia × costo anterior + cantidad × costo de entrada) ÷ cantidad total. Las 3.240 entradas del año la cumplen.
- **Alcance:** un solo costo por artículo, para todas las bodegas.
- **Consumo:** toma el último promedio. En octubre lo hicieron las 16.121 líneas revisadas, sin costos en cero ni en uno.
- **Devolución de consumo:** entra al costo de la salida original y vuelve a promediar.
- **Ajuste:** usa el promedio vigente, por lo que cambia el valor total pero no el costo unitario. Lo cumplen las 1.067 líneas.
- **Traslado:** no cambia el costo ni genera asiento.

### Comprobaciones

| Control (año completo disponible) | Resultado |
|---|---|
| Registros de costo | 22.549 |
| Cadena rota (costo anterior distinto del previo) | 0 |
| Costos negativos | 0 |
| Artículos con existencia y sin costo | 0 de 750 |
| Registros con fecha anterior al día de captura | 47, todos del mismo mes |
| Cambios bruscos, de más del 50 % | 91 |

De esos 91 cambios, 71 son caídas a cero porque la anulación o devolución dejó el artículo sin existencias. No afectaron consumos. Quedan 16 subidas por entradas, 11 de ellas sin existencias previas; conviene revisarlas, porque después de esas subidas hubo salidas valoradas con el costo nuevo.

### Lo que no hace

- **No recalcula hacia atrás.** Una entrada con fecha anterior no corrige los consumos ya valorados.
- **No hay costeo por servicio, paciente ni procedimiento.** El módulo de distribución de costos existe, pero todas sus tablas están vacías, igual que `costo_salud`. El costo se queda en la bodega y su centro de costo.
- **El inventario explica cerca del 21 % del costo asistencial** (clase 6). El resto viene de nómina, honorarios, servicios y notas.

## 5. Inventario frente a contabilidad

| Comprobación | Resultado |
|---|---|
| Asientos de inventario con el mismo valor en contabilidad | Todos (36.271) |
| Asientos solo en contabilidad | 58, todos de reversión (tipo 94) |
| Notas manuales sobre cuentas de inventario | 0 |
| Diferencia total al cierre de cada mes | Entre −0,048 % y −0,059 % |

La diferencia total es pequeña y estable. Por cuenta, en cambio, se compensan diferencias mayores:

| Cuenta | Diciembre 2025 | Octubre 2026 |
|---|---:|---:|
| Medicamentos | −6,8 % | −5,5 % |
| Material médico quirúrgico | +0,4 % | +0,2 % |
| Insumos de laboratorio | +9,7 % | +17,4 % |

Porcentaje: valor en inventario frente al saldo contable. **La diferencia ya existía antes de 2026.** Lo más probable es una apertura mal repartida entre cuentas. No parece un cambio de grupo: solo 2 artículos usaron más de una cuenta. Contabilidad debe confirmarlo y reclasificar antes de migrar.

## 6. Conteos, vencidos y artículos sin movimiento

### Conteos físicos

- 22 conteos en 2026, con 102 líneas; 21 ya contabilizados.
- **Todos en una sola bodega: Farmacia.** Hay 22 bodegas con existencias.
- Las 102 líneas contabilizadas tienen diferencia: 55 sobrantes y 47 faltantes. Parecen conteos hechos para corregir un saldo, no revisiones generales.
- El único conteo amplio registrado es de 2024.

### Ajustes

El 98 % de las líneas son aumentos, casi siempre «aprovechamientos» de cirugía y consulta externa. Bajan el costo del periodo. Es la entrada con menos soporte: conviene exigir motivo, evidencia y aprobación.

### Artículos sin movimiento (corte 13-11-2026)

| Último consumo | Artículos | % del valor |
|---|---:|---:|
| Menos de 6 meses | 604 | 55,2 % |
| De 6 a 12 meses | 52 | 25,0 % |
| Más de 12 meses | 53 | 6,5 % |
| Nunca | 41 | 13,3 % |

- La mayor parte está en **electrofisiología** (30,5 % del valor) y consignación (8,4 %).
- Cinco de estos artículos sin consumo reciente concentran el 25,4 % del valor total del inventario.
- Buena parte entra como remisión, con una cuenta por pagar puente. Puede ser mercancía del proveedor. Hay que definir **si debe figurar como inventario propio**.
- Las bodegas de consignación no están marcadas como tales en el maestro.
- 16 lotes vencidos aún tienen existencia (1,3 % del valor) y 36 vencen en los tres meses siguientes.
- No hay cuenta de deterioro de inventarios con saldo.

## 7. Cierres

### Inventario

- `calendario` abre o cierra cada día para 15 módulos: entradas, consumos, traslados, devoluciones, ajustes y otros.
- Enero a octubre están cerrados en todos los módulos; noviembre estaba abierto.
- El cierre es disciplinado: de unas 28.000 salidas, solo 8 se registraron después de terminar su mes.
- No se encontró esta validación dentro de préstamos, conteos ni rectificación de lotes. Los dos primeros quedan protegidos solo si contabilidad también está cerrada.
- **La rectificación de lote reescribe los documentos anteriores**, incluso de meses cerrados: cambia lote y vencimiento en entradas, salidas y traslados. No altera cantidades ni costo, pero sí la historia.

### Contabilidad mensual

- El asiento se rechaza si el día está cerrado.
- El 2 % de los documentos (1.689 de 81.364) se creó después de terminar el mes, entre 13 y 24 días más tarde. Son sobre todo transferencias, causaciones, provisiones y egresos.
- En la copia, del 20 al 31 de octubre siguen abiertos en contabilidad, aunque inventario ya cerró. En esos días aún se pueden cargar notas que inventario no verá.

### Cierre anual

1. `Sp_CierreAnio` suma ingresos, gastos y costos del año y decide si hay utilidad o pérdida.
2. Borra la apertura del año siguiente (`AAAA00`).
3. La vuelve a calcular con cuentas 1, 2 y 3, y lleva el resultado al patrimonio.

El cierre de 2025 se hizo el 3-2-2026. El de 2024 se repitió el mismo día. `Sp_DocumentoCierreContable`, que genera un documento de cierre, no se ha usado.

### Puntos débiles

- El calendario **no guarda usuario, fecha ni motivo** de cada apertura.
- No se conserva una fotografía del inventario valorizado: reabrir y corregir cambia la historia sin dejar comparación.
- El cierre anual borra y rehace, sin guardar la versión anterior.
- Inventario y contabilidad se cierran por separado, sin una lista de comprobación común.

## 8. Comparación con SIGAV Inventario

| Tema | Sisma | SIGAV |
|---|---|---|
| Costo | Promedio por artículo, toda la clínica | Por bodega, artículo, lote y vencimiento |
| Salida | Último promedio | Valor del saldo de ese lote |
| Traslado | Sin efecto en el costo | Lleva el valor del lote de origen |
| Cierre | Calendario por día y módulo | Mes completo, con motivo, usuario y auditoría |
| Fotografía al cierre | No | Sí (`IvCierreSaldo`) |
| Borradores al cerrar | Sin control común | Impiden cerrar |
| Reapertura | Día por día | Exige reabrir primero los meses posteriores |
| Movimiento con fecha anterior | Permitido si el día está abierto | Rechazado si el lote ya tiene movimientos posteriores |
| Asiento contable | Automático | **No existe todavía** |

El cierre de SIGAV es mejor. La diferencia de costo es el problema: un mismo consumo tendría **dos valores distintos** según el sistema. Hoy 278 de los 750 artículos con existencia tienen más de un lote, y en ellos se notaría.

## 9. Qué significa para SIGAV

1. **Decidir el método de costo antes de integrar.** Recomendación: adoptar el promedio por artículo durante la convivencia, para poder conciliar. Si se prefiere el costo por lote, debe aprobarlo contabilidad y aplicarse desde una fecha de corte.
2. **Un solo sistema valora.** Mientras Sisma despache, SIGAV muestra su costo y no calcula otro para el mismo movimiento.
3. **Cierre en orden:** inventario, conciliación por cuenta, notas y contabilidad. SIGAV puede dirigirlo con una lista de comprobación.
4. **Guardar la fotografía mensual** de Sisma: artículo, bodega, lote, cantidad y costo. Es útil desde la primera fase, aunque SIGAV solo consulte.
5. **Conciliar por cuenta**, no solo el total, porque las diferencias se compensan.
6. **Depurar antes de migrar:** 71 combinaciones sin explicar, vencidos, artículos sin movimiento, consignación y reparto entre cuentas.
7. **Migrar con conteo físico general** en todas las bodegas y un corte de fin de mes.
8. **Conservar los lotes originales:** una corrección debe ser un movimiento nuevo, no un cambio de la historia.

Orden sugerido: consulta y fotografía mensual, conciliación por cuenta, definición del costo, depuración, conteo general y, por último, corte.

## 10. Preguntas para el equipo

1. ¿Contabilidad acepta el costo por lote o exige promedio por artículo?
2. ¿Los productos de electrofisiología son de la clínica o del proveedor? ¿Por qué llevan más de seis meses sin consumo?
3. ¿Por qué medicamentos está por debajo y laboratorio por encima de su cuenta?
4. ¿Se hacen conteos en las demás bodegas fuera del sistema?
5. ¿Quién autoriza los aprovechamientos y con qué soporte?
6. ¿Quién puede reabrir días y cómo queda registrado?
7. ¿Octubre sigue abierto en contabilidad a propósito?
8. ¿Se necesita costo por servicio o por paciente? Hoy no existe.
9. ¿Cómo se evalúa el deterioro de inventarios vencidos o sin movimiento?

## 11. Límites

- Copia local, con contabilidad e inventario hasta el 13-11-2026. Producción puede diferir.
- La reconstrucción de existencias no incluyó préstamos ni traslados entre artículos.
- «Sin consumo» se midió por salidas registradas, no por uso clínico.
- El reparto inicial entre cuentas es una hipótesis.
- No se ejecutó ningún procedimiento, recálculo ni cierre. No se modificó ninguna base.
