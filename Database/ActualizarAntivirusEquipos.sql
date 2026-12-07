SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.AfEquipo',N'AntivirusInstalado') IS NULL
 ALTER TABLE dbo.AfEquipo ADD AntivirusInstalado bit NULL;
-- NULL conserva el estado sin verificar de los equipos existentes.