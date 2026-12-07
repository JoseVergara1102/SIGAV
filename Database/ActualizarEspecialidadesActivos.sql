-- Actualización aditiva. Los registros anteriores pertenecen a Sistemas.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.AfCategoria',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfCategoria',N'Especialidad') IS NULL ALTER TABLE dbo.AfCategoria ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfCategoria_Especialidad DEFAULT N'Sistemas';
IF OBJECT_ID(N'dbo.AfInventario',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfInventario',N'Especialidad') IS NULL ALTER TABLE dbo.AfInventario ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfInventario_Especialidad DEFAULT N'Sistemas';
IF OBJECT_ID(N'dbo.AfImportacion',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfImportacion',N'Especialidad') IS NULL ALTER TABLE dbo.AfImportacion ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfImportacion_Especialidad DEFAULT N'Sistemas';
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'Especialidad') IS NULL ALTER TABLE dbo.AfEquipo ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfEquipo_Especialidad DEFAULT N'Sistemas';
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'UsoPrevisto') IS NULL ALTER TABLE dbo.AfEquipo ADD UsoPrevisto nvarchar(200) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'RegistroSanitario') IS NULL ALTER TABLE dbo.AfEquipo ADD RegistroSanitario nvarchar(100) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'FuenteEnergia') IS NULL ALTER TABLE dbo.AfEquipo ADD FuenteEnergia nvarchar(100) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'Potencia') IS NULL ALTER TABLE dbo.AfEquipo ADD Potencia nvarchar(80) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'Capacidad') IS NULL ALTER TABLE dbo.AfEquipo ADD Capacidad nvarchar(100) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'RangoMedicion') IS NULL ALTER TABLE dbo.AfEquipo ADD RangoMedicion nvarchar(100) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'LocalizacionTecnica') IS NULL ALTER TABLE dbo.AfEquipo ADD LocalizacionTecnica nvarchar(200) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'RequisitosInstalacion') IS NULL ALTER TABLE dbo.AfEquipo ADD RequisitosInstalacion nvarchar(500) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'ManualReferencia') IS NULL ALTER TABLE dbo.AfEquipo ADD ManualReferencia nvarchar(200) NULL;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'RiesgoDispositivo') IS NULL ALTER TABLE dbo.AfEquipo ADD RiesgoDispositivo nvarchar(30) NOT NULL CONSTRAINT DF_AfEquipo_Riesgo DEFAULT N'SinClasificar';
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'SoporteVital') IS NULL ALTER TABLE dbo.AfEquipo ADD SoporteVital bit NOT NULL CONSTRAINT DF_AfEquipo_SoporteVital DEFAULT 0;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'RequiereCalibracion') IS NULL ALTER TABLE dbo.AfEquipo ADD RequiereCalibracion bit NOT NULL CONSTRAINT DF_AfEquipo_RequiereCalibracion DEFAULT 0;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'FechaFabricacion') IS NULL ALTER TABLE dbo.AfEquipo ADD FechaFabricacion date NULL;
IF OBJECT_ID(N'dbo.AfCategoria',N'U') IS NOT NULL AND EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCategoria') AND name=N'IX_AfCategoria_Nombre') DROP INDEX IX_AfCategoria_Nombre ON dbo.AfCategoria;

