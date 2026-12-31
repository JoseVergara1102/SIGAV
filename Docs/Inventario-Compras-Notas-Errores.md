# Compras, notas a proveedor y errores de Inventario

Instalado el 30-12-2026. Los procesos están en `Database/InventarioCompras.sql`, `InventarioErrores.sql` e `InventarioAnalitica.sql`; los controladores solo llaman y muestran.

| Necesidad | Pantalla | Procedimiento |
|---|---|---|
| Ajuste con factura pagada o no | Notas a proveedor | `usp_Iv_NotaGuardar`, `usp_Iv_NotaProcesar`, `usp_Iv_NotaAplicar`, `usp_Iv_NotaConsultar` |
| Remisión completa en consignación | Historial → Facturas y remisiones → Usar en consignación | `usp_Iv_HistoricoConsultar` (`Consignacion`), `usp_Iv_ConsignacionGuardar` |
| Consulta integral | Consulta integral y ficha del artículo | `usp_Iv_Analitica` (`Integral`), `usp_Iv_HistoricoConsultar` (`Articulo`) |
| Indicadores y Pareto | Indicadores y Pareto | `usp_Iv_Analitica` (`Indicadores`, `Pareto`) |
| Clonar órdenes | Órdenes de compra e Historial | `usp_Iv_ClonarOrdenHistorica` y clonación de órdenes propias |
| Calificar proveedores | Proveedores | `usp_Iv_EvaluacionProveedor`; desempeño en `vw_Iv_ProveedorDesempeno` |
| Presupuesto | Control del presupuesto → Proponer cupos | `usp_Iv_PresupuestoPreparar` |

## Reglas

- Una nota no supera la cantidad ni el valor comprado, contando devoluciones y notas anteriores. El estado de la factura es informativo.
- La salida de existencias de una nota solo se revierte desde la nota. Una nota con saldo usado exige anular primero ese uso.
- Las notas no generan asientos en Contabilidad. Una nota que solo ajusta valor no libera cupo del presupuesto.
- El historial es de consulta: no crea existencias ni movimientos en SIGAV. Los indicadores lo usan cuando no hay movimientos propios en el periodo.

## Revisar un error

```sql
SELECT TOP(50) * FROM dbo.vw_Iv_Errores ORDER BY Id DESC;
```

Cada fila trae procedimiento, línea, código, mensaje, usuario y los datos enviados por la aplicación. Se guarda aunque la operación se deshaga. En pantalla: Auditoría → Errores de los procesos.

## Actualizar el historial

1. `Database/Exportar-Compras-Origen.ps1` genera el paquete; solo lee el origen y no copia textos libres, porque pueden nombrar pacientes.
2. `SigavCCV.exe --cargar-compras-inventario --archivo <paquete>` simula; con `--aplicar` registra. Repetirlo no duplica.

## Pruebas

Las baterías de Inventario, Proyección y Existencias exigen una copia en LocalDB llamada `SigavEnsayo`, porque los rechazos provocados quedan guardados como errores.
