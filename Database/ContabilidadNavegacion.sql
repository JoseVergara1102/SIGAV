SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51300,N'La navegación pertenece a la base de trabajo configurada.',1;
DECLARE @Primera bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'con.panel') THEN 0 ELSE 1 END;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'con') INSERT dbo.NavModulos(Codigo,Nombre,Icono,Orden,Implementado,Activo,Visible) VALUES(N'con',N'Contabilidad',N'chart-no-axes-combined',25,1,1,1);
UPDATE dbo.NavModulos SET Implementado=1,Descripcion=N'Comprobantes, cartera, bancos, cierres, informes e integración contable.' WHERE Codigo=N'con';
DECLARE @Raiz int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'con');
DECLARE @M TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Icono nvarchar(40),Orden int,Descripcion nvarchar(250));
INSERT @M VALUES
(N'con.panel',N'Inicio de Contabilidad',N'Panel',N'layout-dashboard',0,N'Saldos, resultado, pendientes y evolución mensual.'),
(N'con.comprobantes',N'Comprobantes',N'Comprobantes',N'folder',10,N'Borradores, contabilización, consulta y reversión.'),
(N'con.nomina',N'Contabilización de nómina',N'Nomina',N'users',12,N'Recepción, movimientos, costos, saldos y revisión de la nómina.'),
(N'con.radian',N'Monitor RADIAN',N'Radian',N'file-text',14,N'Facturas electrónicas de proveedor recibidas por correo.'),
(N'con.causacion',N'Causar facturas',N'Causacion',N'plus',15,N'Facturas de proveedor con impuestos y retenciones.'),
(N'con.pagos',N'Programación de pagos',N'Pagos',N'calendar-days',18,N'Lotes de pago a proveedores, aprobación y egresos.'),
(N'con.tesoreria',N'Recaudos y pagos',N'Tesoreria',N'arrow-up-right',20,N'Cruce de documentos, anticipos y medios de pago.'),
(N'con.cartera',N'Cartera',N'Cartera',N'clock',25,N'Cuentas por cobrar y por pagar por edades.'),
(N'con.bancos',N'Conciliación bancaria',N'Bancos',N'building-2',30,N'Comparación de extractos con los libros.'),
(N'con.diferidos',N'Diferidos',N'Diferidos',N'history',35,N'Planes de amortización mensual.'),
(N'con.periodos',N'Periodos y cierre',N'Periodos',N'lock-keyhole',40,N'Cierre mensual, reapertura y cierre anual.'),
(N'con.reportes',N'Informes contables',N'Reportes',N'chart-no-axes-combined',45,N'Balance, auxiliares, libros y estados financieros.'),
(N'con.impuestos',N'Retenciones y exógena',N'Impuestos',N'badge-check',50,N'Retenciones, certificados y consolidado de exógena.'),
(N'con.cuentas',N'Plan de cuentas',N'Cuentas',N'list-tree',55,N'Estructura, uso y exigencias de cada cuenta.'),
(N'con.terceros',N'Terceros contables',N'Terceros',N'users',60,N'Clientes, proveedores y otros terceros.'),
(N'con.catalogos',N'Catálogos y parámetros',N'Catalogos',N'sliders-horizontal',65,N'Documentos, centros, conceptos, bancos y parámetros.'),
(N'con.integracion',N'Integración contable',N'Integracion',N'panels-top-left',70,N'Hechos de otros módulos, reglas y carga histórica.'),
(N'con.auditoria',N'Auditoría contable',N'Auditoria',N'shield-check',75,N'Historial de operaciones contables.'),
(N'con.guia',N'Guía de Contabilidad',N'Guia',N'circle-help',80,N'Procesos, controles y contrato de integración.');
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Implementado,Activo,Visible,Descripcion,Area,Controlador,Accion) SELECT m.Codigo,m.Nombre,@Raiz,m.Icono,m.Orden,1,1,1,m.Descripcion,N'Contabilidad',m.Controlador,N'Index' FROM @M m WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=m.Codigo);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT r.idRol,m.Id,1,1,1,0,1,1,1,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE r.nombre=N'Administrador' AND (m.Codigo=N'con' OR m.Codigo LIKE N'con.%') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos WHERE RolId=r.idRol AND ModuloId=m.Id);
UPDATE p SET Consultar=1,Crear=1,Editar=1,Aprobar=1,Anular=1,Exportar=1,Imprimir=1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId JOIN dbo.Roles r ON r.idRol=p.RolId WHERE @Primera=1 AND r.nombre=N'Administrador' AND (m.Codigo=N'con' OR m.Codigo LIKE N'con.%');
