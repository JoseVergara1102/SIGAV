SET XACT_ABORT ON;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th');
IF @Padre IS NULL THROW 50001,N'Inicializa Talento Humano antes de habilitar su documentación.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'th.documentacion')
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
 VALUES(N'th.documentacion',N'Documentación y manual',N'Manual completo de los módulos, funcionalidades, procedimientos y controles de Talento Humano.',N'folder',@Padre,195,1,1,1,N'TalentoHumano',N'Documentacion',N'Index');
DECLARE @Modulo int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th.documentacion');
-- El manual contiene instrucciones, no expedientes. No concede acceso a los módulos descritos.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,@Modulo,1,0,0,0,0,0,0,1 FROM dbo.Roles r
WHERE (r.nombre IN(N'Administrador',N'Talento Humano',N'Usuario',N'SG-SST',N'Gestión Disciplinaria',N'Dirección Médica')
 OR EXISTS(SELECT 1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId WHERE p.RolId=r.idRol AND p.Consultar=1 AND (m.Codigo=N'th' OR m.Codigo LIKE N'th.%')))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=@Modulo);
