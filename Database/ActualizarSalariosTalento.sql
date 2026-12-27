-- Salarios de Talento Humano: instalación aditiva.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThCambioSalario',N'U') IS NULL BEGIN
CREATE TABLE [ThCambioSalario] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [Anterior] decimal(18,2) NULL,
    [Nuevo] decimal(18,2) NULL,
    [VigenteDesde] date NULL,
    [Origen] nvarchar(30) NOT NULL,
    [Motivo] nvarchar(500) NOT NULL,
    [UsuarioId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThCambioSalario] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThCambioSalario_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThSalario',N'U') IS NULL BEGIN
CREATE TABLE [ThSalario] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [SalarioBase] decimal(18,2) NULL,
    [VigenteDesde] date NULL,
    [Origen] nvarchar(30) NOT NULL,
    [ContratoNominaId] int NULL,
    [ActualizadoPorId] int NOT NULL,
    [Actualizado] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThSalario] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThSalario_Valor] CHECK ([SalarioBase] IS NULL OR [SalarioBase]>=0),
    CONSTRAINT [FK_ThSalario_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThCambioSalario_EmpleadoId_Fecha' AND object_id=OBJECT_ID(N'dbo.ThCambioSalario')) BEGIN
CREATE INDEX [IX_ThCambioSalario_EmpleadoId_Fecha] ON [ThCambioSalario] ([EmpleadoId], [Fecha]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThSalario_EmpleadoId' AND object_id=OBJECT_ID(N'dbo.ThSalario')) BEGIN
CREATE UNIQUE INDEX [IX_ThSalario_EmpleadoId] ON [ThSalario] ([EmpleadoId]);
END;
-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCambioSalario_Insertar @Anterior decimal(18,2),@EmpleadoId int,@Fecha datetimeoffset,@Motivo nvarchar(500),@Nuevo decimal(18,2),@Origen nvarchar(30),@UsuarioId int,@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThCambioSalario] ([Anterior],[EmpleadoId],[Fecha],[Motivo],[Nuevo],[Origen],[UsuarioId],[VigenteDesde]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Anterior,@EmpleadoId,@Fecha,@Motivo,@Nuevo,@Origen,@UsuarioId,@VigenteDesde); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCambioSalario_Actualizar @Id int,@Anterior decimal(18,2),@EmpleadoId int,@Fecha datetimeoffset,@Motivo nvarchar(500),@Nuevo decimal(18,2),@Origen nvarchar(30),@UsuarioId int,@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThCambioSalario] SET [Anterior]=@Anterior,[EmpleadoId]=@EmpleadoId,[Fecha]=@Fecha,[Motivo]=@Motivo,[Nuevo]=@Nuevo,[Origen]=@Origen,[UsuarioId]=@UsuarioId,[VigenteDesde]=@VigenteDesde WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCambioSalario_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCambioSalario] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSalario_Insertar @Actualizado datetimeoffset,@ActualizadoPorId int,@ContratoNominaId int,@EmpleadoId int,@Origen nvarchar(30),@SalarioBase decimal(18,2),@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThSalario] ([Actualizado],[ActualizadoPorId],[ContratoNominaId],[EmpleadoId],[Origen],[SalarioBase],[VigenteDesde]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@ActualizadoPorId,@ContratoNominaId,@EmpleadoId,@Origen,@SalarioBase,@VigenteDesde); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSalario_Actualizar @Id int,@Actualizado datetimeoffset,@ActualizadoPorId int,@ContratoNominaId int,@EmpleadoId int,@Origen nvarchar(30),@SalarioBase decimal(18,2),@Version_Original binary(8),@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThSalario] SET [Actualizado]=@Actualizado,[ActualizadoPorId]=@ActualizadoPorId,[ContratoNominaId]=@ContratoNominaId,[EmpleadoId]=@EmpleadoId,[Origen]=@Origen,[SalarioBase]=@SalarioBase,[VigenteDesde]=@VigenteDesde OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSalario_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThSalario] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
