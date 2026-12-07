-- Esquema aditivo de Activo Fijo / Sistemas. Generado desde el modelo EF.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.AfCategoria',N'U') IS NULL BEGIN
CREATE TABLE [AfCategoria] (
    [Id] int NOT NULL IDENTITY,
    [Especialidad] nvarchar(30) NOT NULL DEFAULT N'Sistemas',
    [Nombre] nvarchar(100) NOT NULL,
    [Activa] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfCategoria] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.AfProveedor',N'U') IS NULL BEGIN
CREATE TABLE [AfProveedor] (
    [Id] int NOT NULL IDENTITY,
    [Especialidad] nvarchar(30) NOT NULL DEFAULT N'Sistemas',
    [Nit] nvarchar(30) NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [Contacto] nvarchar(100) NULL,
    [Telefono] nvarchar(40) NULL,
    [Email] nvarchar(150) NULL,
    [Direccion] nvarchar(200) NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfProveedor] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.AfRepuesto',N'U') IS NULL BEGIN
CREATE TABLE [AfRepuesto] (
    [Id] int NOT NULL IDENTITY,
    [Especialidad] nvarchar(30) NOT NULL,
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [Unidad] nvarchar(40) NOT NULL,
    [Existencia] decimal(18,2) NOT NULL,
    [Minimo] decimal(18,2) NOT NULL,
    [CostoPromedio] decimal(18,2) NOT NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfRepuesto] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfRepuesto_Valores] CHECK ([Existencia]>=0 AND [Minimo]>=0 AND [CostoPromedio]>=0)
);
END;
IF OBJECT_ID(N'dbo.AfContratoServicio',N'U') IS NULL BEGIN
CREATE TABLE [AfContratoServicio] (
    [Id] int NOT NULL IDENTITY,
    [Especialidad] nvarchar(30) NOT NULL,
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [ProveedorId] int NOT NULL,
    [Inicio] date NOT NULL,
    [Fin] date NOT NULL,
    [Valor] decimal(18,2) NOT NULL,
    [Activo] bit NOT NULL,
    [Cobertura] nvarchar(2000) NOT NULL,
    [Contacto] nvarchar(150) NULL,
    [ClaveArchivo] nvarchar(80) NULL,
    [NombreArchivo] nvarchar(180) NULL,
    [TipoArchivo] nvarchar(100) NULL,
    [Sha256] nvarchar(64) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfContratoServicio] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfContratoServicio_AfProveedor_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [AfProveedor] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfLicencia',N'U') IS NULL BEGIN
CREATE TABLE [AfLicencia] (
    [Id] int NOT NULL IDENTITY,
    [Producto] nvarchar(150) NOT NULL,
    [VersionProducto] nvarchar(100) NULL,
    [Fabricante] nvarchar(100) NULL,
    [Referencia] nvarchar(100) NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Cupos] int NOT NULL,
    [Inicio] date NOT NULL,
    [Vence] date NULL,
    [ProveedorId] int NULL,
    [Observaciones] nvarchar(2000) NULL,
    [Activa] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfLicencia] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfLicencia_Cupos] CHECK ([Cupos]>=0),
    CONSTRAINT [FK_AfLicencia_AfProveedor_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [AfProveedor] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfUbicacion',N'U') IS NULL BEGIN
CREATE TABLE [AfUbicacion] (
    [Id] int NOT NULL IDENTITY,
    [Especialidad] nvarchar(30) NOT NULL DEFAULT N'Sistemas',
    [DependenciaId] int NOT NULL,
    [Nombre] nvarchar(120) NOT NULL,
    [Activa] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfUbicacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfUbicacion_Dependencias_DependenciaId] FOREIGN KEY ([DependenciaId]) REFERENCES [Dependencias] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfImportacion',N'U') IS NULL BEGIN
CREATE TABLE [AfImportacion] (
    [Id] uniqueidentifier NOT NULL,
    [Especialidad] nvarchar(30) NOT NULL DEFAULT N'Sistemas',
    [UsuarioId] int NOT NULL,
    [Sha256] nvarchar(64) NOT NULL,
    [Archivo] nvarchar(180) NOT NULL,
    [DatosJson] nvarchar(max) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Confirmada] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfImportacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfImportacion_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfInventario',N'U') IS NULL BEGIN
CREATE TABLE [AfInventario] (
    [Id] int NOT NULL IDENTITY,
    [Especialidad] nvarchar(30) NOT NULL DEFAULT N'Sistemas',
    [Nombre] nvarchar(150) NOT NULL,
    [Fecha] date NOT NULL,
    [UbicacionId] int NULL,
    [Estado] nvarchar(30) NOT NULL,
    [UsuarioId] int NOT NULL,
    [Cierre] datetimeoffset NULL,
    [Observaciones] nvarchar(2000) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfInventario] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfInventario_AfUbicacion_UbicacionId] FOREIGN KEY ([UbicacionId]) REFERENCES [AfUbicacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfInventario_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfEquipo',N'U') IS NULL BEGIN
CREATE TABLE [AfEquipo] (
    [Id] int NOT NULL IDENTITY,
    [Activo] bit NOT NULL DEFAULT CAST(1 AS bit),
    [Codigo] nvarchar(30) NOT NULL,
    [CodigoAnterior] nvarchar(50) NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [CategoriaId] int NOT NULL,
    [Marca] nvarchar(80) NOT NULL,
    [Modelo] nvarchar(100) NOT NULL,
    [Serie] nvarchar(100) NULL,
    [Hostname] nvarchar(100) NULL,
    [Dominio] nvarchar(150) NULL,
    [Ip] nvarchar(45) NULL,
    [Mac] nvarchar(32) NULL,
    [SistemaOperativo] nvarchar(150) NULL,
    [Procesador] nvarchar(150) NULL,
    [RamGb] int NOT NULL,
    [AlmacenamientoGb] int NOT NULL,
    [TipoAlmacenamiento] nvarchar(40) NULL,
    [VersionBios] nvarchar(100) NULL,
    [Virtual] bit NOT NULL,
    [Condicion] nvarchar(30) NOT NULL,
    [Criticidad] nvarchar(30) NOT NULL,
    [Propiedad] nvarchar(30) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [UbicacionId] int NOT NULL,
    [ResponsableId] int NULL,
    [ProveedorId] int NULL,
    [FechaCompra] date NULL,
    [PuestaServicio] date NULL,
    [GarantiaHasta] date NULL,
    [Costo] decimal(18,2) NOT NULL,
    [ValorResidual] decimal(18,2) NOT NULL,
    [VidaUtilMeses] int NOT NULL,
    [Factura] nvarchar(100) NULL,
    [ContratoCompra] nvarchar(100) NULL,
    [Observaciones] nvarchar(3000) NULL,
    [FechaRegistro] datetimeoffset NOT NULL,
    [Actualizado] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    [Especialidad] nvarchar(30) NOT NULL DEFAULT N'Sistemas',
    [UsoPrevisto] nvarchar(200) NULL,
    [RegistroSanitario] nvarchar(100) NULL,
    [RiesgoDispositivo] nvarchar(30) NOT NULL,
    [SoporteVital] bit NOT NULL,
    [RequiereCalibracion] bit NOT NULL,
    [FuenteEnergia] nvarchar(100) NULL,
    [Potencia] nvarchar(80) NULL,
    [Capacidad] nvarchar(100) NULL,
    [RangoMedicion] nvarchar(100) NULL,
    [LocalizacionTecnica] nvarchar(200) NULL,
    [RequisitosInstalacion] nvarchar(500) NULL,
    [ManualReferencia] nvarchar(200) NULL,
    [FechaFabricacion] date NULL,
    CONSTRAINT [PK_AfEquipo] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfEquipo_Valores] CHECK ([Costo]>=0 AND [ValorResidual]>=0 AND [ValorResidual]<=[Costo] AND [VidaUtilMeses] BETWEEN 1 AND 600 AND [RamGb]>=0 AND [AlmacenamientoGb]>=0),
    CONSTRAINT [FK_AfEquipo_AfCategoria_CategoriaId] FOREIGN KEY ([CategoriaId]) REFERENCES [AfCategoria] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfEquipo_AfProveedor_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [AfProveedor] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfEquipo_AfUbicacion_UbicacionId] FOREIGN KEY ([UbicacionId]) REFERENCES [AfUbicacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfEquipo_ThEmpleado_ResponsableId] FOREIGN KEY ([ResponsableId]) REFERENCES [ThEmpleado] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfAdjunto',N'U') IS NULL BEGIN
CREATE TABLE [AfAdjunto] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Categoria] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(180) NOT NULL,
    [Clave] nvarchar(80) NOT NULL,
    [TipoContenido] nvarchar(100) NOT NULL,
    [Sha256] nvarchar(64) NOT NULL,
    [Longitud] bigint NOT NULL,
    [Anulado] bit NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [UsuarioId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfAdjunto] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfAdjunto_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfAdjunto_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfBaja',N'U') IS NULL BEGIN
CREATE TABLE [AfBaja] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Motivo] nvarchar(1000) NOT NULL,
    [ConceptoTecnico] nvarchar(2000) NOT NULL,
    [Disposicion] nvarchar(500) NOT NULL,
    [SaneamientoDatos] nvarchar(1000) NULL,
    [ValorRecuperacion] decimal(18,2) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [SolicitanteId] int NOT NULL,
    [AprobadorId] int NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Resolucion] datetimeoffset NULL,
    [Observacion] nvarchar(1000) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfBaja] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfBaja_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfBaja_Usuarios_AprobadorId] FOREIGN KEY ([AprobadorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfBaja_Usuarios_SolicitanteId] FOREIGN KEY ([SolicitanteId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfCapacitacionTecnica',N'U') IS NULL BEGIN
CREATE TABLE [AfCapacitacionTecnica] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Titulo] nvarchar(200) NOT NULL,
    [Fecha] date NOT NULL,
    [Instructor] nvarchar(150) NOT NULL,
    [Participantes] nvarchar(2000) NOT NULL,
    [Contenido] nvarchar(2000) NOT NULL,
    [Evidencia] nvarchar(500) NULL,
    [UsuarioId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfCapacitacionTecnica] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfCapacitacionTecnica_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfCapacitacionTecnica_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfCoberturaContrato',N'U') IS NULL BEGIN
CREATE TABLE [AfCoberturaContrato] (
    [Id] int NOT NULL IDENTITY,
    [ContratoId] int NOT NULL,
    [EquipoId] int NOT NULL,
    [Fecha] date NOT NULL,
    [Activa] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfCoberturaContrato] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfCoberturaContrato_AfContratoServicio_ContratoId] FOREIGN KEY ([ContratoId]) REFERENCES [AfContratoServicio] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfCoberturaContrato_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfComponente',N'U') IS NULL BEGIN
CREATE TABLE [AfComponente] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Tipo] nvarchar(100) NOT NULL,
    [Descripcion] nvarchar(150) NOT NULL,
    [Serie] nvarchar(100) NULL,
    [Observacion] nvarchar(500) NULL,
    [Retirado] bit NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfComponente] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfComponente_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfConteo',N'U') IS NULL BEGIN
CREATE TABLE [AfConteo] (
    [Id] int NOT NULL IDENTITY,
    [InventarioId] int NOT NULL,
    [EquipoId] int NOT NULL,
    [UbicacionEsperadaId] int NOT NULL,
    [CustodioEsperado] nvarchar(200) NULL,
    [UbicacionEncontradaId] int NULL,
    [Resultado] nvarchar(30) NOT NULL,
    [Condicion] nvarchar(30) NULL,
    [Observacion] nvarchar(1000) NULL,
    [Verificado] datetimeoffset NULL,
    [UsuarioId] int NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfConteo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfConteo_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfConteo_AfInventario_InventarioId] FOREIGN KEY ([InventarioId]) REFERENCES [AfInventario] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfConteo_AfUbicacion_UbicacionEncontradaId] FOREIGN KEY ([UbicacionEncontradaId]) REFERENCES [AfUbicacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfConteo_AfUbicacion_UbicacionEsperadaId] FOREIGN KEY ([UbicacionEsperadaId]) REFERENCES [AfUbicacion] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfConteo_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfControlTecnico',N'U') IS NULL BEGIN
CREATE TABLE [AfControlTecnico] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Resultado] nvarchar(30) NOT NULL,
    [Fecha] date NOT NULL,
    [ProximaFecha] date NULL,
    [Responsable] nvarchar(150) NOT NULL,
    [Laboratorio] nvarchar(150) NULL,
    [Certificado] nvarchar(100) NULL,
    [Hallazgos] nvarchar(2000) NOT NULL,
    [Medicion] nvarchar(1000) NULL,
    [Anulado] bit NOT NULL,
    [MotivoAnulacion] nvarchar(1000) NULL,
    [UsuarioId] int NOT NULL,
    [Registrado] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfControlTecnico] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfControlTecnico_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfControlTecnico_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfEventoSeguridad',N'U') IS NULL BEGIN
CREATE TABLE [AfEventoSeguridad] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(30) NOT NULL,
    [EquipoId] int NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Fecha] date NOT NULL,
    [FechaLimite] date NULL,
    [Descripcion] nvarchar(2000) NOT NULL,
    [MedidasInmediatas] nvarchar(2000) NOT NULL,
    [Responsable] nvarchar(150) NOT NULL,
    [Inmoviliza] bit NOT NULL,
    [Analisis] nvarchar(3000) NULL,
    [AccionCorrectiva] nvarchar(3000) NULL,
    [ReferenciaExterna] nvarchar(100) NULL,
    [FechaReporte] date NULL,
    [Cierre] datetimeoffset NULL,
    [UsuarioId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfEventoSeguridad] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfEventoSeguridad_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfEventoSeguridad_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfInstalacion',N'U') IS NULL BEGIN
CREATE TABLE [AfInstalacion] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [LicenciaId] int NOT NULL,
    [Fecha] date NOT NULL,
    [VersionInstalada] nvarchar(100) NULL,
    [Retirada] bit NOT NULL,
    [FechaRetiro] date NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfInstalacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfInstalacion_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfInstalacion_AfLicencia_LicenciaId] FOREIGN KEY ([LicenciaId]) REFERENCES [AfLicencia] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfMovimiento',N'U') IS NULL BEGIN
CREATE TABLE [AfMovimiento] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Motivo] nvarchar(1000) NOT NULL,
    [Antes] nvarchar(max) NOT NULL,
    [Despues] nvarchar(max) NOT NULL,
    [UsuarioId] int NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    CONSTRAINT [PK_AfMovimiento] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfMovimiento_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfMovimiento_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfPlanMantenimiento',N'U') IS NULL BEGIN
CREATE TABLE [AfPlanMantenimiento] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [Nombre] nvarchar(200) NOT NULL,
    [FrecuenciaMeses] int NOT NULL,
    [ProximaFecha] date NOT NULL,
    [Actividades] nvarchar(2000) NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfPlanMantenimiento] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfPlanMantenimiento_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfMantenimiento',N'U') IS NULL BEGIN
CREATE TABLE [AfMantenimiento] (
    [Id] int NOT NULL IDENTITY,
    [EquipoId] int NOT NULL,
    [PlanId] int NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Programada] date NOT NULL,
    [Inicio] date NULL,
    [Cierre] date NULL,
    [EstadoPrevio] nvarchar(30) NOT NULL,
    [Descripcion] nvarchar(2000) NOT NULL,
    [Tecnico] nvarchar(150) NOT NULL,
    [ProveedorId] int NULL,
    [Diagnostico] nvarchar(2000) NULL,
    [Trabajo] nvarchar(3000) NULL,
    [Repuestos] nvarchar(2000) NULL,
    [Pruebas] nvarchar(2000) NULL,
    [Costo] decimal(18,2) NOT NULL,
    [RegistradoPorId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfMantenimiento] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfMantenimiento_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfMantenimiento_AfPlanMantenimiento_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [AfPlanMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfMantenimiento_AfProveedor_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [AfProveedor] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfMantenimiento_Usuarios_RegistradoPorId] FOREIGN KEY ([RegistradoPorId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfComprobacion',N'U') IS NULL BEGIN
CREATE TABLE [AfComprobacion] (
    [Id] int NOT NULL IDENTITY,
    [OrdenId] int NOT NULL,
    [Actividad] nvarchar(300) NOT NULL,
    [Resultado] nvarchar(30) NOT NULL,
    [Observacion] nvarchar(1000) NULL,
    [UsuarioId] int NULL,
    [Fecha] datetimeoffset NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfComprobacion] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AfComprobacion_Resultado] CHECK ([Resultado] IN('Pendiente','Cumple','NoCumple','NoAplica')),
    CONSTRAINT [FK_AfComprobacion_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfComprobacion_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfIncidencia',N'U') IS NULL BEGIN
CREATE TABLE [AfIncidencia] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(30) NOT NULL,
    [EquipoId] int NOT NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Prioridad] nvarchar(30) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [Reportante] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(3000) NOT NULL,
    [Tecnico] nvarchar(150) NULL,
    [Solucion] nvarchar(3000) NULL,
    [Fecha] datetimeoffset NOT NULL,
    [Resuelta] datetimeoffset NULL,
    [OrdenId] int NULL,
    [UsuarioId] int NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfIncidencia] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfIncidencia_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfIncidencia_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfIncidencia_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfMovimientoRepuesto',N'U') IS NULL BEGIN
CREATE TABLE [AfMovimientoRepuesto] (
    [Id] int NOT NULL IDENTITY,
    [RepuestoId] int NOT NULL,
    [OrdenId] int NULL,
    [Tipo] nvarchar(30) NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [CostoUnitario] decimal(18,2) NOT NULL,
    [Motivo] nvarchar(1000) NOT NULL,
    [Fecha] datetimeoffset NOT NULL,
    [UsuarioId] int NOT NULL,
    CONSTRAINT [PK_AfMovimientoRepuesto] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfMovimientoRepuesto_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfMovimientoRepuesto_AfRepuesto_RepuestoId] FOREIGN KEY ([RepuestoId]) REFERENCES [AfRepuesto] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfMovimientoRepuesto_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.AfSalidaEquipo',N'U') IS NULL BEGIN
CREATE TABLE [AfSalidaEquipo] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(30) NOT NULL,
    [EquipoId] int NOT NULL,
    [ProveedorId] int NOT NULL,
    [OrdenId] int NULL,
    [Estado] nvarchar(30) NOT NULL,
    [EstadoPrevio] nvarchar(30) NOT NULL,
    [FechaSalida] date NOT NULL,
    [RetornoPrevisto] date NOT NULL,
    [FechaRetorno] date NULL,
    [EntregadoPor] nvarchar(150) NOT NULL,
    [RecibidoPorProveedor] nvarchar(150) NOT NULL,
    [Destino] nvarchar(300) NOT NULL,
    [Motivo] nvarchar(2000) NOT NULL,
    [CondicionesSalida] nvarchar(2000) NOT NULL,
    [Accesorios] nvarchar(1000) NULL,
    [RecibidoPorClinica] nvarchar(150) NULL,
    [CondicionesRetorno] nvarchar(3000) NULL,
    [UsuarioId] int NOT NULL,
    [UsuarioRetornoId] int NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_AfSalidaEquipo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AfSalidaEquipo_AfEquipo_EquipoId] FOREIGN KEY ([EquipoId]) REFERENCES [AfEquipo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfSalidaEquipo_AfMantenimiento_OrdenId] FOREIGN KEY ([OrdenId]) REFERENCES [AfMantenimiento] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfSalidaEquipo_AfProveedor_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [AfProveedor] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfSalidaEquipo_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AfSalidaEquipo_Usuarios_UsuarioRetornoId] FOREIGN KEY ([UsuarioRetornoId]) REFERENCES [Usuarios] ([idCliente]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfAdjunto') AND name=N'IX_AfAdjunto_EquipoId') BEGIN
CREATE INDEX [IX_AfAdjunto_EquipoId] ON [AfAdjunto] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfAdjunto') AND name=N'IX_AfAdjunto_UsuarioId') BEGIN
CREATE INDEX [IX_AfAdjunto_UsuarioId] ON [AfAdjunto] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_AprobadorId') BEGIN
CREATE INDEX [IX_AfBaja_AprobadorId] ON [AfBaja] ([AprobadorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_EquipoId') BEGIN
CREATE UNIQUE INDEX [IX_AfBaja_EquipoId] ON [AfBaja] ([EquipoId]) WHERE [Estado]='Pendiente';
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_SolicitanteId') BEGIN
CREATE INDEX [IX_AfBaja_SolicitanteId] ON [AfBaja] ([SolicitanteId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCapacitacionTecnica') AND name=N'IX_AfCapacitacionTecnica_EquipoId') BEGIN
CREATE INDEX [IX_AfCapacitacionTecnica_EquipoId] ON [AfCapacitacionTecnica] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCapacitacionTecnica') AND name=N'IX_AfCapacitacionTecnica_UsuarioId') BEGIN
CREATE INDEX [IX_AfCapacitacionTecnica_UsuarioId] ON [AfCapacitacionTecnica] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCategoria') AND name=N'IX_AfCategoria_Especialidad_Nombre') BEGIN
CREATE UNIQUE INDEX [IX_AfCategoria_Especialidad_Nombre] ON [AfCategoria] ([Especialidad], [Nombre]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCoberturaContrato') AND name=N'IX_AfCoberturaContrato_ContratoId_EquipoId') BEGIN
CREATE UNIQUE INDEX [IX_AfCoberturaContrato_ContratoId_EquipoId] ON [AfCoberturaContrato] ([ContratoId], [EquipoId]) WHERE [Activa]=1;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfCoberturaContrato') AND name=N'IX_AfCoberturaContrato_EquipoId') BEGIN
CREATE INDEX [IX_AfCoberturaContrato_EquipoId] ON [AfCoberturaContrato] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfComponente') AND name=N'IX_AfComponente_EquipoId') BEGIN
CREATE INDEX [IX_AfComponente_EquipoId] ON [AfComponente] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfComprobacion') AND name=N'IX_AfComprobacion_OrdenId_Actividad') BEGIN
CREATE UNIQUE INDEX [IX_AfComprobacion_OrdenId_Actividad] ON [AfComprobacion] ([OrdenId], [Actividad]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfComprobacion') AND name=N'IX_AfComprobacion_UsuarioId') BEGIN
CREATE INDEX [IX_AfComprobacion_UsuarioId] ON [AfComprobacion] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfConteo') AND name=N'IX_AfConteo_EquipoId') BEGIN
CREATE INDEX [IX_AfConteo_EquipoId] ON [AfConteo] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfConteo') AND name=N'IX_AfConteo_InventarioId_EquipoId') BEGIN
CREATE UNIQUE INDEX [IX_AfConteo_InventarioId_EquipoId] ON [AfConteo] ([InventarioId], [EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfConteo') AND name=N'IX_AfConteo_UbicacionEncontradaId') BEGIN
CREATE INDEX [IX_AfConteo_UbicacionEncontradaId] ON [AfConteo] ([UbicacionEncontradaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfConteo') AND name=N'IX_AfConteo_UbicacionEsperadaId') BEGIN
CREATE INDEX [IX_AfConteo_UbicacionEsperadaId] ON [AfConteo] ([UbicacionEsperadaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfConteo') AND name=N'IX_AfConteo_UsuarioId') BEGIN
CREATE INDEX [IX_AfConteo_UsuarioId] ON [AfConteo] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfContratoServicio') AND name=N'IX_AfContratoServicio_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfContratoServicio_Codigo] ON [AfContratoServicio] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfContratoServicio') AND name=N'IX_AfContratoServicio_ProveedorId') BEGIN
CREATE INDEX [IX_AfContratoServicio_ProveedorId] ON [AfContratoServicio] ([ProveedorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfControlTecnico') AND name=N'IX_AfControlTecnico_EquipoId') BEGIN
CREATE INDEX [IX_AfControlTecnico_EquipoId] ON [AfControlTecnico] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfControlTecnico') AND name=N'IX_AfControlTecnico_UsuarioId') BEGIN
CREATE INDEX [IX_AfControlTecnico_UsuarioId] ON [AfControlTecnico] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_CategoriaId') BEGIN
CREATE INDEX [IX_AfEquipo_CategoriaId] ON [AfEquipo] ([CategoriaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfEquipo_Codigo] ON [AfEquipo] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_Estado_UbicacionId') BEGIN
CREATE INDEX [IX_AfEquipo_Estado_UbicacionId] ON [AfEquipo] ([Estado], [UbicacionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_ProveedorId') BEGIN
CREATE INDEX [IX_AfEquipo_ProveedorId] ON [AfEquipo] ([ProveedorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_ResponsableId') BEGIN
CREATE INDEX [IX_AfEquipo_ResponsableId] ON [AfEquipo] ([ResponsableId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_Serie') BEGIN
CREATE UNIQUE INDEX [IX_AfEquipo_Serie] ON [AfEquipo] ([Serie]) WHERE [Serie] IS NOT NULL;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEquipo') AND name=N'IX_AfEquipo_UbicacionId') BEGIN
CREATE INDEX [IX_AfEquipo_UbicacionId] ON [AfEquipo] ([UbicacionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEventoSeguridad') AND name=N'IX_AfEventoSeguridad_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfEventoSeguridad_Codigo] ON [AfEventoSeguridad] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEventoSeguridad') AND name=N'IX_AfEventoSeguridad_EquipoId') BEGIN
CREATE INDEX [IX_AfEventoSeguridad_EquipoId] ON [AfEventoSeguridad] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfEventoSeguridad') AND name=N'IX_AfEventoSeguridad_UsuarioId') BEGIN
CREATE INDEX [IX_AfEventoSeguridad_UsuarioId] ON [AfEventoSeguridad] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfImportacion') AND name=N'IX_AfImportacion_Sha256') BEGIN
CREATE UNIQUE INDEX [IX_AfImportacion_Sha256] ON [AfImportacion] ([Sha256]) WHERE [Confirmada]=1;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfImportacion') AND name=N'IX_AfImportacion_UsuarioId') BEGIN
CREATE INDEX [IX_AfImportacion_UsuarioId] ON [AfImportacion] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfIncidencia') AND name=N'IX_AfIncidencia_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfIncidencia_Codigo] ON [AfIncidencia] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfIncidencia') AND name=N'IX_AfIncidencia_EquipoId') BEGIN
CREATE INDEX [IX_AfIncidencia_EquipoId] ON [AfIncidencia] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfIncidencia') AND name=N'IX_AfIncidencia_OrdenId') BEGIN
CREATE INDEX [IX_AfIncidencia_OrdenId] ON [AfIncidencia] ([OrdenId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfIncidencia') AND name=N'IX_AfIncidencia_UsuarioId') BEGIN
CREATE INDEX [IX_AfIncidencia_UsuarioId] ON [AfIncidencia] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfInstalacion') AND name=N'IX_AfInstalacion_EquipoId_LicenciaId') BEGIN
CREATE UNIQUE INDEX [IX_AfInstalacion_EquipoId_LicenciaId] ON [AfInstalacion] ([EquipoId], [LicenciaId]) WHERE [Retirada]=0;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfInstalacion') AND name=N'IX_AfInstalacion_LicenciaId') BEGIN
CREATE INDEX [IX_AfInstalacion_LicenciaId] ON [AfInstalacion] ([LicenciaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfInventario') AND name=N'IX_AfInventario_UbicacionId') BEGIN
CREATE INDEX [IX_AfInventario_UbicacionId] ON [AfInventario] ([UbicacionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfInventario') AND name=N'IX_AfInventario_UsuarioId') BEGIN
CREATE INDEX [IX_AfInventario_UsuarioId] ON [AfInventario] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfLicencia') AND name=N'IX_AfLicencia_Producto_Referencia') BEGIN
CREATE UNIQUE INDEX [IX_AfLicencia_Producto_Referencia] ON [AfLicencia] ([Producto], [Referencia]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfLicencia') AND name=N'IX_AfLicencia_ProveedorId') BEGIN
CREATE INDEX [IX_AfLicencia_ProveedorId] ON [AfLicencia] ([ProveedorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMantenimiento') AND name=N'IX_AfMantenimiento_EquipoId') BEGIN
CREATE INDEX [IX_AfMantenimiento_EquipoId] ON [AfMantenimiento] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMantenimiento') AND name=N'IX_AfMantenimiento_PlanId_Programada') BEGIN
CREATE UNIQUE INDEX [IX_AfMantenimiento_PlanId_Programada] ON [AfMantenimiento] ([PlanId], [Programada]) WHERE [PlanId] IS NOT NULL AND [Estado]<>'Cancelado';
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMantenimiento') AND name=N'IX_AfMantenimiento_ProveedorId') BEGIN
CREATE INDEX [IX_AfMantenimiento_ProveedorId] ON [AfMantenimiento] ([ProveedorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMantenimiento') AND name=N'IX_AfMantenimiento_RegistradoPorId') BEGIN
CREATE INDEX [IX_AfMantenimiento_RegistradoPorId] ON [AfMantenimiento] ([RegistradoPorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMovimiento') AND name=N'IX_AfMovimiento_EquipoId') BEGIN
CREATE INDEX [IX_AfMovimiento_EquipoId] ON [AfMovimiento] ([EquipoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMovimiento') AND name=N'IX_AfMovimiento_UsuarioId') BEGIN
CREATE INDEX [IX_AfMovimiento_UsuarioId] ON [AfMovimiento] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMovimientoRepuesto') AND name=N'IX_AfMovimientoRepuesto_OrdenId') BEGIN
CREATE INDEX [IX_AfMovimientoRepuesto_OrdenId] ON [AfMovimientoRepuesto] ([OrdenId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMovimientoRepuesto') AND name=N'IX_AfMovimientoRepuesto_RepuestoId') BEGIN
CREATE INDEX [IX_AfMovimientoRepuesto_RepuestoId] ON [AfMovimientoRepuesto] ([RepuestoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMovimientoRepuesto') AND name=N'IX_AfMovimientoRepuesto_UsuarioId') BEGIN
CREATE INDEX [IX_AfMovimientoRepuesto_UsuarioId] ON [AfMovimientoRepuesto] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfPlanMantenimiento') AND name=N'IX_AfPlanMantenimiento_EquipoId_Nombre') BEGIN
CREATE UNIQUE INDEX [IX_AfPlanMantenimiento_EquipoId_Nombre] ON [AfPlanMantenimiento] ([EquipoId], [Nombre]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfProveedor') AND name=N'IX_AfProveedor_Especialidad_Nit') BEGIN
CREATE UNIQUE INDEX [IX_AfProveedor_Especialidad_Nit] ON [AfProveedor] ([Especialidad], [Nit]) WHERE [Nit] IS NOT NULL;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfRepuesto') AND name=N'IX_AfRepuesto_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfRepuesto_Codigo] ON [AfRepuesto] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfRepuesto') AND name=N'IX_AfRepuesto_Especialidad_Nombre') BEGIN
CREATE UNIQUE INDEX [IX_AfRepuesto_Especialidad_Nombre] ON [AfRepuesto] ([Especialidad], [Nombre]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfSalidaEquipo') AND name=N'IX_AfSalidaEquipo_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_AfSalidaEquipo_Codigo] ON [AfSalidaEquipo] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfSalidaEquipo') AND name=N'IX_AfSalidaEquipo_EquipoId') BEGIN
CREATE UNIQUE INDEX [IX_AfSalidaEquipo_EquipoId] ON [AfSalidaEquipo] ([EquipoId]) WHERE [Estado]='Fuera';
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfSalidaEquipo') AND name=N'IX_AfSalidaEquipo_OrdenId') BEGIN
CREATE INDEX [IX_AfSalidaEquipo_OrdenId] ON [AfSalidaEquipo] ([OrdenId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfSalidaEquipo') AND name=N'IX_AfSalidaEquipo_ProveedorId') BEGIN
CREATE INDEX [IX_AfSalidaEquipo_ProveedorId] ON [AfSalidaEquipo] ([ProveedorId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfSalidaEquipo') AND name=N'IX_AfSalidaEquipo_UsuarioId') BEGIN
CREATE INDEX [IX_AfSalidaEquipo_UsuarioId] ON [AfSalidaEquipo] ([UsuarioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfSalidaEquipo') AND name=N'IX_AfSalidaEquipo_UsuarioRetornoId') BEGIN
CREATE INDEX [IX_AfSalidaEquipo_UsuarioRetornoId] ON [AfSalidaEquipo] ([UsuarioRetornoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfUbicacion') AND name=N'IX_AfUbicacion_DependenciaId') BEGIN
CREATE INDEX [IX_AfUbicacion_DependenciaId] ON [AfUbicacion] ([DependenciaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfUbicacion') AND name=N'IX_AfUbicacion_Especialidad_DependenciaId_Nombre') BEGIN
CREATE UNIQUE INDEX [IX_AfUbicacion_Especialidad_DependenciaId_Nombre] ON [AfUbicacion] ([Especialidad], [DependenciaId], [Nombre]);
END;
