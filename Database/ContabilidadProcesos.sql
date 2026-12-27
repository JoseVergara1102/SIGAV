-- Revisión completa de un borrador. Devuelve todos los problemas a la vez; contabilizar exige que no haya ninguno.
CREATE OR ALTER FUNCTION dbo.fn_Cn_Problemas(@Id int) RETURNS @P TABLE(Linea int NOT NULL,Mensaje nvarchar(400) NOT NULL) AS
BEGIN
 DECLARE @Periodo int,@Fecha date,@Origen nvarchar(20),@Reversa int,@Clase nvarchar(20),@Tercero bit;
 SELECT @Periodo=d.PeriodoId,@Fecha=d.Fecha,@Origen=d.Origen,@Reversa=d.ReversaDeId,@Clase=t.Clase,@Tercero=x.Activo FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId JOIN dbo.CnTercero x ON x.Id=d.TerceroId WHERE d.Id=@Id;
 DECLARE @N int,@Suma decimal(19,4),@Db decimal(19,4);
 SELECT @N=COUNT(*),@Suma=ISNULL(SUM(Valor),0),@Db=ISNULL(SUM(CASE WHEN Valor>0 THEN Valor END),0) FROM dbo.CnLinea WHERE DocumentoId=@Id;
 IF @N<2 INSERT @P VALUES(0,N'El comprobante necesita al menos dos líneas.');
 IF @Suma<>0 INSERT @P VALUES(0,N'El comprobante está descuadrado: débitos '+FORMAT(@Db,N'N2',N'es-CO')+N', créditos '+FORMAT(@Db-@Suma,N'N2',N'es-CO')+N'.');
 IF @Origen=N'Cierre' RETURN;
 IF NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=@Periodo AND Estado=N'Abierto') INSERT @P VALUES(0,N'El periodo '+STUFF(CONVERT(nvarchar(6),@Periodo),5,0,N'-')+N' no está abierto.');
 IF @Reversa IS NULL AND @Tercero=0 INSERT @P VALUES(0,N'El tercero del comprobante está inactivo.');
 INSERT @P SELECT l.Linea,N'Cuenta '+c.Codigo+N': '+v.Mensaje
 FROM dbo.CnLinea l JOIN dbo.CnCuenta c ON c.Id=l.CuentaId JOIN dbo.CnTercero x ON x.Id=l.TerceroId LEFT JOIN dbo.CnCentro k ON k.Id=l.CentroId
 CROSS APPLY(VALUES
  (CASE WHEN l.Valor=0 THEN 1 ELSE 0 END,N'el valor no puede ser cero.'),
  (CASE WHEN l.Valor<>ROUND(l.Valor,2) AND @Reversa IS NULL AND @Origen IN(N'Manual',N'Tesoreria',N'Causacion',N'Diferido') THEN 1 ELSE 0 END,N'usa máximo dos decimales.'),
  (CASE WHEN c.Detalle=0 THEN 1 ELSE 0 END,N'es una cuenta de grupo y no recibe movimientos.'),
  (CASE WHEN c.Activo=0 AND @Reversa IS NULL THEN 1 ELSE 0 END,N'está inactiva.'),
  (CASE WHEN c.BloqueadaHasta>=@Fecha THEN 1 ELSE 0 END,N'está bloqueada para esta fecha.'),
  (CASE WHEN x.Activo=0 AND @Reversa IS NULL THEN 1 ELSE 0 END,N'el tercero '+x.Identificacion+N' está inactivo.'),
  (CASE WHEN c.ExigeCentro=1 AND l.CentroId IS NULL THEN 1 ELSE 0 END,N'exige centro de costo.'),
  (CASE WHEN l.CentroId IS NOT NULL AND (k.Detalle=0 OR k.Activo=0) AND @Reversa IS NULL THEN 1 ELSE 0 END,N'el centro de costo es de grupo o está inactivo.'),
  (CASE WHEN c.ExigeDocumento=1 AND (l.DocRef IS NULL OR l.FechaRef IS NULL OR l.Vence IS NULL) THEN 1 ELSE 0 END,N'exige documento, fecha del documento y vencimiento.'),
  (CASE WHEN l.Vence<l.FechaRef AND @Reversa IS NULL THEN 1 ELSE 0 END,N'el vencimiento es anterior a la fecha del documento.'),
  (CASE WHEN c.ExigeAuxiliar=1 AND l.AuxiliarId IS NULL THEN 1 ELSE 0 END,N'exige auxiliar.'),
  (CASE WHEN c.Tipo IN(N'Caja',N'Banco') AND l.MedioPago IS NULL THEN 1 ELSE 0 END,N'exige medio de pago.'),
  (CASE WHEN c.ExigeBase=1 AND (ISNULL(l.Base,0)=0 OR ISNULL(l.Tasa,0)=0) THEN 1 ELSE 0 END,N'exige base y tasa.'),
  (CASE WHEN c.ExigeBase=1 AND l.Base<>0 AND l.Tasa<>0 AND ABS(ABS(l.Base)*l.Tasa/100-ABS(l.Valor))>1 THEN 1 ELSE 0 END,N'el valor no coincide con la base por la tasa.')
 )v(Falla,Mensaje) WHERE l.DocumentoId=@Id AND v.Falla=1;
 -- Un abono no supera el saldo del documento que cruza.
 INSERT @P SELECT n.Linea,N'Documento '+n.DocRef+N' en '+c.Codigo+N': el abono de '+FORMAT(ABS(n.Valor),N'N2',N'es-CO')+N' supera el saldo de '+FORMAT(ABS(ISNULL(s.Saldo,0)),N'N2',N'es-CO')+N'.'
 FROM(SELECT MIN(Linea) Linea,CuentaId,TerceroId,DocRef,SUM(Valor) Valor FROM dbo.CnLinea WHERE DocumentoId=@Id AND DocRef IS NOT NULL GROUP BY CuentaId,TerceroId,DocRef)n JOIN dbo.CnCuenta c ON c.Id=n.CuentaId AND c.Tipo IN(N'PorCobrar',N'PorPagar')
 OUTER APPLY(SELECT SUM(m.Valor) Saldo FROM dbo.CnMovimiento m WHERE m.CuentaId=n.CuentaId AND m.TerceroId=n.TerceroId AND m.DocRef=n.DocRef)s
 WHERE (c.Tipo=N'PorCobrar' AND n.Valor<0 AND ISNULL(s.Saldo,0)+n.Valor<-0.01) OR (c.Tipo=N'PorPagar' AND n.Valor>0 AND ISNULL(s.Saldo,0)+n.Valor>0.01);
 IF @Clase=N'Causacion' AND @Reversa IS NULL
  INSERT @P SELECT MIN(l.Linea),N'La factura '+l.DocRef+N' de este proveedor ya está registrada.' FROM dbo.CnLinea l JOIN dbo.CnCuenta c ON c.Id=l.CuentaId AND c.Tipo=N'PorPagar'
  WHERE l.DocumentoId=@Id AND l.Valor<0 AND EXISTS(SELECT 1 FROM dbo.CnCuenta cc JOIN dbo.CnMovimiento m ON m.CuentaId=cc.Id AND m.TerceroId=l.TerceroId AND m.DocRef=l.DocRef AND m.Valor<0 JOIN dbo.CnDocumento d ON d.Id=m.DocumentoId AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL WHERE cc.Tipo=N'PorPagar') GROUP BY l.DocRef;
 RETURN;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Asentar @UsuarioId int,@Id int AS
BEGIN
 SET NOCOUNT ON;IF @@TRANCOUNT=0 THROW 51303,N'La contabilización requiere una transacción.',1;
 DECLARE @M nvarchar(2000),@N int,@TipoId int,@Num int;
 IF NOT EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Estado=N'Borrador') THROW 51303,N'Solo se contabiliza un borrador.',1;
 SELECT @N=COUNT(*) FROM dbo.fn_Cn_Problemas(@Id);
 IF @N>0 BEGIN SELECT @M=STRING_AGG(CASE WHEN Linea>0 THEN N'Línea '+CONVERT(nvarchar(6),Linea)+N'. ' ELSE N'' END+Mensaje,N' ') FROM(SELECT TOP(4) * FROM dbo.fn_Cn_Problemas(@Id) ORDER BY Linea)x;IF @N>4 SET @M+=N' Hay '+CONVERT(nvarchar(6),@N-4)+N' observaciones más.';THROW 51303,@M,1;END;
 SELECT @TipoId=TipoId FROM dbo.CnDocumento WHERE Id=@Id;
 UPDATE dbo.CnTipoDocumento SET @Num=Consecutivo=Consecutivo+1 WHERE Id=@TipoId;
 WHILE EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE TipoId=@TipoId AND Numero=CONVERT(nvarchar(20),@Num)) UPDATE dbo.CnTipoDocumento SET @Num=Consecutivo=Consecutivo+1 WHERE Id=@TipoId;
 INSERT dbo.CnMovimiento(DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago)
 SELECT l.DocumentoId,l.Linea,d.Fecha,d.PeriodoId,l.CuentaId,l.TerceroId,l.CentroId,l.AuxiliarId,l.Valor,l.Detalle,l.DocRef,l.FechaRef,l.Vence,l.Base,l.Tasa,l.MedioPago,l.RefPago FROM dbo.CnLinea l JOIN dbo.CnDocumento d ON d.Id=l.DocumentoId WHERE l.DocumentoId=@Id ORDER BY l.Linea;
 UPDATE dbo.CnDocumento SET Numero=CONVERT(nvarchar(20),@Num),Estado=N'Contabilizado',ContabilizadoPor=@UsuarioId,Contabilizado=SYSDATETIMEOFFSET(),Total=(SELECT SUM(Valor) FROM dbo.CnLinea WHERE DocumentoId=@Id AND Valor>0) WHERE Id=@Id;
 DELETE dbo.CnLinea WHERE DocumentoId=@Id;
 EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Documento',@Id,N'Contabilizar';
END;
GO
-- Guarda un borrador. Acepta identificadores o códigos (cuenta, tercero y centro) para pegar desde una hoja de cálculo.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Preparar @UsuarioId int,@Id int OUTPUT,@Version binary(8)=NULL,@Solicitud uniqueidentifier=NULL,@Datos nvarchar(max),@Lineas nvarchar(max),@Origen nvarchar(20)=N'Manual',@Clave nvarchar(130)=NULL AS
BEGIN
 SET NOCOUNT ON;DECLARE @M nvarchar(1000);IF @@TRANCOUNT=0 THROW 51303,N'El borrador requiere una transacción.',1;
 IF ISJSON(@Datos)<>1 OR ISJSON(@Lineas)<>1 THROW 51303,N'Los datos del comprobante no son válidos.',1;
 IF LEFT(LTRIM(@Lineas),1)<>N'[' THROW 51303,N'Los movimientos deben ser una lista de líneas.',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@Lineas) a CROSS APPLY OPENJSON(a.value) WITH(Debito nvarchar(100),Credito nvarchar(100),Base nvarchar(100),Tasa nvarchar(100),Cuenta nvarchar(100),Tercero nvarchar(100),Centro nvarchar(100),FechaRef nvarchar(100),Vence nvarchar(100))j
  WHERE LEN(j.Cuenta)>20 OR LEN(j.Tercero)>50 OR LEN(j.Centro)>20
  OR (NULLIF(j.Debito,N'') IS NOT NULL AND (TRY_CONVERT(decimal(19,4),j.Debito) IS NULL OR TRY_CONVERT(decimal(38,10),j.Debito)<>TRY_CONVERT(decimal(19,4),j.Debito)))
  OR (NULLIF(j.Credito,N'') IS NOT NULL AND (TRY_CONVERT(decimal(19,4),j.Credito) IS NULL OR TRY_CONVERT(decimal(38,10),j.Credito)<>TRY_CONVERT(decimal(19,4),j.Credito)))
  OR (NULLIF(j.Base,N'') IS NOT NULL AND TRY_CONVERT(decimal(19,4),j.Base) IS NULL)
  OR (NULLIF(j.Tasa,N'') IS NOT NULL AND TRY_CONVERT(decimal(18,8),j.Tasa) IS NULL)
  OR (NULLIF(j.FechaRef,N'') IS NOT NULL AND TRY_CONVERT(date,j.FechaRef) IS NULL)
  OR (NULLIF(j.Vence,N'') IS NOT NULL AND TRY_CONVERT(date,j.Vence) IS NULL))
  THROW 51303,N'Una línea contiene códigos demasiado largos, valores inválidos, más de cuatro decimales o fechas inexistentes. Corrígela antes de guardar.',1;
 DECLARE @Tipo int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TipoId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Tercero int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TerceroId')),@Detalle nvarchar(1000)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Detalle'))),N'');
 IF NOT EXISTS(SELECT 1 FROM dbo.CnTipoDocumento WHERE Id=@Tipo AND Activo=1 AND (Manual=1 OR @Origen<>N'Manual')) THROW 51303,N'Selecciona un tipo de documento activo.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CnTercero WHERE Id=@Tercero) THROW 51303,N'Selecciona el tercero del comprobante.',1;
 IF @Fecha IS NULL OR @Fecha<'20000101' OR @Fecha>='21000101' OR @Detalle IS NULL THROW 51303,N'Indica la fecha y la descripción del comprobante.',1;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Version=@Version) THROW 51304,N'El comprobante cambió o no existe. Recarga la página.',1;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Estado=N'Borrador') THROW 51303,N'Solo se edita un borrador.',1;
 IF ISNULL(@Id,0)=0 AND @Solicitud IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Solicitud=@Solicitud) BEGIN SELECT @Id=Id FROM dbo.CnDocumento WHERE Solicitud=@Solicitud;RETURN;END;
 DECLARE @L TABLE(Linea int IDENTITY PRIMARY KEY,CuentaId int,Cuenta nvarchar(20),TerceroId int,Tercero nvarchar(50),CentroId int,Centro nvarchar(20),AuxiliarId int,Debito decimal(19,4),Credito decimal(19,4),Detalle nvarchar(300),DocRef nvarchar(50),FechaRef date,Vence date,Base decimal(19,4),Tasa decimal(18,8),MedioPago nvarchar(20),RefPago nvarchar(60));
 INSERT @L SELECT NULLIF(TRY_CONVERT(int,j.CuentaId),0),NULLIF(LTRIM(RTRIM(j.Cuenta)),N''),NULLIF(TRY_CONVERT(int,j.TerceroId),0),NULLIF(LTRIM(RTRIM(j.Tercero)),N''),NULLIF(TRY_CONVERT(int,j.CentroId),0),NULLIF(LTRIM(RTRIM(j.Centro)),N''),NULLIF(TRY_CONVERT(int,j.AuxiliarId),0),ISNULL(TRY_CONVERT(decimal(19,4),NULLIF(j.Debito,N'')),0),ISNULL(TRY_CONVERT(decimal(19,4),NULLIF(j.Credito,N'')),0),NULLIF(LTRIM(RTRIM(j.Detalle)),N''),NULLIF(UPPER(LTRIM(RTRIM(j.DocRef))),N''),TRY_CONVERT(date,NULLIF(j.FechaRef,N'')),TRY_CONVERT(date,NULLIF(j.Vence,N'')),NULLIF(TRY_CONVERT(decimal(19,4),NULLIF(j.Base,N'')),0),NULLIF(TRY_CONVERT(decimal(18,8),NULLIF(j.Tasa,N'')),0),NULLIF(j.MedioPago,N''),NULLIF(LTRIM(RTRIM(j.RefPago)),N'')
 FROM OPENJSON(@Lineas) a CROSS APPLY OPENJSON(a.value) WITH(CuentaId nvarchar(20),Cuenta nvarchar(20),TerceroId nvarchar(20),Tercero nvarchar(50),CentroId nvarchar(20),Centro nvarchar(20),AuxiliarId nvarchar(20),Debito nvarchar(40),Credito nvarchar(40),Detalle nvarchar(300),DocRef nvarchar(50),FechaRef nvarchar(30),Vence nvarchar(30),Base nvarchar(40),Tasa nvarchar(40),MedioPago nvarchar(20),RefPago nvarchar(60)) j ORDER BY CONVERT(int,a.[key]);
 IF (SELECT COUNT(*) FROM @L) NOT BETWEEN 1 AND 5000 THROW 51303,N'Agrega entre 1 y 5.000 líneas.',1;
 UPDATE l SET CuentaId=c.Id FROM @L l JOIN dbo.CnCuenta c ON c.Codigo=l.Cuenta WHERE l.CuentaId IS NULL;
 UPDATE l SET TerceroId=t.Id FROM @L l JOIN dbo.CnTercero t ON t.Identificacion=l.Tercero WHERE l.TerceroId IS NULL;
 UPDATE l SET CentroId=c.Id FROM @L l JOIN dbo.CnCentro c ON c.Codigo=l.Centro WHERE l.CentroId IS NULL;
 UPDATE @L SET TerceroId=@Tercero WHERE TerceroId IS NULL AND Tercero IS NULL;
 SELECT TOP(1) @M=N'Línea '+CONVERT(nvarchar(6),Linea)+N': '+CASE WHEN c.Id IS NULL THEN N'la cuenta '+ISNULL(l.Cuenta,N'')+N' no existe.' WHEN t.Id IS NULL THEN N'el tercero '+ISNULL(l.Tercero,N'')+N' no existe.' WHEN l.Centro IS NOT NULL AND l.CentroId IS NULL THEN N'el centro '+l.Centro+N' no existe.' ELSE N'indica un valor positivo en débito o en crédito, no en ambos.' END
 FROM @L l LEFT JOIN dbo.CnCuenta c ON c.Id=l.CuentaId LEFT JOIN dbo.CnTercero t ON t.Id=l.TerceroId WHERE c.Id IS NULL OR t.Id IS NULL OR (l.Centro IS NOT NULL AND l.CentroId IS NULL) OR l.Debito<0 OR l.Credito<0 OR (l.Debito>0 AND l.Credito>0) ORDER BY Linea;
 IF @M IS NOT NULL THROW 51303,@M,1;
 IF ISNULL(@Id,0)=0 BEGIN INSERT dbo.CnDocumento(TipoId,PeriodoId,Fecha,TerceroId,Detalle,Origen,ClaveHecho,Solicitud,UsuarioId) VALUES(@Tipo,YEAR(@Fecha)*100+MONTH(@Fecha),@Fecha,@Tercero,@Detalle,@Origen,@Clave,@Solicitud,@UsuarioId);SET @Id=SCOPE_IDENTITY();END
 ELSE BEGIN UPDATE dbo.CnDocumento SET TipoId=@Tipo,PeriodoId=YEAR(@Fecha)*100+MONTH(@Fecha),Fecha=@Fecha,TerceroId=@Tercero,Detalle=@Detalle WHERE Id=@Id;DELETE dbo.CnLinea WHERE DocumentoId=@Id;END;
 INSERT dbo.CnLinea(DocumentoId,Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago) SELECT @Id,Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Debito-Credito,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago FROM @L;
 UPDATE dbo.CnDocumento SET Total=ISNULL((SELECT SUM(Valor) FROM dbo.CnLinea WHERE DocumentoId=@Id AND Valor>0),0) WHERE Id=@Id;
 SET @M=NULL;DECLARE @Foto nvarchar(max)=(SELECT l.Linea,l.CuentaId,l.TerceroId,l.CentroId,l.Valor,l.DocRef,l.Base,l.Tasa FROM dbo.CnLinea l WHERE l.DocumentoId=@Id ORDER BY l.Linea FOR JSON PATH);
 EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Documento',@Id,N'Guardar',NULL,@Foto;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_GuardarDocumento @UsuarioId int,@Id int=0,@Version binary(8)=NULL,@Solicitud uniqueidentifier=NULL,@Datos nvarchar(max),@Lineas nvarchar(max) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @A nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.comprobantes',@A;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;EXEC dbo.usp_Cn_Preparar @UsuarioId,@Id OUTPUT,@Version,@Solicitud,@Datos,@Lineas;COMMIT;SELECT @Id Id;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Reversar @UsuarioId int,@Id int,@Fecha date,@Motivo nvarchar(500),@Nuevo int OUTPUT AS
BEGIN
 SET NOCOUNT ON;IF @@TRANCOUNT=0 THROW 51303,N'La reversión requiere una transacción.',1;
 DECLARE @Origen nvarchar(20),@Tipo int,@Codigo nvarchar(40),@Original date;
 SELECT @Origen=d.Origen,@Tipo=ISNULL(t.ReversionId,t.Id),@Codigo=t.Codigo+N'-'+d.Numero,@Original=d.Fecha FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE d.Id=@Id AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL;
 IF @Codigo IS NULL THROW 51303,N'Solo se reversa un comprobante contabilizado que no sea una reversión.',1;
 IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51303,N'Indica el motivo de la reversión.',1;
 IF @Origen=N'Importado' AND ISNULL(dbo.fn_Cn_Parametro(N'LibroOficial'),N'No')<>N'Sí' THROW 51303,N'Este comprobante viene del sistema de origen, que sigue siendo el libro oficial. Corrígelo allí y repite la carga.',1;
 IF @Fecha IS NULL OR @Fecha<@Original THROW 51303,N'La reversión no puede tener una fecha anterior al comprobante original.',1;
 IF EXISTS(SELECT 1 FROM dbo.CnMovimiento m JOIN dbo.CnCruce x ON x.MovimientoId=m.Id WHERE m.DocumentoId=@Id) THROW 51303,N'El comprobante está cruzado en una conciliación bancaria. Libera el cruce antes de reversarlo.',1;
 INSERT dbo.CnDocumento(TipoId,PeriodoId,Fecha,TerceroId,Detalle,Origen,ReversaDeId,UsuarioId,Motivo) SELECT @Tipo,YEAR(@Fecha)*100+MONTH(@Fecha),@Fecha,TerceroId,LEFT(N'Reversión de '+@Codigo+N'. '+@Motivo,1000),CASE WHEN Origen=N'Importado' THEN N'Manual' ELSE Origen END,@Id,@UsuarioId,@Motivo FROM dbo.CnDocumento WHERE Id=@Id;SET @Nuevo=SCOPE_IDENTITY();
 INSERT dbo.CnLinea(DocumentoId,Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago) SELECT @Nuevo,ROW_NUMBER() OVER(ORDER BY Linea,Id),CuentaId,TerceroId,CentroId,AuxiliarId,-Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago FROM dbo.CnMovimiento WHERE DocumentoId=@Id;
 EXEC dbo.usp_Cn_Asentar @UsuarioId,@Nuevo;
 UPDATE dbo.CnDocumento SET Estado=N'Reversado',ReversadoPorId=@Nuevo WHERE Id=@Id;
 UPDATE dbo.CnDiferidoCuota SET DocumentoId=NULL WHERE DocumentoId=@Id;
 UPDATE dbo.CnHecho SET Estado=N'Omitido',Mensaje=N'El comprobante '+@Codigo+N' fue reversado. Se conserva el vínculo y no se contabiliza nuevamente el mismo hecho.' WHERE DocumentoId=@Id;
 EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Documento',@Id,N'Reversar',@Motivo;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_ProcesarDocumento @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Fecha date=NULL,@Motivo nvarchar(500)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @P nvarchar(20)=CASE @Accion WHEN N'Contabilizar' THEN N'Aprobar' WHEN N'Copiar' THEN N'Crear' ELSE N'Anular' END,@R int=@Id;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.comprobantes',@P;
 IF @Accion NOT IN(N'Contabilizar',N'Descartar',N'Reversar',N'Copiar') THROW 51303,N'Operación inválida.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Version=@Version) THROW 51304,N'El comprobante cambió o no existe. Recarga la página.',1;
 IF EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Origen=N'Cierre') THROW 51303,N'El cierre anual se administra desde Periodos y cierre.',1;
 IF @Accion=N'Contabilizar' EXEC dbo.usp_Cn_Asentar @UsuarioId,@Id;
 IF @Accion=N'Reversar' EXEC dbo.usp_Cn_Reversar @UsuarioId,@Id,@Fecha,@Motivo,@R OUTPUT;
 IF @Accion=N'Descartar'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Estado=N'Borrador') THROW 51303,N'Solo se descarta un borrador.',1;
  IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51303,N'Indica el motivo para descartar.',1;
  UPDATE dbo.CnDocumento SET Estado=N'Descartado',Motivo=@Motivo WHERE Id=@Id;UPDATE dbo.CnDiferidoCuota SET DocumentoId=NULL WHERE DocumentoId=@Id;UPDATE dbo.CnHecho SET Estado=N'Pendiente',DocumentoId=NULL WHERE DocumentoId=@Id;
  EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Documento',@Id,N'Descartar',@Motivo;
 END;
 IF @Accion=N'Copiar'
 BEGIN
  IF (SELECT COUNT(*) FROM dbo.CnMovimiento WHERE DocumentoId=@Id)+(SELECT COUNT(*) FROM dbo.CnLinea WHERE DocumentoId=@Id) NOT BETWEEN 1 AND 5000 THROW 51303,N'El comprobante no tiene líneas para copiar o supera 5.000.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE d.Id=@Id AND t.Manual=0) THROW 51303,N'Este tipo de documento no admite registro manual.',1;
  INSERT dbo.CnDocumento(TipoId,PeriodoId,Fecha,TerceroId,Detalle,UsuarioId,Total) SELECT TipoId,YEAR(GETDATE())*100+MONTH(GETDATE()),CONVERT(date,GETDATE()),TerceroId,Detalle,@UsuarioId,Total FROM dbo.CnDocumento WHERE Id=@Id;SET @R=SCOPE_IDENTITY();
  INSERT dbo.CnLinea(DocumentoId,Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago) SELECT @R,ROW_NUMBER() OVER(ORDER BY Linea),CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,NULL FROM(SELECT Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago FROM dbo.CnMovimiento WHERE DocumentoId=@Id UNION ALL SELECT Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago FROM dbo.CnLinea WHERE DocumentoId=@Id)x;
  EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Documento',@R,N'Copiar';
 END;
 COMMIT;SELECT @R Id;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Recaudos y pagos: cruza documentos abiertos, registra anticipos y otros conceptos, y calcula la línea de caja o banco.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Tesoreria @UsuarioId int,@Solicitud uniqueidentifier,@Datos nvarchar(max),@Cruces nvarchar(max),@Otros nvarchar(max)=N'[]' AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.tesoreria',N'Crear';
 DECLARE @Clase nvarchar(10)=JSON_VALUE(@Datos,'$.Clase'),@Banco int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaBancariaId')),@Medio nvarchar(20)=JSON_VALUE(@Datos,'$.MedioPago'),@Ref nvarchar(60)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.RefPago'))),N''),@Tercero int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TerceroId')),@Anticipo decimal(18,2)=ISNULL(TRY_CONVERT(decimal(18,2),JSON_VALUE(@Datos,'$.Anticipo')),0),@Id int=0,@Tipo int,@Cuenta int,@CtaAnt int,@S int,@Total decimal(19,4),@Lineas nvarchar(max),@Cab nvarchar(max);
 IF @Clase NOT IN(N'Recaudo',N'Pago') OR @Clase IS NULL THROW 51303,N'Indica si registras un recaudo o un pago.',1;
 IF ISJSON(@Cruces)<>1 OR ISJSON(@Otros)<>1 THROW 51303,N'Los datos no son válidos.',1;
 IF @Anticipo<0 THROW 51303,N'El anticipo no puede ser negativo.',1;
 IF @Medio IN(N'Cheque',N'Transferencia',N'Consignacion') AND @Ref IS NULL THROW 51303,N'Indica el número del cheque, transferencia o consignación.',1;
 SELECT @Cuenta=CuentaId FROM dbo.CnCuentaBancaria WHERE Id=@Banco AND Activo=1;IF @Cuenta IS NULL THROW 51303,N'Selecciona la caja o el banco.',1;
 SELECT @Tipo=Id FROM dbo.CnTipoDocumento WHERE Codigo=dbo.fn_Cn_Parametro(CASE @Clase WHEN N'Recaudo' THEN N'TipoRecaudo' ELSE N'TipoPago' END) AND Activo=1;IF @Tipo IS NULL THROW 51303,N'Configura el tipo de documento de tesorería en Parámetros.',1;
 SET @S=CASE @Clase WHEN N'Recaudo' THEN -1 ELSE 1 END;
 DECLARE @T TABLE(Orden int IDENTITY PRIMARY KEY,CuentaId int,CentroId int,Valor decimal(19,4),Detalle nvarchar(300),DocRef nvarchar(50),FechaRef date,Vence date,Base decimal(19,4),Tasa decimal(18,8));
 INSERT @T(CuentaId,Valor,Detalle,DocRef,FechaRef,Vence) SELECT c.Id,@S*j.Valor,CASE @Clase WHEN N'Recaudo' THEN N'Abono a ' ELSE N'Pago de ' END+j.DocRef,j.DocRef,ISNULL(f.FechaRef,f.Fecha),COALESCE(f.Vence,f.FechaRef,f.Fecha) FROM OPENJSON(@Cruces) WITH(CuentaId int,DocRef nvarchar(50),Valor decimal(18,2)) j JOIN dbo.CnCuenta c ON c.Id=j.CuentaId AND c.Tipo=CASE @Clase WHEN N'Recaudo' THEN N'PorCobrar' ELSE N'PorPagar' END CROSS APPLY(SELECT MIN(FechaRef) FechaRef,MIN(Vence) Vence,MIN(Fecha) Fecha FROM dbo.CnMovimiento m WHERE m.CuentaId=c.Id AND m.TerceroId=@Tercero AND m.DocRef=j.DocRef)f WHERE j.Valor>0 AND f.Fecha IS NOT NULL;
 IF (SELECT COUNT(*) FROM @T)<>(SELECT COUNT(*) FROM OPENJSON(@Cruces) WITH(Valor decimal(18,2)) WHERE ISNULL(Valor,0)<>0) THROW 51303,N'Un documento cruzado no existe, no corresponde al tercero o tiene un valor inválido.',1;
 IF @Anticipo>0
 BEGIN
  SELECT @CtaAnt=Id FROM dbo.CnCuenta WHERE Codigo=dbo.fn_Cn_Parametro(CASE @Clase WHEN N'Recaudo' THEN N'CuentaAnticipoCliente' ELSE N'CuentaAnticipoProveedor' END);IF @CtaAnt IS NULL THROW 51303,N'Configura la cuenta de anticipos en Parámetros.',1;
  INSERT @T(CuentaId,Valor,Detalle) VALUES(@CtaAnt,@S*@Anticipo,CASE @Clase WHEN N'Recaudo' THEN N'Anticipo recibido' ELSE N'Anticipo entregado' END);
 END;
 -- Retenciones, descuentos, comisiones u otros: valor positivo al débito y negativo al crédito.
 INSERT @T(CuentaId,CentroId,Valor,Detalle,Base,Tasa) SELECT CuentaId,NULLIF(CentroId,0),Valor,LEFT(NULLIF(Detalle,N''),300),NULLIF(Base,0),NULLIF(Tasa,0) FROM OPENJSON(@Otros) WITH(CuentaId int,CentroId int,Valor decimal(18,2),Detalle nvarchar(300),Base decimal(19,4),Tasa decimal(18,8)) WHERE ISNULL(Valor,0)<>0;
 SELECT @Total=-SUM(Valor) FROM @T;
 IF @Total IS NULL OR @Total*@S>=0 THROW 51303,N'El valor neto en caja o banco debe ser mayor que cero.',1;
 INSERT @T(CuentaId,Valor,Detalle) VALUES(@Cuenta,@Total,CASE @Clase WHEN N'Recaudo' THEN N'Ingreso de recaudo' ELSE N'Salida por pago' END);
 SELECT @Lineas=(SELECT t.CuentaId,@Tercero TerceroId,t.CentroId,CASE WHEN t.Valor>0 THEN t.Valor ELSE 0 END Debito,CASE WHEN t.Valor<0 THEN -t.Valor ELSE 0 END Credito,t.Detalle,t.DocRef,t.FechaRef,t.Vence,t.Base,t.Tasa,CASE WHEN c.Tipo IN(N'Caja',N'Banco') THEN @Medio END MedioPago,CASE WHEN c.Tipo IN(N'Caja',N'Banco') THEN @Ref END RefPago FROM @T t JOIN dbo.CnCuenta c ON c.Id=t.CuentaId ORDER BY t.Orden FOR JSON PATH);
 SET @Cab=JSON_MODIFY(@Datos,'$.TipoId',@Tipo);
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;EXEC dbo.usp_Cn_Preparar @UsuarioId,@Id OUTPUT,NULL,@Solicitud,@Cab,@Lineas,N'Tesoreria';COMMIT;SELECT @Id Id;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Factura de proveedor por conceptos: calcula IVA, retención en la fuente e ICA según la base mínima acumulada por cuenta y tasa.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Causar @UsuarioId int,@Solicitud uniqueidentifier,@Datos nvarchar(max),@Items nvarchar(max) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.causacion',N'Crear';
 DECLARE @Tercero int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TerceroId')),@Factura nvarchar(50)=NULLIF(UPPER(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Factura')))),N''),@FF date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.FechaFactura')),@Vence date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Vence')),@Auto bit,@Tipo int,@Pred int,@Id int=0,@Lineas nvarchar(max),@Cab nvarchar(max);
 IF @Factura IS NULL OR @FF IS NULL OR @Vence IS NULL OR @Vence<@FF THROW 51303,N'Indica factura, fecha y un vencimiento posterior o igual.',1;
 IF TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha'))<@FF THROW 51303,N'La fecha contable no puede ser anterior a la factura.',1;
 SELECT @Auto=Autorretenedor FROM dbo.CnTercero WHERE Id=@Tercero AND Activo=1;IF @Auto IS NULL THROW 51303,N'Selecciona un proveedor activo.',1;
 SELECT @Tipo=Id FROM dbo.CnTipoDocumento WHERE Codigo=dbo.fn_Cn_Parametro(N'TipoCausacion') AND Activo=1;IF @Tipo IS NULL THROW 51303,N'Configura el tipo de documento de causación en Parámetros.',1;
 SELECT @Pred=Id FROM dbo.CnCuenta WHERE Codigo=dbo.fn_Cn_Parametro(N'CuentaProveedor');
 IF ISJSON(@Items)<>1 THROW 51303,N'Los conceptos no son válidos.',1;
 DECLARE @I TABLE(Orden int IDENTITY PRIMARY KEY,ConceptoId int,CentroId int,Detalle nvarchar(300),Base decimal(18,2),IvaTasa decimal(9,4));
 INSERT @I SELECT ConceptoId,NULLIF(CentroId,0),NULLIF(LTRIM(RTRIM(Detalle)),N''),Base,ISNULL(IvaTasa,0) FROM OPENJSON(@Items) WITH(ConceptoId int,CentroId int,Detalle nvarchar(300),Base decimal(18,2),IvaTasa decimal(9,4));
 IF NOT EXISTS(SELECT 1 FROM @I) OR EXISTS(SELECT 1 FROM @I i LEFT JOIN dbo.CnConcepto c ON c.Id=i.ConceptoId AND c.Activo=1 WHERE c.Id IS NULL OR ISNULL(i.Base,0)<=0 OR i.IvaTasa NOT BETWEEN 0 AND 100) THROW 51303,N'Cada línea necesita un concepto activo y una base mayor que cero.',1;
 DECLARE @T TABLE(Orden int IDENTITY PRIMARY KEY,CuentaId int,CentroId int,Valor decimal(19,4),Detalle nvarchar(300),Doc bit,Base decimal(19,4),Tasa decimal(18,8));
 -- Sin cuenta de IVA descontable, el impuesto hace parte del costo o gasto.
 INSERT @T SELECT c.CuentaId,i.CentroId,i.Base+CASE WHEN c.CuentaIvaId IS NULL THEN ROUND(i.Base*i.IvaTasa/100,2) ELSE 0 END,ISNULL(i.Detalle,c.Nombre),0,NULL,NULL FROM @I i JOIN dbo.CnConcepto c ON c.Id=i.ConceptoId ORDER BY i.Orden;
 INSERT @T SELECT c.CuentaIvaId,NULL,SUM(ROUND(i.Base*i.IvaTasa/100,2)),N'IVA descontable',0,SUM(i.Base),i.IvaTasa FROM @I i JOIN dbo.CnConcepto c ON c.Id=i.ConceptoId WHERE c.CuentaIvaId IS NOT NULL AND i.IvaTasa>0 GROUP BY c.CuentaIvaId,i.IvaTasa;
 IF @Auto=0 INSERT @T SELECT c.CuentaRetencionId,NULL,-ROUND(SUM(i.Base)*c.RetencionTasa/100,0),N'Retención en la fuente',0,SUM(i.Base),c.RetencionTasa FROM @I i JOIN dbo.CnConcepto c ON c.Id=i.ConceptoId WHERE c.CuentaRetencionId IS NOT NULL AND c.RetencionTasa>0 GROUP BY c.CuentaRetencionId,c.RetencionTasa HAVING SUM(i.Base)>=MAX(c.RetencionBase) AND ROUND(SUM(i.Base)*c.RetencionTasa/100,0)>0;
 INSERT @T SELECT c.CuentaIcaId,NULL,-ROUND(SUM(i.Base)*c.IcaTasa/100,0),N'Retención de ICA',0,SUM(i.Base),c.IcaTasa FROM @I i JOIN dbo.CnConcepto c ON c.Id=i.ConceptoId WHERE c.CuentaIcaId IS NOT NULL AND c.IcaTasa>0 GROUP BY c.CuentaIcaId,c.IcaTasa HAVING SUM(i.Base)>=MAX(c.IcaBase) AND ROUND(SUM(i.Base)*c.IcaTasa/100,0)>0;
 DECLARE @Pagar int=(SELECT TOP(1) ISNULL(c.CuentaPagarId,@Pred) FROM @I i JOIN dbo.CnConcepto c ON c.Id=i.ConceptoId ORDER BY i.Orden);IF @Pagar IS NULL THROW 51303,N'Configura la cuenta por pagar del concepto o la predeterminada.',1;
 INSERT @T SELECT @Pagar,NULL,-SUM(Valor),N'Factura '+@Factura,1,NULL,NULL FROM @T;
 SELECT @Lineas=(SELECT CuentaId,@Tercero TerceroId,CentroId,CASE WHEN Valor>0 THEN Valor ELSE 0 END Debito,CASE WHEN Valor<0 THEN -Valor ELSE 0 END Credito,Detalle,CASE WHEN Doc=1 THEN @Factura END DocRef,CASE WHEN Doc=1 THEN @FF END FechaRef,CASE WHEN Doc=1 THEN @Vence END Vence,Base,Tasa FROM @T ORDER BY Orden FOR JSON PATH);
 SET @Cab=JSON_MODIFY(JSON_MODIFY(@Datos,'$.TipoId',@Tipo),'$.Detalle',ISNULL(NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Detalle'))),N''),N'Causación de la factura '+@Factura));
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;EXEC dbo.usp_Cn_Preparar @UsuarioId,@Id OUTPUT,NULL,@Solicitud,@Cab,@Lineas,N'Causacion';COMMIT;SELECT @Id Id;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_ControlesPeriodo(@Periodo int) RETURNS TABLE AS RETURN
 SELECT 1 Orden,N'Comprobantes en borrador' Control,COUNT(*) Casos,CONVERT(bit,1) Bloquea FROM dbo.CnDocumento WHERE PeriodoId=@Periodo AND Estado=N'Borrador'
 UNION ALL SELECT 2,N'Hechos de otros módulos sin contabilizar',COUNT(*),1 FROM dbo.CnHecho WHERE Estado IN(N'Pendiente',N'Error') AND YEAR(Fecha)*100+MONTH(Fecha)=@Periodo
 UNION ALL SELECT 3,N'Cuotas de diferidos sin amortizar',COUNT(*),1 FROM dbo.CnDiferidoCuota q JOIN dbo.CnDiferido d ON d.Id=q.DiferidoId WHERE d.Estado=N'Activo' AND q.PeriodoId=@Periodo AND q.DocumentoId IS NULL
 UNION ALL SELECT 4,N'Diferencia entre débitos y créditos',CASE WHEN ISNULL(SUM(Valor),0)<>0 THEN 1 ELSE 0 END,1 FROM dbo.vw_Cn_Saldo WITH(NOEXPAND) WHERE PeriodoId=@Periodo
 UNION ALL SELECT 5,N'Meses anteriores del año sin cerrar',COUNT(*),1 FROM dbo.CnPeriodo WHERE Id<@Periodo AND Id/100=@Periodo/100 AND Estado=N'Abierto'
 UNION ALL SELECT 6,N'Bancos sin conciliación cerrada',COUNT(*),0 FROM dbo.CnCuentaBancaria b WHERE b.Activo=1 AND b.Tipo=N'Banco' AND b.ConciliaDesde<=@Periodo AND NOT EXISTS(SELECT 1 FROM dbo.CnConciliacion c WHERE c.CuentaBancariaId=b.Id AND c.PeriodoId=@Periodo AND c.Estado=N'Cerrada');
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_CerrarAnio @UsuarioId int,@Anio int,@Origen nvarchar(20)=N'Cierre',@Id int OUTPUT AS
BEGIN
 -- Deja en cero ingresos, gastos y costos en el periodo AAAA13 y lleva el resultado al patrimonio.
 SET NOCOUNT ON;IF @@TRANCOUNT=0 THROW 51303,N'El cierre requiere una transacción.',1;
 DECLARE @Empresa int=(SELECT Id FROM dbo.CnTercero WHERE Identificacion=dbo.fn_Cn_Parametro(N'EmpresaNit')),@Tipo int=(SELECT Id FROM dbo.CnTipoDocumento WHERE Codigo=dbo.fn_Cn_Parametro(N'TipoCierre')),@R decimal(19,4),@Cuenta int;
 IF EXISTS(SELECT 1 FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE t.Clase=N'Cierre' AND d.PeriodoId=@Anio*100+13 AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL) THROW 51303,N'El año ya está cerrado.',1;
 DECLARE @T TABLE(CuentaId int,TerceroId int,CentroId int,Valor decimal(19,4));
 INSERT @T SELECT s.CuentaId,s.TerceroId,s.CentroId,SUM(s.Valor) FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId WHERE c.Clase IN('4','5','6','7') AND s.PeriodoId BETWEEN @Anio*100 AND @Anio*100+13 GROUP BY s.CuentaId,s.TerceroId,s.CentroId HAVING SUM(s.Valor)<>0;
 IF NOT EXISTS(SELECT 1 FROM @T) THROW 51303,N'El año no tiene resultados para cerrar.',1;
 SELECT @R=SUM(Valor) FROM @T;
 SELECT @Cuenta=Id FROM dbo.CnCuenta WHERE Codigo=dbo.fn_Cn_Parametro(CASE WHEN @R>0 THEN N'CuentaPerdida' ELSE N'CuentaUtilidad' END) AND Detalle=1;
 IF @Empresa IS NULL OR @Cuenta IS NULL OR @Tipo IS NULL THROW 51303,N'Configura la empresa, las cuentas de resultado y el documento de cierre en Parámetros.',1;
 INSERT dbo.CnDocumento(TipoId,PeriodoId,Fecha,TerceroId,Detalle,Origen,UsuarioId) VALUES(@Tipo,@Anio*100+13,DATEFROMPARTS(@Anio,12,31),@Empresa,N'Cierre de resultados del año '+CONVERT(nvarchar(4),@Anio),N'Cierre',@UsuarioId);SET @Id=SCOPE_IDENTITY();
 INSERT dbo.CnLinea(DocumentoId,Linea,CuentaId,TerceroId,CentroId,Valor,Detalle) SELECT @Id,ROW_NUMBER() OVER(ORDER BY CuentaId,TerceroId,CentroId),CuentaId,TerceroId,CentroId,-Valor,N'Cierre '+CONVERT(nvarchar(4),@Anio) FROM @T;
 IF @R<>0 INSERT dbo.CnLinea(DocumentoId,Linea,CuentaId,TerceroId,Valor,Detalle) SELECT @Id,COUNT(*)+1,@Cuenta,@Empresa,@R,N'Resultado del ejercicio '+CONVERT(nvarchar(4),@Anio) FROM @T;
 EXEC dbo.usp_Cn_Asentar @UsuarioId,@Id;
 IF @Origen=N'Importado' UPDATE dbo.CnDocumento SET Origen=N'Importado' WHERE Id=@Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Periodo @UsuarioId int,@Accion nvarchar(20),@Periodo int,@Version binary(8)=NULL,@Motivo nvarchar(500)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @P nvarchar(20)=CASE @Accion WHEN N'PrepararAnio' THEN N'Crear' WHEN N'Reabrir' THEN N'Anular' WHEN N'ReabrirAnio' THEN N'Anular' ELSE N'Aprobar' END,@M nvarchar(1000),@Id int=@Periodo,@Anio int=CASE WHEN @Periodo>9999 THEN @Periodo/100 ELSE @Periodo END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.periodos',@P;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 IF @Accion=N'PrepararAnio'
 BEGIN
  IF @Anio NOT BETWEEN 2000 AND YEAR(GETDATE())+1 THROW 51303,N'Solo se prepara hasta el año siguiente.',1;
  INSERT dbo.CnPeriodo(Id) SELECT @Anio*100+n FROM(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12))x(n) WHERE NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=@Anio*100+n);
  IF @@ROWCOUNT=0 THROW 51303,N'El año ya tiene sus doce periodos.',1;
 END
 ELSE IF @Accion=N'Cerrar'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=@Periodo AND Version=@Version AND Estado=N'Abierto') THROW 51304,N'El periodo cambió o ya está cerrado.',1;
  IF EOMONTH(DATEFROMPARTS(@Periodo/100,@Periodo%100,1))>=CONVERT(date,GETDATE()) THROW 51303,N'Solo se cierra un mes terminado.',1;
  SELECT @M=STRING_AGG(Control+N': '+CONVERT(nvarchar(10),Casos),N'. ') FROM dbo.fn_Cn_ControlesPeriodo(@Periodo) WHERE Bloquea=1 AND Casos>0;
  IF @M IS NOT NULL BEGIN SET @M=N'El periodo tiene pendientes. '+@M+N'.';THROW 51303,@M,1;END;
  UPDATE dbo.CnPeriodo SET Estado=N'Cerrado',Cerrado=SYSDATETIMEOFFSET(),UsuarioId=@UsuarioId,Motivo=@Motivo WHERE Id=@Periodo;
 END
 ELSE IF @Accion=N'Reabrir'
 BEGIN
  IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51303,N'Indica el motivo de la reapertura.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=@Periodo AND Version=@Version AND Estado=N'Cerrado') THROW 51304,N'El periodo cambió o ya está abierto.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id>@Periodo AND Id/100=@Anio AND Estado=N'Cerrado') THROW 51303,N'Reabre primero los meses posteriores, del más reciente al más antiguo.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE t.Clase=N'Cierre' AND d.PeriodoId=@Anio*100+13 AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL) THROW 51303,N'El año tiene cierre anual. Reabre primero el año.',1;
  UPDATE dbo.CnPeriodo SET Estado=N'Abierto',Cerrado=NULL,UsuarioId=@UsuarioId,Motivo=@Motivo WHERE Id=@Periodo;
 END
 ELSE IF @Accion=N'CerrarAnio'
 BEGIN
  IF (SELECT COUNT(*) FROM dbo.CnPeriodo WHERE Id/100=@Anio AND Estado=N'Cerrado')<>12 THROW 51303,N'Cierra los doce meses antes del cierre anual.',1;
  EXEC dbo.usp_Cn_CerrarAnio @UsuarioId,@Anio,N'Cierre',@Id OUTPUT;
 END
 ELSE IF @Accion=N'ReabrirAnio'
 BEGIN
  IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51303,N'Indica el motivo de la reapertura.',1;
  DECLARE @C int,@Org nvarchar(20),@N int;SELECT @C=d.Id,@Org=d.Origen FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE t.Clase=N'Cierre' AND d.PeriodoId=@Anio*100+13 AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL;
  IF @C IS NULL THROW 51303,N'El año no tiene cierre anual.',1;IF @Org=N'Importado' THROW 51303,N'Este cierre viene de la carga histórica y solo cambia con una nueva carga.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE t.Clase=N'Cierre' AND d.PeriodoId>@Anio*100+13 AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL) THROW 51303,N'Hay un cierre anual posterior.',1;
  INSERT dbo.CnDocumento(TipoId,PeriodoId,Fecha,TerceroId,Detalle,Origen,ReversaDeId,UsuarioId,Motivo) SELECT TipoId,PeriodoId,Fecha,TerceroId,LEFT(N'Reapertura del año '+CONVERT(nvarchar(4),@Anio)+N'. '+@Motivo,1000),N'Cierre',Id,@UsuarioId,@Motivo FROM dbo.CnDocumento WHERE Id=@C;SET @N=SCOPE_IDENTITY();
  INSERT dbo.CnLinea(DocumentoId,Linea,CuentaId,TerceroId,CentroId,Valor,Detalle) SELECT @N,Linea,CuentaId,TerceroId,CentroId,-Valor,Detalle FROM dbo.CnMovimiento WHERE DocumentoId=@C;
  EXEC dbo.usp_Cn_Asentar @UsuarioId,@N;UPDATE dbo.CnDocumento SET Estado=N'Reversado',ReversadoPorId=@N WHERE Id=@C;SET @Id=@N;
 END
 ELSE THROW 51303,N'Operación inválida.',1;
 EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Periodo',@Periodo,@Accion,@Motivo;COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Diferido @UsuarioId int,@Accion nvarchar(20),@Id int=0,@Version binary(8)=NULL,@Datos nvarchar(max)=N'{}' AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @P nvarchar(20)=CASE @Accion WHEN N'Anular' THEN N'Anular' ELSE N'Crear' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.diferidos',@P;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 IF @Accion=N'Registrar'
 BEGIN
  DECLARE @Nombre nvarchar(200)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Nombre'))),N''),@Ter int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TerceroId')),@CD int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaDiferidoId')),@CR int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaResultadoId')),@Cen int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CentroId')),0),@Valor decimal(18,2)=TRY_CONVERT(decimal(18,2),JSON_VALUE(@Datos,'$.Valor')),@Cuotas int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Cuotas')),@Inicio int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Inicio')),@Doc nvarchar(50)=NULLIF(UPPER(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.DocRef')))),N'');
  IF @Nombre IS NULL OR ISNULL(@Valor,0)<=0 OR ISNULL(@Cuotas,0) NOT BETWEEN 1 AND 120 OR NOT EXISTS(SELECT 1 FROM dbo.CnTercero WHERE Id=@Ter AND Activo=1) THROW 51303,N'Indica nombre, tercero, valor y entre 1 y 120 cuotas.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=@Inicio AND Estado=N'Abierto') THROW 51303,N'El primer mes debe estar abierto.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@CD AND Detalle=1 AND Activo=1 AND Clase IN('1','2')) OR NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@CR AND Detalle=1 AND Activo=1 AND Clase IN('4','5','6','7')) THROW 51303,N'El diferido usa una cuenta de activo o pasivo y una de resultados.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@CR AND ExigeCentro=1) AND NOT EXISTS(SELECT 1 FROM dbo.CnCentro WHERE Id=@Cen AND Detalle=1 AND Activo=1) THROW 51303,N'La cuenta de resultados exige un centro de costo.',1;
  INSERT dbo.CnDiferido(Nombre,TerceroId,CuentaDiferidoId,CuentaResultadoId,CentroId,DocRef,Valor,Cuotas,Inicio,UsuarioId) VALUES(@Nombre,@Ter,@CD,@CR,@Cen,@Doc,@Valor,@Cuotas,@Inicio,@UsuarioId);SET @Id=SCOPE_IDENTITY();
  -- La última cuota absorbe el redondeo.
  INSERT dbo.CnDiferidoCuota(DiferidoId,Numero,PeriodoId,Valor) SELECT @Id,n,YEAR(f)*100+MONTH(f),CASE WHEN n=@Cuotas THEN @Valor-ROUND(@Valor/@Cuotas,2,1)*(@Cuotas-1) ELSE ROUND(@Valor/@Cuotas,2,1) END FROM(SELECT value n,DATEADD(month,value-1,DATEFROMPARTS(@Inicio/100,@Inicio%100,1)) f FROM GENERATE_SERIES(1,@Cuotas))x;
  EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Diferido',@Id,N'Registrar',NULL,@Datos;
 END
 ELSE IF @Accion=N'Anular'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.CnDiferido WHERE Id=@Id AND Version=@Version AND Estado=N'Activo') THROW 51304,N'El diferido cambió o ya está anulado.',1;
  UPDATE dbo.CnDiferido SET Estado=N'Anulado' WHERE Id=@Id;DECLARE @Mot nvarchar(500)=JSON_VALUE(@Datos,'$.Motivo');EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Diferido',@Id,N'Anular',@Mot;
 END
 ELSE IF @Accion=N'Amortizar'
 BEGIN
  DECLARE @Per int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Periodo')),@Emp int=(SELECT Id FROM dbo.CnTercero WHERE Identificacion=dbo.fn_Cn_Parametro(N'EmpresaNit')),@Tip int=(SELECT Id FROM dbo.CnTipoDocumento WHERE Codigo=dbo.fn_Cn_Parametro(N'TipoDiferido'));
  IF @Emp IS NULL OR @Tip IS NULL THROW 51303,N'Configura la empresa y el documento de amortización en Parámetros.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.CnDiferidoCuota q JOIN dbo.CnDiferido d ON d.Id=q.DiferidoId WHERE d.Estado=N'Activo' AND q.PeriodoId=@Per AND q.DocumentoId IS NULL) THROW 51303,N'No hay cuotas pendientes en ese periodo.',1;
  DECLARE @L nvarchar(max)=(SELECT * FROM(
   SELECT CASE WHEN c.Clase='1' THEN d.CuentaResultadoId ELSE d.CuentaDiferidoId END CuentaId,d.TerceroId,CASE WHEN c.Clase='1' THEN d.CentroId END CentroId,q.Valor Debito,0 Credito,LEFT(d.Nombre+N' · cuota '+CONVERT(nvarchar(4),q.Numero)+N' de '+CONVERT(nvarchar(4),d.Cuotas),300) Detalle,CASE WHEN c.Clase='2' THEN d.DocRef END DocRef FROM dbo.CnDiferidoCuota q JOIN dbo.CnDiferido d ON d.Id=q.DiferidoId JOIN dbo.CnCuenta c ON c.Id=d.CuentaDiferidoId WHERE d.Estado=N'Activo' AND q.PeriodoId=@Per AND q.DocumentoId IS NULL
   UNION ALL SELECT CASE WHEN c.Clase='1' THEN d.CuentaDiferidoId ELSE d.CuentaResultadoId END,d.TerceroId,CASE WHEN c.Clase='2' THEN d.CentroId END,0,q.Valor,LEFT(d.Nombre+N' · cuota '+CONVERT(nvarchar(4),q.Numero)+N' de '+CONVERT(nvarchar(4),d.Cuotas),300),CASE WHEN c.Clase='1' THEN d.DocRef END FROM dbo.CnDiferidoCuota q JOIN dbo.CnDiferido d ON d.Id=q.DiferidoId JOIN dbo.CnCuenta c ON c.Id=d.CuentaDiferidoId WHERE d.Estado=N'Activo' AND q.PeriodoId=@Per AND q.DocumentoId IS NULL)x FOR JSON PATH),
   @H nvarchar(max)=(SELECT @Tip TipoId,EOMONTH(DATEFROMPARTS(@Per/100,@Per%100,1)) Fecha,@Emp TerceroId,N'Amortización de diferidos '+STUFF(CONVERT(nvarchar(6),@Per),5,0,N'-') Detalle FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  SET @Id=0;EXEC dbo.usp_Cn_Preparar @UsuarioId,@Id OUTPUT,NULL,NULL,@H,@L,N'Diferido';
  UPDATE q SET DocumentoId=@Id FROM dbo.CnDiferidoCuota q JOIN dbo.CnDiferido d ON d.Id=q.DiferidoId WHERE d.Estado=N'Activo' AND q.PeriodoId=@Per AND q.DocumentoId IS NULL;
 END
 ELSE THROW 51303,N'Operación inválida.',1;
 COMMIT;SELECT @Id Id;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Partidas de la cuenta aún sin cruzar hasta el mes: libros (L) y extracto (E). Lo anterior a ConciliaDesde se da por conciliado.
CREATE OR ALTER FUNCTION dbo.fn_Cn_Pendientes(@Id int) RETURNS TABLE AS RETURN
 SELECT 'L' Lado,CONVERT(bigint,m.Id) Id,m.Fecha,LEFT(ISNULL(m.Detalle,d.Detalle),250) Descripcion,m.RefPago Referencia,CONVERT(decimal(18,2),m.Valor) Valor,d.Id DocumentoId,t.Codigo+N'-'+d.Numero Documento FROM dbo.CnConciliacion c JOIN dbo.CnCuentaBancaria b ON b.Id=c.CuentaBancariaId JOIN dbo.CnMovimiento m ON m.CuentaId=b.CuentaId AND m.PeriodoId BETWEEN b.ConciliaDesde AND c.PeriodoId JOIN dbo.CnDocumento d ON d.Id=m.DocumentoId JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId
 WHERE c.Id=@Id AND NOT EXISTS(SELECT 1 FROM dbo.CnCruce x JOIN dbo.CnConciliacion o ON o.Id=x.ConciliacionId WHERE x.MovimientoId=m.Id AND o.PeriodoId<=c.PeriodoId)
 UNION ALL SELECT 'E',e.Id,e.Fecha,e.Descripcion,e.Referencia,e.Valor,NULL,NULL FROM dbo.CnConciliacion c JOIN dbo.CnConciliacion a ON a.CuentaBancariaId=c.CuentaBancariaId AND a.PeriodoId<=c.PeriodoId JOIN dbo.CnExtracto e ON e.ConciliacionId=a.Id WHERE c.Id=@Id AND NOT EXISTS(SELECT 1 FROM dbo.CnCruce x JOIN dbo.CnConciliacion o ON o.Id=x.ConciliacionId WHERE x.ExtractoId=e.Id AND o.PeriodoId<=c.PeriodoId);
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_ResumenConciliacion(@Id int) RETURNS TABLE AS RETURN
 SELECT SaldoExtracto,SaldoLibros,PendienteLibros,PendienteExtracto,SaldoExtracto+PendienteLibros-PendienteExtracto-SaldoLibros Diferencia FROM(SELECT c.SaldoExtracto,
  CONVERT(decimal(18,2),ISNULL((SELECT SUM(s.Valor) FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) WHERE s.CuentaId=b.CuentaId AND s.PeriodoId<=c.PeriodoId),0)) SaldoLibros,
  ISNULL((SELECT SUM(Valor) FROM dbo.fn_Cn_Pendientes(@Id) WHERE Lado='L'),0) PendienteLibros,ISNULL((SELECT SUM(Valor) FROM dbo.fn_Cn_Pendientes(@Id) WHERE Lado='E'),0) PendienteExtracto FROM dbo.CnConciliacion c JOIN dbo.CnCuentaBancaria b ON b.Id=c.CuentaBancariaId WHERE c.Id=@Id)x;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Conciliar @UsuarioId int,@Accion nvarchar(20),@Id int=0,@Version binary(8)=NULL,@Datos nvarchar(max)=N'{}' AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @P nvarchar(20)=CASE @Accion WHEN N'Crear' THEN N'Crear' WHEN N'Cerrar' THEN N'Aprobar' WHEN N'Reabrir' THEN N'Anular' ELSE N'Editar' END,@Banco int,@Per int,@N int=0,@Dif decimal(18,2),@M nvarchar(400);EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.bancos',@P;
 IF ISJSON(@Datos)<>1 THROW 51303,N'Los datos no son válidos.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 IF @Accion=N'Crear'
 BEGIN
  SELECT @Banco=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaBancariaId')),@Per=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Periodo'));
  IF NOT EXISTS(SELECT 1 FROM dbo.CnCuentaBancaria WHERE Id=@Banco AND Tipo=N'Banco' AND Activo=1 AND ConciliaDesde<=@Per) OR NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo WHERE Id=@Per) THROW 51303,N'Selecciona un banco activo y un mes desde el inicio de su conciliación.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnConciliacion WHERE CuentaBancariaId=@Banco AND PeriodoId=@Per) THROW 51303,N'Ya existe una conciliación de ese banco y mes.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnConciliacion WHERE CuentaBancariaId=@Banco AND PeriodoId>@Per) THROW 51303,N'Hay una conciliación posterior de este banco.',1;
  INSERT dbo.CnConciliacion(CuentaBancariaId,PeriodoId,SaldoExtracto,Observacion,UsuarioId) VALUES(@Banco,@Per,ISNULL(TRY_CONVERT(decimal(18,2),JSON_VALUE(@Datos,'$.SaldoExtracto')),0),JSON_VALUE(@Datos,'$.Observacion'),@UsuarioId);SET @Id=SCOPE_IDENTITY();
 END
 ELSE
 BEGIN
  SELECT @Banco=CuentaBancariaId,@Per=PeriodoId FROM dbo.CnConciliacion WHERE Id=@Id AND Version=@Version;IF @Banco IS NULL THROW 51304,N'La conciliación cambió o no existe. Recarga la página.',1;
  IF @Accion<>N'Reabrir' AND NOT EXISTS(SELECT 1 FROM dbo.CnConciliacion WHERE Id=@Id AND Estado=N'Abierta') THROW 51303,N'La conciliación está cerrada.',1;
  IF @Accion=N'Extracto'
  BEGIN
   DECLARE @E TABLE(Fecha date,Descripcion nvarchar(250),Referencia nvarchar(60),Valor decimal(18,2));
   INSERT @E SELECT TRY_CONVERT(date,Fecha),NULLIF(LTRIM(RTRIM(Descripcion)),N''),NULLIF(LTRIM(RTRIM(Referencia)),N''),TRY_CONVERT(decimal(18,2),Valor) FROM OPENJSON(@Datos,'$.Items') WITH(Fecha nvarchar(30),Descripcion nvarchar(250),Referencia nvarchar(60),Valor nvarchar(40));
   IF NOT EXISTS(SELECT 1 FROM @E) OR EXISTS(SELECT 1 FROM @E WHERE Fecha IS NULL OR Descripcion IS NULL OR ISNULL(Valor,0)=0 OR YEAR(Fecha)*100+MONTH(Fecha)<>@Per) THROW 51303,N'Cada movimiento del extracto necesita fecha del mes, descripción y valor.',1;
   IF EXISTS(SELECT 1 FROM dbo.CnCruce x JOIN dbo.CnExtracto e ON e.Id=x.ExtractoId WHERE e.ConciliacionId=@Id) THROW 51303,N'Libera los cruces antes de reemplazar el extracto.',1;
   DELETE dbo.CnExtracto WHERE ConciliacionId=@Id;INSERT dbo.CnExtracto(ConciliacionId,Fecha,Descripcion,Referencia,Valor) SELECT @Id,* FROM @E;SET @N=@@ROWCOUNT;
   IF JSON_VALUE(@Datos,'$.SaldoExtracto') IS NOT NULL UPDATE dbo.CnConciliacion SET SaldoExtracto=TRY_CONVERT(decimal(18,2),JSON_VALUE(@Datos,'$.SaldoExtracto')) WHERE Id=@Id;
  END
  ELSE IF @Accion=N'Automatico'
  BEGIN
   -- Uno a uno: mismo valor y referencia; luego mismo valor en máximo cinco días, solo si no hay ambigüedad.
   DECLARE @C TABLE(L bigint,E int,G uniqueidentifier);
   ;WITH p AS(SELECT * FROM dbo.fn_Cn_Pendientes(@Id)),x AS(SELECT l.Id L,e.Id E,COUNT(*) OVER(PARTITION BY l.Id) nl,COUNT(*) OVER(PARTITION BY e.Id) ne FROM p l JOIN p e ON e.Lado='E' AND e.Valor=l.Valor AND e.Referencia=l.Referencia WHERE l.Lado='L') INSERT @C SELECT L,E,NEWID() FROM x WHERE nl=1 AND ne=1;
   INSERT dbo.CnCruce(ConciliacionId,Grupo,MovimientoId,Automatico) SELECT @Id,G,L,1 FROM @C;INSERT dbo.CnCruce(ConciliacionId,Grupo,ExtractoId,Automatico) SELECT @Id,G,E,1 FROM @C;SELECT @N=COUNT(*) FROM @C;DELETE @C;
   ;WITH p AS(SELECT * FROM dbo.fn_Cn_Pendientes(@Id)),x AS(SELECT l.Id L,e.Id E,COUNT(*) OVER(PARTITION BY l.Id) nl,COUNT(*) OVER(PARTITION BY e.Id) ne FROM p l JOIN p e ON e.Lado='E' AND e.Valor=l.Valor AND ABS(DATEDIFF(day,l.Fecha,e.Fecha))<=5 WHERE l.Lado='L') INSERT @C SELECT L,E,NEWID() FROM x WHERE nl=1 AND ne=1;
   INSERT dbo.CnCruce(ConciliacionId,Grupo,MovimientoId,Automatico) SELECT @Id,G,L,1 FROM @C;INSERT dbo.CnCruce(ConciliacionId,Grupo,ExtractoId,Automatico) SELECT @Id,G,E,1 FROM @C;SELECT @N+=COUNT(*) FROM @C;
  END
  ELSE IF @Accion=N'Cruzar'
  BEGIN
   DECLARE @S TABLE(Lado char(1),Id bigint,Valor decimal(18,2));DECLARE @G uniqueidentifier=NEWID();
   INSERT @S SELECT p.Lado,p.Id,p.Valor FROM dbo.fn_Cn_Pendientes(@Id) p WHERE (p.Lado='L' AND p.Id IN(SELECT TRY_CONVERT(bigint,value) FROM OPENJSON(@Datos,'$.Libros'))) OR (p.Lado='E' AND p.Id IN(SELECT TRY_CONVERT(bigint,value) FROM OPENJSON(@Datos,'$.Extracto')));
   IF (SELECT COUNT(*) FROM @S)<>(SELECT COUNT(*) FROM OPENJSON(@Datos,'$.Libros'))+(SELECT COUNT(*) FROM OPENJSON(@Datos,'$.Extracto')) OR NOT EXISTS(SELECT 1 FROM @S) THROW 51303,N'Selecciona partidas pendientes de esta conciliación.',1;
   IF ISNULL((SELECT SUM(CASE Lado WHEN 'L' THEN Valor ELSE -Valor END) FROM @S),0)<>0 THROW 51303,N'La suma de libros y extracto seleccionados debe ser igual.',1;
   INSERT dbo.CnCruce(ConciliacionId,Grupo,MovimientoId,ExtractoId,Automatico) SELECT @Id,@G,CASE Lado WHEN 'L' THEN Id END,CASE Lado WHEN 'E' THEN Id END,0 FROM @S;SELECT @N=COUNT(*) FROM @S;
  END
  ELSE IF @Accion=N'Liberar'
  BEGIN DELETE dbo.CnCruce WHERE ConciliacionId=@Id AND (Grupo=TRY_CONVERT(uniqueidentifier,JSON_VALUE(@Datos,'$.Grupo')) OR JSON_VALUE(@Datos,'$.Todo')=N'true');SET @N=@@ROWCOUNT;IF @N=0 THROW 51303,N'No hay cruces para liberar.',1;END
  ELSE IF @Accion=N'Cerrar'
  BEGIN
   IF EXISTS(SELECT 1 FROM dbo.CnConciliacion WHERE CuentaBancariaId=@Banco AND PeriodoId<@Per AND Estado=N'Abierta') THROW 51303,N'Cierra primero las conciliaciones anteriores de este banco.',1;
   SELECT @Dif=Diferencia FROM dbo.fn_Cn_ResumenConciliacion(@Id);
   IF @Dif<>0 BEGIN SET @M=N'La conciliación tiene una diferencia de '+FORMAT(@Dif,N'N2',N'es-CO')+N'. Revisa el saldo del extracto y las partidas.';THROW 51303,@M,1;END;
   UPDATE dbo.CnConciliacion SET Estado=N'Cerrada',Cerrada=SYSDATETIMEOFFSET() WHERE Id=@Id;
  END
  ELSE IF @Accion=N'Reabrir'
  BEGIN
   IF EXISTS(SELECT 1 FROM dbo.CnConciliacion WHERE CuentaBancariaId=@Banco AND PeriodoId>@Per) THROW 51303,N'Hay una conciliación posterior de este banco.',1;
   IF NULLIF(JSON_VALUE(@Datos,'$.Motivo'),N'') IS NULL THROW 51303,N'Indica el motivo.',1;UPDATE dbo.CnConciliacion SET Estado=N'Abierta',Cerrada=NULL WHERE Id=@Id;
  END
  ELSE THROW 51303,N'Operación inválida.',1;
  UPDATE dbo.CnConciliacion SET Observacion=Observacion WHERE Id=@Id;
 END;
 DECLARE @Mot nvarchar(500)=JSON_VALUE(@Datos,'$.Motivo');EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Conciliacion',@Id,@Accion,@Mot;
 COMMIT;SELECT @Id Id,@N Afectados;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Maestro @UsuarioId int,@Tipo nvarchar(20),@Id int=0,@Version binary(8)=NULL,@Datos nvarchar(max) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Mod nvarchar(80)=CASE @Tipo WHEN N'Cuenta' THEN N'con.cuentas' WHEN N'Tercero' THEN N'con.terceros' WHEN N'Exogena' THEN N'con.impuestos' WHEN N'Regla' THEN N'con.integracion' WHEN N'ReglaCuenta' THEN N'con.integracion' ELSE N'con.catalogos' END,@A nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END,@Tabla sysname,@N int;EXEC dbo.usp_Cn_Acceso @UsuarioId,@Mod,@A;
 IF ISJSON(@Datos)<>1 THROW 51303,N'Los datos no son válidos.',1;
 DECLARE @Codigo nvarchar(50)=NULLIF(UPPER(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Codigo')))),N''),@Nombre nvarchar(250)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Nombre'))),N''),@Activo bit=CASE WHEN JSON_VALUE(@Datos,'$.Activo')=N'false' THEN 0 ELSE 1 END,@Padre int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.PadreId')),0),@Cuenta int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaId')),0);
 IF @Tipo NOT IN(N'Parametro',N'Regla',N'ReglaCuenta',N'Tercero') AND (@Codigo IS NULL AND @Tipo<>N'Exogena' OR @Nombre IS NULL) THROW 51303,N'Indica código y nombre.',1;
 SET @Tabla=CASE @Tipo WHEN N'Cuenta' THEN N'CnCuenta' WHEN N'Tercero' THEN N'CnTercero' WHEN N'Centro' THEN N'CnCentro' WHEN N'TipoDocumento' THEN N'CnTipoDocumento' WHEN N'Auxiliar' THEN N'CnAuxiliar' WHEN N'CuentaBancaria' THEN N'CnCuentaBancaria' WHEN N'Concepto' THEN N'CnConcepto' WHEN N'Exogena' THEN N'CnExogena' WHEN N'Regla' THEN N'CnRegla' WHEN N'ReglaCuenta' THEN N'CnReglaCuenta' END;
 IF @Tabla IS NULL AND @Tipo<>N'Parametro' THROW 51303,N'Catálogo inválido.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 IF @Id>0 AND @Tabla IS NOT NULL
 BEGIN DECLARE @Q nvarchar(300)=N'SELECT @N=COUNT(*) FROM dbo.'+@Tabla+N' WHERE Id=@Id AND Version=@V';EXEC sp_executesql @Q,N'@N int OUTPUT,@Id int,@V binary(8)',@N OUTPUT,@Id,@Version;IF @N=0 THROW 51304,N'El registro cambió o no existe. Recarga la página.',1;END;
 IF @Tipo=N'Cuenta'
 BEGIN
  DECLARE @Det bit=CASE WHEN JSON_VALUE(@Datos,'$.Detalle')=N'false' THEN 0 ELSE 1 END,@TC nvarchar(20)=ISNULL(JSON_VALUE(@Datos,'$.TipoCuenta'),N'General'),@Niv int;
  IF @Codigo LIKE N'%[^0-9]%' OR LEN(@Codigo)>20 THROW 51303,N'El código de la cuenta usa solo números.',1;
  IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@Id AND Codigo<>@Codigo) THROW 51303,N'El código de una cuenta no se cambia; crea otra y desactiva esta.',1;
  SELECT TOP(1) @Padre=Id,@Niv=Nivel+1 FROM dbo.CnCuenta WHERE Detalle=0 AND Codigo<>@Codigo AND @Codigo LIKE Codigo+'%' ORDER BY LEN(Codigo) DESC;
  IF @Padre IS NULL AND LEN(@Codigo)>1 THROW 51303,N'Crea primero la cuenta de grupo superior.',1;
  IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@Id AND Detalle<>@Det) AND (EXISTS(SELECT 1 FROM dbo.CnMovimiento WHERE CuentaId=@Id) OR EXISTS(SELECT 1 FROM dbo.CnLinea WHERE CuentaId=@Id) OR EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE PadreId=@Id)) THROW 51303,N'La cuenta tiene movimientos o subcuentas: no puede cambiar entre grupo y detalle.',1;
  IF @Id>0 AND @Activo=0 AND ABS(ISNULL((SELECT SUM(Valor) FROM dbo.vw_Cn_Saldo WITH(NOEXPAND) WHERE CuentaId=@Id),0))>0.01 THROW 51303,N'La cuenta tiene saldo. Trasládalo antes de desactivarla.',1;
  IF @Id=0 BEGIN INSERT dbo.CnCuenta(Codigo,Nombre,PadreId,Nivel,Detalle,Naturaleza) VALUES(@Codigo,@Nombre,@Padre,ISNULL(@Niv,1),@Det,CASE WHEN LEFT(@Codigo,1) IN(N'2',N'3',N'4',N'9') THEN 'C' ELSE 'D' END);SET @Id=SCOPE_IDENTITY();END;
  UPDATE dbo.CnCuenta SET Nombre=@Nombre,Detalle=@Det,Tipo=CASE WHEN @Det=0 THEN N'General' ELSE @TC END,Naturaleza=CASE WHEN JSON_VALUE(@Datos,'$.Naturaleza') IN(N'D',N'C') THEN JSON_VALUE(@Datos,'$.Naturaleza') ELSE Naturaleza END,ExigeCentro=CASE WHEN JSON_VALUE(@Datos,'$.ExigeCentro')=N'true' OR @TC IN(N'Ingreso',N'Costo',N'Gasto') THEN @Det ELSE 0 END,ExigeDocumento=CASE WHEN @TC IN(N'PorCobrar',N'PorPagar') THEN @Det ELSE 0 END,ExigeBase=CASE WHEN @TC IN(N'Impuesto',N'Retencion') THEN @Det ELSE 0 END,ExigeAuxiliar=CASE WHEN JSON_VALUE(@Datos,'$.ExigeAuxiliar')=N'true' THEN @Det ELSE 0 END,Tasa=TRY_CONVERT(decimal(12,6),NULLIF(JSON_VALUE(@Datos,'$.Tasa'),N'')),BloqueadaHasta=TRY_CONVERT(date,NULLIF(JSON_VALUE(@Datos,'$.BloqueadaHasta'),N'')),Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Tercero'
 BEGIN
  DECLARE @TI nvarchar(10)=JSON_VALUE(@Datos,'$.TipoIdentificacion'),@Ide nvarchar(50)=NULLIF(UPPER(REPLACE(REPLACE(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Identificacion'))),N'.',N''),N' ',N'')),N'');
  IF @Nombre IS NULL OR @Ide IS NULL OR @TI IS NULL THROW 51303,N'Indica tipo, número de identificación y nombre.',1;
  IF @TI=N'NIT' AND @Ide LIKE N'%[^0-9]%' THROW 51303,N'Escribe el NIT solo con números y sin dígito de verificación.',1;
  IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.CnTercero WHERE Id=@Id AND Identificacion<>@Ide) AND EXISTS(SELECT 1 FROM dbo.CnMovimiento WHERE TerceroId=@Id) THROW 51303,N'El tercero tiene movimientos: su identificación no se cambia.',1;
  IF @Id=0 BEGIN INSERT dbo.CnTercero(TipoIdentificacion,Identificacion,Nombre) VALUES(@TI,@Ide,@Nombre);SET @Id=SCOPE_IDENTITY();END;
  UPDATE dbo.CnTercero SET TipoIdentificacion=@TI,Identificacion=@Ide,DigitoVerificacion=CASE WHEN @TI=N'NIT' THEN dbo.fn_Cn_Digito(@Ide) END,Nombre=@Nombre,Correo=NULLIF(JSON_VALUE(@Datos,'$.Correo'),N''),Telefono=NULLIF(JSON_VALUE(@Datos,'$.Telefono'),N''),Direccion=NULLIF(JSON_VALUE(@Datos,'$.Direccion'),N''),Ciudad=NULLIF(JSON_VALUE(@Datos,'$.Ciudad'),N''),EsCliente=IIF(JSON_VALUE(@Datos,'$.EsCliente')=N'true',1,0),EsProveedor=IIF(JSON_VALUE(@Datos,'$.EsProveedor')=N'true',1,0),GranContribuyente=IIF(JSON_VALUE(@Datos,'$.GranContribuyente')=N'true',1,0),Autorretenedor=IIF(JSON_VALUE(@Datos,'$.Autorretenedor')=N'true',1,0),DiasCredito=ISNULL(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.DiasCredito')),30),Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Centro'
 BEGIN
  IF @Padre=@Id AND @Id>0 OR (@Padre IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnCentro WHERE Id=@Padre AND Detalle=0)) THROW 51303,N'El centro superior debe ser un grupo distinto.',1;
  DECLARE @DC bit=CASE WHEN JSON_VALUE(@Datos,'$.Detalle')=N'false' THEN 0 ELSE 1 END;IF @Id>0 AND @DC=0 AND EXISTS(SELECT 1 FROM dbo.CnMovimiento WHERE CentroId=@Id) THROW 51303,N'El centro tiene movimientos: no puede ser grupo.',1;
  IF @Id=0 BEGIN INSERT dbo.CnCentro(Codigo,Nombre,PadreId,Detalle,Activo) VALUES(@Codigo,@Nombre,@Padre,@DC,@Activo);SET @Id=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnCentro SET Codigo=@Codigo,Nombre=@Nombre,PadreId=@Padre,Detalle=@DC,Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'TipoDocumento'
 BEGIN
  DECLARE @Cl nvarchar(20)=ISNULL(JSON_VALUE(@Datos,'$.Clase'),N'Nota'),@Rev int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ReversionId')),0),@Man bit=CASE WHEN JSON_VALUE(@Datos,'$.Manual')=N'false' THEN 0 ELSE 1 END;IF @Cl IN(N'Cierre',N'Apertura') THROW 51303,N'Los documentos de cierre y apertura los administra el sistema.',1;
  IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.CnTipoDocumento WHERE Id=@Id AND (Clase IN(N'Cierre',N'Apertura') OR Codigo<>@Codigo AND EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE TipoId=@Id))) THROW 51303,N'Este tipo de documento está en uso y su código no se cambia.',1;
  IF @Id=0 BEGIN INSERT dbo.CnTipoDocumento(Codigo,Nombre,Clase,ReversionId,Manual,Activo) VALUES(@Codigo,@Nombre,@Cl,@Rev,@Man,@Activo);SET @Id=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnTipoDocumento SET Codigo=@Codigo,Nombre=@Nombre,Clase=@Cl,ReversionId=@Rev,Manual=@Man,Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Auxiliar'
 BEGIN IF @Id=0 BEGIN INSERT dbo.CnAuxiliar(Codigo,Nombre,Activo) VALUES(@Codigo,LEFT(@Nombre,150),@Activo);SET @Id=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnAuxiliar SET Codigo=@Codigo,Nombre=LEFT(@Nombre,150),Activo=@Activo WHERE Id=@Id;END
 ELSE IF @Tipo=N'CuentaBancaria'
 BEGIN
  DECLARE @TB nvarchar(15)=JSON_VALUE(@Datos,'$.TipoBanco'),@Des int=ISNULL(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ConciliaDesde')),YEAR(GETDATE())*100+MONTH(GETDATE()));
  IF NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@Cuenta AND Detalle=1 AND Tipo=CASE WHEN @TB=N'Banco' THEN N'Banco' ELSE N'Caja' END) THROW 51303,N'Selecciona una cuenta contable de caja o banco según el tipo.',1;
  IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.CnConciliacion WHERE CuentaBancariaId=@Id) AND EXISTS(SELECT 1 FROM dbo.CnCuentaBancaria WHERE Id=@Id AND (CuentaId<>@Cuenta OR ConciliaDesde<>@Des)) THROW 51303,N'La cuenta tiene conciliaciones: no cambies su cuenta contable ni el mes inicial.',1;
  IF @Id=0 BEGIN INSERT dbo.CnCuentaBancaria(Codigo,Nombre,Tipo,Numero,CuentaId,ConciliaDesde,Activo) VALUES(@Codigo,@Nombre,@TB,JSON_VALUE(@Datos,'$.Numero'),@Cuenta,@Des,@Activo);SET @Id=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnCuentaBancaria SET Codigo=@Codigo,Nombre=@Nombre,Tipo=@TB,Numero=JSON_VALUE(@Datos,'$.Numero'),CuentaId=@Cuenta,ConciliaDesde=@Des,Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Concepto'
 BEGIN
  DECLARE @CP int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaPagarId')),0),@CI int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaIvaId')),0),@CtaRet int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaRetencionId')),0),@CC int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaIcaId')),0),@TIva decimal(9,4)=ISNULL(TRY_CONVERT(decimal(9,4),JSON_VALUE(@Datos,'$.IvaTasa')),0),@TR decimal(9,4)=ISNULL(TRY_CONVERT(decimal(9,4),JSON_VALUE(@Datos,'$.RetencionTasa')),0),@TIc decimal(9,4)=ISNULL(TRY_CONVERT(decimal(9,4),JSON_VALUE(@Datos,'$.IcaTasa')),0),@BR decimal(18,2)=ISNULL(TRY_CONVERT(decimal(18,2),JSON_VALUE(@Datos,'$.RetencionBase')),0),@BI decimal(18,2)=ISNULL(TRY_CONVERT(decimal(18,2),JSON_VALUE(@Datos,'$.IcaBase')),0);
  IF NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@Cuenta AND Detalle=1 AND Activo=1) OR (@CP IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@CP AND Tipo=N'PorPagar')) THROW 51303,N'Revisa la cuenta del concepto y la cuenta por pagar.',1;
  IF @TIva NOT BETWEEN 0 AND 100 OR @TR NOT BETWEEN 0 AND 100 OR @TIc NOT BETWEEN 0 AND 100 OR @BR<0 OR @BI<0 OR (@TR>0 AND @CtaRet IS NULL) OR (@TIc>0 AND @CC IS NULL) THROW 51303,N'Las retenciones necesitan tasa entre 0 y 100 y su cuenta.',1;
  IF @Id=0 BEGIN INSERT dbo.CnConcepto(Codigo,Nombre,CuentaId) VALUES(@Codigo,LEFT(@Nombre,150),@Cuenta);SET @Id=SCOPE_IDENTITY();END;
  UPDATE dbo.CnConcepto SET Codigo=@Codigo,Nombre=LEFT(@Nombre,150),CuentaId=@Cuenta,CuentaPagarId=@CP,IvaTasa=@TIva,CuentaIvaId=@CI,RetencionTasa=@TR,RetencionBase=@BR,CuentaRetencionId=@CtaRet,IcaTasa=@TIc,IcaBase=@BI,CuentaIcaId=@CC,Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Exogena'
 BEGIN
  DECLARE @F nvarchar(10)=JSON_VALUE(@Datos,'$.Formato'),@Con nvarchar(10)=JSON_VALUE(@Datos,'$.Concepto'),@Col nvarchar(60)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Columna'))),N''),@Med nvarchar(10)=ISNULL(JSON_VALUE(@Datos,'$.Medida'),N'Neto');IF @F IS NULL OR @Con IS NULL OR @Cuenta IS NULL OR @Col IS NULL THROW 51303,N'Indica formato, concepto, cuenta y columna.',1;
  IF EXISTS(SELECT 1 FROM dbo.CnExogena WHERE Formato=@F AND Concepto=@Con AND CuentaId=@Cuenta AND Columna=@Col AND Id<>@Id) THROW 51303,N'Esa cuenta ya está asociada al concepto y la columna.',1;
  IF @Id=0 BEGIN INSERT dbo.CnExogena(Formato,Concepto,Nombre,CuentaId,Columna,Medida,Activo) VALUES(@F,@Con,@Nombre,@Cuenta,@Col,@Med,@Activo);SET @Id=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnExogena SET Formato=@F,Concepto=@Con,Nombre=@Nombre,CuentaId=@Cuenta,Columna=@Col,Medida=@Med,Activo=@Activo WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Regla'
 BEGIN IF @Id=0 THROW 51303,N'Las reglas de integración las define el sistema.',1;UPDATE dbo.CnRegla SET TipoDocumentoId=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TipoDocumentoId')),0),Automatica=IIF(JSON_VALUE(@Datos,'$.Automatica')=N'true',1,0),Activo=@Activo WHERE Id=@Id;END
 ELSE IF @Tipo=N'ReglaCuenta'
 BEGIN
  DECLARE @Reg int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ReglaId')),@Com nvarchar(40)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Componente'))),N''),@Cla nvarchar(60)=ISNULL(NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Clave'))),N''),N'*'),@Deb int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaDebitoId')),0),@Cre int=NULLIF(TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaCreditoId')),0);
  IF @Com IS NULL OR @Deb IS NULL AND @Cre IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.CnRegla WHERE Id=@Reg) THROW 51303,N'Indica el componente y al menos una cuenta.',1;
  IF @Id=0 BEGIN INSERT dbo.CnReglaCuenta(ReglaId,Componente,Clave,CuentaDebitoId,CuentaCreditoId) VALUES(@Reg,@Com,@Cla,@Deb,@Cre);SET @Id=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnReglaCuenta SET Componente=@Com,Clave=@Cla,CuentaDebitoId=@Deb,CuentaCreditoId=@Cre WHERE Id=@Id;
 END
 ELSE IF @Tipo=N'Parametro'
 BEGIN
  DECLARE @V nvarchar(200)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Valor'))),N''),@K nvarchar(40)=JSON_VALUE(@Datos,'$.Clave');
  IF NOT EXISTS(SELECT 1 FROM dbo.CnParametro WHERE Clave=@K) THROW 51303,N'El parámetro no existe.',1;
  IF @K LIKE N'Cuenta%' AND @V IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Codigo=@V AND Detalle=1 AND Activo=1) OR @K LIKE N'Tipo%' AND NOT EXISTS(SELECT 1 FROM dbo.CnTipoDocumento WHERE Codigo=@V AND Activo=1) OR @K=N'EmpresaNit' AND NOT EXISTS(SELECT 1 FROM dbo.CnTercero WHERE Identificacion=@V) OR @K=N'LibroOficial' AND ISNULL(@V,N'') NOT IN(N'Sí',N'No') THROW 51303,N'El valor no existe o no es válido para este parámetro.',1;
  UPDATE dbo.CnParametro SET Valor=@V WHERE Clave=@K;SET @Id=0;
 END;
 EXEC dbo.usp_Cn_Auditar @UsuarioId,@Tipo,@Id,@A,NULL,@Datos;COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
