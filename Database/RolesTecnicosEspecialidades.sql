SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
-- Perfiles que ejecutan el trabajo de Mantenimiento y Biomédica. La coordinación conserva los roles "Mantenimiento" y "Biomédica".
-- Se puede repetir: solo agrega lo que falte y respeta los ajustes hechos después en Permisos. No cambia ninguna cuenta.
DECLARE @Areas TABLE(Rol nvarchar(100),Prefijo nvarchar(40),Codigo nvarchar(10));
INSERT @Areas VALUES(N'Técnico de Mantenimiento',N'af.mantenimiento',N'MNT'),(N'Técnico de Biomédica',N'af.biomedica',N'BIO');
IF EXISTS(SELECT 1 FROM @Areas a WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=a.Prefijo+N'.mantenimientos') OR NOT EXISTS(SELECT 1 FROM dbo.TkArea t WHERE t.Codigo=a.Codigo))
 THROW 50001,N'Inicializa primero las especialidades de Activo Fijo y las áreas de la ticketera.',1;
DECLARE @Base int=(SELECT idRol FROM dbo.Roles WHERE nombre=N'Auxiliar de Sistemas');
IF @Base IS NULL THROW 50002,N'Falta el rol Auxiliar de Sistemas, del que se toman los accesos generales.',1;
DECLARE @Nuevos TABLE(Id int,Nombre nvarchar(100));
INSERT dbo.Roles(nombre,estado) OUTPUT inserted.idRol,inserted.nombre INTO @Nuevos SELECT a.Rol,1 FROM @Areas a WHERE NOT EXISTS(SELECT 1 FROM dbo.Roles r WHERE r.nombre=a.Rol);
-- Trabajo del área: registra y ejecuta. No aprueba, reasigna, cancela, anula, exporta ni administra catálogos, contratos o bajas.
DECLARE @Trabajo TABLE(Modulo nvarchar(40),Crear bit,Editar bit,Imprimir bit);
INSERT @Trabajo VALUES(N'',0,0,0),(N'.inventario',1,1,1),(N'.movimientos',1,0,1),(N'.mantenimientos',1,1,1),(N'.incidencias',1,1,0),
 (N'.controles',1,1,1),(N'.tecnovigilancia',1,1,1),(N'.repuestos',0,1,0),(N'.conteos',1,1,1),(N'.documentos',1,1,0),(N'.etiquetas',0,0,1),(N'.salidas',1,1,1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,t.Crear,t.Editar,0,0,0,0,t.Imprimir
 FROM @Areas a JOIN dbo.Roles r ON r.nombre=a.Rol CROSS JOIN @Trabajo t JOIN dbo.NavModulos m ON m.Codigo=a.Prefijo+t.Modulo
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
-- Inicio, portal del colaborador y ticketera: lo mismo que ya tiene el Auxiliar de Sistemas.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,p.ModuloId,p.Consultar,p.Crear,p.Editar,p.Eliminar,p.Aprobar,p.Anular,p.Exportar,p.Imprimir
 FROM @Areas a JOIN dbo.Roles r ON r.nombre=a.Rol JOIN dbo.NavPermisos p ON p.RolId=@Base JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE p.Consultar=1 AND m.Codigo NOT LIKE N'af.sistemas%' AND m.Codigo NOT LIKE N'cfg%'
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos x WHERE x.RolId=r.idRol AND x.ModuloId=p.ModuloId);
-- Agente en su propia área; solicitante en las demás.
INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar)
 SELECT r.idRol,t.Id,CASE WHEN t.Codigo=a.Codigo THEN N'Agente' ELSE N'Solicitante' END,1,0,0,CASE WHEN t.Codigo=a.Codigo THEN 1 ELSE 0 END,0,0,0
 FROM @Areas a JOIN dbo.Roles r ON r.nombre=a.Rol JOIN dbo.TkArea t ON t.Codigo IN(N'TH',N'BIO',N'MNT',N'SIS',N'CAL')
 WHERE NOT EXISTS(SELECT 1 FROM dbo.TkRolArea x WHERE x.RolId=r.idRol AND x.AreaId=t.Id);
INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)
 SELECT SYSDATETIMEOFFSET(),N'Sistema',N'Rol',N'Added',CONCAT(N'rol:',Id),CONCAT(N'{"nombre":"',Nombre,N'","permisosIniciales":true}') FROM @Nuevos;
COMMIT;
