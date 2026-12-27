# Consulta local de existencias

La consulta de **Inventario → Existencias** lee únicamente `SigavInventario`. No abre conexiones al sistema de origen, no utiliza servidores vinculados, vistas externas ni sincronizaciones durante la consulta. La seguridad continúa en `SigavSeguridad` con los permisos existentes. Las pantallas, archivos exportados y nombres de las funciones usan términos institucionales.

## Datos y cálculo

La carga anterior incorporó maestros, pero no existencias: la consulta operativa de `IvSaldo` estaba vacía. La ampliación permite incorporar una copia completa desde un archivo local, con los maestros de unidades de negocio, artículos, fabricantes, grupos, bodegas y ubicaciones y los registros históricos de existencias.

**Existencia = saldo inicial + entradas − salidas.** Se calcula con los movimientos por fecha real (`IvCopiaMovimiento`), no solo con las entradas ni con el neto mensual. Agrupa por unidad, artículo, bodega, lote y vencimiento, y conserva los saldos positivos al corte. «Movimientos desde» separa el saldo inicial de las entradas y salidas del rango; por defecto es el primer día del mes del corte. Los artículos inactivos con existencias no se excluyen.

| Suman | Restan | Según su signo |
|---|---|---|
| Saldo inicial, entrada de compra, consignación, devolución de consumo, traslado recibido, préstamos recibidos y su retorno, rectificación de lote (entrada) | Salida de consumo, venta, devolución a proveedor, traslado enviado, préstamos entregados y su retorno, rectificación de lote (salida) | Ajuste, toma física, conteo físico, conciliación |

Los documentos anulados no cuentan. Desde cada existencia se abre el kardex de la posición, agrupado por día y tipo.

### Corrección del 26/12/2026

El origen guarda en `existencia` una sola fila por mes y posición, fechada con el primer movimiento del mes. La consulta anterior filtraba esa fila por fecha: a fin de mes acertaba, pero a mitad de mes incluía movimientos posteriores al corte y omitía otros. Ejemplo: al 15/09/2026 daba un neto de 51.169 frente a 67.834 según los documentos. La pantalla de consulta del sistema de referencia tiene el mismo defecto; su reporte «hasta una fecha específica» sí usa documentos.

### Conciliación

La fila mensual se conserva como control: en cada posición y mes, entradas menos salidas debe ser igual a su neto mensual, o la carga se rechaza. Donde los documentos y ese neto difieren, la extracción agrega un movimiento explícito «Conciliación con el saldo mensual» (tipo 99), el último día con movimientos del mes. Son 1.550 registros, 1.540 de 2024, casi todos por lotes renombrados en el origen. Por artículo y bodega solo difieren 24 combinaciones, por 53 unidades; conviene revisarlas con un conteo.

La fecha de vencimiento `1900-01-01` se presenta como ausencia de vencimiento; no se considera un lote vencido. Un lote vencido conserva su existencia física y puede consultarse mediante el filtro correspondiente. La consulta ofrece filtros por código o nombre, fabricante, unidad, bodega, ubicación, grupo, lote exacto, vencimiento exacto y fecha de corte, además de ordenamiento y exportación CSV. Los totales se calculan sobre todo el resultado filtrado, independientemente de la página.

Las fechas disponibles se limitan a la captura publicada. Una consulta histórica reconstruye el corte desde los datos de esa copia; no equivale a un historial inmutable: el origen puede corregir documentos antiguos. El kardex muestra cuántos documentos hubo por día y tipo, no sus números. Se muestran las fechas de captura y carga para identificar la vigencia de la información.

## Integridad y publicación

- La extracción es una utilidad externa con instrucciones `SELECT`. No se alteran objetos, configuración ni datos del origen. La conexión no se incorpora a la configuración o a los servicios de la aplicación.
- La aplicación recibe solamente un archivo local. La simulación ejecuta y revierte la carga completa; la publicación es transaccional y comprueba recuentos, posiciones y existencia total contra los controles del archivo.
- Una huella de archivo evita duplicar la misma carga. Una copia anterior a la vigente o una que no concilia se rechaza sin sustituir la publicación disponible. Las cargas anteriores permanecen conservadas y la auditoría registra usuario, fechas y controles.
- Los saldos copiados se conservan en tablas locales de consulta y **no** se convierten en entradas, saldos iniciales, compras ni movimientos ficticios. La opción **Movimientos propios SIGAV** conserva la consulta de `IvSaldo` y su kardex. Sus documentos, valoraciones y restricciones permanecen independientes.
- Las nuevas cargas se ejecutan manualmente. Actualizar la página no extrae información ni modifica los inventarios.

## Preparación y carga

El paquete usa el formato 2, que agrega `Posiciones` y `Movimientos`. El formato 1 se rechaza. La extracción exige una sola unidad de negocio y ninguna ubicación en uso, porque los documentos no permiten separarlas. La importación tarda unos 30 segundos y bloquea la consulta mientras se aplica: conviene ejecutarla fuera del horario de uso.

```powershell
dotnet build SigavCCV.csproj --no-restore -o artifacts/existencias-carga
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet artifacts/existencias-carga/SigavCCV.dll --preparar-existencias-inventario
```

La utilidad externa `Database/Exportar-Existencias-Origen.ps1` recibe servidor, base, corte y archivo de destino como parámetros. Utiliza autenticación integrada y requiere que el origen ya admita Snapshot; no activa esa opción. Conserva los maestros y registros de inventario sin copiar información clínica ni identificadores de pacientes. Sus resultados se validan durante la importación.

```powershell
# Simular: no publica registros.
dotnet artifacts/existencias-carga/SigavCCV.dll --cargar-existencias-inventario --archivo artifacts/carga-existencias/existencias-movimientos.json
# Publicar después de verificar los controles.
dotnet artifacts/existencias-carga/SigavCCV.dll --cargar-existencias-inventario --archivo artifacts/carga-existencias/existencias-movimientos.json --aplicar
```

La actualización completa de Inventario también incluye el nuevo esquema y procedimientos. No hay que cambiar conexiones ni credenciales para consultar la carga desde la aplicación.

## Comprobación de entrega

La carga del 26/12/2026 incorporó **90.373 saldos mensuales** y **698.453 movimientos diarios**, con **1.967 posiciones positivas**, **739 artículos**, **21 bodegas** y una existencia total de **66.096** al corte. El total procede de la copia disponible. La captura de referencia del usuario muestra **65.451**; no se ajustaron ni inventaron saldos para forzar esa cifra.

`Tests/ExistenciasCarga` comprueba la reconstrucción independiente del archivo, filtros y cortes, paginación, exportación completa, consultas parametrizadas, autenticación, ausencia de dependencias externas, simulación, repetición idempotente, rechazo de cargas que no concilian y conservación de los movimientos propios. `Interfaz.cjs` comprueba el total visible, filtros, paginación, exportación y presentación móvil con una sesión temporal.

Entrega verificada: 101 comprobaciones de servidor y datos y 15 verificaciones en Chrome; compilación sin errores ni advertencias. También se comprobaron alineación de buscadores y contraste del formulario en tema oscuro.

```powershell
dotnet build Tests/ExistenciasCarga/ExistenciasCargaTests.csproj -o artifacts/existencias-carga-pruebas
dotnet artifacts/existencias-carga-pruebas/ExistenciasCargaTests.dll .
# Para navegador: ejecutar la línea anterior con --visual y luego, en otra terminal:
node Tests/ExistenciasCarga/Interfaz.cjs
```
