CREATE OR ALTER PROCEDURE dbo.usp_Iv_Conteo @UsuarioId int,@Accion nvarchar(20),@Id int=0,@Version binary(8)=NULL,@BodegaId int=NULL,@Observacion nvarchar(500)=NULL,@Items nvarchar(max)=NULL,@Solicitud uniqueidentifier=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE @Accion WHEN N'Crear' THEN N'Crear' WHEN N'Guardar' THEN N'Editar' WHEN N'Aplicar' THEN N'Aprobar' ELSE N'Anular' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.conteos',@Permiso;
 IF @Accion NOT IN(N'Crear',N'Guardar',N'Aplicar',N'Anular') THROW 51203,N'Operación inválida.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Accion=N'Crear'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@BodegaId AND Activo=1) OR NULLIF(LTRIM(RTRIM(@Observacion)),N'') IS NULL THROW 51203,N'Selecciona la bodega e indica el motivo del conteo.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.IvSaldo WHERE BodegaId=@BodegaId AND Cantidad>0) THROW 51203,N'La bodega no tiene existencias. Registra primero sus saldos iniciales.',1;
  INSERT dbo.IvConteo(BodegaId,Fecha,Observacion,UsuarioId,Solicitud) VALUES(@BodegaId,CONVERT(date,GETDATE()),@Observacion,@UsuarioId,@Solicitud);SET @Id=SCOPE_IDENTITY();
  INSERT dbo.IvConteoDetalle(ConteoId,SaldoId,Esperado,VersionSaldo) SELECT @Id,Id,Cantidad,Version FROM dbo.IvSaldo WHERE BodegaId=@BodegaId AND Cantidad>0;
 END
 ELSE
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvConteo WHERE Id=@Id AND Estado=N'Borrador' AND Version=@Version) THROW 51204,N'El conteo cambió o ya fue aplicado. Recarga la página.',1;
  SELECT @BodegaId=BodegaId FROM dbo.IvConteo WHERE Id=@Id;
  IF @Accion=N'Guardar'
  BEGIN
   IF ISJSON(@Items)<>1 OR LEFT(LTRIM(@Items),1)<>N'[' THROW 51203,N'Los resultados del conteo no son válidos.',1;
   DECLARE @Contados TABLE(Id int,Contado decimal(18,4));
   INSERT @Contados SELECT Id,Contado FROM OPENJSON(@Items) WITH(Id int,Contado decimal(18,4));
   IF EXISTS(SELECT 1 FROM @Contados WHERE Contado<0 OR Id IS NULL) OR EXISTS(SELECT Id FROM @Contados GROUP BY Id HAVING COUNT(*)>1) OR EXISTS(SELECT 1 FROM @Contados c WHERE NOT EXISTS(SELECT 1 FROM dbo.IvConteoDetalle d WHERE d.Id=c.Id AND d.ConteoId=@Id)) OR (SELECT COUNT(*) FROM @Contados)<>(SELECT COUNT(*) FROM dbo.IvConteoDetalle WHERE ConteoId=@Id) THROW 51203,N'Incluye todas las líneas del conteo sin cantidades negativas ni repetidas.',1;
   UPDATE l SET Contado=c.Contado FROM dbo.IvConteoDetalle l JOIN @Contados c ON c.Id=l.Id WHERE l.ConteoId=@Id;
   UPDATE dbo.IvConteo SET Observacion=Observacion WHERE Id=@Id;
  END;
  IF @Accion=N'Anular' UPDATE dbo.IvConteo SET Estado=N'Anulado' WHERE Id=@Id;
  IF @Accion=N'Aplicar'
  BEGIN
   DECLARE @Hoy date=CONVERT(date,GETDATE());EXEC dbo.usp_Iv_ExigirPeriodo @Hoy;
   IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@BodegaId AND Activo=1) THROW 51203,N'La bodega está inactiva.',1;
   IF EXISTS(SELECT 1 FROM dbo.IvConteoDetalle WHERE ConteoId=@Id AND Contado IS NULL) THROW 51203,N'Completa y guarda todas las cantidades contadas antes de aplicar.',1;
   IF EXISTS(SELECT 1 FROM dbo.IvConteoDetalle d JOIN dbo.IvSaldo s ON s.Id=d.SaldoId WHERE d.ConteoId=@Id AND d.VersionSaldo<>s.Version) OR EXISTS(SELECT 1 FROM dbo.IvSaldo s WHERE s.BodegaId=@BodegaId AND s.Cantidad>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvConteoDetalle d WHERE d.ConteoId=@Id AND d.SaldoId=s.Id)) THROW 51205,N'Las existencias cambiaron después de abrir el conteo. Anúlalo y crea uno actualizado.',1;
   DECLARE @Documento int;
   INSERT dbo.IvDocumento(Tipo,BodegaId,Fecha,Referencia,Observacion,Estado,UsuarioId,Solicitud,Confirmado) SELECT N'Conteo',BodegaId,CONVERT(date,GETDATE()),CONCAT(N'CT-',Id),Observacion,N'Aplicado',@UsuarioId,NEWID(),SYSDATETIMEOFFSET() FROM dbo.IvConteo WHERE Id=@Id;SET @Documento=SCOPE_IDENTITY();
   DECLARE @Articulo int,@Lote nvarchar(60),@Vence date,@Cantidad decimal(18,4),@Valor decimal(24,6),@Costo decimal(18,6),@Detalle int;
   DECLARE diferencias CURSOR LOCAL FAST_FORWARD FOR SELECT s.ArticuloId,s.Lote,s.Vence,c.Contado-c.Esperado,CASE WHEN c.Contado=0 THEN -s.Valor ELSE CONVERT(decimal(24,6),(c.Contado-c.Esperado)*s.Valor/NULLIF(s.Cantidad,0)) END,CONVERT(decimal(18,6),s.Valor/NULLIF(s.Cantidad,0)) FROM dbo.IvConteoDetalle c JOIN dbo.IvSaldo s ON s.Id=c.SaldoId WHERE c.ConteoId=@Id AND c.Contado<>c.Esperado ORDER BY c.Id;
   OPEN diferencias;FETCH NEXT FROM diferencias INTO @Articulo,@Lote,@Vence,@Cantidad,@Valor,@Costo;
   WHILE @@FETCH_STATUS=0
   BEGIN
    INSERT dbo.IvDocumentoDetalle(DocumentoId,ArticuloId,Lote,Vence,Cantidad,Costo,Valor) VALUES(@Documento,@Articulo,@Lote,@Vence,ABS(@Cantidad),@Costo,ABS(@Valor));SET @Detalle=SCOPE_IDENTITY();
    EXEC dbo.usp_Iv_Asentar @UsuarioId,@Documento,@Detalle,@BodegaId,@Articulo,@Lote,@Vence,@Cantidad,@Valor;
    FETCH NEXT FROM diferencias INTO @Articulo,@Lote,@Vence,@Cantidad,@Valor,@Costo;
   END;
   CLOSE diferencias;DEALLOCATE diferencias;
   UPDATE dbo.IvConteo SET Estado=N'Aplicado',DocumentoId=@Documento WHERE Id=@Id;
  END;
 END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Conteo',@Id,@Accion,(SELECT c.*,(SELECT d.* FROM dbo.IvConteoDetalle d WHERE d.ConteoId=c.Id FOR JSON PATH) Items FROM dbo.IvConteo c WHERE c.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
