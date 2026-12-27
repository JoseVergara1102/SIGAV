SET XACT_ABORT ON;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'th.salarios')
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
 SELECT N'th.salarios',N'Salarios de colaboradores',N'Salario base, vigencia, origen e historial de cambios.',N'users',COALESCE((SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th.nav.personas'),Id),36,1,1,1,N'TalentoHumano',N'Salarios',N'Index' FROM dbo.NavModulos WHERE Codigo=N'th';
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,0,1,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE r.nombre IN(N'Administrador',N'Talento Humano') AND m.Codigo=N'th.salarios'
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
