-- Navegación y permisos centralizados en SigavSeguridad.
-- No crea tablas, cuentas ni datos en la base independiente de Nómina.
SET XACT_ABORT ON;
IF DB_NAME() <> N'SigavSeguridad' COLLATE Latin1_General_CI_AS
    THROW 50001, 'La navegación debe actualizarse en SigavSeguridad.', 1;

DECLARE @Nuevos TABLE(Codigo nvarchar(80), Nombre nvarchar(100), Icono nvarchar(40), Orden int, Implementado bit, Descripcion nvarchar(250));
INSERT @Nuevos VALUES
(N'nom',N'Nómina',N'contact-round',10,1,N'Gestiona los periodos, conceptos y procesos de nómina. Nuevo módulo en preparación.'),
(N'con',N'Contabilidad',N'chart-no-axes-combined',20,0,N'La gestión contable se incorporará en una próxima etapa.'),
(N'inv',N'Inventario',N'package',30,0,N'El nuevo módulo de inventario se incorporará en una próxima etapa.');

INSERT dbo.NavModulos(Codigo,Nombre,Icono,Orden,Implementado,Activo,Visible,Descripcion)
SELECT n.Codigo,n.Nombre,n.Icono,n.Orden,n.Implementado,1,1,n.Descripcion FROM @Nuevos n
WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
UPDATE m SET Icono=n.Icono FROM dbo.NavModulos m JOIN @Nuevos n ON n.Codigo=m.Codigo
WHERE m.Icono IN(N'wallet',N'book-open',N'boxes');
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'nom.panel')
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Implementado,Activo,Visible,Area,Controlador,Accion)
SELECT N'nom.panel',N'Inicio de Nómina',Id,N'layout-dashboard',0,1,1,1,N'Nomina',N'Panel',N'Index' FROM dbo.NavModulos WHERE Codigo=N'nom';

UPDATE dbo.NavModulos SET Orden=CASE Codigo WHEN N'af' THEN 40 WHEN N'th' THEN 50 WHEN N'cal' THEN 60 END
WHERE Codigo IN(N'af',N'th',N'cal');
DECLARE @ActivoFijo int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af');
IF @ActivoFijo IS NULL THROW 50002, 'Instala Activo Fijo antes de organizar Sigav Nómina.', 1;
-- Usuarios, roles y configuración queda al mismo nivel de Sistemas, Mantenimiento y Biomédica.
UPDATE dbo.NavModulos SET PadreId=@ActivoFijo,Orden=40 WHERE Codigo=N'cfg';

-- Solo el rol Administrador conserva permisos en estos módulos.
-- El servidor además exige la cuenta concreta admin, incluso para otros administradores.
UPDATE p SET Consultar=0,Crear=0,Editar=0,Eliminar=0,Aprobar=0,Anular=0,Exportar=0,Imprimir=0
FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId JOIN dbo.Roles r ON r.idRol=p.RolId
WHERE r.nombre<>N'Administrador' AND (m.Codigo IN(N'nom',N'con',N'inv') OR m.Codigo LIKE N'nom.%' OR m.Codigo LIKE N'con.%' OR m.Codigo LIKE N'inv.%');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,0,0,0,0,0,0,0 FROM dbo.Roles r
CROSS JOIN dbo.NavModulos m
WHERE r.nombre=N'Administrador' AND m.Codigo IN(N'nom',N'nom.panel',N'con',N'inv')
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos actual WHERE actual.RolId=r.idRol AND actual.ModuloId=m.Id);
