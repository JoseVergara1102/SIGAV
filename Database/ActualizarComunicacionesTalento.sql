-- Comunicaciones de Talento Humano: instalación aditiva.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThComunicacion',N'U') IS NULL BEGIN
CREATE TABLE [ThComunicacion] (
    [Id] uniqueidentifier NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Asunto] nvarchar(200) NOT NULL,
    [Cuerpo] nvarchar(max) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Creada] datetimeoffset NOT NULL,
    [Programada] datetimeoffset NULL,
    [Iniciada] datetimeoffset NULL,
    [Finalizada] datetimeoffset NULL,
    [CreadaPorId] int NOT NULL,
    [AprobadaPorId] int NULL,
    [NombreAdjunto] nvarchar(180) NULL,
    [ClaveArchivo] nvarchar(80) NULL,
    [TipoAdjunto] nvarchar(100) NULL,
    [Sha256] nvarchar(64) NULL,
    [Longitud] bigint NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThComunicacion] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThComunicacionDestino',N'U') IS NULL BEGIN
CREATE TABLE [ThComunicacionDestino] (
    [Id] int NOT NULL IDENTITY,
    [ComunicacionId] uniqueidentifier NOT NULL,
    [EmpleadoId] int NOT NULL,
    [Destinatario] nvarchar(150) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Resultado] nvarchar(500) NULL,
    [Enviado] datetimeoffset NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThComunicacionDestino] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThComunicacionDestino_ThComunicacion_ComunicacionId] FOREIGN KEY ([ComunicacionId]) REFERENCES [ThComunicacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThComunicacionDestino_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThComunicacion_Estado_Programada' AND object_id=OBJECT_ID(N'dbo.ThComunicacion')) BEGIN
CREATE INDEX [IX_ThComunicacion_Estado_Programada] ON [ThComunicacion] ([Estado], [Programada]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThComunicacionDestino_ComunicacionId_EmpleadoId' AND object_id=OBJECT_ID(N'dbo.ThComunicacionDestino')) BEGIN
CREATE UNIQUE INDEX [IX_ThComunicacionDestino_ComunicacionId_EmpleadoId] ON [ThComunicacionDestino] ([ComunicacionId], [EmpleadoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThComunicacionDestino_EmpleadoId' AND object_id=OBJECT_ID(N'dbo.ThComunicacionDestino')) BEGIN
CREATE INDEX [IX_ThComunicacionDestino_EmpleadoId] ON [ThComunicacionDestino] ([EmpleadoId]);
END;
-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacion_Insertar @Id uniqueidentifier,@AprobadaPorId int,@Asunto nvarchar(200),@ClaveArchivo nvarchar(80),@Creada datetimeoffset,@CreadaPorId int,@Cuerpo nvarchar(max),@Estado nvarchar(30),@Finalizada datetimeoffset,@Iniciada datetimeoffset,@Longitud bigint,@NombreAdjunto nvarchar(180),@Programada datetimeoffset,@Sha256 nvarchar(64),@Tipo nvarchar(30),@TipoAdjunto nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[ThComunicacion] ([Id],[AprobadaPorId],[Asunto],[ClaveArchivo],[Creada],[CreadaPorId],[Cuerpo],[Estado],[Finalizada],[Iniciada],[Longitud],[NombreAdjunto],[Programada],[Sha256],[Tipo],[TipoAdjunto]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@AprobadaPorId,@Asunto,@ClaveArchivo,@Creada,@CreadaPorId,@Cuerpo,@Estado,@Finalizada,@Iniciada,@Longitud,@NombreAdjunto,@Programada,@Sha256,@Tipo,@TipoAdjunto); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacion_Actualizar @Id uniqueidentifier,@AprobadaPorId int,@Asunto nvarchar(200),@ClaveArchivo nvarchar(80),@Creada datetimeoffset,@CreadaPorId int,@Cuerpo nvarchar(max),@Estado nvarchar(30),@Finalizada datetimeoffset,@Iniciada datetimeoffset,@Longitud bigint,@NombreAdjunto nvarchar(180),@Programada datetimeoffset,@Sha256 nvarchar(64),@Tipo nvarchar(30),@TipoAdjunto nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThComunicacion] SET [AprobadaPorId]=@AprobadaPorId,[Asunto]=@Asunto,[ClaveArchivo]=@ClaveArchivo,[Creada]=@Creada,[CreadaPorId]=@CreadaPorId,[Cuerpo]=@Cuerpo,[Estado]=@Estado,[Finalizada]=@Finalizada,[Iniciada]=@Iniciada,[Longitud]=@Longitud,[NombreAdjunto]=@NombreAdjunto,[Programada]=@Programada,[Sha256]=@Sha256,[Tipo]=@Tipo,[TipoAdjunto]=@TipoAdjunto OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacion_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThComunicacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacionDestino_Insertar @ComunicacionId uniqueidentifier,@Destinatario nvarchar(150),@EmpleadoId int,@Enviado datetimeoffset,@Estado nvarchar(30),@Resultado nvarchar(500)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThComunicacionDestino] ([ComunicacionId],[Destinatario],[EmpleadoId],[Enviado],[Estado],[Resultado]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@ComunicacionId,@Destinatario,@EmpleadoId,@Enviado,@Estado,@Resultado); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacionDestino_Actualizar @Id int,@ComunicacionId uniqueidentifier,@Destinatario nvarchar(150),@EmpleadoId int,@Enviado datetimeoffset,@Estado nvarchar(30),@Resultado nvarchar(500),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThComunicacionDestino] SET [ComunicacionId]=@ComunicacionId,[Destinatario]=@Destinatario,[EmpleadoId]=@EmpleadoId,[Enviado]=@Enviado,[Estado]=@Estado,[Resultado]=@Resultado OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacionDestino_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThComunicacionDestino] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
