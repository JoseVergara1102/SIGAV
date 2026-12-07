SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.Usuarios',N'DebeCambiarClave') IS NULL ALTER TABLE dbo.Usuarios ADD DebeCambiarClave bit NOT NULL CONSTRAINT DF_Usuarios_DebeCambiarClave DEFAULT(0);
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SistemaParametros',N'ResultadosBusqueda') IS NULL ALTER TABLE dbo.SistemaParametros ADD ResultadosBusqueda int NOT NULL CONSTRAINT DF_Parametros_ResultadosBusqueda DEFAULT(10);
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SistemaParametros',N'UmbralSelectorBusqueda') IS NULL ALTER TABLE dbo.SistemaParametros ADD UmbralSelectorBusqueda int NOT NULL CONSTRAINT DF_Parametros_UmbralBusqueda DEFAULT(10);
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SistemaParametros',N'LongitudMinimaClave') IS NULL ALTER TABLE dbo.SistemaParametros ADD LongitudMinimaClave int NOT NULL CONSTRAINT DF_Parametros_MinimoClave DEFAULT(8);
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SistemaParametros',N'HorizontePreventivosDias') IS NULL ALTER TABLE dbo.SistemaParametros ADD HorizontePreventivosDias int NOT NULL CONSTRAINT DF_Parametros_Horizonte DEFAULT(30);
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SistemaParametros',N'GenerarUsuariosColaboradores') IS NULL ALTER TABLE dbo.SistemaParametros ADD GenerarUsuariosColaboradores bit NOT NULL CONSTRAINT DF_Parametros_GenerarUsuarios DEFAULT(1);
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SistemaParametros',N'GenerarUsuariosMasivo') IS NULL ALTER TABLE dbo.SistemaParametros ADD GenerarUsuariosMasivo bit NOT NULL CONSTRAINT DF_Parametros_GenerarMasivo DEFAULT(1);

