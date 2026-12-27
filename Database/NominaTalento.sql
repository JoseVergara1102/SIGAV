-- Consulta de personal y soportes compartidos con Talento Humano.
SET XACT_ABORT ON;
IF DB_NAME()<>N'sigavnomina' COLLATE Latin1_General_CI_AS THROW 51000,N'Instala la integración en sigavnomina.',1;
GO
CREATE OR ALTER VIEW dbo.vw_Nm_TalentoEmpleados
AS
 SELECT e.Id,UPPER(LTRIM(RTRIM(t.codigo))) TipoIdentificacion,LTRIM(RTRIM(e.NumeroIdentificacion)) Identificacion,
 e.Nombres,e.Apellidos,e.FechaNacimiento Nacimiento,e.Email Correo,e.Telefono,e.Direccion,e.Activo,
 c.Codigo CargoCodigo,c.Nombre Cargo,d.Nombre Dependencia,
 CONVERT(bit,CASE WHEN UPPER(LTRIM(RTRIM(t.codigo))) IN(N'CC',N'CE',N'TI',N'PA',N'PEP',N'PPT',N'OTRO')
 AND LEN(LTRIM(RTRIM(e.NumeroIdentificacion)))>0 AND LEN(LTRIM(RTRIM(e.Nombres)))>0 AND LEN(LTRIM(RTRIM(e.Apellidos)))>0 THEN 1 ELSE 0 END) Valido
 FROM SigavSeguridad.dbo.ThEmpleado e
 JOIN SigavSeguridad.dbo.TiposIdentificacion t ON t.idTipoIdentificacion=e.TipoIdentificacionId
 LEFT JOIN SigavSeguridad.dbo.ThCargo c ON c.Id=e.CargoId
 LEFT JOIN SigavSeguridad.dbo.Dependencias d ON d.Id=e.DependenciaId;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarTalento @UsuarioId int,@Q nvarchar(150)=NULL,@Pagina int=1,@EmpleadoId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.talento';
 IF @EmpleadoId IS NOT NULL
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_TalentoEmpleados WHERE Id=@EmpleadoId) THROW 51004,N'Colaborador no encontrado.',1;
  SELECT e.*,n.Id NominaId FROM dbo.vw_Nm_TalentoEmpleados e LEFT JOIN dbo.NmEmpleado n ON n.TipoIdentificacion=e.TipoIdentificacion AND n.Identificacion=e.Identificacion WHERE e.Id=@EmpleadoId;
  SELECT c.Id,c.Numero,c.Tipo,c.Inicio,c.Fin,c.Estado,c.Objeto,
   (SELECT TOP(1) n.Id FROM dbo.NmContrato n JOIN dbo.NmEmpleado e ON e.Id=n.EmpleadoId JOIN dbo.vw_Nm_TalentoEmpleados t ON t.TipoIdentificacion=e.TipoIdentificacion AND t.Identificacion=e.Identificacion WHERE t.Id=c.EmpleadoId AND n.Numero=c.Numero ORDER BY n.Id) NominaId
  FROM SigavSeguridad.dbo.ThContrato c WHERE c.EmpleadoId=@EmpleadoId ORDER BY c.Inicio DESC,c.Id DESC;
  SELECT SalarioBase,VigenteDesde,Origen FROM SigavSeguridad.dbo.ThSalario WHERE EmpleadoId=@EmpleadoId;
  SELECT a.Id,m.Nombre Motivo,a.Inicio,a.Fin,a.Horas,a.Observacion FROM SigavSeguridad.dbo.ThAusencia a JOIN SigavSeguridad.dbo.ThMotivoAusencia m ON m.Id=a.MotivoId WHERE a.EmpleadoId=@EmpleadoId AND a.Estado=N'Aprobada' ORDER BY a.Inicio DESC;
  SELECT Id,Inicio,Fin,Reintegro,DiasHabiles,Observaciones FROM SigavSeguridad.dbo.ThVacacion WHERE EmpleadoId=@EmpleadoId AND Estado=N'Aprobada' ORDER BY Inicio DESC;
  SELECT p.Id,p.Tipo,p.Entidad,p.Referencia,p.MontoTotal,p.ValorCuota,p.Cuotas,p.InicioDescuento,
   p.MontoTotal-ISNULL((SELECT SUM(a.Valor) FROM SigavSeguridad.dbo.ThAbonoPrestamo a WHERE a.PrestamoId=p.Id AND a.Anulado=0),0) Saldo
  FROM SigavSeguridad.dbo.ThPrestamo p WHERE p.EmpleadoId=@EmpleadoId AND p.Estado=N'Aprobada' ORDER BY p.InicioDescuento DESC;
  RETURN;
 END;
 SET @Pagina=CASE WHEN @Pagina<1 THEN 1 ELSE @Pagina END;
 SELECT COUNT(*) Total,SUM(CASE WHEN n.Id IS NULL AND e.Activo=1 AND e.Valido=1 THEN 1 ELSE 0 END) Pendientes,
 SUM(CASE WHEN e.Valido=0 THEN 1 ELSE 0 END) PorRevisar
 FROM dbo.vw_Nm_TalentoEmpleados e LEFT JOIN dbo.NmEmpleado n ON n.TipoIdentificacion=e.TipoIdentificacion AND n.Identificacion=e.Identificacion;
 SELECT e.*,n.Id NominaId FROM dbo.vw_Nm_TalentoEmpleados e LEFT JOIN dbo.NmEmpleado n ON n.TipoIdentificacion=e.TipoIdentificacion AND n.Identificacion=e.Identificacion
 WHERE @Q IS NULL OR e.Identificacion LIKE N'%'+@Q+N'%' OR e.Nombres LIKE N'%'+@Q+N'%' OR e.Apellidos LIKE N'%'+@Q+N'%'
 ORDER BY e.Apellidos,e.Nombres,e.Id OFFSET (@Pagina-1)*20 ROWS FETCH NEXT 21 ROWS ONLY;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_IncorporarTalento @UsuarioId int,@EmpleadoId int=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.talento',N'Crear';
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.empleados',N'Crear';
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.catalogos',N'Crear';
 -- Compatibilidad: el maestro compartido ya está disponible y no se vuelve a copiar.
 IF EXISTS(SELECT 1 FROM SigavSeguridad.sys.views WHERE name=N'ThEmpleado' AND schema_id=SCHEMA_ID(N'dbo'))
 BEGIN
  IF @EmpleadoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmEmpleado WHERE Id=@EmpleadoId)
   THROW 51004,N'Colaborador no encontrado.',1;
  SELECT 0 Empleados,0 Catalogos;RETURN;
 END;
 BEGIN TRY
 BEGIN TRANSACTION;EXEC dbo.usp_Nm_Bloqueo;
 IF @EmpleadoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_TalentoEmpleados WHERE Id=@EmpleadoId AND Activo=1 AND Valido=1)
 THROW 51003,N'El colaborador debe estar activo y tener identificación y nombres válidos.',1;
 DECLARE @Nuevos TABLE(Id int,Entidad nvarchar(80));
 INSERT dbo.NmEmpleado(TipoIdentificacion,Identificacion,Nombres,Apellidos,Nacimiento,Correo,Telefono,Direccion,Activo)
 OUTPUT inserted.Id,N'NmEmpleado' INTO @Nuevos
 SELECT e.TipoIdentificacion,e.Identificacion,e.Nombres,e.Apellidos,e.Nacimiento,e.Correo,e.Telefono,e.Direccion,1
 FROM dbo.vw_Nm_TalentoEmpleados e WHERE e.Activo=1 AND e.Valido=1 AND (@EmpleadoId IS NULL OR e.Id=@EmpleadoId)
 AND NOT EXISTS(SELECT 1 FROM dbo.NmEmpleado n WITH(UPDLOCK,HOLDLOCK) WHERE n.TipoIdentificacion=e.TipoIdentificacion AND n.Identificacion=e.Identificacion);
 INSERT dbo.NmCatalogo(Tipo,Codigo,Nombre,Descripcion,Activo)
 OUTPUT inserted.Id,N'NmCatalogo' INTO @Nuevos
 SELECT N'cargos',c.Codigo,c.Nombre,N'Origen: Talento Humano / cargo '+CONVERT(nvarchar(20),c.Id),1 FROM SigavSeguridad.dbo.ThCargo c
 WHERE c.Activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo n WITH(UPDLOCK,HOLDLOCK) WHERE n.Tipo=N'cargos' AND n.Codigo=c.Codigo)
 AND (@EmpleadoId IS NULL OR EXISTS(SELECT 1 FROM SigavSeguridad.dbo.ThEmpleado e WHERE e.Id=@EmpleadoId AND e.CargoId=c.Id));
 INSERT dbo.NmCatalogo(Tipo,Codigo,Nombre,Descripcion,Activo)
 OUTPUT inserted.Id,N'NmCatalogo' INTO @Nuevos
 SELECT N'ausencias',c.Codigo,c.Nombre,N'Origen: Talento Humano / motivo '+CONVERT(nvarchar(20),c.Id),1 FROM SigavSeguridad.dbo.ThMotivoAusencia c
 WHERE c.Activo=1 AND @EmpleadoId IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo n WITH(UPDLOCK,HOLDLOCK) WHERE n.Tipo=N'ausencias' AND n.Codigo=c.Codigo);
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion)
 SELECT SYSDATETIMEOFFSET(),N'admin',Entidad,Id,N'ImportarTalento' FROM @Nuevos;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,n.Entidad,n.Id,N'ImportarTalento',
 CASE WHEN n.Entidad=N'NmEmpleado' THEN (SELECT e.* FROM dbo.NmEmpleado e WHERE e.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
 ELSE (SELECT c.* FROM dbo.NmCatalogo c WHERE c.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) END,
 N'Incorporación aditiva desde SigavSeguridad / Talento Humano; registros existentes conservados.' FROM @Nuevos n;
 SELECT COUNT(CASE WHEN Entidad=N'NmEmpleado' THEN 1 END) Empleados,COUNT(CASE WHEN Entidad=N'NmCatalogo' THEN 1 END) Catalogos FROM @Nuevos;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;THROW;
 END CATCH;
END;
