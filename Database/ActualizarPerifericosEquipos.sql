SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.AfEquipo',N'ManejaTeclado') IS NULL
 ALTER TABLE dbo.AfEquipo ADD ManejaTeclado bit NOT NULL CONSTRAINT DF_AfEquipo_ManejaTeclado DEFAULT(0);
IF COL_LENGTH(N'dbo.AfEquipo',N'ManejaMouse') IS NULL
 ALTER TABLE dbo.AfEquipo ADD ManejaMouse bit NOT NULL CONSTRAINT DF_AfEquipo_ManejaMouse DEFAULT(0);
-- Los registros anteriores quedan sin marcar hasta confirmar los periféricos del equipo.
