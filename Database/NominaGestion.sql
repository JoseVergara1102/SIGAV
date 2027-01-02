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
-- Cada concepto indica quién es el tercero de su cuenta por pagar; el gasto puede cambiar según el centro de costo.
IF COL_LENGTH(N'dbo.NmMapaContable',N'TerceroCredito') IS NULL
 ALTER TABLE dbo.NmMapaContable ADD TerceroCredito nvarchar(20) NOT NULL CONSTRAINT DF_NmMapaContable_Tercero DEFAULT N'Empleado',TerceroFijo nvarchar(30) NULL,CONSTRAINT CK_NmMapaContable_Tercero CHECK(TerceroCredito IN(N'Empleado',N'Eps',N'Pension',N'Arl',N'Caja',N'Cesantias',N'Empresa',N'Fijo') AND (TerceroCredito<>N'Fijo' OR TerceroFijo IS NOT NULL));
IF OBJECT_ID(N'dbo.NmMapaContableCentro',N'U') IS NULL
 CREATE TABLE dbo.NmMapaContableCentro(Id int IDENTITY PRIMARY KEY,MapaId int NOT NULL REFERENCES dbo.NmMapaContable(Id) ON DELETE CASCADE,CentroCostoId int NOT NULL REFERENCES dbo.NmCatalogo(Id),CuentaDebito nvarchar(30) NOT NULL,Version rowversion NOT NULL,CONSTRAINT UQ_NmMapaContableCentro UNIQUE(MapaId,CentroCostoId));
IF COL_LENGTH(N'dbo.NmAsientoLinea',N'Comprobante') IS NULL
 ALTER TABLE dbo.NmAsientoLinea ADD Comprobante nvarchar(20) NOT NULL CONSTRAINT DF_NmAsientoLinea_Comprobante DEFAULT N'Nomina',Base decimal(18,2) NULL,CONSTRAINT CK_NmAsientoLinea_Comprobante CHECK(Comprobante IN(N'Nomina',N'Provision',N'Aportes'));
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_NmMovimientoSaldo' AND parent_object_id=OBJECT_ID(N'dbo.NmMovimientoSaldo') AND definition NOT LIKE N'%Prestacion''%')
BEGIN
 ALTER TABLE dbo.NmMovimientoSaldo DROP CONSTRAINT CK_NmMovimientoSaldo;
 ALTER TABLE dbo.NmMovimientoSaldo WITH CHECK ADD CONSTRAINT CK_NmMovimientoSaldo CHECK(Valor<>0 AND Tipo IN(N'VacacionesDias',N'Prima',N'Cesantias',N'InteresesCesantias') AND Origen IN(N'Manual',N'Vacaciones',N'Nomina',N'Prestacion'));
END;
GO
-- Préstamos y libranzas: Talento Humano y Nómina comparten el mismo registro.
IF COL_LENGTH(N'dbo.NmObligacion',N'PrestamoId') IS NULL
 ALTER TABLE dbo.NmObligacion ADD PrestamoId int NULL,Frecuencia nvarchar(20) NOT NULL CONSTRAINT DF_NmObligacion_Frecuencia DEFAULT N'CadaNomina',CONSTRAINT CK_NmObligacion_Frecuencia CHECK(Frecuencia IN(N'CadaNomina',N'Mensual'));
IF COL_LENGTH(N'dbo.NmAbonoObligacion',N'AbonoThId') IS NULL ALTER TABLE dbo.NmAbonoObligacion ADD AbonoThId int NULL;
IF OBJECT_ID(N'dbo.ThPrestamo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.ThPrestamo',N'Frecuencia') IS NULL
 ALTER TABLE dbo.ThPrestamo ADD ConceptoId int NULL,Frecuencia nvarchar(20) NOT NULL CONSTRAINT DF_ThPrestamo_Frecuencia DEFAULT N'CadaNomina',CONSTRAINT CK_ThPrestamo_Frecuencia CHECK(Frecuencia IN(N'CadaNomina',N'Mensual'));
IF OBJECT_ID(N'dbo.ThAbonoPrestamo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.ThAbonoPrestamo',N'DeNomina') IS NULL
 ALTER TABLE dbo.ThAbonoPrestamo ADD DeNomina bit NOT NULL CONSTRAINT DF_ThAbonoPrestamo_DeNomina DEFAULT 0;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmObligacion') AND name=N'UX_NmObligacion_Prestamo') CREATE UNIQUE INDEX UX_NmObligacion_Prestamo ON dbo.NmObligacion(PrestamoId) WHERE PrestamoId IS NOT NULL;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_NitBase(@Nit nvarchar(50)) RETURNS nvarchar(30)
AS
BEGIN
 -- NIT sin puntos, espacios ni dígito de verificación.
 SET @Nit=REPLACE(REPLACE(LTRIM(RTRIM(@Nit)),N'.',N''),N' ',N'');
 RETURN NULLIF(LEFT(@Nit,CHARINDEX(N'-',@Nit+N'-')-1),N'');
END;
GO
-- Iguala préstamos, libranzas y abonos entre Talento Humano y Nómina para una persona o para quienes están en un periodo.
-- Se puede repetir sin duplicar. No exige permisos propios: lo llaman operaciones que ya los comprobaron.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_SincronizarPrestamos @UsuarioId int,@EmpleadoId int=NULL,@PeriodoId int=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;IF OBJECT_ID(N'dbo.ThPrestamo',N'U') IS NULL RETURN;
 CREATE TABLE #E(Id int PRIMARY KEY);
 INSERT #E SELECT DISTINCT c.EmpleadoId FROM dbo.NmContrato c WHERE c.EmpleadoId=@EmpleadoId OR (@PeriodoId IS NOT NULL AND c.EmpresaId=(SELECT EmpresaId FROM dbo.NmPeriodo WHERE Id=@PeriodoId));
 -- Sin préstamos en ninguno de los dos lados no hay nada que igualar.
 IF NOT EXISTS(SELECT 1 FROM #E e WHERE EXISTS(SELECT 1 FROM dbo.ThPrestamo p WHERE p.EmpleadoId=e.Id) OR EXISTS(SELECT 1 FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId WHERE c.EmpleadoId=e.Id)) RETURN;
 DECLARE @Texto nvarchar(2000),@N int=0;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 -- 1. Lo registrado en Nómina aparece en Talento Humano. Los embargos son solo de Nómina.
 SELECT @Texto=MIN(o.Referencia) FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId JOIN dbo.ThPrestamo p ON p.EmpleadoId=c.EmpleadoId AND p.Entidad=o.Tercero AND p.Referencia=LEFT(o.Referencia,80) AND p.Estado<>N'Anulada' WHERE o.PrestamoId IS NULL AND o.Tipo<>N'Embargo' AND o.Activa=1 AND (ROUND(p.MontoTotal,0)<>o.Capital OR ROUND(p.ValorCuota,0)<>o.Cuota OR p.Estado<>N'Aprobada');
 IF @Texto IS NOT NULL BEGIN SET @Texto=CONCAT(N'El préstamo ',@Texto,N' está en Nómina y en Talento Humano con datos distintos. Iguala los valores o anula uno de los dos.');THROW 51006,@Texto,1;END;
 UPDATE o SET PrestamoId=p.Id FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId JOIN dbo.ThPrestamo p ON p.EmpleadoId=c.EmpleadoId AND p.Entidad=o.Tercero AND p.Referencia=LEFT(o.Referencia,80) AND p.Estado=N'Aprobada' WHERE o.PrestamoId IS NULL AND o.Tipo<>N'Embargo' AND o.Activa=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmObligacion x WHERE x.PrestamoId=p.Id);
 DECLARE @Nuevos TABLE(ObligacionId int,PrestamoId int);
 MERGE dbo.ThPrestamo d USING(SELECT o.*,c.EmpleadoId,CASE WHEN EXISTS(SELECT 1 FROM dbo.ThPrestamo p WHERE p.EmpleadoId=c.EmpleadoId AND p.Entidad=o.Tercero AND p.Referencia=LEFT(o.Referencia,80)) THEN CONCAT(LEFT(o.Referencia,65),N' NM-',o.Id) ELSE LEFT(o.Referencia,80) END Ref FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId WHERE o.PrestamoId IS NULL AND o.Tipo<>N'Embargo' AND o.Activa=1)s ON 1=0
 WHEN NOT MATCHED THEN INSERT(EmpleadoId,Tipo,Entidad,Referencia,MontoTotal,Cuotas,ValorCuota,InicioDescuento,Observaciones,Estado,RegistradoPorId,Fecha,ConceptoId,Frecuencia) VALUES(s.EmpleadoId,s.Tipo,s.Tercero,s.Ref,s.Capital,CASE WHEN CEILING(s.Capital/s.Cuota)>600 THEN 600 ELSE CEILING(s.Capital/s.Cuota) END,s.Cuota,s.Desde,s.Soporte,N'Aprobada',@UsuarioId,SYSDATETIMEOFFSET(),s.ConceptoId,s.Frecuencia)
 OUTPUT s.Id,inserted.Id INTO @Nuevos;SET @N+=@@ROWCOUNT;
 UPDATE o SET PrestamoId=n.PrestamoId FROM dbo.NmObligacion o JOIN @Nuevos n ON n.ObligacionId=o.Id;
 -- 2. Lo aprobado en Talento Humano queda como descuento del contrato vigente.
 SELECT p.Id,p.EmpleadoId,p.Tipo,p.Entidad,p.Referencia,ROUND(p.MontoTotal,0) Capital,CASE WHEN ROUND(p.ValorCuota,0)<1 THEN 1 ELSE ROUND(p.ValorCuota,0) END Cuota,p.InicioDescuento,p.Frecuencia,p.ConceptoId Elegido,p.Estado,k.ContratoId,CASE WHEN k.Inicio>p.InicioDescuento THEN k.Inicio ELSE p.InicioDescuento END Desde,
  COALESCE(p.ConceptoId,(SELECT TOP(1) q.Id FROM dbo.NmConcepto q WHERE p.Tipo=N'Libranza' AND q.Activo=1 AND q.Naturaleza=N'Deduccion' AND q.Nombre LIKE N'%libranza%' AND LEN(p.Entidad)>3 AND CHARINDEX(p.Entidad,q.Nombre)>0 ORDER BY q.Id),(SELECT Id FROM dbo.NmConcepto WHERE Codigo=N'DX63' AND Activo=1 AND Naturaleza=N'Deduccion')) ConceptoId
 INTO #T FROM dbo.ThPrestamo p JOIN #E e ON e.Id=p.EmpleadoId OUTER APPLY(SELECT TOP(1) c.Id ContratoId,c.Inicio FROM dbo.NmContrato c WHERE c.EmpleadoId=p.EmpleadoId AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND (c.Fin IS NULL OR c.Fin>=p.InicioDescuento) ORDER BY c.Activo DESC,c.Inicio DESC,c.Id DESC)k;
 IF EXISTS(SELECT 1 FROM #T t WHERE t.Estado=N'Aprobada' AND t.ContratoId IS NOT NULL AND t.ConceptoId IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmObligacion o WHERE o.PrestamoId=t.Id)) THROW 51003,N'Selecciona en el préstamo el concepto de nómina con el que se descuenta.',1;
 INSERT dbo.NmObligacion(ContratoId,ConceptoId,Tipo,Tercero,Referencia,Capital,Cuota,Desde,Soporte,Activa,PrestamoId,Frecuencia)
 SELECT t.ContratoId,t.ConceptoId,t.Tipo,t.Entidad,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmObligacion o WHERE o.ContratoId=t.ContratoId AND o.Referencia=t.Referencia) OR EXISTS(SELECT 1 FROM #T z WHERE z.Id<t.Id AND z.ContratoId=t.ContratoId AND z.Referencia=t.Referencia) THEN CONCAT(t.Referencia,N' TH-',t.Id) ELSE t.Referencia END,t.Capital,CASE WHEN t.Cuota>t.Capital THEN t.Capital ELSE t.Cuota END,t.Desde,N'Aprobado en Talento Humano.',1,t.Id,t.Frecuencia
 FROM #T t WHERE t.Estado=N'Aprobada' AND t.ContratoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmObligacion o WHERE o.PrestamoId=t.Id);SET @N+=@@ROWCOUNT;
 -- 3. Correcciones y anulaciones. Una cuota reservada en una captura abierta se retira para programarla con el valor nuevo.
 SELECT o.Id,t.Id PrestamoId,CASE WHEN t.Id IS NULL OR t.Estado<>N'Aprobada' THEN 1 ELSE 0 END Anular INTO #X FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId LEFT JOIN #T t ON t.Id=o.PrestamoId
 WHERE o.PrestamoId IS NOT NULL AND ((o.Activa=1 AND (t.Id IS NULL OR t.Estado<>N'Aprobada')) OR (t.Estado=N'Aprobada' AND (o.Capital<>t.Capital OR (o.Cuota<>t.Cuota AND t.Cuota<=t.Capital) OR o.Frecuencia<>t.Frecuencia OR o.ConceptoId<>ISNULL(t.Elegido,o.ConceptoId) OR o.Tipo<>t.Tipo OR o.Tercero<>t.Entidad OR (o.ContratoId=t.ContratoId AND o.Desde<>t.Desde))));
 CREATE TABLE #Q(Id int PRIMARY KEY,NovedadId int);
 INSERT #Q SELECT q.Id,q.NovedadId FROM dbo.NmCuotaPeriodo q JOIN #X x ON x.Id=q.ObligacionId JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId WHERE q.Estado=N'Reservada' AND p.Estado=N'Abierto' AND NOT EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion a WHERE a.CuotaId=q.Id) AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacion l WHERE l.PeriodoId=p.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'));
 SELECT @Texto=MIN(p.Codigo) FROM dbo.NmCuotaPeriodo q JOIN #X x ON x.Id=q.ObligacionId JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId WHERE q.Estado=N'Reservada' AND NOT EXISTS(SELECT 1 FROM #Q z WHERE z.Id=q.Id);
 IF @Texto IS NOT NULL BEGIN SET @Texto=CONCAT(N'La cuota ya está en la nómina ',@Texto,N'. Reabre ese periodo en Liquidación de nómina antes de cambiar o anular el préstamo.');THROW 51007,@Texto,1;END;
 DELETE q FROM dbo.NmCuotaPeriodo q JOIN #Q z ON z.Id=q.Id;DELETE n FROM dbo.NmNovedad n JOIN #Q z ON z.NovedadId=n.Id;DELETE #Q;
 UPDATE o SET Capital=t.Capital,Cuota=CASE WHEN t.Cuota>t.Capital THEN t.Capital ELSE t.Cuota END,Frecuencia=t.Frecuencia,ConceptoId=ISNULL(t.Elegido,o.ConceptoId),Tipo=t.Tipo,Tercero=t.Entidad,Desde=CASE WHEN o.ContratoId=t.ContratoId THEN t.Desde ELSE o.Desde END,Hasta=CASE WHEN o.Hasta<t.Desde THEN NULL ELSE o.Hasta END FROM dbo.NmObligacion o JOIN #X x ON x.Id=o.Id AND x.Anular=0 JOIN #T t ON t.Id=x.PrestamoId;
 SET @N+=(SELECT COUNT(*) FROM #X);
 -- El préstamo sigue a la persona si su contrato terminó y tiene uno nuevo.
 UPDATE o SET ContratoId=t.ContratoId,Desde=t.Desde,Hasta=NULL FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId AND c.Activo=0 JOIN #T t ON t.Id=o.PrestamoId AND t.Estado=N'Aprobada' AND t.ContratoId<>o.ContratoId WHERE o.Activa=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo q WHERE q.ObligacionId=o.Id AND q.Estado=N'Reservada') AND NOT EXISTS(SELECT 1 FROM dbo.NmObligacion z WHERE z.ContratoId=t.ContratoId AND z.Referencia=o.Referencia);
 -- 4. Abonos hechos en Talento Humano: nuevos, corregidos o anulados.
 DELETE a FROM dbo.NmAbonoObligacion a JOIN dbo.NmObligacion o ON o.Id=a.ObligacionId JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId WHERE a.Referencia LIKE N'TH-%' AND a.AbonoThId IS NOT NULL AND a.CuotaId IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.ThAbonoPrestamo t WHERE t.Id=a.AbonoThId AND t.Anulado=0);SET @N+=@@ROWCOUNT;
 UPDATE a SET Valor=ROUND(t.Valor,0),Fecha=t.FechaPago FROM dbo.NmAbonoObligacion a JOIN dbo.ThAbonoPrestamo t ON t.Id=a.AbonoThId AND t.DeNomina=0 JOIN #T p ON p.Id=t.PrestamoId WHERE a.Referencia LIKE N'TH-%' AND ROUND(t.Valor,0)>0 AND (a.Valor<>ROUND(t.Valor,0) OR a.Fecha<>t.FechaPago);SET @N+=@@ROWCOUNT;
 INSERT dbo.NmAbonoObligacion(ObligacionId,Fecha,Valor,Referencia,Soporte,UsuarioId,Solicitud,AbonoThId) SELECT o.Id,t.FechaPago,ROUND(t.Valor,0),CONCAT(N'TH-',t.Id),CONCAT(N'Abono en Talento Humano: ',t.Referencia),t.RegistradoPorId,NEWID(),t.Id FROM dbo.ThAbonoPrestamo t JOIN #T p ON p.Id=t.PrestamoId JOIN dbo.NmObligacion o ON o.PrestamoId=p.Id WHERE t.Anulado=0 AND t.DeNomina=0 AND ROUND(t.Valor,0)>0 AND NOT EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion a WHERE a.AbonoThId=t.Id);SET @N+=@@ROWCOUNT;
 -- Un abono que toma saldo reservado retira la cuota de la captura abierta; se vuelve a programar por lo que quede.
 SELECT o.Id INTO #S FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId WHERE o.PrestamoId IS NOT NULL AND o.Capital<ISNULL((SELECT SUM(Valor) FROM dbo.NmAbonoObligacion WHERE ObligacionId=o.Id),0)+ISNULL((SELECT SUM(q.Valor-ISNULL(a.V,0)) FROM dbo.NmCuotaPeriodo q OUTER APPLY(SELECT SUM(Valor) V FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.ObligacionId=o.Id AND q.Estado=N'Reservada'),0);
 INSERT #Q SELECT q.Id,q.NovedadId FROM dbo.NmCuotaPeriodo q JOIN #S x ON x.Id=q.ObligacionId JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId WHERE q.Estado=N'Reservada' AND p.Estado=N'Abierto' AND NOT EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion a WHERE a.CuotaId=q.Id) AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacion l WHERE l.PeriodoId=p.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'));
 IF EXISTS(SELECT 1 FROM #S s WHERE NOT EXISTS(SELECT 1 FROM #Q z JOIN dbo.NmCuotaPeriodo q ON q.Id=z.Id WHERE q.ObligacionId=s.Id)) THROW 51007,N'Ese saldo ya se está descontando en una nómina calculada. Reabre el periodo o registra un abono menor.',1;
 DELETE q FROM dbo.NmCuotaPeriodo q JOIN #Q z ON z.Id=q.Id;DELETE n FROM dbo.NmNovedad n JOIN #Q z ON z.NovedadId=n.Id;
 -- 5. Descuentos de la nómina: se anulan en Talento Humano si la liquidación se reversó y se agregan los nuevos.
 UPDATE t SET Anulado=1,Observacion=LEFT(CONCAT(ISNULL(t.Observacion,N''),N' La liquidación se reversó.'),500) FROM dbo.ThAbonoPrestamo t JOIN #T p ON p.Id=t.PrestamoId WHERE t.DeNomina=1 AND t.Anulado=0 AND NOT EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion a WHERE a.AbonoThId=t.Id);SET @N+=@@ROWCOUNT;
 DECLARE @Ab TABLE(NmId int,ThId int);
 MERGE dbo.ThAbonoPrestamo d USING(SELECT a.*,o.PrestamoId,CASE WHEN EXISTS(SELECT 1 FROM dbo.ThAbonoPrestamo t WHERE t.PrestamoId=o.PrestamoId AND t.Anulado=0 AND t.Referencia=LEFT(a.Referencia,80)) THEN CONCAT(LEFT(a.Referencia,65),N' NM-',a.Id) ELSE LEFT(a.Referencia,80) END Ref,CASE WHEN p.Codigo IS NULL THEN LEFT(a.Soporte,500) ELSE CONCAT(N'Descontado en la nómina ',p.Codigo,N'.') END Obs FROM dbo.NmAbonoObligacion a JOIN dbo.NmObligacion o ON o.Id=a.ObligacionId JOIN #T z ON z.Id=o.PrestamoId LEFT JOIN dbo.NmCuotaPeriodo q ON q.Id=a.CuotaId LEFT JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId WHERE NOT(a.Referencia LIKE N'TH-%' AND a.AbonoThId IS NOT NULL) AND NOT EXISTS(SELECT 1 FROM dbo.ThAbonoPrestamo t WHERE t.Id=a.AbonoThId AND t.Anulado=0)
  UNION ALL SELECT a.*,n.PrestamoId,LEFT(a.Referencia,80),LEFT(a.Soporte,500) FROM dbo.NmAbonoObligacion a JOIN @Nuevos n ON n.ObligacionId=a.ObligacionId)s ON 1=0
 WHEN NOT MATCHED THEN INSERT(PrestamoId,FechaPago,Valor,Referencia,Observacion,RegistradoPorId,Anulado,DeNomina) VALUES(s.PrestamoId,s.Fecha,s.Valor,s.Ref,s.Obs,s.UsuarioId,0,1) OUTPUT s.Id,inserted.Id INTO @Ab;SET @N+=@@ROWCOUNT;
 UPDATE a SET AbonoThId=n.ThId FROM dbo.NmAbonoObligacion a JOIN @Ab n ON n.NmId=a.Id;
 -- 6. Queda activo mientras esté aprobado y tenga saldo.
 UPDATE o SET Activa=v.Activa FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN #E e ON e.Id=c.EmpleadoId CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.ThPrestamo p WHERE p.Id=o.PrestamoId AND p.Estado=N'Aprobada') AND o.Capital>ISNULL((SELECT SUM(Valor) FROM dbo.NmAbonoObligacion WHERE ObligacionId=o.Id),0) THEN 1 ELSE 0 END Activa)v WHERE o.PrestamoId IS NOT NULL AND o.Activa<>v.Activa;
 IF @N>0 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'ThPrestamo',ISNULL(@EmpleadoId,@PeriodoId),N'Sincronizar',CONCAT(@N,CASE WHEN @EmpleadoId IS NULL THEN N' cambios de préstamos en el periodo.' ELSE N' cambios de préstamos del colaborador.' END));
 COMMIT;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Programa la cuota de cada préstamo, libranza o embargo que corresponde a un periodo abierto. Las canceladas a mano se respetan.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CuotasPeriodoInterno @UsuarioId int,@PeriodoId int,@Solo int=NULL,@N int=NULL OUTPUT
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 SELECT o.Id,o.ContratoId,o.ConceptoId,CASE WHEN o.Cuota<s.Libre THEN o.Cuota ELSE s.Libre END Valor,(SELECT MAX(f) FROM(VALUES(p.Inicio),(c.Inicio),(o.Desde))x(f)) Fecha,CONCAT(N'CUOTA-',o.Id,N'-',p.Id) Referencia INTO #C
 FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId AND (c.Activo=1 OR c.RetiroId IS NOT NULL) JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND (e.Activo=1 OR c.RetiroId IS NOT NULL) JOIN dbo.NmPeriodo p ON p.Id=@PeriodoId AND p.Estado=N'Abierto' AND p.EmpresaId=c.EmpresaId AND p.Periodicidad=c.Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(c.GrupoId,0)
 CROSS APPLY(SELECT o.Capital-ISNULL((SELECT SUM(Valor) FROM dbo.NmAbonoObligacion WHERE ObligacionId=o.Id),0)-ISNULL((SELECT SUM(q.Valor-ISNULL(a.V,0)) FROM dbo.NmCuotaPeriodo q OUTER APPLY(SELECT SUM(Valor) V FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.ObligacionId=o.Id AND q.Estado=N'Reservada'),0) Libre)s
 WHERE o.Activa=1 AND s.Libre>0 AND (@Solo IS NULL OR c.EmpleadoId=@Solo) AND o.Desde<=p.Fin AND (o.Hasta IS NULL OR o.Hasta>=p.Inicio) AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio) AND (o.Frecuencia=N'CadaNomina' OR p.Fin=EOMONTH(p.Fin)) AND NOT EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo q WHERE q.ObligacionId=o.Id AND q.PeriodoId=p.Id);
 INSERT dbo.NmNovedad(PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,Referencia,Observaciones) SELECT @PeriodoId,ContratoId,ConceptoId,Fecha,1,Valor,Referencia,N'Cuota programada. Requiere soporte y revisión de límites antes de pago.' FROM #C;
 INSERT dbo.NmCuotaPeriodo(ObligacionId,PeriodoId,NovedadId,Valor,Estado,Solicitud) SELECT c.Id,@PeriodoId,n.Id,c.Valor,N'Reservada',NEWID() FROM #C c JOIN dbo.NmNovedad n ON n.PeriodoId=@PeriodoId AND n.ContratoId=c.ContratoId AND n.Referencia=c.Referencia;SET @N=@@ROWCOUNT;
 IF @N>0 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,N'ProgramarCuotas',(SELECT Id ObligacionId,Valor FROM #C FOR JSON PATH);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RegistrarObligacion @UsuarioId int,@ContratoId int,@ConceptoId int,@Tipo nvarchar(20),@Tercero nvarchar(150),@Referencia nvarchar(100),@Capital decimal(18,2),@Cuota decimal(18,2),@Desde date,@Hasta date=NULL,@Soporte nvarchar(1000),@Frecuencia nvarchar(20)=N'CadaNomina'
AS
BEGIN
 SET NOCOUNT ON;SET @Capital=ROUND(@Capital,0);SET @Cuota=ROUND(@Cuota,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 JOIN dbo.vw_Nm_Empresa em ON em.Id=c.EmpresaId AND em.Activa=1 WHERE c.Id=@ContratoId AND c.Activo=1 AND @Desde>=c.Inicio AND (c.Fin IS NULL OR @Desde<=c.Fin)) THROW 51003,N'Selecciona un contrato activo y una fecha dentro de su vigencia.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Activo=1 AND Naturaleza=N'Deduccion') THROW 51003,N'La obligación requiere un concepto activo de deducción.',1;
 IF @Tipo IS NULL OR @Tipo NOT IN(N'Prestamo',N'Libranza',N'Embargo') OR ISNULL(@Capital,0)<=0 OR ISNULL(@Cuota,0)<=0 OR @Cuota>@Capital OR @Desde IS NULL OR (@Hasta IS NOT NULL AND @Hasta<@Desde) OR ISNULL(LTRIM(RTRIM(@Tercero)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Referencia)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Completa tipo, tercero, capital, cuota, vigencia y soporte válidos.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmObligacion WHERE ContratoId=@ContratoId AND Referencia=LTRIM(RTRIM(@Referencia))) THROW 51006,N'La obligación ya está registrada para este contrato.',1;
 INSERT dbo.NmObligacion(ContratoId,ConceptoId,Tipo,Tercero,Referencia,Capital,Cuota,Desde,Hasta,Soporte,Activa,Frecuencia) VALUES(@ContratoId,@ConceptoId,@Tipo,LTRIM(RTRIM(@Tercero)),LTRIM(RTRIM(@Referencia)),@Capital,@Cuota,@Desde,@Hasta,@Soporte,1,ISNULL(@Frecuencia,N'CadaNomina'));
 DECLARE @Id int=CONVERT(int,SCOPE_IDENTITY());INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmObligacion',@Id,N'Crear',(SELECT o.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmObligacion o WHERE Id=@Id;
 DECLARE @Persona int=(SELECT EmpleadoId FROM dbo.NmContrato WHERE Id=@ContratoId);EXEC dbo.usp_Nm_SincronizarPrestamos @UsuarioId,@Persona;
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
 IF @Vista=N'Comprobantes' SELECT TOP(500) l.Id,l.Secuencia,l.Estado,l.EsPrueba,l.Creada,l.Neto,l.Devengos,l.Deducciones,p.Codigo Periodo,p.Inicio Desde,p.Fin Hasta,p.Pago,e.Nombre Empresa,(SELECT COUNT(*) FROM dbo.NmLiquidacionEmpleado x WHERE x.LiquidacionId=l.Id) Personas FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId ORDER BY l.Id DESC;
 IF @Vista=N'DetalleAsiento'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmAsientoInterno WHERE Id=@Id) THROW 51004,N'Asiento no encontrado.',1;
  SELECT a.*,p.Codigo Periodo,e.Nombre Empresa FROM dbo.NmAsientoInterno a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE a.Id=@Id;
  SELECT d.Comprobante,d.Cuenta,d.Identificacion,k.Codigo+N' · '+k.Nombre Centro,d.Descripcion,d.Debito,d.Credito FROM dbo.NmAsientoLinea d LEFT JOIN dbo.NmCatalogo k ON k.Id=d.CentroCostoId WHERE d.AsientoId=@Id ORDER BY d.Id;RETURN;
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
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarMapaContable @UsuarioId int,@EmpresaId int,@ConceptoId int=NULL,@CuentaDebito nvarchar(30)=NULL,@CuentaCredito nvarchar(30)=NULL,@Soporte nvarchar(1000),@Id int=0,@Version binary(8)=NULL,@TerceroCredito nvarchar(20)=N'Empleado',@TerceroFijo nvarchar(30)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad',@Accion;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 SET @CuentaDebito=NULLIF(LTRIM(RTRIM(@CuentaDebito)),N'');SET @CuentaCredito=NULLIF(LTRIM(RTRIM(@CuentaCredito)),N'');
 DECLARE @Naturaleza nvarchar(20),@Antes nvarchar(max),@Despues nvarchar(max);
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Selecciona una empresa activa y registra el soporte del mapa.',1;
 IF @ConceptoId IS NULL AND @CuentaCredito IS NULL THROW 51003,N'La cuenta del neto por pagar requiere un crédito.',1;
 SET @TerceroCredito=ISNULL(NULLIF(@TerceroCredito,N''),N'Empleado');SET @TerceroFijo=CASE WHEN @TerceroCredito=N'Fijo' THEN dbo.fn_Nm_NitBase(@TerceroFijo) END;
 IF @TerceroCredito NOT IN(N'Empleado',N'Eps',N'Pension',N'Arl',N'Caja',N'Cesantias',N'Empresa',N'Fijo') OR (@TerceroCredito=N'Fijo' AND @TerceroFijo IS NULL) THROW 51003,N'Selecciona el tercero de la cuenta por pagar; si es fijo, indica su NIT.',1;
 IF @ConceptoId IS NOT NULL
 BEGIN
  SELECT @Naturaleza=Naturaleza FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Activo=1;
  IF @Naturaleza IS NULL OR (@Naturaleza IN(N'Devengo',N'Aporte',N'Provision') AND @CuentaDebito IS NULL) OR(@Naturaleza IN(N'Deduccion',N'Aporte',N'Provision') AND @CuentaCredito IS NULL) THROW 51003,N'Completa las cuentas requeridas por la naturaleza del concepto.',1;
 END;
 IF @Id=0
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.NmMapaContable WHERE EmpresaId=@EmpresaId AND Clave=ISNULL(@ConceptoId,0)) THROW 51006,N'El mapa ya existe. Edita usando la versión actual.',1;
  INSERT dbo.NmMapaContable(EmpresaId,ConceptoId,Clave,CuentaDebito,CuentaCredito,Soporte,TerceroCredito,TerceroFijo) VALUES(@EmpresaId,@ConceptoId,ISNULL(@ConceptoId,0),@CuentaDebito,@CuentaCredito,@Soporte,@TerceroCredito,@TerceroFijo);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 END
 ELSE
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmMapaContable WHERE Id=@Id AND Version=@Version AND EmpresaId=@EmpresaId AND Clave=ISNULL(@ConceptoId,0)) THROW 51005,N'El mapa cambió o no coincide con el concepto y la empresa.',1;
  SELECT @Antes=(SELECT * FROM dbo.NmMapaContable WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.NmMapaContable SET CuentaDebito=@CuentaDebito,CuentaCredito=@CuentaCredito,Soporte=@Soporte,TerceroCredito=@TerceroCredito,TerceroFijo=@TerceroFijo WHERE Id=@Id;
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
 SELECT d.Id Orden,d.ConceptoId,d.Codigo,d.Nombre,d.Naturaleza,d.Valor,e.Id EmpleadoLiquidacionId,e.Identificacion,CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')) CentroCostoId,CASE WHEN d.Naturaleza<>N'Deduccion' THEN COALESCE(x.CuentaDebito,m.CuentaDebito) END Debito,CASE WHEN d.Naturaleza<>N'Devengo' THEN m.CuentaCredito END Credito,ISNULL(m.TerceroCredito,N'Empleado') TipoTercero,
 CASE ISNULL(m.TerceroCredito,N'Empleado') WHEN N'Empleado' THEN e.Identificacion WHEN N'Fijo' THEN m.TerceroFijo WHEN N'Empresa' THEN dbo.fn_Nm_NitBase(em.Nit) ELSE dbo.fn_Nm_NitBase(k.Nit) END Tercero,k.Nombre Entidad
 INTO #Lineas FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.vw_Nm_Empresa em ON em.Id=@Empresa LEFT JOIN dbo.NmMapaContable m ON m.EmpresaId=@Empresa AND m.ConceptoId=d.ConceptoId
 LEFT JOIN dbo.NmMapaContableCentro x ON x.MapaId=m.Id AND x.CentroCostoId=CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId'))
 LEFT JOIN dbo.NmCatalogo k ON k.Id=CONVERT(int,CASE m.TerceroCredito WHEN N'Eps' THEN JSON_VALUE(e.DatosContrato,'$.EpsId') WHEN N'Pension' THEN JSON_VALUE(e.DatosContrato,'$.PensionId') WHEN N'Arl' THEN JSON_VALUE(e.DatosContrato,'$.ArlId') WHEN N'Caja' THEN JSON_VALUE(e.DatosContrato,'$.CajaId') WHEN N'Cesantias' THEN JSON_VALUE(e.DatosContrato,'$.CesantiasId') END)
 WHERE e.LiquidacionId=@LiquidacionId AND d.Valor<>0;
 DECLARE @Falta nvarchar(1500)=(SELECT STRING_AGG(CONVERT(nvarchar(max),Nombre),N', ') FROM(SELECT DISTINCT Codigo+N' '+Nombre Nombre FROM #Lineas WHERE(Naturaleza IN(N'Devengo',N'Aporte',N'Provision') AND Debito IS NULL) OR(Naturaleza IN(N'Deduccion',N'Aporte',N'Provision') AND Credito IS NULL))f);
 IF @Falta IS NOT NULL BEGIN SET @Falta=LEFT(N'Faltan cuentas para conceptos con valor en la liquidación: '+@Falta,1400)+N'.';THROW 51003,@Falta,1;END;
 SELECT @Falta=STRING_AGG(CONVERT(nvarchar(max),Nombre),N', ') FROM(SELECT DISTINCT ISNULL(Entidad,N'afiliación sin registrar ('+TipoTercero+N')') Nombre FROM #Lineas WHERE Naturaleza<>N'Devengo' AND Tercero IS NULL)f;
 IF @Falta IS NOT NULL BEGIN SET @Falta=LEFT(N'Registra el NIT de estas entidades en Catálogos antes de preparar el asiento: '+@Falta,1400)+N'.';THROW 51003,@Falta,1;END;
 INSERT dbo.NmAsientoInterno(LiquidacionId,Creado,UsuarioId,Estado,TotalDebito,TotalCredito,EsPrueba) VALUES(@LiquidacionId,SYSDATETIMEOFFSET(),@UsuarioId,N'Preparado',0,0,@EsPrueba);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 -- Tres comprobantes balanceados: nómina, prestaciones y seguridad social. Un ajuste negativo se registra en el lado contrario.
 ;WITH X AS(
  SELECT Orden,1 Lado,CASE Naturaleza WHEN N'Provision' THEN N'Provision' WHEN N'Aporte' THEN N'Aportes' ELSE N'Nomina' END Comprobante,Debito Cuenta,Identificacion,CentroCostoId,Nombre,Valor,CONVERT(decimal(18,2),NULL) Base FROM #Lineas WHERE Naturaleza<>N'Deduccion'
  UNION ALL SELECT l.Orden,2,CASE l.Naturaleza WHEN N'Provision' THEN N'Provision' WHEN N'Aporte' THEN N'Aportes' ELSE N'Nomina' END,l.Credito,l.Tercero,l.CentroCostoId,l.Nombre,-l.Valor,CASE WHEN l.Codigo=N'DX01' THEN COALESCE((SELECT m.Ingresos-m.NoRenta FROM dbo.NmRetencionMes m JOIN dbo.NmLiquidacion q ON q.PeriodoId=m.PeriodoId JOIN dbo.NmLiquidacionEmpleado k ON k.LiquidacionId=q.Id AND k.EmpleadoId=m.EmpleadoId WHERE k.Id=l.EmpleadoLiquidacionId),b.Base) END FROM #Lineas l OUTER APPLY(SELECT SUM(CASE WHEN o.Naturaleza=N'Devengo' THEN o.Valor WHEN o.Codigo IN(N'DX02',N'DX03',N'DX05') THEN -o.Valor ELSE 0 END) Base FROM #Lineas o WHERE o.EmpleadoLiquidacionId=l.EmpleadoLiquidacionId)b WHERE l.Naturaleza<>N'Devengo'
  UNION ALL SELECT 2147483647,2,N'Nomina',@CuentaNeto,e.Identificacion,CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')),N'Neto por pagar',-e.Neto,NULL FROM dbo.NmLiquidacionEmpleado e WHERE e.LiquidacionId=@LiquidacionId AND e.Neto<>0)
 INSERT dbo.NmAsientoLinea(AsientoId,Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito,Comprobante,Base)
 SELECT @Id,Cuenta,Identificacion,CentroCostoId,Nombre,CASE WHEN Valor>0 THEN Valor ELSE 0 END,CASE WHEN Valor<0 THEN -Valor ELSE 0 END,Comprobante,Base FROM X ORDER BY CASE Comprobante WHEN N'Nomina' THEN 1 WHEN N'Provision' THEN 2 ELSE 3 END,Orden,Lado;
 IF EXISTS(SELECT 1 FROM dbo.NmAsientoLinea WHERE AsientoId=@Id GROUP BY Comprobante HAVING SUM(Debito)<>SUM(Credito)) THROW 51024,N'Uno de los comprobantes del asiento no está balanceado. No se generó ningún resultado.',1;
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
CREATE OR ALTER PROCEDURE dbo.usp_Nm_Comprobante @UsuarioId int,@LiquidacionId int,@EmpleadoLiquidacionId int=NULL,@DelMes bit=0
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Consultar';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE Id=@LiquidacionId) THROW 51004,N'Liquidación no encontrada.',1;
 IF @EmpleadoLiquidacionId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado WHERE Id=@EmpleadoLiquidacionId AND LiquidacionId=@LiquidacionId) THROW 51004,N'El comprobante no pertenece a la liquidación.',1;
 -- Del mes: los resultados vigentes de todos los periodos del mismo mes, para unir las quincenas en una sola hoja.
 DECLARE @L TABLE(Id int PRIMARY KEY);INSERT @L VALUES(@LiquidacionId);DECLARE @EmpleadoId int=(SELECT EmpleadoId FROM dbo.NmLiquidacionEmpleado WHERE Id=@EmpleadoLiquidacionId);
 IF @DelMes=1
 BEGIN
  DELETE @L;INSERT @L SELECT l.Id FROM dbo.NmLiquidacion b JOIN dbo.NmPeriodo q ON q.Id=b.PeriodoId JOIN dbo.NmPeriodo p ON p.EmpresaId=q.EmpresaId AND EOMONTH(p.Fin)=EOMONTH(q.Fin) JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida') AND l.EsPrueba=b.EsPrueba WHERE b.Id=@LiquidacionId;
  IF NOT EXISTS(SELECT 1 FROM @L) THROW 51004,N'El mes no tiene resultados vigentes.',1;
 END;
 SELECT l.Id,l.Secuencia,l.Estado,l.EsPrueba,l.Creada,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Empresa'),'$.Nombre') Empresa,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Empresa'),'$.Nit') Nit,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Periodo'),'$.Codigo') Periodo,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Periodo'),'$.Inicio') Inicio,JSON_VALUE(JSON_VALUE(l.Entrada,'$.Periodo'),'$.Fin') Fin,p.Inicio Desde,p.Fin Hasta,p.Pago,e.Direccion,e.Telefono,e.Correo,n.Logo,n.ColorPrimario
 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId LEFT JOIN dbo.NavInstitucion n ON n.Id=e.InstitucionId WHERE l.Id IN(SELECT Id FROM @L) ORDER BY p.Inicio,l.Id;
 SELECT Id,Identificacion,Nombre,Contrato,DiasSalario,Salario,Devengos,Deducciones,Aportes,Provisiones,Neto FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId IN(SELECT Id FROM @L) AND(@EmpleadoLiquidacionId IS NULL OR Id=@EmpleadoLiquidacionId OR @DelMes=1 AND EmpleadoId=@EmpleadoId) ORDER BY Nombre,Contrato;
 SELECT d.LiquidacionEmpleadoId,d.Codigo,d.Nombre,d.Naturaleza,d.Metodo,CASE WHEN d.Metodo=N'Novedad' THEN n.Cantidad ELSE d.Cantidad END Cantidad,d.Base+ISNULL(ant.Base,0) Base,d.Factor,d.Divisor,d.Valor,d.Diferido FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId
 -- Si la quincena descuenta también lo aplazado, la base y la cantidad son las de todo el mes.
 OUTER APPLY(SELECT TOP(1) l0.PeriodoId,d0.Base FROM dbo.NmLiquidacionLinea d0 JOIN dbo.NmLiquidacionEmpleado e0 ON e0.Id=d0.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l0 ON l0.Id=e0.LiquidacionId JOIN dbo.NmPeriodo p0 ON p0.Id=l0.PeriodoId WHERE d.Diferido<0 AND @DelMes=0 AND e0.ContratoId=e.ContratoId AND d0.ConceptoId=d.ConceptoId AND d0.Diferido>0 AND l0.Estado NOT IN(N'Reversada',N'Sustituida') AND p0.EmpresaId=p.EmpresaId AND p0.Fin<p.Inicio AND EOMONTH(p0.Fin)=EOMONTH(p.Fin) ORDER BY p0.Fin DESC)ant
 OUTER APPLY(SELECT SUM(x.Cantidad) Cantidad FROM dbo.NmNovedad x WHERE x.PeriodoId IN(l.PeriodoId,ant.PeriodoId) AND x.ContratoId=e.ContratoId AND x.ConceptoId=d.ConceptoId)n WHERE e.LiquidacionId IN(SELECT Id FROM @L) AND(@EmpleadoLiquidacionId IS NULL OR e.Id=@EmpleadoLiquidacionId OR @DelMes=1 AND e.EmpleadoId=@EmpleadoId) ORDER BY d.Id;
 -- El comprobante usa el cargo, el banco y las entidades que tenía el contrato al calcular.
 SELECT e.Id,e.LiquidacionId,e.ContratoId,e.IBC,k.TipoIdentificacion,ca.Nombre Cargo,cc.Nombre CentroCosto,ep.Nombre Eps,pe.Nombre Pension,ba.Nombre Banco,j.TipoCuenta,j.Cuenta,pg.Estado PagoEstado,pg.Fecha PagoFecha,pg.Referencia PagoReferencia
 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmEmpleado k ON k.Id=e.EmpleadoId OUTER APPLY OPENJSON(e.DatosContrato) WITH(CargoId int,CentroCostoId int,EpsId int,PensionId int,BancoId int,TipoCuenta nvarchar(40),Cuenta nvarchar(60))j
 LEFT JOIN dbo.NmCatalogo ca ON ca.Id=j.CargoId LEFT JOIN dbo.NmCatalogo cc ON cc.Id=j.CentroCostoId LEFT JOIN dbo.NmCatalogo ep ON ep.Id=j.EpsId LEFT JOIN dbo.NmCatalogo pe ON pe.Id=j.PensionId LEFT JOIN dbo.NmCatalogo ba ON ba.Id=j.BancoId
 OUTER APPLY(SELECT TOP(1) g.Estado,g.Fecha,g.Referencia FROM dbo.NmPagoDetalle d JOIN dbo.NmPago g ON g.Id=d.PagoId WHERE g.Origen=N'Liquidacion' AND g.OrigenId=e.LiquidacionId AND g.Estado<>N'Anulado' AND d.ContratoId=e.ContratoId ORDER BY g.Id DESC)pg WHERE e.LiquidacionId IN(SELECT Id FROM @L) AND(@EmpleadoLiquidacionId IS NULL OR e.Id=@EmpleadoLiquidacionId OR @DelMes=1 AND e.EmpleadoId=@EmpleadoId);
 -- Del mes: también lo que se le aprobó por prestaciones (prima, intereses o liquidación definitiva). Las cesantías que van al fondo no se le pagan al colaborador.
 IF @DelMes=1 SELECT e.ContratoId,p.Id PrestacionId,p.Tipo,l.Concepto,l.Naturaleza,l.Dias,l.Base,l.Valor,CONVERT(bit,CASE WHEN g.Fecha IS NULL THEN 0 ELSE 1 END) Pagada
 FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado e ON e.PrestacionId=p.Id JOIN dbo.NmPrestacionLinea l ON l.PrestacionEmpleadoId=e.Id OUTER APPLY(SELECT MAX(q.Fecha) Fecha FROM dbo.NmPago q JOIN dbo.NmPagoDetalle d ON d.PagoId=q.Id WHERE q.Origen=N'Prestacion' AND q.OrigenId=p.Id AND q.Estado=N'Pagado' AND d.ContratoId=e.ContratoId)g
 WHERE p.Estado=N'Aprobada' AND p.EsPrueba=0 AND p.Tipo<>N'Cesantias' AND l.Valor<>0 AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion b JOIN dbo.NmPeriodo q ON q.Id=b.PeriodoId WHERE b.Id=@LiquidacionId AND q.EmpresaId=p.EmpresaId AND EOMONTH(q.Fin)=EOMONTH(p.Hasta)) AND e.ContratoId IN(SELECT x.ContratoId FROM dbo.NmLiquidacionEmpleado x WHERE x.LiquidacionId IN(SELECT Id FROM @L) AND(@EmpleadoLiquidacionId IS NULL OR x.EmpleadoId=@EmpleadoId)) ORDER BY e.ContratoId,p.Hasta,l.Orden;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_MoverSaldoInterno @UsuarioId int,@ContratoId int,@Tipo nvarchar(30),@Fecha date,@Valor decimal(18,4),@Referencia nvarchar(100),@Soporte nvarchar(1000),@Origen nvarchar(20),@Solicitud uniqueidentifier,@Id int OUTPUT,@ReversaDeId int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51003,N'El movimiento requiere una transacción de proceso.',1;
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' OR @Fecha IS NULL OR @Valor IS NULL OR @Valor=0 OR @Tipo IS NULL OR @Tipo NOT IN(N'VacacionesDias',N'Prima',N'Cesantias',N'InteresesCesantias') OR @Origen NOT IN(N'Manual',N'Vacaciones',N'Nomina',N'Prestacion') OR ISNULL(LTRIM(RTRIM(@Referencia)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Completa tipo de saldo, fecha, valor, referencia y soporte válidos.',1;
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
 SET NOCOUNT ON;IF @Tipo<>N'VacacionesDias' SET @Valor=ROUND(@Valor,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.saldos',N'Crear';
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
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ProgramarCuota @UsuarioId int,@ObligacionId int,@PeriodoId int,@Version binary(8),@Solicitud uniqueidentifier,@SinResultado bit=0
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
 SELECT @Fecha=CASE WHEN c.Inicio>p.Inicio THEN c.Inicio ELSE p.Inicio END FROM dbo.NmPeriodo p JOIN dbo.NmContrato c ON c.Id=@Contrato AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND p.EmpresaId=c.EmpresaId AND p.Periodicidad=c.Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(c.GrupoId,0) JOIN dbo.NmObligacion o ON o.Id=@ObligacionId WHERE p.Id=@PeriodoId AND p.Estado=N'Abierto' AND o.Desde<=p.Fin AND (o.Hasta IS NULL OR o.Hasta>=p.Inicio) AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio);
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
 COMMIT;IF @SinResultado=0 SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AbonarObligacion @UsuarioId int,@ObligacionId int,@CuotaId int=NULL,@Fecha date,@Valor decimal(18,2),@Referencia nvarchar(100),@Soporte nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET @Valor=ROUND(@Valor,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Editar';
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
 DECLARE @Persona int=(SELECT c.EmpleadoId FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId WHERE o.Id=@ObligacionId);EXEC dbo.usp_Nm_SincronizarPrestamos @UsuarioId,@Persona;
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
