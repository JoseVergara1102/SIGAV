SET XACT_ABORT ON;
DECLARE @Grupos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Rol nvarchar(100));
INSERT @Grupos VALUES(N'af.mantenimiento',N'Mantenimiento',N'Mantenimiento',N'Mantenimiento'),(N'af.biomedica',N'Biomédica',N'Biomedica',N'Biomédica');
UPDATE m SET Controlador=g.Controlador,Accion=N'Index' FROM NavModulos m JOIN @Grupos g ON g.Codigo=m.Codigo WHERE m.Controlador=N'Divisiones';
DECLARE @Hijos TABLE(Sufijo nvarchar(40),Nombre nvarchar(100),Controlador nvarchar(80),Icono nvarchar(40),Orden int);
INSERT @Hijos VALUES
(N'inventario',N'Inventario y hojas de vida',N'Equipos',N'package',10),
(N'movimientos',N'Custodia y movimientos',N'Movimientos',N'history',20),
(N'mantenimientos',N'Planes, órdenes y agenda',N'Mantenimientos',N'settings',30),
(N'incidencias',N'Solicitudes e incidencias',N'Incidencias',N'triangle-alert',40),
(N'controles',N'Metrología, inspecciones y rondas',N'Controles',N'circle-check',50),
(N'repuestos',N'Almacén de repuestos',N'Repuestos',N'package',60),
(N'contratos',N'Contratos y proveedores',N'Contratos',N'folder',70),
(N'capacitaciones',N'Capacitaciones técnicas',N'Capacitaciones',N'users-round',80),
(N'conteos',N'Inventarios físicos',N'Inventarios',N'list-tree',90),
(N'documentos',N'Documentos y evidencias',N'Documentos',N'folder',100),
(N'bajas',N'Bajas y disposición',N'Bajas',N'shield-check',110),
(N'etiquetas',N'Etiquetas de activos',N'Etiquetas',N'contact-round',120),
(N'importacion',N'Importación de equipos',N'Importaciones',N'list-tree',130),
(N'catalogos',N'Catálogos del área',N'Catalogos',N'sliders-horizontal',140),
(N'reportes',N'Reportes y renovación',N'Reportes',N'chart-no-axes-combined',150);
UPDATE m SET Controlador=h.Controlador+g.Controlador,Accion=N'Index',Area=N'ActivoFijo',Implementado=1,Icono=h.Icono,Nombre=h.Nombre,Orden=h.Orden FROM NavModulos m JOIN @Grupos g ON m.Codigo LIKE g.Codigo+N'.%' JOIN @Hijos h ON m.Codigo=g.Codigo+N'.'+h.Sufijo WHERE m.Implementado=0 AND m.Controlador IS NULL;
INSERT NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT g.Codigo+N'.'+h.Sufijo,h.Nombre,p.Id,h.Icono,h.Orden,N'ActivoFijo',h.Controlador+g.Controlador,N'Index',1,1,1 FROM @Grupos g JOIN NavModulos p ON p.Codigo=g.Codigo CROSS JOIN @Hijos h WHERE NOT EXISTS(SELECT 1 FROM NavModulos m WHERE m.Codigo=g.Codigo+N'.'+h.Sufijo);
IF NOT EXISTS(SELECT 1 FROM NavModulos WHERE Codigo=N'af.biomedica.tecnovigilancia')
INSERT NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)SELECT N'af.biomedica.tecnovigilancia',N'Tecnovigilancia',Id,N'triangle-alert',55,N'ActivoFijo',N'EventosBiomedica',N'Index',1,1,1 FROM NavModulos WHERE Codigo=N'af.biomedica';
INSERT Roles(nombre,estado)SELECT g.Rol,1 FROM @Grupos g WHERE NOT EXISTS(SELECT 1 FROM Roles r WHERE r.nombre=g.Rol);
INSERT NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,CASE WHEN m.Codigo LIKE g.Codigo+N'.%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE g.Codigo+N'.%' THEN 1 ELSE 0 END,0,CASE WHEN m.Codigo LIKE g.Codigo+N'.%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE g.Codigo+N'.%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE g.Codigo+N'.%' THEN 1 ELSE 0 END,CASE WHEN m.Codigo LIKE g.Codigo+N'.%' THEN 1 ELSE 0 END
FROM @Grupos g JOIN Roles r ON r.nombre IN(g.Rol,N'Administrador') CROSS JOIN NavModulos m
WHERE (m.Codigo=g.Codigo OR m.Codigo LIKE g.Codigo+N'.%' OR r.nombre=g.Rol AND m.Codigo IN(N'af',N'af.dashboard',N'inicio',N'inicio.panel',N'inicio.dashboard'))
AND NOT EXISTS(SELECT 1 FROM NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
UPDATE p SET Crear=1,Editar=1,Aprobar=1,Anular=1,Exportar=1,Imprimir=1 FROM NavPermisos p JOIN Roles r ON r.idRol=p.RolId JOIN NavModulos m ON m.Id=p.ModuloId WHERE r.nombre=N'Administrador' AND m.Codigo IN(N'af.mantenimiento.inventario',N'af.mantenimiento.mantenimientos',N'af.mantenimiento.reportes',N'af.biomedica.inventario',N'af.biomedica.mantenimientos',N'af.biomedica.reportes');
DECLARE @Categorias TABLE(Especialidad nvarchar(30),Nombre nvarchar(100));
INSERT @Categorias VALUES
(N'Mantenimiento',N'Instalación eléctrica'),(N'Mantenimiento',N'Planta eléctrica'),(N'Mantenimiento',N'Climatización'),(N'Mantenimiento',N'Ascensor'),(N'Mantenimiento',N'Bomba hidráulica'),(N'Mantenimiento',N'Red hidráulica'),(N'Mantenimiento',N'Red de gases'),(N'Mantenimiento',N'Protección contra incendios'),(N'Mantenimiento',N'Refrigeración'),(N'Mantenimiento',N'Mobiliario e infraestructura'),(N'Mantenimiento',N'Cama / camilla'),
(N'Biomedica',N'Monitor de signos vitales'),(N'Biomedica',N'Ventilador'),(N'Biomedica',N'Desfibrilador'),(N'Biomedica',N'Electrocardiógrafo'),(N'Biomedica',N'Bomba de infusión'),(N'Biomedica',N'Ecógrafo'),(N'Biomedica',N'Equipo de rayos X'),(N'Biomedica',N'Máquina de anestesia'),(N'Biomedica',N'Electrobisturí'),(N'Biomedica',N'Autoclave'),(N'Biomedica',N'Centrífuga'),(N'Biomedica',N'Balanza'),(N'Biomedica',N'Equipo de laboratorio');
INSERT AfCategoria(Especialidad,Nombre,Activa)SELECT Especialidad,Nombre,1 FROM @Categorias c WHERE NOT EXISTS(SELECT 1 FROM AfCategoria a WHERE a.Especialidad=c.Especialidad AND a.Nombre=c.Nombre);
IF NOT EXISTS(SELECT 1 FROM AfVersionEsquema WHERE Version=N'AF-ESPECIALIDADES-2026-01')
BEGIN INSERT AfVersionEsquema VALUES(N'AF-ESPECIALIDADES-2026-01',SYSDATETIMEOFFSET());INSERT NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)VALUES(SYSDATETIMEOFFSET(),N'Sistema',N'ActivoFijo',N'Instalacion',N'AF-ESPECIALIDADES-2026-01',N'Mantenimiento y Biomédica habilitados con registros y permisos por especialidad.');END;
