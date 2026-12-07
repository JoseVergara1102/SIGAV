SET XACT_ABORT ON;
IF OBJECT_ID('dbo.ThVersionEsquema','U') IS NULL CREATE TABLE dbo.ThVersionEsquema(Version nvarchar(50) NOT NULL PRIMARY KEY,Fecha datetimeoffset NOT NULL);
IF NOT EXISTS(SELECT 1 FROM dbo.ThVersionEsquema WHERE Version=N'TH-2026-01')
BEGIN
DECLARE @Def TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Accion nvarchar(80),Icono nvarchar(40),Orden int);
INSERT @Def VALUES
(N'th.empleados',N'Colaboradores',N'Empleados',N'Index',N'users',10),
(N'th.cargos',N'Cargos',N'Catalogos',N'Cargos',N'contact-round',20),
(N'th.dependencias',N'Dependencias',N'Catalogos',N'Dependencias',N'list-tree',30),
(N'th.sedes',N'Sedes',N'Catalogos',N'Sedes',N'building-2',40),
(N'th.contratos',N'Contratos laborales',N'Contratos',N'Index',N'folder',50),
(N'th.documentos',N'Documentos y solicitudes',N'Documentos',N'Index',N'folder',60),
(N'th.capacitaciones',N'Cursos normativos',N'Vencimientos',N'Cursos',N'badge-check',70),
(N'th.vencimientos',N'Pólizas y vencimientos',N'Vencimientos',N'Index',N'clock',80),
(N'th.alertas',N'Centro de alertas',N'Alertas',N'Index',N'bell',90),
(N'th.portal',N'Portal del colaborador',N'Portal',N'Index',N'contact-round',100),
(N'th.evaluaciones',N'Evaluación y clima laboral',N'Evaluaciones',N'Index',N'chart-no-axes-combined',110),
(N'th.turnos',N'Cuadro de turnos',N'Turnos',N'Index',N'layout-dashboard',120),
(N'th.ausentismo',N'Ausentismo e importación Excel',N'Ausentismo',N'Index',N'chart-no-axes-combined',130),
(N'th.induccion',N'Rutas de inducción',N'Induccion',N'Index',N'list-tree',140),
(N'th.elecciones',N'Administrar elecciones',N'Elecciones',N'Index',N'shield-check',150),
(N'th.votacion',N'Votación interna',N'Elecciones',N'Portal',N'star',160),
(N'th.candidatos',N'Selección y candidatos',N'Candidatos',N'Index',N'users-round',170),
(N'th.reportes',N'Reportes',N'Reportes',N'Index',N'chart-no-axes-combined',180);
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th');
IF @Padre IS NULL THROW 50001,N'Instala primero la navegación de SigavCCV.',1;
UPDATE m SET m.Area=N'TalentoHumano',m.Controlador=d.Controlador,m.Accion=d.Accion,m.Implementado=1,m.Nombre=d.Nombre
FROM dbo.NavModulos m JOIN @Def d ON d.Codigo=m.Codigo;
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
SELECT d.Codigo,d.Nombre,NULL,d.Icono,@Padre,d.Orden,1,1,1,N'TalentoHumano',d.Controlador,d.Accion FROM @Def d WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=d.Codigo);
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE nombre=N'Talento Humano')INSERT dbo.Roles(nombre,estado)VALUES(N'Talento Humano',1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,
CASE WHEN r.nombre=N'Usuario' OR (r.nombre=N'Talento Humano' AND m.Codigo LIKE N'inicio%') THEN CASE WHEN m.Codigo IN(N'th.portal',N'th.votacion') THEN 1 ELSE 0 END ELSE 1 END,
CASE WHEN r.nombre=N'Administrador' OR (r.nombre=N'Talento Humano' AND m.Codigo LIKE N'th%') THEN 1 ELSE 0 END,
0,
CASE WHEN r.nombre IN(N'Administrador',N'Talento Humano') AND m.Codigo LIKE N'th%' THEN 1 ELSE 0 END,
CASE WHEN r.nombre IN(N'Administrador',N'Talento Humano') AND m.Codigo LIKE N'th%' THEN 1 ELSE 0 END,
CASE WHEN r.nombre IN(N'Administrador',N'Talento Humano') AND m.Codigo LIKE N'th%' THEN 1 ELSE 0 END,
CASE WHEN m.Codigo=N'th.portal' OR r.nombre IN(N'Administrador',N'Talento Humano') THEN 1 ELSE 0 END
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE ((r.nombre IN(N'Administrador',N'Talento Humano') AND (m.Codigo LIKE N'th%' OR (r.nombre=N'Talento Humano' AND m.Codigo LIKE N'inicio%')))
OR (r.nombre=N'Usuario' AND m.Codigo IN(N'th',N'th.portal',N'th.votacion')))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
IF NOT EXISTS(SELECT 1 FROM dbo.ThParametros)INSERT dbo.ThParametros(DiasContratos,DiasCumpleanos)VALUES(30,7);
DECLARE @Motivos TABLE(Codigo nvarchar(30),Nombre nvarchar(100));
INSERT @Motivos VALUES(N'ENFERMEDAD',N'Enfermedad'),(N'PERMISO',N'Permiso'),(N'LICENCIA',N'Licencia'),(N'VACACIONES',N'Vacaciones'),(N'OTRO',N'Otro');
INSERT dbo.ThMotivoAusencia(Codigo,Nombre,Activo)SELECT Codigo,Nombre,1 FROM @Motivos m WHERE NOT EXISTS(SELECT 1 FROM dbo.ThMotivoAusencia a WHERE a.Codigo=m.Codigo);
INSERT dbo.ThVersionEsquema VALUES(N'TH-2026-01',TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'));
INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)VALUES(TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'),N'Sistema',N'TalentoHumano',N'Instalacion',N'TH-2026-01',N'Estructura y permisos de Talento Humano instalados. Sin datos ficticios de colaboradores.');
END;

