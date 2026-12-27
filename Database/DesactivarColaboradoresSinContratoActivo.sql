-- Operación manual autorizada: conserva los registros e historiales.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N'sigavnomina' OR CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'))<>N'DESKTOP-1PSCFFQ'
 THROW 51140,N'Esta operación solo se ejecuta sobre la base local de Nómina.',1;
DECLARE @UsuarioId int=(SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario=N'admin');
IF @UsuarioId IS NULL THROW 51140,N'No se encontró el usuario de auditoría.',1;
BEGIN TRY
 BEGIN TRAN;
 EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Antes TABLE(Id int PRIMARY KEY,Datos nvarchar(max),Version binary(8));
 INSERT @Antes
 SELECT e.Id,(SELECT e.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),e.Version
 FROM dbo.NmEmpleado e WITH(UPDLOCK,HOLDLOCK)
 WHERE e.Activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato c WITH(UPDLOCK,HOLDLOCK) WHERE c.EmpleadoId=e.Id AND c.Activo=1 AND c.Anulado=0);
 DECLARE @Id int,@Datos nvarchar(max),@Version binary(8),@Cantidad int=(SELECT COUNT(*) FROM @Antes);
 DECLARE empleados CURSOR LOCAL FAST_FORWARD FOR SELECT Id,Datos,Version FROM @Antes;
 OPEN empleados;FETCH NEXT FROM empleados INTO @Id,@Datos,@Version;
 WHILE @@FETCH_STATUS=0
 BEGIN
  -- La firma se conserva sin convertir su contenido binario mediante JSON.
  SET @Datos=JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(@Datos,'$.Id',NULL),'$.Version',NULL),'$.FirmaImagen',NULL),'$.Activo',CAST(0 AS bit));
  EXEC dbo.usp_Nm_GuardarRegistro @UsuarioId=@UsuarioId,@Entidad=N'NmEmpleado',@Datos=@Datos,@Id=@Id OUTPUT,@Version=@Version,@SinResultado=1;
  FETCH NEXT FROM empleados INTO @Id,@Datos,@Version;
 END;
 CLOSE empleados;DEALLOCATE empleados;
 IF EXISTS(SELECT 1 FROM dbo.NmEmpleado e WHERE e.Activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato c WHERE c.EmpleadoId=e.Id AND c.Activo=1 AND c.Anulado=0))
  THROW 51140,N'Quedaron colaboradores activos sin contrato activo.',1;
 IF EXISTS(SELECT 1 FROM @Antes a JOIN dbo.NmEmpleado e ON e.Id=a.Id WHERE
  JSON_MODIFY(JSON_MODIFY(a.Datos,'$.Version',NULL),'$.Activo',CAST(0 AS bit))<>
  JSON_MODIFY((SELECT e.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),'$.Version',NULL))
  THROW 51140,N'La verificación detectó cambios adicionales al estado.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmEmpleado e JOIN SigavSeguridad.dbo.ThEmpleado th ON th.Id=e.Id WHERE e.Activo<>th.Activo)
  THROW 51140,N'Los estados no coinciden en Talento Humano.',1;
 COMMIT;
 SELECT @Cantidad Desactivados,(SELECT COUNT(*) FROM dbo.NmEmpleado WHERE Activo=1) ActivosRestantes,
 (SELECT COUNT(*) FROM dbo.NmEmpleado WHERE Activo=0) InactivosTotales;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
