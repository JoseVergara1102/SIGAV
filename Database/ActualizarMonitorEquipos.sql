SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorMarca') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorMarca nvarchar(80) NULL;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorModelo') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorModelo nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorSerie') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorSerie nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorTamano') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorTamano nvarchar(30) NULL;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorResolucion') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorResolucion nvarchar(40) NULL;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorConexion') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorConexion nvarchar(80) NULL;
IF COL_LENGTH(N'dbo.AfEquipo',N'MonitorObservaciones') IS NULL
 ALTER TABLE dbo.AfEquipo ADD MonitorObservaciones nvarchar(500) NULL;