-- Base de Nómina. Instalación aditiva; no copia datos ni cuentas de otras bases.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 50001,N'Este esquema solo se instala en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmAuditoria',N'U') IS NULL BEGIN
CREATE TABLE [NmAuditoria] (
    [Id] bigint NOT NULL IDENTITY,
    [Fecha] datetimeoffset NOT NULL,
    [Usuario] nvarchar(50) NOT NULL,
    [Entidad] nvarchar(80) NOT NULL,
    [RegistroId] int NOT NULL,
    [Operacion] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_NmAuditoria] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.NmCatalogo',N'U') IS NULL BEGIN
CREATE TABLE [NmCatalogo] (
    [Id] int NOT NULL IDENTITY,
    [Tipo] nvarchar(40) NOT NULL,
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(300) NULL,
    [CodigoExterno] nvarchar(30) NULL,
    [Nit] nvarchar(20) NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmCatalogo] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.NmConcepto',N'U') IS NULL BEGIN
CREATE TABLE [NmConcepto] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(150) NOT NULL,
    [Naturaleza] nvarchar(20) NOT NULL,
    [Unidad] nvarchar(20) NOT NULL,
    [Salarial] bit NOT NULL,
    [BaseSeguridadSocial] bit NOT NULL,
    [BasePrestaciones] bit NOT NULL,
    [Descripcion] nvarchar(500) NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmConcepto] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.NmEmpresa',N'U') IS NULL BEGIN
CREATE TABLE [NmEmpresa] (
    [Id] int NOT NULL IDENTITY,
    [InstitucionId] int NULL,
    [Nit] nvarchar(30) NOT NULL,
    [Nombre] nvarchar(160) NOT NULL,
    [Direccion] nvarchar(200) NULL,
    [Correo] nvarchar(150) NULL,
    [Telefono] nvarchar(30) NULL,
    [Activa] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmEmpresa] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.NmMunicipio',N'U') IS NULL BEGIN
CREATE TABLE [NmMunicipio] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(5) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Departamento] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_NmMunicipio] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.NmParametroAnual',N'U') IS NULL BEGIN
CREATE TABLE [NmParametroAnual] (
    [Id] int NOT NULL IDENTITY,
    [Anio] int NOT NULL,
    [SalarioMinimo] decimal(18,4) NOT NULL,
    [AuxilioTransporte] decimal(18,4) NOT NULL,
    [Uvt] decimal(18,4) NULL,
    [SaludEmpleado] decimal(18,4) NOT NULL,
    [SaludEmpleador] decimal(18,4) NOT NULL,
    [PensionEmpleado] decimal(18,4) NOT NULL,
    [PensionEmpleador] decimal(18,4) NOT NULL,
    [Fuente] nvarchar(500) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmParametroAnual] PRIMARY KEY ([Id])
);
END;
IF OBJECT_ID(N'dbo.NmPeriodo',N'U') IS NULL BEGIN
CREATE TABLE [NmPeriodo] (
    [Id] int NOT NULL IDENTITY,
    [EmpresaId] int NOT NULL,
    [Codigo] nvarchar(40) NOT NULL,
    [Nombre] nvarchar(120) NOT NULL,
    [Periodicidad] nvarchar(20) NOT NULL,
    [GrupoId] int NULL,
    [Inicio] date NOT NULL,
    [Fin] date NOT NULL,
    [Pago] date NOT NULL,
    [Estado] nvarchar(20) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmPeriodo] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_NmPeriodo_Fechas] CHECK ([Fin]>=[Inicio] AND [Pago]>=[Fin]),
    CONSTRAINT [FK_NmPeriodo_NmCatalogo_GrupoId] FOREIGN KEY ([GrupoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmPeriodo_NmEmpresa_EmpresaId] FOREIGN KEY ([EmpresaId]) REFERENCES [NmEmpresa] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.NmEmpleado',N'U') IS NULL BEGIN
CREATE TABLE [NmEmpleado] (
    [Id] int NOT NULL IDENTITY,
    [TipoIdentificacion] nvarchar(10) NOT NULL,
    [Identificacion] nvarchar(30) NOT NULL,
    [Nombres] nvarchar(100) NOT NULL,
    [Apellidos] nvarchar(100) NOT NULL,
    [Nacimiento] date NULL,
    [Correo] nvarchar(150) NULL,
    [Telefono] nvarchar(30) NULL,
    [Direccion] nvarchar(200) NULL,
    [Municipio] nvarchar(100) NULL,
    [MunicipioNacimientoId] int NULL,
    [MunicipioResidenciaId] int NULL,
    [ProfesionId] int NULL,
    [NivelEstudioId] int NULL,
    [GeneroId] int NULL,
    [EstadoCivilId] int NULL,
    [TipoSangreId] int NULL,
    [NumeroHijos] int NULL,
    [PersonasACargo] int NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmEmpleado] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_NmEmpleado_NmCatalogo_EstadoCivilId] FOREIGN KEY ([EstadoCivilId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmEmpleado_NmCatalogo_GeneroId] FOREIGN KEY ([GeneroId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmEmpleado_NmCatalogo_NivelEstudioId] FOREIGN KEY ([NivelEstudioId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmEmpleado_NmCatalogo_ProfesionId] FOREIGN KEY ([ProfesionId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmEmpleado_NmCatalogo_TipoSangreId] FOREIGN KEY ([TipoSangreId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmEmpleado_NmMunicipio_MunicipioNacimientoId] FOREIGN KEY ([MunicipioNacimientoId]) REFERENCES [NmMunicipio] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmEmpleado_NmMunicipio_MunicipioResidenciaId] FOREIGN KEY ([MunicipioResidenciaId]) REFERENCES [NmMunicipio] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.NmContrato',N'U') IS NULL BEGIN
CREATE TABLE [NmContrato] (
    [Id] int NOT NULL IDENTITY,
    [Numero] nvarchar(40) NOT NULL,
    [EmpresaId] int NOT NULL,
    [EmpleadoId] int NOT NULL,
    [TipoContratoId] int NOT NULL,
    [VinculacionId] int NULL,
    [CargoId] int NOT NULL,
    [CentroCostoId] int NOT NULL,
    [CentroTrabajoId] int NULL,
    [UnidadId] int NULL,
    [GrupoId] int NULL,
    [Inicio] date NOT NULL,
    [Fin] date NULL,
    [Salario] decimal(18,4) NOT NULL,
    [TipoSalario] nvarchar(20) NOT NULL,
    [Periodicidad] nvarchar(20) NOT NULL,
    [HorasMes] decimal(18,4) NOT NULL,
    [MunicipioId] int NULL,
    [EpsId] int NULL,
    [PensionId] int NULL,
    [CesantiasId] int NULL,
    [ArlId] int NULL,
    [CajaId] int NULL,
    [BancoId] int NULL,
    [MedioPagoId] int NULL,
    [TipoCuenta] nvarchar(20) NULL,
    [Cuenta] nvarchar(40) NULL,
    [Observaciones] nvarchar(1000) NULL,
    [Activo] bit NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmContrato] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_NmContrato_Fechas] CHECK ([Fin] IS NULL OR [Fin]>=[Inicio]),
    CONSTRAINT [CK_NmContrato_Salario] CHECK ([Salario]>0 AND [HorasMes]>0),
    CONSTRAINT [FK_NmContrato_NmCatalogo_ArlId] FOREIGN KEY ([ArlId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_BancoId] FOREIGN KEY ([BancoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_CajaId] FOREIGN KEY ([CajaId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_CargoId] FOREIGN KEY ([CargoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_CentroCostoId] FOREIGN KEY ([CentroCostoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_CentroTrabajoId] FOREIGN KEY ([CentroTrabajoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_CesantiasId] FOREIGN KEY ([CesantiasId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_EpsId] FOREIGN KEY ([EpsId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_GrupoId] FOREIGN KEY ([GrupoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_MedioPagoId] FOREIGN KEY ([MedioPagoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_PensionId] FOREIGN KEY ([PensionId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_TipoContratoId] FOREIGN KEY ([TipoContratoId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_UnidadId] FOREIGN KEY ([UnidadId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmCatalogo_VinculacionId] FOREIGN KEY ([VinculacionId]) REFERENCES [NmCatalogo] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmEmpleado_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [NmEmpleado] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmEmpresa_EmpresaId] FOREIGN KEY ([EmpresaId]) REFERENCES [NmEmpresa] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmContrato_NmMunicipio_MunicipioId] FOREIGN KEY ([MunicipioId]) REFERENCES [NmMunicipio] ([Id]) ON DELETE NO ACTION
);
END;
IF OBJECT_ID(N'dbo.NmNovedad',N'U') IS NULL BEGIN
CREATE TABLE [NmNovedad] (
    [Id] int NOT NULL IDENTITY,
    [PeriodoId] int NOT NULL,
    [ContratoId] int NOT NULL,
    [ConceptoId] int NOT NULL,
    [Fecha] date NOT NULL,
    [Cantidad] decimal(18,4) NOT NULL,
    [Valor] decimal(18,4) NOT NULL,
    [Referencia] nvarchar(100) NOT NULL,
    [Observaciones] nvarchar(1000) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_NmNovedad] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_NmNovedad_Valores] CHECK ([Valor]>0 AND [Cantidad]>0),
    CONSTRAINT [FK_NmNovedad_NmConcepto_ConceptoId] FOREIGN KEY ([ConceptoId]) REFERENCES [NmConcepto] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmNovedad_NmContrato_ContratoId] FOREIGN KEY ([ContratoId]) REFERENCES [NmContrato] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NmNovedad_NmPeriodo_PeriodoId] FOREIGN KEY ([PeriodoId]) REFERENCES [NmPeriodo] ([Id]) ON DELETE NO ACTION
);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmAuditoria') AND name=N'IX_NmAuditoria_Fecha') BEGIN
CREATE INDEX [IX_NmAuditoria_Fecha] ON [NmAuditoria] ([Fecha]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmCatalogo') AND name=N'IX_NmCatalogo_Tipo_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_NmCatalogo_Tipo_Codigo] ON [NmCatalogo] ([Tipo], [Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmConcepto') AND name=N'IX_NmConcepto_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_NmConcepto_Codigo] ON [NmConcepto] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_ArlId') BEGIN
CREATE INDEX [IX_NmContrato_ArlId] ON [NmContrato] ([ArlId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_BancoId') BEGIN
CREATE INDEX [IX_NmContrato_BancoId] ON [NmContrato] ([BancoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_CajaId') BEGIN
CREATE INDEX [IX_NmContrato_CajaId] ON [NmContrato] ([CajaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_CargoId') BEGIN
CREATE INDEX [IX_NmContrato_CargoId] ON [NmContrato] ([CargoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_CentroCostoId') BEGIN
CREATE INDEX [IX_NmContrato_CentroCostoId] ON [NmContrato] ([CentroCostoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_CentroTrabajoId') BEGIN
CREATE INDEX [IX_NmContrato_CentroTrabajoId] ON [NmContrato] ([CentroTrabajoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_CesantiasId') BEGIN
CREATE INDEX [IX_NmContrato_CesantiasId] ON [NmContrato] ([CesantiasId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_EmpleadoId') BEGIN
CREATE INDEX [IX_NmContrato_EmpleadoId] ON [NmContrato] ([EmpleadoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_EmpresaId_Numero') BEGIN
CREATE UNIQUE INDEX [IX_NmContrato_EmpresaId_Numero] ON [NmContrato] ([EmpresaId], [Numero]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_EpsId') BEGIN
CREATE INDEX [IX_NmContrato_EpsId] ON [NmContrato] ([EpsId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_GrupoId') BEGIN
CREATE INDEX [IX_NmContrato_GrupoId] ON [NmContrato] ([GrupoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_MedioPagoId') BEGIN
CREATE INDEX [IX_NmContrato_MedioPagoId] ON [NmContrato] ([MedioPagoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_MunicipioId') BEGIN
CREATE INDEX [IX_NmContrato_MunicipioId] ON [NmContrato] ([MunicipioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_PensionId') BEGIN
CREATE INDEX [IX_NmContrato_PensionId] ON [NmContrato] ([PensionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_TipoContratoId') BEGIN
CREATE INDEX [IX_NmContrato_TipoContratoId] ON [NmContrato] ([TipoContratoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_UnidadId') BEGIN
CREATE INDEX [IX_NmContrato_UnidadId] ON [NmContrato] ([UnidadId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmContrato') AND name=N'IX_NmContrato_VinculacionId') BEGIN
CREATE INDEX [IX_NmContrato_VinculacionId] ON [NmContrato] ([VinculacionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_EstadoCivilId') BEGIN
CREATE INDEX [IX_NmEmpleado_EstadoCivilId] ON [NmEmpleado] ([EstadoCivilId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_GeneroId') BEGIN
CREATE INDEX [IX_NmEmpleado_GeneroId] ON [NmEmpleado] ([GeneroId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_MunicipioNacimientoId') BEGIN
CREATE INDEX [IX_NmEmpleado_MunicipioNacimientoId] ON [NmEmpleado] ([MunicipioNacimientoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_MunicipioResidenciaId') BEGIN
CREATE INDEX [IX_NmEmpleado_MunicipioResidenciaId] ON [NmEmpleado] ([MunicipioResidenciaId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_NivelEstudioId') BEGIN
CREATE INDEX [IX_NmEmpleado_NivelEstudioId] ON [NmEmpleado] ([NivelEstudioId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_ProfesionId') BEGIN
CREATE INDEX [IX_NmEmpleado_ProfesionId] ON [NmEmpleado] ([ProfesionId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_TipoIdentificacion_Identificacion') BEGIN
CREATE UNIQUE INDEX [IX_NmEmpleado_TipoIdentificacion_Identificacion] ON [NmEmpleado] ([TipoIdentificacion], [Identificacion]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpleado') AND name=N'IX_NmEmpleado_TipoSangreId') BEGIN
CREATE INDEX [IX_NmEmpleado_TipoSangreId] ON [NmEmpleado] ([TipoSangreId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmEmpresa') AND name=N'IX_NmEmpresa_Nit') BEGIN
CREATE UNIQUE INDEX [IX_NmEmpresa_Nit] ON [NmEmpresa] ([Nit]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmMunicipio') AND name=N'IX_NmMunicipio_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_NmMunicipio_Codigo] ON [NmMunicipio] ([Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmNovedad') AND name=N'IX_NmNovedad_ConceptoId') BEGIN
CREATE INDEX [IX_NmNovedad_ConceptoId] ON [NmNovedad] ([ConceptoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmNovedad') AND name=N'IX_NmNovedad_ContratoId') BEGIN
CREATE INDEX [IX_NmNovedad_ContratoId] ON [NmNovedad] ([ContratoId]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmNovedad') AND name=N'IX_NmNovedad_PeriodoId_ContratoId_ConceptoId_Referencia') BEGIN
CREATE UNIQUE INDEX [IX_NmNovedad_PeriodoId_ContratoId_ConceptoId_Referencia] ON [NmNovedad] ([PeriodoId], [ContratoId], [ConceptoId], [Referencia]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmParametroAnual') AND name=N'IX_NmParametroAnual_Anio') BEGIN
CREATE UNIQUE INDEX [IX_NmParametroAnual_Anio] ON [NmParametroAnual] ([Anio]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmPeriodo') AND name=N'IX_NmPeriodo_EmpresaId_Codigo') BEGIN
CREATE UNIQUE INDEX [IX_NmPeriodo_EmpresaId_Codigo] ON [NmPeriodo] ([EmpresaId], [Codigo]);
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmPeriodo') AND name=N'IX_NmPeriodo_GrupoId') BEGIN
CREATE INDEX [IX_NmPeriodo_GrupoId] ON [NmPeriodo] ([GrupoId]);
END;
