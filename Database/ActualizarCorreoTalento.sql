-- Correo de Talento Humano: configuración protegida e historial de envíos.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.CorreoTalentoConfiguracion',N'U') IS NULL BEGIN
CREATE TABLE [CorreoTalentoConfiguracion] (
    [Id] int NOT NULL,
    [Activo] bit NOT NULL,
    [Servidor] nvarchar(200) NOT NULL,
    [Puerto] int NOT NULL,
    [Seguridad] nvarchar(30) NOT NULL,
    [Remitente] nvarchar(150) NOT NULL,
    [NombreRemitente] nvarchar(120) NOT NULL,
    [Usuario] nvarchar(200) NOT NULL,
    [ClaveProtegida] nvarchar(max) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_CorreoTalentoConfiguracion] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_CorreoTalento_Id] CHECK ([Id]=1)
);
END;
IF OBJECT_ID(N'dbo.ThCertificadoEnvio',N'U') IS NULL BEGIN
CREATE TABLE [ThCertificadoEnvio] (
    [Id] uniqueidentifier NOT NULL,
    [CertificadoId] int NOT NULL,
    [Destinatario] nvarchar(150) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Enviado] datetimeoffset NULL,
    [UsuarioId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThCertificadoEnvio] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThCertificadoEnvio_ThCertificado_CertificadoId] FOREIGN KEY ([CertificadoId]) REFERENCES [ThCertificado] ([Id]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThCertificadoEnvio_CertificadoId_Fecha' AND object_id=OBJECT_ID(N'dbo.ThCertificadoEnvio')) BEGIN
CREATE INDEX [IX_ThCertificadoEnvio_CertificadoId_Fecha] ON [ThCertificadoEnvio] ([CertificadoId], [Fecha]);
END;
-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CorreoTalentoConfiguracion_Insertar @Id int,@Activo bit,@ClaveProtegida nvarchar(max),@NombreRemitente nvarchar(120),@Puerto int,@Remitente nvarchar(150),@Seguridad nvarchar(30),@Servidor nvarchar(200),@Usuario nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[CorreoTalentoConfiguracion] ([Id],[Activo],[ClaveProtegida],[NombreRemitente],[Puerto],[Remitente],[Seguridad],[Servidor],[Usuario]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@Activo,@ClaveProtegida,@NombreRemitente,@Puerto,@Remitente,@Seguridad,@Servidor,@Usuario); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CorreoTalentoConfiguracion_Actualizar @Id int,@Activo bit,@ClaveProtegida nvarchar(max),@NombreRemitente nvarchar(120),@Puerto int,@Remitente nvarchar(150),@Seguridad nvarchar(30),@Servidor nvarchar(200),@Usuario nvarchar(200),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[CorreoTalentoConfiguracion] SET [Activo]=@Activo,[ClaveProtegida]=@ClaveProtegida,[NombreRemitente]=@NombreRemitente,[Puerto]=@Puerto,[Remitente]=@Remitente,[Seguridad]=@Seguridad,[Servidor]=@Servidor,[Usuario]=@Usuario OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CorreoTalentoConfiguracion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CorreoTalentoConfiguracion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificadoEnvio_Insertar @Id uniqueidentifier,@CertificadoId int,@Destinatario nvarchar(150),@Enviado datetimeoffset,@Estado nvarchar(30),@Fecha datetimeoffset,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[ThCertificadoEnvio] ([Id],[CertificadoId],[Destinatario],[Enviado],[Estado],[Fecha],[UsuarioId]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@CertificadoId,@Destinatario,@Enviado,@Estado,@Fecha,@UsuarioId); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificadoEnvio_Actualizar @Id uniqueidentifier,@CertificadoId int,@Destinatario nvarchar(150),@Enviado datetimeoffset,@Estado nvarchar(30),@Fecha datetimeoffset,@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThCertificadoEnvio] SET [CertificadoId]=@CertificadoId,[Destinatario]=@Destinatario,[Enviado]=@Enviado,[Estado]=@Estado,[Fecha]=@Fecha,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificadoEnvio_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCertificadoEnvio] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
