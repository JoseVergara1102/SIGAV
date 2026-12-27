-- Actualización aditiva de Talento Humano. Aplicar mediante --actualizar-talento-humano.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThEmpleado',N'V') IS NOT NULL RETURN;
IF OBJECT_ID(N'dbo.ThCargo',N'U') IS NULL
BEGIN
CREATE TABLE [ThCargo] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(20) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThCargo] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThEleccion',N'U') IS NULL
BEGIN
CREATE TABLE [ThEleccion] (
    [Id] int NOT NULL IDENTITY,
    [Titulo] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(1000) NULL,
    [Inicio] date NOT NULL,
    [Fin] date NOT NULL,
    [PermitirAutovoto] bit NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThEleccion] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThEvaluacion',N'U') IS NULL
BEGIN
CREATE TABLE [ThEvaluacion] (
    [Id] int NOT NULL IDENTITY,
    [Titulo] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(1500) NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Inicio] date NOT NULL,
    [Fin] date NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThEvaluacion] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThMotivoAusencia',N'U') IS NULL
BEGIN
CREATE TABLE [ThMotivoAusencia] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThMotivoAusencia] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThParametros',N'U') IS NULL
BEGIN
CREATE TABLE [ThParametros] (
    [Id] int NOT NULL IDENTITY,
    [DiasContratos] int NOT NULL,
    [DiasCumpleanos] int NOT NULL,
    CONSTRAINT [PK_ThParametros] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThRutaInduccion',N'U') IS NULL
BEGIN
CREATE TABLE [ThRutaInduccion] (
    [Id] int NOT NULL IDENTITY,
    [Titulo] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(1500) NULL,
    [Activa] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThRutaInduccion] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.ThVacante',N'U') IS NULL
BEGIN
CREATE TABLE [ThVacante] (
    [Id] int NOT NULL IDENTITY,
    [CargoId] int NOT NULL,
    [Titulo] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(3000) NOT NULL,
    [Apertura] date NOT NULL,
    [Cierre] date NULL,
    [Abierta] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThVacante] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThVacante_ThCargo_CargoId] FOREIGN KEY ([CargoId]) REFERENCES [ThCargo] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThPregunta',N'U') IS NULL
BEGIN
CREATE TABLE [ThPregunta] (
    [Id] int NOT NULL IDENTITY,
    [EvaluacionId] int NOT NULL,
    [Texto] nvarchar(250) NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_ThPregunta] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThPregunta_ThEvaluacion_EvaluacionId] FOREIGN KEY ([EvaluacionId]) REFERENCES [ThEvaluacion] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThPasoInduccion',N'U') IS NULL
BEGIN
CREATE TABLE [ThPasoInduccion] (
    [Id] int NOT NULL IDENTITY,
    [RutaId] int NOT NULL,
    [Titulo] nvarchar(150) NOT NULL,
    [Contenido] nvarchar(max) NOT NULL,
    [RecursoUrl] nvarchar(500) NULL,
    [Pregunta] nvarchar(250) NULL,
    [RespuestaHash] nvarchar(64) NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_ThPasoInduccion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThPasoInduccion_ThRutaInduccion_RutaId] FOREIGN KEY ([RutaId]) REFERENCES [ThRutaInduccion] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThCandidato',N'U') IS NULL
BEGIN
CREATE TABLE [ThCandidato] (
    [Id] int NOT NULL IDENTITY,
    [VacanteId] int NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [Email] nvarchar(150) NOT NULL,
    [Telefono] nvarchar(30) NULL,
    [Etapa] nvarchar(30) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThCandidato] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThCandidato_ThVacante_VacanteId] FOREIGN KEY ([VacanteId]) REFERENCES [ThVacante] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThEmpleado',N'U') IS NULL
BEGIN
CREATE TABLE [ThEmpleado] (
    [Id] int NOT NULL IDENTITY,
    [UsuarioId] int NULL,
    [TipoIdentificacionId] int NOT NULL,
    [NumeroIdentificacion] nvarchar(30) NOT NULL,
    [Nombres] nvarchar(80) NOT NULL,
    [Apellidos] nvarchar(80) NOT NULL,
    [FechaNacimiento] date NULL,
    [FechaIngreso] date NOT NULL,
    [Email] nvarchar(150) NULL,
    [Telefono] nvarchar(30) NULL,
    [Direccion] nvarchar(200) NULL,
    [CargoId] int NULL,
    [DependenciaId] int NULL,
    [Activo] bit NOT NULL,
    [FechaRegistro] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThEmpleado] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThEmpleado_Dependencias_DependenciaId] FOREIGN KEY ([DependenciaId]) REFERENCES [Dependencias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThEmpleado_ThCargo_CargoId] FOREIGN KEY ([CargoId]) REFERENCES [ThCargo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThEmpleado_TiposIdentificacion_TipoIdentificacionId] FOREIGN KEY ([TipoIdentificacionId]) REFERENCES [TiposIdentificacion] ([idTipoIdentificacion]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThEmpleado_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThImportacion',N'U') IS NULL
BEGIN
CREATE TABLE [ThImportacion] (
    [Id] uniqueidentifier NOT NULL,
    [UsuarioId] int NOT NULL,
    [Sha256] nvarchar(64) NOT NULL,
    [NombreArchivo] nvarchar(180) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Confirmada] bit NOT NULL,
    [Filas] int NOT NULL,
    [DatosJson] nvarchar(max) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThImportacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThImportacion_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThMovimientoCandidato',N'U') IS NULL
BEGIN
CREATE TABLE [ThMovimientoCandidato] (
    [Id] int NOT NULL IDENTITY,
    [CandidatoId] int NOT NULL,
    [EtapaAnterior] nvarchar(30) NOT NULL,
    [EtapaNueva] nvarchar(30) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [UsuarioId] int NOT NULL,
    [Comentario] nvarchar(1000) NOT NULL,
    CONSTRAINT [PK_ThMovimientoCandidato] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThMovimientoCandidato_ThCandidato_CandidatoId] FOREIGN KEY ([CandidatoId]) REFERENCES [ThCandidato] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThMovimientoCandidato_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThAsignacionEvaluacion',N'U') IS NULL
BEGIN
CREATE TABLE [ThAsignacionEvaluacion] (
    [Id] int NOT NULL IDENTITY,
    [EvaluacionId] int NOT NULL,
    [EmpleadoId] int NOT NULL,
    [EvaluadorId] int NOT NULL,
    [Completada] datetimeoffset NULL,
    [Observacion] nvarchar(1000) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThAsignacionEvaluacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThAsignacionEvaluacion_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThAsignacionEvaluacion_ThEvaluacion_EvaluacionId] FOREIGN KEY ([EvaluacionId]) REFERENCES [ThEvaluacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThAsignacionEvaluacion_Usuarios_EvaluadorId] FOREIGN KEY ([EvaluadorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThAsignacionInduccion',N'U') IS NULL
BEGIN
CREATE TABLE [ThAsignacionInduccion] (
    [Id] int NOT NULL IDENTITY,
    [RutaId] int NOT NULL,
    [EmpleadoId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Limite] date NULL,
    [Completada] datetimeoffset NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThAsignacionInduccion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThAsignacionInduccion_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThAsignacionInduccion_ThRutaInduccion_RutaId] FOREIGN KEY ([RutaId]) REFERENCES [ThRutaInduccion] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThContrato',N'U') IS NULL
BEGIN
CREATE TABLE [ThContrato] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [Numero] nvarchar(50) NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Inicio] date NOT NULL,
    [Fin] date NULL,
    [Objeto] nvarchar(1000) NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThContrato] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThContrato_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThDocumento',N'U') IS NULL
BEGIN
CREATE TABLE [ThDocumento] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NULL,
    [CandidatoId] int NULL,
    [Titulo] nvarchar(100) NOT NULL,
    [Categoria] nvarchar(40) NOT NULL,
    [NombreOriginal] nvarchar(180) NOT NULL,
    [ClaveArchivo] nvarchar(80) NOT NULL,
    [TipoContenido] nvarchar(100) NOT NULL,
    [Sha256] nvarchar(64) NOT NULL,
    [Longitud] bigint NOT NULL,
    [SubidoPorId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Revision] nvarchar(500) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThDocumento] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThDocumento_Propietario] CHECK (([EmpleadoId] IS NOT NULL AND [CandidatoId] IS NULL) OR ([EmpleadoId] IS NULL AND [CandidatoId] IS NOT NULL)),
    CONSTRAINT [FK_ThDocumento_ThCandidato_CandidatoId] FOREIGN KEY ([CandidatoId]) REFERENCES [ThCandidato] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThDocumento_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThDocumento_Usuarios_SubidoPorId] FOREIGN KEY ([SubidoPorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThPostulacion',N'U') IS NULL
BEGIN
CREATE TABLE [ThPostulacion] (
    [Id] int NOT NULL IDENTITY,
    [EleccionId] int NOT NULL,
    [EmpleadoId] int NOT NULL,
    [Presentacion] nvarchar(500) NULL,
    CONSTRAINT [PK_ThPostulacion] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_ThPostulacion_EleccionId_Id] UNIQUE ([EleccionId], [Id]),
    CONSTRAINT [FK_ThPostulacion_ThEleccion_EleccionId] FOREIGN KEY ([EleccionId]) REFERENCES [ThEleccion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThPostulacion_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThTurno',N'U') IS NULL
BEGIN
CREATE TABLE [ThTurno] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [Inicio] datetimeoffset NOT NULL,
    [Fin] datetimeoffset NOT NULL,
    [DescansoMinutos] int NOT NULL,
    [Tipo] nvarchar(40) NOT NULL,
    [Nota] nvarchar(300) NULL,
    [Anulado] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThTurno] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThTurno_Fechas] CHECK ([Fin]>[Inicio] AND [DescansoMinutos]>=0),
    CONSTRAINT [FK_ThTurno_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThVencimiento',N'U') IS NULL
BEGIN
CREATE TABLE [ThVencimiento] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [FechaVencimiento] date NOT NULL,
    [DiasAnticipacion] int NOT NULL,
    [Observacion] nvarchar(1000) NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThVencimiento] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThVencimiento_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThAusencia',N'U') IS NULL
BEGIN
CREATE TABLE [ThAusencia] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [MotivoId] int NOT NULL,
    [Inicio] datetimeoffset NOT NULL,
    [Fin] datetimeoffset NOT NULL,
    [Horas] decimal(12,2) NOT NULL,
    [Observacion] nvarchar(500) NULL,
    [Estado] nvarchar(30) NOT NULL,
    [ImportacionId] uniqueidentifier NULL,
    [RegistradoPorId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThAusencia] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThAusencia_Fechas] CHECK ([Fin]>[Inicio]),
    CONSTRAINT [CK_ThAusencia_Horas] CHECK ([Horas]>0),
    CONSTRAINT [FK_ThAusencia_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThAusencia_ThImportacion_ImportacionId] FOREIGN KEY ([ImportacionId]) REFERENCES [ThImportacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThAusencia_ThMotivoAusencia_MotivoId] FOREIGN KEY ([MotivoId]) REFERENCES [ThMotivoAusencia] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThAusencia_Usuarios_RegistradoPorId] FOREIGN KEY ([RegistradoPorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThRespuestaEvaluacion',N'U') IS NULL
BEGIN
CREATE TABLE [ThRespuestaEvaluacion] (
    [Id] int NOT NULL IDENTITY,
    [AsignacionId] int NOT NULL,
    [PreguntaId] int NOT NULL,
    [Puntaje] int NOT NULL,
    CONSTRAINT [PK_ThRespuestaEvaluacion] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ThRespuesta_Puntaje] CHECK ([Puntaje] BETWEEN 1 AND 5),
    CONSTRAINT [FK_ThRespuestaEvaluacion_ThAsignacionEvaluacion_AsignacionId] FOREIGN KEY ([AsignacionId]) REFERENCES [ThAsignacionEvaluacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThRespuestaEvaluacion_ThPregunta_PreguntaId] FOREIGN KEY ([PreguntaId]) REFERENCES [ThPregunta] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThProgresoInduccion',N'U') IS NULL
BEGIN
CREATE TABLE [ThProgresoInduccion] (
    [Id] int NOT NULL IDENTITY,
    [AsignacionId] int NOT NULL,
    [PasoId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThProgresoInduccion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThProgresoInduccion_ThAsignacionInduccion_AsignacionId] FOREIGN KEY ([AsignacionId]) REFERENCES [ThAsignacionInduccion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThProgresoInduccion_ThPasoInduccion_PasoId] FOREIGN KEY ([PasoId]) REFERENCES [ThPasoInduccion] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThSolicitudDocumento',N'U') IS NULL
BEGIN
CREATE TABLE [ThSolicitudDocumento] (
    [Id] int NOT NULL IDENTITY,
    [EmpleadoId] int NOT NULL,
    [Tipo] nvarchar(100) NOT NULL,
    [Detalle] nvarchar(500) NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Estado] nvarchar(20) NOT NULL,
    [DocumentoId] int NULL,
    [Respuesta] nvarchar(500) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_ThSolicitudDocumento] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThSolicitudDocumento_ThDocumento_DocumentoId] FOREIGN KEY ([DocumentoId]) REFERENCES [ThDocumento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThSolicitudDocumento_ThEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.ThVoto',N'U') IS NULL
BEGIN
CREATE TABLE [ThVoto] (
    [Id] int NOT NULL IDENTITY,
    [EleccionId] int NOT NULL,
    [VotanteId] int NOT NULL,
    [CandidatoId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ThVoto] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThVoto_ThEleccion_EleccionId] FOREIGN KEY ([EleccionId]) REFERENCES [ThEleccion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThVoto_ThEmpleado_VotanteId] FOREIGN KEY ([VotanteId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ThVoto_ThPostulacion_EleccionId_CandidatoId] FOREIGN KEY ([EleccionId], [CandidatoId]) REFERENCES [ThPostulacion] ([EleccionId], [Id]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAsignacionEvaluacion') AND name=N'IX_ThAsignacionEvaluacion_EmpleadoId')
CREATE INDEX [IX_ThAsignacionEvaluacion_EmpleadoId] ON [ThAsignacionEvaluacion] ([EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAsignacionEvaluacion') AND name=N'IX_ThAsignacionEvaluacion_EvaluacionId_EmpleadoId')
CREATE UNIQUE INDEX [IX_ThAsignacionEvaluacion_EvaluacionId_EmpleadoId] ON [ThAsignacionEvaluacion] ([EvaluacionId], [EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAsignacionEvaluacion') AND name=N'IX_ThAsignacionEvaluacion_EvaluadorId')
CREATE INDEX [IX_ThAsignacionEvaluacion_EvaluadorId] ON [ThAsignacionEvaluacion] ([EvaluadorId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAsignacionInduccion') AND name=N'IX_ThAsignacionInduccion_EmpleadoId')
CREATE INDEX [IX_ThAsignacionInduccion_EmpleadoId] ON [ThAsignacionInduccion] ([EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAsignacionInduccion') AND name=N'IX_ThAsignacionInduccion_RutaId_EmpleadoId')
CREATE UNIQUE INDEX [IX_ThAsignacionInduccion_RutaId_EmpleadoId] ON [ThAsignacionInduccion] ([RutaId], [EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAusencia') AND name=N'IX_ThAusencia_EmpleadoId_Inicio_Fin')
CREATE INDEX [IX_ThAusencia_EmpleadoId_Inicio_Fin] ON [ThAusencia] ([EmpleadoId], [Inicio], [Fin]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAusencia') AND name=N'IX_ThAusencia_ImportacionId')
CREATE INDEX [IX_ThAusencia_ImportacionId] ON [ThAusencia] ([ImportacionId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAusencia') AND name=N'IX_ThAusencia_MotivoId')
CREATE INDEX [IX_ThAusencia_MotivoId] ON [ThAusencia] ([MotivoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAusencia') AND name=N'IX_ThAusencia_RegistradoPorId')
CREATE INDEX [IX_ThAusencia_RegistradoPorId] ON [ThAusencia] ([RegistradoPorId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThCandidato') AND name=N'IX_ThCandidato_VacanteId_Email')
CREATE UNIQUE INDEX [IX_ThCandidato_VacanteId_Email] ON [ThCandidato] ([VacanteId], [Email]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThCargo') AND name=N'IX_ThCargo_Codigo')
CREATE UNIQUE INDEX [IX_ThCargo_Codigo] ON [ThCargo] ([Codigo]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThContrato') AND name=N'IX_ThContrato_EmpleadoId_Inicio_Fin')
CREATE INDEX [IX_ThContrato_EmpleadoId_Inicio_Fin] ON [ThContrato] ([EmpleadoId], [Inicio], [Fin]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThContrato') AND name=N'IX_ThContrato_Numero')
CREATE UNIQUE INDEX [IX_ThContrato_Numero] ON [ThContrato] ([Numero]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThDocumento') AND name=N'IX_ThDocumento_CandidatoId')
CREATE INDEX [IX_ThDocumento_CandidatoId] ON [ThDocumento] ([CandidatoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThDocumento') AND name=N'IX_ThDocumento_EmpleadoId')
CREATE INDEX [IX_ThDocumento_EmpleadoId] ON [ThDocumento] ([EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThDocumento') AND name=N'IX_ThDocumento_SubidoPorId')
CREATE INDEX [IX_ThDocumento_SubidoPorId] ON [ThDocumento] ([SubidoPorId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThEmpleado') AND name=N'IX_ThEmpleado_CargoId')
CREATE INDEX [IX_ThEmpleado_CargoId] ON [ThEmpleado] ([CargoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThEmpleado') AND name=N'IX_ThEmpleado_DependenciaId')
CREATE INDEX [IX_ThEmpleado_DependenciaId] ON [ThEmpleado] ([DependenciaId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThEmpleado') AND name=N'IX_ThEmpleado_TipoIdentificacionId_NumeroIdentificacion')
CREATE UNIQUE INDEX [IX_ThEmpleado_TipoIdentificacionId_NumeroIdentificacion] ON [ThEmpleado] ([TipoIdentificacionId], [NumeroIdentificacion]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThEmpleado') AND name=N'IX_ThEmpleado_UsuarioId')
CREATE UNIQUE INDEX [IX_ThEmpleado_UsuarioId] ON [ThEmpleado] ([UsuarioId]) WHERE [UsuarioId] IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThImportacion') AND name=N'IX_ThImportacion_Sha256')
CREATE UNIQUE INDEX [IX_ThImportacion_Sha256] ON [ThImportacion] ([Sha256]) WHERE [Confirmada]=1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThImportacion') AND name=N'IX_ThImportacion_UsuarioId')
CREATE INDEX [IX_ThImportacion_UsuarioId] ON [ThImportacion] ([UsuarioId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThMotivoAusencia') AND name=N'IX_ThMotivoAusencia_Codigo')
CREATE UNIQUE INDEX [IX_ThMotivoAusencia_Codigo] ON [ThMotivoAusencia] ([Codigo]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThMovimientoCandidato') AND name=N'IX_ThMovimientoCandidato_CandidatoId')
CREATE INDEX [IX_ThMovimientoCandidato_CandidatoId] ON [ThMovimientoCandidato] ([CandidatoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThMovimientoCandidato') AND name=N'IX_ThMovimientoCandidato_UsuarioId')
CREATE INDEX [IX_ThMovimientoCandidato_UsuarioId] ON [ThMovimientoCandidato] ([UsuarioId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThPasoInduccion') AND name=N'IX_ThPasoInduccion_RutaId_Orden')
CREATE UNIQUE INDEX [IX_ThPasoInduccion_RutaId_Orden] ON [ThPasoInduccion] ([RutaId], [Orden]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThPostulacion') AND name=N'IX_ThPostulacion_EleccionId_EmpleadoId')
CREATE UNIQUE INDEX [IX_ThPostulacion_EleccionId_EmpleadoId] ON [ThPostulacion] ([EleccionId], [EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThPostulacion') AND name=N'IX_ThPostulacion_EmpleadoId')
CREATE INDEX [IX_ThPostulacion_EmpleadoId] ON [ThPostulacion] ([EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThPregunta') AND name=N'IX_ThPregunta_EvaluacionId')
CREATE INDEX [IX_ThPregunta_EvaluacionId] ON [ThPregunta] ([EvaluacionId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThProgresoInduccion') AND name=N'IX_ThProgresoInduccion_AsignacionId_PasoId')
CREATE UNIQUE INDEX [IX_ThProgresoInduccion_AsignacionId_PasoId] ON [ThProgresoInduccion] ([AsignacionId], [PasoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThProgresoInduccion') AND name=N'IX_ThProgresoInduccion_PasoId')
CREATE INDEX [IX_ThProgresoInduccion_PasoId] ON [ThProgresoInduccion] ([PasoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThRespuestaEvaluacion') AND name=N'IX_ThRespuestaEvaluacion_AsignacionId_PreguntaId')
CREATE UNIQUE INDEX [IX_ThRespuestaEvaluacion_AsignacionId_PreguntaId] ON [ThRespuestaEvaluacion] ([AsignacionId], [PreguntaId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThRespuestaEvaluacion') AND name=N'IX_ThRespuestaEvaluacion_PreguntaId')
CREATE INDEX [IX_ThRespuestaEvaluacion_PreguntaId] ON [ThRespuestaEvaluacion] ([PreguntaId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThSolicitudDocumento') AND name=N'IX_ThSolicitudDocumento_DocumentoId')
CREATE INDEX [IX_ThSolicitudDocumento_DocumentoId] ON [ThSolicitudDocumento] ([DocumentoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThSolicitudDocumento') AND name=N'IX_ThSolicitudDocumento_EmpleadoId')
CREATE INDEX [IX_ThSolicitudDocumento_EmpleadoId] ON [ThSolicitudDocumento] ([EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThTurno') AND name=N'IX_ThTurno_EmpleadoId_Inicio_Fin')
CREATE INDEX [IX_ThTurno_EmpleadoId_Inicio_Fin] ON [ThTurno] ([EmpleadoId], [Inicio], [Fin]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThVacante') AND name=N'IX_ThVacante_CargoId')
CREATE INDEX [IX_ThVacante_CargoId] ON [ThVacante] ([CargoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThVencimiento') AND name=N'IX_ThVencimiento_EmpleadoId')
CREATE INDEX [IX_ThVencimiento_EmpleadoId] ON [ThVencimiento] ([EmpleadoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThVoto') AND name=N'IX_ThVoto_EleccionId_CandidatoId')
CREATE INDEX [IX_ThVoto_EleccionId_CandidatoId] ON [ThVoto] ([EleccionId], [CandidatoId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThVoto') AND name=N'IX_ThVoto_EleccionId_VotanteId')
CREATE UNIQUE INDEX [IX_ThVoto_EleccionId_VotanteId] ON [ThVoto] ([EleccionId], [VotanteId]);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThVoto') AND name=N'IX_ThVoto_VotanteId')
CREATE INDEX [IX_ThVoto_VotanteId] ON [ThVoto] ([VotanteId]);
IF COL_LENGTH('dbo.NavInstitucion','CodigoPrestador') IS NULL ALTER TABLE dbo.NavInstitucion ADD [CodigoPrestador] nvarchar(30) NULL;
IF COL_LENGTH('dbo.NavInstitucion','Nit') IS NULL ALTER TABLE dbo.NavInstitucion ADD [Nit] nvarchar(30) NULL;
IF COL_LENGTH('dbo.NavInstitucion','Direccion') IS NULL ALTER TABLE dbo.NavInstitucion ADD [Direccion] nvarchar(200) NULL;
IF COL_LENGTH('dbo.NavInstitucion','Telefono') IS NULL ALTER TABLE dbo.NavInstitucion ADD [Telefono] nvarchar(40) NULL;
IF COL_LENGTH('dbo.NavInstitucion','Web') IS NULL ALTER TABLE dbo.NavInstitucion ADD [Web] nvarchar(200) NULL;
IF COL_LENGTH('dbo.NavInstitucion','Email') IS NULL ALTER TABLE dbo.NavInstitucion ADD [Email] nvarchar(150) NULL;
