# Conceptos del origen de nómina en SIGAV Nómina

El catálogo `dbo.concepto` de la conexión externa protegida se incorpora a `SigavSeguridad.dbo.NmConcepto` por código, conservando los conceptos que ya existen. La lectura externa y la escritura local usan conexiones independientes. El procedimiento local recibe los registros mediante un parámetro JSON; no contiene nombres físicos de bases externas. Los códigos se normalizan a mayúsculas y se recortan los espacios de los extremos; no se truncan códigos ni nombres. Un origen inválido o con códigos repetidos impide confirmar el lote completo.

La correspondencia `tipo=2 → Devengo`, `tipo=1 → Deduccion` se verificó en los procedimientos de reportes del origen de nómina. Se conserva el indicador `es_salarial` tal como está registrado, sin reinterpretarlo a partir del nombre del concepto. La unidad inicial es `Valor` para captura de importes; la unidad real y las bases de seguridad social y prestaciones quedan explícitamente pendientes de revisión. No se deducen reglas normativas de los nombres de los conceptos.

`NmConceptoOrigen` guarda el identificador original, el concepto de SIGAV, el usuario, el lote y una copia JSON completa del registro de origen, incluidas fórmulas, funciones, categoría, grupo, valor y configuración especial. Esta configuración se conserva como referencia: no se ejecuta SQL importado, no se crean reglas de cálculo ni se reemplazan condiciones ya administradas en SIGAV. Cada concepto nuevo también queda en `NmAuditoria` y `NmTrazaProceso`.

La consulta del origen de nómina solo requiere lectura y no modifica su catálogo. Las importaciones repetidas conservan los conceptos, las correspondencias y el registro original del primer traslado. Los cambios posteriores en ORIGEN requieren una revisión explícita; no se sincronizan por sobrescritura.

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --importar-conceptos-origen
```

La instalación base agrega el procedimiento `usp_Nm_ImportarConceptosOrigen`, pero no importa conceptos automáticamente. El procedimiento exige acceso de creación a `nom.conceptos`; `@Confirmar=0` permite consultar los conteos y `@Confirmar=1` incorpora el lote en una transacción. Requiere las dos bases en la misma instancia SQL Server.

Validación de correspondencias, configuración completa, auditoría, permisos, conservación del origen y repetición sin duplicados:

```powershell
./Tests/ConceptosOrigen/Validar.ps1
```
