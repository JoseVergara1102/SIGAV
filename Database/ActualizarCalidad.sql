SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.NavModulos',N'U') IS NULL THROW 50001,N'Inicializa la navegación institucional antes de instalar Calidad.',1;
IF OBJECT_ID(N'dbo.CalRegistros',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalRegistros(
 Id int IDENTITY PRIMARY KEY, Tipo nvarchar(30) NOT NULL, Codigo nvarchar(40) NOT NULL,
 Titulo nvarchar(180) NOT NULL, Proceso nvarchar(120) NOT NULL, Responsable nvarchar(120) NOT NULL,
 Prioridad nvarchar(20) NOT NULL, Estado nvarchar(20) NOT NULL,
 Fecha datetime2 NOT NULL, Vencimiento datetime2 NULL, Descripcion nvarchar(4000) NOT NULL,
 Analisis nvarchar(4000) NULL, Control nvarchar(2000) NULL, Revision nvarchar(30) NULL, Enlace nvarchar(500) NULL,
 Numerador decimal(18,4) NULL, Denominador decimal(18,4) NULL, Meta decimal(7,4) NULL, MetaMinima bit NOT NULL,
 Probabilidad int NULL, Impacto int NULL, CreadoPor nvarchar(100) NOT NULL,
 Creado datetimeoffset NOT NULL, Actualizado datetimeoffset NOT NULL, Version rowversion NOT NULL,
 CONSTRAINT CK_CalRegistros_Tipo CHECK(Tipo IN(N'documentos',N'procesos',N'indicadores',N'auditorias',N'mejoramiento',N'riesgos',N'seguridad')),
 CONSTRAINT CK_CalRegistros_Estado CHECK(Estado IN(N'Borrador',N'En gestión',N'En revisión',N'Cerrado',N'Anulado')),
 CONSTRAINT CK_CalRegistros_Prioridad CHECK(Prioridad IN(N'Baja',N'Media',N'Alta',N'Crítica')),
 CONSTRAINT CK_CalRegistros_Fechas CHECK(Vencimiento IS NULL OR Vencimiento>=Fecha),
 CONSTRAINT CK_CalRegistros_Medicion CHECK((Numerador IS NULL OR Numerador>=0) AND (Denominador IS NULL OR Denominador>0) AND (Meta IS NULL OR Meta BETWEEN 0 AND 100)),
 CONSTRAINT CK_CalRegistros_Riesgo CHECK((Probabilidad IS NULL OR Probabilidad BETWEEN 1 AND 5) AND (Impacto IS NULL OR Impacto BETWEEN 1 AND 5)));
 CREATE UNIQUE INDEX IX_CalRegistros_Tipo_Codigo ON dbo.CalRegistros(Tipo,Codigo);
 CREATE INDEX IX_CalRegistros_Tipo_Estado_Vencimiento ON dbo.CalRegistros(Tipo,Estado,Vencimiento);
END;
IF OBJECT_ID(N'dbo.CalSeguimientos',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalSeguimientos(Id int IDENTITY PRIMARY KEY,RegistroId int NOT NULL,Fecha datetimeoffset NOT NULL,
 Usuario nvarchar(100) NOT NULL,Nota nvarchar(4000) NOT NULL,Estado nvarchar(20) NOT NULL,
 CONSTRAINT FK_CalSeguimientos_Registro FOREIGN KEY(RegistroId) REFERENCES dbo.CalRegistros(Id));
 CREATE INDEX IX_CalSeguimientos_RegistroId_Fecha ON dbo.CalSeguimientos(RegistroId,Fecha);
END;
IF COL_LENGTH(N'dbo.CalRegistros',N'DatosJson') IS NULL
 ALTER TABLE dbo.CalRegistros ADD DatosJson nvarchar(max) NOT NULL CONSTRAINT DF_CalRegistros_DatosJson DEFAULT (NCHAR(123)+NCHAR(125));
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_CalRegistros_DatosJson' AND parent_object_id=OBJECT_ID(N'dbo.CalRegistros'))
 EXEC(N'ALTER TABLE dbo.CalRegistros WITH CHECK ADD CONSTRAINT CK_CalRegistros_DatosJson CHECK(ISJSON(DatosJson)=1)');
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_CalRegistros_Tipo' AND parent_object_id=OBJECT_ID(N'dbo.CalRegistros'))
 ALTER TABLE dbo.CalRegistros DROP CONSTRAINT CK_CalRegistros_Tipo;
ALTER TABLE dbo.CalRegistros WITH CHECK ADD CONSTRAINT CK_CalRegistros_Tipo CHECK(Tipo IN(N'procesos',N'documentos',N'habilitacion',N'acreditacion',N'seguridad',N'pamec',N'auditorias',N'indicadores',N'riesgos',N'mejoramiento',N'pqrsf',N'humanizacion',N'normativa',N'guias',N'vigilancia',N'capacitaciones',N'comites',N'hallazgos',N'cambios',N'continuidad',N'direccion'));
IF OBJECT_ID(N'dbo.CalCompromisos',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalCompromisos(Id int IDENTITY PRIMARY KEY,RegistroId int NOT NULL,Descripcion nvarchar(250) NOT NULL,
 Responsable nvarchar(120) NOT NULL,Vencimiento datetime2 NOT NULL,Completado bit NOT NULL,Resultado nvarchar(2000) NULL,
 CompletadoEn datetimeoffset NULL,Version rowversion NOT NULL,
 CONSTRAINT FK_CalCompromisos_Registro FOREIGN KEY(RegistroId) REFERENCES dbo.CalRegistros(Id));
 CREATE INDEX IX_CalCompromisos_RegistroId_Completado_Vencimiento ON dbo.CalCompromisos(RegistroId,Completado,Vencimiento);
END;
IF OBJECT_ID(N'dbo.CalEvidencias',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalEvidencias(Id int IDENTITY PRIMARY KEY,RegistroId int NOT NULL,Nombre nvarchar(180) NOT NULL,
 Clave nvarchar(80) NOT NULL,Sha256 nvarchar(64) NOT NULL,Bytes bigint NOT NULL,Usuario nvarchar(100) NOT NULL,Fecha datetimeoffset NOT NULL,
 CONSTRAINT FK_CalEvidencias_Registro FOREIGN KEY(RegistroId) REFERENCES dbo.CalRegistros(Id));
 CREATE UNIQUE INDEX IX_CalEvidencias_Clave ON dbo.CalEvidencias(Clave);
END;
IF OBJECT_ID(N'dbo.CalConfiguracion',N'U') IS NULL
 CREATE TABLE dbo.CalConfiguracion(Id int NOT NULL PRIMARY KEY,DiasAlerta int NOT NULL,DiasPqrsf int NOT NULL,
 MaxArchivoMb int NOT NULL,ExigirCompromisosCerrados bit NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT CK_CalConfiguracion_Id CHECK(Id=1),CONSTRAINT CK_CalConfiguracion_Rangos CHECK(DiasAlerta BETWEEN 1 AND 90 AND DiasPqrsf BETWEEN 1 AND 365 AND MaxArchivoMb BETWEEN 1 AND 20));
IF NOT EXISTS(SELECT 1 FROM dbo.CalConfiguracion WHERE Id=1)
 INSERT dbo.CalConfiguracion(Id,DiasAlerta,DiasPqrsf,MaxArchivoMb,ExigirCompromisosCerrados) VALUES(1,15,15,10,1);
IF OBJECT_ID(N'dbo.CalRevisiones',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalRevisiones(Id int IDENTITY PRIMARY KEY,RegistroId int NOT NULL,DatosJson nvarchar(max) NOT NULL,
 Usuario nvarchar(100) NOT NULL,Fecha datetimeoffset NOT NULL,
 CONSTRAINT FK_CalRevisiones_Registro FOREIGN KEY(RegistroId) REFERENCES dbo.CalRegistros(Id));
 CREATE INDEX IX_CalRevisiones_RegistroId_Fecha ON dbo.CalRevisiones(RegistroId,Fecha);
END;
DECLARE @nav TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Padre nvarchar(80),Icono nvarchar(40),Orden int,Controlador nvarchar(80));
INSERT @nav VALUES
(N'cal',N'Calidad',NULL,N'badge-check',30,NULL),
(N'cal.dashboard',N'Dashboard de calidad',N'cal',N'layout-dashboard',0,N'Panel'),
(N'cal.procesos',N'Gestión de procesos',N'cal',N'list-tree',10,N'Procesos'),
(N'cal.documentos',N'Gestión documental',N'cal',N'folder',20,N'Documentos'),
(N'cal.habilitacion',N'Habilitación de servicios',N'cal',N'building-2',30,N'Habilitacion'),
(N'cal.acreditacion',N'Acreditación en salud',N'cal',N'badge-check',40,N'Acreditacion'),
(N'cal.seguridad',N'Seguridad del paciente',N'cal',N'heart-pulse',50,N'Seguridad'),
(N'cal.pamec',N'PAMEC',N'cal',N'circle-check',60,N'Pamec'),
(N'cal.auditorias',N'Auditorías',N'cal',N'badge-check',70,N'Auditorias'),
(N'cal.indicadores',N'Indicadores de gestión',N'cal',N'chart-no-axes-combined',80,N'Indicadores'),
(N'cal.riesgos',N'Gestión de riesgos',N'cal',N'shield-check',90,N'Riesgos'),
(N'cal.mejoramiento',N'Planes de mejoramiento',N'cal',N'circle-check',100,N'Mejoramiento'),
(N'cal.pqrsf',N'PQRSF',N'cal',N'contact-round',110,N'Pqrsf'),
(N'cal.humanizacion',N'Humanización y experiencia del paciente',N'cal',N'users-round',120,N'Humanizacion'),
(N'cal.normativa',N'Gestión normativa',N'cal',N'folder',130,N'Normativa'),
(N'cal.guias',N'Guías y protocolos clínicos',N'cal',N'heart-pulse',140,N'Guias'),
(N'cal.vigilancia',N'Vigilancia y control sanitario',N'cal',N'shield-check',150,N'Vigilancia'),
(N'cal.capacitaciones',N'Capacitaciones y socializaciones',N'cal',N'users',160,N'Capacitaciones'),
(N'cal.comites',N'Comités institucionales',N'cal',N'users-round',170,N'Comites'),
(N'cal.hallazgos',N'Hallazgos y no conformidades',N'cal',N'search',172,N'Hallazgos'),
(N'cal.cambios',N'Gestión de cambios',N'cal',N'settings',174,N'Cambios'),
(N'cal.continuidad',N'Continuidad de la operación',N'cal',N'shield-check',176,N'Continuidad'),
(N'cal.direccion',N'Revisión por la dirección',N'cal',N'users-round',178,N'Direccion'),
(N'cal.reportes',N'Informes y reportes',N'cal',N'chart-no-axes-combined',180,N'Reportes'),
(N'cal.configuracion',N'Configuración de calidad',N'cal',N'settings',190,N'Configuracion');
INSERT dbo.NavModulos(Codigo,Nombre,Icono,Orden,Implementado,Activo,Visible)
SELECT n.Codigo,n.Nombre,n.Icono,n.Orden,1,1,1 FROM @nav n WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
UPDATE m SET Nombre=n.Nombre,PadreId=CASE WHEN n.Padre IS NULL THEN NULL WHEN m.PadreId IS NULL OR m.PadreId IN(SELECT Id FROM dbo.NavModulos WHERE Codigo IN(N'cal',N'cal.gestion',N'cal.evaluacion',N'cal.mejora')) THEN p.Id ELSE m.PadreId END,Icono=n.Icono,Orden=n.Orden,Implementado=1,
 Area=CASE WHEN n.Controlador IS NULL THEN NULL ELSE N'Calidad' END,Controlador=n.Controlador,Accion=CASE WHEN n.Controlador IS NULL THEN NULL ELSE N'Index' END
FROM dbo.NavModulos m JOIN @nav n ON n.Codigo=m.Codigo LEFT JOIN dbo.NavModulos p ON p.Codigo=n.Padre;
UPDATE dbo.NavModulos SET Visible=0 WHERE Codigo IN(N'cal.gestion',N'cal.evaluacion',N'cal.mejora');
-- Conserva permisos y visibilidad existentes; solo crea permisos administrativos faltantes.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,1,1,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
JOIN @nav n ON n.Codigo=m.Codigo WHERE r.nombre=N'Administrador'
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
