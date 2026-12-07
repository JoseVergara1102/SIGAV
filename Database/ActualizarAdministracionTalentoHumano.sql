SET XACT_ABORT ON;
IF NOT EXISTS(SELECT 1 FROM NavModulos WHERE Codigo=N'th.administracion')
INSERT NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT N'th.administracion',N'Administrar registros',Id,N'settings',990,N'TalentoHumano',N'Administracion',N'Index',1,1,1 FROM NavModulos WHERE Codigo=N'th';
INSERT NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,0,1,1,0,0,0,0 FROM Roles r CROSS JOIN NavModulos m WHERE r.nombre=N'Administrador' AND m.Codigo=N'th.administracion' AND NOT EXISTS(SELECT 1 FROM NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
UPDATE p SET Consultar=1,Editar=1,Eliminar=1 FROM NavPermisos p JOIN Roles r ON r.idRol=p.RolId JOIN NavModulos m ON m.Id=p.ModuloId WHERE r.nombre=N'Administrador' AND m.Codigo=N'th.administracion';
