SET XACT_ABORT ON;
DECLARE @Cfg int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'cfg');
IF @Cfg IS NULL THROW 50001,N'Inicializa primero el módulo de Configuración.',1;
DECLARE @Destinos TABLE(Anterior nvarchar(80),Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Icono nvarchar(40),Orden int);
INSERT @Destinos VALUES
 (N'th.sedes',N'cfg.sedes',N'Sedes institucionales',N'Sedes',N'building-2',25),
 (N'th.dependencias',N'cfg.dependencias',N'Dependencias y servicios',N'Dependencias',N'list-tree',26);
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 SELECT d.Codigo,d.Nombre,@Cfg,d.Icono,d.Orden,N'Configuracion',d.Controlador,N'Index',1,1,1 FROM @Destinos d
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=d.Codigo);
UPDATE m SET Nombre=d.Nombre,PadreId=@Cfg,Icono=d.Icono,Area=N'Configuracion',Controlador=d.Controlador,Accion=N'Index',Implementado=1,Visible=1
 FROM dbo.NavModulos m JOIN @Destinos d ON d.Codigo=m.Codigo;

IF OBJECT_ID(N'dbo.NavVersionInterfaz',N'U') IS NULL
 CREATE TABLE dbo.NavVersionInterfaz(Version nvarchar(80) NOT NULL PRIMARY KEY,Fecha datetimeoffset NOT NULL);
-- Copiar una sola vez: repetir la actualización no restituye permisos revocados después.
IF NOT EXISTS(SELECT 1 FROM dbo.NavVersionInterfaz WHERE Version=N'CONFIGURACION-ORGANIZACION-2026-01')
BEGIN
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT p.RolId,nuevo.Id,p.Consultar,p.Crear,p.Editar,p.Eliminar,p.Aprobar,p.Anular,p.Exportar,p.Imprimir
 FROM dbo.NavPermisos p JOIN dbo.NavModulos anterior ON anterior.Id=p.ModuloId
 JOIN @Destinos d ON d.Anterior=anterior.Codigo JOIN dbo.NavModulos nuevo ON nuevo.Codigo=d.Codigo
 WHERE p.Consultar=1 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos destino WHERE destino.RolId=p.RolId AND destino.ModuloId=nuevo.Id);
 UPDATE destino SET Consultar=1,
  Crear=CASE WHEN origen.Crear=1 THEN 1 ELSE destino.Crear END,Editar=CASE WHEN origen.Editar=1 THEN 1 ELSE destino.Editar END,
  Eliminar=CASE WHEN origen.Eliminar=1 THEN 1 ELSE destino.Eliminar END,Aprobar=CASE WHEN origen.Aprobar=1 THEN 1 ELSE destino.Aprobar END,
  Anular=CASE WHEN origen.Anular=1 THEN 1 ELSE destino.Anular END,Exportar=CASE WHEN origen.Exportar=1 THEN 1 ELSE destino.Exportar END,
  Imprimir=CASE WHEN origen.Imprimir=1 THEN 1 ELSE destino.Imprimir END
 FROM dbo.NavPermisos origen JOIN dbo.NavModulos anterior ON anterior.Id=origen.ModuloId
 JOIN @Destinos d ON d.Anterior=anterior.Codigo JOIN dbo.NavModulos nuevo ON nuevo.Codigo=d.Codigo
 JOIN dbo.NavPermisos destino ON destino.ModuloId=nuevo.Id AND destino.RolId=origen.RolId WHERE origen.Consultar=1;
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,n.Id,1,1,1,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN @Destinos d JOIN dbo.NavModulos n ON n.Codigo=d.Codigo
 WHERE r.nombre=N'Administrador' AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=n.Id);
 INSERT dbo.NavFavoritos(UsuarioId,ModuloId)
 SELECT f.UsuarioId,nuevo.Id FROM dbo.NavFavoritos f JOIN dbo.NavModulos anterior ON anterior.Id=f.ModuloId
 JOIN @Destinos d ON d.Anterior=anterior.Codigo JOIN dbo.NavModulos nuevo ON nuevo.Codigo=d.Codigo
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NavFavoritos destino WHERE destino.UsuarioId=f.UsuarioId AND destino.ModuloId=nuevo.Id);
 DELETE f FROM dbo.NavFavoritos f JOIN dbo.NavModulos m ON m.Id=f.ModuloId JOIN @Destinos d ON d.Anterior=m.Codigo;
 INSERT dbo.NavVersionInterfaz(Version,Fecha)VALUES(N'CONFIGURACION-ORGANIZACION-2026-01',SYSDATETIMEOFFSET());
END;
UPDATE dbo.NavModulos SET Visible=0 WHERE Codigo IN(N'th.sedes',N'th.dependencias');
