SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.Usuarios',N'FirmaImagen') IS NULL ALTER TABLE dbo.Usuarios ADD FirmaImagen varbinary(max) NULL;
IF COL_LENGTH(N'dbo.Usuarios',N'FirmaTipo') IS NULL ALTER TABLE dbo.Usuarios ADD FirmaTipo nvarchar(30) NULL;
IF OBJECT_ID(N'dbo.ThCertificado',N'U') IS NOT NULL
BEGIN
 IF COL_LENGTH(N'dbo.ThCertificado',N'FirmaImagen') IS NULL ALTER TABLE dbo.ThCertificado ADD FirmaImagen varbinary(max) NULL;
 IF COL_LENGTH(N'dbo.ThCertificado',N'FirmaTipo') IS NULL ALTER TABLE dbo.ThCertificado ADD FirmaTipo nvarchar(30) NULL;
END;
