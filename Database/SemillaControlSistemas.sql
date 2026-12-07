SET XACT_ABORT ON;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas');
IF @Padre IS NULL THROW 50001,N'Inicializa primero Sistemas.',1;
DECLARE @Opciones TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Accion nvarchar(80),Visible bit);
INSERT @Opciones VALUES(N'af.sistemas.control',N'Control y seguimiento de Sistemas',N'Index',1),
(N'af.sistemas.revision',N'Aprobar trabajo técnico',N'Index',0),
(N'af.sistemas.cierres',N'Cierres anuales aprobados',N'Index',0),
(N'af.sistemas.renovacion',N'Plan de renovación',N'Index',0),
(N'af.sistemas.verificacion',N'Verificación de software',N'Index',0);
INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT Codigo,Nombre,@Padre,N'shield-check',196,N'ActivoFijo',N'ControlSistemas',Accion,1,1,Visible FROM @Opciones o
WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=o.Codigo);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,CASE WHEN r.nombre=N'Auxiliar de Sistemas' THEN 0 ELSE 1 END,0,0,1
FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE r.nombre IN(N'Administrador',N'Sistemas',N'Coordinador de Sistemas',N'Auxiliar de Sistemas')
AND m.Codigo IN(SELECT Codigo FROM @Opciones)
AND (r.nombre<>N'Auxiliar de Sistemas' OR m.Codigo=N'af.sistemas.control')
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
