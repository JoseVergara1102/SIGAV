SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas');
IF @Padre IS NULL THROW 50001,N'Inicializa primero el módulo de Sistemas.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.documentacion')
 INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 VALUES(N'af.sistemas.documentacion',N'Documentación de módulo',@Padre,N'book-open',190,N'ActivoFijo',N'Documentacion',N'Index',1,1,1);
DECLARE @Modulo int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.documentacion');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT DISTINCT p.RolId,@Modulo,1,0,0,0,0,0,0,0
FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId
WHERE p.Consultar=1 AND (m.Codigo=N'af.sistemas' OR m.Codigo LIKE N'af.sistemas.%') AND m.Id<>@Modulo
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos x WHERE x.RolId=p.RolId AND x.ModuloId=@Modulo);
COMMIT;
SELECT Nombre,Controlador,Activo FROM dbo.NavModulos WHERE Id=@Modulo;