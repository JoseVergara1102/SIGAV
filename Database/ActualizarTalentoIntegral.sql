-- Talento Humano integral: ampliación aditiva, sin cambiar tablas existentes.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThRequisitoPersonal',N'U') IS NULL BEGIN
CREATE TABLE [ThRequisitoPersonal] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(40) NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(1000) NULL,
    [Categoria] nvarchar(60) NOT NULL,
    [CargoId] int NULL,
    [DependenciaId] int NULL,
    [Profesion] nvarchar(150) NULL,
    [Fuente] nvarchar(500) NOT NULL,
    [RequiereVencimiento] bit NOT NULL,
    [DiasAlerta] int NOT NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThRequisitoPersonal] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThRequisitoPersonal_Dependencias_DependenciaId] FOREIGN KEY ([DependenciaId]) REFERENCES [Dependencias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThRequisitoPersonal_ThCargo_CargoId] FOREIGN KEY ([CargoId]) REFERENCES [ThCargo] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThGestionIntegral',N'U') IS NULL BEGIN
CREATE TABLE [ThGestionIntegral] (
    [Id] int NOT NULL IDENTITY,
    [Proceso] nvarchar(40) NOT NULL,
    [EmpleadoId] int NULL,
    [Titulo] nvarchar(200) NOT NULL,
    [Descripcion] nvarchar(3000) NOT NULL,
    [Responsable] nvarchar(150) NOT NULL,
    [Fecha] date NOT NULL,
    [Limite] date NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [DatosJson] nvarchar(max) NOT NULL,
    [RegistradoPorId] int NOT NULL,
    [AprobadoPorId] int NULL,
    [Registrado] datetimeoffset NOT NULL,
    [Actualizado] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThGestionIntegral] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThGestionIntegral_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThTrayectoriaColaborador',N'U') IS NULL BEGIN
CREATE TABLE [ThTrayectoriaColaborador] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Titulo] nvarchar(200) NOT NULL,
    [Institucion] nvarchar(200) NULL,
    [Inicio] date NOT NULL,
    [Fin] date NULL,
    [Detalle] nvarchar(1500) NULL,
    [RegistradoPorId] int NOT NULL,
    [Registrado] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThTrayectoriaColaborador] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThTrayectoriaColaborador_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThPerfilColaborador',N'U') IS NULL BEGIN
CREATE TABLE [ThPerfilColaborador] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [Profesion] nvarchar(150) NULL,
    [Especialidad] nvarchar(150) NULL,
    [CentroCostos] nvarchar(100) NULL,
    [TipoVinculacion] nvarchar(100) NULL,
    [JefeId] int NULL,
    [ContactoEmergencia] nvarchar(150) NULL,
    [TelefonoEmergencia] nvarchar(30) NULL,
    [ParentescoEmergencia] nvarchar(50) NULL,
    [Eps] nvarchar(100) NULL,
    [Arl] nvarchar(100) NULL,
    [Afp] nvarchar(100) NULL,
    [CajaCompensacion] nvarchar(100) NULL,
    [FotoId] int NULL,
    [Actualizado] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThPerfilColaborador] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThPerfilColaborador_ThDocumento_FotoId] FOREIGN KEY ([FotoId]) REFERENCES [ThDocumento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThPerfilColaborador_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThPerfilColaborador_ThEmpleado_JefeId] FOREIGN KEY ([JefeId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThVerificacionPersonal',N'U') IS NULL BEGIN
CREATE TABLE [ThVerificacionPersonal] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [RequisitoId] int NOT NULL,
    [DocumentoId] int NULL,
    [Verificada] date NOT NULL,
    [Vencimiento] date NULL,
    [Referencia] nvarchar(500) NOT NULL,
    [Conforme] bit NOT NULL,
    [VerificadoPorId] int NOT NULL,
    [Registrado] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThVerificacionPersonal] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThVerificacionPersonal_ThDocumento_DocumentoId] FOREIGN KEY ([DocumentoId]) REFERENCES [ThDocumento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThVerificacionPersonal_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThVerificacionPersonal_ThRequisitoPersonal_RequisitoId] FOREIGN KEY ([RequisitoId]) REFERENCES [ThRequisitoPersonal] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThEvidenciaIntegral',N'U') IS NULL BEGIN
CREATE TABLE [ThEvidenciaIntegral] (
    [Id] int NOT NULL IDENTITY,
    [GestionId] int NOT NULL,
    [NombreOriginal] nvarchar(180) NOT NULL,
    [ClaveArchivo] nvarchar(80) NOT NULL,
    [TipoContenido] nvarchar(100) NOT NULL,
    [Sha256] nvarchar(64) NOT NULL,
    [Longitud] bigint NOT NULL,
    [UsuarioId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThEvidenciaIntegral] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThEvidenciaIntegral_ThGestionIntegral_GestionId] FOREIGN KEY ([GestionId]) REFERENCES [ThGestionIntegral] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThSeguimientoIntegral',N'U') IS NULL BEGIN
CREATE TABLE [ThSeguimientoIntegral] (
    [Id] int NOT NULL IDENTITY,
    [GestionId] int NOT NULL,
    [Nota] nvarchar(2000) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [UsuarioId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThSeguimientoIntegral] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThSeguimientoIntegral_ThGestionIntegral_GestionId] FOREIGN KEY ([GestionId]) REFERENCES [ThGestionIntegral] ([Id]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThEvidenciaIntegral_GestionId' AND object_id=OBJECT_ID(N'dbo.ThEvidenciaIntegral')) BEGIN
CREATE INDEX [IX_ThEvidenciaIntegral_GestionId] ON [ThEvidenciaIntegral] ([GestionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThGestionIntegral_EmpleadoId' AND object_id=OBJECT_ID(N'dbo.ThGestionIntegral')) BEGIN
CREATE INDEX [IX_ThGestionIntegral_EmpleadoId] ON [ThGestionIntegral] ([EmpleadoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThGestionIntegral_Proceso_Estado_Limite' AND object_id=OBJECT_ID(N'dbo.ThGestionIntegral')) BEGIN
CREATE INDEX [IX_ThGestionIntegral_Proceso_Estado_Limite] ON [ThGestionIntegral] ([Proceso], [Estado], [Limite]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThPerfilColaborador_EmpleadoId' AND object_id=OBJECT_ID(N'dbo.ThPerfilColaborador')) BEGIN
CREATE UNIQUE INDEX [IX_ThPerfilColaborador_EmpleadoId] ON [ThPerfilColaborador] ([EmpleadoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThPerfilColaborador_FotoId' AND object_id=OBJECT_ID(N'dbo.ThPerfilColaborador')) BEGIN
CREATE INDEX [IX_ThPerfilColaborador_FotoId] ON [ThPerfilColaborador] ([FotoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThPerfilColaborador_JefeId' AND object_id=OBJECT_ID(N'dbo.ThPerfilColaborador')) BEGIN
CREATE INDEX [IX_ThPerfilColaborador_JefeId] ON [ThPerfilColaborador] ([JefeId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThRequisitoPersonal_CargoId' AND object_id=OBJECT_ID(N'dbo.ThRequisitoPersonal')) BEGIN
CREATE INDEX [IX_ThRequisitoPersonal_CargoId] ON [ThRequisitoPersonal] ([CargoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThRequisitoPersonal_Codigo' AND object_id=OBJECT_ID(N'dbo.ThRequisitoPersonal')) BEGIN
CREATE UNIQUE INDEX [IX_ThRequisitoPersonal_Codigo] ON [ThRequisitoPersonal] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThRequisitoPersonal_DependenciaId' AND object_id=OBJECT_ID(N'dbo.ThRequisitoPersonal')) BEGIN
CREATE INDEX [IX_ThRequisitoPersonal_DependenciaId] ON [ThRequisitoPersonal] ([DependenciaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThSeguimientoIntegral_GestionId_Fecha' AND object_id=OBJECT_ID(N'dbo.ThSeguimientoIntegral')) BEGIN
CREATE INDEX [IX_ThSeguimientoIntegral_GestionId_Fecha] ON [ThSeguimientoIntegral] ([GestionId], [Fecha]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThTrayectoriaColaborador_EmpleadoId' AND object_id=OBJECT_ID(N'dbo.ThTrayectoriaColaborador')) BEGIN
CREATE INDEX [IX_ThTrayectoriaColaborador_EmpleadoId] ON [ThTrayectoriaColaborador] ([EmpleadoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThVerificacionPersonal_DocumentoId' AND object_id=OBJECT_ID(N'dbo.ThVerificacionPersonal')) BEGIN
CREATE INDEX [IX_ThVerificacionPersonal_DocumentoId] ON [ThVerificacionPersonal] ([DocumentoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThVerificacionPersonal_EmpleadoId_RequisitoId_Registrado' AND object_id=OBJECT_ID(N'dbo.ThVerificacionPersonal')) BEGIN
CREATE INDEX [IX_ThVerificacionPersonal_EmpleadoId_RequisitoId_Registrado] ON [ThVerificacionPersonal] ([EmpleadoId], [RequisitoId], [Registrado]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThVerificacionPersonal_RequisitoId' AND object_id=OBJECT_ID(N'dbo.ThVerificacionPersonal')) BEGIN
CREATE INDEX [IX_ThVerificacionPersonal_RequisitoId] ON [ThVerificacionPersonal] ([RequisitoId]);
END;
-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvidenciaIntegral_Insertar @ClaveArchivo nvarchar(80),@Fecha datetimeoffset,@GestionId int,@Longitud bigint,@NombreOriginal nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThEvidenciaIntegral] ([ClaveArchivo],[Fecha],[GestionId],[Longitud],[NombreOriginal],[Sha256],[TipoContenido],[UsuarioId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@ClaveArchivo,@Fecha,@GestionId,@Longitud,@NombreOriginal,@Sha256,@TipoContenido,@UsuarioId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvidenciaIntegral_Actualizar @Id int,@ClaveArchivo nvarchar(80),@Fecha datetimeoffset,@GestionId int,@Longitud bigint,@NombreOriginal nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThEvidenciaIntegral] SET [ClaveArchivo]=@ClaveArchivo,[Fecha]=@Fecha,[GestionId]=@GestionId,[Longitud]=@Longitud,[NombreOriginal]=@NombreOriginal,[Sha256]=@Sha256,[TipoContenido]=@TipoContenido,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvidenciaIntegral_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEvidenciaIntegral] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Insertar @Actualizado datetimeoffset,@AprobadoPorId int,@DatosJson nvarchar(max),@Descripcion nvarchar(3000),@EmpleadoId int,@Estado nvarchar(30),@Fecha date,@Limite date,@Proceso nvarchar(40),@Registrado datetimeoffset,@RegistradoPorId int,@Responsable nvarchar(150),@Titulo nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThGestionIntegral] ([Actualizado],[AprobadoPorId],[DatosJson],[Descripcion],[EmpleadoId],[Estado],[Fecha],[Limite],[Proceso],[Registrado],[RegistradoPorId],[Responsable],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@AprobadoPorId,@DatosJson,@Descripcion,@EmpleadoId,@Estado,@Fecha,@Limite,@Proceso,@Registrado,@RegistradoPorId,@Responsable,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Actualizar @Id int,@Actualizado datetimeoffset,@AprobadoPorId int,@DatosJson nvarchar(max),@Descripcion nvarchar(3000),@EmpleadoId int,@Estado nvarchar(30),@Fecha date,@Limite date,@Proceso nvarchar(40),@Registrado datetimeoffset,@RegistradoPorId int,@Responsable nvarchar(150),@Titulo nvarchar(200),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThGestionIntegral] SET [Actualizado]=@Actualizado,[AprobadoPorId]=@AprobadoPorId,[DatosJson]=@DatosJson,[Descripcion]=@Descripcion,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Limite]=@Limite,[Proceso]=@Proceso,[Registrado]=@Registrado,[RegistradoPorId]=@RegistradoPorId,[Responsable]=@Responsable,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThGestionIntegral] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPerfilColaborador_Insertar @Actualizado datetimeoffset,@Afp nvarchar(100),@Arl nvarchar(100),@CajaCompensacion nvarchar(100),@CentroCostos nvarchar(100),@ContactoEmergencia nvarchar(150),@EmpleadoId int,@Eps nvarchar(100),@Especialidad nvarchar(150),@FotoId int,@JefeId int,@ParentescoEmergencia nvarchar(50),@Profesion nvarchar(150),@TelefonoEmergencia nvarchar(30),@TipoVinculacion nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThPerfilColaborador] ([Actualizado],[Afp],[Arl],[CajaCompensacion],[CentroCostos],[ContactoEmergencia],[EmpleadoId],[Eps],[Especialidad],[FotoId],[JefeId],[ParentescoEmergencia],[Profesion],[TelefonoEmergencia],[TipoVinculacion]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@Afp,@Arl,@CajaCompensacion,@CentroCostos,@ContactoEmergencia,@EmpleadoId,@Eps,@Especialidad,@FotoId,@JefeId,@ParentescoEmergencia,@Profesion,@TelefonoEmergencia,@TipoVinculacion); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPerfilColaborador_Actualizar @Id int,@Actualizado datetimeoffset,@Afp nvarchar(100),@Arl nvarchar(100),@CajaCompensacion nvarchar(100),@CentroCostos nvarchar(100),@ContactoEmergencia nvarchar(150),@EmpleadoId int,@Eps nvarchar(100),@Especialidad nvarchar(150),@FotoId int,@JefeId int,@ParentescoEmergencia nvarchar(50),@Profesion nvarchar(150),@TelefonoEmergencia nvarchar(30),@TipoVinculacion nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThPerfilColaborador] SET [Actualizado]=@Actualizado,[Afp]=@Afp,[Arl]=@Arl,[CajaCompensacion]=@CajaCompensacion,[CentroCostos]=@CentroCostos,[ContactoEmergencia]=@ContactoEmergencia,[EmpleadoId]=@EmpleadoId,[Eps]=@Eps,[Especialidad]=@Especialidad,[FotoId]=@FotoId,[JefeId]=@JefeId,[ParentescoEmergencia]=@ParentescoEmergencia,[Profesion]=@Profesion,[TelefonoEmergencia]=@TelefonoEmergencia,[TipoVinculacion]=@TipoVinculacion OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPerfilColaborador_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPerfilColaborador] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRequisitoPersonal_Insertar @Activo bit,@CargoId int,@Categoria nvarchar(60),@Codigo nvarchar(40),@DependenciaId int,@Descripcion nvarchar(1000),@DiasAlerta int,@Fuente nvarchar(500),@Nombre nvarchar(150),@Profesion nvarchar(150),@RequiereVencimiento bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThRequisitoPersonal] ([Activo],[CargoId],[Categoria],[Codigo],[DependenciaId],[Descripcion],[DiasAlerta],[Fuente],[Nombre],[Profesion],[RequiereVencimiento]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@CargoId,@Categoria,@Codigo,@DependenciaId,@Descripcion,@DiasAlerta,@Fuente,@Nombre,@Profesion,@RequiereVencimiento); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRequisitoPersonal_Actualizar @Id int,@Activo bit,@CargoId int,@Categoria nvarchar(60),@Codigo nvarchar(40),@DependenciaId int,@Descripcion nvarchar(1000),@DiasAlerta int,@Fuente nvarchar(500),@Nombre nvarchar(150),@Profesion nvarchar(150),@RequiereVencimiento bit,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThRequisitoPersonal] SET [Activo]=@Activo,[CargoId]=@CargoId,[Categoria]=@Categoria,[Codigo]=@Codigo,[DependenciaId]=@DependenciaId,[Descripcion]=@Descripcion,[DiasAlerta]=@DiasAlerta,[Fuente]=@Fuente,[Nombre]=@Nombre,[Profesion]=@Profesion,[RequiereVencimiento]=@RequiereVencimiento OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRequisitoPersonal_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThRequisitoPersonal] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSeguimientoIntegral_Insertar @Estado nvarchar(30),@Fecha datetimeoffset,@GestionId int,@Nota nvarchar(2000),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThSeguimientoIntegral] ([Estado],[Fecha],[GestionId],[Nota],[UsuarioId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Estado,@Fecha,@GestionId,@Nota,@UsuarioId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSeguimientoIntegral_Actualizar @Id int,@Estado nvarchar(30),@Fecha datetimeoffset,@GestionId int,@Nota nvarchar(2000),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThSeguimientoIntegral] SET [Estado]=@Estado,[Fecha]=@Fecha,[GestionId]=@GestionId,[Nota]=@Nota,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSeguimientoIntegral_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThSeguimientoIntegral] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTrayectoriaColaborador_Insertar @Detalle nvarchar(1500),@EmpleadoId int,@Fin date,@Inicio date,@Institucion nvarchar(200),@Registrado datetimeoffset,@RegistradoPorId int,@Tipo nvarchar(30),@Titulo nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThTrayectoriaColaborador] ([Detalle],[EmpleadoId],[Fin],[Inicio],[Institucion],[Registrado],[RegistradoPorId],[Tipo],[Titulo]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Detalle,@EmpleadoId,@Fin,@Inicio,@Institucion,@Registrado,@RegistradoPorId,@Tipo,@Titulo); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTrayectoriaColaborador_Actualizar @Id int,@Detalle nvarchar(1500),@EmpleadoId int,@Fin date,@Inicio date,@Institucion nvarchar(200),@Registrado datetimeoffset,@RegistradoPorId int,@Tipo nvarchar(30),@Titulo nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThTrayectoriaColaborador] SET [Detalle]=@Detalle,[EmpleadoId]=@EmpleadoId,[Fin]=@Fin,[Inicio]=@Inicio,[Institucion]=@Institucion,[Registrado]=@Registrado,[RegistradoPorId]=@RegistradoPorId,[Tipo]=@Tipo,[Titulo]=@Titulo WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTrayectoriaColaborador_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTrayectoriaColaborador] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVerificacionPersonal_Insertar @Conforme bit,@DocumentoId int,@EmpleadoId int,@Referencia nvarchar(500),@Registrado datetimeoffset,@RequisitoId int,@Vencimiento date,@Verificada date,@VerificadoPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThVerificacionPersonal] ([Conforme],[DocumentoId],[EmpleadoId],[Referencia],[Registrado],[RequisitoId],[Vencimiento],[Verificada],[VerificadoPorId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Conforme,@DocumentoId,@EmpleadoId,@Referencia,@Registrado,@RequisitoId,@Vencimiento,@Verificada,@VerificadoPorId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVerificacionPersonal_Actualizar @Id int,@Conforme bit,@DocumentoId int,@EmpleadoId int,@Referencia nvarchar(500),@Registrado datetimeoffset,@RequisitoId int,@Vencimiento date,@Verificada date,@VerificadoPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThVerificacionPersonal] SET [Conforme]=@Conforme,[DocumentoId]=@DocumentoId,[EmpleadoId]=@EmpleadoId,[Referencia]=@Referencia,[Registrado]=@Registrado,[RequisitoId]=@RequisitoId,[Vencimiento]=@Vencimiento,[Verificada]=@Verificada,[VerificadoPorId]=@VerificadoPorId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVerificacionPersonal_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVerificacionPersonal] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
