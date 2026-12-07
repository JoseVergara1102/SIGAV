SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.ThImportacion',N'Tipo') IS NULL
ALTER TABLE dbo.ThImportacion ADD Tipo nvarchar(30) NOT NULL CONSTRAINT DF_ThImportacion_Tipo DEFAULT N'Ausencias' WITH VALUES;
