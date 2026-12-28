-- Grupos, tipos y reglas del cuadro de turnos: instalación aditiva.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThGrupoTurno',N'U') IS NULL BEGIN
CREATE TABLE [ThGrupoTurno] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(40) NOT NULL,
    [Orden] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThGrupoTurno] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThReglaTurno',N'U') IS NULL BEGIN
CREATE TABLE [ThReglaTurno] (
    [Id] int NOT NULL IDENTITY,
    [HorasSemana] decimal(5,2) NOT NULL,
    [HorasDia] decimal(5,2) NULL,
    [NocheInicio] time NOT NULL,
    [NocheFin] time NOT NULL,
    [DescansoEntreTurnos] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThReglaTurno] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThReglaTurno_Horas] CHECK ([HorasSemana]>0 AND ([HorasDia] IS NULL OR [HorasDia]>0))
);
END;
IF OBJECT_ID(N'dbo.ThServicioTurno',N'U') IS NULL BEGIN
CREATE TABLE [ThServicioTurno] (
    [Id] int NOT NULL IDENTITY,
    [CentroCostoId] int NOT NULL,
    [GrupoId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThServicioTurno] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThServicioTurno_ThGrupoTurno_GrupoId] FOREIGN KEY ([GrupoId]) REFERENCES [ThGrupoTurno] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThTipoTurno',N'U') IS NULL BEGIN
CREATE TABLE [ThTipoTurno] (
    [Id] int NOT NULL IDENTITY,
    [GrupoId] int NULL,
    [Codigo] nvarchar(4) NOT NULL,
    [Nombre] nvarchar(40) NOT NULL,
    [HoraInicio] time NOT NULL,
    [HoraFin] time NOT NULL,
    [DescansoMinutos] int NOT NULL,
    [Color] nvarchar(7) NOT NULL,
    [Orden] int NOT NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThTipoTurno] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThTipoTurno_Descanso] CHECK ([DescansoMinutos]>=0),
    CONSTRAINT [FK_ThTipoTurno_ThGrupoTurno_GrupoId] FOREIGN KEY ([GrupoId]) REFERENCES [ThGrupoTurno] ([Id]) ON DELETE NO ACTION
);
END;
IF COL_LENGTH(N'dbo.ThTipoTurno',N'GrupoId') IS NULL ALTER TABLE dbo.ThTipoTurno ADD GrupoId int NULL CONSTRAINT FK_ThTipoTurno_ThGrupoTurno_GrupoId REFERENCES dbo.ThGrupoTurno(Id);
IF COL_LENGTH(N'dbo.ThTurno',N'TipoTurnoId') IS NULL ALTER TABLE dbo.ThTurno ADD TipoTurnoId int NULL CONSTRAINT FK_ThTurno_ThTipoTurno_TipoTurnoId REFERENCES dbo.ThTipoTurno(Id) ON DELETE SET NULL;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThTipoTurno_Nombre' AND object_id=OBJECT_ID(N'dbo.ThTipoTurno')) DROP INDEX IX_ThTipoTurno_Nombre ON dbo.ThTipoTurno;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThGrupoTurno_Nombre' AND object_id=OBJECT_ID(N'dbo.ThGrupoTurno')) BEGIN
CREATE UNIQUE INDEX [IX_ThGrupoTurno_Nombre] ON [ThGrupoTurno] ([Nombre]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThServicioTurno_CentroCostoId' AND object_id=OBJECT_ID(N'dbo.ThServicioTurno')) BEGIN
CREATE UNIQUE INDEX [IX_ThServicioTurno_CentroCostoId] ON [ThServicioTurno] ([CentroCostoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThServicioTurno_GrupoId' AND object_id=OBJECT_ID(N'dbo.ThServicioTurno')) BEGIN
CREATE INDEX [IX_ThServicioTurno_GrupoId] ON [ThServicioTurno] ([GrupoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThTipoTurno_Codigo' AND object_id=OBJECT_ID(N'dbo.ThTipoTurno')) BEGIN
CREATE UNIQUE INDEX [IX_ThTipoTurno_Codigo] ON [ThTipoTurno] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThTipoTurno_GrupoId_Nombre' AND object_id=OBJECT_ID(N'dbo.ThTipoTurno')) BEGIN
CREATE UNIQUE INDEX [IX_ThTipoTurno_GrupoId_Nombre] ON [ThTipoTurno] ([GrupoId], [Nombre]) WHERE [GrupoId] IS NOT NULL;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThTurno_TipoTurnoId' AND object_id=OBJECT_ID(N'dbo.ThTurno')) BEGIN
CREATE INDEX [IX_ThTurno_TipoTurnoId] ON [ThTurno] ([TipoTurnoId]);
END;
-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGrupoTurno_Insertar @Nombre nvarchar(40),@Orden int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThGrupoTurno] ([Nombre],[Orden]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Nombre,@Orden); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGrupoTurno_Actualizar @Id int,@Nombre nvarchar(40),@Orden int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThGrupoTurno] SET [Nombre]=@Nombre,[Orden]=@Orden OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGrupoTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThGrupoTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThReglaTurno_Insertar @DescansoEntreTurnos int,@HorasDia decimal(5,2),@HorasSemana decimal(5,2),@NocheFin time,@NocheInicio time
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThReglaTurno] ([DescansoEntreTurnos],[HorasDia],[HorasSemana],[NocheFin],[NocheInicio]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@DescansoEntreTurnos,@HorasDia,@HorasSemana,@NocheFin,@NocheInicio); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThReglaTurno_Actualizar @Id int,@DescansoEntreTurnos int,@HorasDia decimal(5,2),@HorasSemana decimal(5,2),@NocheFin time,@NocheInicio time,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThReglaTurno] SET [DescansoEntreTurnos]=@DescansoEntreTurnos,[HorasDia]=@HorasDia,[HorasSemana]=@HorasSemana,[NocheFin]=@NocheFin,[NocheInicio]=@NocheInicio OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThReglaTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThReglaTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThServicioTurno_Insertar @CentroCostoId int,@GrupoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThServicioTurno] ([CentroCostoId],[GrupoId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@CentroCostoId,@GrupoId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThServicioTurno_Actualizar @Id int,@CentroCostoId int,@GrupoId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThServicioTurno] SET [CentroCostoId]=@CentroCostoId,[GrupoId]=@GrupoId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThServicioTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThServicioTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTipoTurno_Insertar @Activo bit,@Codigo nvarchar(4),@Color nvarchar(7),@DescansoMinutos int,@GrupoId int,@HoraFin time,@HoraInicio time,@Nombre nvarchar(40),@Orden int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThTipoTurno] ([Activo],[Codigo],[Color],[DescansoMinutos],[GrupoId],[HoraFin],[HoraInicio],[Nombre],[Orden]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@Codigo,@Color,@DescansoMinutos,@GrupoId,@HoraFin,@HoraInicio,@Nombre,@Orden); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTipoTurno_Actualizar @Id int,@Activo bit,@Codigo nvarchar(4),@Color nvarchar(7),@DescansoMinutos int,@GrupoId int,@HoraFin time,@HoraInicio time,@Nombre nvarchar(40),@Orden int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThTipoTurno] SET [Activo]=@Activo,[Codigo]=@Codigo,[Color]=@Color,[DescansoMinutos]=@DescansoMinutos,[GrupoId]=@GrupoId,[HoraFin]=@HoraFin,[HoraInicio]=@HoraInicio,[Nombre]=@Nombre,[Orden]=@Orden OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTipoTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTipoTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Insertar @Anulado bit,@DescansoMinutos int,@EmpleadoId int,@Fin datetimeoffset,@Inicio datetimeoffset,@Nota nvarchar(300),@Tipo nvarchar(40),@TipoTurnoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThTurno] ([Anulado],[DescansoMinutos],[EmpleadoId],[Fin],[Inicio],[Nota],[Tipo],[TipoTurnoId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Anulado,@DescansoMinutos,@EmpleadoId,@Fin,@Inicio,@Nota,@Tipo,@TipoTurnoId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Actualizar @Id int,@Anulado bit,@DescansoMinutos int,@EmpleadoId int,@Fin datetimeoffset,@Inicio datetimeoffset,@Nota nvarchar(300),@Tipo nvarchar(40),@TipoTurnoId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThTurno] SET [Anulado]=@Anulado,[DescansoMinutos]=@DescansoMinutos,[EmpleadoId]=@EmpleadoId,[Fin]=@Fin,[Inicio]=@Inicio,[Nota]=@Nota,[Tipo]=@Tipo,[TipoTurnoId]=@TipoTurnoId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
IF NOT EXISTS(SELECT 1 FROM dbo.ThReglaTurno)
BEGIN
 EXEC(N'INSERT dbo.ThReglaTurno(HorasSemana,HorasDia,NocheInicio,NocheFin,DescansoEntreTurnos) VALUES(42,NULL,''19:00'',''06:00'',12);
 INSERT dbo.ThTipoTurno(Codigo,Nombre,HoraInicio,HoraFin,DescansoMinutos,Color,Orden,Activo) VALUES
 (N''D'',N''Día'',''07:00'',''19:00'',0,N''#2f6fb0'',10,1),(N''N'',N''Noche'',''19:00'',''07:00'',0,N''#4b4fa8'',20,1),
 (N''C'',N''Corrido'',''07:00'',''15:00'',0,N''#1f8a5f'',30,1),(N''M'',N''Mañana'',''07:00'',''13:00'',0,N''#c48a0a'',40,1),
 (N''T'',N''Tarde'',''13:00'',''19:00'',0,N''#c8622b'',50,1),(N''A'',N''Administrativo'',''08:00'',''17:00'',60,N''#5b6b7d'',60,1),(N''24'',N''24 horas'',''07:00'',''07:00'',0,N''#a5323a'',70,1);');
END;
IF NOT EXISTS(SELECT 1 FROM dbo.ThGrupoTurno)
BEGIN
 INSERT dbo.ThGrupoTurno(Nombre,Orden) VALUES(N'Asistencial',10),(N'Administrativo',20);
 UPDATE t SET GrupoId=g.Id FROM dbo.ThTipoTurno t JOIN dbo.ThGrupoTurno g ON g.Nombre=IIF(t.Nombre=N'Administrativo',N'Administrativo',N'Asistencial') WHERE t.GrupoId IS NULL;
 UPDATE r SET TipoTurnoId=t.Id FROM dbo.ThTurno r JOIN dbo.ThTipoTurno t ON t.Nombre=r.Tipo WHERE r.TipoTurnoId IS NULL;
END;
