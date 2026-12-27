-- Referencia estable para contratos y periodos. Los datos institucionales se leen en origen.
SET XACT_ABORT ON;
IF DB_NAME()<>N'sigavnomina' COLLATE Latin1_General_CI_AS THROW 51000,N'Instala la organización en sigavnomina.',1;
IF COL_LENGTH(N'dbo.NmEmpresa',N'InstitucionId') IS NULL
 ALTER TABLE dbo.NmEmpresa ADD InstitucionId int NULL;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpresa') AND name=N'UX_NmEmpresa_Institucion')
 CREATE UNIQUE INDEX UX_NmEmpresa_Institucion ON dbo.NmEmpresa(InstitucionId) WHERE InstitucionId IS NOT NULL;
GO
CREATE OR ALTER VIEW dbo.vw_Nm_Empresa
AS
 SELECT e.Id,e.InstitucionId,
 CONVERT(nvarchar(30),CASE WHEN e.InstitucionId IS NULL THEN e.Nit ELSE ISNULL(i.Nit,N'') END) Nit,
 CONVERT(nvarchar(160),CASE WHEN e.InstitucionId IS NULL THEN e.Nombre ELSE ISNULL(i.Nombre,N'Institución no disponible') END) Nombre,
 CASE WHEN e.InstitucionId IS NULL THEN e.Direccion ELSE i.Direccion END Direccion,
 CASE WHEN e.InstitucionId IS NULL THEN e.Correo ELSE i.Email END Correo,
 CASE WHEN e.InstitucionId IS NULL THEN CONVERT(nvarchar(40),e.Telefono) ELSE i.Telefono END Telefono,
 CONVERT(bit,CASE WHEN i.Id IS NOT NULL AND NULLIF(LTRIM(RTRIM(i.Nombre)),N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM(i.Nit)),N'') IS NOT NULL THEN 1 ELSE 0 END) Activa,
 ISNULL(i.Version,e.Version) Version
 FROM dbo.NmEmpresa e LEFT JOIN SigavSeguridad.dbo.NavInstitucion i ON i.Id=e.InstitucionId;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_VincularOrganizacion @UsuarioId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.empresas';
 BEGIN TRY
 BEGIN TRANSACTION;EXEC dbo.usp_Nm_Bloqueo;
 -- Reutiliza identificadores históricos cuando el NIT coincide exactamente.
 UPDATE e SET InstitucionId=i.Id FROM dbo.NmEmpresa e JOIN SigavSeguridad.dbo.NavInstitucion i ON LTRIM(RTRIM(i.Nit))=LTRIM(RTRIM(e.Nit))
 WHERE e.InstitucionId IS NULL AND NULLIF(LTRIM(RTRIM(i.Nit)),N'') IS NOT NULL
 AND NOT EXISTS(SELECT 1 FROM dbo.NmEmpresa n WHERE n.InstitucionId=i.Id);
 -- No se copian nombres, NIT ni contactos. Solo se crea la referencia interna.
 INSERT dbo.NmEmpresa(InstitucionId,Nit,Nombre,Activa)
 SELECT i.Id,N'CFG:'+CONVERT(nvarchar(20),i.Id),N'',0 FROM SigavSeguridad.dbo.NavInstitucion i
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NmEmpresa e WITH(UPDLOCK,HOLDLOCK) WHERE e.InstitucionId=i.Id);
 COMMIT;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;THROW;
 END CATCH;
END;
