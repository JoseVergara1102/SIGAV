-- Programación de pagos a proveedores: lote con fecha, banco y tope; aprobación; un egreso por proveedor.
IF OBJECT_ID(N'dbo.CnProgramacion',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CnProgramacion(Id int IDENTITY PRIMARY KEY,Nombre nvarchar(150) NOT NULL,Fecha date NOT NULL,CuentaBancariaId int NOT NULL REFERENCES dbo.CnCuentaBancaria(Id),MedioPago nvarchar(20) NOT NULL CHECK(MedioPago IN(N'Efectivo',N'Cheque',N'Consignacion',N'Transferencia',N'Tarjeta',N'Otro')),Tope decimal(18,2) NULL CHECK(Tope>0),Observacion nvarchar(500) NULL,
  Estado nvarchar(15) NOT NULL DEFAULT N'Preparacion' CHECK(Estado IN(N'Preparacion',N'Aprobada',N'Anulada')),Solicitud uniqueidentifier NOT NULL UNIQUE,UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),AprobadaPor int NULL,Aprobada datetimeoffset NULL,Motivo nvarchar(500) NULL,Version rowversion NOT NULL);
 CREATE INDEX IX_CnProgramacion_Fecha ON dbo.CnProgramacion(Fecha DESC,Id DESC);
 CREATE TABLE dbo.CnProgramacionDetalle(Id int IDENTITY PRIMARY KEY,ProgramacionId int NOT NULL REFERENCES dbo.CnProgramacion(Id),TerceroId int NOT NULL REFERENCES dbo.CnTercero(Id),CuentaId int NOT NULL REFERENCES dbo.CnCuenta(Id),DocRef nvarchar(50) NOT NULL,FechaRef date NOT NULL,Vence date NOT NULL,Saldo decimal(18,2) NOT NULL,Valor decimal(18,2) NOT NULL CHECK(Valor>0),DocumentoId int NULL REFERENCES dbo.CnDocumento(Id),CONSTRAINT UX_CnProgramacionDetalle UNIQUE(ProgramacionId,TerceroId,CuentaId,DocRef));
 CREATE INDEX IX_CnProgramacionDetalle_Referencia ON dbo.CnProgramacionDetalle(CuentaId,TerceroId,DocRef) INCLUDE(ProgramacionId,Valor,DocumentoId);
END;
GO
-- Pagado se deduce del egreso: si el comprobante se reversa, el documento vuelve a quedar por pagar.
CREATE OR ALTER VIEW dbo.vw_Cn_ProgramacionDetalle AS
 SELECT p.Id,p.ProgramacionId,p.TerceroId,p.CuentaId,p.DocRef,p.FechaRef,p.Vence,p.Saldo,p.Valor,p.DocumentoId,CONVERT(bit,CASE WHEN d.Id IS NULL THEN 0 ELSE 1 END) Pagado
 FROM dbo.CnProgramacionDetalle p LEFT JOIN dbo.CnDocumento d ON d.Id=p.DocumentoId AND d.Estado=N'Contabilizado';
GO
CREATE OR ALTER VIEW dbo.vw_Cn_Programacion AS
 SELECT p.Id,p.Nombre,p.Fecha,p.CuentaBancariaId,p.MedioPago,p.Tope,p.Observacion,p.Estado,p.UsuarioId,p.Creado,p.AprobadaPor,p.Aprobada,p.Motivo,p.Version,ISNULL(x.Proveedores,0) Proveedores,ISNULL(x.Documentos,0) Documentos,ISNULL(x.Total,0) Total,ISNULL(x.Pagado,0) Pagado,
  CONVERT(nvarchar(20),CASE WHEN p.Estado=N'Anulada' THEN N'Anulada' WHEN p.Estado=N'Preparacion' THEN N'En preparación' WHEN x.Pagados=x.Documentos THEN N'Pagada' WHEN x.Pagados>0 THEN N'Parcial' ELSE N'Aprobada' END) Situacion
 FROM dbo.CnProgramacion p OUTER APPLY(SELECT COUNT(DISTINCT d.TerceroId) Proveedores,COUNT(*) Documentos,SUM(CONVERT(int,d.Pagado)) Pagados,SUM(d.Valor) Total,SUM(CASE WHEN d.Pagado=1 THEN d.Valor ELSE 0 END) Pagado FROM dbo.vw_Cn_ProgramacionDetalle d WHERE d.ProgramacionId=p.Id)x;
GO
-- Documentos por pagar con saldo y lo que ya está comprometido en otras programaciones sin pagar.
CREATE OR ALTER FUNCTION dbo.fn_Cn_PorPagar(@Excluir int) RETURNS TABLE AS RETURN
 SELECT s.CuentaId,s.Cuenta,s.TerceroId,s.DocRef,s.FechaRef,ISNULL(s.Vence,s.FechaRef) Vence,s.Saldo,ISNULL(k.Valor,0) Comprometido,CASE WHEN s.Saldo>ISNULL(k.Valor,0) THEN s.Saldo-ISNULL(k.Valor,0) ELSE 0 END Disponible
 FROM(SELECT c.Id CuentaId,c.Codigo Cuenta,m.TerceroId,m.DocRef,ISNULL(MIN(m.FechaRef),MIN(m.Fecha)) FechaRef,MIN(CASE WHEN m.Valor<0 THEN m.Vence END) Vence,CONVERT(decimal(18,2),-SUM(m.Valor)) Saldo FROM dbo.CnCuenta c JOIN dbo.CnMovimiento m ON m.CuentaId=c.Id WHERE c.Tipo=N'PorPagar' AND m.DocRef IS NOT NULL GROUP BY c.Id,c.Codigo,m.TerceroId,m.DocRef HAVING SUM(m.Valor)<=-0.01)s
 LEFT JOIN(SELECT d.CuentaId,d.TerceroId,d.DocRef,SUM(d.Valor) Valor FROM dbo.vw_Cn_ProgramacionDetalle d JOIN dbo.CnProgramacion p ON p.Id=d.ProgramacionId AND p.Estado<>N'Anulada' WHERE d.Pagado=0 AND d.ProgramacionId<>ISNULL(@Excluir,0) GROUP BY d.CuentaId,d.TerceroId,d.DocRef)k ON k.CuentaId=s.CuentaId AND k.TerceroId=s.TerceroId AND k.DocRef=s.DocRef;
GO
-- Consultas. Lista y PorPagar: 0 filas, 1 total, 2 sumas. Detalle: 0 encabezado, 1 proveedores, 2 documentos, 3 historial.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Pagos @UsuarioId int,@Vista nvarchar(20),@Id int=NULL,@Desde date=NULL,@Hasta date=NULL,@Estado nvarchar(20)=NULL,@TerceroId int=NULL,@Q nvarchar(100)=NULL,@Pagina int=1,@Exportar bit=0 AS
BEGIN
 SET NOCOUNT ON;DECLARE @A nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.pagos',@A;
 IF @Vista IS NULL OR @Vista NOT IN(N'Lista',N'PorPagar',N'Detalle') THROW 51303,N'La consulta de pagos no es válida.',1;
 IF @Pagina IS NULL OR @Pagina NOT BETWEEN 1 AND 1000000 THROW 51303,N'La página no es válida.',1;
 IF @Desde>@Hasta THROW 51303,N'La fecha inicial no puede ser posterior a la final.',1;
 DECLARE @Hoy date=CONVERT(date,GETDATE()),@N int=CASE WHEN @Exportar=1 THEN 100000 WHEN @Vista=N'PorPagar' THEN 200 ELSE 50 END,@S int;SET @S=CASE WHEN @Exportar=1 THEN 0 ELSE (@Pagina-1)*@N END;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');DECLARE @P nvarchar(402)=REPLACE(REPLACE(REPLACE(@Q,N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%';DECLARE @B nvarchar(404)=N'%'+@P;
 IF @Vista=N'Lista'
 BEGIN
  IF @Estado IS NOT NULL AND @Estado NOT IN(N'En preparación',N'Aprobada',N'Parcial',N'Pagada',N'Anulada') THROW 51303,N'El estado de consulta no es válido.',1;
  SELECT p.Id,p.Nombre,p.Fecha,b.Nombre Banco,p.Proveedores,p.Documentos,p.Total,p.Pagado,p.Situacion INTO #L FROM dbo.vw_Cn_Programacion p JOIN dbo.CnCuentaBancaria b ON b.Id=p.CuentaBancariaId
  WHERE (@Desde IS NULL OR p.Fecha>=@Desde) AND (@Hasta IS NULL OR p.Fecha<=@Hasta) AND (@Estado IS NULL OR p.Situacion=@Estado) AND (@Q IS NULL OR p.Nombre LIKE @B OR CONVERT(nvarchar(12),p.Id)=@Q OR EXISTS(SELECT 1 FROM dbo.CnProgramacionDetalle d JOIN dbo.CnTercero t ON t.Id=d.TerceroId WHERE d.ProgramacionId=p.Id AND (t.Nombre LIKE @B OR t.Identificacion LIKE @P OR d.DocRef LIKE @P)));
  SELECT Id _Id,Id [Número],Nombre [Programación],Fecha [Fecha de pago],Banco [Caja o banco],Proveedores [Proveedores],Documentos [Documentos],Total [Total],Pagado [Pagado],Total-Pagado [Por pagar],Situacion [Estado] FROM #L ORDER BY Fecha DESC,Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM #L;
  SELECT ISNULL(SUM(CASE WHEN Vence<@Hoy THEN Saldo END),0) [Vencido],ISNULL(SUM(CASE WHEN Vence BETWEEN @Hoy AND DATEADD(day,7,@Hoy) THEN Saldo END),0) [Vence en 7 días],ISNULL(SUM(CASE WHEN Comprometido<Saldo THEN Comprometido ELSE Saldo END),0) [Programado],ISNULL(SUM(Disponible),0) [Sin programar] FROM dbo.fn_Cn_PorPagar(NULL);RETURN;
 END;
 IF @Vista=N'PorPagar'
 BEGIN
  SELECT x.*,t.Identificacion,RTRIM(t.Nombre) Nombre INTO #P FROM dbo.fn_Cn_PorPagar(@Id) x JOIN dbo.CnTercero t ON t.Id=x.TerceroId
  WHERE (@TerceroId IS NULL OR x.TerceroId=@TerceroId) AND (@Desde IS NULL OR x.Vence>=@Desde) AND (@Hasta IS NULL OR x.Vence<=@Hasta) AND (@Estado IS NULL OR (@Estado=N'Vencidos' AND x.Vence<@Hoy) OR (@Estado=N'Sin programar' AND x.Disponible>0)) AND (@Q IS NULL OR t.Nombre LIKE @B OR t.Identificacion LIKE @P OR x.DocRef LIKE @P OR x.Cuenta LIKE @P);
  SELECT TerceroId _TerceroId,CuentaId _CuentaId,Identificacion [Identificación],Nombre [Proveedor],DocRef [Documento],Cuenta [Cuenta],FechaRef [Fecha],Vence [Vence],CASE WHEN Vence<@Hoy THEN DATEDIFF(day,Vence,@Hoy) ELSE 0 END [Días vencido],Saldo [Saldo],Comprometido [Programado],Disponible [Disponible] FROM #P ORDER BY Vence,Nombre,DocRef,CuentaId OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM #P;SELECT ISNULL(SUM(Saldo),0) [Saldo],ISNULL(SUM(Comprometido),0) [Programado],ISNULL(SUM(Disponible),0) [Disponible] FROM #P;RETURN;
 END;
 SELECT p.*,b.Nombre Banco,b.CuentaId,uc.Nombre Creador,ua.Nombre Aprobador,ISNULL((SELECT SUM(s.Valor) FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) WHERE s.CuentaId=b.CuentaId),0) SaldoBanco FROM dbo.vw_Cn_Programacion p JOIN dbo.CnCuentaBancaria b ON b.Id=p.CuentaBancariaId LEFT JOIN dbo.vw_Cn_Usuario uc ON uc.Id=p.UsuarioId LEFT JOIN dbo.vw_Cn_Usuario ua ON ua.Id=p.AprobadaPor WHERE p.Id=@Id;
 SELECT d.TerceroId,t.Identificacion,RTRIM(t.Nombre) Nombre,t.Correo,COUNT(*) Documentos,SUM(d.Valor) Valor,SUM(CASE WHEN d.Pagado=1 THEN d.Valor ELSE 0 END) Pagado FROM dbo.vw_Cn_ProgramacionDetalle d JOIN dbo.CnTercero t ON t.Id=d.TerceroId WHERE d.ProgramacionId=@Id GROUP BY d.TerceroId,t.Identificacion,t.Nombre,t.Correo ORDER BY t.Nombre;
 SELECT d.TerceroId _TerceroId,d.CuentaId _CuentaId,d.DocumentoId _DocumentoId,d.Pagado _Pagado,t.Identificacion [Identificación],RTRIM(t.Nombre) [Proveedor],d.DocRef [Documento],c.Codigo [Cuenta],d.FechaRef [Fecha],d.Vence [Vence],d.Valor [Valor],ISNULL(s.Saldo,0) [Saldo actual],CASE WHEN d.Pagado=1 THEN v.Codigo ELSE N'' END [Comprobante],CASE WHEN d.Pagado=1 THEN ISNULL(r.Ref,N'') ELSE N'' END [Referencia de pago],CASE WHEN d.Pagado=1 THEN N'Pagado' WHEN p.Estado<>N'Anulada' AND ISNULL(s.Saldo,0)<d.Valor THEN N'Sin saldo' ELSE N'Por pagar' END [Estado]
 FROM dbo.vw_Cn_ProgramacionDetalle d JOIN dbo.CnProgramacion p ON p.Id=d.ProgramacionId JOIN dbo.CnTercero t ON t.Id=d.TerceroId JOIN dbo.CnCuenta c ON c.Id=d.CuentaId LEFT JOIN dbo.vw_Cn_Documento v ON v.Id=d.DocumentoId
 OUTER APPLY(SELECT CONVERT(decimal(18,2),-SUM(m.Valor)) Saldo FROM dbo.CnMovimiento m WHERE m.CuentaId=d.CuentaId AND m.TerceroId=d.TerceroId AND m.DocRef=d.DocRef)s OUTER APPLY(SELECT MAX(m.RefPago) Ref FROM dbo.CnMovimiento m WHERE m.DocumentoId=d.DocumentoId)r WHERE d.ProgramacionId=@Id ORDER BY t.Nombre,d.Vence,d.DocRef;
 SELECT a.Fecha,a.Operacion,a.Motivo,u.Nombre Usuario FROM dbo.CnAuditoria a LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=a.UsuarioId WHERE a.Entidad=N'Programacion' AND a.RegistroId=@Id AND a.Operacion<>N'Error' ORDER BY a.Id DESC;
END;
GO
-- Crea o modifica una programación en preparación. Un documento no se programa por más de lo disponible.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_GuardarProgramacion @UsuarioId int,@Id int=0,@Version binary(8)=NULL,@Solicitud uniqueidentifier,@Datos nvarchar(max),@Items nvarchar(max) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @A nvarchar(20)=CASE WHEN ISNULL(@Id,0)=0 THEN N'Crear' ELSE N'Editar' END,@Externa int=@@TRANCOUNT,@M nvarchar(1000);EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.pagos',@A;
 BEGIN TRY
  IF ISJSON(@Datos)<>1 OR ISJSON(@Items)<>1 OR LEFT(LTRIM(@Items),1)<>N'[' THROW 51303,N'Los datos de la programación no son válidos.',1;
  DECLARE @Nombre nvarchar(150)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Nombre'))),N''),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Banco int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CuentaBancariaId')),@Medio nvarchar(20)=JSON_VALUE(@Datos,'$.MedioPago'),@TopeTexto nvarchar(40)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Tope'))),N''),@Obs nvarchar(500)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Observacion'))),N''),@Tope decimal(18,2),@Total decimal(18,2);
  SET @Tope=TRY_CONVERT(decimal(18,2),@TopeTexto);
  IF @Nombre IS NULL THROW 51303,N'Escribe un nombre para la programación.',1;
  IF @Fecha IS NULL OR @Fecha<'20000101' OR @Fecha>='21000101' THROW 51303,N'Indica la fecha de pago.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.CnCuentaBancaria WHERE Id=@Banco AND Activo=1) THROW 51303,N'Selecciona la caja o el banco.',1;
  IF @Medio IS NULL OR @Medio NOT IN(N'Efectivo',N'Cheque',N'Consignacion',N'Transferencia',N'Tarjeta',N'Otro') THROW 51303,N'Selecciona el medio de pago.',1;
  IF @TopeTexto IS NOT NULL AND (@Tope IS NULL OR @Tope<=0) THROW 51303,N'El tope debe ser un valor mayor que cero.',1;
  IF @Solicitud IS NULL THROW 51303,N'La solicitud no es válida. Recarga la página.',1;
  DECLARE @I TABLE(TerceroId int,CuentaId int,DocRef nvarchar(50),Valor decimal(18,2));
  INSERT @I SELECT TerceroId,CuentaId,UPPER(LTRIM(RTRIM(DocRef))),TRY_CONVERT(decimal(18,2),Valor) FROM OPENJSON(@Items) WITH(TerceroId int,CuentaId int,DocRef nvarchar(50),Valor nvarchar(40));
  IF (SELECT COUNT(*) FROM @I) NOT BETWEEN 1 AND 2000 THROW 51303,N'Selecciona entre 1 y 2.000 documentos.',1;
  IF EXISTS(SELECT 1 FROM @I WHERE ISNULL(Valor,0)<=0) THROW 51303,N'Cada documento necesita un valor mayor que cero.',1;
  IF EXISTS(SELECT 1 FROM @I GROUP BY TerceroId,CuentaId,DocRef HAVING COUNT(*)>1) THROW 51303,N'Un documento está repetido en la selección.',1;
  SELECT @Total=SUM(Valor) FROM @I;IF @Total>@Tope BEGIN SET @M=N'La selección suma '+FORMAT(@Total,N'N2',N'es-CO')+N' y supera el tope de '+FORMAT(@Tope,N'N2',N'es-CO')+N'.';THROW 51303,@M,1;END;
  BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
  IF ISNULL(@Id,0)=0 AND EXISTS(SELECT 1 FROM dbo.CnProgramacion WHERE Solicitud=@Solicitud) BEGIN SELECT @Id=Id FROM dbo.CnProgramacion WHERE Solicitud=@Solicitud;COMMIT;SELECT @Id Id;RETURN;END;
  IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.CnProgramacion WHERE Id=@Id AND Version=@Version) THROW 51304,N'La programación cambió o no existe. Recarga la página.',1;
  IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.CnProgramacion WHERE Id=@Id AND Estado=N'Preparacion') THROW 51303,N'Solo se modifica una programación en preparación.',1;
  SELECT * INTO #Saldo FROM dbo.fn_Cn_PorPagar(@Id);
  SELECT TOP(1) @M=N'Documento '+i.DocRef+N' de '+ISNULL(RTRIM(t.Nombre),N'proveedor desconocido')+CASE WHEN s.DocRef IS NULL THEN N': no tiene saldo por pagar.' ELSE N': solo hay '+FORMAT(s.Disponible,N'N2',N'es-CO')+N' disponibles; el resto está pagado o en otra programación.' END FROM @I i LEFT JOIN #Saldo s ON s.CuentaId=i.CuentaId AND s.TerceroId=i.TerceroId AND s.DocRef=i.DocRef LEFT JOIN dbo.CnTercero t ON t.Id=i.TerceroId WHERE s.DocRef IS NULL OR i.Valor>s.Disponible ORDER BY i.DocRef;
  IF @M IS NOT NULL THROW 51303,@M,1;
  IF ISNULL(@Id,0)=0 BEGIN INSERT dbo.CnProgramacion(Nombre,Fecha,CuentaBancariaId,MedioPago,Tope,Observacion,Solicitud,UsuarioId) VALUES(@Nombre,@Fecha,@Banco,@Medio,@Tope,@Obs,@Solicitud,@UsuarioId);SET @Id=SCOPE_IDENTITY();END
  ELSE BEGIN UPDATE dbo.CnProgramacion SET Nombre=@Nombre,Fecha=@Fecha,CuentaBancariaId=@Banco,MedioPago=@Medio,Tope=@Tope,Observacion=@Obs WHERE Id=@Id;DELETE dbo.CnProgramacionDetalle WHERE ProgramacionId=@Id;END;
  INSERT dbo.CnProgramacionDetalle(ProgramacionId,TerceroId,CuentaId,DocRef,FechaRef,Vence,Saldo,Valor) SELECT @Id,i.TerceroId,i.CuentaId,i.DocRef,s.FechaRef,s.Vence,s.Saldo,i.Valor FROM @I i JOIN #Saldo s ON s.CuentaId=i.CuentaId AND s.TerceroId=i.TerceroId AND s.DocRef=i.DocRef;
  DECLARE @O nvarchar(20)=CASE @A WHEN N'Crear' THEN N'Crear' ELSE N'Modificar' END;EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Programacion',@Id,@O,NULL,@Items;
  COMMIT;SELECT @Id Id;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  -- El error queda en la auditoría para revisarlo desde la base.
  IF @Externa=0 BEGIN DECLARE @E nvarchar(500)=LEFT(ERROR_MESSAGE(),500),@R int=ISNULL(@Id,0);EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Programacion',@R,N'Error',@E,@Datos;END;
  THROW;
 END CATCH;
END;
GO
-- Aprobar, devolver, anular, retirar un proveedor o pagar. Cada pago genera y contabiliza un egreso por proveedor; si uno falla, no se registra ninguno.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_ProcesarProgramacion @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(500)=NULL,@TerceroId int=NULL,@Fecha date=NULL,@Pagos nvarchar(max)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @Externa int=@@TRANCOUNT,@M nvarchar(1000),@N int=0,@A nvarchar(20)=CASE @Accion WHEN N'Aprobar' THEN N'Aprobar' WHEN N'Pagar' THEN N'Aprobar' ELSE N'Anular' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.pagos',@A;
 SET @Motivo=NULLIF(LTRIM(RTRIM(@Motivo)),N'');
 BEGIN TRY
  IF @Accion IS NULL OR @Accion NOT IN(N'Aprobar',N'Devolver',N'Anular',N'Retirar',N'Pagar') THROW 51303,N'Operación inválida.',1;
  IF @Accion IN(N'Devolver',N'Anular',N'Retirar') AND @Motivo IS NULL THROW 51303,N'Escribe el motivo.',1;
  BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
  DECLARE @Estado nvarchar(15),@Nombre nvarchar(150),@Medio nvarchar(20),@Cuenta int,@BancoActivo bit,@Pagado decimal(18,2);
  SELECT @Estado=p.Estado,@Nombre=p.Nombre,@Medio=p.MedioPago,@Cuenta=b.CuentaId,@BancoActivo=b.Activo,@Pagado=p.Pagado FROM dbo.vw_Cn_Programacion p JOIN dbo.CnCuentaBancaria b ON b.Id=p.CuentaBancariaId WHERE p.Id=@Id AND p.Version=@Version;
  IF @Estado IS NULL THROW 51304,N'La programación cambió o no existe. Recarga la página.',1;
  IF @Accion=N'Aprobar'
  BEGIN
   IF @Estado<>N'Preparacion' THROW 51303,N'Solo se aprueba una programación en preparación.',1;
   SELECT * INTO #Saldo FROM dbo.fn_Cn_PorPagar(@Id);
   SELECT TOP(1) @M=N'El documento '+d.DocRef+N' de '+RTRIM(t.Nombre)+N' ya no tiene saldo suficiente. Modifica la programación.' FROM dbo.CnProgramacionDetalle d JOIN dbo.CnTercero t ON t.Id=d.TerceroId LEFT JOIN #Saldo s ON s.CuentaId=d.CuentaId AND s.TerceroId=d.TerceroId AND s.DocRef=d.DocRef WHERE d.ProgramacionId=@Id AND d.Valor>ISNULL(s.Disponible,0) ORDER BY d.DocRef;
   IF @M IS NOT NULL THROW 51303,@M,1;
   UPDATE dbo.CnProgramacion SET Estado=N'Aprobada',AprobadaPor=@UsuarioId,Aprobada=SYSDATETIMEOFFSET(),Motivo=NULL WHERE Id=@Id;
  END;
  IF @Accion=N'Devolver'
  BEGIN
   IF @Estado<>N'Aprobada' OR @Pagado>0 THROW 51303,N'Solo se devuelve una programación aprobada que no tenga pagos.',1;
   UPDATE dbo.CnProgramacion SET Estado=N'Preparacion',AprobadaPor=NULL,Aprobada=NULL,Motivo=@Motivo WHERE Id=@Id;
  END;
  IF @Accion=N'Anular'
  BEGIN
   IF @Estado=N'Anulada' OR @Pagado>0 THROW 51303,N'No se anula una programación con pagos. Retira lo pendiente o reversa los egresos.',1;
   UPDATE dbo.CnProgramacion SET Estado=N'Anulada',Motivo=@Motivo WHERE Id=@Id;
  END;
  IF @Accion=N'Retirar'
  BEGIN
   IF @Estado<>N'Aprobada' THROW 51303,N'Solo se retiran proveedores de una programación aprobada. En preparación, modifícala.',1;
   DELETE d FROM dbo.CnProgramacionDetalle d JOIN dbo.vw_Cn_ProgramacionDetalle v ON v.Id=d.Id WHERE d.ProgramacionId=@Id AND d.TerceroId=@TerceroId AND v.Pagado=0;SET @N=@@ROWCOUNT;
   IF @N=0 THROW 51303,N'Ese proveedor no tiene documentos pendientes en la programación.',1;
   IF NOT EXISTS(SELECT 1 FROM dbo.CnProgramacionDetalle WHERE ProgramacionId=@Id) THROW 51303,N'Es el único proveedor. Anula la programación.',1;
   UPDATE dbo.CnProgramacion SET Motivo=@Motivo WHERE Id=@Id;
  END;
  IF @Accion=N'Pagar'
  BEGIN
   IF @Estado<>N'Aprobada' THROW 51303,N'Aprueba la programación antes de pagar.',1;
   IF @BancoActivo=0 THROW 51303,N'La caja o el banco está inactivo.',1;
   IF @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) THROW 51303,N'La fecha del pago no puede ser futura.',1;
   IF @Pagos IS NULL OR ISJSON(@Pagos)<>1 THROW 51303,N'Selecciona los proveedores que pagaste.',1;
   DECLARE @T TABLE(Orden int IDENTITY PRIMARY KEY,TerceroId int,Ref nvarchar(60));INSERT @T SELECT TerceroId,NULLIF(LTRIM(RTRIM(RefPago)),N'') FROM OPENJSON(@Pagos) WITH(TerceroId int,RefPago nvarchar(60));
   IF NOT EXISTS(SELECT 1 FROM @T) THROW 51303,N'Selecciona los proveedores que pagaste.',1;
   IF EXISTS(SELECT 1 FROM @T GROUP BY TerceroId HAVING COUNT(*)>1) THROW 51303,N'Un proveedor está repetido.',1;
   SELECT TOP(1) @M=ISNULL(RTRIM(x.Nombre),N'El proveedor')+N': '+CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.vw_Cn_ProgramacionDetalle d WHERE d.ProgramacionId=@Id AND d.TerceroId=t.TerceroId AND d.Pagado=0) THEN N'no tiene pagos pendientes en esta programación.' ELSE N'indica el número del cheque, transferencia o consignación.' END FROM @T t LEFT JOIN dbo.CnTercero x ON x.Id=t.TerceroId
    WHERE NOT EXISTS(SELECT 1 FROM dbo.vw_Cn_ProgramacionDetalle d WHERE d.ProgramacionId=@Id AND d.TerceroId=t.TerceroId AND d.Pagado=0) OR (@Medio IN(N'Cheque',N'Transferencia',N'Consignacion') AND t.Ref IS NULL) ORDER BY t.Orden;
   IF @M IS NOT NULL THROW 51303,@M,1;
   DECLARE @Tipo int=(SELECT Id FROM dbo.CnTipoDocumento WHERE Codigo=dbo.fn_Cn_Parametro(N'TipoPago') AND Activo=1);IF @Tipo IS NULL THROW 51303,N'Configura el tipo de documento de pago en Parámetros.',1;
   DECLARE @O int=1,@Max int=(SELECT MAX(Orden) FROM @T),@Ter int,@Ref nvarchar(60),@Doc int,@Cab nvarchar(max),@Lineas nvarchar(max);
   WHILE @O<=@Max
   BEGIN
    SELECT @Ter=TerceroId,@Ref=Ref,@Doc=0 FROM @T WHERE Orden=@O;
    SET @Cab=(SELECT @Tipo TipoId,CONVERT(nvarchar(10),@Fecha,23) Fecha,@Ter TerceroId,N'Programación de pagos '+CONVERT(nvarchar(12),@Id)+N' · '+@Nombre Detalle FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
    SET @Lineas=(SELECT CuentaId,TerceroId,Debito,Credito,Detalle,DocRef,FechaRef,Vence,MedioPago,RefPago FROM(
      SELECT 0 G,d.Id Orden,d.CuentaId,d.TerceroId,d.Valor Debito,CONVERT(decimal(18,2),0) Credito,N'Pago de '+d.DocRef Detalle,d.DocRef,CONVERT(nvarchar(10),d.FechaRef,23) FechaRef,CONVERT(nvarchar(10),CASE WHEN d.Vence<d.FechaRef THEN d.FechaRef ELSE d.Vence END,23) Vence,CONVERT(nvarchar(20),NULL) MedioPago,CONVERT(nvarchar(60),NULL) RefPago FROM dbo.vw_Cn_ProgramacionDetalle d WHERE d.ProgramacionId=@Id AND d.TerceroId=@Ter AND d.Pagado=0
      UNION ALL SELECT 1,0,@Cuenta,@Ter,0,SUM(d.Valor),N'Salida por pago',NULL,NULL,NULL,@Medio,@Ref FROM dbo.vw_Cn_ProgramacionDetalle d WHERE d.ProgramacionId=@Id AND d.TerceroId=@Ter AND d.Pagado=0)x ORDER BY G,Orden FOR JSON PATH);
    EXEC dbo.usp_Cn_Preparar @UsuarioId,@Doc OUTPUT,NULL,NULL,@Cab,@Lineas,N'Tesoreria';EXEC dbo.usp_Cn_Asentar @UsuarioId,@Doc;
    UPDATE d SET DocumentoId=@Doc FROM dbo.CnProgramacionDetalle d JOIN dbo.vw_Cn_ProgramacionDetalle v ON v.Id=d.Id WHERE d.ProgramacionId=@Id AND d.TerceroId=@Ter AND v.Pagado=0;
    SET @N+=1;SET @O+=1;
   END;
   -- Cambia la versión para que un envío repetido no pague dos veces.
   UPDATE dbo.CnProgramacion SET Motivo=NULL WHERE Id=@Id;
  END;
  DECLARE @D nvarchar(max)=(SELECT @TerceroId TerceroId,@Fecha Fecha,JSON_QUERY(@Pagos) Pagos FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Programacion',@Id,@Accion,@Motivo,@D;
  COMMIT;SELECT @Id Id,@N Afectados;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  IF @Externa=0 BEGIN DECLARE @E nvarchar(500)=LEFT(ERROR_MESSAGE(),500),@J nvarchar(max)=(SELECT @Accion Accion,@Fecha Fecha,ERROR_PROCEDURE() Procedimiento,ERROR_LINE() Linea,ERROR_NUMBER() Numero FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);EXEC dbo.usp_Cn_Auditar @UsuarioId,N'Programacion',@Id,N'Error',@E,@J;END;
  THROW;
 END CATCH;
END;
GO
