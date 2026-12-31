-- Columnas adicionales utilizadas por los procesos de Nómina publicados.
-- Conserva los maestros y registros de Talento Humano existentes.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS
 THROW 51000,N'La compatibilidad de publicación pertenece a SigavSeguridad.',1;
IF COL_LENGTH(N'dbo.NmEmpleado',N'UsuarioId') IS NULL ALTER TABLE dbo.NmEmpleado ADD UsuarioId int NULL;
IF COL_LENGTH(N'dbo.NmEmpleado',N'CargoId') IS NULL ALTER TABLE dbo.NmEmpleado ADD CargoId int NULL;
IF COL_LENGTH(N'dbo.NmEmpleado',N'DependenciaId') IS NULL ALTER TABLE dbo.NmEmpleado ADD DependenciaId int NULL;
IF COL_LENGTH(N'dbo.NmEmpleado',N'FirmaImagen') IS NULL ALTER TABLE dbo.NmEmpleado ADD FirmaImagen varbinary(max) NULL;
IF COL_LENGTH(N'dbo.NmEmpleado',N'FirmaTipo') IS NULL ALTER TABLE dbo.NmEmpleado ADD FirmaTipo nvarchar(30) NULL;
IF COL_LENGTH(N'dbo.NmEmpleado',N'FechaIngreso') IS NULL ALTER TABLE dbo.NmEmpleado ADD FechaIngreso date NULL;
IF COL_LENGTH(N'dbo.NmEmpleado',N'FechaRegistro') IS NULL ALTER TABLE dbo.NmEmpleado ADD FechaRegistro datetimeoffset NULL;
IF COL_LENGTH(N'dbo.NmContrato',N'Objeto') IS NULL ALTER TABLE dbo.NmContrato ADD Objeto nvarchar(1000) NULL;
IF COL_LENGTH(N'dbo.NmContrato',N'Anulado') IS NULL ALTER TABLE dbo.NmContrato ADD Anulado bit NOT NULL CONSTRAINT DF_NmContrato_Anulado DEFAULT(0);
