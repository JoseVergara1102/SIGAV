SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.NavModulos',N'U') IS NULL THROW 50001,N'Inicializa primero la seguridad y navegación.',1;
IF COL_LENGTH(N'dbo.Sedes',N'Version') IS NULL ALTER TABLE dbo.Sedes ADD Version rowversion NOT NULL;
IF COL_LENGTH(N'dbo.Dependencias',N'Version') IS NULL ALTER TABLE dbo.Dependencias ADD Version rowversion NOT NULL;
IF COL_LENGTH(N'dbo.NavAvisos',N'Version') IS NULL ALTER TABLE dbo.NavAvisos ADD Version rowversion NOT NULL;
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NULL
 CREATE TABLE dbo.SistemaParametros(Id int PRIMARY KEY, SesionMinutos int NOT NULL,MaxArchivoMb int NOT NULL,MaxAdjuntosTicket int NOT NULL,ReaperturaDias int NOT NULL,RecibirTickets bit NOT NULL,NombreMesa nvarchar(100) NOT NULL,CorreoSoporte nvarchar(150) NULL,MensajePortal nvarchar(1000) NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT CK_SistemaParametros CHECK(Id=1 AND SesionMinutos BETWEEN 5 AND 120 AND MaxArchivoMb BETWEEN 1 AND 10 AND MaxAdjuntosTicket BETWEEN 5 AND 100 AND ReaperturaDias BETWEEN 1 AND 90));
IF NOT EXISTS(SELECT 1 FROM dbo.SistemaParametros WHERE Id=1)INSERT dbo.SistemaParametros(Id,SesionMinutos,MaxArchivoMb,MaxAdjuntosTicket,ReaperturaDias,RecibirTickets,NombreMesa,MensajePortal)VALUES(1,30,8,30,7,1,N'Mesa de servicio institucional',N'Describe tu solicitud y adjunta las evidencias necesarias para ayudarte.');
IF OBJECT_ID(N'dbo.TkArea',N'U') IS NULL CREATE TABLE dbo.TkArea(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(30) NOT NULL UNIQUE,Nombre nvarchar(100) NOT NULL,Activa bit NOT NULL,Version rowversion NOT NULL);
IF OBJECT_ID(N'dbo.TkCategoria',N'U') IS NULL CREATE TABLE dbo.TkCategoria(Id int IDENTITY PRIMARY KEY,AreaId int NOT NULL REFERENCES dbo.TkArea(Id),Nombre nvarchar(120) NOT NULL,Ayuda nvarchar(500) NULL,Activa bit NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_TkCategoria UNIQUE(AreaId,Nombre),CONSTRAINT AK_TkCategoria UNIQUE(Id,AreaId));
IF OBJECT_ID(N'dbo.TkPrioridad',N'U') IS NULL CREATE TABLE dbo.TkPrioridad(Id int IDENTITY PRIMARY KEY,Nombre nvarchar(30) NOT NULL UNIQUE,Nivel int NOT NULL CHECK(Nivel BETWEEN 1 AND 10),Activa bit NOT NULL,Version rowversion NOT NULL);
IF OBJECT_ID(N'dbo.TkSla',N'U') IS NULL CREATE TABLE dbo.TkSla(Id int IDENTITY PRIMARY KEY,AreaId int NOT NULL REFERENCES dbo.TkArea(Id),PrioridadId int NOT NULL REFERENCES dbo.TkPrioridad(Id),RespuestaHoras int NOT NULL,ResolucionHoras int NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_TkSla UNIQUE(AreaId,PrioridadId),CONSTRAINT CK_TkSla CHECK(RespuestaHoras BETWEEN 1 AND 720 AND ResolucionHoras BETWEEN 1 AND 2160 AND ResolucionHoras>=RespuestaHoras));
IF OBJECT_ID(N'dbo.TkAgente',N'U') IS NULL CREATE TABLE dbo.TkAgente(Id int IDENTITY PRIMARY KEY,AreaId int NOT NULL REFERENCES dbo.TkArea(Id),UsuarioId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Coordina bit NOT NULL,Activo bit NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_TkAgente UNIQUE(AreaId,UsuarioId));
IF OBJECT_ID(N'dbo.TkTicket',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkTicket(Id int IDENTITY PRIMARY KEY,Titulo nvarchar(180) NOT NULL,Descripcion nvarchar(max) NOT NULL,SolicitanteId int NOT NULL REFERENCES dbo.Usuarios(idCliente),AreaId int NOT NULL REFERENCES dbo.TkArea(Id),CategoriaId int NOT NULL,PrioridadId int NOT NULL REFERENCES dbo.TkPrioridad(Id),AsignadoId int NULL REFERENCES dbo.Usuarios(idCliente),SedeId int NULL REFERENCES dbo.Sedes(Id),DependenciaId int NULL REFERENCES dbo.Dependencias(Id),ReferenciaActivo nvarchar(80) NULL,Estado nvarchar(30) NOT NULL,Creado datetimeoffset NOT NULL,Actualizado datetimeoffset NOT NULL,VenceRespuesta datetimeoffset NOT NULL,VenceResolucion datetimeoffset NOT NULL,PrimeraRespuesta datetimeoffset NULL,Resuelto datetimeoffset NULL,Cerrado datetimeoffset NULL,Reaperturas int NOT NULL,Calificacion int NULL,ComentarioCalificacion nvarchar(1000) NULL,Version rowversion NOT NULL,
 CONSTRAINT FK_TkTicket_Categoria FOREIGN KEY(CategoriaId,AreaId) REFERENCES dbo.TkCategoria(Id,AreaId),
 CONSTRAINT CK_TkTicket_Estado CHECK(Estado IN(N'Nuevo',N'Asignado',N'En atención',N'En espera',N'Resuelto',N'Cerrado',N'Cancelado')),
 CONSTRAINT CK_TkTicket_Calificacion CHECK(Calificacion IS NULL OR Calificacion BETWEEN 1 AND 5),
 CONSTRAINT CK_TkTicket_Plafos CHECK(VenceRespuesta>=Creado AND VenceResolucion>=VenceRespuesta AND Reaperturas>=0));
 CREATE INDEX IX_TkTicket_Area_Estado_Creado ON dbo.TkTicket(AreaId,Estado,Creado);
 CREATE INDEX IX_TkTicket_Solicitante_Creado ON dbo.TkTicket(SolicitanteId,Creado);
 CREATE INDEX IX_TkTicket_Asignado_Estado ON dbo.TkTicket(AsignadoId,Estado);
 CREATE INDEX IX_TkTicket_VenceResolucion ON dbo.TkTicket(VenceResolucion);
END;
IF OBJECT_ID(N'dbo.TkMensaje',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkMensaje(Id int IDENTITY PRIMARY KEY,TicketId int NOT NULL REFERENCES dbo.TkTicket(Id),AutorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Cuerpo nvarchar(max) NOT NULL,Interno bit NOT NULL,Fecha datetimeoffset NOT NULL);
 CREATE INDEX IX_TkMensaje_Ticket_Fecha ON dbo.TkMensaje(TicketId,Fecha);
END;
IF OBJECT_ID(N'dbo.TkEvento',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkEvento(Id int IDENTITY PRIMARY KEY,TicketId int NOT NULL REFERENCES dbo.TkTicket(Id),AutorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Detalle nvarchar(500) NOT NULL,Fecha datetimeoffset NOT NULL);
 CREATE INDEX IX_TkEvento_Ticket_Fecha ON dbo.TkEvento(TicketId,Fecha);
END;
IF OBJECT_ID(N'dbo.TkAdjunto',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkAdjunto(Id int IDENTITY PRIMARY KEY,TicketId int NOT NULL REFERENCES dbo.TkTicket(Id),AutorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Nombre nvarchar(180) NOT NULL,Clave nvarchar(50) NOT NULL UNIQUE,Tipo nvarchar(40) NOT NULL,Sha256 nvarchar(64) NOT NULL,Bytes bigint NOT NULL,Interno bit NOT NULL,Fecha datetimeoffset NOT NULL);
 CREATE INDEX IX_TkAdjunto_Ticket ON dbo.TkAdjunto(TicketId);
END;
IF OBJECT_ID(N'dbo.TkVersionEsquema',N'U') IS NULL CREATE TABLE dbo.TkVersionEsquema(Version nvarchar(40) NOT NULL PRIMARY KEY,Fecha datetimeoffset NOT NULL);
IF NOT EXISTS(SELECT 1 FROM dbo.TkVersionEsquema WHERE Version=N'TK-2026-01')
BEGIN
DECLARE @Areas TABLE(Codigo nvarchar(30),Nombre nvarchar(100));
INSERT @Areas VALUES(N'TH',N'Talento Humano'),(N'BIO',N'Biomédica'),(N'MNT',N'Mantenimiento'),(N'SIS',N'Sistemas');
INSERT dbo.TkArea(Codigo,Nombre,Activa)SELECT Codigo,Nombre,1 FROM @Areas a WHERE NOT EXISTS(SELECT 1 FROM dbo.TkArea x WHERE x.Codigo=a.Codigo);
DECLARE @Categorias TABLE(Area nvarchar(30),Nombre nvarchar(120));
INSERT @Categorias VALUES(N'TH',N'Certificados y solicitudes laborales'),(N'TH',N'Novedades y documentos'),(N'TH',N'Consultas de talento humano'),(N'BIO',N'Falla de equipo biomédico'),(N'BIO',N'Mantenimiento y verificación biomédica'),(N'MNT',N'Infraestructura e instalaciones'),(N'MNT',N'Mantenimiento correctivo'),(N'SIS',N'Soporte software'),(N'SIS',N'Soporte técnico'),(N'SIS',N'Accesos y conectividad');
INSERT dbo.TkCategoria(AreaId,Nombre,Activa)SELECT a.Id,c.Nombre,1 FROM @Categorias c JOIN dbo.TkArea a ON a.Codigo=c.Area WHERE NOT EXISTS(SELECT 1 FROM dbo.TkCategoria x WHERE x.AreaId=a.Id AND x.Nombre=c.Nombre);
DECLARE @Prioridades TABLE(Nombre nvarchar(30),Nivel int,Respuesta int,Resolucion int);
INSERT @Prioridades VALUES(N'Baja',1,24,120),(N'Normal',2,8,48),(N'Alta',3,4,24),(N'Crítica',4,1,8);
INSERT dbo.TkPrioridad(Nombre,Nivel,Activa)SELECT Nombre,Nivel,1 FROM @Prioridades p WHERE NOT EXISTS(SELECT 1 FROM dbo.TkPrioridad x WHERE x.Nombre=p.Nombre);
INSERT dbo.TkSla(AreaId,PrioridadId,RespuestaHoras,ResolucionHoras)SELECT a.Id,p.Id,d.Respuesta,d.Resolucion FROM dbo.TkArea a CROSS JOIN dbo.TkPrioridad p JOIN @Prioridades d ON d.Nombre=p.Nombre WHERE NOT EXISTS(SELECT 1 FROM dbo.TkSla s WHERE s.AreaId=a.Id AND s.PrioridadId=p.Id);
INSERT dbo.TkVersionEsquema(Version,Fecha)VALUES(N'TK-2026-01',SYSDATETIMEOFFSET());
END;
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE nombre=N'Agente de tickets')INSERT dbo.Roles(nombre,estado)VALUES(N'Agente de tickets',1);
DECLARE @Nav TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Padre nvarchar(80),Icono nvarchar(40),Orden int,Area nvarchar(80),Controlador nvarchar(80),Accion nvarchar(80),Visible bit);
INSERT @Nav VALUES
(N'tk',N'Gestión de tickets',NULL,N'circle-help',50,NULL,NULL,NULL,1),
(N'cfg.nav.organizacion',N'Organización institucional',N'cfg',N'building-2',25,NULL,NULL,NULL,1),
(N'cfg.nav.servicio',N'Servicios y comunicación',N'cfg',N'circle-help',30,NULL,NULL,NULL,1),
(N'cfg.dashboard',N'Centro de configuración',N'cfg',N'layout-dashboard',0,N'Configuracion',N'Panel',N'Index',1),
(N'cfg.sedes',N'Sedes institucionales',N'cfg',N'building-2',25,N'Configuracion',N'Sedes',N'Index',1),
(N'cfg.dependencias',N'Dependencias y servicios',N'cfg',N'list-tree',26,N'Configuracion',N'Dependencias',N'Index',1),
(N'cfg.avisos',N'Avisos institucionales',N'cfg',N'bell',30,N'Configuracion',N'Avisos',N'Index',1),
(N'cfg.parametros',N'Parámetros generales',N'cfg',N'sliders-horizontal',40,N'Configuracion',N'Parametros',N'Index',1),
(N'cfg.tickets',N'Mesa de servicio y SLA',N'cfg',N'circle-help',50,N'Configuracion',N'MesaServicio',N'Index',1),
(N'tk.dashboard',N'Panel de tickets',N'tk',N'layout-dashboard',0,N'Tickets',N'Panel',N'Index',1),
(N'tk.mis',N'Mis solicitudes',N'tk',N'folder',10,N'Tickets',N'Casos',N'Index',1),
(N'tk.bandeja',N'Bandeja de atención',N'tk',N'users',20,N'Tickets',N'Bandeja',N'Index',1),
(N'tk.indicadores',N'Indicadores por área',N'tk',N'chart-no-axes-combined',30,N'Tickets',N'Indicadores',N'Index',1),
(N'tk.global',N'Acceso global a casos de todas las áreas',N'tk',N'lock-keyhole',90,NULL,NULL,NULL,0);
INSERT dbo.NavModulos(Codigo,Nombre,Icono,Orden,Implementado,Activo,Visible)SELECT Codigo,Nombre,Icono,Orden,1,1,Visible FROM @Nav n WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
-- Solo completar rutas nuevas o la opción de parámetros antes pendiente.
UPDATE m SET Nombre=n.Nombre,Area=n.Area,Controlador=n.Controlador,Accion=n.Accion,Implementado=1 FROM dbo.NavModulos m JOIN @Nav n ON n.Codigo=m.Codigo WHERE m.Controlador IS NULL AND n.Controlador IS NOT NULL;
UPDATE m SET PadreId=p.Id FROM dbo.NavModulos m JOIN @Nav n ON n.Codigo=m.Codigo JOIN dbo.NavModulos p ON p.Codigo=n.Padre WHERE m.PadreId IS NULL;
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,CASE WHEN r.nombre=N'Administrador' OR m.Codigo=N'tk.mis' THEN 1 ELSE 0 END,CASE WHEN r.nombre IN(N'Administrador',N'Agente de tickets') OR m.Codigo=N'tk.mis' THEN 1 ELSE 0 END,0,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' OR m.Codigo=N'tk.mis' THEN 1 ELSE 0 END,CASE WHEN r.nombre IN(N'Administrador',N'Agente de tickets') THEN 1 ELSE 0 END,0
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m JOIN @Nav n ON n.Codigo=m.Codigo WHERE
(r.nombre=N'Administrador' OR m.Codigo IN(N'tk',N'tk.dashboard',N'tk.mis') OR r.nombre=N'Agente de tickets' AND m.Codigo IN(N'tk.bandeja',N'tk.indicadores'))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);

UPDATE n SET PadreId=g.Id FROM dbo.NavModulos n JOIN dbo.NavModulos p ON p.Id=n.PadreId JOIN dbo.NavModulos g ON g.Codigo=CASE WHEN n.Codigo IN(N'cfg.sedes',N'cfg.dependencias') THEN N'cfg.nav.organizacion' ELSE N'cfg.nav.servicio' END
WHERE p.Codigo=N'cfg' AND n.Codigo IN(N'cfg.sedes',N'cfg.dependencias',N'cfg.avisos',N'cfg.tickets');
UPDATE dbo.NavModulos SET Descripcion=CASE Codigo
 WHEN N'cfg.usuarios' THEN N'Administra las cuentas, los datos de identificación y el estado de acceso de los funcionarios.'
 WHEN N'cfg.roles' THEN N'Define los perfiles de trabajo y agrupa las responsabilidades de acceso.'
 WHEN N'cfg.permisos' THEN N'Autoriza consultas y operaciones por rol, módulo y funcionalidad.'
 WHEN N'cfg.tipos' THEN N'Organiza los tipos de identificación utilizados por las cuentas y registros institucionales.'
 WHEN N'cfg.modulos' THEN N'Organiza los módulos principales, sus iconos, rutas, orden y disponibilidad.'
 WHEN N'cfg.submodulos' THEN N'Administra categorías y funcionalidades dentro de cada módulo.'
 WHEN N'cfg.sedes' THEN N'Mantén el catálogo compartido de sedes de la institución.'
 WHEN N'cfg.dependencias' THEN N'Organiza dependencias y servicios dentro de las sedes institucionales.'
 WHEN N'cfg.avisos' THEN N'Publica, actualiza o retira los mensajes de las notificaciones institucionales.'
 WHEN N'cfg.parametros' THEN N'Define la duración de las sesiones, la radicación, los límites de archivos y la orientación del portal.'
 WHEN N'cfg.tickets' THEN N'Configura las áreas de atención, servicios, agentes, prioridades y acuerdos de servicio.'
 WHEN N'cfg.institucion' THEN N'Actualiza la identidad, el contacto, el logotipo y los colores institucionales.'
 WHEN N'cfg.auditoria' THEN N'Consulta la trazabilidad de los cambios y las operaciones administrativas.'
 ELSE Descripcion END
WHERE Descripcion IS NULL AND Codigo IN(N'cfg.usuarios',N'cfg.roles',N'cfg.permisos',N'cfg.tipos',N'cfg.modulos',N'cfg.submodulos',N'cfg.sedes',N'cfg.dependencias',N'cfg.avisos',N'cfg.parametros',N'cfg.tickets',N'cfg.institucion',N'cfg.auditoria');