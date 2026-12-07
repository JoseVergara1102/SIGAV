SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.NavModulos',N'U') IS NULL THROW 50001,N'Inicializa la navegación de SIGAV antes de instalar Talento Humano integral.',1;
DECLARE @Nuevos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Descripcion nvarchar(250),Controlador nvarchar(80),Accion nvarchar(80),Padre nvarchar(80),Area nvarchar(80),Orden int);
INSERT @Nuevos VALUES
(N'th.integral',N'Gestión integral',N'Procesos, expedientes, responsables, decisiones y evidencias.',N'GestionIntegral',N'Index',N'th',N'TalentoHumano',190),
(N'th.habilitacion',N'Habilitación del talento humano',N'Requisitos parametrizables, verificación y matriz de cumplimiento.',N'Habilitacion',N'Index',N'th.nav.personas',N'TalentoHumano',80),
(N'th.formacion',N'Capacitaciones y competencias',N'Plan de formación, competencias, participación y evidencias.',N'GestionIntegral',N'Formacion',N'th.nav.desarrollo',N'TalentoHumano',35),
(N'th.asistencia',N'Asistencia y control de horarios',N'Marcaciones referenciadas, inconsistencias y revisión de jornadas.',N'GestionIntegral',N'Asistencia',N'th.nav.operacion',N'TalentoHumano',45),
(N'th.nomina',N'Novedades de nómina',N'Consolidación, aprobación y exportación sin motor de liquidación.',N'GestionIntegral',N'Nomina',N'th.nav.operacion',N'TalentoHumano',75),
(N'th.sst',N'Seguridad y salud en el trabajo',N'Expedientes y evidencias SG-SST bajo permiso específico.',N'GestionIntegral',N'Sst',N'th.nav.desarrollo',N'TalentoHumano',90),
(N'th.bienestar',N'Bienestar laboral',N'Actividades, beneficios y participación institucional.',N'GestionIntegral',N'Bienestar',N'th.nav.desarrollo',N'TalentoHumano',95),
(N'th.disciplinarios',N'Procesos disciplinarios',N'Actuaciones y decisiones bajo acceso restringido.',N'GestionIntegral',N'Disciplinarios',N'th.nav.personas',N'TalentoHumano',90),
(N'th.retiros',N'Retiro y paz y salvo',N'Lista de verificación de activos, accesos y documentación.',N'GestionIntegral',N'Retiros',N'th.nav.personas',N'TalentoHumano',95),
(N'th.privilegios',N'Privilegios clínicos',N'Trazabilidad de autorizaciones institucionales por profesional y servicio.',N'GestionIntegral',N'Privilegios',N'th.nav.personas',N'TalentoHumano',85),
(N'th.dimensionamiento',N'Dimensionamiento de personal',N'Necesidades y disponibilidad por servicio con fuentes verificables.',N'GestionIntegral',N'Dimensionamiento',N'th.nav.operacion',N'TalentoHumano',85),
(N'th.organigrama',N'Organigrama institucional',N'Estructura de cargos, unidades y jefaturas registradas.',N'Ficha',N'Organigrama',N'th.nav.personas',N'TalentoHumano',15),
(N'inicio.guia',N'Guía de módulos y procesos',N'Objetivos, rutas de trabajo, evidencias y responsabilidades del sistema.',N'Guia',N'Index',N'inicio',NULL,60);
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
SELECT n.Codigo,n.Nombre,n.Descripcion,N'folder',COALESCE(p.Id,raiz.Id),n.Orden,1,1,1,n.Area,n.Controlador,n.Accion
FROM @Nuevos n LEFT JOIN dbo.NavModulos p ON p.Codigo=n.Padre LEFT JOIN dbo.NavModulos raiz ON raiz.Codigo=CASE WHEN n.Codigo LIKE N'th.%' THEN N'th' ELSE N'inicio' END
WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
-- Solo se agregan permisos ausentes. Las denegaciones y asignaciones existentes se conservan.
DECLARE @Roles TABLE(Nombre nvarchar(100));INSERT @Roles VALUES(N'SG-SST'),(N'Gestión Disciplinaria'),(N'Dirección Médica');
INSERT dbo.Roles(nombre,estado)SELECT Nombre,1 FROM @Roles r WHERE NOT EXISTS(SELECT 1 FROM dbo.Roles a WHERE a.nombre=r.Nombre);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,CASE WHEN m.Codigo=N'inicio.guia' THEN 0 ELSE 1 END,CASE WHEN m.Codigo=N'inicio.guia' THEN 0 ELSE 1 END,0,
CASE WHEN m.Codigo=N'inicio.guia' THEN 0 ELSE 1 END,CASE WHEN m.Codigo=N'inicio.guia' THEN 0 ELSE 1 END,
CASE WHEN m.Codigo=N'inicio.guia' THEN 0 ELSE 1 END,CASE WHEN m.Codigo=N'inicio.guia' THEN 0 ELSE 1 END
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE m.Codigo IN(SELECT Codigo FROM @Nuevos)
AND (m.Codigo=N'inicio.guia'
 OR r.nombre IN(N'Administrador',N'Talento Humano') AND m.Codigo NOT IN(N'th.sst',N'th.disciplinarios',N'th.privilegios')
 OR r.nombre=N'SG-SST' AND m.Codigo IN(N'th.integral',N'th.sst')
 OR r.nombre=N'Gestión Disciplinaria' AND m.Codigo IN(N'th.integral',N'th.disciplinarios')
 OR r.nombre=N'Dirección Médica' AND m.Codigo IN(N'th.integral',N'th.privilegios',N'th.habilitacion',N'th.dimensionamiento'))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
-- El portal es de autoservicio: no concede consultas administrativas ni acceso a expedientes restringidos.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,0,0,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE r.nombre IN(N'SG-SST',N'Gestión Disciplinaria',N'Dirección Médica') AND m.Codigo IN(N'inicio',N'inicio.panel',N'th',N'th.dashboard')
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,CASE WHEN m.Codigo=N'th.portal' THEN 1 ELSE 0 END,0,0,0,0,0,CASE WHEN m.Codigo=N'th.portal' THEN 1 ELSE 0 END
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE r.nombre=N'Usuario' AND m.Codigo IN(N'th',N'th.portal',N'inicio.guia')
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
IF NOT EXISTS(SELECT 1 FROM dbo.NavAuditoria WHERE Entidad=N'TalentoIntegral' AND Registro=N'TH-INTEGRAL-2026-01')
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues) VALUES(SYSDATETIMEOFFSET(),N'Sistema',N'TalentoIntegral',N'Instalacion',N'TH-INTEGRAL-2026-01',N'Ficha ampliada, requisitos, procesos, guía y portal. Sin colaboradores ni requisitos normativos ficticios.');
