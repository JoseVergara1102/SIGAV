SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.AfCierreAnual',N'U') IS NULL BEGIN
CREATE TABLE [AfCierreAnual] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Anio] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [UsuarioId] int NOT NULL,
    [Observacion] nvarchar(2000) NOT NULL,
    [Html] nvarchar(max) NOT NULL,
    [Sha256] nvarchar(64) NOT NULL,
    CONSTRAINT [PK_AfCierreAnual] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfCierreAnual_Anio] CHECK ([Anio] BETWEEN 1900 AND 2100),
    CONSTRAINT [FK_AfCierreAnual_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfCierreAnual_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfPropuestaRenovacion',N'U') IS NULL BEGIN
CREATE TABLE [AfPropuestaRenovacion] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Anio] int NOT NULL,
    [Reemplazo] nvarchar(200) NOT NULL,
    [Justificacion] nvarchar(2000) NOT NULL,
    [Prioridad] nvarchar(20) NOT NULL,
    [Presupuesto] decimal(18,2) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [SolicitanteId] int NOT NULL,
    [Estado] nvarchar(20) NOT NULL,
    [AprobadorId] int NULL,
    [Decision] datetimeoffset NULL,
    [Observacion] nvarchar(2000) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfPropuestaRenovacion] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfPropuestaRenovacion_Valores] CHECK ([Presupuesto]>0 AND [Anio] BETWEEN 1900 AND 2100 AND [Estado] IN ('Pendiente','Aprobada','Rechazada') AND [Prioridad] IN ('Alta','Media','Baja')),
    CONSTRAINT [FK_AfPropuestaRenovacion_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfPropuestaRenovacion_Usuarios_AprobadorId] FOREIGN KEY ([AprobadorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfPropuestaRenovacion_Usuarios_SolicitanteId] FOREIGN KEY ([SolicitanteId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfVerificacionSoftware',N'U') IS NULL BEGIN
CREATE TABLE [AfVerificacionSoftware] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [UsuarioId] int NOT NULL,
    [VersionSistema] nvarchar(200) NOT NULL,
    [Antivirus] nvarchar(200) NOT NULL,
    [FechaFirmas] date NOT NULL,
    [AntivirusActualizado] bit NOT NULL,
    [ParchesPendientes] bit NOT NULL,
    [Aplicaciones] nvarchar(2000) NOT NULL,
    [Observacion] nvarchar(2000) NOT NULL,
    CONSTRAINT [PK_AfVerificacionSoftware] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfVerificacionSoftware_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfVerificacionSoftware_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfActividadPlanSistemas',N'U') IS NULL BEGIN
CREATE TABLE [AfActividadPlanSistemas] (
    [Id] int NOT NULL IDENTITY,
    [Anio] int NOT NULL,
    [Codigo] nvarchar(60) NOT NULL,
    [GestionId] int NOT NULL,
    [Indicador] nvarchar(1000) NOT NULL,
    [Meta] nvarchar(1000) NOT NULL,
    [Entregable] nvarchar(2000) NOT NULL,
    [Apoyo] nvarchar(1000) NOT NULL,
    [Recursos] nvarchar(1000) NOT NULL,
    [Modulo] nvarchar(80) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfActividadPlanSistemas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfActividadPlanSistemas_AfGestionInformacion_GestionId] FOREIGN KEY ([GestionId]) REFERENCES [AfGestionInformacion] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfAceptacionMovimiento',N'U') IS NULL BEGIN
CREATE TABLE [AfAceptacionMovimiento] (
    [Id] int NOT NULL IDENTITY,
    [MovimientoId] int NOT NULL,
    [UsuarioDestinatarioId] int NOT NULL,
    [RespondidoPorId] int NULL,
    [Creada] datetimeoffset NOT NULL,
    [Respondida] datetimeoffset NULL,
    [Estado] nvarchar(20) NOT NULL,
    [DetalleJson] nvarchar(max) NOT NULL,
    [Observacion] nvarchar(2000) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfAceptacionMovimiento] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfAceptacionMovimiento_Estado] CHECK ([Estado] IN ('Pendiente','Aceptada','Rechazada')),
    CONSTRAINT [FK_AfAceptacionMovimiento_AfMovimiento_MovimientoId] FOREIGN KEY ([MovimientoId]) REFERENCES [AfMovimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfAceptacionMovimiento_Usuarios_RespondidoPorId] FOREIGN KEY ([RespondidoPorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfAceptacionMovimiento_Usuarios_UsuarioDestinatarioId] FOREIGN KEY ([UsuarioDestinatarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfEvidenciaOrden',N'U') IS NULL BEGIN
CREATE TABLE [AfEvidenciaOrden] (
    [Id] int NOT NULL IDENTITY,
    [OrdenId] int NOT NULL,
    [AdjuntoId] int NOT NULL,
    [Fase] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_AfEvidenciaOrden] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfEvidenciaOrden_Fase] CHECK ([Fase] IN ('Antes','Despues','Informe')),
    CONSTRAINT [FK_AfEvidenciaOrden_AfAdjunto_AdjuntoId] FOREIGN KEY ([AdjuntoId]) REFERENCES [AfAdjunto] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfEvidenciaOrden_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfRevisionOrden',N'U') IS NULL BEGIN
CREATE TABLE [AfRevisionOrden] (
    [Id] int NOT NULL IDENTITY,
    [OrdenId] int NOT NULL,
    [Entregada] datetimeoffset NOT NULL,
    [EntregadoPorId] int NOT NULL,
    [Estado] nvarchar(20) NOT NULL,
    [Revisada] datetimeoffset NULL,
    [RevisadoPorId] int NULL,
    [Observacion] nvarchar(2000) NOT NULL,
    [InformeJson] nvarchar(max) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfRevisionOrden] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfRevisionOrden_Estado] CHECK ([Estado] IN ('Pendiente','Aprobada','Devuelta')),
    CONSTRAINT [FK_AfRevisionOrden_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfRevisionOrden_Usuarios_EntregadoPorId] FOREIGN KEY ([EntregadoPorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfRevisionOrden_Usuarios_RevisadoPorId] FOREIGN KEY ([RevisadoPorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfVinculoTicket',N'U') IS NULL BEGIN
CREATE TABLE [AfVinculoTicket] (
    [Id] int NOT NULL IDENTITY,
    [TicketId] int NOT NULL,
    [EquipoId] int NOT NULL,
    [OrdenId] int NULL,
    [UsuarioId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfVinculoTicket] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfVinculoTicket_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfVinculoTicket_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfVinculoTicket_TkTicket_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [TkTicket] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfVinculoTicket_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfAceptacionMovimiento') AND name=N'IX_AfAceptacionMovimiento_MovimientoId') BEGIN
CREATE UNIQUE INDEX [IX_AfAceptacionMovimiento_MovimientoId] ON [AfAceptacionMovimiento] ([MovimientoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfAceptacionMovimiento') AND name=N'IX_AfAceptacionMovimiento_RespondidoPorId') BEGIN
CREATE INDEX [IX_AfAceptacionMovimiento_RespondidoPorId] ON [AfAceptacionMovimiento] ([RespondidoPorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfAceptacionMovimiento') AND name=N'IX_AfAceptacionMovimiento_UsuarioDestinatarioId') BEGIN
CREATE INDEX [IX_AfAceptacionMovimiento_UsuarioDestinatarioId] ON [AfAceptacionMovimiento] ([UsuarioDestinatarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfActividadPlanSistemas') AND name=N'IX_AfActividadPlanSistemas_Anio_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfActividadPlanSistemas_Anio_Codigo] ON [AfActividadPlanSistemas] ([Anio], [Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfActividadPlanSistemas') AND name=N'IX_AfActividadPlanSistemas_GestionId') BEGIN
CREATE UNIQUE INDEX [IX_AfActividadPlanSistemas_GestionId] ON [AfActividadPlanSistemas] ([GestionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCierreAnual') AND name=N'IX_AfCierreAnual_EquipoId_Anio') BEGIN
CREATE UNIQUE INDEX [IX_AfCierreAnual_EquipoId_Anio] ON [AfCierreAnual] ([EquipoId], [Anio]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCierreAnual') AND name=N'IX_AfCierreAnual_UsuarioId') BEGIN
CREATE INDEX [IX_AfCierreAnual_UsuarioId] ON [AfCierreAnual] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEvidenciaOrden') AND name=N'IX_AfEvidenciaOrden_AdjuntoId') BEGIN
CREATE UNIQUE INDEX [IX_AfEvidenciaOrden_AdjuntoId] ON [AfEvidenciaOrden] ([AdjuntoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEvidenciaOrden') AND name=N'IX_AfEvidenciaOrden_OrdenId') BEGIN
CREATE INDEX [IX_AfEvidenciaOrden_OrdenId] ON [AfEvidenciaOrden] ([OrdenId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfPropuestaRenovacion') AND name=N'IX_AfPropuestaRenovacion_AprobadorId') BEGIN
CREATE INDEX [IX_AfPropuestaRenovacion_AprobadorId] ON [AfPropuestaRenovacion] ([AprobadorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfPropuestaRenovacion') AND name=N'IX_AfPropuestaRenovacion_EquipoId_Anio') BEGIN
CREATE UNIQUE INDEX [IX_AfPropuestaRenovacion_EquipoId_Anio] ON [AfPropuestaRenovacion] ([EquipoId], [Anio]) WHERE [Estado]='Pendiente';
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfPropuestaRenovacion') AND name=N'IX_AfPropuestaRenovacion_SolicitanteId') BEGIN
CREATE INDEX [IX_AfPropuestaRenovacion_SolicitanteId] ON [AfPropuestaRenovacion] ([SolicitanteId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfRevisionOrden') AND name=N'IX_AfRevisionOrden_EntregadoPorId') BEGIN
CREATE INDEX [IX_AfRevisionOrden_EntregadoPorId] ON [AfRevisionOrden] ([EntregadoPorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfRevisionOrden') AND name=N'IX_AfRevisionOrden_RevisadoPorId') BEGIN
CREATE INDEX [IX_AfRevisionOrden_RevisadoPorId] ON [AfRevisionOrden] ([RevisadoPorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfRevisionOrden') AND name=N'UX_AfRevisionOrden_Pendiente') BEGIN
CREATE UNIQUE INDEX [UX_AfRevisionOrden_Pendiente] ON [AfRevisionOrden] ([OrdenId]) WHERE [Estado]='Pendiente';
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfVerificacionSoftware') AND name=N'IX_AfVerificacionSoftware_EquipoId') BEGIN
CREATE INDEX [IX_AfVerificacionSoftware_EquipoId] ON [AfVerificacionSoftware] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfVerificacionSoftware') AND name=N'IX_AfVerificacionSoftware_UsuarioId') BEGIN
CREATE INDEX [IX_AfVerificacionSoftware_UsuarioId] ON [AfVerificacionSoftware] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfVinculoTicket') AND name=N'IX_AfVinculoTicket_EquipoId') BEGIN
CREATE INDEX [IX_AfVinculoTicket_EquipoId] ON [AfVinculoTicket] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfVinculoTicket') AND name=N'IX_AfVinculoTicket_OrdenId') BEGIN
CREATE INDEX [IX_AfVinculoTicket_OrdenId] ON [AfVinculoTicket] ([OrdenId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfVinculoTicket') AND name=N'IX_AfVinculoTicket_TicketId') BEGIN
CREATE UNIQUE INDEX [IX_AfVinculoTicket_TicketId] ON [AfVinculoTicket] ([TicketId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfVinculoTicket') AND name=N'IX_AfVinculoTicket_UsuarioId') BEGIN
CREATE INDEX [IX_AfVinculoTicket_UsuarioId] ON [AfVinculoTicket] ([UsuarioId]);
END;
