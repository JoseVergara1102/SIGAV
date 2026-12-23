SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @Usuario int=(SELECT idRol FROM dbo.Roles WHERE nombre=N'Usuario');
 IF @Usuario IS NULL THROW 51000,N'No existe el rol Usuario.',1;
 SELECT p.ModuloId,p.Consultar,p.Crear,p.Editar,p.Eliminar,p.Aprobar,p.Anular,p.Exportar,p.Imprimir
 INTO #Fuente FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE p.RolId=@Usuario AND p.Consultar=1 AND (m.Codigo=N'th' OR m.Codigo LIKE N'th.%' OR m.Area=N'TalentoHumano');
 IF NOT EXISTS(SELECT 1 FROM #Fuente) THROW 51001,N'Usuario no tiene accesos de Talento Humano.',1;
 -- Agrega los grupos superiores necesarios, con permiso de consulta únicamente.
 WHILE EXISTS(SELECT 1 FROM #Fuente f JOIN dbo.NavModulos m ON m.Id=f.ModuloId WHERE m.PadreId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #Fuente x WHERE x.ModuloId=m.PadreId))
 INSERT #Fuente SELECT DISTINCT m.PadreId,1,0,0,0,0,0,0,0 FROM #Fuente f JOIN dbo.NavModulos m ON m.Id=f.ModuloId
 WHERE m.PadreId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #Fuente x WHERE x.ModuloId=m.PadreId);
 SELECT r.idRol AS RolId,f.* INTO #Deseados FROM dbo.Roles r CROSS JOIN #Fuente f
 WHERE r.nombre NOT IN(N'Administrador',N'Talento Humano',N'Usuario');
 SELECT p.* INTO #Antes FROM dbo.NavPermisos p JOIN #Deseados d ON d.RolId=p.RolId AND d.ModuloId=p.ModuloId;
 SELECT p.* INTO #Excluidos FROM dbo.NavPermisos p JOIN dbo.Roles r ON r.idRol=p.RolId WHERE r.nombre IN(N'Administrador',N'Talento Humano',N'Usuario');
 UPDATE p SET Consultar=1,
 Crear=CASE WHEN d.Crear=1 THEN 1 ELSE p.Crear END,Editar=CASE WHEN d.Editar=1 THEN 1 ELSE p.Editar END,
 Eliminar=CASE WHEN d.Eliminar=1 THEN 1 ELSE p.Eliminar END,Aprobar=CASE WHEN d.Aprobar=1 THEN 1 ELSE p.Aprobar END,
 Anular=CASE WHEN d.Anular=1 THEN 1 ELSE p.Anular END,Exportar=CASE WHEN d.Exportar=1 THEN 1 ELSE p.Exportar END,Imprimir=CASE WHEN d.Imprimir=1 THEN 1 ELSE p.Imprimir END
 FROM dbo.NavPermisos p JOIN #Deseados d ON d.RolId=p.RolId AND d.ModuloId=p.ModuloId
 WHERE p.Consultar=0 OR (d.Crear=1 AND p.Crear=0) OR (d.Editar=1 AND p.Editar=0) OR (d.Eliminar=1 AND p.Eliminar=0) OR (d.Aprobar=1 AND p.Aprobar=0) OR (d.Anular=1 AND p.Anular=0) OR (d.Exportar=1 AND p.Exportar=0) OR (d.Imprimir=1 AND p.Imprimir=0);
 DECLARE @Actualizados int=@@ROWCOUNT;
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT d.* FROM #Deseados d WHERE NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=d.RolId AND p.ModuloId=d.ModuloId);
 DECLARE @Insertados int=@@ROWCOUNT;
 IF EXISTS(SELECT * FROM #Excluidos EXCEPT SELECT p.* FROM dbo.NavPermisos p JOIN dbo.Roles r ON r.idRol=p.RolId WHERE r.nombre IN(N'Administrador',N'Talento Humano',N'Usuario'))
 THROW 51002,N'Se modificó un rol excluido.',1;
 IF EXISTS(SELECT 1 FROM #Deseados d LEFT JOIN dbo.NavPermisos p ON p.RolId=d.RolId AND p.ModuloId=d.ModuloId WHERE p.Id IS NULL OR p.Consultar=0 OR p.Crear<d.Crear OR p.Editar<d.Editar OR p.Eliminar<d.Eliminar OR p.Aprobar<d.Aprobar OR p.Anular<d.Anular OR p.Exportar<d.Exportar OR p.Imprimir<d.Imprimir)
 THROW 51003,N'No se asignaron todos los accesos.',1;
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues,Ip)
 SELECT SYSDATETIMEOFFSET(),N'Sistema',N'PermisoRol',CASE WHEN a.Id IS NULL THEN N'Added' ELSE N'Modified' END,
 CONCAT(N'rol:',p.RolId,N'/modulo:',p.ModuloId),
 CASE WHEN a.Id IS NULL THEN NULL ELSE (SELECT a.RolId,a.ModuloId,a.Consultar,a.Crear,a.Editar,a.Eliminar,a.Aprobar,a.Anular,a.Exportar,a.Imprimir FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) END,
 (SELECT p.RolId,p.ModuloId,p.Consultar,p.Crear,p.Editar,p.Eliminar,p.Aprobar,p.Anular,p.Exportar,p.Imprimir,N'Accesos de Talento Humano del rol Usuario' AS Motivo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),NULL
 FROM dbo.NavPermisos p JOIN #Deseados d ON d.RolId=p.RolId AND d.ModuloId=p.ModuloId LEFT JOIN #Antes a ON a.Id=p.Id
 WHERE a.Id IS NULL OR a.Version<>p.Version;
 COMMIT;
 SELECT @Insertados AS Insertados,@Actualizados AS Actualizados,(SELECT COUNT(DISTINCT RolId) FROM #Deseados) AS RolesDestino;
 SELECT DISTINCT r.nombre AS Rol,m.Codigo,m.Nombre FROM #Deseados d JOIN dbo.Roles r ON r.idRol=d.RolId JOIN dbo.NavModulos m ON m.Id=d.ModuloId ORDER BY r.nombre,m.Codigo;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
