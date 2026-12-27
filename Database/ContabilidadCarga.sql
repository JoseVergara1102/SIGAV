-- Carga histórica desde tablas de paso. Es repetible: agrega lo nuevo y reemplaza solo los documentos que cambiaron en el origen.
IF SCHEMA_ID(N'carga') IS NULL EXEC(N'CREATE SCHEMA carga');
GO
IF OBJECT_ID(N'carga.Movimiento',N'U') IS NULL
BEGIN
 CREATE TABLE carga.Cuenta(Codigo varchar(20),Nombre nvarchar(250),Detalle bit,Atributo int NULL,Tasa decimal(12,6) NULL,PorMil bit,Activo bit);
 CREATE TABLE carga.Tercero(OrigenId int PRIMARY KEY,Identificacion nvarchar(50),TipoId int NULL,Dv int NULL,Nombre nvarchar(250),Correo nvarchar(150) NULL,Telefono nvarchar(60) NULL,Direccion nvarchar(250) NULL,Tipo int NULL,DiasCliente int NULL,DiasProveedor int NULL);
 CREATE TABLE carga.Centro(OrigenId int PRIMARY KEY,Codigo nvarchar(20),Nombre nvarchar(150),PadreCodigo nvarchar(20) NULL,Grupo bit,Activo bit);
 CREATE TABLE carga.TipoDocumento(OrigenId int PRIMARY KEY,Codigo nvarchar(10),Nombre nvarchar(150),Consecutivo int,Categoria int NULL);
 CREATE TABLE carga.Auxiliar(OrigenId int PRIMARY KEY,Codigo nvarchar(100),Cuenta nvarchar(20) NULL,Nombre nvarchar(150) NULL);
 CREATE TABLE carga.CuentaBancaria(Codigo nvarchar(30),Nombre nvarchar(150),Tipo nvarchar(15),Numero nvarchar(50) NULL,Cuenta varchar(20));
 CREATE TABLE carga.Concepto(Codigo nvarchar(20),Nombre nvarchar(150),Cuenta varchar(20),Activo bit);
 CREATE TABLE carga.Exogena(Formato nvarchar(10),Concepto nvarchar(10),Nombre nvarchar(250));
 CREATE TABLE carga.Periodo(Id int PRIMARY KEY,Abierto bit);
 CREATE TABLE carga.Cierre(Anio int PRIMARY KEY,Utilidad varchar(20),Perdida varchar(20));
 CREATE TABLE carga.Documento(OrigenId int PRIMARY KEY,TipoOrigen int,Numero nvarchar(20),Fecha date,TerceroOrigen int,Detalle nvarchar(1000) NULL,ReversaOrigen int NULL,Fuente nvarchar(20) NULL,Referencia nvarchar(80) NULL,Creado datetime NULL);
 CREATE TABLE carga.Movimiento(OrigenId bigint,DocOrigen int,Cuenta varchar(20),TerceroOrigen int,CentroOrigen int NULL,AuxiliarOrigen int NULL,Fecha date,Valor decimal(19,4),Detalle nvarchar(300) NULL,DocRef nvarchar(50) NULL,FechaRef date NULL,Vence date NULL,Base decimal(19,4) NULL,Tasa decimal(18,8) NULL,Medio int NULL,RefPago nvarchar(60) NULL);
 CREATE TABLE carga.Apertura(Cuenta varchar(20),TerceroOrigen int,AuxiliarOrigen int NULL,DocRef nvarchar(50) NULL,FechaRef date NULL,Vence date NULL,Valor decimal(19,4));
 CREATE TABLE carga.Control(PeriodoId int,Cuenta varchar(20),Lineas int,Debito decimal(19,4),Neto decimal(19,4));
 CREATE TABLE carga.SaldoFinal(Cuenta varchar(20),TerceroOrigen int,Valor decimal(19,4));
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_VaciarCarga AS
BEGIN SET NOCOUNT ON;DECLARE @Q nvarchar(max);SELECT @Q=STRING_AGG(N'TRUNCATE TABLE carga.'+QUOTENAME(name)+N';',N'') FROM sys.tables WHERE schema_id=SCHEMA_ID(N'carga');EXEC(@Q);END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_AplicarCarga @UsuarioId int,@NitEmpresa nvarchar(50) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;SET LOCK_TIMEOUT 30000;
 DECLARE @M nvarchar(400),@Nuevos int=0,@Cambiados int=0,@Docs int,@Lin int,@Min int,@Anio int,@Id int,@Carga int,@Dif int,@Hasta date;
 IF NOT EXISTS(SELECT 1 FROM carga.Movimiento) OR NOT EXISTS(SELECT 1 FROM carga.Cuenta) THROW 51303,N'No hay datos en las tablas de paso.',1;
 IF EXISTS(SELECT 1 FROM carga.Movimiento m LEFT JOIN carga.Cuenta c ON c.Codigo=m.Cuenta LEFT JOIN carga.Tercero t ON t.OrigenId=m.TerceroOrigen LEFT JOIN carga.Documento d ON d.OrigenId=m.DocOrigen WHERE c.Codigo IS NULL OR t.OrigenId IS NULL OR d.OrigenId IS NULL) THROW 51303,N'La carga tiene movimientos sin cuenta, tercero o documento.',1;
 IF EXISTS(SELECT 1 FROM(SELECT DocOrigen FROM carga.Movimiento GROUP BY DocOrigen HAVING SUM(Valor)<>0)x) THROW 51303,N'La carga tiene documentos descuadrados.',1;
 UPDATE STATISTICS carga.Documento;UPDATE STATISTICS carga.Tercero;UPDATE STATISTICS carga.Auxiliar;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;EXEC sp_set_session_context N'Cn.Carga',1;
 -- Una misma identificación repetida en el origen se conserva como dos terceros; el segundo queda señalado para depurarlo.
 UPDATE t SET Identificacion=LEFT(t.Identificacion,35)+N'-DUP'+CONVERT(nvarchar(10),t.OrigenId) FROM carga.Tercero t WHERE EXISTS(SELECT 1 FROM carga.Tercero o WHERE o.Identificacion=t.Identificacion AND o.OrigenId<t.OrigenId);
 -- Maestros: solo agrega; lo que ya existe conserva los ajustes hechos en SIGAV.
 INSERT dbo.CnCuenta(Codigo,Nombre,Nivel,Detalle,Naturaleza,Tipo,ExigeCentro,ExigeDocumento,ExigeBase,ExigeAuxiliar,Tasa,Activo)
 SELECT c.Codigo,c.Nombre,(SELECT COUNT(*) FROM carga.Cuenta p WHERE p.Detalle=0 AND p.Codigo<>c.Codigo AND c.Codigo LIKE p.Codigo+'%')+1,c.Detalle,CASE WHEN LEFT(c.Codigo,1) IN('2','3','4','9') THEN 'C' ELSE 'D' END,
 CASE WHEN c.Detalle=0 THEN N'General' ELSE CASE c.Atributo WHEN 2 THEN N'PorCobrar' WHEN 3 THEN N'PorPagar' WHEN 4 THEN N'Inventario' WHEN 6 THEN N'Caja' WHEN 7 THEN N'Impuesto' WHEN 8 THEN N'Retencion' WHEN 10 THEN N'Diferido' WHEN 11 THEN N'ActivoFijo' WHEN 14 THEN N'Banco' WHEN 15 THEN N'Ingreso' WHEN 16 THEN N'Costo' WHEN 17 THEN N'Gasto' WHEN 19 THEN N'Anticipo' ELSE N'General' END END,
 IIF(c.Detalle=1 AND c.Atributo IN(15,16,17),1,0),IIF(c.Detalle=1 AND c.Atributo IN(2,3),1,0),IIF(c.Detalle=1 AND c.Atributo IN(7,8),1,0),IIF(c.Detalle=1 AND c.Atributo=5,1,0),NULLIF(CASE WHEN c.PorMil=1 THEN c.Tasa*100 ELSE c.Tasa END,0),c.Activo FROM carga.Cuenta c WHERE NOT EXISTS(SELECT 1 FROM dbo.CnCuenta x WHERE x.Codigo=c.Codigo);
 UPDATE c SET PadreId=p.Id FROM dbo.CnCuenta c CROSS APPLY(SELECT TOP(1) Id FROM dbo.CnCuenta p WHERE p.Detalle=0 AND p.Codigo<>c.Codigo AND c.Codigo LIKE p.Codigo+'%' ORDER BY LEN(p.Codigo) DESC)p WHERE c.PadreId IS NULL;
 INSERT dbo.CnTercero(TipoIdentificacion,Identificacion,DigitoVerificacion,Nombre,Correo,Telefono,Direccion,EsCliente,EsProveedor,DiasCredito,OrigenId)
 SELECT CASE t.TipoId WHEN 6 THEN N'NIT' WHEN 3 THEN N'CC' WHEN 2 THEN N'TI' WHEN 1 THEN N'RC' ELSE N'OTRO' END,t.Identificacion,CASE WHEN t.TipoId=6 THEN dbo.fn_Cn_Digito(t.Identificacion) END,t.Nombre,t.Correo,t.Telefono,t.Direccion,IIF(t.Tipo IN(2,4),1,0),IIF(t.Tipo IN(3,4),1,0),CASE WHEN ISNULL(NULLIF(t.DiasProveedor,0),t.DiasCliente) BETWEEN 1 AND 720 THEN ISNULL(NULLIF(t.DiasProveedor,0),t.DiasCliente) ELSE 30 END,t.OrigenId FROM carga.Tercero t WHERE NOT EXISTS(SELECT 1 FROM dbo.CnTercero x WHERE x.OrigenId=t.OrigenId) AND NOT EXISTS(SELECT 1 FROM dbo.CnTercero x WHERE x.Identificacion=t.Identificacion);
 UPDATE x SET OrigenId=t.OrigenId FROM dbo.CnTercero x JOIN carga.Tercero t ON t.Identificacion=x.Identificacion WHERE x.OrigenId IS NULL;
 INSERT dbo.CnCentro(Codigo,Nombre,Detalle,Activo,OrigenId) SELECT Codigo,Nombre,IIF(Grupo=1,0,1),Activo,OrigenId FROM carga.Centro c WHERE NOT EXISTS(SELECT 1 FROM dbo.CnCentro x WHERE x.Codigo=c.Codigo);
 UPDATE x SET PadreId=p.Id FROM dbo.CnCentro x JOIN carga.Centro c ON c.OrigenId=x.OrigenId JOIN dbo.CnCentro p ON p.Codigo=c.PadreCodigo AND p.Id<>x.Id AND p.Detalle=0 WHERE x.PadreId IS NULL;
 INSERT dbo.CnTipoDocumento(Codigo,Nombre,Clase,Consecutivo,Manual,OrigenId) SELECT Codigo,Nombre,CASE WHEN Codigo IN(N'01',N'ANR',N'ZX',N'25',N'26',N'38',N'39') THEN N'Recaudo' WHEN Codigo=N'02' THEN N'Egreso' WHEN Codigo IN(N'23',N'41',N'34',N'51',N'53',N'RF') THEN N'Causacion' WHEN Codigo IN(N'FE',N'FV',N'13',N'88') THEN N'Factura' WHEN Codigo IN(N'16',N'36') THEN N'Radicacion' WHEN Codigo IN(N'19',N'20',N'100',N'101') THEN N'Glosa' WHEN Codigo IN(N'30',N'31',N'33',N'35',N'AP',N'SV',N'PM') THEN N'Inventario' WHEN Codigo IN(N'12',N'28',N'29') THEN N'Nomina' WHEN Codigo=N'40' THEN N'Diferido' WHEN Codigo IN(N'DV',N'AN') THEN N'Reversion' ELSE N'Nota' END,ISNULL(Consecutivo,0),1,OrigenId FROM carga.TipoDocumento c WHERE NOT EXISTS(SELECT 1 FROM dbo.CnTipoDocumento x WHERE x.Codigo=c.Codigo);
 UPDATE t SET ReversionId=r.Id FROM dbo.CnTipoDocumento t JOIN(VALUES(N'FE',N'DV'),(N'01',N'ANR'),(N'16',N'36'),(N'19',N'101'),(N'20',N'100'),(N'30',N'31'),(N'34',N'35'))v(A,B) ON v.A=t.Codigo JOIN dbo.CnTipoDocumento r ON r.Codigo=v.B WHERE t.ReversionId IS NULL;
 UPDATE t SET ReversionId=r.Id FROM dbo.CnTipoDocumento t JOIN dbo.CnTipoDocumento r ON r.Codigo=N'AN' WHERE t.ReversionId IS NULL AND t.OrigenId IS NOT NULL AND t.Clase NOT IN(N'Reversion',N'Cierre',N'Apertura') AND t.Codigo NOT IN(N'ANR',N'36',N'100',N'101',N'31',N'35');
 UPDATE t SET Consecutivo=c.Consecutivo FROM dbo.CnTipoDocumento t JOIN carga.TipoDocumento c ON c.Codigo=t.Codigo WHERE c.Consecutivo>t.Consecutivo;
 -- Los auxiliares de copagos y anticipos identifican pacientes: se conserva el código, no el nombre.
 INSERT dbo.CnAuxiliar(Codigo,Nombre,OrigenId) SELECT Codigo,ISNULL(NULLIF(Nombre,N''),N'Auxiliar '+Codigo),OrigenId FROM carga.Auxiliar a WHERE NOT EXISTS(SELECT 1 FROM dbo.CnAuxiliar x WHERE x.OrigenId=a.OrigenId);
 INSERT dbo.CnPeriodo(Id,Estado,Cerrado,UsuarioId,Motivo) SELECT p.Id,IIF(p.Abierto=1,N'Abierto',N'Cerrado'),IIF(p.Abierto=1,NULL,SYSDATETIMEOFFSET()),@UsuarioId,N'Estado tomado de la carga histórica' FROM carga.Periodo p WHERE NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo x WHERE x.Id=p.Id);
 INSERT dbo.CnCuentaBancaria(Codigo,Nombre,Tipo,Numero,CuentaId,ConciliaDesde) SELECT b.Codigo,b.Nombre,b.Tipo,b.Numero,c.Id,(SELECT MIN(Id) FROM dbo.CnPeriodo WHERE Estado=N'Abierto') FROM carga.CuentaBancaria b JOIN dbo.CnCuenta c ON c.Codigo=b.Cuenta WHERE NOT EXISTS(SELECT 1 FROM dbo.CnCuentaBancaria x WHERE x.CuentaId=c.Id OR x.Codigo=b.Codigo) AND EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Estado=N'Abierto');
 INSERT dbo.CnConcepto(Codigo,Nombre,CuentaId,Activo) SELECT k.Codigo,k.Nombre,c.Id,k.Activo FROM carga.Concepto k JOIN dbo.CnCuenta c ON c.Codigo=k.Cuenta AND c.Detalle=1 WHERE NOT EXISTS(SELECT 1 FROM dbo.CnConcepto x WHERE x.Codigo=k.Codigo);
 INSERT dbo.CnExogena(Formato,Concepto,Nombre) SELECT Formato,Concepto,Nombre FROM carga.Exogena e WHERE NOT EXISTS(SELECT 1 FROM dbo.CnExogena x WHERE x.Formato=e.Formato AND x.Concepto=e.Concepto);
 -- Parámetros iniciales, solo si están vacíos.
 UPDATE p SET Valor=v.V FROM dbo.CnParametro p JOIN(SELECT N'EmpresaNit' K,CONVERT(nvarchar(200),(SELECT Identificacion FROM dbo.CnTercero WHERE Identificacion=@NitEmpresa)) V UNION ALL SELECT N'CuentaUtilidad',(SELECT TOP(1) Utilidad FROM carga.Cierre ORDER BY Anio DESC) UNION ALL SELECT N'CuentaPerdida',(SELECT TOP(1) Perdida FROM carga.Cierre ORDER BY Anio DESC) UNION ALL SELECT N'CuentaProveedor',(SELECT TOP(1) m.Cuenta FROM carga.Movimiento m JOIN carga.Documento d ON d.OrigenId=m.DocOrigen JOIN carga.TipoDocumento t ON t.OrigenId=d.TipoOrigen AND t.Codigo=N'23' JOIN carga.Cuenta c ON c.Codigo=m.Cuenta AND c.Atributo=3 GROUP BY m.Cuenta ORDER BY COUNT(*) DESC))v ON v.K=p.Clave WHERE p.Valor IS NULL;
 IF dbo.fn_Cn_Parametro(N'EmpresaNit') IS NULL THROW 51303,N'La empresa no existe entre los terceros de la carga.',1;
 -- Documentos nuevos o modificados.
 SELECT DocOrigen,COUNT(*) Lineas,SUM(CASE WHEN Valor>0 THEN Valor ELSE 0 END) Total INTO #m FROM carga.Movimiento GROUP BY DocOrigen;CREATE UNIQUE CLUSTERED INDEX x ON #m(DocOrigen);
 SELECT d.OrigenId,CONVERT(bigint,BINARY_CHECKSUM(d.TipoOrigen,d.Numero,d.Fecha,d.TerceroOrigen,d.Detalle))*4294967296+CONVERT(bigint,x.H) Huella,m.Total,m.Lineas INTO #d FROM carga.Documento d JOIN #m m ON m.DocOrigen=d.OrigenId JOIN(SELECT DocOrigen,CHECKSUM_AGG(BINARY_CHECKSUM(Cuenta,TerceroOrigen,CentroOrigen,AuxiliarOrigen,Fecha,Valor,DocRef,Vence,Base,Tasa,Medio)) H FROM carga.Movimiento GROUP BY DocOrigen)x ON x.DocOrigen=d.OrigenId;CREATE UNIQUE CLUSTERED INDEX x ON #d(OrigenId);
 SELECT d.Id INTO #c FROM dbo.CnDocumento d JOIN #d n ON n.OrigenId=d.OrigenId WHERE d.HuellaOrigen<>n.Huella;SET @Cambiados=@@ROWCOUNT;
 IF EXISTS(SELECT 1 FROM #c c JOIN dbo.CnMovimiento m ON m.DocumentoId=c.Id JOIN dbo.CnCruce x ON x.MovimientoId=m.Id) THROW 51303,N'Un documento modificado en el origen ya está cruzado en una conciliación bancaria. Libera el cruce y repite la carga.',1;
 SELECT DISTINCT d.Fecha INTO #f FROM dbo.CnDocumento d JOIN #c c ON c.Id=d.Id;
 DELETE m FROM dbo.CnMovimiento m JOIN #c c ON c.Id=m.DocumentoId;
 UPDATE x SET TipoId=t.Id,Numero=d.Numero,Fecha=d.Fecha,PeriodoId=YEAR(d.Fecha)*100+MONTH(d.Fecha),TerceroId=ter.Id,Detalle=ISNULL(NULLIF(d.Detalle,N''),t.Nombre),Total=n.Total,HuellaOrigen=n.Huella FROM dbo.CnDocumento x JOIN #c c ON c.Id=x.Id JOIN carga.Documento d ON d.OrigenId=x.OrigenId JOIN #d n ON n.OrigenId=d.OrigenId JOIN carga.TipoDocumento ot ON ot.OrigenId=d.TipoOrigen JOIN dbo.CnTipoDocumento t ON t.Codigo=ot.Codigo JOIN dbo.CnTercero ter ON ter.OrigenId=d.TerceroOrigen;
 ;WITH n(TipoId,Numero,PeriodoId,Fecha,TerceroId,Detalle,Estado,Total,Origen,ClaveHecho,OrigenId,HuellaOrigen,UsuarioId,Creado,ContabilizadoPor,Contabilizado) AS(SELECT t.Id,d.Numero,YEAR(d.Fecha)*100+MONTH(d.Fecha),d.Fecha,ter.Id,ISNULL(NULLIF(d.Detalle,N''),t.Nombre),N'Contabilizado',n.Total,N'Importado',CASE WHEN d.Fuente IS NOT NULL AND d.Referencia IS NOT NULL THEN N'Asistencial|'+d.Fuente+N'|'+d.Referencia END,d.OrigenId,n.Huella,@UsuarioId,ISNULL(TODATETIMEOFFSET(d.Creado,'-05:00'),SYSDATETIMEOFFSET()),@UsuarioId,SYSDATETIMEOFFSET() FROM carga.Documento d JOIN #d n ON n.OrigenId=d.OrigenId JOIN carga.TipoDocumento ot ON ot.OrigenId=d.TipoOrigen JOIN dbo.CnTipoDocumento t ON t.Codigo=ot.Codigo JOIN dbo.CnTercero ter ON ter.OrigenId=d.TerceroOrigen WHERE NOT EXISTS(SELECT 1 FROM dbo.CnDocumento x WHERE x.OrigenId=d.OrigenId)) SELECT * INTO #n FROM n OPTION(HASH JOIN,RECOMPILE);
 INSERT dbo.CnDocumento(TipoId,Numero,PeriodoId,Fecha,TerceroId,Detalle,Estado,Total,Origen,ClaveHecho,OrigenId,HuellaOrigen,UsuarioId,Creado,ContabilizadoPor,Contabilizado) SELECT TipoId,Numero,PeriodoId,Fecha,TerceroId,Detalle,Estado,Total,Origen,ClaveHecho,OrigenId,HuellaOrigen,UsuarioId,Creado,ContabilizadoPor,Contabilizado FROM #n ORDER BY Fecha,OrigenId OPTION(RECOMPILE);SET @Nuevos=@@ROWCOUNT;
 SELECT d.Id,d.OrigenId INTO #i FROM dbo.CnDocumento d WHERE d.OrigenId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnMovimiento m WHERE m.DocumentoId=d.Id);CREATE UNIQUE CLUSTERED INDEX x ON #i(OrigenId);
 ;WITH n(DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago) AS(SELECT i.Id,ROW_NUMBER() OVER(PARTITION BY m.DocOrigen ORDER BY m.OrigenId),m.Fecha,YEAR(m.Fecha)*100+MONTH(m.Fecha),c.Id,t.Id,k.Id,a.Id,m.Valor,m.Detalle,m.DocRef,m.FechaRef,m.Vence,m.Base,m.Tasa,CASE WHEN m.Medio=5 THEN N'Efectivo' WHEN m.Medio IN(2,3) THEN N'Cheque' WHEN m.Medio IN(1,4) THEN N'Consignacion' WHEN m.Medio=9 THEN N'Transferencia' WHEN m.Medio IS NOT NULL THEN N'Otro' END,m.RefPago FROM carga.Movimiento m JOIN #i i ON i.OrigenId=m.DocOrigen JOIN dbo.CnCuenta c ON c.Codigo=m.Cuenta JOIN dbo.CnTercero t ON t.OrigenId=m.TerceroOrigen LEFT JOIN carga.Centro ok ON ok.OrigenId=m.CentroOrigen LEFT JOIN dbo.CnCentro k ON k.Codigo=ok.Codigo LEFT JOIN dbo.CnAuxiliar a ON a.OrigenId=m.AuxiliarOrigen) SELECT * INTO #l FROM n OPTION(HASH JOIN,RECOMPILE);
 -- Primera carga: los índices y los saldos se construyen una sola vez, al final de la inserción.
 DECLARE @Inicial bit=IIF(EXISTS(SELECT 1 FROM dbo.CnMovimiento),0,1);
 IF @Inicial=1
 BEGIN
  EXEC(N'ALTER INDEX UX_vw_Cn_Saldo ON dbo.vw_Cn_Saldo DISABLE;ALTER INDEX IX_CnMovimiento_Documento ON dbo.CnMovimiento DISABLE;ALTER INDEX IX_CnMovimiento_Cuenta ON dbo.CnMovimiento DISABLE;ALTER INDEX IX_CnMovimiento_Referencia ON dbo.CnMovimiento DISABLE;ALTER INDEX IX_CnMovimiento_Base ON dbo.CnMovimiento DISABLE;');
 END;
 INSERT dbo.CnMovimiento WITH(TABLOCK)(DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago) SELECT DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago FROM #l ORDER BY DocumentoId,Linea OPTION(RECOMPILE);DROP TABLE #l;
 IF @Inicial=1
 BEGIN
  EXEC(N'ALTER INDEX IX_CnMovimiento_Documento ON dbo.CnMovimiento REBUILD;ALTER INDEX IX_CnMovimiento_Cuenta ON dbo.CnMovimiento REBUILD;ALTER INDEX IX_CnMovimiento_Referencia ON dbo.CnMovimiento REBUILD;ALTER INDEX IX_CnMovimiento_Base ON dbo.CnMovimiento REBUILD;ALTER INDEX UX_vw_Cn_Saldo ON dbo.vw_Cn_Saldo REBUILD;');
 END;
 UPDATE r SET ReversaDeId=o.Id FROM dbo.CnDocumento r JOIN carga.Documento d ON d.OrigenId=r.OrigenId JOIN dbo.CnDocumento o ON o.OrigenId=d.ReversaOrigen WHERE d.ReversaOrigen IS NOT NULL AND r.ReversaDeId IS NULL OPTION(RECOMPILE);
 UPDATE o SET Estado=N'Reversado',ReversadoPorId=r.Id FROM dbo.CnDocumento o JOIN(SELECT ReversaDeId,MIN(Id) Id FROM dbo.CnDocumento WHERE Origen=N'Importado' AND ReversaDeId IS NOT NULL GROUP BY ReversaDeId)r ON r.ReversaDeId=o.Id WHERE o.Estado=N'Contabilizado';
 -- Apertura inicial: una sola vez.
 SELECT @Min=MIN(YEAR(Fecha)) FROM carga.Movimiento;
 IF NOT EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE PeriodoId=@Min*100) AND EXISTS(SELECT 1 FROM carga.Apertura)
 BEGIN
  IF (SELECT SUM(Valor) FROM carga.Apertura)<>0 THROW 51303,N'La apertura importada está descuadrada.',1;
  INSERT dbo.CnDocumento(TipoId,Numero,PeriodoId,Fecha,TerceroId,Detalle,Estado,Total,Origen,UsuarioId,ContabilizadoPor,Contabilizado) SELECT t.Id,CONVERT(nvarchar(4),@Min),@Min*100,DATEFROMPARTS(@Min,1,1),e.Id,N'Saldos de apertura del año '+CONVERT(nvarchar(4),@Min),N'Contabilizado',(SELECT SUM(Valor) FROM carga.Apertura WHERE Valor>0),N'Importado',@UsuarioId,@UsuarioId,SYSDATETIMEOFFSET() FROM dbo.CnTipoDocumento t CROSS JOIN dbo.CnTercero e WHERE t.Codigo=N'SI' AND e.Identificacion=dbo.fn_Cn_Parametro(N'EmpresaNit');SET @Id=SCOPE_IDENTITY();
  INSERT dbo.CnMovimiento(DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence) SELECT @Id,ROW_NUMBER() OVER(ORDER BY a.Cuenta,a.TerceroOrigen,a.DocRef),DATEFROMPARTS(@Min,1,1),@Min*100,c.Id,t.Id,x.Id,a.Valor,N'Saldo de apertura',a.DocRef,a.FechaRef,a.Vence FROM carga.Apertura a JOIN dbo.CnCuenta c ON c.Codigo=a.Cuenta JOIN dbo.CnTercero t ON t.OrigenId=a.TerceroOrigen LEFT JOIN dbo.CnAuxiliar x ON x.OrigenId=a.AuxiliarOrigen;
 END;
 -- Cierres anuales del origen, recalculados si cambió el año.
 DECLARE @Ut nvarchar(200)=dbo.fn_Cn_Parametro(N'CuentaUtilidad'),@Pe nvarchar(200)=dbo.fn_Cn_Parametro(N'CuentaPerdida'),@U varchar(20),@P varchar(20);
 DECLARE a CURSOR LOCAL STATIC FOR SELECT Anio,Utilidad,Perdida FROM carga.Cierre ORDER BY Anio;OPEN a;FETCH NEXT FROM a INTO @Anio,@U,@P;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SET @Id=NULL;SELECT @Id=Id FROM dbo.CnDocumento WHERE PeriodoId=@Anio*100+13 AND Origen=N'Importado';
  IF ISNULL((SELECT SUM(ABS(V)) FROM(SELECT SUM(s.Valor) V FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId WHERE c.Clase IN('4','5','6','7') AND s.PeriodoId BETWEEN @Anio*100 AND @Anio*100+13 GROUP BY s.CuentaId,s.TerceroId,s.CentroId)x),0)<>0
  BEGIN
   IF @Id IS NOT NULL BEGIN DELETE dbo.CnMovimiento WHERE DocumentoId=@Id;DELETE dbo.CnDocumento WHERE Id=@Id;END;
   UPDATE dbo.CnParametro SET Valor=CASE Clave WHEN N'CuentaUtilidad' THEN @U ELSE @P END WHERE Clave IN(N'CuentaUtilidad',N'CuentaPerdida');
   EXEC dbo.usp_Cn_CerrarAnio @UsuarioId,@Anio,N'Importado',@Id OUTPUT;
  END;
  FETCH NEXT FROM a INTO @Anio,@U,@P;
 END;CLOSE a;DEALLOCATE a;
 UPDATE dbo.CnParametro SET Valor=CASE Clave WHEN N'CuentaUtilidad' THEN @Ut ELSE @Pe END WHERE Clave IN(N'CuentaUtilidad',N'CuentaPerdida');
 EXEC dbo.usp_Cn_SembrarReglas;
 -- Control independiente: totales del origen por mes y cuenta frente al libro de SIGAV, y saldo final por cuenta y tercero.
 SELECT s.PeriodoId,c.Codigo,SUM(s.Debito) Debito,SUM(s.Valor) Neto,SUM(s.Lineas) Lineas INTO #s FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId WHERE s.PeriodoId%100 BETWEEN 1 AND 12 GROUP BY s.PeriodoId,c.Codigo;
 IF EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Origen NOT IN(N'Importado') AND Estado IN(N'Contabilizado',N'Reversado'))
 BEGIN DELETE #s;INSERT #s SELECT m.PeriodoId,c.Codigo,SUM(CASE WHEN m.Valor>0 THEN m.Valor ELSE 0 END),SUM(m.Valor),COUNT(*) FROM dbo.CnMovimiento m JOIN dbo.CnDocumento d ON d.Id=m.DocumentoId AND d.OrigenId IS NOT NULL JOIN dbo.CnCuenta c ON c.Id=m.CuentaId GROUP BY m.PeriodoId,c.Codigo;END;
 SELECT ISNULL(o.PeriodoId,s.PeriodoId) PeriodoId,ISNULL(o.Lineas,0) Lineas,ISNULL(o.Debito,0) DO,ISNULL(s.Debito,0) DS,CASE WHEN ISNULL(o.Debito,0)<>ISNULL(s.Debito,0) OR ISNULL(o.Neto,0)<>ISNULL(s.Neto,0) OR ISNULL(o.Lineas,0)<>ISNULL(s.Lineas,0) THEN 1 ELSE 0 END Mal INTO #x FROM carga.Control o FULL JOIN #s s ON s.PeriodoId=o.PeriodoId AND s.Codigo=o.Cuenta;
 SELECT @Docs=COUNT(*) FROM carga.Documento;SELECT @Lin=COUNT(*),@Hasta=MAX(Fecha) FROM carga.Movimiento;SELECT @Dif=ISNULL(SUM(Mal),0) FROM #x;
 IF @Dif>0 BEGIN SET @M=N'La carga no coincide con el origen en '+CONVERT(nvarchar(10),@Dif)+N' combinaciones de mes y cuenta. No se aplicó.';THROW 51303,@M,1;END;
 DECLARE @SF int=(SELECT COUNT(*) FROM(SELECT Cuenta,TerceroOrigen,Valor FROM carga.SaldoFinal)o FULL JOIN(SELECT c.Codigo,t.OrigenId,SUM(m.Valor) Valor FROM dbo.vw_Cn_Saldo m WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=m.CuentaId JOIN dbo.CnTercero t ON t.Id=m.TerceroId WHERE c.Clase IN('1','2','8','9') AND m.PeriodoId<=YEAR(@Hasta)*100+MONTH(@Hasta) GROUP BY c.Codigo,t.OrigenId)s ON s.Codigo=o.Cuenta AND s.OrigenId=o.TerceroOrigen WHERE ABS(ISNULL(o.Valor,0)-ISNULL(s.Valor,0))>0.01);
 INSERT dbo.CnCarga(UsuarioId,Documentos,Lineas,Nuevos,Cambiados,HastaFecha,Diferencias,Resumen) SELECT @UsuarioId,@Docs,@Lin,@Nuevos,@Cambiados,@Hasta,@SF,(SELECT @Docs Documentos,@Lin Lineas,@Nuevos Nuevos,@Cambiados Cambiados,@SF SaldosConDiferencia,(SELECT COUNT(*) FROM dbo.CnDocumento d WHERE d.OrigenId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM carga.Documento o WHERE o.OrigenId=d.OrigenId)) FaltanEnOrigen FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);SET @Carga=SCOPE_IDENTITY();
 INSERT dbo.CnControlCarga(CargaId,PeriodoId,Lineas,DebitoOrigen,DebitoSigav,CuentasConDiferencia) SELECT @Carga,PeriodoId,SUM(Lineas),SUM(DO),SUM(DS),SUM(Mal) FROM #x GROUP BY PeriodoId;
 EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Carga',@Carga,N'Aplicar';
 EXEC sp_set_session_context N'Cn.Carga',NULL;COMMIT;SELECT Resumen,Id FROM dbo.CnCarga WHERE Id=@Carga;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC sp_set_session_context N'Cn.Carga',NULL;THROW;END CATCH;
END;
GO
