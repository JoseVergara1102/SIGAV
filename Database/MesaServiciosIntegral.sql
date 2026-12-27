SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' OR CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'))<>N'DESKTOP-1PSCFFQ'
 THROW 50001,N'Esta actualización solo puede aplicarse a la base de trabajo local SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.TkTicket',N'U') IS NULL THROW 50002,N'Prepara primero la mesa de servicio existente.',1;
IF OBJECT_ID(N'dbo.TkTipoSolicitud',N'U') IS NULL
 CREATE TABLE dbo.TkTipoSolicitud(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(40) NOT NULL UNIQUE,Nombre nvarchar(100) NOT NULL,Activo bit NOT NULL,Version rowversion NOT NULL);
IF OBJECT_ID(N'dbo.TkReglaServicio',N'U') IS NULL
 CREATE TABLE dbo.TkReglaServicio(Id int IDENTITY PRIMARY KEY,AreaId int NOT NULL REFERENCES dbo.TkArea(Id),CategoriaId int NULL,PrioridadId int NOT NULL REFERENCES dbo.TkPrioridad(Id),RespuestaMinutos int NOT NULL,ResolucionMinutos int NOT NULL,Activa bit NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT FK_TkReglaServicio_Categoria FOREIGN KEY(CategoriaId,AreaId) REFERENCES dbo.TkCategoria(Id,AreaId),
 CONSTRAINT UQ_TkReglaServicio UNIQUE(AreaId,CategoriaId,PrioridadId),
 CONSTRAINT CK_TkReglaServicio_Tiempos CHECK(RespuestaMinutos BETWEEN 1 AND 129600 AND ResolucionMinutos BETWEEN RespuestaMinutos AND 129600));
IF OBJECT_ID(N'dbo.TkMatrizPrioridad',N'U') IS NULL
 CREATE TABLE dbo.TkMatrizPrioridad(Id int IDENTITY PRIMARY KEY,AreaId int NOT NULL REFERENCES dbo.TkArea(Id),Impacto int NOT NULL,Urgencia int NOT NULL,PrioridadId int NOT NULL REFERENCES dbo.TkPrioridad(Id),Activa bit NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT UQ_TkMatrizPrioridad UNIQUE(AreaId,Impacto,Urgencia),CONSTRAINT CK_TkMatrizPrioridad_Niveles CHECK(Impacto BETWEEN 1 AND 3 AND Urgencia BETWEEN 1 AND 3));
IF COL_LENGTH(N'dbo.TkTicket',N'TipoSolicitudId') IS NULL ALTER TABLE dbo.TkTicket ADD TipoSolicitudId int NULL REFERENCES dbo.TkTipoSolicitud(Id),Impacto int NOT NULL CONSTRAINT DF_TkTicket_Impacto DEFAULT(2),Urgencia int NOT NULL CONSTRAINT DF_TkTicket_Urgencia DEFAULT(2),RiesgoAsistencial bit NOT NULL CONSTRAINT DF_TkTicket_Riesgo DEFAULT(0),Recibido datetimeoffset NULL,RecibidoPorId int NULL REFERENCES dbo.Usuarios(idCliente),RespuestaObjetivoMinutos int NULL,ResolucionObjetivoMinutos int NULL;
IF COL_LENGTH(N'dbo.TkEvento',N'EstadoAnterior') IS NULL ALTER TABLE dbo.TkEvento ADD EstadoAnterior nvarchar(30) NULL,EstadoNuevo nvarchar(30) NULL;
IF OBJECT_ID(N'dbo.TkRelacionTicket',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkRelacionTicket(Id int IDENTITY PRIMARY KEY,PrincipalId int NOT NULL REFERENCES dbo.TkTicket(Id),RelacionadoId int NOT NULL REFERENCES dbo.TkTicket(Id),Obligatoria bit NOT NULL,Activa bit NOT NULL,Motivo nvarchar(500) NOT NULL,AutorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Fecha datetimeoffset NOT NULL,Retirada datetimeoffset NULL,RetiradaPorId int NULL REFERENCES dbo.Usuarios(idCliente),MotivoRetiro nvarchar(500) NULL,Version rowversion NOT NULL,CONSTRAINT CK_TkRelacionTicket_Distintos CHECK(PrincipalId<>RelacionadoId));
 CREATE UNIQUE INDEX UX_TkRelacionTicket_Activa ON dbo.TkRelacionTicket(PrincipalId,RelacionadoId) WHERE Activa=1;
 CREATE INDEX IX_TkRelacionTicket_Destino ON dbo.TkRelacionTicket(RelacionadoId,Activa);
END;
IF OBJECT_ID(N'dbo.TkConocimiento',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkConocimiento(Id int IDENTITY PRIMARY KEY,AreaId int NOT NULL REFERENCES dbo.TkArea(Id),CategoriaId int NULL,Titulo nvarchar(180) NOT NULL,Contenido nvarchar(max) NOT NULL,Estado nvarchar(20) NOT NULL,AutorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),EditorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Creado datetimeoffset NOT NULL,Actualizado datetimeoffset NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT FK_TkConocimiento_Categoria FOREIGN KEY(CategoriaId,AreaId) REFERENCES dbo.TkCategoria(Id,AreaId),CONSTRAINT CK_TkConocimiento_Estado CHECK(Estado IN(N'Borrador',N'Publicado',N'Archivado')));
 CREATE INDEX IX_TkConocimiento_Area_Estado ON dbo.TkConocimiento(AreaId,Estado,Actualizado);
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_TkTicket_Evaluacion')
 ALTER TABLE dbo.TkTicket ADD CONSTRAINT CK_TkTicket_Evaluacion CHECK(Impacto BETWEEN 1 AND 3 AND Urgencia BETWEEN 1 AND 3 AND (RespuestaObjetivoMinutos IS NULL OR RespuestaObjetivoMinutos>0) AND (ResolucionObjetivoMinutos IS NULL OR ResolucionObjetivoMinutos>=RespuestaObjetivoMinutos));
INSERT dbo.TkTipoSolicitud(Codigo,Nombre,Activo)
SELECT t.Codigo,t.Nombre,1 FROM (VALUES
 (N'INCIDENTE',N'Incidente'),(N'REQUERIMIENTO',N'Requerimiento'),(N'ADMINISTRATIVA',N'Solicitud administrativa'),
 (N'CORRECTIVO',N'Mantenimiento correctivo'),(N'PREVENTIVO',N'Mantenimiento preventivo'),(N'PROBLEMA',N'Problema'),
 (N'CAMBIO',N'Gestión de cambio'),(N'PROYECTO',N'Proyecto'),(N'EMERGENCIA',N'Emergencia')) t(Codigo,Nombre)
WHERE NOT EXISTS(SELECT 1 FROM dbo.TkTipoSolicitud x WHERE x.Codigo=t.Codigo);
-- No se cambian los SLA vigentes, permisos, estados ni contenidos de los casos existentes.
-- La matriz y los acuerdos en minutos se habilitan cuando la institución los parametriza.
