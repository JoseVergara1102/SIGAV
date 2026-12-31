-- Rol Director de Proyecto y submódulo Talento Humano · Dirección de proyectos · Indicadores.
-- Se ejecuta en SigavSeguridad después de FormatosIndicadores.sql. Repetible: los permisos solo se asignan la primera vez.
SET NOCOUNT ON;SET XACT_ABORT ON;
IF OBJECT_ID('dbo.usp_Af_IndicadorEntregas') IS NULL THROW 50000,'Instala antes FormatosIndicadores.sql.',1;
BEGIN TRAN;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'th.direccion')
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado) SELECT N'th.direccion',N'Dirección de proyectos',N'Reportes que las áreas envían a Dirección de Proyectos.',N'folder',Id,50,1,1,1 FROM dbo.NavModulos WHERE Codigo=N'th';
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'th.direccion.indicadores')
BEGIN
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion) SELECT N'th.direccion.indicadores',N'Indicadores',N'Reportes mensuales de indicadores enviados por Sistemas.',N'chart-no-axes-combined',Id,10,1,1,1,N'TalentoHumano',N'DireccionProyectos',N'Index' FROM dbo.NavModulos WHERE Codigo=N'th.direccion';
 -- El Administrador consulta; recibir y devolver es del Director de Proyecto.
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT r.idRol,m.Id,1,0,0,0,0,0,0,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE r.nombre=N'Administrador' AND m.Codigo IN(N'th.direccion',N'th.direccion.indicadores');
 -- En el tablero de Sistemas ya no se recibe. Eliminar la presentación: Administrador y Coordinador de Sistemas.
 UPDATE p SET Aprobar=0,Eliminar=CASE WHEN r.nombre IN(N'Administrador',N'Coordinador de Sistemas') THEN 1 ELSE 0 END FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId JOIN dbo.Roles r ON r.idRol=p.RolId WHERE m.Codigo=N'af.sistemas.indicadores';
 UPDATE dbo.AfIndicador SET Interesados=REPLACE(Interesados,N'Área líder de Sistemas',N'Dirección de Proyectos') WHERE Interesados LIKE N'Área líder de Sistemas%';
END;
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE nombre=N'Director de Proyecto')
BEGIN
 INSERT dbo.Roles(nombre,estado) VALUES(N'Director de Proyecto',1);DECLARE @N int=SCOPE_IDENTITY(),@T int=(SELECT idRol FROM dbo.Roles WHERE nombre=N'Talento Humano');
 IF @T IS NULL THROW 50000,'No existe el rol Talento Humano.',1;
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT @N,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir FROM dbo.NavPermisos WHERE RolId=@T;
 INSERT dbo.TkPoliticaRol(RolId,AdministradorGlobal,RevisarMigracion,Configurado) SELECT @N,AdministradorGlobal,RevisarMigracion,Configurado FROM dbo.TkPoliticaRol WHERE RolId=@T;
 INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar) SELECT @N,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar FROM dbo.TkRolArea WHERE RolId=@T;
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT @N,m.Id,1,0,0,0,CASE WHEN m.Codigo=N'th.direccion.indicadores' THEN 1 ELSE 0 END,0,0,1 FROM dbo.NavModulos m WHERE m.Codigo IN(N'th.direccion',N'th.direccion.indicadores') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos x WHERE x.RolId=@N AND x.ModuloId=m.Id);
END;
-- Solo una persona puede tener este rol.
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_Usuarios_DirectorProyecto')
BEGIN
 DECLARE @Q nvarchar(300)=N'CREATE UNIQUE INDEX UX_Usuarios_DirectorProyecto ON dbo.Usuarios(idRol) WHERE idRol='+CONVERT(nvarchar(12),(SELECT idRol FROM dbo.Roles WHERE nombre=N'Director de Proyecto'));EXEC(@Q);
END;
COMMIT;
