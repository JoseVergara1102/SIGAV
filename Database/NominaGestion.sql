-- Gestión administrativa y salidas internas. Todas las escrituras son transaccionales.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Instala la gestión de Nómina en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmObligacion',N'U') IS NULL
CREATE TABLE dbo.NmObligacion(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Tipo nvarchar(20) NOT NULL,Tercero nvarchar(150) NOT NULL,Referencia nvarchar(100) NOT NULL,Capital decimal(18,2) NOT NULL,Cuota decimal(18,2) NOT NULL,Desde date NOT NULL,Hasta date NULL,Soporte nvarchar(1000) NOT NULL,Activa bit NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_NmObligacion UNIQUE(ContratoId,Referencia),CONSTRAINT CK_NmObligacion CHECK(Capital>0 AND Cuota>0 AND Cuota<=Capital AND (Hasta IS NULL OR Hasta>=Desde) AND Tipo IN(N'Prestamo',N'Libranza',N'Embargo')));
IF OBJECT_ID(N'dbo.NmCuotaPeriodo',N'U') IS NULL
CREATE TABLE dbo.NmCuotaPeriodo(Id int IDENTITY PRIMARY KEY,ObligacionId int NOT NULL REFERENCES dbo.NmObligacion(Id),PeriodoId int NOT NULL REFERENCES dbo.NmPeriodo(Id),NovedadId int NULL REFERENCES dbo.NmNovedad(Id),Valor decimal(18,2) NOT NULL,Estado nvarchar(20) NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion NOT NULL,CONSTRAINT UQ_NmCuotaPeriodo UNIQUE(ObligacionId,PeriodoId),CONSTRAINT CK_NmCuotaPeriodo CHECK(Valor>0 AND Estado IN(N'Reservada',N'Aplicada',N'Cancelada')));
IF OBJECT_ID(N'dbo.NmAbonoObligacion',N'U') IS NULL
CREATE TABLE dbo.NmAbonoObligacion(Id int IDENTITY PRIMARY KEY,ObligacionId int NOT NULL REFERENCES dbo.NmObligacion(Id),CuotaId int NULL REFERENCES dbo.NmCuotaPeriodo(Id),Fecha date NOT NULL,Valor decimal(18,2) NOT NULL,Referencia nvarchar(100) NOT NULL,Soporte nvarchar(1000) NOT NULL,UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,CONSTRAINT UQ_NmAbono UNIQUE(ObligacionId,Referencia),CONSTRAINT CK_NmAbono CHECK(Valor>0));
IF OBJECT_ID(N'dbo.NmMovimientoSaldo',N'U') IS NULL
CREATE TABLE dbo.NmMovimientoSaldo(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Tipo nvarchar(30) NOT NULL,Fecha date NOT NULL,Valor decimal(18,4) NOT NULL,Referencia nvarchar(100) NOT NULL,Soporte nvarchar(1000) NOT NULL,Origen nvarchar(20) NOT NULL,ReversaDeId int NULL REFERENCES dbo.NmMovimientoSaldo(Id),UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,CONSTRAINT UQ_NmMovimientoSaldo UNIQUE(ContratoId,Tipo,Referencia),CONSTRAINT CK_NmMovimientoSaldo CHECK(Valor<>0 AND Tipo IN(N'VacacionesDias',N'Prima',N'Cesantias',N'InteresesCesantias') AND Origen IN(N'Manual',N'Vacaciones')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmMovimientoSaldo') AND name=N'UX_NmSaldo_Reverso') CREATE UNIQUE INDEX UX_NmSaldo_Reverso ON dbo.NmMovimientoSaldo(ReversaDeId) WHERE ReversaDeId IS NOT NULL;
IF OBJECT_ID(N'dbo.NmSolicitudVacacion',N'U') IS NULL
CREATE TABLE dbo.NmSolicitudVacacion(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Inicio date NOT NULL,Fin date NOT NULL,Dias decimal(8,4) NOT NULL,Soporte nvarchar(1000) NOT NULL,Estado nvarchar(20) NOT NULL,MovimientoId int NULL REFERENCES dbo.NmMovimientoSaldo(Id),UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion NOT NULL,CONSTRAINT CK_NmSolicitudVacacion CHECK(Fin>=Inicio AND Dias>0 AND Dias<=DATEDIFF(day,Inicio,Fin)+1 AND Estado IN(N'Pendiente',N'Aprobada',N'Cancelada')));
IF OBJECT_ID(N'dbo.NmMapaContable',N'U') IS NULL
CREATE TABLE dbo.NmMapaContable(Id int IDENTITY PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),ConceptoId int NULL REFERENCES dbo.NmConcepto(Id),Clave int NOT NULL,CuentaDebito nvarchar(30) NULL,CuentaCredito nvarchar(30) NULL,Soporte nvarchar(1000) NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_NmMapaContable UNIQUE(EmpresaId,Clave),CONSTRAINT CK_NmMapaContable CHECK(Clave=ISNULL(ConceptoId,0)));
IF OBJECT_ID(N'dbo.NmAsientoInterno',N'U') IS NULL
CREATE TABLE dbo.NmAsientoInterno(Id int IDENTITY PRIMARY KEY,LiquidacionId int NOT NULL UNIQUE REFERENCES dbo.NmLiquidacion(Id),Creado datetimeoffset NOT NULL,UsuarioId int NOT NULL,Estado nvarchar(20) NOT NULL,TotalDebito decimal(18,2) NOT NULL,TotalCredito decimal(18,2) NOT NULL,EsPrueba bit NOT NULL,Version rowversion NOT NULL,CONSTRAINT CK_NmAsientoInterno CHECK(TotalDebito=TotalCredito AND Estado IN(N'Preparado',N'Reversado')));
IF OBJECT_ID(N'dbo.NmAsientoLinea',N'U') IS NULL
CREATE TABLE dbo.NmAsientoLinea(Id int IDENTITY PRIMARY KEY,AsientoId int NOT NULL REFERENCES dbo.NmAsientoInterno(Id),Cuenta nvarchar(30) NOT NULL,Identificacion nvarchar(30) NOT NULL,CentroCostoId int NOT NULL,Descripcion nvarchar(200) NOT NULL,Debito decimal(18,2) NOT NULL,Credito decimal(18,2) NOT NULL,CONSTRAINT CK_NmAsientoLinea CHECK(Debito>=0 AND Credito>=0 AND NOT(Debito>0 AND Credito>0)));
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RegistrarObligacion @UsuarioId int,@ContratoId int,@ConceptoId int,@Tipo nvarchar(20),@Tercero nvarchar(150),@Referencia nvarchar(100),@Capital decimal(18,2),@Cuota decimal(18,2),@Desde date,@Hasta date=NULL,@Soporte nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 JOIN dbo.vw_Nm_Empresa em ON em.Id=c.EmpresaId AND em.Activa=1 WHERE c.Id=@ContratoId AND c.Activo=1 AND @Desde>=c.Inicio AND (c.Fin IS NULL OR @Desde<=c.Fin)) THROW 51003,N'Selecciona un contrato activo y una fecha dentro de su vigencia.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Activo=1 AND Naturaleza=N'Deduccion') THROW 51003,N'La obligación requiere un concepto activo de deducción.',1;
 IF @Tipo IS NULL OR @Tipo NOT IN(N'Prestamo',N'Libranza',N'Embargo') OR ISNULL(@Capital,0)<=0 OR ISNULL(@Cuota,0)<=0 OR @Cuota>@Capital OR @Desde IS NULL OR (@Hasta IS NOT NULL AND @Hasta<@Desde) OR ISNULL(LTRIM(RTRIM(@Tercero)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Referencia)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Completa tipo, tercero, capital, cuota, vigencia y soporte válidos.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmObligacion WHERE ContratoId=@ContratoId AND Referencia=LTRIM(RTRIM(@Referencia))) THROW 51006,N'La obligación ya está registrada para este contrato.',1;
 INSERT dbo.NmObligacion(ContratoId,ConceptoId,Tipo,Tercero,Referencia,Capital,Cuota,Desde,Hasta,Soporte,Activa) VALUES(@ContratoId,@ConceptoId,@Tipo,LTRIM(RTRIM(@Tercero)),LTRIM(RTRIM(@Referencia)),@Capital,@Cuota,@Desde,@Hasta,@Soporte,1);
 DECLARE @Id int=CONVERT(int,SCOPE_IDENTITY());INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmObligacion',@Id,N'Crear',(SELECT o.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmObligacion o WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarGestion @UsuarioId int,@Vista nvarchar(30),@Id int=NULL,@ContratoId int=NULL,@Corte date=NULL
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Modulo nvarchar(80)=CASE @Vista WHEN N'Obligaciones' THEN N'nom.obligaciones' WHEN N'DetalleObligacion' THEN N'nom.obligaciones' WHEN N'Saldos' THEN N'nom.saldos' WHEN N'Vacaciones' THEN N'nom.vacaciones' WHEN N'Contabilidad' THEN N'nom.contabilidad' WHEN N'DetalleAsiento' THEN N'nom.contabilidad' WHEN N'Comprobantes' THEN N'nom.comprobantes' END;
 IF @Modulo IS NULL THROW 51003,N'Consulta inválida.',1;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,@Modulo,N'Consultar';
 IF @Corte IS NULL SET @Corte=CONVERT(date,DATEADD(hour,-5,SYSUTCDATETIME()));
 IF @ContratoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId) THROW 51004,N'Contrato no encontrado.',1;
 IF @Vista=N'DetalleObligacion' AND NOT EXISTS(SELECT 1 FROM dbo.NmObligacion WHERE Id=@Id) THROW 51004,N'Obligación no encontrada.',1;
 IF @Vista IN(N'Obligaciones',N'DetalleObligacion')
 BEGIN
  SELECT TOP(500) o.*,c.Numero Contrato,e.Nombres+N' '+e.Apellidos Empleado,co.Nombre Concepto,o.Capital-ISNULL(a.Abonado,0) SaldoDocumental,ISNULL(r.Reservado,0) Reservado,o.Capital-ISNULL(a.Abonado,0)-ISNULL(r.Reservado,0) Disponible
  FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.NmConcepto co ON co.Id=o.ConceptoId
  OUTER APPLY(SELECT SUM(Valor) Abonado FROM dbo.NmAbonoObligacion WHERE ObligacionId=o.Id)a
  OUTER APPLY(SELECT SUM(q.Valor-ISNULL(ab.Valor,0)) Reservado FROM dbo.NmCuotaPeriodo q OUTER APPLY(SELECT SUM(Valor) Valor FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)ab WHERE q.ObligacionId=o.Id AND q.Estado=N'Reservada')r
  WHERE(@Vista=N'Obligaciones' OR o.Id=@Id) ORDER BY o.Id DESC;
  IF @Vista=N'DetalleObligacion'
  BEGIN
   SELECT q.Id,q.PeriodoId,p.Codigo Periodo,q.Valor,q.Estado,q.Version,ISNULL(a.Abonado,0) Abonado,q.Valor-ISNULL(a.Abonado,0) Pendiente FROM dbo.NmCuotaPeriodo q JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId OUTER APPLY(SELECT SUM(Valor) Abonado FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.ObligacionId=@Id ORDER BY q.Id;
   SELECT Id,CuotaId,Fecha,Valor,Referencia,Soporte FROM dbo.NmAbonoObligacion WHERE ObligacionId=@Id ORDER BY Fecha,Id;
   SELECT Id,Codigo,Estado FROM dbo.NmPeriodo WHERE Estado=N'Abierto' ORDER BY Inicio DESC,Id DESC;RETURN;
  END;
 END;
 IF @Vista=N'Saldos' SELECT TOP(500) m.Id,m.ContratoId,c.Numero Contrato,e.Nombres+N' '+e.Apellidos Empleado,m.Tipo,m.Fecha,m.Valor,m.Referencia,m.Soporte,m.Origen,m.ReversaDeId,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmMovimientoSaldo r WHERE r.ReversaDeId=m.Id) THEN CONVERT(bit,1) ELSE CONVERT(bit,0) END Revertido FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE(@ContratoId IS NULL OR m.ContratoId=@ContratoId) AND m.Fecha<=@Corte ORDER BY m.Fecha DESC,m.Id DESC;
 IF @Vista=N'Vacaciones' SELECT TOP(500) v.*,c.Numero Contrato,e.Nombres+N' '+e.Apellidos Empleado FROM dbo.NmSolicitudVacacion v JOIN dbo.NmContrato c ON c.Id=v.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId ORDER BY v.Id DESC;
 IF @Vista=N'Contabilidad' SELECT TOP(500) m.*,e.Nombre Empresa,ISNULL(c.Nombre,N'Neto por pagar') Concepto FROM dbo.NmMapaContable m JOIN dbo.vw_Nm_Empresa e ON e.Id=m.EmpresaId LEFT JOIN dbo.NmConcepto c ON c.Id=m.ConceptoId WHERE @Id IS NULL OR m.Id=@Id ORDER BY m.Id DESC;
 IF @Vista=N'Comprobantes' SELECT TOP(500) l.Id,l.Secuencia,l.Estado,l.EsPrueba,l.Creada,l.Neto,p.Codigo Periodo,e.Nombre Empresa FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId ORDER BY l.Id DESC;
 IF @Vista=N'DetalleAsiento'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmAsientoInterno WHERE Id=@Id) THROW 51004,N'Asiento no encontrado.',1;
  SELECT a.*,p.Codigo Periodo,e.Nombre Empresa FROM dbo.NmAsientoInterno a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE a.Id=@Id;
  SELECT Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito FROM dbo.NmAsientoLinea WHERE AsientoId=@Id ORDER BY Id;RETURN;
 END;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Empleado,c.Activo FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId ORDER BY c.Numero;
 SELECT Id,Codigo,Nombre,Naturaleza FROM dbo.NmConcepto WHERE Activo=1 ORDER BY Codigo;
 SELECT Id,Codigo,Estado FROM dbo.NmPeriodo ORDER BY Inicio DESC,Id DESC;
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT l.Id,p.Codigo Periodo,l.Estado,l.Version FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Estado IN(N'Aprobada',N'Cerrada') ORDER BY l.Id DESC;
 IF @Vista=N'Saldos' SELECT c.Numero Contrato,m.Tipo,SUM(m.Valor) Saldo,@Corte Corte FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE(@ContratoId IS NULL OR m.ContratoId=@ContratoId) AND m.Fecha<=@Corte GROUP BY c.Id,c.Numero,m.Tipo ORDER BY c.Numero,m.Tipo;
 IF @Vista=N'Contabilidad' SELECT TOP(500) a.Id,a.LiquidacionId,a.Estado,a.TotalDebito,a.TotalCredito,a.Creado,a.EsPrueba,p.Codigo Periodo FROM dbo.NmAsientoInterno a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId ORDER BY a.Id DESC;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarMapaContable @UsuarioId int,@EmpresaId int,@ConceptoId int=NULL,@CuentaDebito nvarchar(30)=NULL,@CuentaCredito nvarchar(30)=NULL,@Soporte nvarchar(1000),@Id int=0,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad',@Accion;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 SET @CuentaDebito=NULLIF(LTRIM(RTRIM(@CuentaDebito)),N'');SET @CuentaCredito=NULLIF(LTRIM(RTRIM(@CuentaCredito)),N'');
 DECLARE @Naturaleza nvarchar(20),@Antes nvarchar(max),@Despues nvarchar(max);
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Selecciona una empresa activa y registra el soporte del mapa.',1;
 IF @ConceptoId IS NULL AND @CuentaCredito IS NULL THROW 51003,N'La cuenta del neto por pagar requiere un crédito.',1;
 IF @ConceptoId IS NOT NULL
 BEGIN
  SELECT @Naturaleza=Naturaleza FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Activo=1;
  IF @Naturaleza IS NULL OR (@Naturaleza IN(N'Devengo',N'Aporte',N'Provision') AND @CuentaDebito IS NULL) OR(@Naturaleza IN(N'Deduccion',N'Aporte',N'Provision') AND @CuentaCredito IS NULL) THROW 51003,N'Completa las cuentas requeridas por la naturaleza del concepto.',1;
 END;
 IF @Id=0
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.NmMapaContable WHERE EmpresaId=@EmpresaId AND Clave=ISNULL(@ConceptoId,0)) THROW 51006,N'El mapa ya existe. Edita usando la versión actual.',1;
  INSERT dbo.NmMapaContable(EmpresaId,ConceptoId,Clave,CuentaDebito,CuentaCredito,Soporte) VALUES(@EmpresaId,@ConceptoId,ISNULL(@ConceptoId,0),@CuentaDebito,@CuentaCredito,@Soporte);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 END
 ELSE
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmMapaContable WHERE Id=@Id AND Version=@Version AND EmpresaId=@EmpresaId AND Clave=ISNULL(@ConceptoId,0)) THROW 51005,N'El mapa cambió o no coincide con el concepto y la empresa.',1;
  SELECT @Antes=(SELECT * FROM dbo.NmMapaContable WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.NmMapaContable SET CuentaDebito=@CuentaDebito,CuentaCredito=@CuentaCredito,Soporte=@Soporte WHERE Id=@Id;
 END;
 SELECT @Despues=(SELECT * FROM dbo.NmMapaContable WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmMapaContable',@Id,@Accion,@Antes,@Despues,@Soporte);
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GenerarAsiento @UsuarioId int,@LiquidacionId int,@Version binary(8)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int,@Empresa int,@CuentaNeto nvarchar(30),@EsPrueba bit;
 SELECT @Id=Id FROM dbo.NmAsientoInterno WHERE LiquidacionId=@LiquidacionId;
 IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 SELECT @Empresa=p.EmpresaId,@EsPrueba=l.EsPrueba FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@LiquidacionId AND l.Version=@Version AND l.Estado IN(N'Aprobada',N'Cerrada');
 IF @Empresa IS NULL THROW 51005,N'La liquidación debe estar aprobada o cerrada y mantener su versión actual.',1;
 SELECT @CuentaNeto=CuentaCredito FROM dbo.NmMapaContable WHERE EmpresaId=@Empresa AND Clave=0;
 IF @CuentaNeto IS NULL THROW 51003,N'Configura la cuenta de netos por pagar para esta empresa.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId LEFT JOIN dbo.NmMapaContable m ON m.EmpresaId=@Empresa AND m.ConceptoId=d.ConceptoId WHERE e.LiquidacionId=@LiquidacionId AND d.Valor<>0 AND (m.Id IS NULL OR(d.Naturaleza IN(N'Devengo',N'Aporte',N'Provision') AND m.CuentaDebito IS NULL) OR(d.Naturaleza IN(N'Deduccion',N'Aporte',N'Provision') AND m.CuentaCredito IS NULL))) THROW 51003,N'Faltan cuentas para conceptos con valor en la liquidación.',1;
 INSERT dbo.NmAsientoInterno(LiquidacionId,Creado,UsuarioId,Estado,TotalDebito,TotalCredito,EsPrueba) VALUES(@LiquidacionId,SYSDATETIMEOFFSET(),@UsuarioId,N'Preparado',0,0,@EsPrueba);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 INSERT dbo.NmAsientoLinea(AsientoId,Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito)
 SELECT @Id,m.CuentaDebito,e.Identificacion,CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')),d.Nombre,d.Valor,0 FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmMapaContable m ON m.EmpresaId=@Empresa AND m.ConceptoId=d.ConceptoId WHERE e.LiquidacionId=@LiquidacionId AND d.Naturaleza IN(N'Devengo',N'Aporte',N'Provision') AND d.Valor<>0
 UNION ALL
 SELECT @Id,m.CuentaCredito,e.Identificacion,CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')),d.Nombre,0,d.Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmMapaContable m ON m.EmpresaId=@Empresa AND m.ConceptoId=d.ConceptoId WHERE e.LiquidacionId=@LiquidacionId AND d.Naturaleza IN(N'Deduccion',N'Aporte',N'Provision') AND d.Valor<>0
 UNION ALL
 SELECT @Id,@CuentaNeto,e.Identificacion,CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')),N'Neto por pagar',0,e.Neto FROM dbo.NmLiquidacionEmpleado e WHERE e.LiquidacionId=@LiquidacionId AND e.Neto<>0;
 DECLARE @Debito decimal(18,2),@Credito decimal(18,2);SELECT @Debito=ISNULL(SUM(Debito),0),@Credito=ISNULL(SUM(Credito),0) FROM dbo.NmAsientoLinea WHERE AsientoId=@Id;
 IF @Debito<>@Credito THROW 51024,N'El asiento no está balanceado. No se generó ningún resultado.',1;
 UPDATE dbo.NmAsientoInterno SET TotalDebito=@Debito,TotalCredito=@Credito WHERE Id=@Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmAsientoInterno',@Id,N'Preparar',(SELECT a.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmAsientoInterno a WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ReversarAsientoInterno @UsuarioId int,@LiquidacionId int,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51003,N'El reverso requiere una transacción de proceso.',1;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmAsientoInterno',Id,N'Reversar',(SELECT a.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo FROM dbo.NmAsientoInterno a WHERE LiquidacionId=@LiquidacionId AND Estado=N'Preparado';
 UPDATE dbo.NmAsientoInterno SET Estado=N'Reversado' WHERE LiquidacionId=@LiquidacionId AND Estado=N'Preparado';
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_Comprobante @UsuarioId int,@LiquidacionId int,@EmpleadoLiquidacionId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Consultar';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE Id=@LiquidacionId) THROW 51004,N'Liquidación no encontrada.',1;
 IF @EmpleadoLiquidacionId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado WHERE Id=@EmpleadoLiquidacionId AND LiquidacionId=@LiquidacionId) THROW 51004,N'El comprobante no pertenece a la liquidación.',1;
 SELECT l.Id,l.Secuencia,l.Estado,l.EsPrueba,l.Creada,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Empresa'),'$.Nombre') Empresa,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Empresa'),'$.Nit') Nit,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Periodo'),'$.Codigo') Periodo,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Periodo'),'$.Inicio') Inicio,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Periodo'),'$.Fin') Fin FROM dbo.NmLiquidacion l WHERE Id=@LiquidacionId;
 SELECT Id,Identificacion,Nombre,Contrato,DiasSalario,Salario,Devengos,Deducciones,Aportes,Provisiones,Neto FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@LiquidacionId AND(@EmpleadoLiquidacionId IS NULL OR Id=@EmpleadoLiquidacionId) ORDER BY Nombre,Contrato;
 SELECT d.LiquidacionEmpleadoId,d.Codigo,d.Nombre,d.Naturaleza,d.Cantidad,d.Base,d.Factor,d.Divisor,d.Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId=@LiquidacionId AND(@EmpleadoLiquidacionId IS NULL OR e.Id=@EmpleadoLiquidacionId) ORDER BY d.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_MoverSaldoInterno @UsuarioId int,@ContratoId int,@Tipo nvarchar(30),@Fecha date,@Valor decimal(18,4),@Referencia nvarchar(100),@Soporte nvarchar(1000),@Origen nvarchar(20),@Solicitud uniqueidentifier,@Id int OUTPUT,@ReversaDeId int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51003,N'El movimiento requiere una transacción de proceso.',1;
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' OR @Fecha IS NULL OR @Valor IS NULL OR @Valor=0 OR @Tipo IS NULL OR @Tipo NOT IN(N'VacacionesDias',N'Prima',N'Cesantias',N'InteresesCesantias') OR @Origen NOT IN(N'Manual',N'Vacaciones') OR ISNULL(LTRIM(RTRIM(@Referencia)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Completa tipo de saldo, fecha, valor, referencia y soporte válidos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId) THROW 51004,N'Contrato no encontrado.',1;
 SELECT @Id=Id FROM dbo.NmMovimientoSaldo WHERE Solicitud=@Solicitud AND ContratoId=@ContratoId AND Tipo=@Tipo AND Fecha=@Fecha AND Valor=@Valor AND Referencia=@Referencia AND Soporte=@Soporte AND Origen=@Origen AND ISNULL(ReversaDeId,0)=ISNULL(@ReversaDeId,0);
 IF @Id IS NOT NULL RETURN;
 IF EXISTS(SELECT 1 FROM dbo.NmMovimientoSaldo WHERE Solicitud=@Solicitud OR(ContratoId=@ContratoId AND Tipo=@Tipo AND Referencia=@Referencia)) THROW 51006,N'Movimiento repetido o clave de operación utilizada para otro contenido.',1;
 IF @ReversaDeId IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.NmMovimientoSaldo WHERE ReversaDeId=@ReversaDeId) THROW 51006,N'El movimiento ya fue revertido.',1;
 INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,ReversaDeId,UsuarioId,Solicitud) VALUES(@ContratoId,@Tipo,@Fecha,@Valor,LTRIM(RTRIM(@Referencia)),@Soporte,@Origen,@ReversaDeId,@UsuarioId,@Solicitud);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 IF EXISTS(SELECT 1 FROM(SELECT SUM(Valor) OVER(ORDER BY Fecha,Id ROWS UNBOUNDED PRECEDING) Saldo FROM dbo.NmMovimientoSaldo WHERE ContratoId=@ContratoId AND Tipo=@Tipo)s WHERE s.Saldo<0) THROW 51023,N'El movimiento dejaría un saldo negativo en su fecha o en una fecha posterior.',1;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmMovimientoSaldo',@Id,N'Movimiento',(SELECT m.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Soporte FROM dbo.NmMovimientoSaldo m WHERE Id=@Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RegistrarSaldo @UsuarioId int,@ContratoId int,@Tipo nvarchar(30),@Fecha date,@Valor decimal(18,4),@Referencia nvarchar(100),@Soporte nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.saldos',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int=NULL;EXEC dbo.usp_Nm_MoverSaldoInterno @UsuarioId,@ContratoId,@Tipo,@Fecha,@Valor,@Referencia,@Soporte,N'Manual',@Solicitud,@Id OUTPUT;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ReversarSaldo @UsuarioId int,@Id int,@Fecha date,@Motivo nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.saldos',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Contrato int,@Tipo nvarchar(30),@Valor decimal(18,4),@FechaOriginal date,@Referencia nvarchar(100)=CONCAT(N'REVERSO-',@Id),@Nuevo int=NULL;
 SELECT @Contrato=ContratoId,@Tipo=Tipo,@Valor=-Valor,@FechaOriginal=Fecha FROM dbo.NmMovimientoSaldo WHERE Id=@Id AND Origen=N'Manual' AND ReversaDeId IS NULL;
 IF @Contrato IS NULL OR @Fecha IS NULL OR @Fecha<@FechaOriginal THROW 51003,N'Selecciona un movimiento manual original y una fecha no anterior a su registro.',1;
 EXEC dbo.usp_Nm_MoverSaldoInterno @UsuarioId,@Contrato,@Tipo,@Fecha,@Valor,@Referencia,@Motivo,N'Manual',@Solicitud,@Nuevo OUTPUT,@Id;
 COMMIT;SELECT @Nuevo Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_SolicitarVacaciones @UsuarioId int,@ContratoId int,@Inicio date,@Fin date,@Dias decimal(8,4),@Soporte nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.vacaciones',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Clave de operación inválida.',1;
 DECLARE @Id int;
 SELECT @Id=Id FROM dbo.NmSolicitudVacacion WHERE Solicitud=@Solicitud AND ContratoId=@ContratoId AND Inicio=@Inicio AND Fin=@Fin AND Dias=@Dias AND Soporte=@Soporte;
 IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF EXISTS(SELECT 1 FROM dbo.NmSolicitudVacacion WHERE Solicitud=@Solicitud) THROW 51006,N'Clave utilizada en otra solicitud.',1;
 IF @Inicio IS NULL OR @Fin IS NULL OR @Fin<@Inicio OR ISNULL(@Dias,0)<=0 OR @Dias>DATEDIFF(day,@Inicio,@Fin)+1 OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Registra fechas, días hábiles revisados y soporte válidos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 WHERE c.Id=@ContratoId AND c.Activo=1 AND @Inicio>=c.Inicio AND (c.Fin IS NULL OR @Fin<=c.Fin)) THROW 51003,N'La solicitud debe pertenecer a un contrato activo y quedar dentro de su vigencia.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmSolicitudVacacion WHERE ContratoId=@ContratoId AND Estado IN(N'Pendiente',N'Aprobada') AND Inicio<=@Fin AND Fin>=@Inicio) THROW 51008,N'Las fechas se cruzan con otra solicitud vigente del contrato.',1;
 INSERT dbo.NmSolicitudVacacion(ContratoId,Inicio,Fin,Dias,Soporte,Estado,UsuarioId,Solicitud) VALUES(@ContratoId,@Inicio,@Fin,@Dias,@Soporte,N'Pendiente',@UsuarioId,@Solicitud);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmSolicitudVacacion',@Id,N'Solicitar',(SELECT v.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmSolicitudVacacion v WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AccionVacaciones @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.vacaciones',N'Aprobar';
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Clave de operación inválida.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Estado nvarchar(20),@Contrato int,@Dias decimal(8,4),@Inicio date,@Movimiento int,@Actual binary(8),@Referencia nvarchar(100)=CONCAT(N'VACACION-',@Id),@Antes nvarchar(max),@Nuevo int=NULL,@Fecha date,@Valor decimal(18,4);
 SELECT @Estado=Estado,@Contrato=ContratoId,@Dias=Dias,@Inicio=Inicio,@Movimiento=MovimientoId,@Actual=Version,@Antes=(SELECT v.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmSolicitudVacacion v WHERE Id=@Id;
 IF @Actual IS NULL OR @Version IS NULL OR @Version<>@Actual THROW 51005,N'La solicitud cambió o no existe.',1;
 IF ISNULL(LTRIM(RTRIM(@Motivo)),N'')=N'' THROW 51003,N'Registra el motivo de la actuación.',1;
 IF @Accion=N'Aprobar' AND @Estado=N'Pendiente'
 BEGIN
  SET @Valor=-@Dias;EXEC dbo.usp_Nm_MoverSaldoInterno @UsuarioId,@Contrato,N'VacacionesDias',@Inicio,@Valor,@Referencia,@Motivo,N'Vacaciones',@Solicitud,@Nuevo OUTPUT;
  UPDATE dbo.NmSolicitudVacacion SET Estado=N'Aprobada',MovimientoId=@Nuevo WHERE Id=@Id;
 END
 ELSE IF @Accion=N'Cancelar' AND @Estado IN(N'Pendiente',N'Aprobada')
 BEGIN
  IF @Estado=N'Aprobada'
  BEGIN
   SET @Fecha=CASE WHEN @Inicio>CONVERT(date,DATEADD(hour,-5,SYSUTCDATETIME())) THEN @Inicio ELSE CONVERT(date,DATEADD(hour,-5,SYSUTCDATETIME())) END;
   SET @Referencia=CONCAT(N'REVERSO-VACACION-',@Id);SET @Valor=@Dias;
   EXEC dbo.usp_Nm_MoverSaldoInterno @UsuarioId,@Contrato,N'VacacionesDias',@Fecha,@Valor,@Referencia,@Motivo,N'Vacaciones',@Solicitud,@Nuevo OUTPUT,@Movimiento;
  END;
  UPDATE dbo.NmSolicitudVacacion SET Estado=N'Cancelada' WHERE Id=@Id;
 END
 ELSE THROW 51007,N'Transición de vacaciones inválida.',1;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmSolicitudVacacion',@Id,@Accion,@Antes,(SELECT v.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo FROM dbo.NmSolicitudVacacion v WHERE Id=@Id;
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ProgramarCuota @UsuarioId int,@ObligacionId int,@PeriodoId int,@Version binary(8),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Editar';
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'La solicitud requiere una clave válida.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int,@Contrato int,@Concepto int,@Cuota decimal(18,2),@Capital decimal(18,2),@Saldo decimal(18,2),@Reservado decimal(18,2),@Valor decimal(18,2),@Fecha date,@VersionActual binary(8);
 SELECT @Id=Id FROM dbo.NmCuotaPeriodo WHERE Solicitud=@Solicitud AND ObligacionId=@ObligacionId AND PeriodoId=@PeriodoId;
 IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo WHERE Solicitud=@Solicitud OR (ObligacionId=@ObligacionId AND PeriodoId=@PeriodoId)) THROW 51006,N'La cuota ya fue programada para este periodo o la clave pertenece a otra solicitud.',1;
 SELECT @Contrato=o.ContratoId,@Concepto=o.ConceptoId,@Cuota=o.Cuota,@Capital=o.Capital,@VersionActual=o.Version FROM dbo.NmObligacion o WHERE o.Id=@ObligacionId AND o.Activa=1;
 IF @VersionActual IS NULL OR @Version IS NULL OR @Version<>@VersionActual THROW 51005,N'La obligación cambió, está inactiva o no existe.',1;
 SELECT @Fecha=CASE WHEN c.Inicio>p.Inicio THEN c.Inicio ELSE p.Inicio END FROM dbo.NmPeriodo p JOIN dbo.NmContrato c ON c.Id=@Contrato AND c.Activo=1 AND p.EmpresaId=c.EmpresaId AND p.Periodicidad=c.Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(c.GrupoId,0) JOIN dbo.NmObligacion o ON o.Id=@ObligacionId WHERE p.Id=@PeriodoId AND p.Estado=N'Abierto' AND o.Desde<=p.Fin AND (o.Hasta IS NULL OR o.Hasta>=p.Inicio) AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio);
 IF @Fecha IS NULL THROW 51009,N'Selecciona un periodo abierto coincidente con el contrato y la obligación.',1;
 SELECT @Fecha=CASE WHEN Desde>@Fecha THEN Desde ELSE @Fecha END FROM dbo.NmObligacion WHERE Id=@ObligacionId;
 SELECT @Saldo=@Capital-ISNULL(SUM(Valor),0) FROM dbo.NmAbonoObligacion WHERE ObligacionId=@ObligacionId;
 SELECT @Reservado=ISNULL(SUM(q.Valor-ISNULL(a.Abonado,0)),0) FROM dbo.NmCuotaPeriodo q OUTER APPLY(SELECT SUM(Valor) Abonado FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.ObligacionId=@ObligacionId AND q.Estado=N'Reservada';
 SET @Valor=CASE WHEN @Cuota<@Saldo-@Reservado THEN @Cuota ELSE @Saldo-@Reservado END;
 IF @Valor<=0 THROW 51023,N'No queda saldo disponible sin reservar para otra cuota.',1;
 DECLARE @Referencia nvarchar(100)=CONCAT(N'CUOTA-',@ObligacionId,N'-',@PeriodoId),@Datos nvarchar(max),@Novedad int;
 SELECT @Datos=(SELECT @PeriodoId PeriodoId,@Contrato ContratoId,@Concepto ConceptoId,@Fecha Fecha,CONVERT(decimal(18,4),1) Cantidad,@Valor Valor,@Referencia Referencia,N'Cuota programada. Requiere soporte y revisión de límites antes de pago.' Observaciones FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 SET @Novedad=0;EXEC dbo.usp_Nm_GuardarRegistro @UsuarioId,N'NmNovedad',@Datos,@Id=@Novedad OUTPUT,@SinResultado=1;
 INSERT dbo.NmCuotaPeriodo(ObligacionId,PeriodoId,NovedadId,Valor,Estado,Solicitud) VALUES(@ObligacionId,@PeriodoId,@Novedad,@Valor,N'Reservada',@Solicitud);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmCuotaPeriodo',@Id,N'Programar',(SELECT q.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmCuotaPeriodo q WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AbonarObligacion @UsuarioId int,@ObligacionId int,@CuotaId int=NULL,@Fecha date,@Valor decimal(18,2),@Referencia nvarchar(100),@Soporte nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Clave de operación inválida.',1;
 DECLARE @Id int,@Capital decimal(18,2),@Desde date,@Saldo decimal(18,2),@Reservado decimal(18,2);
 SELECT @Id=Id FROM dbo.NmAbonoObligacion WHERE Solicitud=@Solicitud AND ObligacionId=@ObligacionId AND ISNULL(CuotaId,0)=ISNULL(@CuotaId,0) AND Fecha=@Fecha AND Valor=@Valor AND Referencia=@Referencia AND Soporte=@Soporte;
 IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion WHERE Solicitud=@Solicitud OR(ObligacionId=@ObligacionId AND Referencia=@Referencia)) THROW 51006,N'Abono duplicado o clave de operación utilizada para otro contenido.',1;
 SELECT @Capital=Capital,@Desde=Desde FROM dbo.NmObligacion WHERE Id=@ObligacionId;
 IF @Capital IS NULL OR @Fecha IS NULL OR @Fecha<@Desde OR ISNULL(@Valor,0)<=0 OR ISNULL(LTRIM(RTRIM(@Referencia)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Registra obligación, fecha, valor, referencia y soporte válidos.',1;
 SELECT @Saldo=@Capital-ISNULL(SUM(Valor),0) FROM dbo.NmAbonoObligacion WHERE ObligacionId=@ObligacionId;
 IF @Valor>@Saldo THROW 51023,N'El abono supera el saldo de la obligación.',1;
 IF @CuotaId IS NOT NULL
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo q OUTER APPLY(SELECT SUM(Valor) Valor FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.Id=@CuotaId AND q.ObligacionId=@ObligacionId AND q.Estado=N'Reservada' AND @Valor<=q.Valor-ISNULL(a.Valor,0)) THROW 51023,N'La cuota no corresponde a la obligación, ya fue aplicada o el abono supera su saldo.',1;
 END
 ELSE
 BEGIN
  SELECT @Reservado=ISNULL(SUM(q.Valor-ISNULL(a.Abonado,0)),0) FROM dbo.NmCuotaPeriodo q OUTER APPLY(SELECT SUM(Valor) Abonado FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.ObligacionId=@ObligacionId AND q.Estado=N'Reservada';
  IF @Valor>@Saldo-@Reservado THROW 51023,N'El saldo está reservado. Relaciona el abono con la cuota correspondiente.',1;
 END;
 INSERT dbo.NmAbonoObligacion(ObligacionId,CuotaId,Fecha,Valor,Referencia,Soporte,UsuarioId,Solicitud) VALUES(@ObligacionId,@CuotaId,@Fecha,@Valor,@Referencia,@Soporte,@UsuarioId,@Solicitud);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 IF @CuotaId IS NOT NULL UPDATE q SET Estado=N'Aplicada' FROM dbo.NmCuotaPeriodo q WHERE q.Id=@CuotaId AND q.Valor=(SELECT SUM(Valor) FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id);
 UPDATE dbo.NmObligacion SET Activa=CASE WHEN @Saldo-@Valor=0 THEN 0 ELSE 1 END WHERE Id=@ObligacionId;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmAbonoObligacion',@Id,N'AbonoDocumental',(SELECT a.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Soporte FROM dbo.NmAbonoObligacion a WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CancelarCuota @UsuarioId int,@Id int,@Version binary(8),@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Novedad int,@Periodo int,@Antes nvarchar(max);
 SELECT @Novedad=NovedadId,@Periodo=PeriodoId,@Antes=(SELECT q.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmCuotaPeriodo q WHERE Id=@Id AND Version=@Version AND Estado=N'Reservada';
 IF @Novedad IS NULL OR ISNULL(LTRIM(RTRIM(@Motivo)),N'')=N'' THROW 51005,N'La cuota cambió o no puede cancelarse. Registra el motivo.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion WHERE CuotaId=@Id) OR NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id=@Periodo AND Estado=N'Abierto') OR EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE PeriodoId=@Periodo AND Estado NOT IN(N'Reversada',N'Sustituida')) THROW 51007,N'Cancela solo cuotas sin abonos y con captura abierta, después de revertir los resultados vigentes.',1;
 UPDATE dbo.NmCuotaPeriodo SET Estado=N'Cancelada',NovedadId=NULL WHERE Id=@Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmNovedad',@Novedad,N'CancelarCuota',(SELECT n.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo FROM dbo.NmNovedad n WHERE Id=@Novedad;
 DELETE dbo.NmNovedad WHERE Id=@Novedad;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmCuotaPeriodo',@Id,N'Cancelar',@Antes,@Motivo);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_RegistrarObligacion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ProgramarCuota TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AbonarObligacion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_CancelarCuota TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_RegistrarSaldo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ReversarSaldo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_SolicitarVacaciones TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AccionVacaciones TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarMapaContable TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GenerarAsiento TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_Comprobante TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarGestion TO NmEjecutorProcesos;
GO
