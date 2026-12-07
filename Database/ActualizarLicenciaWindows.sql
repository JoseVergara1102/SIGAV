SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.AfEquipo',N'LicenciaWindows') IS NULL ALTER TABLE dbo.AfEquipo ADD LicenciaWindows bit NULL;