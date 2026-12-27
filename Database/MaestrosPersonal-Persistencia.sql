SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS OR OBJECT_ID(N'dbo.ThEmpleado',N'V') IS NULL
 THROW 51140,N'Prepara las vistas de maestros compartidos antes de instalar su persistencia.',1;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThCargo_Insertar @Activo bit,@Codigo nvarchar(30),@Nombre nvarchar(150)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ids TABLE(Id int);
 INSERT sigavnomina.dbo.NmCatalogo(Tipo,Codigo,Nombre,Activo) OUTPUT inserted.Id INTO @Ids VALUES(N'cargos',UPPER(LTRIM(RTRIM(@Codigo))),LTRIM(RTRIM(@Nombre)),@Activo);
 SELECT n.Id,n.Version FROM sigavnomina.dbo.NmCatalogo n JOIN @Ids i ON i.Id=n.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThCargo_Actualizar @Id int,@Activo bit,@Codigo nvarchar(30),@Nombre nvarchar(150),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ids TABLE(Id int);
 UPDATE sigavnomina.dbo.NmCatalogo SET Codigo=UPPER(LTRIM(RTRIM(@Codigo))),Nombre=LTRIM(RTRIM(@Nombre)),Activo=@Activo OUTPUT inserted.Id INTO @Ids WHERE Id=@Id AND Tipo=N'cargos' AND Version=@Version_Original;
 SELECT n.Version FROM sigavnomina.dbo.NmCatalogo n JOIN @Ids i ON i.Id=n.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThCargo_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN SET NOCOUNT ON;DELETE sigavnomina.dbo.NmCatalogo WHERE Id=@Id AND Tipo=N'cargos' AND Version=@Version_Original;SELECT @@ROWCOUNT Filas;END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThEmpleado_Insertar @Activo bit,@Apellidos nvarchar(100),@CargoId int,@DependenciaId int,@Direccion nvarchar(200),@Email nvarchar(150),@FechaIngreso date,@FechaNacimiento date,@FechaRegistro datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Nombres nvarchar(100),@NumeroIdentificacion nvarchar(30),@Telefono nvarchar(30),@TipoIdentificacionId int,@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Tipo nvarchar(10)=(SELECT codigo FROM dbo.TiposIdentificacion WHERE idTipoIdentificacion=@TipoIdentificacionId);
 IF @Tipo IS NULL THROW 51140,N'Tipo de identificación no disponible.',1;
 DECLARE @Resultado TABLE(Id int,Version binary(8));
 INSERT sigavnomina.dbo.NmEmpleado(TipoIdentificacion,Identificacion,Nombres,Apellidos,Nacimiento,Correo,Telefono,Direccion,Activo,UsuarioId,CargoId,DependenciaId,FirmaImagen,FirmaTipo,FechaIngreso,FechaRegistro)
 OUTPUT inserted.Id,inserted.Version INTO @Resultado
 VALUES(@Tipo,LTRIM(RTRIM(@NumeroIdentificacion)),LTRIM(RTRIM(@Nombres)),LTRIM(RTRIM(@Apellidos)),@FechaNacimiento,@Email,@Telefono,@Direccion,@Activo,@UsuarioId,@CargoId,@DependenciaId,@FirmaImagen,@FirmaTipo,@FechaIngreso,@FechaRegistro);
 SELECT n.Id,n.Version FROM sigavnomina.dbo.NmEmpleado n JOIN @Resultado r ON r.Id=n.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThEmpleado_Actualizar @Id int,@Activo bit,@Apellidos nvarchar(100),@CargoId int,@DependenciaId int,@Direccion nvarchar(200),@Email nvarchar(150),@FechaIngreso date,@FechaNacimiento date,@FechaRegistro datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Nombres nvarchar(100),@NumeroIdentificacion nvarchar(30),@Telefono nvarchar(30),@TipoIdentificacionId int,@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Tipo nvarchar(10)=(SELECT codigo FROM dbo.TiposIdentificacion WHERE idTipoIdentificacion=@TipoIdentificacionId);
 IF @Tipo IS NULL THROW 51140,N'Tipo de identificación no disponible.',1;
 DECLARE @Resultado TABLE(Id int);
 UPDATE sigavnomina.dbo.NmEmpleado SET TipoIdentificacion=@Tipo,Identificacion=LTRIM(RTRIM(@NumeroIdentificacion)),Nombres=LTRIM(RTRIM(@Nombres)),Apellidos=LTRIM(RTRIM(@Apellidos)),Nacimiento=@FechaNacimiento,Correo=@Email,Telefono=@Telefono,Direccion=@Direccion,Activo=@Activo,UsuarioId=@UsuarioId,CargoId=@CargoId,DependenciaId=@DependenciaId,FirmaImagen=@FirmaImagen,FirmaTipo=@FirmaTipo,FechaIngreso=@FechaIngreso,FechaRegistro=@FechaRegistro
 OUTPUT inserted.Id INTO @Resultado WHERE Id=@Id AND Version=@Version_Original;
 SELECT n.Version FROM sigavnomina.dbo.NmEmpleado n JOIN @Resultado r ON r.Id=n.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThEmpleado_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN SET NOCOUNT ON;DELETE sigavnomina.dbo.NmEmpleado WHERE Id=@Id AND Version=@Version_Original;SELECT @@ROWCOUNT Filas;END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThContrato_Insertar @EmpleadoId int,@Estado nvarchar(30),@Fin date,@Inicio date,@Numero nvarchar(40),@Objeto nvarchar(1000),@Tipo nvarchar(30)
AS BEGIN THROW 51140,N'Registra el contrato completo desde Nómina para definir salario, jornada, empresa y afiliaciones en el maestro compartido.',1;END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThContrato_Actualizar @Id int,@EmpleadoId int,@Estado nvarchar(30),@Fin date,@Inicio date,@Numero nvarchar(40),@Objeto nvarchar(1000),@Tipo nvarchar(30),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM sigavnomina.dbo.NmContrato WHERE Id=@Id AND Version=@Version_Original) BEGIN SELECT CAST(NULL AS binary(8)) Version WHERE 1=0;RETURN;END;
 IF EXISTS(SELECT 1 FROM sigavnomina.dbo.NmNovedad WHERE ContratoId=@Id) OR EXISTS(SELECT 1 FROM sigavnomina.dbo.NmLiquidacionEmpleado WHERE ContratoId=@Id)
 THROW 51140,N'El contrato tiene movimientos de Nómina y conserva sus condiciones históricas.',1;
 IF @Estado NOT IN(N'Activo',N'Finalizado',N'Anulado') OR @Inicio IS NULL OR @Fin<@Inicio THROW 51140,N'Estado o fechas contractuales inválidas.',1;
 IF NOT EXISTS(SELECT 1 FROM sigavnomina.dbo.NmContrato WHERE Id=@Id AND EmpleadoId=@EmpleadoId AND Numero=@Numero) THROW 51140,N'No se puede trasladar el contrato a otra persona o cambiar su número.',1;
 DECLARE @TipoId int=(SELECT TipoContratoId FROM sigavnomina.dbo.NmContrato WHERE Id=@Id);
 IF NOT EXISTS(SELECT 1 FROM dbo.ThContrato WHERE Id=@Id AND Tipo=@Tipo)
 BEGIN
 SET @TipoId=NULL;
 SELECT TOP(1) @TipoId=Id FROM sigavnomina.dbo.NmCatalogo WHERE Tipo=N'tipos-contrato' AND Activo=1 AND Codigo=CASE @Tipo WHEN N'Indefinido' THEN N'IND' WHEN N'Fijo' THEN N'FIJO' WHEN N'ObraLabor' THEN N'OBRA' ELSE N'' END ORDER BY Id;
 IF @TipoId IS NULL THROW 51140,N'El tipo contractual no tiene una equivalencia activa en Nómina.',1;
 END;
 IF @Estado=N'Activo' AND EXISTS(SELECT 1 FROM sigavnomina.dbo.NmContrato n JOIN sigavnomina.dbo.NmContrato c ON c.Id=@Id WHERE n.Id<>@Id AND n.EmpresaId=c.EmpresaId AND n.EmpleadoId=@EmpleadoId AND n.Activo=1 AND (n.Fin IS NULL OR n.Fin>=@Inicio) AND (@Fin IS NULL OR n.Inicio<=@Fin))
 THROW 51140,N'El contrato se superpone con otro contrato activo.',1;
 DECLARE @Resultado TABLE(Id int);
 UPDATE sigavnomina.dbo.NmContrato SET TipoContratoId=@TipoId,Inicio=@Inicio,Fin=@Fin,Objeto=@Objeto,Activo=CASE WHEN @Estado=N'Activo' THEN 1 ELSE 0 END,Anulado=CASE WHEN @Estado=N'Anulado' THEN 1 ELSE 0 END
 OUTPUT inserted.Id INTO @Resultado WHERE Id=@Id AND Version=@Version_Original;
 SELECT n.Version FROM sigavnomina.dbo.NmContrato n JOIN @Resultado r ON r.Id=n.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThContrato_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN SET NOCOUNT ON;DELETE sigavnomina.dbo.NmContrato WHERE Id=@Id AND Version=@Version_Original;SELECT @@ROWCOUNT Filas;END;
GO
CREATE OR ALTER TRIGGER dbo.tr_ThEmpleado_EliminarCompartido ON dbo.ThEmpleado INSTEAD OF DELETE
AS BEGIN SET NOCOUNT ON;DELETE n FROM sigavnomina.dbo.NmEmpleado n JOIN deleted d ON d.Id=n.Id;END;
GO
CREATE OR ALTER TRIGGER dbo.tr_ThContrato_EliminarCompartido ON dbo.ThContrato INSTEAD OF DELETE
AS BEGIN SET NOCOUNT ON;DELETE n FROM sigavnomina.dbo.NmContrato n JOIN deleted d ON d.Id=n.Id;END;
GO
CREATE OR ALTER TRIGGER dbo.tr_ThCargo_EliminarCompartido ON dbo.ThCargo INSTEAD OF DELETE
AS BEGIN SET NOCOUNT ON;DELETE n FROM sigavnomina.dbo.NmCatalogo n JOIN deleted d ON d.Id=n.Id WHERE n.Tipo=N'cargos';END;
GO
CREATE OR ALTER TRIGGER dbo.tr_ThEmpleado_ActualizarCompartido ON dbo.ThEmpleado INSTEAD OF UPDATE
AS
BEGIN
 SET NOCOUNT ON;
 UPDATE n SET TipoIdentificacion=t.codigo,Identificacion=i.NumeroIdentificacion,Nombres=i.Nombres,Apellidos=i.Apellidos,Nacimiento=i.FechaNacimiento,Correo=i.Email,Telefono=i.Telefono,Direccion=i.Direccion,Activo=i.Activo,UsuarioId=i.UsuarioId,CargoId=i.CargoId,DependenciaId=i.DependenciaId,FirmaImagen=i.FirmaImagen,FirmaTipo=i.FirmaTipo,FechaIngreso=i.FechaIngreso,FechaRegistro=i.FechaRegistro
 FROM sigavnomina.dbo.NmEmpleado n JOIN inserted i ON i.Id=n.Id JOIN deleted d ON d.Id=i.Id JOIN dbo.TiposIdentificacion t ON t.idTipoIdentificacion=i.TipoIdentificacionId WHERE n.Version=d.Version;
END;
GO
CREATE OR ALTER TRIGGER dbo.tr_Usuarios_PersonalCompartido ON dbo.Usuarios AFTER UPDATE,DELETE
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM sigavnomina.dbo.NmEmpleado e JOIN deleted d ON d.idCliente=e.UsuarioId LEFT JOIN dbo.Usuarios u ON u.idCliente=e.UsuarioId LEFT JOIN dbo.TiposIdentificacion t ON t.idTipoIdentificacion=u.idTipoIdentificacion WHERE u.idCliente IS NULL OR u.numeroIdentificacion<>e.Identificacion OR t.codigo<>e.TipoIdentificacion)
 THROW 51140,N'La cuenta tiene una ficha compartida vinculada; conserva su identificación y asociación.',1;
END;
GO
CREATE OR ALTER TRIGGER dbo.tr_Dependencias_PersonalCompartido ON dbo.Dependencias AFTER UPDATE,DELETE
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM sigavnomina.dbo.NmEmpleado e JOIN deleted d ON d.Id=e.DependenciaId WHERE NOT EXISTS(SELECT 1 FROM dbo.Dependencias n WHERE n.Id=d.Id))
 THROW 51140,N'La dependencia tiene colaboradores asociados en el maestro compartido.',1;
END;
GO
-- Validación de referencias locales a maestros de otra base de la misma instancia.
DECLARE @Tabla sysname,@Columna sysname,@Maestro nvarchar(30),@Sql nvarchar(max),@Condiciones nvarchar(max);
DECLARE tablas CURSOR LOCAL FAST_FORWARD FOR SELECT DISTINCT Tabla FROM dbo.ThReferenciaMaestroCompartido;
OPEN tablas;FETCH NEXT FROM tablas INTO @Tabla;
WHILE @@FETCH_STATUS=0
BEGIN
 SET @Condiciones=N'';
 SELECT @Condiciones=@Condiciones+N'IF EXISTS(SELECT 1 FROM inserted i WHERE i.'+QUOTENAME(Columna)+N' IS NOT NULL AND NOT EXISTS(SELECT 1 FROM sigavnomina.dbo.'+CASE Maestro WHEN N'Empleado' THEN N'NmEmpleado' ELSE N'NmCatalogo' END+N' m WHERE m.Id=i.'+QUOTENAME(Columna)+CASE Maestro WHEN N'Cargo' THEN N' AND m.Tipo=N''cargos''' ELSE N'' END+N')) THROW 51140,N''Referencia de personal no disponible en el maestro compartido.'',1;'
 FROM dbo.ThReferenciaMaestroCompartido WHERE Tabla=@Tabla;
 SET @Sql=N'CREATE OR ALTER TRIGGER dbo.'+QUOTENAME(N'tr_'+@Tabla+N'_MaestroCompartido')+N' ON dbo.'+QUOTENAME(@Tabla)+N' AFTER INSERT,UPDATE AS BEGIN SET NOCOUNT ON;'+@Condiciones+N' END;';
 EXEC sys.sp_executesql @Sql;
 FETCH NEXT FROM tablas INTO @Tabla;
END;
CLOSE tablas;DEALLOCATE tablas;
