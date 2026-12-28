# Nómina y Talento Humano en SigavSeguridad

Desde el 28 de diciembre de 2026 Nómina y Talento Humano trabajan en una sola base, `SigavSeguridad`. La base `SigavNomina` ya no se utiliza. Inventario y Contabilidad conservan `SigavInventario` y `SigavContabilidad`; Contabilidad consulta los asientos y centros de costo de Nómina en `SigavSeguridad`.

## Aplicación

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --trasladar-nomina
```

Requiere respaldo previo y que la aplicación esté detenida. En una sola transacción:

1. Copia las 33 tablas `Nm*` con sus claves, índices, relaciones e identificadores, y compara todas las filas con el origen (`Database/TrasladarNominaSeguridad.sql`). Si algo difiere, no se traslada nada.
2. Instala las vistas y procedimientos de Talento Humano, los procesos `usp_Nm_*` y la integración de Contabilidad apuntando a la nueva ubicación.

Se puede repetir: si las tablas ya están en `SigavSeguridad`, no vuelve a copiar datos. `SigavNomina` solo se lee. La columna `Version` (control de concurrencia) toma valores nuevos.

No se trasladan las tablas de seguridad, Activo Fijo, Tickets, Calidad y Talento Humano que había en `SigavNomina` (copia inicial sin uso) ni los procedimientos genéricos `usp_Nm<Tabla>_Insertar/Actualizar/Eliminar`, que el proyecto no llama.
