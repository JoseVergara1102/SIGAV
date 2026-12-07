SET XACT_ABORT ON;
DECLARE @Salidas TABLE(Codigo nvarchar(80),Controlador nvarchar(80),Rol nvarchar(100));
INSERT @Salidas VALUES(N'af.sistemas',N'Salidas',N'Sistemas'),(N'af.mantenimiento',N'SalidasMantenimiento',N'Mantenimiento'),(N'af.biomedica',N'SalidasBiomedica',N'Biomédica');
INSERT NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
SELECT s.Codigo+N'.salidas',N'Salidas externas de equipos',p.Id,N'arrow-up-right',25,N'ActivoFijo',s.Controlador,N'Index',1,1,1 FROM @Salidas s JOIN NavModulos p ON p.Codigo=s.Codigo WHERE NOT EXISTS(SELECT 1 FROM NavModulos m WHERE m.Codigo=s.Codigo+N'.salidas');
INSERT NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,0,0,0,1 FROM @Salidas s JOIN NavModulos m ON m.Codigo=s.Codigo+N'.salidas' JOIN Roles r ON r.nombre IN(s.Rol,N'Administrador') WHERE NOT EXISTS(SELECT 1 FROM NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
-- Copiar únicamente los catálogos que tengan referencias de otra área y reasociarlas.
-- Los originales y su historial permanecen intactos en su área de origen.
DECLARE @P TABLE(Id int,Especialidad nvarchar(30),PRIMARY KEY(Id,Especialidad));
INSERT @P SELECT DISTINCT p.Id,e.Especialidad FROM AfProveedor p JOIN AfEquipo e ON e.ProveedorId=p.Id WHERE p.Especialidad<>e.Especialidad
UNION SELECT p.Id,e.Especialidad FROM AfProveedor p JOIN AfMantenimiento o ON o.ProveedorId=p.Id JOIN AfEquipo e ON e.Id=o.EquipoId WHERE p.Especialidad<>e.Especialidad
UNION SELECT p.Id,c.Especialidad FROM AfProveedor p JOIN AfContratoServicio c ON c.ProveedorId=p.Id WHERE p.Especialidad<>c.Especialidad;
DECLARE @Id int,@Area nvarchar(30),@Nuevo int;
DECLARE cp CURSOR LOCAL FAST_FORWARD FOR SELECT Id,Especialidad FROM @P;OPEN cp;FETCH NEXT FROM cp INTO @Id,@Area;
WHILE @@FETCH_STATUS=0 BEGIN
 SET @Nuevo=NULL;
 SELECT @Nuevo=d.Id FROM AfProveedor d JOIN AfProveedor o ON o.Id=@Id WHERE d.Especialidad=@Area AND ((o.Nit IS NOT NULL AND d.Nit=o.Nit) OR o.Nit IS NULL AND d.Nit IS NULL AND d.Nombre=o.Nombre);
 IF @Nuevo IS NULL BEGIN INSERT AfProveedor(Especialidad,Nit,Nombre,Contacto,Telefono,Email,Direccion,Activo) SELECT @Area,Nit,Nombre,Contacto,Telefono,Email,Direccion,Activo FROM AfProveedor WHERE Id=@Id;SET @Nuevo=SCOPE_IDENTITY();END;
 UPDATE AfEquipo SET ProveedorId=@Nuevo WHERE ProveedorId=@Id AND Especialidad=@Area;
 UPDATE o SET ProveedorId=@Nuevo FROM AfMantenimiento o JOIN AfEquipo e ON e.Id=o.EquipoId WHERE o.ProveedorId=@Id AND e.Especialidad=@Area;
 UPDATE AfContratoServicio SET ProveedorId=@Nuevo WHERE ProveedorId=@Id AND Especialidad=@Area;
 FETCH NEXT FROM cp INTO @Id,@Area;
END;CLOSE cp;DEALLOCATE cp;
DECLARE @U TABLE(Id int,Especialidad nvarchar(30),PRIMARY KEY(Id,Especialidad));
INSERT @U SELECT DISTINCT u.Id,e.Especialidad FROM AfUbicacion u JOIN AfEquipo e ON e.UbicacionId=u.Id WHERE u.Especialidad<>e.Especialidad
UNION SELECT u.Id,i.Especialidad FROM AfUbicacion u JOIN AfInventario i ON i.UbicacionId=u.Id WHERE u.Especialidad<>i.Especialidad
UNION SELECT u.Id,e.Especialidad FROM AfUbicacion u JOIN AfConteo c ON c.UbicacionEsperadaId=u.Id JOIN AfEquipo e ON e.Id=c.EquipoId WHERE u.Especialidad<>e.Especialidad
UNION SELECT u.Id,e.Especialidad FROM AfUbicacion u JOIN AfConteo c ON c.UbicacionEncontradaId=u.Id JOIN AfEquipo e ON e.Id=c.EquipoId WHERE u.Especialidad<>e.Especialidad;
DECLARE cu CURSOR LOCAL FAST_FORWARD FOR SELECT Id,Especialidad FROM @U;OPEN cu;FETCH NEXT FROM cu INTO @Id,@Area;
WHILE @@FETCH_STATUS=0 BEGIN
 SET @Nuevo=NULL;
 SELECT @Nuevo=d.Id FROM AfUbicacion d JOIN AfUbicacion o ON o.Id=@Id WHERE d.Especialidad=@Area AND d.DependenciaId=o.DependenciaId AND d.Nombre=o.Nombre;
 IF @Nuevo IS NULL BEGIN INSERT AfUbicacion(Especialidad,DependenciaId,Nombre,Activa) SELECT @Area,DependenciaId,Nombre,Activa FROM AfUbicacion WHERE Id=@Id;SET @Nuevo=SCOPE_IDENTITY();END;
 UPDATE AfEquipo SET UbicacionId=@Nuevo WHERE UbicacionId=@Id AND Especialidad=@Area;
 UPDATE AfInventario SET UbicacionId=@Nuevo WHERE UbicacionId=@Id AND Especialidad=@Area;
 UPDATE c SET UbicacionEsperadaId=@Nuevo FROM AfConteo c JOIN AfEquipo e ON e.Id=c.EquipoId WHERE c.UbicacionEsperadaId=@Id AND e.Especialidad=@Area;
 UPDATE c SET UbicacionEncontradaId=@Nuevo FROM AfConteo c JOIN AfEquipo e ON e.Id=c.EquipoId WHERE c.UbicacionEncontradaId=@Id AND e.Especialidad=@Area;
 FETCH NEXT FROM cu INTO @Id,@Area;
END;CLOSE cu;DEALLOCATE cu;
UPDATE p SET Editar=1,Eliminar=1 FROM NavPermisos p JOIN Roles r ON r.idRol=p.RolId JOIN NavModulos m ON m.Id=p.ModuloId WHERE r.nombre=N'Administrador' AND (m.Codigo=N'cfg.roles' OR m.Codigo LIKE N'af.%');
