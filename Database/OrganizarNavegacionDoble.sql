SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.NavModulos',N'U') IS NULL THROW 50001,N'Inicializa la navegación institucional antes de organizarla.',1;
IF OBJECT_ID(N'dbo.NavVersionInterfaz',N'U') IS NULL
 CREATE TABLE dbo.NavVersionInterfaz(Version nvarchar(80) NOT NULL PRIMARY KEY,Fecha datetimeoffset NOT NULL);
IF NOT EXISTS(SELECT 1 FROM dbo.NavVersionInterfaz WHERE Version=N'NAVEGACION-DOBLE-2026-01')
BEGIN
 DECLARE @Grupos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Raiz nvarchar(80),Icono nvarchar(40),Orden int);
 INSERT @Grupos VALUES
 (N'cfg.nav.acceso',N'Acceso y seguridad',N'cfg',N'shield-check',10),
 (N'cfg.nav.plataforma',N'Plataforma institucional',N'cfg',N'settings',20),
 (N'th.nav.personas',N'Personas y vinculación',N'th',N'users',10),
 (N'th.nav.operacion',N'Gestión laboral',N'th',N'folder',20),
 (N'th.nav.desarrollo',N'Desarrollo y participación',N'th',N'users-round',30),
 (N'th.nav.administracion',N'Catálogos y administración',N'th',N'settings',40),
 (N'cal.nav.institucional',N'Gestión institucional',N'cal',N'list-tree',10),
 (N'cal.nav.cumplimiento',N'Cumplimiento y servicios',N'cal',N'building-2',20),
 (N'cal.nav.evaluacion',N'Evaluación y control',N'cal',N'chart-no-axes-combined',30),
 (N'cal.nav.experiencia',N'Paciente y experiencia',N'cal',N'heart-pulse',40),
 (N'cal.nav.mejora',N'Mejora y aprendizaje',N'cal',N'circle-check',50);
 DECLARE @Opciones TABLE(Codigo nvarchar(80),Grupo nvarchar(80));
 INSERT @Opciones VALUES
 (N'cfg.usuarios',N'cfg.nav.acceso'),(N'cfg.roles',N'cfg.nav.acceso'),(N'cfg.permisos',N'cfg.nav.acceso'),(N'cfg.tipos',N'cfg.nav.acceso'),
 (N'cfg.modulos',N'cfg.nav.plataforma'),(N'cfg.submodulos',N'cfg.nav.plataforma'),(N'cfg.parametros',N'cfg.nav.plataforma'),(N'cfg.institucion',N'cfg.nav.plataforma'),
 (N'th.empleados',N'th.nav.personas'),(N'th.candidatos',N'th.nav.personas'),(N'th.contratos',N'th.nav.personas'),(N'th.documentos',N'th.nav.personas'),
 (N'th.turnos',N'th.nav.operacion'),(N'th.ausentismo',N'th.nav.operacion'),(N'th.vacaciones',N'th.nav.operacion'),(N'th.prestamos',N'th.nav.operacion'),(N'th.novedades',N'th.nav.operacion'),(N'th.certificados',N'th.nav.operacion'),
 (N'th.induccion',N'th.nav.desarrollo'),(N'th.capacitaciones',N'th.nav.desarrollo'),(N'th.evaluaciones',N'th.nav.desarrollo'),(N'th.elecciones',N'th.nav.desarrollo'),(N'th.votacion',N'th.nav.desarrollo'),
 (N'th.cargos',N'th.nav.administracion'),(N'th.dependencias',N'th.nav.administracion'),(N'th.sedes',N'th.nav.administracion'),(N'th.administracion',N'th.nav.administracion'),
 (N'cal.procesos',N'cal.nav.institucional'),(N'cal.documentos',N'cal.nav.institucional'),(N'cal.normativa',N'cal.nav.institucional'),(N'cal.guias',N'cal.nav.institucional'),
 (N'cal.habilitacion',N'cal.nav.cumplimiento'),(N'cal.acreditacion',N'cal.nav.cumplimiento'),(N'cal.vigilancia',N'cal.nav.cumplimiento'),
 (N'cal.pamec',N'cal.nav.evaluacion'),(N'cal.auditorias',N'cal.nav.evaluacion'),(N'cal.indicadores',N'cal.nav.evaluacion'),(N'cal.riesgos',N'cal.nav.evaluacion'),
 (N'cal.seguridad',N'cal.nav.experiencia'),(N'cal.pqrsf',N'cal.nav.experiencia'),(N'cal.humanizacion',N'cal.nav.experiencia'),
 (N'cal.mejoramiento',N'cal.nav.mejora'),(N'cal.capacitaciones',N'cal.nav.mejora'),(N'cal.comites',N'cal.nav.mejora');
 -- Los agrupadores no crean endpoints ni conceden permisos de negocio.
 INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Activo,Visible,Implementado)
 SELECT g.Codigo,g.Nombre,r.Id,g.Icono,g.Orden,1,1,1 FROM @Grupos g JOIN dbo.NavModulos r ON r.Codigo=g.Raiz
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos n WHERE n.Codigo=g.Codigo)
 AND EXISTS(SELECT 1 FROM @Opciones o JOIN dbo.NavModulos n ON n.Codigo=o.Codigo WHERE o.Grupo=g.Codigo);
 UPDATE n SET PadreId=p.Id FROM dbo.NavModulos n JOIN @Opciones o ON o.Codigo=n.Codigo
 JOIN dbo.NavModulos p ON p.Codigo=o.Grupo JOIN @Grupos g ON g.Codigo=o.Grupo
 JOIN dbo.NavModulos anterior ON anterior.Id=n.PadreId
 WHERE anterior.Codigo=g.Raiz OR anterior.Codigo IN(N'cal.gestion',N'cal.evaluacion',N'cal.mejora');
 INSERT dbo.NavVersionInterfaz(Version,Fecha)VALUES(N'NAVEGACION-DOBLE-2026-01',SYSDATETIMEOFFSET());
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)
 VALUES(SYSDATETIMEOFFSET(),N'Sistema',N'Navegacion',N'Instalacion',N'Navegación doble',N'Categorías de navegación organizadas sin cambiar rutas, cuentas ni permisos.');
END;
