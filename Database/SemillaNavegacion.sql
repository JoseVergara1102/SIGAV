SET XACT_ABORT ON;
DECLARE @Seed TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Padre nvarchar(80),Icono nvarchar(40),Orden int,Area nvarchar(80),Controlador nvarchar(80),Accion nvarchar(80),Implementado bit);
INSERT INTO @Seed VALUES
(N'inicio',N'Inicio',NULL,N'house',0,NULL,NULL,NULL,1),
(N'inicio.panel',N'Panel principal',N'inicio',N'layout-dashboard',0,N'',N'Home',N'Index',1),
(N'inicio.dashboard',N'Dashboard general',N'inicio',N'chart-no-axes-combined',10,N'',N'Home',N'Dashboard',1),
(N'cfg',N'Configuración',NULL,N'settings',10,NULL,NULL,NULL,1),
(N'cfg.usuarios',N'Usuarios',N'cfg',N'users',0,N'Configuracion',N'Usuarios',N'Index',1),
(N'cfg.roles',N'Roles',N'cfg',N'shield-check',10,N'Configuracion',N'Roles',N'Index',1),
(N'cfg.permisos',N'Permisos',N'cfg',N'key-round',20,N'Configuracion',N'Permisos',N'Index',1),
(N'cfg.tipos',N'Tipos de identificación',N'cfg',N'contact-round',30,N'Configuracion',N'TiposIdentificacion',N'Index',1),
(N'cfg.modulos',N'Gestión de módulos',N'cfg',N'panels-top-left',40,N'Configuracion',N'Modulos',N'Index',1),
(N'cfg.submodulos',N'Gestión de submódulos',N'cfg',N'list-tree',50,N'Configuracion',N'Submodulos',N'Index',1),
(N'cfg.parametros',N'Parámetros generales',N'cfg',N'sliders-horizontal',60,NULL,NULL,NULL,0),
(N'cfg.institucion',N'Información institucional',N'cfg',N'building-2',70,N'Configuracion',N'Institucion',N'Index',1),
(N'cfg.auditoria',N'Auditoría del sistema',N'cfg',N'history',80,N'Configuracion',N'Auditoria',N'Index',1),
(N'th',N'Talento humano',NULL,N'users-round',20,NULL,NULL,NULL,1),
(N'th.dashboard',N'Dashboard',N'th',N'layout-dashboard',0,N'TalentoHumano',N'Panel',N'Index',1),
(N'th.empleados',N'Gestión de empleados',N'th',N'folder',10,NULL,NULL,NULL,0),
(N'th.cargos',N'Cargos',N'th',N'folder',20,NULL,NULL,NULL,0),
(N'th.dependencias',N'Dependencias',N'th',N'folder',30,NULL,NULL,NULL,0),
(N'th.contratos',N'Contratos laborales',N'th',N'folder',40,NULL,NULL,NULL,0),
(N'th.documentos',N'Gestión documental',N'th',N'folder',50,NULL,NULL,NULL,0),
(N'th.vacaciones',N'Vacaciones y permisos',N'th',N'folder',60,NULL,NULL,NULL,0),
(N'th.capacitaciones',N'Capacitaciones',N'th',N'folder',70,NULL,NULL,NULL,0),
(N'th.evaluaciones',N'Evaluaciones de desempeño',N'th',N'folder',80,NULL,NULL,NULL,0),
(N'th.reportes',N'Reportes',N'th',N'chart-no-axes-combined',90,NULL,NULL,NULL,0),
(N'cal',N'Calidad',NULL,N'badge-check',30,NULL,NULL,NULL,1),
(N'cal.dashboard',N'Dashboard',N'cal',N'layout-dashboard',0,N'Calidad',N'Panel',N'Index',1),
(N'cal.documentos',N'Gestión documental',N'cal',N'folder',10,NULL,NULL,NULL,0),
(N'cal.procesos',N'Procesos y procedimientos',N'cal',N'folder',20,NULL,NULL,NULL,0),
(N'cal.indicadores',N'Indicadores de gestión',N'cal',N'folder',30,NULL,NULL,NULL,0),
(N'cal.auditorias',N'Auditorías internas',N'cal',N'folder',40,NULL,NULL,NULL,0),
(N'cal.mejoramiento',N'Planes de mejoramiento',N'cal',N'folder',50,NULL,NULL,NULL,0),
(N'cal.riesgos',N'Gestión de riesgos',N'cal',N'folder',60,NULL,NULL,NULL,0),
(N'cal.seguridad',N'Seguridad del paciente',N'cal',N'folder',70,NULL,NULL,NULL,0),
(N'cal.reportes',N'Reportes',N'cal',N'chart-no-axes-combined',80,NULL,NULL,NULL,0),
(N'af',N'Activo fijo',NULL,N'package',40,NULL,NULL,NULL,1),
(N'af.dashboard',N'Dashboard',N'af',N'layout-dashboard',0,N'ActivoFijo',N'Panel',N'Index',1),
(N'af.registro',N'Registro de activos',N'af',N'folder',10,NULL,NULL,NULL,0),
(N'af.clasificacion',N'Clasificación de activos',N'af',N'folder',20,NULL,NULL,NULL,0),
(N'af.categorias',N'Categorías y subcategorías',N'af',N'folder',30,NULL,NULL,NULL,0),
(N'af.sedes',N'Sedes y ubicaciones',N'af',N'folder',40,NULL,NULL,NULL,0),
(N'af.responsables',N'Responsables de activos',N'af',N'folder',50,NULL,NULL,NULL,0),
(N'af.asignacion',N'Asignación de activos',N'af',N'folder',60,NULL,NULL,NULL,0),
(N'af.traslados',N'Traslados',N'af',N'folder',70,NULL,NULL,NULL,0),
(N'af.inventarios',N'Inventarios físicos',N'af',N'folder',80,NULL,NULL,NULL,0),
(N'af.mantenimiento',N'Mantenimientos preventivos y correctivos',N'af',N'folder',90,NULL,NULL,NULL,0),
(N'af.depreciacion',N'Depreciación',N'af',N'folder',100,NULL,NULL,NULL,0),
(N'af.bajas',N'Bajas de activos',N'af',N'folder',110,NULL,NULL,NULL,0),
(N'af.historial',N'Historial de movimientos',N'af',N'folder',120,NULL,NULL,NULL,0),
(N'af.etiquetas',N'Etiquetas y códigos QR',N'af',N'folder',130,NULL,NULL,NULL,0),
(N'af.reportes',N'Reportes',N'af',N'chart-no-axes-combined',140,NULL,NULL,NULL,0);
DECLARE @Nuevos int = 0;
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT s.Codigo,s.Nombre,NULL,s.Icono,s.Orden,s.Area,s.Controlador,s.Accion,s.Implementado,1,1 FROM @Seed s WHERE s.Padre IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=s.Codigo);
SET @Nuevos=@@ROWCOUNT;
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT s.Codigo,s.Nombre,p.Id,s.Icono,s.Orden,s.Area,s.Controlador,s.Accion,s.Implementado,1,1 FROM @Seed s JOIN dbo.NavModulos p ON p.Codigo=s.Padre WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=s.Codigo);
SET @Nuevos=@Nuevos+@@ROWCOUNT;
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m JOIN @Seed s ON s.Codigo=m.Codigo
WHERE (r.nombre=N'Administrador' OR (r.nombre=N'Usuario' AND m.Codigo IN(N'inicio',N'inicio.panel',N'inicio.dashboard')))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
IF NOT EXISTS(SELECT 1 FROM dbo.NavInstitucion)
INSERT dbo.NavInstitucion(Nombre,Sigla,Lema,ColorPrimario,ColorSidebar) VALUES(N'Institución de salud',N'SigavCCV',N'Gestión administrativa institucional',N'#176b87',N'#102c46');
-- Los avisos de ejemplo no se publican como notificaciones operativas.
IF @Nuevos>0 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)
VALUES(TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'),N'Sistema',N'Navegacion',N'Instalacion',N'Inicial',N'Módulos y permisos iniciales creados sin modificar cuentas existentes.');

