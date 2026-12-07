-- Ejecutar en SigavSeguridad. No elimina tablas ni registros existentes.
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles (
        idRol int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        nombre nvarchar(50) NOT NULL CONSTRAINT UQ_Roles_nombre UNIQUE,
        estado bit NOT NULL CONSTRAINT DF_Roles_estado DEFAULT(1)
    );
END;
IF OBJECT_ID(N'dbo.TiposIdentificacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TiposIdentificacion (
        idTipoIdentificacion int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TiposIdentificacion PRIMARY KEY,
        codigo nvarchar(10) NOT NULL CONSTRAINT UQ_TiposIdentificacion_codigo UNIQUE,
        nombre nvarchar(100) NOT NULL CONSTRAINT UQ_TiposIdentificacion_nombre UNIQUE,
        estado bit NOT NULL CONSTRAINT DF_TiposIdentificacion_estado DEFAULT(1)
    );
END;
IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios (
        idCliente int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
        usuario nvarchar(50) NOT NULL CONSTRAINT UQ_Usuarios_usuario UNIQUE,
        nombre nvarchar(100) NULL,
        idTipoIdentificacion int NOT NULL,
        numeroIdentificacion nvarchar(30) NOT NULL,
        idRol int NOT NULL,
        pass nvarchar(100) NOT NULL,
        fechaRegistro datetimeoffset(7) NOT NULL CONSTRAINT DF_Usuarios_fechaRegistro
            DEFAULT(TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00')),
        estado bit NOT NULL CONSTRAINT DF_Usuarios_estado DEFAULT(1),
        CONSTRAINT FK_Usuarios_Roles FOREIGN KEY(idRol) REFERENCES dbo.Roles(idRol),
        CONSTRAINT FK_Usuarios_TiposIdentificacion FOREIGN KEY(idTipoIdentificacion) REFERENCES dbo.TiposIdentificacion(idTipoIdentificacion),
        CONSTRAINT UQ_Usuarios_identificacion UNIQUE(idTipoIdentificacion, numeroIdentificacion)
    );
    CREATE INDEX IX_Usuarios_idRol ON dbo.Usuarios(idRol);
END;
