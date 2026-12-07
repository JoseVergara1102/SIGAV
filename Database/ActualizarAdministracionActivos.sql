-- Se ejecuta antes del esquema principal, tanto en instalaciones nuevas como existentes.
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfEquipo',N'Activo') IS NULL ALTER TABLE dbo.AfEquipo ADD Activo bit NOT NULL CONSTRAINT DF_AfEquipo_Activo DEFAULT 1;
IF OBJECT_ID(N'dbo.AfProveedor',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfProveedor',N'Especialidad') IS NULL ALTER TABLE dbo.AfProveedor ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfProveedor_Especialidad DEFAULT N'Sistemas';
IF OBJECT_ID(N'dbo.AfUbicacion',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AfUbicacion',N'Especialidad') IS NULL ALTER TABLE dbo.AfUbicacion ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfUbicacion_Especialidad DEFAULT N'Sistemas';
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfProveedor') AND name=N'IX_AfProveedor_Nit') DROP INDEX IX_AfProveedor_Nit ON dbo.AfProveedor;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfUbicacion') AND name=N'IX_AfUbicacion_DependenciaId_Nombre') DROP INDEX IX_AfUbicacion_DependenciaId_Nombre ON dbo.AfUbicacion;
