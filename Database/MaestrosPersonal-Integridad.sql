SET XACT_ABORT ON;
IF DB_NAME()<>N'sigavnomina' COLLATE Latin1_General_CI_AS THROW 51140,N'La integridad del maestro se instala en la base de Nómina del proyecto.',1;
IF NOT EXISTS(SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.NmEmpleado') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'dbo.NmEmpleado'),N'FechaRegistro','ColumnId'))
 ALTER TABLE dbo.NmEmpleado ADD CONSTRAINT DF_NmEmpleado_FechaRegistro DEFAULT(SYSDATETIMEOFFSET()) FOR FechaRegistro;
UPDATE n SET FechaRegistro=COALESCE((SELECT MIN(a.Fecha) FROM dbo.NmAuditoria a WHERE a.Entidad=N'NmEmpleado' AND a.RegistroId=n.Id),SYSDATETIMEOFFSET()) FROM dbo.NmEmpleado n WHERE n.FechaRegistro IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_NmEmpleado_Cargo')
 ALTER TABLE dbo.NmEmpleado ADD CONSTRAINT FK_NmEmpleado_Cargo FOREIGN KEY(CargoId) REFERENCES dbo.NmCatalogo(Id);
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_NmContrato_EstadoCompartido')
 ALTER TABLE dbo.NmContrato ADD CONSTRAINT CK_NmContrato_EstadoCompartido CHECK(Anulado=0 OR Activo=0);
GO
CREATE OR ALTER TRIGGER dbo.tr_NmEmpleado_IntegridadPersonal ON dbo.NmEmpleado AFTER INSERT,UPDATE,DELETE
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i WHERE i.UsuarioId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Usuarios u JOIN SigavSeguridad.dbo.TiposIdentificacion t ON t.idTipoIdentificacion=u.idTipoIdentificacion WHERE u.idCliente=i.UsuarioId AND u.numeroIdentificacion=i.Identificacion AND t.codigo=i.TipoIdentificacion))
 THROW 51140,N'La cuenta vinculada debe tener la misma identificación que el colaborador.',1;
 IF EXISTS(SELECT 1 FROM inserted i WHERE i.CargoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo c WHERE c.Id=i.CargoId AND c.Tipo=N'cargos'))
 THROW 51140,N'El cargo debe pertenecer al catálogo compartido de cargos.',1;
 IF EXISTS(SELECT 1 FROM inserted i WHERE i.DependenciaId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Dependencias d WHERE d.Id=i.DependenciaId))
 THROW 51140,N'La dependencia no existe en la organización institucional.',1;
 INSERT SigavSeguridad.dbo.TiposIdentificacion(codigo,nombre,estado)
 SELECT DISTINCT i.TipoIdentificacion,i.TipoIdentificacion,1 FROM inserted i WHERE NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.TiposIdentificacion t WHERE t.codigo=i.TipoIdentificacion);
 IF EXISTS(SELECT 1 FROM deleted d WHERE NOT EXISTS(SELECT 1 FROM inserted i WHERE i.Id=d.Id))
 BEGIN
  SELECT d.Id INTO #PersonalRetirado FROM deleted d WHERE NOT EXISTS(SELECT 1 FROM inserted i WHERE i.Id=d.Id);
  DECLARE @Tabla sysname,@Columna sysname,@Sql nvarchar(max);
  DECLARE referencias CURSOR LOCAL FAST_FORWARD FOR SELECT Tabla,Columna FROM SigavSeguridad.dbo.ThReferenciaMaestroCompartido WHERE Maestro=N'Empleado';
  OPEN referencias;FETCH NEXT FROM referencias INTO @Tabla,@Columna;
  WHILE @@FETCH_STATUS=0
  BEGIN
   SET @Sql=N'IF EXISTS(SELECT 1 FROM SigavSeguridad.dbo.'+QUOTENAME(@Tabla)+N' t JOIN #PersonalRetirado r ON r.Id=t.'+QUOTENAME(@Columna)+N') THROW 51140,N''El colaborador tiene registros de gestión asociados y debe conservarse.'',1;';
   EXEC sys.sp_executesql @Sql;
   FETCH NEXT FROM referencias INTO @Tabla,@Columna;
  END;
  CLOSE referencias;DEALLOCATE referencias;
 END;
END;
GO
CREATE OR ALTER TRIGGER dbo.tr_NmCatalogo_IntegridadPersonal ON dbo.NmCatalogo AFTER DELETE,UPDATE
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted d WHERE d.Tipo=N'cargos' AND NOT EXISTS(SELECT 1 FROM inserted i WHERE i.Id=d.Id AND i.Tipo=N'cargos'))
 BEGIN
  SELECT d.Id INTO #CargosRetirados FROM deleted d WHERE d.Tipo=N'cargos' AND NOT EXISTS(SELECT 1 FROM inserted i WHERE i.Id=d.Id AND i.Tipo=N'cargos');
  DECLARE @Tabla sysname,@Columna sysname,@Sql nvarchar(max);
  DECLARE referencias CURSOR LOCAL FAST_FORWARD FOR SELECT Tabla,Columna FROM SigavSeguridad.dbo.ThReferenciaMaestroCompartido WHERE Maestro=N'Cargo';
  OPEN referencias;FETCH NEXT FROM referencias INTO @Tabla,@Columna;
  WHILE @@FETCH_STATUS=0
  BEGIN
   SET @Sql=N'IF EXISTS(SELECT 1 FROM SigavSeguridad.dbo.'+QUOTENAME(@Tabla)+N' t JOIN #CargosRetirados r ON r.Id=t.'+QUOTENAME(@Columna)+N') THROW 51140,N''El cargo tiene procesos de personal asociados y debe conservarse.'',1;';
   EXEC sys.sp_executesql @Sql;
   FETCH NEXT FROM referencias INTO @Tabla,@Columna;
  END;
  CLOSE referencias;DEALLOCATE referencias;
 END;
END;
GO
CREATE OR ALTER TRIGGER dbo.tr_NmContrato_VersionPersonal ON dbo.NmContrato AFTER INSERT,UPDATE,DELETE
AS
BEGIN
 SET NOCOUNT ON;
 UPDATE e SET FechaRegistro=e.FechaRegistro FROM dbo.NmEmpleado e WHERE EXISTS(SELECT 1 FROM inserted i WHERE i.EmpleadoId=e.Id) OR EXISTS(SELECT 1 FROM deleted d WHERE d.EmpleadoId=e.Id);
END;
