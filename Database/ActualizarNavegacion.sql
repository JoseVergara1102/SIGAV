SET XACT_ABORT ON;
IF OBJECT_ID('dbo.NavModulos','U') IS NULL
BEGIN
CREATE TABLE dbo.NavModulos (
 Id int IDENTITY PRIMARY KEY, Codigo nvarchar(80) NOT NULL UNIQUE, Nombre nvarchar(100) NOT NULL,
 Descripcion nvarchar(250) NULL, Icono nvarchar(40) NOT NULL, PadreId int NULL,
 Orden int NOT NULL, Activo bit NOT NULL, Visible bit NOT NULL, Implementado bit NOT NULL,
 Area nvarchar(80) NULL, Controlador nvarchar(80) NULL, Accion nvarchar(80) NULL, Version rowversion NOT NULL,
 CONSTRAINT FK_NavModulos_Padre FOREIGN KEY(PadreId) REFERENCES dbo.NavModulos(Id),
 CONSTRAINT CK_NavModulos_Padre CHECK(PadreId IS NULL OR PadreId <> Id));
CREATE INDEX IX_NavModulos_Padre ON dbo.NavModulos(PadreId,Orden);
END;
IF OBJECT_ID('dbo.NavPermisos','U') IS NULL
BEGIN
CREATE TABLE dbo.NavPermisos (
 Id int IDENTITY PRIMARY KEY, RolId int NOT NULL, ModuloId int NOT NULL,
 Consultar bit NOT NULL, Crear bit NOT NULL, Editar bit NOT NULL, Eliminar bit NOT NULL,
 Aprobar bit NOT NULL, Anular bit NOT NULL, Exportar bit NOT NULL, Imprimir bit NOT NULL, Version rowversion NOT NULL,
 CONSTRAINT FK_NavPermisos_Rol FOREIGN KEY(RolId) REFERENCES dbo.Roles(idRol),
 CONSTRAINT FK_NavPermisos_Modulo FOREIGN KEY(ModuloId) REFERENCES dbo.NavModulos(Id),
 CONSTRAINT UQ_NavPermisos UNIQUE(RolId,ModuloId));
END;
IF OBJECT_ID('dbo.NavAuditoria','U') IS NULL
BEGIN
CREATE TABLE dbo.NavAuditoria (Id bigint IDENTITY PRIMARY KEY, Fecha datetimeoffset NOT NULL,
 Usuario nvarchar(50) NOT NULL, Entidad nvarchar(80) NOT NULL, Operacion nvarchar(30) NOT NULL,
 Registro nvarchar(100) NOT NULL, Antes nvarchar(max) NULL, Despues nvarchar(max) NULL, Ip nvarchar(64) NULL);
CREATE INDEX IX_NavAuditoria_Fecha ON dbo.NavAuditoria(Fecha DESC);
END;
IF OBJECT_ID('dbo.NavInstitucion','U') IS NULL
CREATE TABLE dbo.NavInstitucion (Id int IDENTITY PRIMARY KEY, Nombre nvarchar(120) NOT NULL, Sigla nvarchar(30) NOT NULL,
 Lema nvarchar(160) NULL, Logo nvarchar(200) NULL, ColorPrimario nvarchar(7) NOT NULL, ColorSidebar nvarchar(7) NOT NULL, Version rowversion NOT NULL);
IF OBJECT_ID('dbo.Sedes','U') IS NULL
CREATE TABLE dbo.Sedes (Id int IDENTITY PRIMARY KEY, Codigo nvarchar(20) NOT NULL UNIQUE, Nombre nvarchar(120) NOT NULL, Activa bit NOT NULL);
IF OBJECT_ID('dbo.Dependencias','U') IS NULL
CREATE TABLE dbo.Dependencias (Id int IDENTITY PRIMARY KEY, SedeId int NOT NULL REFERENCES dbo.Sedes(Id),
 Codigo nvarchar(20) NOT NULL, Nombre nvarchar(120) NOT NULL, Activa bit NOT NULL, CONSTRAINT UQ_Dependencias UNIQUE(SedeId,Codigo));
IF OBJECT_ID('dbo.UsuarioSedes','U') IS NULL
CREATE TABLE dbo.UsuarioSedes (UsuarioId int NOT NULL REFERENCES dbo.Usuarios(idCliente), SedeId int NOT NULL REFERENCES dbo.Sedes(Id), PRIMARY KEY(UsuarioId,SedeId));
IF OBJECT_ID('dbo.NavFavoritos','U') IS NULL
CREATE TABLE dbo.NavFavoritos (UsuarioId int NOT NULL REFERENCES dbo.Usuarios(idCliente), ModuloId int NOT NULL REFERENCES dbo.NavModulos(Id), PRIMARY KEY(UsuarioId,ModuloId));
IF OBJECT_ID('dbo.NavAvisos','U') IS NULL
CREATE TABLE dbo.NavAvisos (Id int IDENTITY PRIMARY KEY, Titulo nvarchar(120) NOT NULL, Contenido nvarchar(600) NOT NULL, Fecha datetimeoffset NOT NULL, Activo bit NOT NULL);
