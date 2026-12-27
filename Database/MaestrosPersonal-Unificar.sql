-- Ejecutar únicamente sobre la base de seguridad del proyecto.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51140,N'La unificación debe ejecutarse en la base de seguridad del proyecto.',1;
IF OBJECT_ID(N'sigavnomina.dbo.NmEmpleado',N'U') IS NULL OR OBJECT_ID(N'sigavnomina.dbo.NmContrato',N'U') IS NULL
 THROW 51140,N'Prepara los maestros de Nómina antes de compartirlos.',1;
IF COL_LENGTH(N'sigavnomina.dbo.NmEmpleado',N'UsuarioId') IS NULL
 ALTER TABLE sigavnomina.dbo.NmEmpleado ADD UsuarioId int NULL,CargoId int NULL,DependenciaId int NULL,FirmaImagen varbinary(max) NULL,FirmaTipo nvarchar(30) NULL,FechaIngreso date NULL,FechaRegistro datetimeoffset NULL;
IF COL_LENGTH(N'sigavnomina.dbo.NmContrato',N'Objeto') IS NULL
 ALTER TABLE sigavnomina.dbo.NmContrato ADD Objeto nvarchar(1000) NULL,Anulado bit NOT NULL CONSTRAINT DF_NmContrato_Anulado DEFAULT(0);
IF OBJECT_ID(N'dbo.ThReferenciaMaestroCompartido',N'U') IS NULL
 CREATE TABLE dbo.ThReferenciaMaestroCompartido(Tabla sysname NOT NULL,Columna sysname NOT NULL,Maestro nvarchar(30) NOT NULL,PRIMARY KEY(Tabla,Columna));
IF OBJECT_ID(N'dbo.ThMapaMaestroCompartido',N'U') IS NULL
 CREATE TABLE dbo.ThMapaMaestroCompartido(Maestro nvarchar(30) NOT NULL,IdAnterior int NOT NULL,IdMaestro int NULL,PRIMARY KEY(Maestro,IdAnterior));
GO
IF OBJECT_ID(N'dbo.ThEmpleado',N'U') IS NOT NULL
BEGIN
 IF EXISTS(SELECT 1 FROM dbo.ThEmpleado t JOIN dbo.TiposIdentificacion ti ON ti.idTipoIdentificacion=t.TipoIdentificacionId
  LEFT JOIN sigavnomina.dbo.NmEmpleado n ON n.TipoIdentificacion=ti.codigo AND n.Identificacion=t.NumeroIdentificacion WHERE n.Id IS NULL)
  THROW 51140,N'Hay colaboradores de Talento Humano sin correspondencia en Nómina. No se cambió ningún maestro.',1;
 INSERT dbo.ThMapaMaestroCompartido(Maestro,IdAnterior,IdMaestro)
 SELECT N'Empleado',t.Id,n.Id FROM dbo.ThEmpleado t JOIN dbo.TiposIdentificacion ti ON ti.idTipoIdentificacion=t.TipoIdentificacionId
 JOIN sigavnomina.dbo.NmEmpleado n ON n.TipoIdentificacion=ti.codigo AND n.Identificacion=t.NumeroIdentificacion;
 INSERT dbo.ThMapaMaestroCompartido(Maestro,IdAnterior,IdMaestro)
 SELECT N'Cargo',t.Id,COALESCE((SELECT TOP(1) n.Id FROM sigavnomina.dbo.NmCatalogo n WHERE n.Tipo=N'cargos' AND n.Codigo=t.Codigo AND n.Nombre=t.Nombre ORDER BY n.Id),
 (SELECT CASE WHEN COUNT(*)=1 THEN MIN(n.Id) END FROM sigavnomina.dbo.NmCatalogo n WHERE n.Tipo=N'cargos' AND n.Nombre=t.Nombre)) FROM dbo.ThCargo t;
 IF EXISTS(SELECT 1 FROM dbo.ThMapaMaestroCompartido WHERE Maestro=N'Cargo' AND IdMaestro IS NULL)
  THROW 51140,N'Hay cargos de Talento Humano sin correspondencia en Nómina. Completa las equivalencias antes de continuar.',1;
 IF EXISTS(SELECT IdMaestro FROM dbo.ThMapaMaestroCompartido WHERE Maestro=N'Empleado' GROUP BY IdMaestro HAVING COUNT(*)>1)
  THROW 51140,N'Una identidad de Nómina corresponde a varias fichas locales. Revisa las coincidencias.',1;
 INSERT dbo.ThMapaMaestroCompartido(Maestro,IdAnterior,IdMaestro)
 SELECT N'Contrato',t.Id,(SELECT TOP(1) n.Id FROM sigavnomina.dbo.NmContrato n WHERE n.EmpleadoId=m.IdMaestro AND n.Numero=t.Numero ORDER BY n.Id)
 FROM dbo.ThContrato t JOIN dbo.ThMapaMaestroCompartido m ON m.Maestro=N'Empleado' AND m.IdAnterior=t.EmpleadoId;

 -- Conserva trazabilidad de las fichas anteriores, sin mantener otro maestro operativo.
 INSERT sigavnomina.dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),(SELECT idCliente FROM dbo.Usuarios WHERE usuario=N'admin'),N'ThEmpleado',t.Id,N'UnificarMaestro',
 (SELECT t.Id,t.TipoIdentificacionId,t.NumeroIdentificacion,t.Nombres,t.Apellidos,t.FechaNacimiento,t.FechaIngreso,t.Email,t.Telefono,t.Direccion,t.UsuarioId,t.CargoId,t.DependenciaId,t.Activo,t.FechaRegistro FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
 (SELECT m.IdMaestro FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),N'Maestro único de colaboradores en Nómina; relaciones remapeadas al identificador compartido.'
 FROM dbo.ThEmpleado t JOIN dbo.ThMapaMaestroCompartido m ON m.Maestro=N'Empleado' AND m.IdAnterior=t.Id;
 INSERT sigavnomina.dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),(SELECT idCliente FROM dbo.Usuarios WHERE usuario=N'admin'),N'ThContrato',t.Id,N'UnificarMaestro',
 (SELECT t.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),(SELECT m.IdMaestro FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
 N'Consulta contractual desde Nómina. El contrato local anterior queda conservado en auditoría y no se duplica en el maestro.'
 FROM dbo.ThContrato t JOIN dbo.ThMapaMaestroCompartido m ON m.Maestro=N'Contrato' AND m.IdAnterior=t.Id;
 UPDATE n SET UsuarioId=t.UsuarioId,CargoId=mc.IdMaestro,DependenciaId=t.DependenciaId,FirmaImagen=t.FirmaImagen,FirmaTipo=t.FirmaTipo,FechaIngreso=t.FechaIngreso,FechaRegistro=t.FechaRegistro
 FROM sigavnomina.dbo.NmEmpleado n JOIN dbo.ThMapaMaestroCompartido me ON me.Maestro=N'Empleado' AND me.IdMaestro=n.Id
 JOIN dbo.ThEmpleado t ON t.Id=me.IdAnterior LEFT JOIN dbo.ThMapaMaestroCompartido mc ON mc.Maestro=N'Cargo' AND mc.IdAnterior=t.CargoId;
 UPDATE n SET Objeto=t.Objeto FROM sigavnomina.dbo.NmContrato n JOIN dbo.ThMapaMaestroCompartido m ON m.Maestro=N'Contrato' AND m.IdMaestro=n.Id JOIN dbo.ThContrato t ON t.Id=m.IdAnterior WHERE n.Objeto IS NULL AND t.Objeto IS NOT NULL;

 INSERT dbo.ThReferenciaMaestroCompartido(Tabla,Columna,Maestro)
 SELECT OBJECT_NAME(fc.parent_object_id),pc.name,CASE rt.name WHEN N'ThEmpleado' THEN N'Empleado' ELSE N'Cargo' END
 FROM sys.foreign_keys f JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=f.object_id
 JOIN sys.columns pc ON pc.object_id=fc.parent_object_id AND pc.column_id=fc.parent_column_id JOIN sys.tables rt ON rt.object_id=fc.referenced_object_id
 WHERE rt.name IN(N'ThEmpleado',N'ThCargo') AND OBJECT_NAME(fc.parent_object_id) NOT IN(N'ThEmpleado',N'ThContrato');
 DECLARE @Sql nvarchar(max)=N'';
 SELECT @Sql=@Sql+N'ALTER TABLE dbo.'+QUOTENAME(OBJECT_NAME(f.parent_object_id))+N' DROP CONSTRAINT '+QUOTENAME(f.name)+N';'
 FROM sys.foreign_keys f WHERE f.referenced_object_id IN(OBJECT_ID(N'dbo.ThEmpleado'),OBJECT_ID(N'dbo.ThContrato'),OBJECT_ID(N'dbo.ThCargo'));
 EXEC sys.sp_executesql @Sql;
 DECLARE @Tabla sysname,@Columna sysname,@Maestro nvarchar(30);
 DECLARE referencias CURSOR LOCAL FAST_FORWARD FOR SELECT Tabla,Columna,Maestro FROM dbo.ThReferenciaMaestroCompartido;
 OPEN referencias;FETCH NEXT FROM referencias INTO @Tabla,@Columna,@Maestro;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SET @Sql=N'UPDATE t SET '+QUOTENAME(@Columna)+N'=m.IdMaestro FROM dbo.'+QUOTENAME(@Tabla)+N' t JOIN dbo.ThMapaMaestroCompartido m ON m.Maestro=@Maestro AND m.IdAnterior=t.'+QUOTENAME(@Columna)+N';';
  EXEC sys.sp_executesql @Sql,N'@Maestro nvarchar(30)',@Maestro;
  FETCH NEXT FROM referencias INTO @Tabla,@Columna,@Maestro;
 END;
 CLOSE referencias;DEALLOCATE referencias;
 -- Las notificaciones guardan claves de lectura, no identidades de personas.
 DELETE dbo.NavNotificacionesLeidas WHERE Clave LIKE N'th.contratos:%' OR Clave LIKE N'th.empleados:%';
 DROP TABLE dbo.ThContrato;
 DROP TABLE dbo.ThEmpleado;
 DROP TABLE dbo.ThCargo;
END;
GO
IF NOT EXISTS(SELECT 1 FROM sigavnomina.sys.indexes WHERE object_id=OBJECT_ID(N'sigavnomina.dbo.NmEmpleado') AND name=N'UX_NmEmpleado_Usuario')
 CREATE UNIQUE INDEX UX_NmEmpleado_Usuario ON sigavnomina.dbo.NmEmpleado(UsuarioId) WHERE UsuarioId IS NOT NULL;
INSERT dbo.TiposIdentificacion(codigo,nombre,estado)
SELECT DISTINCT n.TipoIdentificacion,n.TipoIdentificacion,1 FROM sigavnomina.dbo.NmEmpleado n WHERE NOT EXISTS(SELECT 1 FROM dbo.TiposIdentificacion t WHERE t.codigo=n.TipoIdentificacion);
GO
CREATE OR ALTER VIEW dbo.ThCargo AS
 SELECT Id,Codigo,Nombre,Activo,Version FROM sigavnomina.dbo.NmCatalogo WHERE Tipo=N'cargos';
GO
CREATE OR ALTER VIEW dbo.ThEmpleado AS
 SELECT n.Id,n.UsuarioId,t.idTipoIdentificacion TipoIdentificacionId,n.Identificacion NumeroIdentificacion,n.Nombres,n.Apellidos,n.Nacimiento FechaNacimiento,
 COALESCE(c.Inicio,n.FechaIngreso) FechaIngreso,n.Correo Email,n.Telefono,n.Direccion,COALESCE(c.CargoId,n.CargoId) CargoId,n.DependenciaId,n.FirmaImagen,n.FirmaTipo,n.Activo,
 COALESCE(n.FechaRegistro,CONVERT(datetimeoffset,'1900-01-01')) FechaRegistro,n.Version
 FROM sigavnomina.dbo.NmEmpleado n JOIN dbo.TiposIdentificacion t ON t.codigo=n.TipoIdentificacion
 OUTER APPLY(SELECT TOP(1) Inicio,CargoId FROM sigavnomina.dbo.NmContrato c WHERE c.EmpleadoId=n.Id AND c.Activo=1 ORDER BY c.Inicio DESC,c.Id DESC)c;
GO
CREATE OR ALTER VIEW dbo.ThContrato AS
 SELECT c.Id,c.EmpleadoId,c.Numero,
 CONVERT(nvarchar(30),CASE WHEN t.Codigo IN(N'IND',N'01') THEN N'Indefinido' WHEN t.Codigo IN(N'FIJO',N'00') THEN N'Fijo' WHEN t.Codigo IN(N'OBRA',N'02') THEN N'ObraLabor' WHEN t.Nombre LIKE N'%aprendiz%' THEN N'Aprendizaje' WHEN t.Nombre LIKE N'%servicios%' THEN N'PrestacionServicios' ELSE N'Otro' END) Tipo,
 c.Inicio,c.Fin,c.Objeto,CONVERT(nvarchar(30),CASE WHEN c.Anulado=1 THEN N'Anulado' WHEN c.Activo=1 THEN N'Activo' ELSE N'Finalizado' END) Estado,c.Version
 FROM sigavnomina.dbo.NmContrato c JOIN sigavnomina.dbo.NmCatalogo t ON t.Id=c.TipoContratoId;
