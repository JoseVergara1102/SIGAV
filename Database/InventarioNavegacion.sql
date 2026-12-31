SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51200,N'La navegación pertenece a la base de trabajo configurada.',1;
DECLARE @PrimeraInstalacion bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'inv.panel') THEN 0 ELSE 1 END;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'inv') INSERT dbo.NavModulos(Codigo,Nombre,Icono,Orden,Implementado,Activo,Visible) VALUES(N'inv',N'Inventario',N'package',30,1,1,1);
UPDATE dbo.NavModulos SET Implementado=1,Descripcion=N'Inventario propio y consignado, compras, presupuesto, proveedores, costos y trazabilidad.' WHERE Codigo=N'inv';
DECLARE @Raiz int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'inv');
DECLARE @Modulos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Icono nvarchar(40),Orden int,Descripcion nvarchar(250));
INSERT @Modulos VALUES
(N'inv.panel',N'Inicio de Inventario',N'Panel',N'layout-dashboard',0,N'Indicadores, reposición y vencimientos.'),
(N'inv.catalogos',N'Artículos y catálogos',N'Catalogos',N'package',10,N'Artículos, unidades, categorías, bodegas y proveedores.'),
(N'inv.compras',N'Órdenes de compra',N'Compras',N'package',20,N'Preparación, aprobación y recepción parcial de compras.'),
(N'inv.solicitudes',N'Solicitudes internas',N'Solicitudes',N'list-tree',30,N'Solicitudes por dependencia y atención parcial desde bodega.'),
(N'inv.movimientos',N'Documentos y movimientos',N'Movimientos',N'arrow-up-right',40,N'Entradas, salidas, traslados, ajustes y devoluciones.'),
(N'inv.existencias',N'Existencias y kardex',N'Existencias',N'package',50,N'Saldos por bodega y lote, valoración y trazabilidad.'),
(N'inv.conteos',N'Conteos físicos',N'Conteos',N'circle-check',60,N'Inventario físico con diferencias y validación de concurrencia.'),
(N'inv.auditoria',N'Auditoría de inventario',N'Auditoria',N'history',70,N'Historial de registros y operaciones de inventario.'),
(N'inv.reposicion',N'Reposición por bodega',N'Reposicion',N'chart-no-axes-combined',55,N'Mínimos, máximos y sugeridos por artículo y bodega, excluyendo lotes vencidos.'),
(N'inv.periodos',N'Periodos de inventario',N'Periodos',N'clock',75,N'Cierre y reapertura de meses finalizados con fotografía de saldos y auditoría.'),
(N'inv.alertas',N'Centro de alertas',N'Alertas',N'triangle-alert',52,N'Prioridades de vencimiento, abastecimiento, registros sanitarios y desviaciones ambientales.'),
(N'inv.ambiental',N'Control ambiental',N'Ambiental',N'heart-pulse',57,N'Puntos de temperatura y humedad, lecturas y seguimiento de desviaciones.'),
(N'inv.consignacion',N'Mercancía en consignación',N'Consignacion',N'package',42,N'Remisiones completas, mercancía de proveedores y devoluciones parciales.'),
(N'inv.consulta',N'Consulta integral de artículos',N'ConsultaIntegral',N'search',12,N'Existencia propia, consignación, fabricantes y ficha integral del artículo.'),
(N'inv.indicadores',N'Indicadores y Pareto',N'Indicadores',N'chart-no-axes-combined',65,N'Rotación, costos, cobertura del catálogo y clasificación ABC por costo.'),
(N'inv.presupuesto',N'Control del presupuesto',N'Presupuesto',N'sliders-horizontal',22,N'Cupos mensuales por bodega con control de compromisos y ejecución real.'),
(N'inv.proveedores',N'Evaluación de proveedores',N'EvaluacionProveedores',N'badge-check',25,N'Calificaciones documentadas de calidad, cumplimiento, documentación, servicio y precio.'),
(N'inv.proyeccion',N'Planeación de abastecimiento',N'Proyeccion',N'chart-no-axes-combined',51,N'Consumo promedio, sugerido de pedido, riesgo de vencimiento, existencias detenidas y valor del inventario.'),
(N'inv.historico',N'Historial de compras',N'Historico',N'history',18,N'Órdenes, facturas, remisiones y devoluciones anteriores, con su clonación.'),
(N'inv.notas',N'Notas a proveedor',N'Notas',N'arrow-up-right',24,N'Mercancía devuelta o dañada y ajustes de valor, aunque la factura ya esté pagada.'),
(N'inv.guia',N'Guía de inventario',N'Guia',N'folder',80,N'Flujos operativos y reglas del módulo.');
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Implementado,Activo,Visible,Descripcion,Area,Controlador,Accion)
SELECT m.Codigo,m.Nombre,@Raiz,m.Icono,m.Orden,1,1,1,m.Descripcion,N'Inventario',m.Controlador,N'Index' FROM @Modulos m WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=m.Codigo);
UPDATE m SET Icono=n.Icono FROM dbo.NavModulos m JOIN @Modulos n ON n.Codigo=m.Codigo;
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,1,1,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE r.nombre=N'Administrador' AND (m.Codigo=N'inv' OR m.Codigo LIKE N'inv.%') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos WHERE RolId=r.idRol AND ModuloId=m.Id);
-- El acceso reservado existente se conserva; solo se habilitan permisos de la cuenta administradora.
UPDATE p SET Consultar=1,Crear=1,Editar=1,Aprobar=1,Anular=1,Exportar=1,Imprimir=1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId JOIN dbo.Roles r ON r.idRol=p.RolId WHERE @PrimeraInstalacion=1 AND r.nombre=N'Administrador' AND (m.Codigo=N'inv' OR m.Codigo LIKE N'inv.%');
EXEC(N'CREATE OR ALTER TRIGGER dbo.tr_Sedes_Inventario ON dbo.Sedes AFTER DELETE AS
BEGIN SET NOCOUNT ON;IF EXISTS(SELECT 1 FROM SigavInventario.dbo.IvBodega b JOIN deleted d ON d.Id=b.SedeId) THROW 51203,N''La sede tiene bodegas de Inventario asociadas.'',1;END;');
EXEC(N'CREATE OR ALTER TRIGGER dbo.tr_Dependencias_Inventario ON dbo.Dependencias AFTER UPDATE,DELETE AS
BEGIN SET NOCOUNT ON;
IF EXISTS(SELECT 1 FROM SigavInventario.dbo.IvBodega b JOIN deleted d ON d.Id=b.DependenciaId LEFT JOIN dbo.Dependencias actual ON actual.Id=d.Id WHERE actual.Id IS NULL OR (b.SedeId IS NOT NULL AND b.SedeId<>actual.SedeId)) OR EXISTS(SELECT 1 FROM SigavInventario.dbo.IvOrden o JOIN deleted d ON d.Id=o.DependenciaId WHERE NOT EXISTS(SELECT 1 FROM dbo.Dependencias actual WHERE actual.Id=d.Id)) THROW 51203,N''La dependencia está vinculada a bodegas o solicitudes de Inventario; conserva su asociación institucional.'',1;END;');
