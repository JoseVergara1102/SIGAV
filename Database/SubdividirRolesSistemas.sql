SET XACT_ABORT ON;
BEGIN TRANSACTION;
-- Se crean perfiles sin reclasificar cuentas existentes por su nombre.
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE nombre=N'Coordinador de Sistemas')
 INSERT dbo.Roles(nombre,estado) VALUES(N'Coordinador de Sistemas',1);
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE nombre=N'Auxiliar de Sistemas')
 INSERT dbo.Roles(nombre,estado) VALUES(N'Auxiliar de Sistemas',1);
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas');
IF @Padre IS NULL THROW 50001,N'Inicializa primero Activo Fijo / Sistemas.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.delegacion')
 INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 VALUES(N'af.sistemas.delegacion',N'Delegar tareas técnicas',@Padre,N'users',195,N'ActivoFijo',N'Mantenimientos',N'Delegar',1,1,0);
DECLARE @Coordinador int=(SELECT idRol FROM dbo.Roles WHERE nombre=N'Coordinador de Sistemas');
DECLARE @Auxiliar int=(SELECT idRol FROM dbo.Roles WHERE nombre=N'Auxiliar de Sistemas');
-- La inserción es idempotente y respeta ajustes posteriores desde Permisos.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT @Coordinador,m.Id,1,
 CASE WHEN m.Codigo LIKE N'af.sistemas.%' THEN 1 ELSE 0 END,
 CASE WHEN m.Codigo LIKE N'af.sistemas.%' THEN 1 ELSE 0 END,0,
 CASE WHEN m.Codigo LIKE N'af.sistemas.%' THEN 1 ELSE 0 END,
 CASE WHEN m.Codigo LIKE N'af.sistemas.%' THEN 1 ELSE 0 END,
 CASE WHEN m.Codigo LIKE N'af.sistemas.%' THEN 1 ELSE 0 END,
 CASE WHEN m.Codigo LIKE N'af.sistemas.%' THEN 1 ELSE 0 END
 FROM dbo.NavModulos m
 WHERE (m.Codigo IN(N'inicio',N'inicio.panel',N'inicio.dashboard',N'af',N'af.dashboard',N'af.sistemas') OR m.Codigo LIKE N'af.sistemas.%')
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=@Coordinador AND p.ModuloId=m.Id);
-- El Coordinador de Sistemas administra Configuración con el mismo alcance que el Administrador.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT @Coordinador,p.ModuloId,p.Consultar,p.Crear,p.Editar,p.Eliminar,p.Aprobar,p.Anular,p.Exportar,p.Imprimir
 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId JOIN dbo.Roles r ON r.idRol=p.RolId
 WHERE r.nombre=N'Administrador' AND p.Consultar=1 AND (m.Codigo=N'cfg' OR m.Codigo LIKE N'cfg.%')
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos x WHERE x.RolId=@Coordinador AND x.ModuloId=p.ModuloId);
DECLARE @Tecnicos TABLE(Codigo nvarchar(80),Crear bit,Editar bit,Aprobar bit,Imprimir bit);
INSERT @Tecnicos VALUES
 (N'inicio',0,0,0,0),(N'inicio.panel',0,0,0,0),(N'inicio.dashboard',0,0,0,0),
 (N'af',0,0,0,0),(N'af.dashboard',0,0,0,0),(N'af.sistemas',0,0,0,0),
 (N'af.sistemas.inventario',1,1,0,1),(N'af.sistemas.movimientos',1,0,0,1),
 (N'af.sistemas.mantenimientos',1,1,1,1),(N'af.sistemas.incidencias',1,1,1,0),
 (N'af.sistemas.conteos',1,1,0,1),(N'af.sistemas.documentos',1,1,0,0),
 (N'af.sistemas.etiquetas',0,0,0,1),(N'af.sistemas.repuestos',1,1,0,0),
 (N'af.sistemas.salidas',1,1,0,1),(N'af.sistemas.controles',1,1,0,1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT @Auxiliar,m.Id,1,t.Crear,t.Editar,0,t.Aprobar,0,0,t.Imprimir
 FROM @Tecnicos t JOIN dbo.NavModulos m ON m.Codigo=t.Codigo
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=@Auxiliar AND p.ModuloId=m.Id);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,1,1,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
 WHERE r.nombre IN(N'Administrador',N'Sistemas') AND m.Codigo=N'af.sistemas.delegacion'
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
COMMIT;
