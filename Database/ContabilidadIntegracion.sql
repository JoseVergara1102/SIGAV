-- Integración: los demás módulos entregan hechos económicos con una clave única; Contabilidad decide cuentas, valida y registra una sola vez.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_AplicarHecho @UsuarioId int,@Id int,@Simular bit=0 AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Origen nvarchar(20),@Hecho nvarchar(20),@Clave nvarchar(80),@Datos nvarchar(max),@Regla int,@Tipo int,@RevH nvarchar(20),@Activa bit,@Llave nvarchar(130),@Doc int=0,@Ter int,@Lineas nvarchar(max),@Cab nvarchar(max),@M nvarchar(1000),@Fecha date;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 SELECT @Origen=Origen,@Hecho=Hecho,@Clave=Clave,@Datos=Datos,@Fecha=Fecha FROM dbo.CnHecho WHERE Id=@Id AND Estado IN(N'Pendiente',N'Error');
 IF @Origen IS NULL THROW 51303,N'El hecho no existe o ya fue procesado.',1;
 SELECT @Regla=Id,@Tipo=TipoDocumentoId,@RevH=ReversaHecho,@Activa=Activo FROM dbo.CnRegla WHERE Origen=@Origen AND Hecho=@Hecho;SET @Llave=@Origen+N'|'+@Hecho+N'|'+@Clave;
 IF ISNULL(@Activa,0)=0 THROW 51303,N'No hay una regla activa para este hecho.',1;
 SELECT TOP(1) @Doc=Id,@M=N'Ya está en el libro: '+Codigo+N'.' FROM dbo.vw_Cn_Documento WHERE ClaveHecho=@Llave AND Estado IN(N'Contabilizado',N'Borrador') ORDER BY Id;
 DECLARE @OmitirOrigen bit=0,@Nativo bit=CASE WHEN JSON_VALUE(@Datos,'$.Fuente')=N'SIGAV' THEN 1 ELSE 0 END,@EstadoOrigen nvarchar(20),@Prueba bit,@EstadoLiquidacion nvarchar(20),@NitOrigen nvarchar(30);
 IF @Nativo=1 AND @Origen=N'Nomina'
 BEGIN
  SELECT @EstadoOrigen=a.Estado,@Prueba=CASE WHEN a.EsPrueba=1 OR l.EsPrueba=1 THEN 1 ELSE 0 END,@EstadoLiquidacion=l.Estado,@NitOrigen=e.Nit FROM SigavSeguridad.dbo.NmAsientoInterno a WITH(HOLDLOCK) JOIN SigavSeguridad.dbo.NmLiquidacion l WITH(HOLDLOCK) ON l.Id=a.LiquidacionId JOIN SigavSeguridad.dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN SigavSeguridad.dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE a.Id=TRY_CONVERT(int,@Clave);
  IF @EstadoOrigen IS NULL OR @Prueba=1 THROW 51303,N'El asiento de Nómina no existe o corresponde a una prueba. No se contabiliza.',1;
  IF ISNULL(@NitOrigen,N'')<>ISNULL(dbo.fn_Cn_Parametro(N'EmpresaNit'),N'') THROW 51303,N'La empresa de la liquidación no corresponde a la empresa configurada en Contabilidad.',1;
  IF @Hecho=N'Liquidacion' AND @EstadoOrigen=N'Reversado' SET @OmitirOrigen=1;
  IF @Hecho=N'Liquidacion' AND @OmitirOrigen=0 AND @EstadoLiquidacion NOT IN(N'Aprobada',N'Cerrada') THROW 51303,N'La liquidación de Nómina ya no está aprobada o cerrada.',1;
  IF @Hecho=N'Reversion' AND @EstadoOrigen<>N'Reversado' THROW 51303,N'El asiento de Nómina todavía no está reversado en su módulo.',1;
 END;
 IF @Nativo=1 AND @Origen=N'Inventario'
 BEGIN
  DECLARE @OriginalInventario int;
  SELECT @EstadoOrigen=Estado,@OriginalInventario=ReferenciaId FROM SigavInventario.dbo.IvDocumento WITH(HOLDLOCK) WHERE Id=TRY_CONVERT(int,@Clave) AND Tipo=@Hecho;
  IF @EstadoOrigen IS NULL OR @EstadoOrigen NOT IN(N'Aplicado',N'Revertido') THROW 51303,N'El documento de Inventario no está aplicado o ya no está disponible.',1;
  IF @Hecho<>N'Reversion' AND @EstadoOrigen=N'Revertido' SET @OmitirOrigen=1;
  IF @Hecho=N'Reversion' AND NOT EXISTS(SELECT 1 FROM dbo.CnHecho h JOIN dbo.CnDocumento d ON d.Id=h.DocumentoId WHERE h.Origen=N'Inventario' AND h.Clave=CONVERT(nvarchar(80),@OriginalInventario) AND d.Estado=N'Contabilizado')
   AND EXISTS(SELECT 1 FROM SigavInventario.dbo.IvDocumento WHERE Id=@OriginalInventario AND Estado=N'Revertido') SET @OmitirOrigen=1;
 END;
 IF @Doc>0 UPDATE dbo.CnHecho SET Estado=N'Omitido',DocumentoId=@Doc,Mensaje=@M,Procesado=SYSDATETIMEOFFSET() WHERE Id=@Id;
 ELSE IF @OmitirOrigen=1 UPDATE dbo.CnHecho SET Estado=N'Omitido',Mensaje=N'Operación reversada en su módulo antes de afectar el libro, o reversión ya registrada. No se crea un asiento nuevo.',Procesado=SYSDATETIMEOFFSET() WHERE Id=@Id;
 ELSE IF @RevH IS NOT NULL
 BEGIN
  DECLARE @K nvarchar(80)=ISNULL(JSON_VALUE(@Datos,'$.Reversa'),@Clave),@HO int,@DO int,@Mot nvarchar(500)=ISNULL(NULLIF(JSON_VALUE(@Datos,'$.Detalle'),N''),N'Reversión informada por el módulo de origen');
  SELECT TOP(1) @HO=Id,@DO=DocumentoId FROM dbo.CnHecho WHERE Origen=@Origen AND (Hecho=@RevH OR @RevH=N'*') AND Clave=@K AND DocumentoId IS NOT NULL ORDER BY Id DESC;
  IF @DO IS NULL SELECT TOP(1) @DO=Id FROM dbo.CnDocumento WHERE ClaveHecho=@Origen+N'|'+@RevH+N'|'+@K AND Estado=N'Contabilizado' ORDER BY Id DESC;
  IF @DO IS NULL THROW 51303,N'No se encontró el comprobante original que se debe reversar.',1;
  EXEC dbo.usp_Cn_Reversar @UsuarioId,@DO,@Fecha,@Mot,@Doc OUTPUT;
  UPDATE dbo.CnDocumento SET ClaveHecho=@Llave WHERE Id=@Doc;
  UPDATE dbo.CnHecho SET Estado=N'Omitido',DocumentoId=@DO,Mensaje=N'Contabilizado y reversado por '+@Hecho+N' '+@Clave+N'.' WHERE Id=@HO;
 END
 ELSE
 BEGIN
  IF @Tipo IS NULL THROW 51303,N'La regla no tiene tipo de documento.',1;
  SELECT @Ter=Id FROM dbo.CnTercero WHERE Identificacion=JSON_VALUE(@Datos,'$.Tercero.Identificacion');
  IF @Ter IS NULL THROW 51303,N'El tercero del hecho no existe en Contabilidad.',1;
  IF @Nativo=1 AND EXISTS(SELECT 1 FROM OPENJSON(@Datos,'$.Componentes') WITH(CentroOrigenId nvarchar(60),Centro nvarchar(30))x WHERE x.CentroOrigenId IS NOT NULL AND x.Centro IS NULL)
   THROW 51303,N'Falta la equivalencia de un centro de origen. Configúrala en Integración / Centros y vuelve a buscar hechos para actualizar sus datos.',1;
  DECLARE @C TABLE(Orden int,Componente nvarchar(40),Clave nvarchar(60),Valor decimal(19,4),Cuenta nvarchar(60),Lado char(1),Tercero nvarchar(50),Centro nvarchar(20),DocRef nvarchar(50),FechaRef nvarchar(30),Vence nvarchar(30),Base decimal(19,4),Tasa decimal(18,8),MedioPago nvarchar(20),RefPago nvarchar(60),Detalle nvarchar(300),RD int,RC int);
  INSERT @C SELECT CONVERT(int,a.[key]),j.*,NULL,NULL FROM OPENJSON(@Datos,'$.Componentes') a CROSS APPLY OPENJSON(a.value) WITH(Componente nvarchar(40),Clave nvarchar(60),Valor decimal(19,4),Cuenta nvarchar(60),Lado char(1),Tercero nvarchar(50),Centro nvarchar(20),DocRef nvarchar(50),FechaRef nvarchar(30),Vence nvarchar(30),Base decimal(19,4),Tasa decimal(18,8),MedioPago nvarchar(20),RefPago nvarchar(60),Detalle nvarchar(300)) j WHERE j.Valor<>0;
  UPDATE c SET RD=r.CuentaDebitoId,RC=r.CuentaCreditoId FROM @C c CROSS APPLY(SELECT TOP(1) CuentaDebitoId,CuentaCreditoId FROM dbo.CnReglaCuenta r WHERE r.ReglaId=@Regla AND r.Componente=c.Componente AND r.Clave IN(ISNULL(c.Clave,N'*'),N'*') ORDER BY CASE WHEN r.Clave=N'*' THEN 1 ELSE 0 END)r WHERE c.Cuenta IS NULL;
  SELECT TOP(1) @M=CASE WHEN c.Cuenta IS NULL THEN N'Falta la cuenta para '+ISNULL(c.Componente,N'(sin componente)')+N' / '+ISNULL(c.Clave,N'*')+N'. Agrégala en la regla.' ELSE N'La cuenta '+c.Cuenta+N' no existe o le falta el lado (D o C).' END FROM @C c LEFT JOIN dbo.CnCuenta k ON k.Codigo=c.Cuenta WHERE (c.Cuenta IS NULL AND c.RD IS NULL AND c.RC IS NULL) OR (c.Cuenta IS NOT NULL AND (k.Id IS NULL OR ISNULL(c.Lado,'') NOT IN('D','C'))) ORDER BY c.Orden;
  IF @M IS NOT NULL THROW 51303,@M,1;
  SELECT @Lineas=(SELECT k.Id CuentaId,CASE WHEN x.Tercero IS NULL THEN @Ter END TerceroId,x.Tercero,CASE WHEN k.ExigeCentro=1 OR k.Clase IN('4','5','6','7') THEN x.Centro END Centro,CASE WHEN x.Lado='D' THEN x.Valor ELSE 0 END Debito,CASE WHEN x.Lado='C' THEN x.Valor ELSE 0 END Credito,x.Detalle,CASE WHEN k.ExigeDocumento=1 THEN ISNULL(x.DocRef,LEFT(@Hecho+N'-'+@Clave,50)) ELSE x.DocRef END DocRef,CASE WHEN k.ExigeDocumento=1 THEN ISNULL(x.FechaRef,CONVERT(nvarchar(10),@Fecha,23)) ELSE x.FechaRef END FechaRef,CASE WHEN k.ExigeDocumento=1 THEN ISNULL(x.Vence,CONVERT(nvarchar(10),@Fecha,23)) ELSE x.Vence END Vence,CASE WHEN k.ExigeBase=1 THEN x.Base END Base,CASE WHEN k.ExigeBase=1 THEN x.Tasa END Tasa,CASE WHEN k.Tipo IN(N'Caja',N'Banco') THEN ISNULL(x.MedioPago,N'Otro') END MedioPago,CASE WHEN k.Tipo IN(N'Caja',N'Banco') THEN x.RefPago END RefPago
   FROM(SELECT c.*,ISNULL(p.Id,k.Id) CtaId,ISNULL(p.L,c.Lado) L FROM @C c LEFT JOIN dbo.CnCuenta k ON k.Codigo=c.Cuenta OUTER APPLY(SELECT c.RD Id,'D' L WHERE c.RD IS NOT NULL UNION ALL SELECT c.RC,'C' WHERE c.RC IS NOT NULL)p)y CROSS APPLY(SELECT y.Orden,CASE WHEN y.Valor<0 THEN CASE y.L WHEN 'D' THEN 'C' ELSE 'D' END ELSE y.L END Lado,ABS(y.Valor) Valor,y.Tercero,y.Centro,y.DocRef,y.FechaRef,y.Vence,y.Base,y.Tasa,y.MedioPago,y.RefPago,y.Detalle)x JOIN dbo.CnCuenta k ON k.Id=y.CtaId ORDER BY x.Orden,x.Lado DESC FOR JSON PATH);
  IF @Lineas IS NULL THROW 51303,N'El hecho no tiene componentes con valor.',1;
  SET @Cab=(SELECT @Tipo TipoId,@Fecha Fecha,@Ter TerceroId,ISNULL(NULLIF(JSON_VALUE(@Datos,'$.Detalle'),N''),(SELECT Nombre FROM dbo.CnRegla WHERE Id=@Regla)+N' '+@Clave) Detalle FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Cn_Preparar @UsuarioId,@Doc OUTPUT,NULL,NULL,@Cab,@Lineas,@Origen,@Llave;
  IF @Simular=1
  BEGIN
   SELECT l.Linea [Línea],c.Codigo [Código],c.Nombre [Cuenta],x.Nombre [Tercero],ISNULL(k.Codigo,N'') [Centro],CASE WHEN l.Valor>0 THEN l.Valor ELSE 0 END [Débito],CASE WHEN l.Valor<0 THEN -l.Valor ELSE 0 END [Crédito],l.DocRef [Documento] FROM dbo.CnLinea l JOIN dbo.CnCuenta c ON c.Id=l.CuentaId JOIN dbo.CnTercero x ON x.Id=l.TerceroId LEFT JOIN dbo.CnCentro k ON k.Id=l.CentroId WHERE l.DocumentoId=@Doc ORDER BY l.Linea;
   SELECT Linea,Mensaje FROM dbo.fn_Cn_Problemas(@Doc) ORDER BY Linea;ROLLBACK;RETURN;
  END;
  EXEC dbo.usp_Cn_Asentar @UsuarioId,@Doc;
 END;
 -- Las simulaciones de reversiones, omisiones y documentos existentes también deben deshacerse.
 IF @Simular=1
 BEGIN
  SELECT m.Linea [Línea],c.Codigo [Código],c.Nombre [Cuenta],t.Nombre [Tercero],ISNULL(k.Codigo,N'') [Centro],CASE WHEN m.Valor>0 THEN m.Valor ELSE 0 END [Débito],CASE WHEN m.Valor<0 THEN -m.Valor ELSE 0 END [Crédito],m.DocRef [Documento]
  FROM dbo.CnMovimiento m JOIN dbo.CnCuenta c ON c.Id=m.CuentaId JOIN dbo.CnTercero t ON t.Id=m.TerceroId LEFT JOIN dbo.CnCentro k ON k.Id=m.CentroId WHERE m.DocumentoId=@Doc ORDER BY m.Linea;
  SELECT 0 Linea,CASE WHEN @OmitirOrigen=1 THEN N'El origen fue reversado: el hecho se omitiría sin afectar el libro.' WHEN @RevH IS NOT NULL THEN N'Vista previa de reversión. No se guardó ni se reversó ningún comprobante.' ELSE N'El hecho corresponde a un comprobante existente. La simulación conserva su estado.' END Mensaje;
  ROLLBACK;RETURN;
 END;
 UPDATE dbo.CnHecho SET Estado=N'Contabilizado',DocumentoId=@Doc,Mensaje=NULL,Intentos=Intentos+1,Procesado=SYSDATETIMEOFFSET() WHERE Id=@Id AND Estado<>N'Omitido';
 COMMIT;
 END TRY BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;SET @M=ERROR_MESSAGE();
  IF @Simular=1 BEGIN SELECT 0 [Línea] WHERE 1=0;SELECT 0 Linea,@M Mensaje;RETURN;END;
  IF ERROR_NUMBER() NOT BETWEEN 51300 AND 51399 THROW;
  UPDATE dbo.CnHecho SET Estado=N'Error',Mensaje=@M,Intentos=Intentos+1,Procesado=SYSDATETIMEOFFSET() WHERE Id=@Id AND Estado IN(N'Pendiente',N'Error');
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_GuardarHecho @UsuarioId int,@Origen nvarchar(20),@Hecho nvarchar(20),@Clave nvarchar(80),@Datos nvarchar(max),@Id int OUTPUT AS
BEGIN
 SET NOCOUNT ON;DECLARE @H varbinary(32)=HASHBYTES('SHA2_256',@Datos),@F date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Ide nvarchar(50)=JSON_VALUE(@Datos,'$.Tercero.Identificacion'),@Previa varbinary(32),@Estado nvarchar(15),@M nvarchar(300);SET @Id=NULL;
 IF NOT EXISTS(SELECT 1 FROM dbo.CnRegla WHERE Origen=@Origen AND Hecho=@Hecho) OR NULLIF(@Clave,N'') IS NULL OR @F IS NULL THROW 51303,N'El hecho necesita un origen y tipo conocidos, una clave y una fecha.',1;
 SELECT @Id=Id,@Previa=Huella,@Estado=Estado FROM dbo.CnHecho WITH(UPDLOCK,HOLDLOCK) WHERE Origen=@Origen AND Hecho=@Hecho AND Clave=@Clave;
 IF @Id IS NOT NULL AND @Previa=@H RETURN;
 IF @Id IS NOT NULL AND @Estado IN(N'Contabilizado',N'Omitido') BEGIN SET @M=N'El hecho '+@Hecho+N' '+@Clave+N' ya fue contabilizado con otros datos. El origen debe enviar una reversión.';THROW 51303,@M,1;END;
 IF @Ide IS NOT NULL AND JSON_VALUE(@Datos,'$.Tercero.Nombre') IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnTercero WHERE Identificacion=@Ide)
 BEGIN DECLARE @TI nvarchar(10)=ISNULL(JSON_VALUE(@Datos,'$.Tercero.Tipo'),N'CC'),@T int;INSERT dbo.CnTercero(TipoIdentificacion,Identificacion,DigitoVerificacion,Nombre,EsCliente,EsProveedor) VALUES(@TI,@Ide,CASE WHEN @TI=N'NIT' THEN dbo.fn_Cn_Digito(@Ide) END,LEFT(JSON_VALUE(@Datos,'$.Tercero.Nombre'),250),CASE WHEN @Origen=N'Asistencial' THEN 1 ELSE 0 END,CASE WHEN @Origen=N'Inventario' THEN 1 ELSE 0 END);SET @T=SCOPE_IDENTITY();EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Tercero',@T,N'Integración';END;
 DECLARE @Tot decimal(19,4)=ISNULL((SELECT SUM(ABS(Valor)) FROM OPENJSON(@Datos,'$.Componentes') WITH(Valor decimal(19,4),Lado char(1)) WHERE ISNULL(Lado,'D')='D'),0);
 IF @Tot=0 AND JSON_VALUE(@Datos,'$.Reversa') IS NOT NULL SELECT TOP(1) @Tot=d.Total FROM dbo.CnHecho h JOIN dbo.CnDocumento d ON d.Id=h.DocumentoId WHERE h.Origen=@Origen AND h.Clave=JSON_VALUE(@Datos,'$.Reversa') ORDER BY h.Id;
 IF @Id IS NULL BEGIN INSERT dbo.CnHecho(Origen,Hecho,Clave,Fecha,Total,Datos,Huella,UsuarioId) VALUES(@Origen,@Hecho,@Clave,@F,@Tot,@Datos,@H,@UsuarioId);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.CnHecho SET Fecha=@F,Total=@Tot,Datos=@Datos,Huella=@H,Estado=N'Pendiente',Mensaje=N'Actualizado por el origen.',Recibido=SYSDATETIMEOFFSET() WHERE Id=@Id;
END;
GO
-- Puerta única para cualquier módulo. @Paquete: [{Origen,Hecho,Clave,Fecha,Tercero:{Tipo,Identificacion,Nombre},Detalle,Reversa,Componentes:[...]}]
CREATE OR ALTER PROCEDURE dbo.usp_Cn_RecibirHechos @UsuarioId int,@Paquete nvarchar(max) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.integracion',N'Crear';
 IF ISJSON(@Paquete)<>1 OR LEFT(LTRIM(@Paquete),1)<>N'[' OR (SELECT COUNT(*) FROM OPENJSON(@Paquete)) NOT BETWEEN 1 AND 2000 THROW 51303,N'El paquete debe ser una lista JSON de 1 a 2.000 hechos.',1;
 DECLARE @N int=0,@Id int,@O nvarchar(20),@H nvarchar(20),@K nvarchar(80),@D nvarchar(max);DECLARE @Ids TABLE(Id int);
 DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT JSON_VALUE(value,'$.Origen'),JSON_VALUE(value,'$.Hecho'),JSON_VALUE(value,'$.Clave'),value FROM OPENJSON(@Paquete) ORDER BY CONVERT(int,[key]);
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;OPEN c;FETCH NEXT FROM c INTO @O,@H,@K,@D;
 WHILE @@FETCH_STATUS=0 BEGIN EXEC dbo.usp_Cn_GuardarHecho @UsuarioId,@O,@H,@K,@D,@Id OUTPUT;SET @N+=1;INSERT @Ids VALUES(@Id);FETCH NEXT FROM c INTO @O,@H,@K,@D;END;CLOSE c;DEALLOCATE c;COMMIT;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
 DECLARE a CURSOR LOCAL FAST_FORWARD FOR SELECT h.Id FROM dbo.CnHecho h JOIN @Ids i ON i.Id=h.Id JOIN dbo.CnRegla r ON r.Origen=h.Origen AND r.Hecho=h.Hecho WHERE h.Estado=N'Pendiente' AND r.Automatica=1 AND r.Activo=1 ORDER BY h.Id;OPEN a;FETCH NEXT FROM a INTO @Id;WHILE @@FETCH_STATUS=0 BEGIN EXEC dbo.usp_Cn_AplicarHecho @UsuarioId,@Id;FETCH NEXT FROM a INTO @Id;END;CLOSE a;DEALLOCATE a;
 SELECT @N Afectados;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_ProcesarHechos @UsuarioId int,@Id int=0,@Origen nvarchar(20)=NULL,@Accion nvarchar(20)=N'Contabilizar',@Motivo nvarchar(500)=NULL AS
BEGIN
 SET NOCOUNT ON;DECLARE @P nvarchar(20)=CASE @Accion WHEN N'Omitir' THEN N'Anular' WHEN N'Simular' THEN N'Consultar' ELSE N'Aprobar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.integracion',@P;
 IF @Accion=N'Simular' BEGIN EXEC dbo.usp_Cn_AplicarHecho @UsuarioId,@Id,1;RETURN;END;
 IF @Accion=N'Omitir'
 BEGIN
  IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51303,N'Indica por qué se omite el hecho.',1;
  UPDATE dbo.CnHecho SET Estado=N'Omitido',Mensaje=@Motivo,Procesado=SYSDATETIMEOFFSET() WHERE Id=@Id AND Estado IN(N'Pendiente',N'Error');IF @@ROWCOUNT=0 THROW 51303,N'El hecho ya fue procesado.',1;
  EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Hecho',@Id,N'Omitir',@Motivo;SELECT 1 Afectados,0 Errores;RETURN;
 END;
 DECLARE @L TABLE(Id int PRIMARY KEY);INSERT @L SELECT TOP(500) Id FROM dbo.CnHecho WHERE Estado IN(N'Pendiente',N'Error') AND (Id=@Id OR (ISNULL(@Id,0)=0 AND (@Origen IS NULL OR Origen=@Origen))) ORDER BY Fecha,Id;
 DECLARE @H int;DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT l.Id FROM @L l JOIN dbo.CnHecho h ON h.Id=l.Id ORDER BY h.Fecha,h.Id;OPEN c;FETCH NEXT FROM c INTO @H;WHILE @@FETCH_STATUS=0 BEGIN EXEC dbo.usp_Cn_AplicarHecho @UsuarioId,@H;FETCH NEXT FROM c INTO @H;END;CLOSE c;DEALLOCATE c;
 SELECT ISNULL(SUM(CASE WHEN h.Estado IN(N'Contabilizado',N'Omitido') THEN 1 ELSE 0 END),0) Afectados,ISNULL(SUM(CASE WHEN h.Estado=N'Error' THEN 1 ELSE 0 END),0) Errores FROM dbo.CnHecho h JOIN @L l ON l.Id=h.Id;
END;
GO
-- Recoge lo pendiente de Nómina e Inventario de SIGAV. Solo lee esos módulos.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_TraerHechos @UsuarioId int,@Origen nvarchar(20) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.integracion',N'Crear';
 IF @Origen NOT IN(N'Nomina',N'Inventario') OR @Origen IS NULL THROW 51303,N'Selecciona Nómina o Inventario. Activo Fijo se revisa desde Validación de módulos.',1;
 DECLARE @T TABLE(Hecho nvarchar(20),Clave nvarchar(80),Datos nvarchar(max));DECLARE @N int=0,@Revisados int=0,@Id int,@H nvarchar(20),@K nvarchar(80),@D nvarchar(max),@Previa varbinary(32);
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 IF @Origen=N'Nomina'
 BEGIN
  -- Una reversión del origen retira de pendientes lo que nunca llegó al libro.
  UPDATE h SET Estado=N'Omitido',Mensaje=N'Asiento reversado en Nómina antes de contabilizar. No afecta el libro.',Procesado=SYSDATETIMEOFFSET()
  FROM dbo.CnHecho h JOIN SigavSeguridad.dbo.NmAsientoInterno a ON h.Clave=CONVERT(nvarchar(80),a.Id)
  WHERE h.Origen=N'Nomina' AND h.Hecho=N'Liquidacion' AND h.Estado IN(N'Pendiente',N'Error') AND h.DocumentoId IS NULL AND a.Estado=N'Reversado' AND JSON_VALUE(h.Datos,'$.Fuente')=N'SIGAV';
  INSERT @T SELECT TOP(2000) N'Liquidacion',CONVERT(nvarchar(20),a.Id),(SELECT N'SIGAV' Fuente,N'Nomina' Origen,N'Liquidacion' Hecho,CONVERT(nvarchar(20),a.Id) Clave,p.Fin Fecha,JSON_QUERY((SELECT dbo.fn_Cn_Parametro(N'EmpresaNit') Identificacion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) Tercero,N'Nómina '+p.Codigo Detalle,
   (SELECT N'Nomina' Componente,l.Cuenta,CASE WHEN l.Debito>0 THEN N'D' ELSE N'C' END Lado,l.Debito+l.Credito Valor,l.Identificacion Tercero,CONVERT(nvarchar(60),l.CentroCostoId) CentroOrigenId,dbo.fn_Cn_CentroOrigen(N'Nomina',CONVERT(nvarchar(60),l.CentroCostoId),k.Codigo) Centro,N'NOM-'+CONVERT(nvarchar(20),a.Id) DocRef,l.Descripcion Detalle FROM SigavSeguridad.dbo.NmAsientoLinea l LEFT JOIN SigavSeguridad.dbo.NmCatalogo k ON k.Id=l.CentroCostoId AND k.Tipo=N'centros-costo' WHERE l.AsientoId=a.Id ORDER BY l.Id FOR JSON PATH) Componentes FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
  FROM SigavSeguridad.dbo.NmAsientoInterno a JOIN SigavSeguridad.dbo.NmLiquidacion q ON q.Id=a.LiquidacionId JOIN SigavSeguridad.dbo.NmPeriodo p ON p.Id=q.PeriodoId
  LEFT JOIN dbo.CnHecho h ON h.Origen=N'Nomina' AND h.Hecho=N'Liquidacion' AND h.Clave=CONVERT(nvarchar(80),a.Id)
  JOIN SigavSeguridad.dbo.vw_Nm_Empresa empresa ON empresa.Id=p.EmpresaId AND empresa.Nit=dbo.fn_Cn_Parametro(N'EmpresaNit')
  WHERE a.EsPrueba=0 AND q.EsPrueba=0 AND a.Estado=N'Preparado' AND q.Estado IN(N'Aprobada',N'Cerrada') AND (h.Id IS NULL OR h.Estado IN(N'Pendiente',N'Error')) ORDER BY CASE WHEN h.Id IS NULL THEN 0 ELSE 1 END,a.Id;
  -- Solo los terceros de asientos reales seleccionados se incorporan; no se sustituyen sus datos contables previos.
  INSERT dbo.CnTercero(TipoIdentificacion,Identificacion,Nombre)
  SELECT LEFT(e.TipoIdentificacion,10),e.Identificacion,LEFT(CONCAT(e.Nombres,N' ',e.Apellidos),250) FROM SigavSeguridad.dbo.NmEmpleado e
  WHERE LEN(e.Identificacion)<=50 AND EXISTS(SELECT 1 FROM SigavSeguridad.dbo.NmAsientoLinea l JOIN @T t ON t.Hecho=N'Liquidacion' AND t.Clave=CONVERT(nvarchar(80),l.AsientoId) WHERE l.Identificacion=e.Identificacion)
  AND NOT EXISTS(SELECT 1 FROM dbo.CnTercero c WHERE c.Identificacion=e.Identificacion);
  DECLARE @NuevosTerceros int=@@ROWCOUNT,@NotaTerceros nvarchar(500);IF @NuevosTerceros>0 BEGIN SET @NotaTerceros=CONVERT(nvarchar(12),@NuevosTerceros)+N' tercero(s) necesarios para asientos reales de Nómina.';EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Integracion',0,N'Terceros',@NotaTerceros;END;
  INSERT @T SELECT N'Reversion',CONVERT(nvarchar(20),a.Id),(SELECT N'SIGAV' Fuente,N'Nomina' Origen,N'Reversion' Hecho,CONVERT(nvarchar(20),a.Id) Clave,CONVERT(date,SWITCHOFFSET(tr.Fecha,'-05:00')) Fecha,CONVERT(nvarchar(20),a.Id) Reversa,JSON_QUERY((SELECT dbo.fn_Cn_Parametro(N'EmpresaNit') Identificacion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) Tercero,N'Reversión de asiento de Nómina #'+CONVERT(nvarchar(20),a.Id) Detalle FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
  FROM SigavSeguridad.dbo.NmAsientoInterno a JOIN dbo.CnHecho h ON h.Origen=N'Nomina' AND h.Hecho=N'Liquidacion' AND h.Clave=CONVERT(nvarchar(80),a.Id) JOIN dbo.CnDocumento d ON d.Id=h.DocumentoId AND d.Estado=N'Contabilizado'
  OUTER APPLY(SELECT MAX(Fecha) Fecha FROM SigavSeguridad.dbo.NmTrazaProceso WHERE Entidad=N'NmAsientoInterno' AND RegistroId=a.Id AND Operacion=N'Reversar')tr
  WHERE a.EsPrueba=0 AND a.Estado=N'Reversado' AND NOT EXISTS(SELECT 1 FROM dbo.CnHecho rv WHERE rv.Origen=N'Nomina' AND rv.Hecho=N'Reversion' AND rv.Clave=CONVERT(nvarchar(80),a.Id) AND rv.Estado IN(N'Contabilizado',N'Omitido'));
 END
 ELSE
  INSERT @T SELECT TOP(2000) d.Tipo,CONVERT(nvarchar(20),d.Id),(SELECT N'SIGAV' Fuente,N'Inventario' Origen,d.Tipo Hecho,CONVERT(nvarchar(20),d.Id) Clave,d.Fecha,JSON_QUERY((SELECT ISNULL(v.TipoIdentificacion,N'NIT') Tipo,ISNULL(v.Identificacion,dbo.fn_Cn_Parametro(N'EmpresaNit')) Identificacion,v.Nombre FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) Tercero,LEFT(N'Inventario #'+CONVERT(nvarchar(12),d.Id)+N' · '+d.Referencia,300) Detalle,CONVERT(nvarchar(20),d.ReferenciaId) Reversa,
   (SELECT N'Inventario' Componente,g.Codigo Clave,ABS(SUM(m.Valor)) Valor,CONVERT(nvarchar(60),s.Id) CentroOrigenId,dbo.fn_Cn_CentroOrigen(N'Inventario',CONVERT(nvarchar(60),s.Id),s.Codigo) Centro,LEFT(d.Referencia,50) DocRef,d.Fecha FechaRef,DATEADD(day,ISNULL(t.DiasCredito,30),d.Fecha) Vence FROM SigavInventario.dbo.IvMovimiento m JOIN SigavInventario.dbo.IvDocumentoDetalle i ON i.Id=m.DetalleId JOIN SigavInventario.dbo.IvArticulo r ON r.Id=i.ArticuloId LEFT JOIN SigavInventario.dbo.IvCatalogo g ON g.Id=r.CategoriaId WHERE m.DocumentoId=d.Id GROUP BY g.Codigo HAVING SUM(m.Valor)<>0 FOR JSON PATH) Componentes FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
  FROM SigavInventario.dbo.IvDocumento d LEFT JOIN SigavInventario.dbo.IvProveedor v ON v.Id=d.ProveedorId LEFT JOIN dbo.CnTercero t ON t.Identificacion=v.Identificacion LEFT JOIN SigavInventario.dbo.IvBodega b ON b.Id=d.BodegaId LEFT JOIN SigavSeguridad.dbo.Dependencias s ON s.Id=b.DependenciaId
  LEFT JOIN dbo.CnHecho h ON h.Origen=N'Inventario' AND h.Hecho=d.Tipo AND h.Clave=CONVERT(nvarchar(80),d.Id)
  WHERE d.Estado IN(N'Aplicado',N'Revertido') AND EXISTS(SELECT 1 FROM dbo.CnRegla r WHERE r.Origen=N'Inventario' AND r.Hecho=d.Tipo AND r.Activo=1) AND (h.Id IS NULL OR h.Estado IN(N'Pendiente',N'Error')) ORDER BY CASE WHEN h.Id IS NULL THEN 0 ELSE 1 END,d.Id;
 DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Hecho,Clave,Datos FROM @T ORDER BY CONVERT(int,Clave),CASE WHEN Hecho=N'Reversion' THEN 1 ELSE 0 END;
 OPEN c;FETCH NEXT FROM c INTO @H,@K,@D;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SET @Previa=NULL;SELECT @Previa=Huella FROM dbo.CnHecho WHERE Origen=@Origen AND Hecho=@H AND Clave=@K;
  EXEC dbo.usp_Cn_GuardarHecho @UsuarioId,@Origen,@H,@K,@D,@Id OUTPUT;SET @Revisados+=1;
  IF @Previa IS NULL OR @Previa<>HASHBYTES('SHA2_256',@D) SET @N+=1;
  FETCH NEXT FROM c INTO @H,@K,@D;
 END;CLOSE c;DEALLOCATE c;COMMIT;
 SELECT @N Afectados,@Revisados Revisados;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_SembrarReglas AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.CnRegla(Origen,Hecho,Nombre,TipoDocumentoId,ReversaHecho) SELECT v.O,v.H,v.N,t.Id,v.R FROM(VALUES
 (N'Asistencial',N'FA',N'Factura de servicios de salud',N'FE',NULL),(N'Asistencial',N'RVFA',N'Anulación de factura',N'DV',N'FA'),
 (N'Asistencial',N'RC',N'Recibo de caja de paciente',N'01',NULL),(N'Asistencial',N'RVRC',N'Anulación de recibo de caja',N'ANR',N'RC'),
 (N'Asistencial',N'CD',N'Consumo de medicamentos e insumos',N'30',NULL),(N'Asistencial',N'DV',N'Devolución de consumo',N'31',NULL),
 (N'Asistencial',N'RD',N'Radicación de facturas',N'16',NULL),(N'Asistencial',N'RVRD',N'Reversión de radicación',N'36',N'RD'),
 (N'Asistencial',N'RDG',N'Radicación de glosa',N'19',NULL),(N'Asistencial',N'RVRDG',N'Reversión de radicación de glosa',N'101',N'RDG'),
 (N'Asistencial',N'RG',N'Respuesta de glosa',N'20',NULL),(N'Asistencial',N'RVRG',N'Reversión de respuesta de glosa',N'100',N'RG'),
 (N'Asistencial',N'NC',N'Nota crédito a factura',N'11',NULL),(N'Asistencial',N'RVNC',N'Reversión de nota crédito',N'11',N'NC'),
 (N'Inventario',N'Entrada',N'Entrada de compra',N'34',NULL),(N'Inventario',N'Salida',N'Salida de consumo',N'30',NULL),(N'Inventario',N'DevolucionConsumo',N'Devolución de consumo',N'31',NULL),(N'Inventario',N'DevolucionProveedor',N'Devolución a proveedor',N'35',NULL),
 (N'Inventario',N'AjusteEntrada',N'Ajuste de entrada',N'33',NULL),(N'Inventario',N'AjusteSalida',N'Ajuste de salida',N'33',NULL),(N'Inventario',N'Reversion',N'Reversión de documento de inventario',N'33',N'*'),
 (N'Nomina',N'Liquidacion',N'Liquidación de nómina',N'12',NULL),(N'Nomina',N'Reversion',N'Reversión de asiento de nómina',N'12',N'Liquidacion'))v(O,H,N,T,R) LEFT JOIN dbo.CnTipoDocumento t ON t.Codigo=v.T WHERE NOT EXISTS(SELECT 1 FROM dbo.CnRegla r WHERE r.Origen=v.O AND r.Hecho=v.H);
 UPDATE r SET TipoDocumentoId=t.Id FROM dbo.CnRegla r JOIN(VALUES(N'FA',N'FE'),(N'RVFA',N'DV'),(N'RC',N'01'),(N'RVRC',N'ANR'),(N'CD',N'30'),(N'DV',N'31'),(N'RD',N'16'),(N'RVRD',N'36'),(N'RDG',N'19'),(N'RVRDG',N'101'),(N'RG',N'20'),(N'RVRG',N'100'),(N'NC',N'11'),(N'RVNC',N'11'),(N'Entrada',N'34'),(N'Salida',N'30'),(N'DevolucionConsumo',N'31'),(N'DevolucionProveedor',N'35'),(N'AjusteEntrada',N'33'),(N'AjusteSalida',N'33'),(N'Reversion',N'33'),(N'Liquidacion',N'12'))v(H,T) ON v.H=r.Hecho JOIN dbo.CnTipoDocumento t ON t.Codigo=v.T WHERE r.TipoDocumentoId IS NULL;
END;
GO
EXEC dbo.usp_Cn_SembrarReglas;
GO
