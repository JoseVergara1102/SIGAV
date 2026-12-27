-- Coordinador de Sistemas, Calidad y Talento Humano consultan y descargan los indicadores de tickets de su propia área.
-- Puede ejecutarse varias veces: solo cambia lo que falte y lo deja registrado en la auditoría.
SET XACT_ABORT ON;SET NOCOUNT ON;
BEGIN TRAN;
DECLARE @Modulo int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'tk.indicadores');
DECLARE @Roles TABLE(RolId int PRIMARY KEY,AreaId int,Area nvarchar(30));
INSERT @Roles SELECT r.idRol,a.Id,a.Codigo FROM dbo.Roles r JOIN dbo.TkArea a ON (r.nombre=N'Coordinador de Sistemas' AND a.Codigo=N'SIS') OR (r.nombre=N'Calidad' AND a.Codigo=N'CAL') OR (r.nombre=N'Talento Humano' AND a.Codigo=N'TH');
IF @Modulo IS NULL OR (SELECT COUNT(*) FROM @Roles)<>3 THROW 50001,N'Falta el módulo de indicadores, un rol o un área.',1;
DECLARE @Cambios TABLE(RolId int);
INSERT @Cambios SELECT x.RolId FROM @Roles x
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=x.RolId AND p.ModuloId=@Modulo AND p.Consultar=1 AND p.Exportar=1)
 OR EXISTS(SELECT 1 FROM dbo.TkRolArea t WHERE t.RolId=x.RolId AND t.AreaId=x.AreaId AND (t.VerIndicadores=0 OR t.Exportar=0));
UPDATE p SET Consultar=1,Exportar=1 FROM dbo.NavPermisos p JOIN @Cambios c ON c.RolId=p.RolId WHERE p.ModuloId=@Modulo;
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT c.RolId,@Modulo,1,0,0,0,0,0,1,0 FROM @Cambios c WHERE NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=c.RolId AND p.ModuloId=@Modulo);
UPDATE t SET VerIndicadores=1,Exportar=1 FROM dbo.TkRolArea t JOIN @Roles x ON x.RolId=t.RolId AND x.AreaId=t.AreaId JOIN @Cambios c ON c.RolId=x.RolId;
INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)
 SELECT SYSDATETIMEOFFSET(),N'Sistema',N'PermisoRol',N'Modified',CONCAT(N'rol:',c.RolId,N'/modulo:',@Modulo),CONCAT(N'{"Consultar":true,"Exportar":true,"Area":"',x.Area,N'"}') FROM @Cambios c JOIN @Roles x ON x.RolId=c.RolId;
COMMIT;
SELECT COUNT(*) AS RolesModificados FROM @Cambios;
