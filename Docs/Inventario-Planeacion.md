# Planeación de abastecimiento, préstamos y rectificación de lotes

Funciones tomadas del sistema de inventario de referencia y adaptadas a SIGAV (26/12/2026). La aplicación sigue sin conectarse al origen.

## Planeación (Inventario → Abastecimiento → Planeación)

Lee la carga local de existencias (`IvCopia*`); no crea órdenes ni altera saldos. Permiso: `inv.proyeccion`. Procedimiento: `usp_Iv_Proyeccion`.

| Análisis | Qué responde |
|---|---|
| Qué pedir y cuánto | Consumo promedio, cobertura, tiempo de entrega, reserva, punto de pedido, sugerido y clase ABC, por artículo o por bodega |
| Riesgo de vencimiento | Lotes por rango y cantidad que no alcanzaría a consumirse antes de vencer |
| Existencias detenidas | Artículos sin entradas ni salidas en su bodega durante los días indicados |
| Valor del inventario | Existencia, vencidos y consumo valorados, por grupo, bodega o artículo |

### Fórmulas

- **Consumo** = salidas de consumo + ventas − devoluciones (tipos 2, 23 y 4). Por bodega puede sumar los traslados enviados.
- **Consumo diario** = consumo ÷ días del rango. Un artículo nuevo usa los días desde su primer movimiento, mínimo 30.
- **Entrega** = días entre orden y recepción: historial de la bodega, del artículo o general. Se excluyen valores negativos o mayores a 180 días (hay uno de 775).
- **Reserva** = 1,65 × √(entrega × varianza del consumo diario + consumo diario² × varianza de la entrega).
- **Punto de pedido** = consumo diario × entrega + reserva.
- **Sugerido** (al alcanzar el punto de pedido) = consumo diario × (entrega + días por cubrir) + reserva − existencia no vencida.
- **Demanda esporádica** = menos de dos días con consumo por mes. Su valor se informa aparte: el promedio no es confiable.
- **Riesgo de vencimiento**: la institución consume primero el lote que vence antes, sin importar la bodega.

El sugerido **no descuenta compras en camino**: la carga no trae órdenes pendientes.

### Diferencias deliberadas con el sistema de referencia

| En el origen | En SIGAV |
|---|---|
| Divide el sugerido por (meses + 1) | Usa los días reales del rango |
| Cruza devoluciones solo por artículo, sin bodega | Las resta en la bodega que las recibió |
| Reserva = máximo × máximo − promedio × promedio; una entrega de 775 días la distorsiona | Reserva estadística y entregas atípicas excluidas |
| Semáforo según mínimos y máximos, con solo 10 configurados | Estado calculado con el consumo; los mínimos y máximos propios siguen en Reposición |

## Costos y tiempos de entrega

Complementan la carga de existencias vigente (`IvCargaReferencia`, `IvCopiaCosto`, `IvCopiaEntrega`). La importación exige el mismo corte, los recuentos completos y que existencia × costo sea igual al valor calculado en el origen. Al publicar una nueva carga de existencias hay que importar de nuevo este paquete; mientras tanto los valores aparecen «Sin costo».

```powershell
# El corte debe ser el de la carga vigente.
.\Database\Exportar-Referencias-Origen.ps1 -ServidorOrigen <servidor> -BaseOrigen <base> -Archivo artifacts\carga-existencias\referencias-abastecimiento.json -Corte 2026-12-26
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet artifacts/existencias-carga/SigavCCV.dll --preparar-inventario
dotnet artifacts/existencias-carga/SigavCCV.dll --cargar-referencias-inventario --archivo artifacts/carga-existencias/referencias-abastecimiento.json            # simular
dotnet artifacts/existencias-carga/SigavCCV.dll --cargar-referencias-inventario --archivo artifacts/carga-existencias/referencias-abastecimiento.json --aplicar
```

La valoración usa el costo promedio por artículo del origen y es **solo de referencia**. Los movimientos propios de SIGAV conservan su costo por bodega, lote y vencimiento. El método definitivo sigue pendiente de decisión.

## Documentos nuevos (Inventario → Movimientos)

| Documento | Efecto | Reglas |
|---|---|---|
| Préstamo entregado / su retorno | Resta / suma | Exige tercero. El retorno recupera el costo prestado |
| Préstamo recibido / su devolución | Suma / resta | Exige tercero y costo unitario |
| Rectificación de lote | Cambia lote o vencimiento | Conserva cantidad y valor; solo artículos con control de lote |

- Los terceros se registran como proveedores.
- Un préstamo puede devolverse con otro lote del mismo artículo y por partes, nunca por encima de lo prestado.
- **Préstamos pendientes** muestra lo que falta por recuperar y por devolver.
- Un lote vencido no se rehabilita ni se corrige hacia una fecha vencida: requiere ajuste de salida con soporte.
- Los préstamos no cuentan como compra ni como consumo en los indicadores.

## No incorporado

- **Traslado entre artículos y ventas (caja, facturación POS):** sin movimientos en los datos cargados.
- **Cotizaciones y solicitud de compra previa, toma física desde Excel, etiquetas, firmas autorizadas, factura posterior de remisiones:** útiles, requieren definir el proceso institucional.
- **Restricción de usuarios y artículos por bodega:** hoy Inventario solo admite a la cuenta administradora; corresponde al abrir el módulo a otros usuarios.

## Pruebas

```powershell
dotnet artifacts/inventario-pruebas/InventarioTests.dll .          # incluye préstamos y rectificación
dotnet artifacts/proyeccion-pruebas/ProyeccionTests.dll .          # recálculo independiente
dotnet artifacts/proyeccion-pruebas/ProyeccionTests.dll . --visual # y, en otra terminal: node Tests/Proyeccion/Interfaz.cjs
```

`ProyeccionTests` y `ExistenciasCargaTests` usan las mismas tablas de carga: no deben ejecutarse a la vez.
