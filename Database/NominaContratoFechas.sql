-- Fechas ya pagadas de cada contrato y sus periodos de vacaciones: son la base de la liquidación definitiva.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS
 THROW 51000,N'Este proceso pertenece exclusivamente a la base de trabajo de Nómina.',1;
IF OBJECT_ID(N'dbo.NmContratoFechas',N'U') IS NULL
 CREATE TABLE dbo.NmContratoFechas(ContratoId int NOT NULL PRIMARY KEY REFERENCES dbo.NmContrato(Id) ON DELETE CASCADE,UltimaPrima date NULL,UltimaCesantia date NULL,VacacionesHasta date NULL,UltimoAumento date NULL,ProvisionVacaciones decimal(18,2) NOT NULL CONSTRAINT DF_NmContratoFechas_Provision DEFAULT 0,Version rowversion NOT NULL,CONSTRAINT CK_NmContratoFechas CHECK(ProvisionVacaciones>=0));
IF OBJECT_ID(N'dbo.NmPeriodoVacacional',N'U') IS NULL
 CREATE TABLE dbo.NmPeriodoVacacional(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id) ON DELETE CASCADE,Inicio date NOT NULL,Fin date NOT NULL,Dias decimal(6,2) NOT NULL,Disfrutados decimal(6,2) NOT NULL,Compensados decimal(6,2) NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_NmPeriodoVacacional UNIQUE(ContratoId,Inicio),CONSTRAINT CK_NmPeriodoVacacional CHECK(Fin>Inicio AND Dias>=0 AND Disfrutados>=0 AND Compensados>=0));
GO
-- Siembra única con la copia importada y, para los periodos, con el origen si está en este servidor (solo SELECT).
IF NOT EXISTS(SELECT 1 FROM dbo.NmContratoFechas) AND OBJECT_ID(N'dbo.NmRegistroOrigen',N'U') IS NOT NULL
 INSERT dbo.NmContratoFechas(ContratoId,UltimaPrima,UltimaCesantia,VacacionesHasta,UltimoAumento,ProvisionVacaciones)
 SELECT c.Id,v.P,v.I,v.V,v.A,CASE WHEN v.S>0 THEN v.S ELSE 0 END FROM dbo.NmContrato c
 CROSS APPLY(SELECT TOP(1) Datos FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND RegistroId=c.Id ORDER BY Id DESC)o
 CROSS APPLY(SELECT NULLIF(TRY_CONVERT(date,LEFT(JSON_VALUE(o.Datos,'$.ultima_fecha_primas'),10)),'19000101') P,NULLIF(TRY_CONVERT(date,LEFT(JSON_VALUE(o.Datos,'$.ultima_fecha_intereses_cesantias'),10)),'19000101') I,NULLIF(TRY_CONVERT(date,LEFT(JSON_VALUE(o.Datos,'$.ultimaFechaVacaciones'),10)),'19000101') V,NULLIF(TRY_CONVERT(date,LEFT(JSON_VALUE(o.Datos,'$.fecha_ultimo_aumento'),10)),'19000101') A,ISNULL(TRY_CONVERT(decimal(18,2),JSON_VALUE(o.Datos,'$.saldo_provision_vacaciones')),0) S)v;
IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodoVacacional) AND OBJECT_ID(N'dbo.NmRegistroOrigen',N'U') IS NOT NULL
BEGIN
 IF EXISTS(SELECT 1 FROM dbo.NmRegistroOrigen WHERE Tabla=N'dias_disfrute_pendiente_por_empleado')
  INSERT dbo.NmPeriodoVacacional(ContratoId,Inicio,Fin,Dias,Disfrutados,Compensados)
  SELECT c.Id,d.Inicio,d.Fin,d.V,d.D,d.C FROM dbo.NmRegistroOrigen x CROSS APPLY OPENJSON(x.Datos) WITH(Contrato nvarchar(20) '$.contrato',Inicio date '$.fecha_inicio',Fin date '$.fecha_fin',V decimal(6,2) '$.dias_vacaciones',D decimal(6,2) '$.dias_disfrutados',C decimal(6,2) '$.dias_compensados')d JOIN dbo.NmRegistroOrigen k ON k.Tabla=N'contratos' AND k.Clave=d.Contrato JOIN dbo.NmContrato c ON c.Id=k.RegistroId WHERE x.Tabla=N'dias_disfrute_pendiente_por_empleado';
 ELSE IF DB_ID(N'Sisma_Nomina') IS NOT NULL AND HAS_DBACCESS(N'Sisma_Nomina')=1
  EXEC(N'INSERT dbo.NmPeriodoVacacional(ContratoId,Inicio,Fin,Dias,Disfrutados,Compensados)
  SELECT c.Id,d.fecha_inicio,d.fecha_fin,d.dias_vacaciones,ISNULL(d.dias_disfrutados,0),ISNULL(d.dias_compensados,0) FROM Sisma_Nomina.dbo.dias_disfrute_pendiente_por_empleado d JOIN dbo.NmRegistroOrigen k ON k.Tabla=N''contratos'' AND k.Clave=CONVERT(nvarchar(20),d.contrato) JOIN dbo.NmContrato c ON c.Id=k.RegistroId;');
END;
GO
-- Días pendientes a una fecha: los periodos completos menos lo tomado, más la parte proporcional del periodo en curso.
CREATE OR ALTER FUNCTION dbo.fn_Nm_VacacionesPendientes(@ContratoId int,@Hasta date) RETURNS TABLE AS RETURN
 SELECT p.Periodos,p.Completos,CONVERT(decimal(9,2),p.EnCurso+CASE WHEN d.Desde<=@Hasta THEN ROUND(dbo.fn_Nm_Dias30(d.Desde,@Hasta)*15/360.0,2) ELSE 0 END) Proporcional
 FROM(SELECT COUNT(*) Periodos,MAX(Fin) Fin,ISNULL(SUM(CASE WHEN Fin<=@Hasta AND Dias>Disfrutados+Compensados THEN Dias-Disfrutados-Compensados ELSE 0 END),0) Completos,
   ISNULL(SUM(CASE WHEN Fin>@Hasta THEN ROUND(dbo.fn_Nm_Dias30(Inicio,@Hasta)*Dias/360.0,2)-Disfrutados-Compensados ELSE 0 END),0) EnCurso FROM dbo.NmPeriodoVacacional WHERE ContratoId=@ContratoId AND Inicio<=@Hasta)p
 JOIN dbo.NmContrato c ON c.Id=@ContratoId LEFT JOIN dbo.NmContratoFechas f ON f.ContratoId=c.Id
 CROSS APPLY(SELECT MAX(x.F) Desde FROM(VALUES(c.Inicio),(DATEADD(day,1,p.Fin)),(CASE WHEN f.VacacionesHasta>c.Inicio THEN DATEADD(day,1,f.VacacionesHasta) END))x(F))d;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarContratoFechas @UsuarioId int,@ContratoId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId) THROW 51004,N'Contrato no encontrado.',1;
 DECLARE @Hoy date=CONVERT(date,GETDATE());
 SELECT c.Id,c.Numero,c.EmpresaId,c.Inicio,c.Fin,c.Activo,e.Nombres+N' '+e.Apellidos Colaborador,e.Identificacion,COALESCE(s.Salario,c.Salario) Salario,
  f.UltimaPrima,f.UltimaCesantia,f.VacacionesHasta,CASE WHEN s.Desde>ISNULL(f.UltimoAumento,'19000101') THEN s.Desde ELSE f.UltimoAumento END UltimoAumento,ISNULL(f.ProvisionVacaciones,0) ProvisionVacaciones,f.Version,
  CONVERT(decimal(9,2),v.Completos) Completos,v.Proporcional,r.Id RetiroId,r.Estado RetiroEstado,r.Version RetiroVersion,r.Hasta RetiroHasta,r.Causa RetiroCausa,r.Neto RetiroNeto,r.Creado RetiroCreado
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId LEFT JOIN dbo.NmContratoFechas f ON f.ContratoId=c.Id CROSS APPLY dbo.fn_Nm_VacacionesPendientes(c.Id,@Hoy)v
 OUTER APPLY(SELECT TOP(1) Salario,Desde FROM dbo.NmSalarioVigencia WHERE ContratoId=c.Id AND Desde<=@Hoy ORDER BY Desde DESC)s
 OUTER APPLY(SELECT TOP(1) p.Id,p.Estado,p.Version,p.Hasta,p.Causa,p.Neto,p.Creado FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=p.Id WHERE pe.ContratoId=c.Id AND p.Tipo=N'Retiro' AND p.Estado<>N'Anulada' ORDER BY p.Id DESC)r WHERE c.Id=@ContratoId;
 SELECT Id,Inicio,Fin,Dias,Disfrutados,Compensados,Version FROM dbo.NmPeriodoVacacional WHERE ContratoId=@ContratoId ORDER BY Inicio DESC;
END;
GO
-- Una fecha vacía conserva la registrada. Al generar periodos se rehacen solo los que no tienen días tomados.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarContratoFechas @UsuarioId int,@ContratoId int,@UltimaPrima date=NULL,@UltimaCesantia date=NULL,@VacacionesHasta date=NULL,@UltimoAumento date=NULL,@Provision decimal(18,2)=NULL,@Generar bit=0,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET @Provision=ROUND(@Provision,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Hoy date=CONVERT(date,GETDATE()),@Inicio date,@Actual binary(8),@Existe bit=0,@Antes nvarchar(max),@Creados int=0,@Retirados int=0;
 SELECT @Inicio=Inicio FROM dbo.NmContrato WHERE Id=@ContratoId AND Activo=1;
 IF @Inicio IS NULL THROW 51003,N'Selecciona un contrato activo.',1;
 SELECT @Existe=1,@Actual=Version FROM dbo.NmContratoFechas WITH(UPDLOCK,HOLDLOCK) WHERE ContratoId=@ContratoId;
 IF @Existe=0 AND @Version IS NOT NULL OR @Existe=1 AND (@Version IS NULL OR @Version<>@Actual) THROW 51005,N'Las fechas del contrato cambiaron. Ciérralo y vuelve a abrirlo.',1;
 IF @UltimaPrima<@Inicio OR @UltimaCesantia<@Inicio OR @VacacionesHasta<@Inicio OR @UltimoAumento<@Inicio THROW 51003,N'Ninguna fecha puede ser anterior al ingreso del contrato.',1;
 IF @UltimaPrima>EOMONTH(@Hoy) OR @UltimaCesantia>EOMONTH(@Hoy) OR @UltimoAumento>EOMONTH(@Hoy) THROW 51003,N'Las fechas de prima, cesantías y aumento no pueden pasar del fin de este mes.',1;
 IF @VacacionesHasta>DATEADD(year,1,@Hoy) THROW 51003,N'Las vacaciones cubiertas no pueden pasar de un año hacia adelante.',1;
 IF @Provision<0 THROW 51003,N'La provisión de descuentos no puede ser negativa.',1;
 SET @Antes=(SELECT f.*,JSON_QUERY((SELECT Inicio,Fin,Dias,Disfrutados,Compensados FROM dbo.NmPeriodoVacacional WHERE @Generar=1 AND ContratoId=@ContratoId FOR JSON PATH)) Periodos FROM dbo.NmContratoFechas f WHERE ContratoId=@ContratoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @Existe=0 INSERT dbo.NmContratoFechas(ContratoId,UltimaPrima,UltimaCesantia,VacacionesHasta,UltimoAumento,ProvisionVacaciones) VALUES(@ContratoId,@UltimaPrima,@UltimaCesantia,@VacacionesHasta,@UltimoAumento,ISNULL(@Provision,0));
 ELSE UPDATE dbo.NmContratoFechas SET UltimaPrima=ISNULL(@UltimaPrima,UltimaPrima),UltimaCesantia=ISNULL(@UltimaCesantia,UltimaCesantia),VacacionesHasta=ISNULL(@VacacionesHasta,VacacionesHasta),UltimoAumento=ISNULL(@UltimoAumento,UltimoAumento),ProvisionVacaciones=ISNULL(@Provision,ProvisionVacaciones) WHERE ContratoId=@ContratoId;
 IF @Generar=1
 BEGIN
  DECLARE @D date=@Inicio,@F date,@Cruce date,@Dias decimal(6,2)=ISNULL((SELECT TOP(1) Dias FROM dbo.NmPeriodoVacacional WHERE ContratoId=@ContratoId ORDER BY Inicio DESC),15);
  SELECT @D=DATEADD(day,1,VacacionesHasta) FROM dbo.NmContratoFechas WHERE ContratoId=@ContratoId AND VacacionesHasta>@Inicio;
  DELETE dbo.NmPeriodoVacacional WHERE ContratoId=@ContratoId AND Disfrutados=0 AND Compensados=0;SET @Retirados=@@ROWCOUNT;
  WHILE 1=1
  BEGIN
   SET @F=DATEADD(day,-1,DATEADD(year,1,@D));IF @F>@Hoy BREAK;
   SET @Cruce=(SELECT MAX(Fin) FROM dbo.NmPeriodoVacacional WHERE ContratoId=@ContratoId AND Inicio<=@F AND Fin>=@D);
   IF @Cruce IS NOT NULL BEGIN SET @D=DATEADD(day,1,@Cruce);CONTINUE;END;
   INSERT dbo.NmPeriodoVacacional(ContratoId,Inicio,Fin,Dias,Disfrutados,Compensados) VALUES(@ContratoId,@D,@F,@Dias,0,0);SELECT @Creados+=1,@D=DATEADD(day,1,@F);
  END;
 END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContratoFechas',@ContratoId,CASE WHEN @Existe=1 THEN N'Editar' ELSE N'Crear' END,@Antes,(SELECT f.*,JSON_QUERY((SELECT Inicio,Fin,Dias,Disfrutados,Compensados FROM dbo.NmPeriodoVacacional WHERE @Generar=1 AND ContratoId=@ContratoId FOR JSON PATH)) Periodos FROM dbo.NmContratoFechas f WHERE ContratoId=@ContratoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 COMMIT;SELECT @Creados Creados,@Retirados Retirados;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarPeriodoVacacional @UsuarioId int,@ContratoId int,@Id int,@Dias decimal(6,2),@Disfrutados decimal(6,2),@Compensados decimal(6,2),@Version binary(8)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 IF @Dias IS NULL OR @Disfrutados IS NULL OR @Compensados IS NULL OR @Dias<0 OR @Dias>60 OR @Disfrutados<0 OR @Compensados<0 THROW 51003,N'Registra los días con valores entre 0 y 60.',1;
 IF @Disfrutados+@Compensados>@Dias THROW 51003,N'Los días disfrutados y compensados no pueden sumar más que los días del periodo.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Antes nvarchar(max)=(SELECT v.* FROM dbo.NmPeriodoVacacional v WITH(UPDLOCK,HOLDLOCK) JOIN dbo.NmContrato c ON c.Id=v.ContratoId AND c.Activo=1 WHERE v.Id=@Id AND v.ContratoId=@ContratoId AND v.Version=@Version FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @Antes IS NULL THROW 51005,N'El periodo cambió o el contrato está inactivo. Vuelve a abrir los periodos.',1;
 UPDATE dbo.NmPeriodoVacacional SET Dias=@Dias,Disfrutados=@Disfrutados,Compensados=@Compensados WHERE Id=@Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodoVacacional',@Id,N'Editar',@Antes,(SELECT * FROM dbo.NmPeriodoVacacional WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarContratoFechas TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarContratoFechas TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarPeriodoVacacional TO NmEjecutorProcesos;
