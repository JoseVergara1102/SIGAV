-- Operación oficial de Nómina: habilitación, prestaciones, retiros, pagos, aportes, comparativos y entrega a Contabilidad.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'La operación de Nómina se instala en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmPrestacion',N'U') IS NULL
CREATE TABLE dbo.NmPrestacion(Id int IDENTITY PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),Tipo nvarchar(20) NOT NULL,Desde date NOT NULL,Hasta date NOT NULL,Causa nvarchar(30) NULL,EsPrueba bit NOT NULL,Estado nvarchar(20) NOT NULL,Devengos decimal(18,2) NOT NULL DEFAULT 0,Deducciones decimal(18,2) NOT NULL DEFAULT 0,Neto decimal(18,2) NOT NULL DEFAULT 0,Soporte nvarchar(1000) NOT NULL,Motivo nvarchar(1000) NULL,Creado datetimeoffset NOT NULL,Aprobado datetimeoffset NULL,Anulado datetimeoffset NULL,UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion NOT NULL,
 CONSTRAINT CK_NmPrestacion CHECK(Hasta>=Desde AND Neto=Devengos-Deducciones AND Tipo IN(N'Prima',N'Cesantias',N'Intereses',N'Retiro') AND Estado IN(N'Calculada',N'Aprobada',N'Anulada')));
IF OBJECT_ID(N'dbo.NmPrestacionEmpleado',N'U') IS NULL
CREATE TABLE dbo.NmPrestacionEmpleado(Id int IDENTITY PRIMARY KEY,PrestacionId int NOT NULL REFERENCES dbo.NmPrestacion(Id),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Identificacion nvarchar(30) NOT NULL,Nombre nvarchar(250) NOT NULL,Contrato nvarchar(40) NOT NULL,CentroCostoId int NOT NULL,Salario decimal(18,4) NOT NULL,Variable decimal(18,2) NOT NULL,Transporte decimal(18,2) NOT NULL,Base decimal(18,2) NOT NULL,Desde date NOT NULL,Dias decimal(9,2) NOT NULL,Devengos decimal(18,2) NOT NULL DEFAULT 0,Deducciones decimal(18,2) NOT NULL DEFAULT 0,Neto decimal(18,2) NOT NULL DEFAULT 0,Avisos nvarchar(2000) NOT NULL DEFAULT N'',FinAnterior date NULL,CierraContrato bit NOT NULL DEFAULT 0,
 CONSTRAINT UQ_NmPrestacionEmpleado UNIQUE(PrestacionId,ContratoId),CONSTRAINT CK_NmPrestacionEmpleado CHECK(Neto=Devengos-Deducciones));
IF OBJECT_ID(N'dbo.NmPrestacionLinea',N'U') IS NULL
CREATE TABLE dbo.NmPrestacionLinea(Id int IDENTITY PRIMARY KEY,PrestacionEmpleadoId int NOT NULL REFERENCES dbo.NmPrestacionEmpleado(Id),ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Orden int NOT NULL,Concepto nvarchar(150) NOT NULL,Naturaleza nvarchar(20) NOT NULL CHECK(Naturaleza IN(N'Devengo',N'Deduccion')),Saldo nvarchar(30) NULL,Base decimal(18,2) NOT NULL,Dias decimal(9,2) NOT NULL,Formula nvarchar(300) NOT NULL,Valor decimal(18,2) NOT NULL CHECK(Valor>=0),Provisionado decimal(18,2) NULL);
-- Días laborados que reconoce la liquidación del contrato, periodo por periodo: la nómina los descuenta para no pagarlos otra vez.
IF COL_LENGTH(N'dbo.NmPrestacion',N'IncluyeDias') IS NULL ALTER TABLE dbo.NmPrestacion ADD IncluyeDias bit NOT NULL CONSTRAINT DF_NmPrestacion_IncluyeDias DEFAULT 0;
IF OBJECT_ID(N'dbo.NmPrestacionDias',N'U') IS NULL
CREATE TABLE dbo.NmPrestacionDias(Id int IDENTITY PRIMARY KEY,PrestacionId int NOT NULL REFERENCES dbo.NmPrestacion(Id),Inicio date NOT NULL,Fin date NOT NULL,ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Naturaleza nvarchar(20) NOT NULL,Metodo nvarchar(40) NOT NULL,Base decimal(18,4) NOT NULL,Cantidad decimal(18,4) NOT NULL,Factor decimal(18,6) NOT NULL,Valor decimal(18,2) NOT NULL,CONSTRAINT UQ_NmPrestacionDias UNIQUE(PrestacionId,Inicio,ConceptoId));
IF OBJECT_ID(N'dbo.NmPago',N'U') IS NULL
CREATE TABLE dbo.NmPago(Id int IDENTITY PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),Origen nvarchar(20) NOT NULL CHECK(Origen IN(N'Liquidacion',N'Prestacion')),OrigenId int NOT NULL,Detalle nvarchar(200) NOT NULL,Forma nvarchar(20) NOT NULL CHECK(Forma IN(N'Todos',N'ConCuenta',N'SinCuenta')),Fecha date NOT NULL,CuentaBanco nvarchar(30) NOT NULL,Referencia nvarchar(60) NULL,Total decimal(18,2) NOT NULL,Personas int NOT NULL,Estado nvarchar(20) NOT NULL CHECK(Estado IN(N'Preparado',N'Pagado',N'Anulado')),Soporte nvarchar(1000) NOT NULL,Motivo nvarchar(1000) NULL,Creado datetimeoffset NOT NULL,Anulado datetimeoffset NULL,UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion NOT NULL,INDEX IX_NmPago_Origen(Origen,OrigenId,Estado));
IF OBJECT_ID(N'dbo.NmPagoDetalle',N'U') IS NULL
CREATE TABLE dbo.NmPagoDetalle(Id int IDENTITY PRIMARY KEY,PagoId int NOT NULL REFERENCES dbo.NmPago(Id),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),CentroCostoId int NOT NULL,Beneficiario nvarchar(20) NOT NULL,Identificacion nvarchar(30) NOT NULL,Nombre nvarchar(250) NOT NULL,Banco nvarchar(160) NULL,TipoCuenta nvarchar(20) NULL,Cuenta nvarchar(40) NULL,Medio nvarchar(160) NULL,Valor decimal(18,2) NOT NULL CHECK(Valor>0),CONSTRAINT UQ_NmPagoDetalle UNIQUE(PagoId,ContratoId));
IF OBJECT_ID(N'dbo.NmDocumentoAsiento',N'U') IS NULL
CREATE TABLE dbo.NmDocumentoAsiento(Id int IDENTITY PRIMARY KEY,Origen nvarchar(20) NOT NULL CHECK(Origen IN(N'Prestacion',N'Pago')),OrigenId int NOT NULL,Cuenta nvarchar(30) NOT NULL,Identificacion nvarchar(30) NOT NULL,CentroCostoId int NULL,Descripcion nvarchar(200) NOT NULL,Debito decimal(18,2) NOT NULL,Credito decimal(18,2) NOT NULL,CONSTRAINT CK_NmDocumentoAsiento CHECK(Debito>=0 AND Credito>=0 AND NOT(Debito>0 AND Credito>0)),INDEX IX_NmDocumentoAsiento(Origen,OrigenId));
GO
-- Lectura única para Contabilidad: cada fila es un hecho económico oficial con su estado en Nómina.
CREATE OR ALTER VIEW dbo.vw_Nm_HechoContable AS
 SELECT v.Hecho,v.Reverso,CONVERT(nvarchar(80),a.Id) Clave,a.Id Numero,p.Fin Fecha,e.Nit,a.EsPrueba,
  CASE WHEN a.Estado=N'Reversado' THEN N'Reversado' WHEN l.Estado IN(N'Aprobada',N'Cerrada') THEN N'Listo' ELSE N'NoListo' END Estado,
  CONVERT(nvarchar(300),v.Nombre+N' '+p.Codigo) Detalle,(SELECT CONVERT(date,SWITCHOFFSET(MAX(t.Fecha),'-05:00')) FROM dbo.NmTrazaProceso t WHERE t.Entidad=N'NmAsientoInterno' AND t.RegistroId=a.Id AND t.Operacion=N'Reversar') FechaReverso,s.Valor
 FROM dbo.NmAsientoInterno a JOIN dbo.NmLiquidacion q ON q.Id=a.LiquidacionId CROSS APPLY(SELECT q.Estado)l JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId
 CROSS JOIN(VALUES(N'Liquidacion',N'Reversion',N'Nomina',N'Nómina'),(N'Provision',N'RevProvision',N'Provision',N'Causación de prestaciones'),(N'Aportes',N'RevAportes',N'Aportes',N'Seguridad social y parafiscales'))v(Hecho,Reverso,Comprobante,Nombre)
 CROSS APPLY(SELECT SUM(d.Debito) Valor,COUNT(*) N FROM dbo.NmAsientoLinea d WHERE d.AsientoId=a.Id AND d.Comprobante=v.Comprobante)s WHERE s.N>0 AND q.EsPrueba=a.EsPrueba
 UNION ALL
 SELECT N'Prestacion',N'RevPrestacion',CONVERT(nvarchar(80),p.Id),p.Id,p.Hasta,e.Nit,p.EsPrueba,CASE p.Estado WHEN N'Aprobada' THEN N'Listo' WHEN N'Anulada' THEN N'Reversado' ELSE N'NoListo' END,
  CONVERT(nvarchar(300),CASE p.Tipo WHEN N'Prima' THEN N'Prima de servicios' WHEN N'Cesantias' THEN N'Consignación de cesantías' WHEN N'Intereses' THEN N'Intereses sobre cesantías' ELSE N'Liquidación definitiva' END+N' al '+CONVERT(char(10),p.Hasta,103)),CONVERT(date,SWITCHOFFSET(p.Anulado,'-05:00')),s.Valor
 FROM dbo.NmPrestacion p JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId CROSS APPLY(SELECT SUM(d.Debito) Valor,COUNT(*) N FROM dbo.NmDocumentoAsiento d WHERE d.Origen=N'Prestacion' AND d.OrigenId=p.Id)s WHERE s.N>0
 UNION ALL
 SELECT N'Pago',N'RevPago',CONVERT(nvarchar(80),g.Id),g.Id,g.Fecha,e.Nit,CONVERT(bit,0),CASE g.Estado WHEN N'Pagado' THEN N'Listo' WHEN N'Anulado' THEN N'Reversado' ELSE N'NoListo' END,CONVERT(nvarchar(300),N'Pago de '+g.Detalle),CONVERT(date,SWITCHOFFSET(g.Anulado,'-05:00')),s.Valor
 FROM dbo.NmPago g JOIN dbo.vw_Nm_Empresa e ON e.Id=g.EmpresaId CROSS APPLY(SELECT SUM(d.Debito) Valor,COUNT(*) N FROM dbo.NmDocumentoAsiento d WHERE d.Origen=N'Pago' AND d.OrigenId=g.Id)s WHERE s.N>0;
GO
CREATE OR ALTER VIEW dbo.vw_Nm_HechoContableLinea AS
 SELECT CASE Comprobante WHEN N'Nomina' THEN N'Liquidacion' ELSE Comprobante END Hecho,AsientoId Numero,Id Orden,Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito,Base,CONVERT(nvarchar(60),NULL) RefPago FROM dbo.NmAsientoLinea
 UNION ALL
 SELECT d.Origen,d.OrigenId,d.Id,d.Cuenta,d.Identificacion,d.CentroCostoId,d.Descripcion,d.Debito,d.Credito,NULL,g.Referencia FROM dbo.NmDocumentoAsiento d LEFT JOIN dbo.NmPago g ON d.Origen=N'Pago' AND g.Id=d.OrigenId;
GO
CREATE OR ALTER VIEW dbo.vw_Nm_TerceroContable AS
 SELECT Identificacion,Tipo,Nombre FROM(SELECT x.*,ROW_NUMBER() OVER(PARTITION BY Identificacion ORDER BY Orden,Nombre) N FROM(
  SELECT Identificacion,CONVERT(nvarchar(10),LEFT(TipoIdentificacion,10)) Tipo,CONVERT(nvarchar(250),CONCAT(Nombres,N' ',Apellidos)) Nombre,1 Orden FROM dbo.NmEmpleado
  UNION ALL SELECT dbo.fn_Nm_NitBase(Nit),N'NIT',CONVERT(nvarchar(250),Nombre),2 FROM dbo.NmCatalogo WHERE Tipo IN(N'eps',N'pensiones',N'cesantias',N'arl',N'cajas') AND dbo.fn_Nm_NitBase(Nit) IS NOT NULL
  UNION ALL SELECT dbo.fn_Nm_NitBase(Nit),N'NIT',CONVERT(nvarchar(250),Nombre),3 FROM dbo.vw_Nm_Empresa WHERE dbo.fn_Nm_NitBase(Nit) IS NOT NULL)x)y WHERE N=1;
GO
DROP PROCEDURE IF EXISTS dbo.usp_Nm_HabilitarOficial;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ExigirSinPagos @Origen nvarchar(20),@OrigenId int
AS
 IF EXISTS(SELECT 1 FROM dbo.NmPago WHERE Origen=@Origen AND OrigenId=@OrigenId AND Estado<>N'Anulado') THROW 51007,N'Hay pagos preparados o realizados sobre este resultado. Anula primero esos pagos.',1;
GO
-- Deja el contrato como estaba antes de su liquidación definitiva. Lo usan la reversión y la eliminación, dentro de su propia transacción.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RestaurarContrato @UsuarioId int,@PrestacionId int,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;IF @@TRANCOUNT=0 THROW 51003,N'Restaurar el contrato requiere una transacción de proceso.',1;
 DECLARE @Texto nvarchar(2000);
 -- Un retiro aprobado antes de existir la marca no dejó RetiroId: su contrato se restaura igual.
 SELECT c.Id,pe.FinAnterior,CASE WHEN c.RetiroId=p.Id THEN p.Creado ELSE p.Aprobado END Cerrado INTO #Restaurar FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=p.Id JOIN dbo.NmContrato c ON c.Id=pe.ContratoId WHERE p.Id=@PrestacionId AND p.Tipo=N'Retiro' AND p.EsPrueba=0 AND p.Estado<>N'Anulada' AND (c.RetiroId=p.Id OR (c.RetiroId IS NULL AND p.Estado=N'Aprobada'));
 IF NOT EXISTS(SELECT 1 FROM #Restaurar) RETURN;
 SELECT @Texto=STRING_AGG(x.Codigo,N', ') WITHIN GROUP(ORDER BY x.Inicio) FROM(SELECT DISTINCT q.Codigo,q.Inicio FROM #Restaurar r JOIN dbo.NmLiquidacionEmpleado le ON le.ContratoId=r.Id JOIN dbo.NmLiquidacion l ON l.Id=le.LiquidacionId AND l.EsPrueba=0 AND l.Estado NOT IN(N'Reversada',N'Sustituida') AND l.Creada>r.Cerrado JOIN dbo.NmPeriodo q ON q.Id=l.PeriodoId)x;
 IF @Texto IS NOT NULL BEGIN SET @Texto=CONCAT(N'La nómina ',@Texto,N' se calculó con este contrato ya liquidado. Reabre esa nómina en Liquidación de nómina, revierte la liquidación del contrato y vuelve a calcular.');THROW 51007,@Texto,1;END;
 SELECT TOP(1) @Texto=o.Numero FROM #Restaurar r JOIN dbo.NmContrato c ON c.Id=r.Id JOIN dbo.NmContrato o ON o.EmpleadoId=c.EmpleadoId AND o.EmpresaId=c.EmpresaId AND o.Id<>c.Id AND o.Activo=1 AND (r.FinAnterior IS NULL OR o.Inicio<=r.FinAnterior) AND (o.Fin IS NULL OR o.Fin>=c.Inicio);
 IF @Texto IS NOT NULL BEGIN SET @Texto=CONCAT(N'La persona ya tiene activo el contrato ',@Texto,N', que se cruza con este. Termina o corrige ese contrato antes de revertir la liquidación.');THROW 51008,@Texto,1;END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContrato',c.Id,N'RevertirLiquidacion',(SELECT c.Fin,c.Activo,c.RetiroId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),(SELECT r.FinAnterior Fin,CONVERT(bit,1) Activo,CONVERT(int,NULL) RetiroId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Motivo FROM #Restaurar r JOIN dbo.NmContrato c ON c.Id=r.Id;
 UPDATE c SET Fin=r.FinAnterior,Activo=1,RetiroId=NULL FROM dbo.NmContrato c JOIN #Restaurar r ON r.Id=c.Id;
END;
GO
-- Cierra el contrato en la fecha de retiro en cuanto se registra su liquidación definitiva.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CerrarContrato @UsuarioId int,@PrestacionId int,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;IF @@TRANCOUNT=0 THROW 51003,N'Cerrar el contrato requiere una transacción de proceso.',1;
 SELECT c.Id,p.Hasta INTO #Cierre FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=p.Id JOIN dbo.NmContrato c ON c.Id=pe.ContratoId WHERE p.Id=@PrestacionId AND p.Tipo=N'Retiro' AND p.EsPrueba=0 AND c.RetiroId IS NULL;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContrato',c.Id,N'Liquidar',(SELECT c.Fin,c.Activo,c.RetiroId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),(SELECT r.Hasta Fin,CONVERT(bit,0) Activo,@PrestacionId RetiroId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Motivo FROM #Cierre r JOIN dbo.NmContrato c ON c.Id=r.Id;
 UPDATE c SET Fin=r.Hasta,Activo=0,RetiroId=@PrestacionId FROM dbo.NmContrato c JOIN #Cierre r ON r.Id=c.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_EfectosLiquidacion @UsuarioId int,@Id int,@Accion nvarchar(20),@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;IF @@TRANCOUNT=0 THROW 51003,N'Los efectos de la liquidación requieren una transacción de proceso.',1;
 DECLARE @Prueba bit,@Ini date,@Fin date,@Periodo int,@Ref nvarchar(100)=CONCAT(N'NOMINA-',@Id);
 SELECT @Prueba=l.EsPrueba,@Ini=p.Inicio,@Fin=p.Fin,@Periodo=p.Id FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@Id;
 IF @Prueba=1 RETURN;
 IF @Accion=N'Aprobar'
 BEGIN
  -- Causa las provisiones y 15 días de vacaciones por año de servicio, sin contar los días no remunerados.
  INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,UsuarioId,Solicitud)
  SELECT x.ContratoId,x.Tipo,@Fin,x.Valor,@Ref,N'Causación de la liquidación aprobada.',N'Nomina',@UsuarioId,NEWID() FROM(
   SELECT e.ContratoId,CASE d.Codigo WHEN N'PR-PRIMA' THEN N'Prima' WHEN N'PR-CESANTIAS' THEN N'Cesantias' ELSE N'InteresesCesantias' END Tipo,CONVERT(decimal(18,4),SUM(d.Valor)) Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId=@Id AND d.Codigo IN(N'PR-PRIMA',N'PR-CESANTIAS',N'PR-INTCES') GROUP BY e.ContratoId,d.Codigo
   UNION ALL SELECT e.ContratoId,N'VacacionesDias',CONVERT(decimal(18,4),(v.Dias-ISNULL(a.Dias,0))*15.0/360*CASE WHEN k.AltoRiesgo=1 THEN 2 ELSE 1 END) FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmContrato c ON c.Id=e.ContratoId JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=c.Id
    CROSS APPLY(SELECT dbo.fn_Nm_Dias30(CASE WHEN c.Inicio>@Ini THEN c.Inicio ELSE @Ini END,CASE WHEN c.Fin<@Fin THEN c.Fin ELSE @Fin END) Dias)v
    OUTER APPLY(SELECT SUM(dbo.fn_Nm_Dias30(CASE WHEN u.Inicio>@Ini THEN u.Inicio ELSE @Ini END,CASE WHEN u.Fin<@Fin THEN u.Fin ELSE @Fin END)) Dias FROM dbo.fn_Nm_Ausencias(@Ini,@Fin) u WHERE u.ContratoId=c.Id AND u.Estado=N'Registrada' AND u.Tipo IN(N'LicenciaNoRemunerada',N'Suspension') AND u.Inicio<=@Fin AND u.Fin>=@Ini)a WHERE e.LiquidacionId=@Id AND NOT EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion pr ON pr.Id=pe.PrestacionId WHERE pe.ContratoId=e.ContratoId AND pr.Tipo=N'Retiro' AND pr.EsPrueba=0 AND (pr.Estado=N'Aprobada' OR c.RetiroId=pr.Id)))x WHERE x.Valor<>0;
  -- La cuota descontada queda abonada a la obligación.
  DECLARE @Cuotas TABLE(Id int PRIMARY KEY,ObligacionId int,Valor decimal(18,2),Ref nvarchar(100));
  -- Si la quincena se pagó plena, sus cuotas se abonan con la última del mes, que es la que las descuenta.
  INSERT @Cuotas SELECT q.Id,q.ObligacionId,q.Valor-ISNULL(a.Valor,0),CASE WHEN q.PeriodoId=@Periodo THEN @Ref ELSE CONCAT(@Ref,N'-',r.Codigo) END FROM dbo.NmCuotaPeriodo q JOIN dbo.NmPeriodo r ON r.Id=q.PeriodoId JOIN dbo.NmObligacion o ON o.Id=q.ObligacionId OUTER APPLY(SELECT SUM(Valor) Valor FROM dbo.NmAbonoObligacion WHERE CuotaId=q.Id)a WHERE q.Estado=N'Reservada' AND q.Valor>ISNULL(a.Valor,0) AND EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado e WHERE e.LiquidacionId=@Id AND e.ContratoId=o.ContratoId AND e.Diferida=0)
   AND (q.PeriodoId=@Periodo OR (r.Inicio<@Ini AND YEAR(r.Inicio)=YEAR(@Ini) AND MONTH(r.Inicio)=MONTH(@Ini) AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id AND e.ContratoId=o.ContratoId AND e.Diferida=1 WHERE l.PeriodoId=r.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'))));
  INSERT dbo.NmAbonoObligacion(ObligacionId,CuotaId,Fecha,Valor,Referencia,Soporte,UsuarioId,Solicitud) SELECT ObligacionId,Id,@Fin,Valor,Ref,N'Descuento aplicado en la liquidación.',@UsuarioId,NEWID() FROM @Cuotas;
  UPDATE q SET Estado=N'Aplicada' FROM dbo.NmCuotaPeriodo q JOIN @Cuotas c ON c.Id=q.Id;
  UPDATE o SET Activa=0 FROM dbo.NmObligacion o WHERE EXISTS(SELECT 1 FROM @Cuotas c WHERE c.ObligacionId=o.Id) AND o.Capital<=(SELECT SUM(Valor) FROM dbo.NmAbonoObligacion WHERE ObligacionId=o.Id);
  -- Las vacaciones de Talento Humano que empiezan en este periodo quedan disfrutadas en su periodo de causación.
  UPDATE a SET PeriodoVacacionalId=q.Id,DiasDescontados=CASE WHEN f.DiasHabiles>q.Libres THEN q.Libres ELSE f.DiasHabiles END FROM dbo.NmAusenciaPeriodo a JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Id AND e.ContratoId=a.ContratoId JOIN dbo.fn_Nm_Ausencias(@Ini,@Fin) f ON f.ContratoId=a.ContratoId AND f.Clave=a.Clave CROSS APPLY(SELECT TOP(1) v.Id,v.Dias-v.Disfrutados-v.Compensados Libres FROM dbo.NmPeriodoVacacional v WHERE v.ContratoId=a.ContratoId AND v.Dias>v.Disfrutados+v.Compensados AND ABS(DATEDIFF(day,v.Inicio,f.CausacionInicio))<=180 ORDER BY ABS(DATEDIFF(day,v.Inicio,f.CausacionInicio)))q WHERE a.PeriodoId=@Periodo AND a.Clave LIKE N'TV%' AND a.Inicio BETWEEN @Ini AND @Fin AND a.PeriodoVacacionalId IS NULL;
  UPDATE v SET Disfrutados+=x.D FROM dbo.NmPeriodoVacacional v JOIN(SELECT a.PeriodoVacacionalId,SUM(a.DiasDescontados) D FROM dbo.NmAusenciaPeriodo a WHERE a.PeriodoId=@Periodo AND a.DiasDescontados>0 GROUP BY a.PeriodoVacacionalId)x ON x.PeriodoVacacionalId=v.Id;
  -- El último periodo de un retiro aprobado paga el sueldo final. Cierra también los retiros anteriores a la marca del contrato.
  UPDATE c SET Activo=0 FROM dbo.NmContrato c JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Id AND e.ContratoId=c.Id WHERE c.Activo=1 AND c.Fin BETWEEN @Ini AND @Fin AND EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion p ON p.Id=pe.PrestacionId WHERE pe.ContratoId=c.Id AND p.Tipo=N'Retiro' AND p.EsPrueba=0 AND p.Estado=N'Aprobada');
  UPDATE pe SET CierraContrato=1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion p ON p.Id=pe.PrestacionId AND p.Tipo=N'Retiro' AND p.EsPrueba=0 AND p.Estado=N'Aprobada' JOIN dbo.NmContrato c ON c.Id=pe.ContratoId AND c.Activo=0 AND c.Fin BETWEEN @Ini AND @Fin JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Id AND e.ContratoId=c.Id;
 END
 ELSE
 BEGIN
  EXEC dbo.usp_Nm_ExigirSinPagos N'Liquidacion',@Id;
  UPDATE v SET Disfrutados=CASE WHEN v.Disfrutados>x.D THEN v.Disfrutados-x.D ELSE 0 END FROM dbo.NmPeriodoVacacional v JOIN(SELECT a.PeriodoVacacionalId,SUM(a.DiasDescontados) D FROM dbo.NmAusenciaPeriodo a WHERE a.PeriodoId=@Periodo AND a.DiasDescontados>0 GROUP BY a.PeriodoVacacionalId)x ON x.PeriodoVacacionalId=v.Id;
  UPDATE dbo.NmAusenciaPeriodo SET PeriodoVacacionalId=NULL,DiasDescontados=NULL WHERE PeriodoId=@Periodo;
  INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,ReversaDeId,UsuarioId,Solicitud) SELECT m.ContratoId,m.Tipo,m.Fecha,-m.Valor,CONCAT(N'REV-',@Ref),@Motivo,N'Nomina',m.Id,@UsuarioId,NEWID() FROM dbo.NmMovimientoSaldo m WHERE m.Origen=N'Nomina' AND m.Referencia=@Ref AND m.ReversaDeId IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmMovimientoSaldo r WHERE r.ReversaDeId=m.Id);
  DECLARE @Abonos nvarchar(max)=(SELECT a.* FROM dbo.NmAbonoObligacion a JOIN dbo.NmCuotaPeriodo q ON q.Id=a.CuotaId WHERE (a.Referencia=@Ref OR a.Referencia LIKE @Ref+N'-%') FOR JSON PATH);
  IF @Abonos IS NOT NULL
  BEGIN
   DECLARE @Ob TABLE(Id int,CuotaId int);DELETE a OUTPUT deleted.ObligacionId,deleted.CuotaId INTO @Ob FROM dbo.NmAbonoObligacion a JOIN dbo.NmCuotaPeriodo q ON q.Id=a.CuotaId WHERE (a.Referencia=@Ref OR a.Referencia LIKE @Ref+N'-%');
   UPDATE q SET Estado=N'Reservada' FROM dbo.NmCuotaPeriodo q JOIN @Ob o ON o.CuotaId=q.Id;UPDATE b SET Activa=1 FROM dbo.NmObligacion b JOIN @Ob o ON o.Id=b.Id;
   INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmLiquidacion',@Id,N'ReversarAbonos',@Abonos,@Motivo);
  END;
  -- El contrato liquidado sigue inactivo: solo lo reactiva revertir su liquidación.
  UPDATE c SET Activo=1 FROM dbo.NmContrato c JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Id AND e.ContratoId=c.Id WHERE c.Activo=0 AND c.RetiroId IS NULL AND c.Fin BETWEEN @Ini AND @Fin AND EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion p ON p.Id=pe.PrestacionId WHERE pe.ContratoId=c.Id AND pe.CierraContrato=1 AND p.EsPrueba=0 AND p.Estado=N'Aprobada');
  UPDATE pe SET CierraContrato=0 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmContrato c ON c.Id=pe.ContratoId AND c.RetiroId=pe.PrestacionId AND c.Fin BETWEEN @Ini AND @Fin JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Id AND e.ContratoId=c.Id;
 END;
 EXEC dbo.usp_Nm_SincronizarPrestamos @UsuarioId,NULL,@Periodo;
 IF EXISTS(SELECT 1 FROM(SELECT SUM(m.Valor) OVER(PARTITION BY m.ContratoId,m.Tipo ORDER BY m.Fecha,m.Id ROWS UNBOUNDED PRECEDING) Saldo FROM dbo.NmMovimientoSaldo m JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Id AND e.ContratoId=m.ContratoId)s WHERE s.Saldo<0) THROW 51023,N'El movimiento dejaría saldos negativos. Anula primero las prestaciones o vacaciones que ya usaron estos saldos.',1;
END;
GO
-- Promedio mensual de recargos y horas extra. Usa lo liquidado en SIGAV y, si no existe, el historial importado.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_VariableInterno @ContratoId int,@Desde date,@Hasta date,@Quincenas int,@EsPrueba bit,@Variable decimal(18,2) OUTPUT,@Aviso nvarchar(300) OUTPUT
AS
BEGIN
 SET NOCOUNT ON;DECLARE @Dias int;SET @Variable=NULL;SET @Aviso=N'';
 SELECT @Dias=SUM(dbo.fn_Nm_Dias30(CASE WHEN c.Inicio>p.Inicio THEN c.Inicio ELSE p.Inicio END,CASE WHEN c.Fin<p.Fin THEN c.Fin ELSE p.Fin END)),@Variable=SUM(ISNULL(v.Valor,0))
 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') AND (l.EsPrueba=0 OR @EsPrueba=1) JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.NmContrato c ON c.Id=e.ContratoId
 OUTER APPLY(SELECT SUM(d.Valor) Valor FROM dbo.NmLiquidacionLinea d WHERE d.LiquidacionEmpleadoId=e.Id AND d.Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11',N'DV66',N'DV68'))v WHERE e.ContratoId=@ContratoId AND p.Inicio>=@Desde AND p.Fin<=@Hasta;
 IF @Dias>0 BEGIN SET @Variable=ROUND(@Variable*30/@Dias,0);SET @Aviso=N'Promedio variable tomado de lo liquidado en SIGAV. ';RETURN;END;
 SET @Variable=NULL;
 IF OBJECT_ID(N'dbo.NmRegistroOrigen',N'U') IS NOT NULL
 BEGIN
  DECLARE @Origen int=(SELECT TOP(1) CONVERT(int,JSON_VALUE(Datos,'$.id')) FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND RegistroId=@ContratoId);
  IF @Origen IS NOT NULL
  BEGIN
   DECLARE @N TABLE(Id int PRIMARY KEY);
   INSERT @N SELECT TOP(@Quincenas) CONVERT(int,JSON_VALUE(e.Datos,'$.id')) FROM dbo.NmRegistroOrigen e JOIN dbo.NmRegistroOrigen n ON n.Tabla=N'nomina' AND n.Clave=JSON_VALUE(e.Datos,'$.id_nomina') WHERE e.Tabla=N'nomina_empleados' AND JSON_VALUE(e.Datos,'$.estado')=N'true' AND CONVERT(int,JSON_VALUE(e.Datos,'$.id_contrato'))=@Origen AND LEFT(JSON_VALUE(n.Datos,'$.fecha_final'),10)<=CONVERT(char(10),@Hasta,126) ORDER BY JSON_VALUE(n.Datos,'$.fecha_inicial') DESC;
   SELECT @Variable=ROUND(ISNULL(SUM(CONVERT(decimal(18,2),JSON_VALUE(x.Datos,'$.total'))),0)/NULLIF((SELECT COUNT(*) FROM @N),0)*2,0) FROM dbo.NmRegistroOrigen x JOIN @N n ON n.Id=CONVERT(int,JSON_VALUE(x.Datos,'$.id_nomina_empleados')) JOIN dbo.NmRegistroOrigen k ON k.Tabla=N'concepto' AND JSON_VALUE(k.Datos,'$.id')=JSON_VALUE(x.Datos,'$.id_concepto') JOIN dbo.NmConcepto c ON c.Id=k.RegistroId AND c.Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11',N'DV66',N'DV68') WHERE x.Tabla=N'nomina_empleados_conceptos';
  END;
 END;
 SET @Aviso=CASE WHEN @Variable IS NULL THEN N'Sin historial de recargos: el promedio variable queda en cero. ' ELSE N'Promedio variable tomado de las últimas quincenas importadas. ' END;SET @Variable=ISNULL(@Variable,0);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_TotalizarPrestacion @Id int
AS
BEGIN
 SET NOCOUNT ON;
 UPDATE e SET Devengos=s.D,Deducciones=s.X,Neto=s.D-s.X FROM dbo.NmPrestacionEmpleado e CROSS APPLY(SELECT ISNULL(SUM(CASE WHEN Naturaleza=N'Devengo' THEN Valor END),0) D,ISNULL(SUM(CASE WHEN Naturaleza=N'Deduccion' THEN Valor END),0) X FROM dbo.NmPrestacionLinea WHERE PrestacionEmpleadoId=e.Id)s WHERE e.PrestacionId=@Id;
 IF EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado WHERE PrestacionId=@Id AND Neto<0) THROW 51022,N'Las deducciones superan el valor reconocido.',1;
 UPDATE p SET Devengos=s.D,Deducciones=s.X,Neto=s.D-s.X FROM dbo.NmPrestacion p CROSS APPLY(SELECT ISNULL(SUM(Devengos),0) D,ISNULL(SUM(Deducciones),0) X FROM dbo.NmPrestacionEmpleado WHERE PrestacionId=p.Id)s WHERE p.Id=@Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CalcularPrestaciones @UsuarioId int,@EmpresaId int,@Tipo nvarchar(20),@Hasta date,@Desde date=NULL,@ContratoId int=NULL,@Causa nvarchar(30)=NULL,@Variable decimal(18,2)=NULL,@DiasVacaciones decimal(9,2)=NULL,@DesdePrima date=NULL,@DesdeCesantias date=NULL,@EsPrueba bit=0,@Soporte nvarchar(1000),@Solicitud uniqueidentifier,@IncluyeDias bit=0
AS
BEGIN
 SET NOCOUNT ON;SET @Variable=ROUND(@Variable,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.prestaciones',N'Crear';
 IF @Tipo IS NULL OR @Tipo NOT IN(N'Prima',N'Cesantias',N'Intereses',N'Retiro') OR @Hasta IS NULL OR @EsPrueba IS NULL OR NULLIF(LTRIM(RTRIM(@Soporte)),N'') IS NULL OR @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Completa tipo, fecha de corte y soporte de la liquidación.',1;
 IF @Tipo=N'Retiro' AND @ContratoId IS NULL THROW 51003,N'Selecciona el contrato que se retira.',1;
 SET @Desde=CASE WHEN @Tipo=N'Retiro' THEN @Hasta ELSE ISNULL(@Desde,CASE WHEN @Tipo=N'Prima' AND MONTH(@Hasta)>6 THEN DATEFROMPARTS(YEAR(@Hasta),7,1) ELSE DATEFROMPARTS(YEAR(@Hasta),1,1) END) END;
 IF @Desde>@Hasta OR DATEDIFF(day,@Desde,@Hasta)>366 THROW 51003,N'Revisa el rango: no puede superar un año.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int=(SELECT Id FROM dbo.NmPrestacion WHERE Solicitud=@Solicitud AND EmpresaId=@EmpresaId AND Tipo=@Tipo AND Hasta=@Hasta);IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) THROW 51003,N'Selecciona una empresa activa.',1;
 DECLARE @Minimo decimal(18,4),@Auxilio decimal(18,4);SELECT @Minimo=SalarioMinimo,@Auxilio=AuxilioTransporte FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Hasta);IF @Minimo IS NULL THROW 51003,N'Faltan los parámetros del año de corte.',1;
 -- Un lapso ya reconocido no se vuelve a liquidar.
 SELECT pe.ContratoId,p.Tipo,pe.Desde,p.Hasta INTO #Previas FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion p ON p.Id=pe.PrestacionId WHERE p.EsPrueba=@EsPrueba AND p.Estado<>N'Anulada';
 SELECT c.Id,c.Inicio,c.Fin,c.TipoSalario INTO #PrestacionContrato FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND (@ContratoId IS NULL OR c.Id=@ContratoId) AND c.Inicio<=@Hasta AND (c.Fin IS NULL OR c.Fin>=@Hasta) AND (@Tipo=N'Retiro' OR c.TipoSalario<>N'Integral')
  AND NOT EXISTS(SELECT 1 FROM #Previas p WHERE p.ContratoId=c.Id AND ((@Tipo<>N'Retiro' AND p.Tipo=@Tipo AND p.Desde<=@Hasta AND p.Hasta>=@Desde) OR (p.Tipo=N'Retiro')));
 IF NOT EXISTS(SELECT 1 FROM #PrestacionContrato) THROW 51003,N'No hay contratos por liquidar: revisa la vigencia, la modalidad salarial o si ese lapso ya tiene una liquidación.',1;
 DECLARE @DiasDetalle nvarchar(max),@AvisoDias nvarchar(1000)=N'';SET @IncluyeDias=CASE WHEN @Tipo=N'Retiro' AND @EsPrueba=0 THEN ISNULL(@IncluyeDias,0) ELSE 0 END;
 IF @IncluyeDias=1 EXEC dbo.usp_Nm_DiasLaborados @UsuarioId,@ContratoId,@Hasta,0,@DiasDetalle OUTPUT,@AvisoDias OUTPUT;
 INSERT dbo.NmPrestacion(EmpresaId,Tipo,Desde,Hasta,Causa,EsPrueba,Estado,Soporte,Creado,UsuarioId,Solicitud,IncluyeDias) VALUES(@EmpresaId,@Tipo,@Desde,@Hasta,CASE WHEN @Tipo=N'Retiro' THEN @Causa END,@EsPrueba,N'Calculada',LTRIM(RTRIM(@Soporte)),SYSDATETIMEOFFSET(),@UsuarioId,@Solicitud,@IncluyeDias);SET @Id=SCOPE_IDENTITY();
 IF @Tipo=N'Retiro'
 BEGIN
  DECLARE @UltPrima date=(SELECT MAX(Hasta) FROM #Previas WHERE ContratoId=@ContratoId AND Tipo=N'Prima'),@UltCes date=(SELECT MAX(Hasta) FROM #Previas WHERE ContratoId=@ContratoId AND Tipo=N'Cesantias'),@UltInt date=(SELECT MAX(Hasta) FROM #Previas WHERE ContratoId=@ContratoId AND Tipo=N'Intereses'),@IniSem date=DATEFROMPARTS(YEAR(@Hasta),CASE WHEN MONTH(@Hasta)>6 THEN 7 ELSE 1 END,1),@IniAnio date=DATEFROMPARTS(YEAR(@Hasta),1,1);
  DECLARE @RegPrima date,@RegCes date;SELECT @RegPrima=UltimaPrima,@RegCes=UltimaCesantia FROM dbo.NmContratoFechas WHERE ContratoId=@ContratoId;
  IF @DesdePrima IS NULL AND @UltPrima>=@IniSem AND @UltPrima<@Hasta AND @UltPrima>ISNULL(@RegPrima,'19000101') SET @DesdePrima=DATEADD(day,1,@UltPrima);
  IF @DesdeCesantias IS NULL AND @UltCes>=@IniAnio AND @UltCes<@Hasta AND @UltCes>ISNULL(@RegCes,'19000101') SET @DesdeCesantias=DATEADD(day,1,@UltCes);
  CREATE TABLE #RetiroCab(Salario decimal(18,4),Variable decimal(18,2),Transporte decimal(18,4),DesdePrima date,DesdeCesantias date,DiasTotal int,Avisos nvarchar(2000));
  CREATE TABLE #RetiroLin(Orden int,Concepto nvarchar(150),Base decimal(18,2),Dias decimal(9,2),Formula nvarchar(300),Valor decimal(18,2));
  EXEC dbo.usp_Nm_SimularRetiro @UsuarioId,@ContratoId,@Hasta,@Causa,@Variable,@DiasVacaciones,@DesdePrima,@DesdeCesantias,@EnTabla=1;
  IF @UltPrima>=@Hasta DELETE #RetiroLin WHERE Orden=1;IF @UltCes>=@Hasta DELETE #RetiroLin WHERE Orden=2;IF @UltInt>=@Hasta DELETE #RetiroLin WHERE Orden=3;
  INSERT dbo.NmPrestacionEmpleado(PrestacionId,ContratoId,Identificacion,Nombre,Contrato,CentroCostoId,Salario,Variable,Transporte,Base,Desde,Dias,Avisos,FinAnterior)
  SELECT @Id,c.Id,e.Identificacion,e.Nombres+N' '+e.Apellidos,c.Numero,c.CentroCostoId,r.Salario,r.Variable,r.Transporte,r.Salario+r.Variable+r.Transporte,c.Inicio,r.DiasTotal,LEFT(r.Avisos+@AvisoDias+CASE WHEN o.Saldo>0 THEN N'Tiene obligaciones pendientes por $ '+FORMAT(o.Saldo,N'N0',N'es-CO')+N': registra solo los descuentos autorizados. ' ELSE N'' END,2000),c.Fin
  FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId CROSS JOIN #RetiroCab r OUTER APPLY(SELECT SUM(b.Capital-ISNULL(ab.V,0)) Saldo FROM dbo.NmObligacion b OUTER APPLY(SELECT SUM(Valor) V FROM dbo.NmAbonoObligacion WHERE ObligacionId=b.Id)ab WHERE b.ContratoId=c.Id AND b.Activa=1)o WHERE c.Id=@ContratoId;
  INSERT dbo.NmPrestacionLinea(PrestacionEmpleadoId,ConceptoId,Orden,Concepto,Naturaleza,Saldo,Base,Dias,Formula,Valor)
  SELECT pe.Id,c.Id,l.Orden,l.Concepto,N'Devengo',k.Saldo,l.Base,l.Dias,l.Formula,l.Valor FROM #RetiroLin l JOIN(VALUES(1,N'PR-PRIMA',N'Prima'),(2,N'PR-CESANTIAS',N'Cesantias'),(3,N'PR-INTCES',N'InteresesCesantias'),(4,N'PR-VACACIONES',N'VacacionesDias'),(5,N'DV32',NULL))k(Orden,Codigo,Saldo) ON k.Orden=l.Orden JOIN dbo.NmConcepto c ON c.Codigo=k.Codigo JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=@Id WHERE l.Valor>0;
  IF @IncluyeDias=1
  BEGIN
   INSERT dbo.NmPrestacionDias(PrestacionId,Inicio,Fin,ConceptoId,Naturaleza,Metodo,Base,Cantidad,Factor,Valor) SELECT @Id,Inicio,Fin,ConceptoId,Naturaleza,Metodo,Base,ISNULL(Cantidad,0),Factor,Valor FROM OPENJSON(@DiasDetalle) WITH(Inicio date,Fin date,ConceptoId int,Naturaleza nvarchar(20),Metodo nvarchar(40),Base decimal(18,4),Cantidad decimal(18,4),Factor decimal(18,6),Valor decimal(18,2));
   INSERT dbo.NmPrestacionLinea(PrestacionEmpleadoId,ConceptoId,Orden,Concepto,Naturaleza,Base,Dias,Formula,Valor) SELECT pe.Id,d.ConceptoId,d.Orden,d.Concepto,d.Naturaleza,d.Base,d.Dias,d.Formula,d.Valor FROM dbo.fn_Nm_LineasDias(@DiasDetalle) d JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=@Id ORDER BY d.Orden,d.Codigo;
  END;
 END
 ELSE
 BEGIN
  DECLARE @C int,@Ini date,@V decimal(18,2),@Av nvarchar(300),@Q int=CASE WHEN @Tipo=N'Prima' THEN 12 ELSE 24 END;CREATE TABLE #V(ContratoId int PRIMARY KEY,Variable decimal(18,2),Aviso nvarchar(300));
  DECLARE k CURSOR LOCAL FAST_FORWARD FOR SELECT Id FROM #PrestacionContrato;OPEN k;FETCH NEXT FROM k INTO @C;
  WHILE @@FETCH_STATUS=0 BEGIN IF @Variable IS NOT NULL AND @ContratoId IS NOT NULL SELECT @V=@Variable,@Av=N'Promedio variable registrado por el responsable. ';ELSE EXEC dbo.usp_Nm_VariableInterno @C,@Desde,@Hasta,@Q,@EsPrueba,@V OUTPUT,@Av OUTPUT;INSERT #V VALUES(@C,@V,@Av);FETCH NEXT FROM k INTO @C;END;CLOSE k;DEALLOCATE k;
  INSERT dbo.NmPrestacionEmpleado(PrestacionId,ContratoId,Identificacion,Nombre,Contrato,CentroCostoId,Salario,Variable,Transporte,Base,Desde,Dias,Avisos)
  SELECT @Id,c.Id,e.Identificacion,e.Nombres+N' '+e.Apellidos,c.Numero,c.CentroCostoId,s.Salario,v.Variable,t.Transporte,s.Salario+v.Variable+t.Transporte,d.Desde,d.Dias,
   v.Aviso+CASE WHEN a.Dias>0 THEN CONCAT(N'Descuenta ',a.Dias,N' días de suspensión o licencia no remunerada. ') ELSE N'' END+CASE WHEN EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia g WHERE g.ContratoId=c.Id AND g.Desde>DATEADD(month,-3,@Hasta) AND g.Desde>c.Inicio) THEN N'El salario cambió en los últimos tres meses: revisa si corresponde promediar la base. ' ELSE N'' END
  FROM #PrestacionContrato x JOIN dbo.NmContrato c ON c.Id=x.Id JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN #V v ON v.ContratoId=c.Id
  OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia g WHERE g.ContratoId=c.Id AND g.Desde<=@Hasta ORDER BY g.Desde DESC)g CROSS APPLY(SELECT COALESCE(g.Salario,c.Salario) Salario)s
  CROSS APPLY(SELECT CASE WHEN s.Salario+v.Variable<=2*@Minimo THEN @Auxilio ELSE 0 END Transporte)t CROSS APPLY(SELECT CASE WHEN c.Inicio>@Desde THEN c.Inicio ELSE @Desde END Desde)i
  OUTER APPLY(SELECT ISNULL(SUM(y.D),0) Dias FROM(SELECT dbo.fn_Nm_Dias30(CASE WHEN u.Inicio>i.Desde THEN u.Inicio ELSE i.Desde END,CASE WHEN u.Fin<@Hasta THEN u.Fin ELSE @Hasta END) D FROM dbo.fn_Nm_Ausencias('20200101',@Hasta) u WHERE @Tipo<>N'Prima' AND u.ContratoId=c.Id AND u.Estado=N'Registrada' AND u.Tipo IN(N'LicenciaNoRemunerada',N'Suspension') AND u.Inicio<=@Hasta AND u.Fin>=i.Desde)y)a
  CROSS APPLY(SELECT i.Desde,dbo.fn_Nm_Dias30(i.Desde,@Hasta)-a.Dias Dias)d;
  INSERT dbo.NmPrestacionLinea(PrestacionEmpleadoId,ConceptoId,Orden,Concepto,Naturaleza,Saldo,Base,Dias,Formula,Valor)
  SELECT pe.Id,c.Id,1,CASE @Tipo WHEN N'Prima' THEN N'Prima de servicios' WHEN N'Cesantias' THEN N'Cesantías' ELSE N'Intereses sobre cesantías' END,N'Devengo',CASE @Tipo WHEN N'Intereses' THEN N'InteresesCesantias' ELSE @Tipo END,CASE WHEN @Tipo=N'Intereses' THEN ROUND(pe.Base*pe.Dias/360,0) ELSE pe.Base END,pe.Dias,CASE WHEN @Tipo=N'Intereses' THEN N'Cesantías × días × 12 % / 360' ELSE N'Base × días / 360' END,CASE WHEN @Tipo=N'Intereses' THEN ROUND(ROUND(pe.Base*pe.Dias/360,0)*pe.Dias*0.12/360,0) ELSE ROUND(pe.Base*pe.Dias/360,0) END
  FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmConcepto c ON c.Codigo=CASE @Tipo WHEN N'Prima' THEN N'PR-PRIMA' WHEN N'Cesantias' THEN N'PR-CESANTIAS' ELSE N'PR-INTCES' END WHERE pe.PrestacionId=@Id;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId=@Id) THROW 51003,N'No resultaron valores por reconocer.',1;
 UPDATE l SET Provisionado=ISNULL((SELECT SUM(m.Valor) FROM dbo.NmMovimientoSaldo m WHERE m.ContratoId=e.ContratoId AND m.Tipo=l.Saldo AND (@Tipo=N'Retiro' OR m.Fecha<=@Hasta)),0) FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId=@Id AND l.Saldo<>N'VacacionesDias';
 EXEC dbo.usp_Nm_TotalizarPrestacion @Id;
 IF @Tipo=N'Retiro' EXEC dbo.usp_Nm_CerrarContrato @UsuarioId,@Id,@Soporte;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPrestacion',@Id,N'Calcular',(SELECT p.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Soporte FROM dbo.NmPrestacion p WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Cambia la base revisada de una persona o registra un descuento autorizado mientras el documento está calculado.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AjustarPrestacion @UsuarioId int,@EmpleadoId int,@Version binary(8),@Base decimal(18,2)=NULL,@ConceptoId int=NULL,@Valor decimal(18,2)=NULL,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET @Base=ROUND(@Base,0);SET @Valor=ROUND(@Valor,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.prestaciones',N'Editar';
 IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL OR (@Base IS NULL AND @ConceptoId IS NULL) OR @Base<=0 OR (@ConceptoId IS NOT NULL AND ISNULL(@Valor,-1)<0) THROW 51003,N'Registra la base revisada o el descuento autorizado, con su soporte.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int,@Tipo nvarchar(20),@Antes nvarchar(max);SELECT @Id=p.Id,@Tipo=p.Tipo,@Antes=(SELECT x.*,JSON_QUERY((SELECT * FROM dbo.NmPrestacionLinea WHERE PrestacionEmpleadoId=x.Id FOR JSON PATH)) Lineas FROM dbo.NmPrestacionEmpleado x WHERE x.Id=@EmpleadoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmPrestacionEmpleado e JOIN dbo.NmPrestacion p ON p.Id=e.PrestacionId WHERE e.Id=@EmpleadoId AND p.Version=@Version AND p.Estado=N'Calculada';
 IF @Id IS NULL THROW 51005,N'La liquidación cambió o ya no admite ajustes. Recarga la página.',1;
 IF @Base IS NOT NULL
 BEGIN
  IF @Tipo=N'Retiro' THROW 51003,N'En un retiro cambia el promedio, los días o las fechas y vuelve a calcular.',1;
  UPDATE dbo.NmPrestacionEmpleado SET Base=@Base,Avisos=LEFT(Avisos+N'Base revisada por el responsable. ',2000) WHERE Id=@EmpleadoId;
  UPDATE dbo.NmPrestacionLinea SET Base=CASE WHEN @Tipo=N'Intereses' THEN ROUND(@Base*Dias/360,0) ELSE @Base END,Valor=CASE WHEN @Tipo=N'Intereses' THEN ROUND(ROUND(@Base*Dias/360,0)*Dias*0.12/360,0) ELSE ROUND(@Base*Dias/360,0) END WHERE PrestacionEmpleadoId=@EmpleadoId AND Naturaleza=N'Devengo';
 END;
 IF @ConceptoId IS NOT NULL
 BEGIN
  IF @Tipo=N'Cesantias' THROW 51003,N'La consignación de cesantías al fondo no admite descuentos aquí.',1;
  DECLARE @Nombre nvarchar(150)=(SELECT Nombre FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Deduccion' AND Activo=1);IF @Nombre IS NULL THROW 51003,N'Selecciona un concepto activo de deducción.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmPrestacionLinea WHERE PrestacionEmpleadoId=@EmpleadoId AND ConceptoId=@ConceptoId AND Orden=40) THROW 51003,N'Ese descuento ya viene de los días laborados. Para cambiarlo, revierte la liquidación, corrige el valor en Captura de novedades y vuelve a liquidar.',1;
  DELETE dbo.NmPrestacionLinea WHERE PrestacionEmpleadoId=@EmpleadoId AND Naturaleza=N'Deduccion' AND ConceptoId=@ConceptoId;
  IF @Valor>0 INSERT dbo.NmPrestacionLinea(PrestacionEmpleadoId,ConceptoId,Orden,Concepto,Naturaleza,Base,Dias,Formula,Valor) VALUES(@EmpleadoId,@ConceptoId,50,@Nombre,N'Deduccion',@Valor,0,LEFT(@Motivo,300),@Valor);
 END;
 EXEC dbo.usp_Nm_TotalizarPrestacion @Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPrestacion',@Id,N'Ajustar',@Antes,@Motivo);
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AccionPrestacion @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.prestaciones',N'Aprobar';
 IF @Accion IS NULL OR @Accion NOT IN(N'Aprobar',N'Anular') OR NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51003,N'Selecciona la actuación y registra su motivo.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Tipo nvarchar(20),@Hasta date,@Estado nvarchar(20),@Prueba bit,@Antes nvarchar(max),@Ref nvarchar(100)=CONCAT(N'PRESTACION-',@Id),@Neto nvarchar(30),@Falta nvarchar(1500);
 SELECT @Empresa=EmpresaId,@Tipo=Tipo,@Hasta=Hasta,@Estado=Estado,@Prueba=EsPrueba,@Antes=(SELECT p.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmPrestacion p WHERE Id=@Id AND Version=@Version;
 IF @Empresa IS NULL THROW 51005,N'La liquidación cambió o no existe. Recarga la página.',1;
 IF NOT(@Accion=N'Aprobar' AND @Estado=N'Calculada') AND NOT(@Accion=N'Anular' AND @Estado IN(N'Calculada',N'Aprobada')) THROW 51007,N'La liquidación no admite esta actuación en su estado actual.',1;
 IF @Accion=N'Aprobar' AND @Prueba=0
 BEGIN
  IF @Tipo=N'Retiro' AND EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmContrato c ON c.Id=pe.ContratoId WHERE pe.PrestacionId=@Id AND NOT((ISNULL(c.RetiroId,0)=@Id AND c.Activo=0 AND ISNULL(c.Fin,'99991231')=@Hasta) OR (ISNULL(c.RetiroId,0)=0 AND c.Activo=1 AND ISNULL(c.Fin,'99991231')=ISNULL(pe.FinAnterior,'99991231')))) THROW 51007,N'El contrato cambió desde el cálculo. Revierte esta liquidación y vuelve a calcular.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmLiquidacionEmpleado le ON le.ContratoId=pe.ContratoId JOIN dbo.NmLiquidacion l ON l.Id=le.LiquidacionId AND l.EsPrueba=0 AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId AND p.Inicio>@Hasta WHERE pe.PrestacionId=@Id AND @Tipo=N'Retiro') THROW 51007,N'El contrato tiene liquidaciones posteriores a la fecha de retiro.',1;
  -- Saldos vigentes al corte: el pasivo se cancela por lo provisionado y la diferencia va al gasto.
  UPDATE l SET Provisionado=ISNULL((SELECT SUM(m.Valor) FROM dbo.NmMovimientoSaldo m WHERE m.ContratoId=e.ContratoId AND m.Tipo=l.Saldo AND (@Tipo=N'Retiro' OR m.Fecha<=@Hasta)),0) FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId=@Id AND l.Saldo<>N'VacacionesDias';
  SELECT @Neto=CuentaCredito FROM dbo.NmMapaContable WHERE EmpresaId=@Empresa AND Clave=0;IF @Neto IS NULL AND @Tipo<>N'Cesantias' THROW 51003,N'Configura la cuenta de netos por pagar para esta empresa.',1;
  SELECT l.Id,l.Orden,l.Concepto,l.Naturaleza,l.Saldo,l.Valor,ISNULL(l.Provisionado,0) Prov,e.Identificacion,e.CentroCostoId,c.Codigo,COALESCE(x.CuentaDebito,m.CuentaDebito) Gasto,m.CuentaCredito Pasivo,
   CASE ISNULL(m.TerceroCredito,N'Empleado') WHEN N'Fijo' THEN m.TerceroFijo WHEN N'Empresa' THEN dbo.fn_Nm_NitBase(em.Nit) WHEN N'Eps' THEN dbo.fn_Nm_NitBase(ke.Nit) WHEN N'Pension' THEN dbo.fn_Nm_NitBase(kp.Nit) ELSE e.Identificacion END Tercero,dbo.fn_Nm_NitBase(kc.Nit) Fondo
  INTO #L FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId JOIN dbo.NmConcepto c ON c.Id=l.ConceptoId JOIN dbo.NmContrato k ON k.Id=e.ContratoId JOIN dbo.vw_Nm_Empresa em ON em.Id=@Empresa LEFT JOIN dbo.NmMapaContable m ON m.EmpresaId=@Empresa AND m.ConceptoId=l.ConceptoId LEFT JOIN dbo.NmMapaContableCentro x ON x.MapaId=m.Id AND x.CentroCostoId=e.CentroCostoId LEFT JOIN dbo.NmCatalogo kc ON kc.Id=k.CesantiasId LEFT JOIN dbo.NmCatalogo ke ON ke.Id=k.EpsId LEFT JOIN dbo.NmCatalogo kp ON kp.Id=k.PensionId WHERE e.PrestacionId=@Id AND l.Valor>0;
  SELECT @Falta=STRING_AGG(CONVERT(nvarchar(max),N),N', ') FROM(SELECT DISTINCT Codigo+N' '+Concepto N FROM #L WHERE (Naturaleza=N'Deduccion' AND Pasivo IS NULL) OR (Naturaleza=N'Devengo' AND ((Saldo IS NOT NULL AND Pasivo IS NULL) OR ((Saldo IS NULL OR (Saldo<>N'VacacionesDias' AND Valor<>Prov)) AND Gasto IS NULL))))f;
  IF @Falta IS NOT NULL BEGIN SET @Falta=LEFT(N'Faltan cuentas contables para: '+@Falta,1400)+N'.';THROW 51003,@Falta,1;END;
  IF @Tipo=N'Cesantias' AND EXISTS(SELECT 1 FROM #L WHERE Fondo IS NULL) THROW 51003,N'Hay contratos sin fondo de cesantías o fondos sin NIT. Complétalos en Contratos y Catálogos.',1;
  IF EXISTS(SELECT 1 FROM #L WHERE Naturaleza=N'Deduccion' AND Tercero IS NULL) THROW 51003,N'Registra el NIT de la entidad que recibe el descuento.',1;
  INSERT dbo.NmDocumentoAsiento(Origen,OrigenId,Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito)
  SELECT N'Prestacion',@Id,Cuenta,Tercero,CentroCostoId,LEFT(Texto,200),CASE WHEN V>0 THEN V ELSE 0 END,CASE WHEN V<0 THEN -V ELSE 0 END FROM(
   SELECT Id,1 O,Pasivo Cuenta,Identificacion Tercero,CentroCostoId,Concepto Texto,CASE WHEN Saldo=N'VacacionesDias' THEN Valor ELSE Prov END V FROM #L WHERE Naturaleza=N'Devengo' AND Saldo IS NOT NULL
   UNION ALL SELECT Id,2,Gasto,Identificacion,CentroCostoId,CASE WHEN Saldo IS NULL THEN Concepto ELSE Concepto+N' · diferencia frente a lo provisionado' END,CASE WHEN Saldo IS NULL THEN Valor ELSE Valor-Prov END FROM #L WHERE Naturaleza=N'Devengo' AND ISNULL(Saldo,N'')<>N'VacacionesDias'
   UNION ALL SELECT Id,3,Pasivo,Tercero,CentroCostoId,Concepto,-Valor FROM #L WHERE Naturaleza=N'Deduccion'
   UNION ALL SELECT Id,4,Pasivo,Fondo,CentroCostoId,N'Cesantías por consignar al fondo',-Valor FROM #L WHERE @Tipo=N'Cesantias'
   UNION ALL SELECT 2147483647,5,@Neto,Identificacion,CentroCostoId,N'Neto por pagar',-Neto FROM dbo.NmPrestacionEmpleado WHERE PrestacionId=@Id AND @Tipo<>N'Cesantias')q WHERE V<>0 ORDER BY Id,O;
  IF (SELECT SUM(Debito)-SUM(Credito) FROM dbo.NmDocumentoAsiento WHERE Origen=N'Prestacion' AND OrigenId=@Id)<>0 THROW 51024,N'El asiento no está balanceado. No se aprobó la liquidación.',1;
  INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,UsuarioId,Solicitud)
  SELECT e.ContratoId,l.Saldo,CASE WHEN @Tipo=N'Retiro' AND s.Ultima>@Hasta THEN s.Ultima ELSE @Hasta END,-s.Valor,@Ref,@Motivo,N'Prestacion',@UsuarioId,NEWID() FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId CROSS APPLY(SELECT SUM(m.Valor) Valor,MAX(m.Fecha) Ultima FROM dbo.NmMovimientoSaldo m WHERE m.ContratoId=e.ContratoId AND m.Tipo=l.Saldo AND (@Tipo=N'Retiro' OR m.Fecha<=@Hasta))s WHERE e.PrestacionId=@Id AND l.Saldo IS NOT NULL AND s.Valor>0;
  IF @Tipo=N'Retiro'
  BEGIN
   EXEC dbo.usp_Nm_CerrarContrato @UsuarioId,@Id,@Motivo;-- Solo actúa si se calculó antes de que el registro cerrara el contrato.
   -- Indica si el sueldo final ya se liquidó; si no, lo marca la aprobación de ese periodo.
   UPDATE pe SET CierraContrato=1 FROM dbo.NmPrestacionEmpleado pe WHERE pe.PrestacionId=@Id AND EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado le JOIN dbo.NmLiquidacion l ON l.Id=le.LiquidacionId AND l.EsPrueba=0 AND l.Estado IN(N'Aprobada',N'Cerrada') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId AND @Hasta BETWEEN p.Inicio AND p.Fin WHERE le.ContratoId=pe.ContratoId);
  END;
 END;
 IF @Accion=N'Anular' AND @Tipo=N'Retiro' AND @Prueba=0
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.NmPago WHERE Origen=N'Prestacion' AND OrigenId=@Id AND Estado=N'Pagado') THROW 51007,N'Esta liquidación ya se pagó. Anula primero el pago en Pagos y luego revierte la liquidación.',1;
  -- Un pago solo preparado no movió dinero: se anula junto con la liquidación.
  DECLARE @Pagos TABLE(Id int PRIMARY KEY,Antes nvarchar(max));INSERT @Pagos SELECT g.Id,(SELECT g.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmPago g WHERE g.Origen=N'Prestacion' AND g.OrigenId=@Id AND g.Estado=N'Preparado';
  UPDATE g SET Estado=N'Anulado',Anulado=SYSDATETIMEOFFSET(),Motivo=@Motivo FROM dbo.NmPago g JOIN @Pagos x ON x.Id=g.Id;
  INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPago',g.Id,N'Anular',x.Antes,(SELECT g.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo FROM dbo.NmPago g JOIN @Pagos x ON x.Id=g.Id;
  EXEC dbo.usp_Nm_RestaurarContrato @UsuarioId,@Id,@Motivo;
 END;
 IF @Accion=N'Anular' AND @Estado=N'Aprobada' AND @Prueba=0
 BEGIN
  EXEC dbo.usp_Nm_ExigirSinPagos N'Prestacion',@Id;
  INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,ReversaDeId,UsuarioId,Solicitud) SELECT m.ContratoId,m.Tipo,m.Fecha,-m.Valor,CONCAT(N'REV-',@Ref),@Motivo,N'Prestacion',m.Id,@UsuarioId,NEWID() FROM dbo.NmMovimientoSaldo m WHERE m.Origen=N'Prestacion' AND m.Referencia=@Ref;
 END;
 IF @Prueba=0 AND EXISTS(SELECT 1 FROM(SELECT SUM(m.Valor) OVER(PARTITION BY m.ContratoId,m.Tipo ORDER BY m.Fecha,m.Id ROWS UNBOUNDED PRECEDING) Saldo FROM dbo.NmMovimientoSaldo m JOIN dbo.NmPrestacionEmpleado pe ON pe.PrestacionId=@Id AND pe.ContratoId=m.ContratoId)s WHERE s.Saldo<0) THROW 51023,N'La actuación dejaría saldos negativos en una fecha posterior. Revisa los movimientos de saldos.',1;
 UPDATE dbo.NmPrestacion SET Estado=CASE @Accion WHEN N'Aprobar' THEN N'Aprobada' ELSE N'Anulada' END,Aprobado=CASE WHEN @Accion=N'Aprobar' THEN SYSDATETIMEOFFSET() ELSE Aprobado END,Anulado=CASE WHEN @Accion=N'Anular' THEN SYSDATETIMEOFFSET() END,Motivo=@Motivo WHERE Id=@Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPrestacion',@Id,@Accion,@Antes,(SELECT p.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo FROM dbo.NmPrestacion p WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarPrestaciones @UsuarioId int,@Id int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.prestaciones';
 IF @Id IS NOT NULL
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmPrestacion WHERE Id=@Id) THROW 51004,N'Liquidación de prestaciones no encontrada.',1;
  SELECT p.*,e.Nombre Empresa,e.Nit,e.Direccion,e.Telefono,e.Correo,n.Logo,n.ColorPrimario FROM dbo.NmPrestacion p JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId LEFT JOIN dbo.NavInstitucion n ON n.Id=e.InstitucionId WHERE p.Id=@Id;
  SELECT e.*,g.Nombre Cargo,c.Inicio Ingreso,k.Nombre Fondo,m.TipoIdentificacion,ba.Nombre Banco,c.TipoCuenta,c.Cuenta,pg.Estado PagoEstado,pg.Fecha PagoFecha,pg.Referencia PagoReferencia FROM dbo.NmPrestacionEmpleado e JOIN dbo.NmContrato c ON c.Id=e.ContratoId JOIN dbo.NmEmpleado m ON m.Id=c.EmpleadoId JOIN dbo.NmCatalogo g ON g.Id=c.CargoId LEFT JOIN dbo.NmCatalogo k ON k.Id=c.CesantiasId LEFT JOIN dbo.NmCatalogo ba ON ba.Id=c.BancoId
  OUTER APPLY(SELECT TOP(1) g.Estado,g.Fecha,g.Referencia FROM dbo.NmPagoDetalle d JOIN dbo.NmPago g ON g.Id=d.PagoId WHERE g.Origen=N'Prestacion' AND g.OrigenId=e.PrestacionId AND g.Estado<>N'Anulado' AND d.ContratoId=e.ContratoId ORDER BY g.Id DESC)pg WHERE e.PrestacionId=@Id ORDER BY e.Nombre;
  SELECT l.* FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId=@Id ORDER BY l.PrestacionEmpleadoId,l.Orden,l.Id;
  SELECT d.Cuenta,d.Identificacion,k.Codigo+N' · '+k.Nombre Centro,d.Descripcion,d.Debito,d.Credito FROM dbo.NmDocumentoAsiento d LEFT JOIN dbo.NmCatalogo k ON k.Id=d.CentroCostoId WHERE d.Origen=N'Prestacion' AND d.OrigenId=@Id ORDER BY d.Id;
  SELECT Id,Codigo,Nombre FROM dbo.NmConcepto WHERE Activo=1 AND Naturaleza=N'Deduccion' ORDER BY Codigo;
  SELECT e.Identificacion,e.Nombre,e.Contrato,l.Concepto,l.Naturaleza,l.Base,l.Dias,l.Formula,l.Valor,l.Provisionado FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId=@Id ORDER BY e.Nombre,l.Orden,l.Id;RETURN;
 END;
 SELECT TOP(500) p.Id,p.Tipo,p.Desde,p.Hasta,p.Estado,p.EsPrueba,p.Neto,p.Version,(SELECT COUNT(*) FROM dbo.NmPrestacionEmpleado WHERE PrestacionId=p.Id) Personas,(SELECT MAX(Nombre) FROM dbo.NmPrestacionEmpleado WHERE PrestacionId=p.Id) Persona FROM dbo.NmPrestacion p ORDER BY p.Id DESC;
 SELECT e.Id,e.Nombre FROM dbo.vw_Nm_Empresa e WHERE e.Activa=1 ORDER BY e.Nombre;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Empleado FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.Activo=1 AND e.Activo=1 ORDER BY e.Apellidos,e.Nombres;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PrepararPago @UsuarioId int,@Origen nvarchar(20),@OrigenId int,@Forma nvarchar(20),@Fecha date,@CuentaBanco nvarchar(30),@Soporte nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.pagos',N'Crear';SET @CuentaBanco=NULLIF(LTRIM(RTRIM(@CuentaBanco)),N'');
 IF @Origen IS NULL OR @Origen NOT IN(N'Liquidacion',N'Prestacion') OR @Forma IS NULL OR @Forma NOT IN(N'Todos',N'ConCuenta',N'SinCuenta') OR @Fecha IS NULL OR @CuentaBanco IS NULL OR NULLIF(LTRIM(RTRIM(@Soporte)),N'') IS NULL OR @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Completa el resultado por pagar, la fecha, la cuenta bancaria y el soporte.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int=(SELECT Id FROM dbo.NmPago WHERE Solicitud=@Solicitud AND Origen=@Origen AND OrigenId=@OrigenId),@Empresa int,@Detalle nvarchar(200),@Corte date;IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 CREATE TABLE #P(ContratoId int,CentroCostoId int,Beneficiario nvarchar(20),Identificacion nvarchar(30),Nombre nvarchar(250),Valor decimal(18,2),Fondo int NULL);
 IF @Origen=N'Liquidacion'
 BEGIN
  SELECT @Empresa=p.EmpresaId,@Detalle=N'nómina '+p.Codigo,@Corte=p.Fin FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@OrigenId AND l.EsPrueba=0 AND l.Estado IN(N'Aprobada',N'Cerrada');
  INSERT #P SELECT e.ContratoId,CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')),N'Empleado',e.Identificacion,e.Nombre,e.Neto,NULL FROM dbo.NmLiquidacionEmpleado e WHERE e.LiquidacionId=@OrigenId AND e.Neto>0;
 END
 ELSE
 BEGIN
  SELECT @Empresa=p.EmpresaId,@Detalle=CASE p.Tipo WHEN N'Prima' THEN N'prima de servicios' WHEN N'Cesantias' THEN N'cesantías al fondo' WHEN N'Intereses' THEN N'intereses de cesantías' ELSE N'liquidación definitiva' END+N' al '+CONVERT(char(10),p.Hasta,103),@Corte=p.Hasta FROM dbo.NmPrestacion p WHERE p.Id=@OrigenId AND p.EsPrueba=0 AND p.Estado=N'Aprobada';
  INSERT #P SELECT e.ContratoId,e.CentroCostoId,CASE WHEN p.Tipo=N'Cesantias' THEN N'Fondo' ELSE N'Empleado' END,CASE WHEN p.Tipo=N'Cesantias' THEN dbo.fn_Nm_NitBase(k.Nit) ELSE e.Identificacion END,CASE WHEN p.Tipo=N'Cesantias' THEN LEFT(k.Nombre+N' · '+e.Nombre,250) ELSE e.Nombre END,e.Neto,CASE WHEN p.Tipo=N'Cesantias' THEN k.Id END FROM dbo.NmPrestacionEmpleado e JOIN dbo.NmPrestacion p ON p.Id=e.PrestacionId JOIN dbo.NmContrato c ON c.Id=e.ContratoId LEFT JOIN dbo.NmCatalogo k ON k.Id=c.CesantiasId WHERE p.Id=@OrigenId AND e.Neto>0;
 END;
 IF @Empresa IS NULL THROW 51007,N'Solo se paga un resultado oficial aprobado o cerrado.',1;
 DELETE x FROM #P x WHERE EXISTS(SELECT 1 FROM dbo.NmPagoDetalle d JOIN dbo.NmPago g ON g.Id=d.PagoId WHERE g.Origen=@Origen AND g.OrigenId=@OrigenId AND g.Estado<>N'Anulado' AND d.ContratoId=x.ContratoId);
 IF @Forma<>N'Todos' DELETE x FROM #P x JOIN dbo.NmContrato c ON c.Id=x.ContratoId WHERE x.Beneficiario=N'Empleado' AND CASE WHEN c.BancoId IS NOT NULL AND NULLIF(LTRIM(RTRIM(c.Cuenta)),N'') IS NOT NULL THEN N'ConCuenta' ELSE N'SinCuenta' END<>@Forma;
 IF NOT EXISTS(SELECT 1 FROM #P) THROW 51003,N'No quedan personas por pagar con esa forma de pago.',1;
 IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1
 BEGIN
  DECLARE @Existe bit=0;EXEC sys.sp_executesql N'IF EXISTS(SELECT 1 FROM SigavContabilidad.dbo.CnCuenta WHERE Codigo=@C AND Activo=1 AND Detalle=1 AND Tipo IN(N''Banco'',N''Caja'')) SET @E=1;',N'@C nvarchar(30),@E bit OUTPUT',@CuentaBanco,@Existe OUTPUT;
  IF @Existe=0 THROW 51003,N'La cuenta de pago debe ser una cuenta de caja o banco activa en Contabilidad.',1;
 END;
 INSERT dbo.NmPago(EmpresaId,Origen,OrigenId,Detalle,Forma,Fecha,CuentaBanco,Total,Personas,Estado,Soporte,Creado,UsuarioId,Solicitud) SELECT @Empresa,@Origen,@OrigenId,@Detalle,@Forma,@Fecha,@CuentaBanco,SUM(Valor),COUNT(*),N'Preparado',LTRIM(RTRIM(@Soporte)),SYSDATETIMEOFFSET(),@UsuarioId,@Solicitud FROM #P;SET @Id=SCOPE_IDENTITY();
 INSERT dbo.NmPagoDetalle(PagoId,ContratoId,CentroCostoId,Beneficiario,Identificacion,Nombre,Banco,TipoCuenta,Cuenta,Medio,Valor)
 SELECT @Id,x.ContratoId,x.CentroCostoId,x.Beneficiario,x.Identificacion,x.Nombre,CASE WHEN x.Fondo IS NULL THEN b.Nombre END,CASE WHEN x.Fondo IS NULL THEN c.TipoCuenta END,CASE WHEN x.Fondo IS NULL THEN c.Cuenta END,CASE WHEN x.Fondo IS NULL THEN m.Nombre ELSE N'Consignación al fondo' END,x.Valor FROM #P x JOIN dbo.NmContrato c ON c.Id=x.ContratoId LEFT JOIN dbo.NmCatalogo b ON b.Id=c.BancoId LEFT JOIN dbo.NmCatalogo m ON m.Id=c.MedioPagoId;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPago',@Id,N'Preparar',(SELECT g.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Soporte FROM dbo.NmPago g WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Registra que el banco confirmó el pago. SIGAV no transfiere dinero.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AccionPago @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Fecha date=NULL,@Referencia nvarchar(60)=NULL,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.pagos',N'Aprobar';
 IF @Accion IS NULL OR @Accion NOT IN(N'Pagar',N'Anular') OR NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51003,N'Selecciona la actuación y registra su soporte.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Estado nvarchar(20),@Banco nvarchar(30),@Total decimal(18,2),@Detalle nvarchar(200),@Antes nvarchar(max),@Neto nvarchar(30),@Pasivo nvarchar(30),@Nit nvarchar(30);
 SELECT @Empresa=EmpresaId,@Estado=Estado,@Banco=CuentaBanco,@Total=Total,@Detalle=Detalle,@Antes=(SELECT g.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmPago g WHERE Id=@Id AND Version=@Version;
 IF @Empresa IS NULL THROW 51005,N'El pago cambió o no existe. Recarga la página.',1;
 IF @Accion=N'Pagar'
 BEGIN
  IF @Estado<>N'Preparado' THROW 51007,N'Solo se confirma un pago preparado.',1;
  IF @Fecha IS NULL OR @Fecha>CONVERT(date,DATEADD(day,1,SYSDATETIME())) OR NULLIF(LTRIM(RTRIM(@Referencia)),N'') IS NULL THROW 51003,N'Indica la fecha real y la referencia del banco.',1;
  SELECT @Neto=CuentaCredito FROM dbo.NmMapaContable WHERE EmpresaId=@Empresa AND Clave=0;SELECT @Pasivo=m.CuentaCredito FROM dbo.NmMapaContable m JOIN dbo.NmConcepto c ON c.Id=m.ConceptoId WHERE m.EmpresaId=@Empresa AND c.Codigo=N'PR-CESANTIAS';SELECT @Nit=dbo.fn_Nm_NitBase(Nit) FROM dbo.vw_Nm_Empresa WHERE Id=@Empresa;
  IF EXISTS(SELECT 1 FROM dbo.NmPagoDetalle WHERE PagoId=@Id AND CASE Beneficiario WHEN N'Fondo' THEN @Pasivo ELSE @Neto END IS NULL) THROW 51003,N'Configura la cuenta por pagar antes de confirmar el pago.',1;
  INSERT dbo.NmDocumentoAsiento(Origen,OrigenId,Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito) SELECT N'Pago',@Id,CASE Beneficiario WHEN N'Fondo' THEN @Pasivo ELSE @Neto END,Identificacion,CentroCostoId,LEFT(N'Pago '+@Detalle,200),Valor,0 FROM dbo.NmPagoDetalle WHERE PagoId=@Id ORDER BY Id;
  INSERT dbo.NmDocumentoAsiento(Origen,OrigenId,Cuenta,Identificacion,Descripcion,Debito,Credito) VALUES(N'Pago',@Id,@Banco,@Nit,LEFT(N'Pago '+@Detalle,200),0,@Total);
  UPDATE dbo.NmPago SET Estado=N'Pagado',Fecha=@Fecha,Referencia=LTRIM(RTRIM(@Referencia)),Motivo=@Motivo WHERE Id=@Id;
 END
 ELSE
 BEGIN
  IF @Estado=N'Anulado' THROW 51007,N'El pago ya está anulado.',1;
  UPDATE dbo.NmPago SET Estado=N'Anulado',Anulado=SYSDATETIMEOFFSET(),Motivo=@Motivo WHERE Id=@Id;
 END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPago',@Id,@Accion,@Antes,(SELECT g.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo FROM dbo.NmPago g WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Lo liquidado a una persona: un resultado concreto o todos los del mes de pago.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PagoEmpleado @UsuarioId int,@Id int=NULL,@EmpleadoId int=NULL,@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 DECLARE @R TABLE(Id int PRIMARY KEY);
 IF @Id IS NOT NULL INSERT @R SELECT Id FROM dbo.NmLiquidacionEmpleado WHERE Id=@Id;
 ELSE IF @EmpleadoId IS NOT NULL AND @EmpresaId IS NOT NULL AND @Anio BETWEEN 2000 AND 2100 AND @Mes BETWEEN 1 AND 12
  INSERT @R SELECT e.Id FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE e.EmpleadoId=@EmpleadoId AND p.EmpresaId=@EmpresaId AND p.Pago>=DATEFROMPARTS(@Anio,@Mes,1) AND p.Pago<=EOMONTH(DATEFROMPARTS(@Anio,@Mes,1));
 IF NOT EXISTS(SELECT 1 FROM @R) THROW 51004,N'No hay un resultado de nómina para este colaborador.',1;
 SELECT e.Id,e.LiquidacionId,e.EmpleadoId,p.Codigo,p.Inicio,p.Fin,p.Pago,l.Estado,l.EsPrueba,e.Nombre,e.Identificacion,e.Contrato,e.Salario,e.HorasMes,e.DiasSalario,e.IBC,e.BasePrestaciones,e.Devengos,e.Deducciones,e.Aportes,e.Provisiones,e.Neto,g.Estado PagoEstado,g.Fecha PagoFecha,g.Referencia PagoReferencia
 FROM @R r JOIN dbo.NmLiquidacionEmpleado e ON e.Id=r.Id JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId
 OUTER APPLY(SELECT TOP(1) g.Estado,g.Fecha,g.Referencia FROM dbo.NmPagoDetalle d JOIN dbo.NmPago g ON g.Id=d.PagoId WHERE g.Origen=N'Liquidacion' AND g.OrigenId=l.Id AND g.Estado<>N'Anulado' AND d.ContratoId=e.ContratoId ORDER BY g.Id DESC)g ORDER BY p.Inicio,e.Contrato;
 -- Las novedades guardan su cantidad (horas o días) en la captura; la línea conserva la del cálculo.
 SELECT d.LiquidacionEmpleadoId,d.Codigo,d.Nombre,d.Naturaleza,d.Metodo,d.Base+ISNULL(ant.Base,0) Base,CASE WHEN d.Metodo=N'Novedad' THEN n.Cantidad ELSE d.Cantidad END Cantidad,d.Factor,d.Valor,d.Diferido,d.Pagado,d.ValorCalculado,m.Motivo MotivoManual
 FROM @R r JOIN dbo.NmLiquidacionEmpleado e ON e.Id=r.Id JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id
 OUTER APPLY(SELECT TOP(1) l0.PeriodoId,d0.Base FROM dbo.NmLiquidacionLinea d0 JOIN dbo.NmLiquidacionEmpleado e0 ON e0.Id=d0.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l0 ON l0.Id=e0.LiquidacionId JOIN dbo.NmPeriodo p0 ON p0.Id=l0.PeriodoId WHERE d.Diferido<0 AND e0.ContratoId=e.ContratoId AND d0.ConceptoId=d.ConceptoId AND d0.Diferido>0 AND l0.Estado NOT IN(N'Reversada',N'Sustituida') AND p0.EmpresaId=p.EmpresaId AND p0.Fin<p.Inicio AND EOMONTH(p0.Fin)=EOMONTH(p.Fin) ORDER BY p0.Fin DESC)ant
 OUTER APPLY(SELECT SUM(n.Cantidad) Cantidad FROM dbo.NmNovedad n WHERE n.PeriodoId IN(l.PeriodoId,ant.PeriodoId) AND n.ContratoId=e.ContratoId AND n.ConceptoId=d.ConceptoId)n LEFT JOIN dbo.NmValorManual m ON m.PeriodoId=l.PeriodoId AND m.ContratoId=e.ContratoId AND m.ConceptoId=d.ConceptoId AND d.ValorCalculado IS NOT NULL WHERE d.Valor<>0 OR d.Pagado<>0 OR d.ValorCalculado IS NOT NULL ORDER BY d.Codigo,d.Id;
 SELECT DISTINCT c.Id,c.Numero,ca.Nombre Cargo,cc.Nombre CentroCosto,ep.Nombre Eps,pe.Nombre Pension,ba.Nombre Banco,mp.Nombre Medio,c.TipoCuenta,c.Cuenta
 FROM @R r JOIN dbo.NmLiquidacionEmpleado e ON e.Id=r.Id JOIN dbo.NmContrato c ON c.Id=e.ContratoId LEFT JOIN dbo.NmCatalogo ca ON ca.Id=c.CargoId LEFT JOIN dbo.NmCatalogo cc ON cc.Id=c.CentroCostoId LEFT JOIN dbo.NmCatalogo ep ON ep.Id=c.EpsId LEFT JOIN dbo.NmCatalogo pe ON pe.Id=c.PensionId LEFT JOIN dbo.NmCatalogo ba ON ba.Id=c.BancoId LEFT JOIN dbo.NmCatalogo mp ON mp.Id=c.MedioPagoId ORDER BY c.Numero;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarPagos @UsuarioId int,@Id int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.pagos';
 IF @Id IS NOT NULL
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmPago WHERE Id=@Id) THROW 51004,N'Pago no encontrado.',1;
  SELECT g.*,e.Nombre Empresa,e.Nit,e.Direccion,e.Telefono,e.Correo,n.Logo,n.ColorPrimario FROM dbo.NmPago g JOIN dbo.vw_Nm_Empresa e ON e.Id=g.EmpresaId LEFT JOIN dbo.NavInstitucion n ON n.Id=e.InstitucionId WHERE g.Id=@Id;
  SELECT d.Identificacion,d.Nombre,d.Banco,d.TipoCuenta,d.Cuenta,d.Medio,d.Valor,(SELECT TOP(1) e.Id FROM dbo.NmLiquidacionEmpleado e WHERE g.Origen=N'Liquidacion' AND e.LiquidacionId=g.OrigenId AND e.ContratoId=d.ContratoId) ResultadoId FROM dbo.NmPagoDetalle d JOIN dbo.NmPago g ON g.Id=d.PagoId WHERE d.PagoId=@Id ORDER BY d.Nombre;
  SELECT Cuenta,Identificacion,Descripcion,Debito,Credito FROM dbo.NmDocumentoAsiento WHERE Origen=N'Pago' AND OrigenId=@Id ORDER BY Id;
  SELECT f.NumeroCuenta,f.TipoCuenta,f.ClaseTransaccion,f.Descripcion,f.Referencia,f.FechaPrimero,f.Version FROM dbo.NmFormatoBanco f JOIN dbo.NmPago g ON g.EmpresaId=f.EmpresaId AND g.CuentaBanco=f.CuentaBanco WHERE g.Id=@Id;RETURN;
 END;
 SELECT TOP(500) g.Id,g.Detalle,g.Forma,g.Fecha,g.CuentaBanco,g.Referencia,g.Personas,g.Total,g.Estado,g.Version FROM dbo.NmPago g ORDER BY g.Id DESC;
 SELECT x.*,x.Neto-ISNULL(d.Pagado,0) Pendiente FROM(
  SELECT N'Liquidacion' Origen,l.Id,N'Nómina '+p.Codigo Detalle,p.Fin Corte,l.Neto FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.EsPrueba=0 AND l.Estado IN(N'Aprobada',N'Cerrada')
  UNION ALL SELECT N'Prestacion',p.Id,CASE p.Tipo WHEN N'Prima' THEN N'Prima de servicios' WHEN N'Cesantias' THEN N'Cesantías al fondo' WHEN N'Intereses' THEN N'Intereses de cesantías' ELSE N'Retiro de '+(SELECT MAX(Nombre) FROM dbo.NmPrestacionEmpleado WHERE PrestacionId=p.Id) END,p.Hasta,p.Neto FROM dbo.NmPrestacion p WHERE p.EsPrueba=0 AND p.Estado=N'Aprobada')x
 OUTER APPLY(SELECT SUM(g.Total) Pagado FROM dbo.NmPago g WHERE g.Origen=x.Origen AND g.OrigenId=x.Id AND g.Estado<>N'Anulado')d WHERE x.Neto>ISNULL(d.Pagado,0) ORDER BY x.Corte DESC;
 IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1 EXEC(N'SELECT Codigo,Nombre FROM SigavContabilidad.dbo.CnCuenta WHERE Activo=1 AND Detalle=1 AND Tipo IN(N''Banco'',N''Caja'') ORDER BY Codigo');
 ELSE SELECT CONVERT(nvarchar(30),N'') Codigo,CONVERT(nvarchar(200),N'') Nombre WHERE 1=0;
END;
GO
-- Aportes del mes por persona y entidad. Prepara la conciliación; no genera ni presenta la planilla PILA.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarAportes @UsuarioId int,@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.aportes';
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;IF @EmpresaId IS NULL RETURN;
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona un mes válido.',1;
 DECLARE @Desde date=DATEFROMPARTS(@Anio,@Mes,1),@Hasta date=EOMONTH(DATEFROMPARTS(@Anio,@Mes,1));
 SELECT e.Id,e.ContratoId,e.Identificacion,e.Nombre,e.Contrato,e.IBC,e.DatosContrato,l.EsPrueba,l.Estado,p.Fin INTO #E FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@EmpresaId AND p.Inicio BETWEEN @Desde AND @Hasta;
 SELECT x.ContratoId,x.Clase,x.EntidadId,SUM(CASE WHEN x.Parte=1 THEN x.Valor ELSE 0 END) Empleado,SUM(CASE WHEN x.Parte=2 THEN x.Valor ELSE 0 END) Empresa INTO #A FROM(
  SELECT e.ContratoId,k.Clase,k.Parte,d.Valor+d.Pagado Valor,CONVERT(int,CASE k.Clase WHEN N'Salud' THEN JSON_VALUE(e.DatosContrato,'$.EpsId') WHEN N'Pensión' THEN JSON_VALUE(e.DatosContrato,'$.PensionId') WHEN N'Solidaridad' THEN JSON_VALUE(e.DatosContrato,'$.PensionId') WHEN N'ARL' THEN JSON_VALUE(e.DatosContrato,'$.ArlId') WHEN N'Caja' THEN JSON_VALUE(e.DatosContrato,'$.CajaId') END) EntidadId
  FROM #E e JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id JOIN(VALUES(N'DX02',N'Salud',1),(N'AP-SALUD',N'Salud',2),(N'DX03',N'Pensión',1),(N'AP-PENSION',N'Pensión',2),(N'DX05',N'Solidaridad',1),(N'AP-ARL',N'ARL',2),(N'AP-CAJA',N'Caja',2),(N'AP-ICBF',N'ICBF',2),(N'AP-SENA',N'SENA',2))k(Codigo,Clase,Parte) ON k.Codigo=d.Codigo)x GROUP BY x.ContratoId,x.Clase,x.EntidadId;
 SELECT COUNT(DISTINCT ContratoId) Contratos,ISNULL(SUM(IBC),0) IBC,ISNULL(MAX(CONVERT(int,EsPrueba)),0) Prueba,ISNULL(SUM(CASE WHEN Estado NOT IN(N'Aprobada',N'Cerrada') THEN 1 ELSE 0 END),0) SinAprobar,(SELECT ISNULL(SUM(Empleado+Empresa),0) FROM #A) Total FROM #E;
 SELECT a.Clase,ISNULL(k.Codigo,N'') Codigo,ISNULL(k.Nombre,a.Clase) Entidad,ISNULL(k.Nit,N'') Nit,COUNT(DISTINCT CASE WHEN a.Empleado+a.Empresa<>0 THEN a.ContratoId END) Contratos,SUM(a.Empleado) Empleado,SUM(a.Empresa) Empresa,SUM(a.Empleado+a.Empresa) Total FROM #A a LEFT JOIN dbo.NmCatalogo k ON k.Id=a.EntidadId GROUP BY a.Clase,k.Codigo,k.Nombre,k.Nit HAVING SUM(a.Empleado+a.Empresa)<>0 ORDER BY CASE a.Clase WHEN N'Salud' THEN 1 WHEN N'Pensión' THEN 2 WHEN N'Solidaridad' THEN 3 WHEN N'ARL' THEN 4 WHEN N'Caja' THEN 5 WHEN N'ICBF' THEN 6 ELSE 7 END,Entidad;
 SELECT e.Identificacion,e.Nombre,e.Contrato,dbo.fn_Nm_Dias30(CASE WHEN c.Inicio>@Desde THEN c.Inicio ELSE @Desde END,CASE WHEN c.Fin<@Hasta THEN c.Fin ELSE @Hasta END) Dias,e.IBC,
  LTRIM(CONCAT(CASE WHEN c.Inicio BETWEEN @Desde AND @Hasta THEN N'ING ' END,CASE WHEN c.Fin BETWEEN @Desde AND @Hasta THEN N'RET ' END,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde BETWEEN @Desde AND @Hasta) THEN N'VSP ' END,n.Novedades)) Novedades,
  v.SaludEmpleado,v.SaludEmpresa,v.PensionEmpleado,v.PensionEmpresa,v.Solidaridad,v.Arl,v.Caja,v.Icbf,v.Sena,v.Total
 FROM(SELECT ContratoId,MAX(Identificacion) Identificacion,MAX(Nombre) Nombre,MAX(Contrato) Contrato,SUM(IBC) IBC FROM #E GROUP BY ContratoId)e JOIN dbo.NmContrato c ON c.Id=e.ContratoId
 OUTER APPLY(SELECT STRING_AGG(T,N' ') Novedades FROM(SELECT DISTINCT CASE WHEN Tipo IN(N'LicenciaNoRemunerada',N'Suspension') THEN N'SLN' WHEN Tipo=N'IncapacidadGeneral' THEN N'IGE' WHEN Tipo=N'MaternidadPaternidad' THEN N'LMA' WHEN Tipo IN(N'AccidenteTrabajo',N'EnfermedadLaboral') THEN N'IRL' ELSE N'VAC-LR' END T FROM dbo.fn_Nm_Ausencias(@Desde,@Hasta) WHERE ContratoId=c.Id AND Estado=N'Registrada')t)n
 CROSS APPLY(SELECT ISNULL(SUM(CASE WHEN Clase=N'Salud' THEN Empleado END),0) SaludEmpleado,ISNULL(SUM(CASE WHEN Clase=N'Salud' THEN Empresa END),0) SaludEmpresa,ISNULL(SUM(CASE WHEN Clase=N'Pensión' THEN Empleado END),0) PensionEmpleado,ISNULL(SUM(CASE WHEN Clase=N'Pensión' THEN Empresa END),0) PensionEmpresa,ISNULL(SUM(CASE WHEN Clase=N'Solidaridad' THEN Empleado END),0) Solidaridad,ISNULL(SUM(CASE WHEN Clase=N'ARL' THEN Empresa END),0) Arl,ISNULL(SUM(CASE WHEN Clase=N'Caja' THEN Empresa END),0) Caja,ISNULL(SUM(CASE WHEN Clase=N'ICBF' THEN Empresa END),0) Icbf,ISNULL(SUM(CASE WHEN Clase=N'SENA' THEN Empresa END),0) Sena,ISNULL(SUM(Empleado+Empresa),0) Total FROM #A WHERE ContratoId=c.Id)v ORDER BY e.Nombre;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarComparativo @UsuarioId int,@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comparativos';
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;IF @EmpresaId IS NULL RETURN;
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona un mes válido.',1;
 DECLARE @Act date=DATEFROMPARTS(@Anio,@Mes,1),@Ant date=DATEADD(month,-1,DATEFROMPARTS(@Anio,@Mes,1)),@Enero date=DATEFROMPARTS(@Anio,1,1);
 SELECT e.*,DATEFROMPARTS(YEAR(p.Inicio),MONTH(p.Inicio),1) Mes,l.EsPrueba INTO #E FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@EmpresaId AND p.Inicio>=CASE WHEN @Ant<@Enero THEN @Ant ELSE @Enero END AND p.Inicio<DATEADD(month,1,@Act);
 SELECT x.*,x.Actual-x.Anterior Diferencia,CASE WHEN x.Anterior<>0 THEN ROUND((x.Actual-x.Anterior)*100/ABS(x.Anterior),1) END Porcentaje FROM(SELECT d.Naturaleza,d.Codigo,d.Nombre Concepto,SUM(CASE WHEN e.Mes=@Ant THEN d.Valor ELSE 0 END) Anterior,SUM(CASE WHEN e.Mes=@Act THEN d.Valor ELSE 0 END) Actual FROM #E e JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id WHERE e.Mes IN(@Ant,@Act) GROUP BY d.Naturaleza,d.Codigo,d.Nombre)x WHERE x.Anterior<>0 OR x.Actual<>0 ORDER BY CASE x.Naturaleza WHEN N'Devengo' THEN 1 WHEN N'Deduccion' THEN 2 WHEN N'Aporte' THEN 3 ELSE 4 END,x.Codigo;
 SELECT x.*,x.NetoActual-x.NetoAnterior Diferencia,CASE WHEN x.DevengoAnterior=0 THEN N'Ingresa en el mes' WHEN x.DevengoActual=0 THEN N'Sin resultado en el mes' WHEN ABS(x.DevengoActual-x.DevengoAnterior)>0.2*x.DevengoAnterior THEN N'Cambio mayor del 20 %' ELSE N'' END Alerta FROM(SELECT MAX(Identificacion) Identificacion,MAX(Nombre) Colaborador,SUM(CASE WHEN Mes=@Ant THEN Devengos ELSE 0 END) DevengoAnterior,SUM(CASE WHEN Mes=@Act THEN Devengos ELSE 0 END) DevengoActual,SUM(CASE WHEN Mes=@Ant THEN Neto ELSE 0 END) NetoAnterior,SUM(CASE WHEN Mes=@Act THEN Neto ELSE 0 END) NetoActual FROM #E WHERE Mes IN(@Ant,@Act) GROUP BY EmpleadoId)x ORDER BY CASE WHEN x.DevengoAnterior=0 OR x.DevengoActual=0 OR ABS(x.DevengoActual-x.DevengoAnterior)>0.2*x.DevengoAnterior THEN 0 ELSE 1 END,x.Colaborador;
 SELECT MAX(e.Identificacion) Identificacion,MAX(e.Nombre) Colaborador,COUNT(DISTINCT e.Mes) Meses,SUM(e.IBC) IBC,SUM(e.Devengos) Devengos,SUM(e.Deducciones) Deducciones,SUM(e.Neto) Neto,SUM(e.Aportes) Aportes,SUM(e.Provisiones) Provisiones,ISNULL(SUM(r.Valor),0) Retencion,ISNULL(MAX(q.Valor),0) Prestaciones FROM #E e OUTER APPLY(SELECT SUM(Valor) Valor FROM dbo.NmLiquidacionLinea WHERE LiquidacionEmpleadoId=e.Id AND Codigo=N'DX01')r
 OUTER APPLY(SELECT SUM(pe.Neto) Valor FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion p ON p.Id=pe.PrestacionId JOIN dbo.NmContrato c ON c.Id=pe.ContratoId WHERE c.EmpleadoId=e.EmpleadoId AND p.EmpresaId=@EmpresaId AND p.EsPrueba=0 AND p.Estado=N'Aprobada' AND p.Hasta BETWEEN @Enero AND EOMONTH(@Act))q WHERE e.Mes>=@Enero GROUP BY e.EmpleadoId ORDER BY Colaborador;
 SELECT ISNULL(MAX(CONVERT(int,EsPrueba)),0) Prueba FROM #E;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ProgramarCuotasPeriodo @UsuarioId int,@PeriodoId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.obligaciones',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id=@PeriodoId AND Estado=N'Abierto') THROW 51009,N'Selecciona un periodo con la captura abierta.',1;
 DECLARE @N int=0;EXEC dbo.usp_Nm_SincronizarPrestamos @UsuarioId,NULL,@PeriodoId;EXEC dbo.usp_Nm_CuotasPeriodoInterno @UsuarioId,@PeriodoId,NULL,@N OUTPUT;
 COMMIT;SELECT @N Programadas;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarCuentaCentro @UsuarioId int,@MapaId int,@CentroCostoId int,@CuentaDebito nvarchar(30)=NULL,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad',N'Editar';SET @CuentaDebito=NULLIF(LTRIM(RTRIM(@CuentaDebito)),N'');
 IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.NmMapaContable WHERE Id=@MapaId AND ConceptoId IS NOT NULL) OR NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Id=@CentroCostoId AND Tipo=N'centros-costo') THROW 51003,N'Selecciona concepto, centro de costo y soporte.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Antes nvarchar(max)=(SELECT * FROM dbo.NmMapaContableCentro WHERE MapaId=@MapaId AND CentroCostoId=@CentroCostoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 DELETE dbo.NmMapaContableCentro WHERE MapaId=@MapaId AND CentroCostoId=@CentroCostoId;
 IF @CuentaDebito IS NOT NULL INSERT dbo.NmMapaContableCentro(MapaId,CentroCostoId,CuentaDebito) VALUES(@MapaId,@CentroCostoId,@CuentaDebito);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmMapaContable',@MapaId,N'CuentaCentro',@Antes,(SELECT * FROM dbo.NmMapaContableCentro WHERE MapaId=@MapaId AND CentroCostoId=@CentroCostoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Propuesta tomada de las cuentas que Contabilidad usa en la nómina de origen. Solo agrega lo que falta y solo con cuentas activas.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CargarCuentasSugeridas @UsuarioId int,@EmpresaId int,@Soporte nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad',N'Crear';
 IF NULLIF(LTRIM(RTRIM(@Soporte)),N'') IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) THROW 51003,N'Selecciona la empresa y registra quién revisó las cuentas.',1;
 IF DB_ID(N'SigavContabilidad') IS NULL OR HAS_DBACCESS(N'SigavContabilidad')=0 THROW 51003,N'No hay acceso al plan de cuentas de Contabilidad.',1;
 CREATE TABLE #K(Codigo nvarchar(30) PRIMARY KEY);INSERT #K EXEC(N'SELECT Codigo FROM SigavContabilidad.dbo.CnCuenta WHERE Activo=1 AND Detalle=1');
 SELECT * INTO #S FROM(VALUES
  (NULL,NULL,NULL,N'2301010601',N'Empleado',NULL),
  (N'DV01',N'5101010601',N'01',NULL,N'Empleado',NULL),(N'DV21',N'5101010601',N'01',NULL,N'Empleado',NULL),(N'DV71',N'5101010601',N'01',NULL,N'Empleado',NULL),(N'DV03',N'5101080601',N'02',NULL,N'Empleado',NULL),
  (N'DV05',N'5101060601',N'03',NULL,N'Empleado',NULL),(N'DV06',N'5101060601',N'03',NULL,N'Empleado',NULL),(N'DV07',N'5101060601',N'03',NULL,N'Empleado',NULL),(N'DV08',N'5101060601',N'03',NULL,N'Empleado',NULL),(N'DV09',N'5101060601',N'03',NULL,N'Empleado',NULL),(N'DV10',N'5101060601',N'03',NULL,N'Empleado',NULL),(N'DV11',N'5101060601',N'03',NULL,N'Empleado',NULL),
  (N'DV33',N'5101090601',N'14',NULL,N'Empleado',NULL),(N'DV68',N'5101090601',N'14',NULL,N'Empleado',NULL),(N'DV55',N'5101100601',N'17',NULL,N'Empleado',NULL),(N'DV67',N'5101100602',NULL,NULL,N'Empleado',NULL),(N'DV32',N'5102050601',N'16',NULL,N'Empleado',NULL),
  (N'DV50',N'1315040606',NULL,NULL,N'Empleado',NULL),(N'DV52',N'1315040606',NULL,NULL,N'Empleado',NULL),(N'DV53',N'1315040606',NULL,NULL,N'Empleado',NULL),(N'DV24',N'2301040601',NULL,NULL,N'Empleado',NULL),(N'DV25',N'2301040601',NULL,NULL,N'Empleado',NULL),(N'DV26',N'2301030601',NULL,NULL,N'Empleado',NULL),(N'DV28',N'2301060601',NULL,NULL,N'Empleado',NULL),(N'DV29',N'2301020601',NULL,NULL,N'Empleado',NULL),(N'DV30',N'2301020601',NULL,NULL,N'Empleado',NULL),
  (N'DX01',NULL,NULL,N'2201010601',N'Empleado',NULL),(N'DX02',NULL,NULL,N'2301210601',N'Eps',NULL),(N'DX03',NULL,NULL,N'2301200601',N'Pension',NULL),(N'DX05',NULL,NULL,N'2301200602',N'Pension',NULL),
  (N'DX11',NULL,NULL,N'2509010601',N'Fijo',N'812000010'),(N'DX16',NULL,NULL,N'2509010601',N'Fijo',N'890903938'),(N'DX68',NULL,NULL,N'2509010601',N'Empleado',NULL),(N'DX70',NULL,NULL,N'2509010601',N'Fijo',N'890903790'),(N'DX71',NULL,NULL,N'2509010601',N'Fijo',N'860002503'),(N'DX73',NULL,NULL,N'2509010601',N'Fijo',N'901545828'),(N'DX74',NULL,NULL,N'2509010601',N'Fijo',N'900854804'),(N'DX75',NULL,NULL,N'2509010601',N'Empleado',NULL),(N'DX76',NULL,NULL,N'2509010601',N'Fijo',N'890985077'),(N'DX77',NULL,NULL,N'2509010601',N'Empleado',NULL),(N'DX78',NULL,NULL,N'2509010601',N'Empleado',NULL),(N'DX61',NULL,NULL,N'1317050601',N'Empleado',NULL),(N'DX62',NULL,NULL,N'1317050601',N'Empleado',NULL),
  (N'AP-SALUD',N'5103020601',N'10',N'2301210601',N'Eps',NULL),(N'AP-PENSION',N'5103030601',N'08',N'2301200601',N'Pension',NULL),(N'AP-ARL',N'5103010601',N'11',N'2301100601',N'Arl',NULL),(N'AP-CAJA',N'5103040601',N'09',N'2301220601',N'Caja',NULL),(N'AP-ICBF',N'5104010601',N'13',N'2301220601',N'Fijo',N'899999239'),(N'AP-SENA',N'5104020601',N'12',N'2301220601',N'Fijo',N'899999034'),
  (N'PR-CESANTIAS',N'5105010601',N'04',N'2301020601',N'Empleado',NULL),(N'PR-INTCES',N'5105020601',N'05',N'2301030601',N'Empleado',NULL),(N'PR-PRIMA',N'5105050601',N'06',N'2301060601',N'Empleado',NULL),(N'PR-VACACIONES',N'5105030601',N'07',N'2301040601',N'Empleado',NULL))s(Codigo,Debito,Sufijo,Credito,Tercero,Fijo);
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @N int,@C int;
 INSERT dbo.NmMapaContable(EmpresaId,ConceptoId,Clave,CuentaDebito,CuentaCredito,Soporte,TerceroCredito,TerceroFijo)
 SELECT @EmpresaId,c.Id,ISNULL(c.Id,0),s.Debito,s.Credito,LTRIM(RTRIM(@Soporte)),s.Tercero,s.Fijo FROM #S s LEFT JOIN dbo.NmConcepto c ON c.Codigo=s.Codigo AND c.Activo=1 WHERE (s.Codigo IS NULL OR c.Id IS NOT NULL) AND (s.Debito IS NULL OR EXISTS(SELECT 1 FROM #K WHERE Codigo=s.Debito)) AND (s.Credito IS NULL OR EXISTS(SELECT 1 FROM #K WHERE Codigo=s.Credito)) AND NOT EXISTS(SELECT 1 FROM dbo.NmMapaContable m WHERE m.EmpresaId=@EmpresaId AND m.Clave=ISNULL(c.Id,0));SET @N=@@ROWCOUNT;
 INSERT dbo.NmMapaContableCentro(MapaId,CentroCostoId,CuentaDebito)
 SELECT m.Id,g.Id,z.Prefijo+s.Sufijo FROM #S s JOIN dbo.NmConcepto c ON c.Codigo=s.Codigo JOIN dbo.NmMapaContable m ON m.EmpresaId=@EmpresaId AND m.ConceptoId=c.Id AND m.CuentaDebito=s.Debito JOIN(VALUES(N'01',N'6101020637'),(N'05',N'6101020637'),(N'10',N'6101020637'),(N'1106',N'6101020637'),(N'04',N'6101030682'),(N'03',N'6101030689'),(N'02',N'6101030698'),(N'06',N'6101040645'))z(Centro,Prefijo) ON s.Sufijo IS NOT NULL JOIN dbo.NmCatalogo g ON g.Tipo=N'centros-costo' AND g.Codigo=z.Centro
 WHERE EXISTS(SELECT 1 FROM #K WHERE Codigo=z.Prefijo+s.Sufijo) AND NOT EXISTS(SELECT 1 FROM dbo.NmMapaContableCentro x WHERE x.MapaId=m.Id AND x.CentroCostoId=g.Id);SET @C=@@ROWCOUNT;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmMapaContable',@EmpresaId,N'CargarSugeridas',(SELECT @N Conceptos,@C Centros FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Soporte);
 COMMIT;SELECT @N Conceptos,@C Centros;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RevisarContabilidad @UsuarioId int,@EmpresaId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad';
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;SET @EmpresaId=ISNULL(@EmpresaId,(SELECT TOP(1) Id FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre));
 CREATE TABLE #K(Codigo nvarchar(30) PRIMARY KEY);DECLARE @Con bit=0;IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1 BEGIN INSERT #K EXEC(N'SELECT Codigo FROM SigavContabilidad.dbo.CnCuenta WHERE Activo=1 AND Detalle=1');SET @Con=1;END;
 SELECT Clase,Referencia,Detalle FROM(
  SELECT 1 O,N'Cuenta por definir' Clase,c.Codigo+N' · '+c.Nombre Referencia,N'El concepto tiene regla vigente y no tiene cuentas. Bloquea el asiento solo si liquida valores.' Detalle FROM dbo.NmConcepto c WHERE c.Activo=1 AND EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.ConceptoId=c.Id AND r.Activa=1 AND (r.Hasta IS NULL OR r.Hasta>=CONVERT(date,SYSDATETIME()))) AND NOT EXISTS(SELECT 1 FROM dbo.NmMapaContable m WHERE m.EmpresaId=@EmpresaId AND m.ConceptoId=c.Id)
  UNION ALL SELECT 0,N'Cuenta por definir',N'Neto por pagar',N'Sin esta cuenta no se prepara ningún asiento.' WHERE NOT EXISTS(SELECT 1 FROM dbo.NmMapaContable WHERE EmpresaId=@EmpresaId AND Clave=0)
  UNION ALL SELECT 0,N'Cuenta no disponible',x.Cuenta,x.Nombre+N': la cuenta no existe, está inactiva o es de grupo en Contabilidad.' FROM(SELECT DISTINCT v.Cuenta,ISNULL(c.Codigo+N' '+c.Nombre,N'Neto por pagar') Nombre FROM dbo.NmMapaContable m LEFT JOIN dbo.NmConcepto c ON c.Id=m.ConceptoId CROSS APPLY(SELECT m.CuentaDebito Cuenta UNION SELECT m.CuentaCredito UNION SELECT z.CuentaDebito FROM dbo.NmMapaContableCentro z WHERE z.MapaId=m.Id)v WHERE m.EmpresaId=@EmpresaId AND v.Cuenta IS NOT NULL)x WHERE @Con=1 AND NOT EXISTS(SELECT 1 FROM #K WHERE Codigo=x.Cuenta)
  UNION ALL SELECT 0,N'Entidad sin NIT',k.Nombre,N'Contratos activos la usan. Registra su NIT en Catálogos.' FROM dbo.NmCatalogo k WHERE k.Tipo IN(N'eps',N'pensiones',N'arl',N'cajas',N'cesantias') AND dbo.fn_Nm_NitBase(k.Nit) IS NULL AND EXISTS(SELECT 1 FROM dbo.NmContrato c WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND k.Id IN(c.EpsId,c.PensionId,c.ArlId,c.CajaId,c.CesantiasId))
 )q ORDER BY O,Clase,Referencia;
 SELECT m.Id MapaId,x.CentroCostoId,c.Codigo+N' · '+c.Nombre Concepto,k.Codigo+N' · '+k.Nombre Centro,x.CuentaDebito FROM dbo.NmMapaContableCentro x JOIN dbo.NmMapaContable m ON m.Id=x.MapaId AND m.EmpresaId=@EmpresaId JOIN dbo.NmConcepto c ON c.Id=m.ConceptoId JOIN dbo.NmCatalogo k ON k.Id=x.CentroCostoId ORDER BY c.Codigo,k.Codigo;
 SELECT m.Id,c.Codigo+N' · '+c.Nombre Nombre FROM dbo.NmMapaContable m JOIN dbo.NmConcepto c ON c.Id=m.ConceptoId WHERE m.EmpresaId=@EmpresaId AND m.CuentaDebito IS NOT NULL ORDER BY c.Codigo;
 SELECT Id,Codigo+N' · '+Nombre Nombre FROM dbo.NmCatalogo WHERE Tipo=N'centros-costo' AND Activo=1 ORDER BY Codigo;
 SELECT TOP(200) h.Hecho,h.Numero,h.Detalle,h.Fecha,h.Valor,h.Estado,h.EsPrueba FROM dbo.vw_Nm_HechoContable h ORDER BY h.Fecha DESC,h.Numero DESC;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_CalcularPrestaciones TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AjustarPrestacion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AccionPrestacion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarPrestaciones TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PrepararPago TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AccionPago TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarPagos TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PagoEmpleado TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarAportes TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarComparativo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ProgramarCuotasPeriodo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarCuentaCentro TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_CargarCuentasSugeridas TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_RevisarContabilidad TO NmEjecutorProcesos;
GO
-- Navegación y permisos iniciales del Administrador para los módulos nuevos.
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,PadreId,Icono,Orden,Implementado,Activo,Visible,Area,Controlador,Accion)
SELECT v.Codigo,v.Nombre,v.Descripcion,p.Id,v.Icono,v.Orden,1,1,1,N'Nomina',v.Controlador,N'Index' FROM(VALUES
 (N'nom.prestaciones',N'Prestaciones y retiros',N'Prima, cesantías, intereses y liquidación definitiva con aprobación y soporte.',N'badge-check',185,N'Prestaciones'),
 (N'nom.pagos',N'Pagos de nómina',N'Relación de pago por persona, archivo para el banco y confirmación.',N'folder',195,N'Pagos'),
 (N'nom.aportes',N'Aportes y seguridad social',N'Resumen mensual por entidad y persona para conciliar la planilla.',N'shield-check',205,N'Aportes'),
 (N'nom.comparativos',N'Comparativos y acumulados',N'Diferencias contra el mes anterior y acumulado anual por colaborador.',N'chart-no-axes-combined',215,N'Comparativos'))v(Codigo,Nombre,Descripcion,Icono,Orden,Controlador) JOIN dbo.NavModulos p ON p.Codigo=N'nom' WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=v.Codigo);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,0,1,1 FROM dbo.Roles r JOIN dbo.NavModulos m ON m.Codigo IN(N'nom.prestaciones',N'nom.pagos',N'nom.aportes',N'nom.comparativos') WHERE r.nombre=N'Administrador' AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
GO
-- Compara lo que tomó la nómina de un periodo con lo que hoy tiene Talento Humano.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarAlineacion @UsuarioId int,@PeriodoId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 DECLARE @Empresa int,@Ini date,@Fin date,@Grupo int,@Periodicidad nvarchar(20);
 SELECT @Empresa=EmpresaId,@Ini=Inicio,@Fin=Fin,@Grupo=GrupoId,@Periodicidad=Periodicidad FROM dbo.NmPeriodo WHERE Id=@PeriodoId;
 IF @Empresa IS NULL THROW 51004,N'Periodo no encontrado.',1;
 DECLARE @Lq int=(SELECT MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId AND Estado NOT IN(N'Reversada',N'Sustituida'));
 SELECT p.*,@Lq LiquidacionId,(SELECT Estado FROM dbo.NmLiquidacion WHERE Id=@Lq) EstadoLiquidacion,
  (SELECT STRING_AGG(q.Codigo,N', ') FROM dbo.NmPeriodo q WHERE q.EmpresaId=@Empresa AND q.Inicio>@Ini AND YEAR(q.Inicio)=YEAR(@Ini) AND MONTH(q.Inicio)=MONTH(@Ini) AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id JOIN dbo.NmBasePeriodo b ON b.PeriodoId=@PeriodoId AND b.ContratoId=e.ContratoId WHERE l.PeriodoId=q.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'))) Posteriores,
  (SELECT COUNT(*) FROM dbo.NmBasePeriodo b LEFT JOIN dbo.NmDatoLegalPeriodo d ON d.PeriodoId=b.PeriodoId AND d.ContratoId=b.ContratoId WHERE b.PeriodoId=@PeriodoId AND (d.BaseVersion IS NULL OR d.BaseVersion<>b.Version)) BasesManuales,
  CONVERT(bit,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmPago WHERE Origen=N'Liquidacion' AND OrigenId=@Lq AND Estado<>N'Anulado') THEN 1 ELSE 0 END) ConPagos FROM dbo.NmPeriodo p WHERE p.Id=@PeriodoId;
 SELECT x.*,c.Numero,e.Nombres+N' '+e.Apellidos Colaborador,CONVERT(bit,CASE WHEN x.Resultado IN(N'Falta en la nómina',N'Cambió',N'Ya no aplica') THEN 1 ELSE 0 END) Diferente FROM(
  SELECT COALESCE(f.ContratoId,a.ContratoId) ContratoId,COALESCE(f.Origen,a.Origen) Origen,COALESCE(f.Motivo,a.Motivo) Motivo,COALESCE(f.Tipo,a.Tipo) Tipo,COALESCE(f.Inicio,a.Inicio) Inicio,COALESCE(f.Fin,a.Fin) Fin,COALESCE(f.Horas,a.Horas) Horas,f.Situacion,
   CASE WHEN a.Clave IS NOT NULL AND (f.Clave IS NULL OR f.Estado=N'Fuera') THEN N'Ya no aplica' WHEN f.Estado=N'Fuera' THEN N'No se aplica' WHEN a.Clave IS NULL THEN N'Falta en la nómina' WHEN a.Tipo<>f.Tipo OR a.Inicio<>f.Inicio OR a.Fin<>f.Fin OR a.DiasPrevios<>f.DiasPrevios OR ISNULL(a.Horas,0)<>ISNULL(f.Horas,0) THEN N'Cambió' ELSE N'Incluida' END Resultado
  FROM(SELECT f.* FROM dbo.fn_Nm_Ausencias(@Ini,@Fin) f JOIN dbo.NmContrato c ON c.Id=f.ContratoId AND c.EmpresaId=@Empresa AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.Periodicidad=@Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0))f FULL JOIN(SELECT * FROM dbo.NmAusenciaPeriodo WHERE PeriodoId=@PeriodoId)a ON a.ContratoId=f.ContratoId AND a.Clave=f.Clave)x
 JOIN dbo.NmContrato c ON c.Id=x.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId ORDER BY CASE WHEN x.Resultado IN(N'Falta en la nómina',N'Cambió',N'Ya no aplica') THEN 0 WHEN x.Resultado=N'No se aplica' THEN 1 ELSE 2 END,e.Apellidos,x.Inicio;
 -- Lo que cambió por persona frente a la versión anterior del mismo periodo.
 DECLARE @Previa int=(SELECT MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId AND Id<@Lq);
 SELECT COALESCE(n.Nombre,a.Nombre) Nombre,COALESCE(n.Contrato,a.Contrato) Contrato,ISNULL(a.Neto,0) Antes,ISNULL(n.Neto,0) Ahora,ISNULL(n.Neto,0)-ISNULL(a.Neto,0) Diferencia FROM(SELECT * FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@Lq)n FULL JOIN(SELECT * FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@Previa)a ON a.ContratoId=n.ContratoId WHERE @Previa IS NOT NULL AND ABS(ISNULL(n.Neto,0)-ISNULL(a.Neto,0))>=5 ORDER BY ABS(ISNULL(n.Neto,0)-ISNULL(a.Neto,0)) DESC;
END;
GO
-- Reversa, reabre, vuelve a preparar y calcula en una sola operación. Las quincenas siguientes del mes dependen de esta y también se recalculan.
-- Con @SoloReabrir=1 deja las capturas abiertas para corregir a mano. El resultado nuevo siempre queda por revisar y aprobar.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RecalcularPeriodo @UsuarioId int,@PeriodoId int,@Version binary(8),@Motivo nvarchar(1000),@Solicitud uniqueidentifier,@SoloReabrir bit=0,@Turnos nvarchar(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',N'Anular';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',N'Crear';
 SET @Motivo=LTRIM(RTRIM(@Motivo));IF ISNULL(@Motivo,N'')=N'' OR @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Escribe el motivo del recálculo.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Repetida int=(SELECT Id FROM dbo.NmLiquidacion WHERE Solicitud=@Solicitud AND PeriodoId=@PeriodoId AND UsuarioId=@UsuarioId);
 IF @Repetida IS NOT NULL BEGIN COMMIT;SELECT @Repetida Id,p.Codigo,0 Anterior,l.Neto,0 Personas,0 Otros FROM dbo.NmPeriodo p CROSS APPLY(SELECT SUM(Neto) Neto FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@Repetida)l WHERE p.Id=@PeriodoId;RETURN;END;
 DECLARE @Empresa int,@Ini date,@Actual binary(8),@Estado nvarchar(20);SELECT @Empresa=EmpresaId,@Ini=Inicio,@Actual=Version,@Estado=Estado FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId;
 IF @Actual IS NULL THROW 51004,N'Periodo no encontrado.',1;
 IF @Version IS NULL OR @Version<>@Actual THROW 51005,N'El periodo cambió. Recarga la página.',1;
 IF @Estado=N'Borrador' THROW 51007,N'Abre primero la captura del periodo.',1;
 DECLARE @P TABLE(Orden int IDENTITY PRIMARY KEY,PeriodoId int,Vieja int,Nueva int,Antes decimal(18,2));
 INSERT @P(PeriodoId,Vieja) SELECT q.Id,l.Id FROM dbo.NmPeriodo q OUTER APPLY(SELECT MAX(Id) Id FROM dbo.NmLiquidacion WHERE PeriodoId=q.Id AND Estado NOT IN(N'Reversada',N'Sustituida'))l
 WHERE q.Id=@PeriodoId OR (q.EmpresaId=@Empresa AND q.Inicio>@Ini AND YEAR(q.Inicio)=YEAR(@Ini) AND MONTH(q.Inicio)=MONTH(@Ini) AND EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmBasePeriodo b ON b.PeriodoId=@PeriodoId AND b.ContratoId=e.ContratoId WHERE e.LiquidacionId=l.Id)) ORDER BY q.Inicio,q.Id;
 IF @SoloReabrir=1 AND @Estado=N'Abierto' AND NOT EXISTS(SELECT 1 FROM @P WHERE Vieja IS NOT NULL) THROW 51007,N'La captura del periodo ya está abierta.',1;
 UPDATE p SET Antes=(SELECT SUM(Neto) FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=p.Vieja) FROM @P p;
 DECLARE @I int=(SELECT MAX(Orden) FROM @P),@Id int,@L int,@V binary(8),@S uniqueidentifier;
 WHILE @I>0
 BEGIN
  SELECT @Id=PeriodoId,@L=Vieja FROM @P WHERE Orden=@I;
  IF @L IS NOT NULL BEGIN SELECT @S=NEWID(),@V=Version FROM dbo.NmLiquidacion WHERE Id=@L;EXEC dbo.usp_Nm_AccionLiquidacion @UsuarioId,@L,@V,N'Reversar',@Motivo,@S;END;
  IF EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id=@Id AND Estado<>N'Abierto') BEGIN SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'reabrir';END;
  SET @I-=1;
 END;
 IF @SoloReabrir=0
 BEGIN
  SET @I=1;
  WHILE @I<=(SELECT MAX(Orden) FROM @P)
  BEGIN
   SELECT @Id=PeriodoId FROM @P WHERE Orden=@I;
   IF @Id=@PeriodoId AND @Turnos IS NOT NULL EXEC dbo.usp_Nm_AplicarHorasTurnos @UsuarioId,@Id,@Turnos;
   SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_PropuestaPeriodo @UsuarioId,@Id,1,@V,NULL,@Motivo,1;
   SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'bloquear';
   SELECT @V=Version,@S=CASE WHEN @Id=@PeriodoId THEN @Solicitud ELSE NEWID() END FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_Liquidar @UsuarioId,@Id,@V,@S;
   UPDATE @P SET Nueva=(SELECT MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@Id) WHERE Orden=@I;SET @I+=1;
  END;
 END;
 COMMIT;
 SELECT x.Nueva Id,p.Codigo,ISNULL(x.Antes,0) Anterior,ISNULL((SELECT SUM(Neto) FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=x.Nueva),0) Neto,
  (SELECT COUNT(*) FROM(SELECT * FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=x.Nueva)n FULL JOIN(SELECT * FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=x.Vieja)a ON a.ContratoId=n.ContratoId WHERE ISNULL(a.Neto,0)<>ISNULL(n.Neto,0)) Personas,(SELECT COUNT(*)-1 FROM @P) Otros
 FROM @P x JOIN dbo.NmPeriodo p ON p.Id=x.PeriodoId WHERE x.PeriodoId=@PeriodoId;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Sueldo, auxilio, novedades y descuentos de los días trabajados hasta el retiro, en los periodos del mes que la nómina todavía no aprobó.
-- Corre el cálculo real con el contrato terminado en esa fecha y lo deshace siempre: solo devuelve el detalle.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_DiasLaborados @UsuarioId int,@ContratoId int,@Retiro date,@SinExtras bit=0,@Detalle nvarchar(max) OUTPUT,@Avisos nvarchar(1000) OUTPUT
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 DECLARE @Empresa int,@Empleado int,@Grupo int,@Periodicidad nvarchar(20),@CIni date,@Ini date=DATEFROMPARTS(YEAR(@Retiro),MONTH(@Retiro),1),@Propia bit=CASE WHEN @@TRANCOUNT=0 THEN 1 ELSE 0 END;
 SELECT @Empresa=EmpresaId,@Empleado=EmpleadoId,@Grupo=GrupoId,@Periodicidad=Periodicidad,@CIni=Inicio FROM dbo.NmContrato WHERE Id=@ContratoId AND Activo=1;
 IF @Empresa IS NULL THROW 51004,N'El contrato no existe o está inactivo.',1;
 SELECT @Detalle=NULL,@Avisos=N'';
 -- Las tablas en variables conservan el resultado después de deshacer la operación.
 DECLARE @P TABLE(Id int PRIMARY KEY,Codigo nvarchar(40),Inicio date,Fin date,Viva int,Firme bit);
 DECLARE @D TABLE(Inicio date,Fin date,ConceptoId int,Codigo nvarchar(30),Nombre nvarchar(150),Naturaleza nvarchar(20),Metodo nvarchar(40),Base decimal(18,4),Cantidad decimal(18,4),Factor decimal(18,6),Valor decimal(18,2));
 BEGIN TRY
 IF @Propia=1 BEGIN TRAN;ELSE SAVE TRAN DiasLaborados;
 EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Anio int=YEAR(@Retiro),@Mes int=MONTH(@Retiro);EXEC dbo.usp_Nm_CrearCalendarioMes @UsuarioId,@Empresa,@Anio,@Mes,0,1;
 UPDATE dbo.NmContrato SET Fin=@Retiro WHERE Id=@ContratoId AND ISNULL(Fin,'99991231')<>@Retiro;
 INSERT @P(Id,Codigo,Inicio,Fin,Viva,Firme) SELECT p.Id,p.Codigo,p.Inicio,p.Fin,l.Id,CASE WHEN l.Estado IN(N'Aprobada',N'Cerrada') AND EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado e WHERE e.LiquidacionId=l.Id AND e.ContratoId=@ContratoId) THEN 1 ELSE 0 END
 FROM dbo.NmPeriodo p OUTER APPLY(SELECT TOP(1) x.Id,x.Estado FROM dbo.NmLiquidacion x WHERE x.PeriodoId=p.Id AND x.Estado NOT IN(N'Reversada',N'Sustituida') ORDER BY x.Id DESC)l WHERE p.EmpresaId=@Empresa AND p.Periodicidad=@Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(@Grupo,0) AND p.Inicio BETWEEN @Ini AND EOMONTH(@Retiro);
 -- Lo calculado y sin aprobar se aparta solo dentro de esta operación.
 UPDATE l SET Estado=N'Reversada' FROM dbo.NmLiquidacion l JOIN @P p ON p.Viva=l.Id AND p.Firme=0;
 DELETE @P WHERE Inicio>@Retiro OR Fin<@CIni;
 IF NOT EXISTS(SELECT 1 FROM @P) THROW 51003,N'No hay un periodo de nómina para la fecha de retiro.',1;
 DECLARE @Id int,@V binary(8),@S uniqueidentifier,@Lq int,@Estado nvarchar(20);
 DECLARE k CURSOR LOCAL STATIC FOR SELECT Id FROM @P WHERE Firme=0 ORDER BY Inicio;OPEN k;FETCH NEXT FROM k INTO @Id;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SELECT @V=Version,@Estado=Estado FROM dbo.NmPeriodo WHERE Id=@Id;
  IF @Estado=N'Borrador' EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'abrir';ELSE IF @Estado<>N'Abierto' EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'reabrir';
  IF @SinExtras=1 DELETE n FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.PeriodoId=@Id AND n.ContratoId=@ContratoId AND c.Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11');
  SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_PropuestaPeriodo @UsuarioId,@Id,1,@V,NULL,N'Días laborados de la liquidación del contrato',1,@Empleado;
  SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'bloquear';
  SELECT @V=Version,@S=NEWID() FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_Liquidar @UsuarioId,@Id,@V,@S,0,@Empleado;
  SELECT @Lq=MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@Id;
  INSERT @D SELECT p.Inicio,p.Fin,d.ConceptoId,d.Codigo,d.Nombre,d.Naturaleza,d.Metodo,d.Base,CASE WHEN d.Metodo=N'Novedad' THEN n.Cantidad ELSE d.Cantidad END,d.Factor,d.Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN @P p ON p.Id=@Id OUTER APPLY(SELECT SUM(n.Cantidad) Cantidad FROM dbo.NmNovedad n WHERE n.PeriodoId=@Id AND n.ContratoId=@ContratoId AND n.ConceptoId=d.ConceptoId)n WHERE e.LiquidacionId=@Lq AND e.ContratoId=@ContratoId AND d.Naturaleza IN(N'Devengo',N'Deduccion') AND (d.Valor<>0 OR d.Diferido<>0);
  FETCH NEXT FROM k INTO @Id;
 END;
 CLOSE k;DEALLOCATE k;
 IF @Propia=1 ROLLBACK;ELSE ROLLBACK TRAN DiasLaborados;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
 IF EXISTS(SELECT 1 FROM @D GROUP BY ConceptoId HAVING SUM(Valor)<0) THROW 51022,N'Un concepto de los días laborados queda negativo por un ajuste del mes. Liquida el contrato sin los días laborados: la nómina hará ese ajuste.',1;
 DECLARE @Firmes nvarchar(400)=(SELECT STRING_AGG(Codigo,N', ') WITHIN GROUP(ORDER BY Inicio) FROM @P WHERE Firme=1);
 SET @Avisos=CASE WHEN @Firmes IS NOT NULL THEN CONCAT(N'La nómina ',@Firmes,N' ya está aprobada con esos días: aquí no se vuelven a pagar. ') ELSE N'' END+CASE WHEN EXISTS(SELECT 1 FROM @P WHERE Firme=0) THEN N'Los días laborados se pagan en esta liquidación; la nómina no los repite y solo pagaría lo que se registre después. ' ELSE N'' END;
 SET @Detalle=ISNULL((SELECT * FROM @D FOR JSON PATH,INCLUDE_NULL_VALUES),N'[]');
END;
GO
-- Cuánto recibiría una persona en un mes. Corre el cálculo real y lo deshace siempre: no crea periodos, novedades ni liquidaciones.
-- @Turnos: [{"Inicio":"2026-12-01","EmpleadoId":1,"Codigo":"DV05","Cantidad":12}]
-- @Horas: nulo respeta lo ya calculado. Con rehace el mes con las horas extras y recargos (los del cuadro de turnos o, si no hay, los registrados en la nómina), aunque falte decidir su pago. Sin lo rehace sin ellos.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_SimularMes @UsuarioId int,@ContratoId int,@Anio int,@Mes int,@Turnos nvarchar(max)=NULL,@Horas nvarchar(3)=NULL
AS
BEGIN
 IF @Horas NOT IN(N'Con',N'Sin') THROW 51003,N'Elige si el cálculo lleva horas extras y recargos.',1;
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 IF @@TRANCOUNT>0 THROW 51003,N'La simulación no puede correr dentro de otra operación.',1;
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona un mes válido.',1;
 DECLARE @Empresa int,@Empleado int,@Grupo int,@Periodicidad nvarchar(20),@CIni date,@CFin date,@Ini date=DATEFROMPARTS(@Anio,@Mes,1),@Fin date=EOMONTH(DATEFROMPARTS(@Anio,@Mes,1));
 SELECT @Empresa=EmpresaId,@Empleado=EmpleadoId,@Grupo=GrupoId,@Periodicidad=Periodicidad,@CIni=Inicio,@CFin=Fin FROM dbo.NmContrato WHERE Id=@ContratoId AND Activo=1;
 IF @Empresa IS NULL THROW 51004,N'El contrato no existe o está inactivo.',1;
 IF @CIni>@Fin OR @CFin<@Ini THROW 51003,N'El contrato no está vigente en ese mes.',1;
 -- Las tablas en variables conservan el resultado después de deshacer la operación.
 DECLARE @R TABLE(Id int,PeriodoId int,Codigo nvarchar(40),Inicio date,Fin date,Pago date,Estado nvarchar(20),Simulado bit,Contrato nvarchar(100),Salario decimal(18,2),DiasSalario decimal(8,4),IBC decimal(18,4),Devengos decimal(18,2),Deducciones decimal(18,2),Aportes decimal(18,2),Provisiones decimal(18,2),Neto decimal(18,2),NetoNomina decimal(18,2),EstadoNomina nvarchar(20),FuenteHoras nvarchar(10));
 DECLARE @D TABLE(LiquidacionEmpleadoId int,Codigo nvarchar(40),Nombre nvarchar(200),Naturaleza nvarchar(30),Metodo nvarchar(40),Base decimal(18,4),Cantidad decimal(18,4),Valor decimal(18,2));
 DECLARE @A TABLE(Origen nvarchar(20),Motivo nvarchar(120),Inicio date,Fin date,Horas decimal(9,2),Estado nvarchar(20),Situacion nvarchar(200));
 DECLARE @P TABLE(Id int PRIMARY KEY,Inicio date,Viva int,Neto decimal(18,2),Estado nvarchar(20));DECLARE @Fuente nvarchar(10);
 DECLARE @K TABLE(Id int PRIMARY KEY);INSERT @K SELECT Id FROM dbo.NmConcepto WHERE Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11');
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 EXEC dbo.usp_Nm_CrearCalendarioMes @UsuarioId,@Empresa,@Anio,@Mes,0,1;
 INSERT @P(Id,Inicio,Viva) SELECT p.Id,p.Inicio,(SELECT MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=p.Id AND Estado NOT IN(N'Reversada',N'Sustituida')) FROM dbo.NmPeriodo p WHERE p.EmpresaId=@Empresa AND p.Periodicidad=@Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(@Grupo,0) AND p.Inicio BETWEEN @Ini AND @Fin AND p.Inicio<=ISNULL(@CFin,p.Inicio) AND p.Fin>=@CIni;
 IF @Horas IS NOT NULL
 BEGIN
  -- Lo calculado se aparta solo dentro de esta operación, que siempre se deshace.
  UPDATE p SET Neto=e.Neto,Estado=l.Estado FROM @P p JOIN dbo.NmLiquidacion l ON l.Id=p.Viva JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id AND e.ContratoId=@ContratoId;
  UPDATE l SET Estado=N'Reversada' FROM dbo.NmLiquidacion l JOIN @P p ON p.Viva=l.Id;UPDATE @P SET Viva=NULL;
 END;
 DECLARE @Id int,@V binary(8),@S uniqueidentifier,@Viva int,@Lq int,@PI date,@Estado nvarchar(20),@Filas nvarchar(max);
 DECLARE k CURSOR LOCAL STATIC FOR SELECT Id,Inicio,Viva FROM @P ORDER BY Inicio;OPEN k;FETCH NEXT FROM k INTO @Id,@PI,@Viva;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SELECT @Lq=@Viva,@Fuente=NULL;
  IF @Viva IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@Viva AND ContratoId=@ContratoId)
  BEGIN
   IF @Viva IS NOT NULL THROW 51007,N'El periodo ya está calculado y no incluye este contrato. Recalcula la liquidación.',1;
   SELECT @V=Version,@Estado=Estado FROM dbo.NmPeriodo WHERE Id=@Id;
   IF @Estado=N'Borrador' EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'abrir';ELSE IF @Estado<>N'Abierto' EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'reabrir';
   IF @Horas=N'Con'
   BEGIN
    SET @Filas=(SELECT EmpleadoId,Codigo,Cantidad FROM OPENJSON(@Turnos) WITH(Inicio date,EmpleadoId int,Codigo nvarchar(20),Cantidad decimal(18,4)) x WHERE x.Inicio=@PI AND x.EmpleadoId=@Empleado FOR JSON PATH);
    IF @Filas IS NOT NULL
    BEGIN
     -- El cuadro reemplaza las horas registradas: sumarlas a ellas pagaría dos veces la misma hora.
     DELETE dbo.NmNovedad WHERE PeriodoId=@Id AND ContratoId=@ContratoId AND ConceptoId IN(SELECT Id FROM @K);
     DELETE dbo.NmDecisionHoras WHERE PeriodoId=@Id AND EmpleadoId=@Empleado;
     INSERT dbo.NmDecisionHoras(PeriodoId,EmpleadoId,Decision,ExtraDia,ExtraNoche,FestivaDia,FestivaNoche,UsuarioId,Fecha) VALUES(@Id,@Empleado,N'Pago',0,0,0,0,@UsuarioId,SYSDATETIMEOFFSET());
     SET @Fuente=N'Cuadro';
    END
    ELSE IF EXISTS(SELECT 1 FROM dbo.NmNovedad WHERE PeriodoId=@Id AND ContratoId=@ContratoId AND ConceptoId IN(SELECT Id FROM @K)) SET @Fuente=N'Nomina';
   END
   ELSE IF @Horas=N'Sin' BEGIN SET @Filas=NULL;DELETE dbo.NmNovedad WHERE PeriodoId=@Id AND ContratoId=@ContratoId AND ConceptoId IN(SELECT Id FROM @K);END
   ELSE SET @Filas=(SELECT EmpleadoId,Codigo,Cantidad FROM OPENJSON(@Turnos) WITH(Inicio date,EmpleadoId int,Codigo nvarchar(20),Cantidad decimal(18,4)) x WHERE x.Inicio=@PI AND x.EmpleadoId=@Empleado AND NOT EXISTS(SELECT 1 FROM dbo.NmNovedad n JOIN dbo.NmConcepto k ON k.Id=n.ConceptoId WHERE n.PeriodoId=@Id AND n.ContratoId=@ContratoId AND k.Codigo=x.Codigo COLLATE DATABASE_DEFAULT AND n.Referencia NOT LIKE N'TURNOS-%') FOR JSON PATH);
   IF @Filas IS NOT NULL EXEC dbo.usp_Nm_AplicarHorasTurnos @UsuarioId,@Id,@Filas;
   SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_PropuestaPeriodo @UsuarioId,@Id,1,@V,NULL,N'Simulación de pago',1,@Empleado;
   SELECT @V=Version FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_CambiarPeriodo @UsuarioId,@Id,@V,N'bloquear';
   SELECT @V=Version,@S=NEWID() FROM dbo.NmPeriodo WHERE Id=@Id;EXEC dbo.usp_Nm_Liquidar @UsuarioId,@Id,@V,@S,0,@Empleado;
   SELECT @Lq=MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@Id;
  END;
  INSERT @R SELECT e.Id,p.Id,p.Codigo,p.Inicio,p.Fin,p.Pago,l.Estado,CASE WHEN @Viva IS NULL THEN 1 ELSE 0 END,e.Contrato,e.Salario,e.DiasSalario,e.IBC,e.Devengos,e.Deducciones,e.Aportes,e.Provisiones,e.Neto,q.Neto,q.Estado,@Fuente FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN @P q ON q.Id=p.Id WHERE e.LiquidacionId=@Lq AND e.ContratoId=@ContratoId;
  INSERT @D SELECT d.LiquidacionEmpleadoId,d.Codigo,d.Nombre,d.Naturaleza,d.Metodo,d.Base,CASE WHEN d.Metodo=N'Novedad' THEN n.Cantidad ELSE d.Cantidad END,d.Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId OUTER APPLY(SELECT SUM(n.Cantidad) Cantidad FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.PeriodoId=@Id AND n.ContratoId=@ContratoId AND c.Codigo=d.Codigo)n WHERE e.LiquidacionId=@Lq AND e.ContratoId=@ContratoId AND d.Valor<>0;
  FETCH NEXT FROM k INTO @Id,@PI,@Viva;
 END;
 CLOSE k;DEALLOCATE k;
 INSERT @A SELECT Origen,Motivo,Inicio,Fin,Horas,Estado,Situacion FROM dbo.fn_Nm_Ausencias(@Ini,@Fin) WHERE ContratoId=@ContratoId;
 ROLLBACK;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
 SELECT * FROM @R ORDER BY Inicio;SELECT * FROM @D ORDER BY Codigo;SELECT * FROM @A ORDER BY Inicio;
END;
GO
-- Resultado vigente de cada periodo del mes de pago, o una sola liquidación, con su asiento preparado.
CREATE OR ALTER FUNCTION dbo.fn_Nm_LiquidacionesContables(@EmpresaId int,@Anio int,@Mes int,@LiquidacionId int) RETURNS TABLE AS RETURN
 SELECT l.Id LiquidacionId,p.Codigo Periodo,p.Inicio,p.Fin,l.Estado,l.Version,l.Devengos,l.Provisiones,l.Aportes,a.Id AsientoId
 FROM dbo.NmPeriodo p OUTER APPLY(SELECT TOP(1) x.* FROM dbo.NmLiquidacion x WHERE x.PeriodoId=p.Id AND x.Estado NOT IN(N'Reversada',N'Sustituida') ORDER BY x.Secuencia DESC)l LEFT JOIN dbo.NmAsientoInterno a ON a.LiquidacionId=l.Id AND a.Estado=N'Preparado'
 WHERE (@LiquidacionId IS NULL AND p.EmpresaId=@EmpresaId AND p.Pago>=DATEFROMPARTS(@Anio,@Mes,1) AND p.Pago<DATEADD(month,1,DATEFROMPARTS(@Anio,@Mes,1))) OR l.Id=@LiquidacionId;
GO
-- Estado en Contabilidad de nómina, provisiones y aportes: de un mes de pago completo o de una sola liquidación.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_EstadoContable @UsuarioId int,@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL,@LiquidacionId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 DECLARE @Desde date,@Con bit=0,@Coincide bit=0;
 IF @LiquidacionId IS NOT NULL
 BEGIN
  SELECT @EmpresaId=p.EmpresaId,@Desde=p.Pago FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@LiquidacionId;
  IF @EmpresaId IS NULL THROW 51004,N'Liquidación no encontrada.',1;
  SELECT @Anio=YEAR(@Desde),@Mes=MONTH(@Desde);
 END;
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona un mes y una vigencia válidos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId) THROW 51004,N'Empresa no encontrada.',1;
 SELECT * INTO #L FROM dbo.fn_Nm_LiquidacionesContables(@EmpresaId,@Anio,@Mes,@LiquidacionId);
 CREATE TABLE #H(Hecho nvarchar(20),Clave nvarchar(80),HechoId int,Estado nvarchar(15),Mensaje nvarchar(1000),DocumentoId int,Documento nvarchar(60),EstadoDocumento nvarchar(15),Fecha date);CREATE TABLE #K(Codigo nvarchar(30) PRIMARY KEY,Nombre nvarchar(300));
 IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1
 BEGIN
  SET @Con=1;DECLARE @Nit nvarchar(30)=(SELECT Nit FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId);
  EXEC sys.sp_executesql N'SELECT @C=CASE WHEN EXISTS(SELECT 1 FROM SigavContabilidad.dbo.CnParametro WHERE Clave=N''EmpresaNit'' AND Valor=@N) THEN 1 ELSE 0 END',N'@N nvarchar(30),@C bit OUTPUT',@Nit,@Coincide OUTPUT;
  INSERT #H EXEC(N'SELECT h.Hecho,h.Clave,h.Id,h.Estado,h.Mensaje,d.Id,d.Codigo,d.Estado,d.Fecha FROM SigavContabilidad.dbo.CnHecho h JOIN #L l ON h.Clave=CONVERT(nvarchar(80),l.AsientoId) LEFT JOIN SigavContabilidad.dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId WHERE h.Origen=N''Nomina'' AND h.Hecho IN(N''Liquidacion'',N''Provision'',N''Aportes'')');
  INSERT #K EXEC(N'SELECT Codigo,Nombre FROM SigavContabilidad.dbo.CnCuenta');
 END;
 SELECT e.Nombre Empresa,e.Nit,e.Direccion,e.Telefono,e.Correo,n.Logo,n.ColorPrimario,@EmpresaId EmpresaId,@Anio Anio,@Mes Mes,@LiquidacionId LiquidacionId,@Con ConContabilidad,@Coincide EmpresaCoincide,
  (SELECT COUNT(*) FROM #L) Periodos,(SELECT COUNT(*) FROM #L WHERE Estado IS NULL OR Estado NOT IN(N'Aprobada',N'Cerrada')) SinAprobar
 FROM dbo.vw_Nm_Empresa e LEFT JOIN dbo.NavInstitucion n ON n.Id=e.InstitucionId WHERE e.Id=@EmpresaId;
 -- Una fila por quincena y parte. Un documento reversado en Contabilidad se informa y no se vuelve a enviar.
 SELECT l.LiquidacionId,l.Periodo,l.Version,l.AsientoId,t.Hecho,t.Valor,h.HechoId,h.DocumentoId,h.Documento,h.Fecha,h.Mensaje,
  CASE WHEN h.EstadoDocumento=N'Reversado' THEN N'Reversado' WHEN h.EstadoDocumento=N'Contabilizado' THEN N'Contabilizado' WHEN h.Estado=N'Omitido' THEN N'Omitido' WHEN h.Estado=N'Error' THEN N'Error' WHEN l.Estado IN(N'Aprobada',N'Cerrada') THEN N'Listo' ELSE N'SinAprobar' END Estado
 FROM #L l CROSS APPLY(VALUES(1,N'Liquidacion',l.Devengos),(2,N'Provision',l.Provisiones),(3,N'Aportes',l.Aportes))t(Orden,Hecho,Valor) LEFT JOIN #H h ON h.Hecho=t.Hecho AND h.Clave=CONVERT(nvarchar(80),l.AsientoId)
 WHERE l.LiquidacionId IS NOT NULL AND t.Valor<>0 ORDER BY t.Orden,l.Inicio,l.LiquidacionId;
 SELECT v.Hecho,v.Cuenta,ISNULL(k.Nombre,N'') Nombre,SUM(v.Debito) Debito,SUM(v.Credito) Credito FROM #L l JOIN dbo.vw_Nm_HechoContableLinea v ON v.Numero=l.AsientoId AND v.Hecho IN(N'Liquidacion',N'Provision',N'Aportes') LEFT JOIN #K k ON k.Codigo=v.Cuenta GROUP BY v.Hecho,v.Cuenta,k.Nombre ORDER BY v.Hecho,v.Cuenta;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_EstadoContable TO NmEjecutorProcesos;
GO
-- Contabiliza una sola parte (nómina, provisiones o aportes). Cada comprobante es atómico en Contabilidad y repetir la acción no lo duplica.
-- Cada intento queda en NmTrazaProceso (Entidad NmContabilizacion): Operacion Contabilizar con su resultado, o Error con el mensaje en Motivo.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ContabilizarParte @UsuarioId int,@Parte nvarchar(20),@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL,@LiquidacionId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',N'Aprobar';
 BEGIN TRY
 IF @Parte IS NULL OR @Parte NOT IN(N'Liquidacion',N'Provision',N'Aportes') THROW 51003,N'Selecciona nómina, provisiones o parafiscales.',1;
 IF @LiquidacionId IS NOT NULL SELECT @EmpresaId=p.EmpresaId,@Anio=YEAR(p.Pago),@Mes=MONTH(p.Pago) FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@LiquidacionId;
 IF @EmpresaId IS NULL OR @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona una empresa, un mes y una vigencia válidos.',1;
 SELECT * INTO #L FROM dbo.fn_Nm_LiquidacionesContables(@EmpresaId,@Anio,@Mes,@LiquidacionId);
 IF NOT EXISTS(SELECT 1 FROM #L) OR EXISTS(SELECT 1 FROM #L WHERE Estado IS NULL OR Estado NOT IN(N'Aprobada',N'Cerrada')) THROW 51005,N'Aprueba todos los periodos antes de contabilizar.',1;
 DECLARE @Nit nvarchar(30)=(SELECT Nit FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId),@Coincide bit=0,@Id int,@Version binary(8);
 IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1
  EXEC sys.sp_executesql N'SELECT @C=CASE WHEN EXISTS(SELECT 1 FROM SigavContabilidad.dbo.CnParametro WHERE Clave=N''EmpresaNit'' AND Valor=@N) THEN 1 ELSE 0 END',N'@N nvarchar(30),@C bit OUTPUT',@Nit,@Coincide OUTPUT;
 IF @Coincide=0 THROW 51003,N'Contabilidad no está disponible o está configurada con el NIT de otra empresa.',1;
 DECLARE g CURSOR LOCAL STATIC FOR SELECT LiquidacionId,Version FROM #L WHERE AsientoId IS NULL ORDER BY Inicio;OPEN g;FETCH NEXT FROM g INTO @Id,@Version;
 WHILE @@FETCH_STATUS=0 BEGIN EXEC dbo.usp_Nm_GenerarAsiento @UsuarioId,@Id,@Version;FETCH NEXT FROM g INTO @Id,@Version;END;CLOSE g;DEALLOCATE g;
 EXEC sys.sp_executesql N'EXEC SigavContabilidad.dbo.usp_Cn_TraerHechos @U,N''Nomina''',N'@U int',@UsuarioId;
 CREATE TABLE #P(HechoId int PRIMARY KEY,Fecha date);
 INSERT #P EXEC sys.sp_executesql N'SELECT h.Id,h.Fecha FROM SigavContabilidad.dbo.CnHecho h WHERE h.Origen=N''Nomina'' AND h.Hecho=@H AND h.Estado IN(N''Pendiente'',N''Error'') AND h.Clave IN(SELECT CONVERT(nvarchar(80),x.AsientoId) FROM dbo.fn_Nm_LiquidacionesContables(@E,@A,@M,@L)x)',N'@H nvarchar(20),@E int,@A int,@M int,@L int',@Parte,@EmpresaId,@Anio,@Mes,@LiquidacionId;
 DECLARE p CURSOR LOCAL STATIC FOR SELECT HechoId FROM #P ORDER BY Fecha,HechoId;OPEN p;FETCH NEXT FROM p INTO @Id;
 WHILE @@FETCH_STATUS=0 BEGIN EXEC sys.sp_executesql N'EXEC SigavContabilidad.dbo.usp_Cn_ProcesarHechos @U,@I',N'@U int,@I int',@UsuarioId,@Id;FETCH NEXT FROM p INTO @Id;END;CLOSE p;DEALLOCATE p;
 -- El último resultado es el estado de esta parte en cada periodo.
 CREATE TABLE #R(HechoClave nvarchar(80),Estado nvarchar(15),Documento nvarchar(60),Mensaje nvarchar(1000));
 INSERT #R EXEC sys.sp_executesql N'SELECT h.Clave,h.Estado,d.Codigo,h.Mensaje FROM SigavContabilidad.dbo.CnHecho h LEFT JOIN SigavContabilidad.dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId AND d.Estado=N''Contabilizado'' WHERE h.Origen=N''Nomina'' AND h.Hecho=@H',N'@H nvarchar(20)',@Parte;
 SELECT x.Periodo,x.Inicio,CONVERT(bit,CASE WHEN r.Documento IS NULL THEN 0 ELSE 1 END) Contabilizado,ISNULL(r.Documento,N'') Documento,CASE WHEN r.Documento IS NULL THEN ISNULL(r.Mensaje,N'Contabilidad no recibió el documento.') ELSE N'' END Mensaje INTO #Final
 FROM dbo.fn_Nm_LiquidacionesContables(@EmpresaId,@Anio,@Mes,@LiquidacionId)x LEFT JOIN #R r ON r.HechoClave=CONVERT(nvarchar(80),x.AsientoId)
 WHERE CASE @Parte WHEN N'Liquidacion' THEN x.Devengos WHEN N'Provision' THEN x.Provisiones ELSE x.Aportes END<>0;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContabilizacion',ISNULL(@LiquidacionId,@EmpresaId),CASE WHEN EXISTS(SELECT 1 FROM #Final WHERE Contabilizado=0) THEN N'Error' ELSE N'Contabilizar' END,
  (SELECT @Parte Parte,@EmpresaId EmpresaId,@Anio Anio,@Mes Mes,@LiquidacionId LiquidacionId,(SELECT Periodo,Contabilizado,Documento,Mensaje FROM #Final ORDER BY Inicio FOR JSON PATH) Resultado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),(SELECT LEFT(STRING_AGG(CONVERT(nvarchar(max),Periodo+N': '+Mensaje),N' '),1000) FROM #Final WHERE Contabilizado=0);
 SELECT Periodo,Contabilizado,Documento,Mensaje FROM #Final ORDER BY Inicio;
 END TRY BEGIN CATCH
  IF XACT_STATE()<>-1 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmContabilizacion',COALESCE(@LiquidacionId,@EmpresaId,0),N'Error',(SELECT @Parte Parte,@EmpresaId EmpresaId,@Anio Anio,@Mes Mes,@LiquidacionId LiquidacionId,ERROR_NUMBER() Numero,ERROR_PROCEDURE() Procedimiento,ERROR_LINE() Linea FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),LEFT(ERROR_MESSAGE(),1000));
  THROW;
 END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_ContabilizarParte TO NmEjecutorProcesos;
GO
-- Lleva al asiento ya preparado el tercero fijo que tiene hoy cada descuento en las cuentas de Nómina. No cambia cuentas ni valores, y no toca lo que ya está en el libro.
-- Cada intento queda en NmTrazaProceso (Entidad NmAsientoInterno): Operacion ActualizarTerceros, o Error con el mensaje en Motivo.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ActualizarTercerosAsiento @UsuarioId int,@LiquidacionId int,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contabilidad',N'Editar';DECLARE @Id int;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51003,N'Indica el motivo del cambio de terceros.',1;
 SELECT @Id=Id FROM dbo.NmAsientoInterno WHERE LiquidacionId=@LiquidacionId AND Estado=N'Preparado';
 IF @Id IS NULL THROW 51004,N'La liquidación no tiene un asiento preparado.',1;
 IF DB_ID(N'SigavContabilidad') IS NOT NULL
 BEGIN
  DECLARE @Libro bit=0;EXEC sys.sp_executesql N'IF EXISTS(SELECT 1 FROM SigavContabilidad.dbo.CnHecho h JOIN SigavContabilidad.dbo.CnDocumento d ON d.Id=h.DocumentoId WHERE h.Origen=N''Nomina'' AND h.Hecho=N''Liquidacion'' AND h.Clave=CONVERT(nvarchar(80),@I) AND d.Estado IN(N''Contabilizado'',N''Reversado'')) SET @L=1',N'@I int,@L bit OUTPUT',@Id,@Libro OUTPUT;
  IF @Libro=1 THROW 51005,N'La nómina ya está contabilizada. Revierte la contabilización antes de cambiar terceros.',1;
 END;
 DECLARE @C TABLE(Id bigint,Concepto nvarchar(300),Antes nvarchar(50),Despues nvarchar(50),Valor decimal(19,4));
 UPDATE a SET Identificacion=x.Tercero OUTPUT inserted.Id,inserted.Descripcion,deleted.Identificacion,inserted.Identificacion,inserted.Credito-inserted.Debito INTO @C
 FROM dbo.NmAsientoLinea a CROSS APPLY(SELECT TOP(1) m.TerceroFijo Tercero FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id AND d.Naturaleza=N'Deduccion' AND d.Valor<>0 AND d.Nombre=a.Descripcion JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.NmMapaContable m ON m.EmpresaId=p.EmpresaId AND m.ConceptoId=d.ConceptoId AND m.TerceroCredito=N'Fijo' AND m.CuentaCredito=a.Cuenta WHERE e.LiquidacionId=@LiquidacionId)x
 WHERE a.AsientoId=@Id AND a.Comprobante=N'Nomina' AND a.Identificacion<>x.Tercero;
 IF EXISTS(SELECT 1 FROM @C) INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmAsientoInterno',@Id,N'ActualizarTerceros',(SELECT Id,Antes Identificacion FROM @C ORDER BY Id FOR JSON PATH),(SELECT Id,Despues Identificacion FROM @C ORDER BY Id FOR JSON PATH),@Motivo;
 COMMIT;SELECT Concepto,Despues Tercero,COUNT(*) Lineas,SUM(Valor) Valor FROM @C GROUP BY Concepto,Despues ORDER BY Concepto;
 END TRY BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmAsientoInterno',ISNULL(@Id,0),N'Error',(SELECT @LiquidacionId LiquidacionId,ERROR_NUMBER() Numero,ERROR_PROCEDURE() Procedimiento,ERROR_LINE() Linea FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),LEFT(ERROR_MESSAGE(),1000));
  THROW;
 END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_ActualizarTercerosAsiento TO NmEjecutorProcesos;
GO
-- Deshace la contabilización de una sola parte: quita sus comprobantes del libro y la deja lista para contabilizar de nuevo. O se quitan todos los periodos pedidos o ninguno.
-- Cada intento queda en NmTrazaProceso (Entidad NmContabilizacion): Operacion Revertir, o Error con el mensaje en Motivo.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RevertirContabilizacion @UsuarioId int,@Parte nvarchar(20),@Motivo nvarchar(500),@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL,@LiquidacionId int=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',N'Anular';
 BEGIN TRY
 IF @Parte IS NULL OR @Parte NOT IN(N'Liquidacion',N'Provision',N'Aportes') THROW 51003,N'Selecciona nómina, provisiones o parafiscales.',1;
 IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51003,N'Indica el motivo para revertir la contabilización.',1;
 IF @LiquidacionId IS NOT NULL SELECT @EmpresaId=p.EmpresaId,@Anio=YEAR(p.Pago),@Mes=MONTH(p.Pago) FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@LiquidacionId;
 IF @EmpresaId IS NULL OR @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona una empresa, un mes y una vigencia válidos.',1;
 IF DB_ID(N'SigavContabilidad') IS NULL OR ISNULL(HAS_DBACCESS(N'SigavContabilidad'),0)=0 THROW 51003,N'Contabilidad no está disponible.',1;
 DECLARE @Id int;CREATE TABLE #Q(HechoId int PRIMARY KEY,Periodo nvarchar(50),Inicio date,Documento nvarchar(60));
 BEGIN TRAN;
 INSERT #Q EXEC sys.sp_executesql N'SELECT h.Id,x.Periodo,x.Inicio,d.Codigo FROM dbo.fn_Nm_LiquidacionesContables(@E,@A,@M,@L)x JOIN SigavContabilidad.dbo.CnHecho h ON h.Origen=N''Nomina'' AND h.Hecho=@H AND h.Clave=CONVERT(nvarchar(80),x.AsientoId) JOIN SigavContabilidad.dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId WHERE d.Estado IN(N''Contabilizado'',N''Reversado'')',N'@H nvarchar(20),@E int,@A int,@M int,@L int',@Parte,@EmpresaId,@Anio,@Mes,@LiquidacionId;
 IF NOT EXISTS(SELECT 1 FROM #Q) THROW 51005,N'No hay comprobantes en Contabilidad para revertir.',1;
 DECLARE q CURSOR LOCAL STATIC FOR SELECT HechoId FROM #Q ORDER BY Inicio DESC,HechoId DESC;OPEN q;FETCH NEXT FROM q INTO @Id;
 WHILE @@FETCH_STATUS=0 BEGIN EXEC sys.sp_executesql N'EXEC SigavContabilidad.dbo.usp_Cn_QuitarHecho @U,@I,@T',N'@U int,@I int,@T nvarchar(500)',@UsuarioId,@Id,@Motivo;FETCH NEXT FROM q INTO @Id;END;CLOSE q;DEALLOCATE q;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContabilizacion',ISNULL(@LiquidacionId,@EmpresaId),N'Revertir',(SELECT @Parte Parte,@EmpresaId EmpresaId,@Anio Anio,@Mes Mes,@LiquidacionId LiquidacionId,(SELECT Periodo,Documento FROM #Q ORDER BY Inicio FOR JSON PATH) Quitados FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo;
 COMMIT;
 SELECT Periodo,Documento FROM #Q ORDER BY Inicio;
 END TRY BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmContabilizacion',COALESCE(@LiquidacionId,@EmpresaId,0),N'Error',(SELECT N'Revertir' Accion,@Parte Parte,@EmpresaId EmpresaId,@Anio Anio,@Mes Mes,@LiquidacionId LiquidacionId,ERROR_NUMBER() Numero,ERROR_PROCEDURE() Procedimiento,ERROR_LINE() Linea FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),LEFT(ERROR_MESSAGE(),1000));
  THROW;
 END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_RevertirContabilizacion TO NmEjecutorProcesos;
GO
