SET XACT_ABORT ON;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.documentacion');
IF @Padre IS NULL THROW 50001,N'Inicializa primero la documentación de Sistemas.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.plan')
 INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 VALUES(N'af.sistemas.plan',N'Plan de desarrollo y trabajo del coordinador',@Padre,N'calendar-days',10,N'ActivoFijo',N'PlanCoordinador',N'Index',1,1,1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,1,1,0,1,0,1,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
 WHERE r.nombre IN(N'Administrador',N'Coordinador de Sistemas',N'Sistemas') AND m.Codigo=N'af.sistemas.plan'
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
