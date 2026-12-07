SET XACT_ABORT ON;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af');
IF @Padre IS NULL THROW 50001,N'Inicializa primero la navegación institucional.',1;
DECLARE @Grupos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Accion nvarchar(80),Orden int);
INSERT @Grupos VALUES(N'af.sistemas',N'Sistemas',N'Sistemas',N'Index',10),(N'af.mantenimiento',N'Mantenimiento',N'Divisiones',N'Mantenimiento',20),(N'af.biomedica',N'Biomédica',N'Divisiones',N'Biomedica',30);
UPDATE m SET Nombre=g.Nombre,PadreId=@Padre,Area=N'ActivoFijo',Controlador=g.Controlador,Accion=g.Accion,Orden=g.Orden,Implementado=1,Activo=1,Visible=1 FROM dbo.NavModulos m JOIN @Grupos g ON g.Codigo=m.Codigo WHERE m.Implementado=0 AND m.Controlador IS NULL;
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT Codigo,Nombre,@Padre,N'package',Orden,N'ActivoFijo',Controlador,Accion,1,1,1 FROM @Grupos g WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=g.Codigo);
DECLARE @Sistemas int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas');
DECLARE @Hijos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Icono nvarchar(40),Orden int);
INSERT @Hijos VALUES
(N'af.sistemas.inventario',N'Equipos y hojas de vida',N'Equipos',N'package',10),
(N'af.sistemas.movimientos',N'Custodia, asignaciones y traslados',N'Movimientos',N'history',20),
(N'af.sistemas.mantenimientos',N'Planes y órdenes de mantenimiento',N'Mantenimientos',N'settings',30),
(N'af.sistemas.incidencias',N'Mesa de ayuda e incidencias',N'Incidencias',N'triangle-alert',40),
(N'af.sistemas.licencias',N'Software y licencias',N'Licencias',N'key-round',50),
(N'af.sistemas.conteos',N'Inventarios físicos',N'Inventarios',N'circle-check',60),
(N'af.sistemas.documentos',N'Archivo de equipos',N'Documentos',N'folder',70),
(N'af.sistemas.bajas',N'Bajas y disposición final',N'Bajas',N'shield-check',80),
(N'af.sistemas.etiquetas',N'Etiquetas e identificación',N'Etiquetas',N'contact-round',90),
(N'af.sistemas.importacion',N'Importación de equipos',N'Importaciones',N'list-tree',100),
(N'af.sistemas.catalogos',N'Categorías, proveedores y ubicaciones',N'Catalogos',N'sliders-horizontal',110),
(N'af.sistemas.reportes',N'Reportes e indicadores',N'Reportes',N'chart-no-axes-combined',120);
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT Codigo,Nombre,@Sistemas,Icono,Orden,N'ActivoFijo',Controlador,N'Index',1,1,1 FROM @Hijos h WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=h.Codigo);
-- Retira únicamente las antiguas opciones vacías del menú plano; conserva sus registros y permisos.
UPDATE dbo.NavModulos SET Visible=0,Activo=0 WHERE Implementado=0 AND Controlador IS NULL AND Codigo IN(N'af.registro',N'af.clasificacion',N'af.categorias',N'af.sedes',N'af.responsables',N'af.asignacion',N'af.traslados',N'af.inventarios',N'af.depreciacion',N'af.bajas',N'af.historial',N'af.etiquetas',N'af.reportes');
DECLARE @Pendientes TABLE(Sufijo nvarchar(30),Nombre nvarchar(100),Orden int);
INSERT @Pendientes VALUES(N'inventario',N'Inventario y hojas de vida',10),(N'mantenimientos',N'Mantenimientos',20),(N'reportes',N'Reportes',30);
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Implementado,Activo,Visible)
SELECT g.Codigo+N'.'+p.Sufijo,p.Nombre,m.Id,N'folder',p.Orden,0,1,1 FROM @Grupos g JOIN dbo.NavModulos m ON m.Codigo=g.Codigo CROSS JOIN @Pendientes p
WHERE g.Codigo<>N'af.sistemas' AND NOT EXISTS(SELECT 1 FROM dbo.NavModulos n WHERE n.Codigo=g.Codigo+N'.'+p.Sufijo);
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE nombre=N'Sistemas')INSERT dbo.Roles(nombre,estado)VALUES(N'Sistemas',1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,CASE WHEN m.Codigo LIKE N'af.sistemas%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE N'af.sistemas%' THEN 1 ELSE 0 END,0,CASE WHEN m.Codigo LIKE N'af.sistemas%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE N'af.sistemas%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE N'af.sistemas%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE N'af.sistemas%' THEN 1 ELSE 0 END
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE ((r.nombre=N'Administrador' AND (m.Codigo IN(N'af',N'af.dashboard',N'af.mantenimiento',N'af.biomedica') OR m.Codigo LIKE N'af.sistemas%' OR m.Codigo LIKE N'af.mantenimiento.%' OR m.Codigo LIKE N'af.biomedica.%')) OR (r.nombre=N'Sistemas' AND (m.Codigo IN(N'af',N'af.dashboard',N'inicio',N'inicio.panel',N'inicio.dashboard') OR m.Codigo LIKE N'af.sistemas%')))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
DECLARE @Categorias TABLE(Nombre nvarchar(100));
INSERT @Categorias VALUES(N'Computador de escritorio'),(N'Portátil'),(N'Servidor'),(N'Monitor'),(N'Impresora'),(N'Escáner'),(N'Switch'),(N'Router'),(N'Firewall'),(N'Punto de acceso'),(N'UPS'),(N'Wacom / tabletas gráficas'),(N'Almacenamiento NAS / SAN'),(N'Telefonía IP'),(N'Periférico'),(N'Equipo virtual');
INSERT dbo.AfCategoria(Nombre,Activa)SELECT Nombre,1 FROM @Categorias c WHERE NOT EXISTS(SELECT 1 FROM dbo.AfCategoria a WHERE a.Nombre=c.Nombre);
IF OBJECT_ID(N'dbo.AfVersionEsquema',N'U') IS NULL CREATE TABLE dbo.AfVersionEsquema(Version nvarchar(50) PRIMARY KEY,Fecha datetimeoffset NOT NULL);
IF NOT EXISTS(SELECT 1 FROM dbo.AfVersionEsquema WHERE Version=N'AF-SISTEMAS-2026-01')
BEGIN
 INSERT dbo.AfVersionEsquema VALUES(N'AF-SISTEMAS-2026-01',TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'));
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)VALUES(TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'),N'Sistema',N'ActivoFijo',N'Instalacion',N'AF-SISTEMAS-2026-01',N'Sistemas habilitado. Estructura de Mantenimiento y Biomédica preparada, sin equipos ficticios.');
END;
