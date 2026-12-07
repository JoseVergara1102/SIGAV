SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThEmpleado',N'U') IS NOT NULL
BEGIN
 IF COL_LENGTH(N'dbo.ThEmpleado',N'FirmaImagen') IS NULL ALTER TABLE dbo.ThEmpleado ADD FirmaImagen varbinary(max) NULL;
 IF COL_LENGTH(N'dbo.ThEmpleado',N'FirmaTipo') IS NULL ALTER TABLE dbo.ThEmpleado ADD FirmaTipo nvarchar(30) NULL;
END;
