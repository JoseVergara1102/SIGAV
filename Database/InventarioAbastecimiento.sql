SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'Abastecimiento pertenece a SigavInventario.',1;
IF COL_LENGTH(N'dbo.IvOrden',N'OrdenOrigenId') IS NULL ALTER TABLE dbo.IvOrden ADD OrdenOrigenId int NULL REFERENCES dbo.IvOrden(Id),OrdenOrigenVersion binary(8) NULL;
IF OBJECT_ID(N'dbo.IvConsignacion') IS NULL
 CREATE TABLE dbo.IvConsignacion(Id int IDENTITY PRIMARY KEY,Tipo nvarchar(20) NOT NULL,ProveedorId int NOT NULL REFERENCES dbo.IvProveedor(Id),BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),Fecha date NOT NULL,Remision nvarchar(100) NOT NULL,Observacion nvarchar(500) NOT NULL,ReferenciaId int NULL REFERENCES dbo.IvConsignacion(Id),Estado nvarchar(20) NOT NULL DEFAULT N'Borrador',UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Aplicado datetimeoffset NULL,Revertido datetimeoffset NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Huella varbinary(32) NOT NULL,Version rowversion,CHECK(Tipo IN(N'Entrada',N'Devolucion')),CHECK(Estado IN(N'Borrador',N'Aplicado',N'Anulado',N'Revertido')),CHECK((Tipo=N'Entrada' AND ReferenciaId IS NULL) OR (Tipo=N'Devolucion' AND ReferenciaId IS NOT NULL)));
IF OBJECT_ID(N'dbo.IvConsignacionDetalle') IS NULL
 CREATE TABLE dbo.IvConsignacionDetalle(Id int IDENTITY PRIMARY KEY,DocumentoId int NOT NULL REFERENCES dbo.IvConsignacion(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),Lote nvarchar(60) NOT NULL,Vence date NOT NULL,Cantidad decimal(18,4) NOT NULL,CostoReferencia decimal(18,6) NOT NULL,ReferenciaDetalleId int NULL REFERENCES dbo.IvConsignacionDetalle(Id),CHECK(Cantidad>0 AND CostoReferencia>=0));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvConsignacion') AND name=N'UX_IvConsignacion_Remision') CREATE UNIQUE INDEX UX_IvConsignacion_Remision ON dbo.IvConsignacion(ProveedorId,Remision) WHERE Tipo=N'Entrada' AND Estado<>N'Anulado' AND Estado<>N'Revertido';
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvConsignacionDetalle') AND name=N'IX_IvConsignacionDetalle_Referencia') CREATE INDEX IX_IvConsignacionDetalle_Referencia ON dbo.IvConsignacionDetalle(ReferenciaDetalleId) INCLUDE(DocumentoId,Cantidad);
IF OBJECT_ID(N'dbo.IvPresupuesto') IS NULL
 CREATE TABLE dbo.IvPresupuesto(Id int IDENTITY PRIMARY KEY,Periodo date NOT NULL,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),Monto decimal(24,6) NOT NULL,Observacion nvarchar(500) NOT NULL,Version rowversion,UNIQUE(Periodo,BodegaId),CHECK(DAY(Periodo)=1 AND Monto>=0));
IF OBJECT_ID(N'dbo.IvEvaluacionProveedor') IS NULL
 CREATE TABLE dbo.IvEvaluacionProveedor(Id int IDENTITY PRIMARY KEY,ProveedorId int NOT NULL REFERENCES dbo.IvProveedor(Id),OrdenId int NULL REFERENCES dbo.IvOrden(Id),Fecha date NOT NULL,Referencia nvarchar(100) NOT NULL,Calidad tinyint NOT NULL,Cumplimiento tinyint NOT NULL,Documentacion tinyint NOT NULL,Servicio tinyint NOT NULL,Precio tinyint NOT NULL,Observacion nvarchar(500) NOT NULL,Estado nvarchar(20) NOT NULL DEFAULT N'Vigente',UsuarioId int NOT NULL,Registrada datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),MotivoAnulacion nvarchar(500) NULL,AnuladaPor int NULL,Anulada datetimeoffset NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Huella varbinary(32) NOT NULL,Version rowversion,CHECK(Calidad BETWEEN 1 AND 5 AND Cumplimiento BETWEEN 1 AND 5 AND Documentacion BETWEEN 1 AND 5 AND Servicio BETWEEN 1 AND 5 AND Precio BETWEEN 1 AND 5),CHECK(Estado IN(N'Vigente',N'Anulada')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvEvaluacionProveedor') AND name=N'UX_IvEvaluacionProveedor_Orden') CREATE UNIQUE INDEX UX_IvEvaluacionProveedor_Orden ON dbo.IvEvaluacionProveedor(OrdenId) WHERE OrdenId IS NOT NULL AND Estado=N'Vigente';
GO
CREATE OR ALTER VIEW dbo.vw_Iv_ConsignacionDisponible
AS
 SELECT d.Id DetalleId,c.Id DocumentoId,c.ProveedorId,c.BodegaId,c.Fecha,c.Remision,d.ArticuloId,d.Lote,d.Vence,d.Cantidad Original,d.Cantidad-ISNULL(x.Cantidad,0) Cantidad,d.CostoReferencia,CONVERT(decimal(24,6),(d.Cantidad-ISNULL(x.Cantidad,0))*d.CostoReferencia) ValorReferencia
 FROM dbo.IvConsignacion c JOIN dbo.IvConsignacionDetalle d ON d.DocumentoId=c.Id OUTER APPLY(SELECT SUM(r.Cantidad) Cantidad FROM dbo.IvConsignacionDetalle r JOIN dbo.IvConsignacion h ON h.Id=r.DocumentoId WHERE r.ReferenciaDetalleId=d.Id AND h.Tipo=N'Devolucion' AND h.Estado=N'Aplicado')x WHERE c.Tipo=N'Entrada' AND c.Estado=N'Aplicado';
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ConsignacionGuardar @UsuarioId int,@Id int=0,@Version binary(8)=NULL,@Solicitud uniqueidentifier,@Datos nvarchar(max),@Items nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.consignacion',@Permiso;
 IF @Id<0 OR @Solicitud IS NULL OR ISJSON(@Datos)<>1 OR ISJSON(@Items)<>1 OR LEFT(LTRIM(@Items),1)<>N'[' OR (SELECT COUNT(*) FROM OPENJSON(@Items)) NOT BETWEEN 1 AND 1000 THROW 51203,N'La remisión requiere entre uno y mil renglones válidos.',1;
 DECLARE @Huella varbinary(32)=HASHBYTES('SHA2_256',@Datos+NCHAR(10)+@Items);
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Id=0 AND EXISTS(SELECT 1 FROM dbo.IvConsignacion WHERE Solicitud=@Solicitud)
 BEGIN
  SELECT @Id=Id FROM dbo.IvConsignacion WHERE Solicitud=@Solicitud AND UsuarioId=@UsuarioId AND Huella=@Huella;
  IF @Id=0 THROW 51203,N'La solicitud ya pertenece a otra remisión o contenido.',1;
  COMMIT;SELECT @Id Id;RETURN;
 END;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvConsignacion WHERE Id=@Id AND Estado=N'Borrador' AND Version=@Version) THROW 51204,N'El borrador cambió o ya fue procesado. Recarga la página.',1;
 DECLARE @Tipo nvarchar(20)=JSON_VALUE(@Datos,'$.Tipo'),@Proveedor int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ProveedorId')),@Bodega int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.BodegaId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Remision nvarchar(100)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Remision'))),N''),@Obs nvarchar(500)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Observacion'))),N''),@Referencia int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ReferenciaId'));
 IF @Tipo IS NULL OR @Tipo NOT IN(N'Entrada',N'Devolucion') OR @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) OR @Remision IS NULL OR @Obs IS NULL OR LEN(JSON_VALUE(@Datos,'$.Remision'))>100 OR LEN(JSON_VALUE(@Datos,'$.Observacion'))>500 THROW 51203,N'Revisa tipo, fecha, número de remisión y observaciones.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Bodega AND Activo=1) OR NOT EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Id=@Proveedor AND Activo=1) THROW 51203,N'La remisión requiere proveedor y bodega activos.',1;
 IF (@Tipo=N'Entrada' AND @Referencia IS NOT NULL) OR (@Tipo=N'Devolucion' AND NOT EXISTS(SELECT 1 FROM dbo.IvConsignacion WHERE Id=@Referencia AND Tipo=N'Entrada' AND Estado=N'Aplicado' AND ProveedorId=@Proveedor AND BodegaId=@Bodega AND Fecha<=@Fecha)) THROW 51203,N'La devolución requiere una entrada aplicada del mismo proveedor y bodega, con fecha no posterior.',1;
 IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.IvConsignacion WHERE Id=@Id AND (Tipo<>@Tipo OR ISNULL(ReferenciaId,0)<>ISNULL(@Referencia,0))) THROW 51203,N'Conserva el tipo y la referencia del borrador.',1;
 DECLARE @L TABLE(ArticuloId int,Lote nvarchar(60),Vence date,Cantidad decimal(18,4),Costo decimal(18,6),ReferenciaDetalleId int);
 IF EXISTS(SELECT 1 FROM OPENJSON(@Items) WHERE TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Cantidad')) IS NULL OR TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Cantidad')) NOT BETWEEN 0.0001 AND 999999999 OR ROUND(TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Cantidad')),4)<>TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Cantidad')) OR TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Costo')) IS NULL OR TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Costo')) NOT BETWEEN 0 AND 999999999 OR ROUND(TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Costo')),6)<>TRY_CONVERT(decimal(28,8),JSON_VALUE(value,'$.Costo')) OR LEN(JSON_VALUE(value,'$.Lote'))>60) THROW 51203,N'Revisa cantidades, costos de referencia, precisión y longitud de lotes.',1;
 INSERT @L SELECT ArticuloId,COALESCE(NULLIF(UPPER(LTRIM(RTRIM(Lote))),N''),N'-'),COALESCE(Vence,CONVERT(date,'19000101')),Cantidad,Costo,ReferenciaDetalleId FROM OPENJSON(@Items) WITH(ArticuloId int,Lote nvarchar(60),Vence date,Cantidad decimal(18,4),Costo decimal(18,6),ReferenciaDetalleId int);
 IF EXISTS(SELECT 1 FROM @L l LEFT JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE a.Id IS NULL OR (@Tipo=N'Entrada' AND a.Activo=0) OR (a.Lote=1 AND l.Lote=N'-') OR (a.Lote=0 AND l.Lote<>N'-') OR (a.Vencimiento=1 AND l.Vence=CONVERT(date,'19000101')) OR (a.Vencimiento=0 AND l.Vence<>CONVERT(date,'19000101')) OR (@Tipo=N'Entrada' AND l.ReferenciaDetalleId IS NOT NULL)) THROW 51203,N'Revisa artículos, lotes y vencimientos de todos los renglones.',1;
 IF @Tipo=N'Devolucion' AND EXISTS(SELECT 1 FROM @L GROUP BY ReferenciaDetalleId HAVING COUNT(*)>1) THROW 51203,N'Consolida la cantidad devuelta para cada renglón original.',1;
 IF @Tipo=N'Devolucion'
 BEGIN
  IF EXISTS(SELECT 1 FROM @L l LEFT JOIN dbo.IvConsignacionDetalle o ON o.Id=l.ReferenciaDetalleId AND o.DocumentoId=@Referencia AND o.ArticuloId=l.ArticuloId AND o.Lote=l.Lote AND o.Vence=l.Vence WHERE o.Id IS NULL) THROW 51203,N'Cada devolución debe conservar su renglón original.',1;
  UPDATE l SET Costo=o.CostoReferencia FROM @L l JOIN dbo.IvConsignacionDetalle o ON o.Id=l.ReferenciaDetalleId;
 END;
 IF @Id=0 BEGIN INSERT dbo.IvConsignacion(Tipo,ProveedorId,BodegaId,Fecha,Remision,Observacion,ReferenciaId,UsuarioId,Solicitud,Huella) VALUES(@Tipo,@Proveedor,@Bodega,@Fecha,@Remision,@Obs,@Referencia,@UsuarioId,@Solicitud,@Huella);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.IvConsignacion SET ProveedorId=@Proveedor,BodegaId=@Bodega,Fecha=@Fecha,Remision=@Remision,Observacion=@Obs,Huella=@Huella WHERE Id=@Id;
 DELETE dbo.IvConsignacionDetalle WHERE DocumentoId=@Id;
 INSERT dbo.IvConsignacionDetalle(DocumentoId,ArticuloId,Lote,Vence,Cantidad,CostoReferencia,ReferenciaDetalleId) SELECT @Id,ArticuloId,Lote,Vence,Cantidad,Costo,ReferenciaDetalleId FROM @L;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Consignacion',@Id,N'Guardar',(SELECT c.*,(SELECT d.* FROM dbo.IvConsignacionDetalle d WHERE d.DocumentoId=c.Id FOR JSON PATH) Items FROM dbo.IvConsignacion c WHERE c.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ResolverArticulos @UsuarioId int,@Codigos nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.consignacion',N'Crear';
 IF ISJSON(@Codigos)<>1 OR LEFT(LTRIM(@Codigos),1)<>N'[' OR (SELECT COUNT(*) FROM OPENJSON(@Codigos)) NOT BETWEEN 1 AND 1000 OR EXISTS(SELECT 1 FROM OPENJSON(@Codigos) WHERE type<>1 OR LEN(value)>80 OR NULLIF(LTRIM(RTRIM(value)),N'') IS NULL) THROW 51203,N'Envía entre uno y mil códigos válidos.',1;
 SELECT DISTINCT LTRIM(RTRIM(k.value)) Consulta,a.Id,a.Codigo,a.CodigoReferencia,a.Nombre,a.Fabricante,a.Presentacion,a.Lote,a.Vencimiento,u.Nombre Unidad FROM OPENJSON(@Codigos) k JOIN dbo.IvArticulo a ON a.Activo=1 AND (a.Codigo=LTRIM(RTRIM(k.value)) OR (a.CodigoReferencia=LTRIM(RTRIM(k.value)) AND NOT EXISTS(SELECT 1 FROM dbo.IvArticulo x WHERE x.Codigo=LTRIM(RTRIM(k.value)) AND x.Activo=1))) JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId ORDER BY Consulta,a.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ConsignacionProcesar @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Confirmar' THEN N'Aprobar' ELSE N'Anular' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.consignacion',@Permiso;
 IF @Accion NOT IN(N'Confirmar',N'Anular',N'Revertir') OR @Accion IS NULL THROW 51203,N'La operación de consignación no está permitida.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Tipo nvarchar(20),@Estado nvarchar(20),@Fecha date,@Ref int,@Bodega int,@Proveedor int;
 SELECT @Tipo=Tipo,@Estado=Estado,@Fecha=Fecha,@Ref=ReferenciaId,@Bodega=BodegaId,@Proveedor=ProveedorId FROM dbo.IvConsignacion WHERE Id=@Id AND Version=@Version;
 IF @Tipo IS NULL THROW 51204,N'La remisión cambió o no existe. Recarga la página.',1;
 IF @Accion IN(N'Confirmar',N'Revertir') EXEC dbo.usp_Iv_ExigirPeriodo @Fecha;
 IF @Accion=N'Confirmar'
 BEGIN
  IF @Estado<>N'Borrador' OR NOT EXISTS(SELECT 1 FROM dbo.IvConsignacionDetalle WHERE DocumentoId=@Id) THROW 51203,N'Solo se confirma un borrador con productos.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Bodega AND Activo=1) OR NOT EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Id=@Proveedor AND Activo=1) THROW 51203,N'La bodega o el proveedor están inactivos.',1;
  IF @Tipo=N'Entrada' AND EXISTS(SELECT 1 FROM dbo.IvConsignacionDetalle d JOIN dbo.IvArticulo a ON a.Id=d.ArticuloId WHERE d.DocumentoId=@Id AND (a.Activo=0 OR (d.Vence<>CONVERT(date,'19000101') AND d.Vence<CONVERT(date,GETDATE())))) THROW 51203,N'La entrada contiene artículos inactivos o vencidos.',1;
  IF @Tipo=N'Devolucion'
  BEGIN
   IF NOT EXISTS(SELECT 1 FROM dbo.IvConsignacion WHERE Id=@Ref AND Estado=N'Aplicado' AND ProveedorId=@Proveedor AND BodegaId=@Bodega AND Fecha<=@Fecha) THROW 51203,N'La remisión original ya no está disponible.',1;
   IF EXISTS(SELECT 1 FROM dbo.IvConsignacionDetalle d LEFT JOIN dbo.vw_Iv_ConsignacionDisponible s ON s.DetalleId=d.ReferenciaDetalleId WHERE d.DocumentoId=@Id AND (s.DetalleId IS NULL OR d.Cantidad>s.Cantidad)) THROW 51205,N'La devolución supera la cantidad disponible del renglón original.',1;
  END;
  UPDATE dbo.IvConsignacion SET Estado=N'Aplicado',Aplicado=SYSDATETIMEOFFSET() WHERE Id=@Id;
 END;
 IF @Accion IN(N'Anular',N'Revertir')
 BEGIN
  IF LEN(ISNULL(LTRIM(RTRIM(@Motivo)),N''))<10 THROW 51203,N'Documenta el motivo con al menos diez caracteres.',1;
  IF (@Accion=N'Anular' AND @Estado<>N'Borrador') OR (@Accion=N'Revertir' AND @Estado<>N'Aplicado') THROW 51203,N'El estado actual no permite esta operación.',1;
  IF @Accion=N'Revertir' AND @Tipo=N'Entrada' AND EXISTS(SELECT 1 FROM dbo.IvConsignacion WHERE ReferenciaId=@Id AND Estado IN(N'Borrador',N'Aplicado')) THROW 51203,N'Resuelve primero las devoluciones vinculadas a esta remisión.',1;
  UPDATE dbo.IvConsignacion SET Estado=CASE WHEN @Accion=N'Anular' THEN N'Anulado' ELSE N'Revertido' END,Revertido=CASE WHEN @Accion=N'Revertir' THEN SYSDATETIMEOFFSET() END WHERE Id=@Id;
 END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Consignacion',@Id,@Accion,(SELECT @Motivo Motivo,c.* FROM dbo.IvConsignacion c WHERE c.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER VIEW dbo.vw_Iv_Presupuesto
AS
 SELECT p.*,CONVERT(decimal(24,6),ISNULL(c.Comprometido,0)) Comprometido,CONVERT(decimal(24,6),ISNULL(e.Ejecutado,0)-ISNULL(r.Devuelto,0)) Ejecutado,CONVERT(decimal(24,6),p.Monto-ISNULL(c.Comprometido,0)-ISNULL(e.Ejecutado,0)+ISNULL(r.Devuelto,0)) Disponible
 FROM dbo.IvPresupuesto p
 OUTER APPLY(SELECT SUM(CONVERT(decimal(24,6),(l.Cantidad-ISNULL(x.Cantidad,0))*l.Costo)) Comprometido FROM dbo.IvOrden o JOIN dbo.IvOrdenDetalle l ON l.OrdenId=o.Id OUTER APPLY(SELECT SUM(d.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle d JOIN dbo.IvDocumento h ON h.Id=d.DocumentoId AND h.Estado=N'Aplicado' WHERE d.OrdenDetalleId=l.Id)x WHERE o.Tipo=N'Compra' AND o.Estado IN(N'Aprobada',N'Parcial',N'Completa') AND o.BodegaId=p.BodegaId AND o.Fecha>=p.Periodo AND o.Fecha<=EOMONTH(p.Periodo))c
 OUTER APPLY(SELECT SUM(l.Valor) Ejecutado FROM dbo.IvDocumento h JOIN dbo.IvDocumentoDetalle l ON l.DocumentoId=h.Id LEFT JOIN dbo.IvOrden o ON o.Id=h.OrdenId WHERE h.Tipo=N'Entrada' AND h.Estado=N'Aplicado' AND h.BodegaId=p.BodegaId AND COALESCE(o.Fecha,h.Fecha)>=p.Periodo AND COALESCE(o.Fecha,h.Fecha)<=EOMONTH(p.Periodo))e
 OUTER APPLY(SELECT SUM(CONVERT(decimal(24,6),l.Valor*ISNULL(x.Cantidad,0)/NULLIF(l.Cantidad,0))) Devuelto FROM dbo.IvDocumento orig JOIN dbo.IvDocumentoDetalle l ON l.DocumentoId=orig.Id LEFT JOIN dbo.IvOrden o ON o.Id=orig.OrdenId OUTER APPLY(SELECT SUM(d.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle d JOIN dbo.IvDocumento h ON h.Id=d.DocumentoId WHERE d.ReferenciaDetalleId=l.Id AND h.Tipo=N'DevolucionProveedor' AND h.Estado=N'Aplicado')x WHERE orig.Tipo=N'Entrada' AND orig.Estado=N'Aplicado' AND orig.BodegaId=p.BodegaId AND COALESCE(o.Fecha,orig.Fecha)>=p.Periodo AND COALESCE(o.Fecha,orig.Fecha)<=EOMONTH(p.Periodo))r;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ValidarPresupuesto @BodegaId int
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51203,N'El control presupuestal requiere una transacción.',1;
 IF EXISTS(SELECT 1 FROM dbo.vw_Iv_Presupuesto WHERE BodegaId=@BodegaId AND Disponible<0) THROW 51207,N'La operación supera el presupuesto de la bodega y el mes. Revisa el disponible, los compromisos o solicita una ampliación documentada.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_PresupuestoGuardar @UsuarioId int,@Id int=0,@Periodo date,@BodegaId int,@Monto decimal(24,6),@Observacion nvarchar(500),@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.presupuesto',@Permiso;
 IF @Id<0 OR @Periodo IS NULL OR DAY(@Periodo)<>1 OR @Monto IS NULL OR @Monto<0 OR @Monto>999999999999999 OR LEN(ISNULL(LTRIM(RTRIM(@Observacion)),N''))<10 THROW 51203,N'Selecciona un mes, monto válido y justifica el presupuesto con al menos diez caracteres.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@BodegaId) THROW 51203,N'La bodega no existe.',1;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvPresupuesto WHERE Id=@Id AND Version=@Version AND Periodo=@Periodo AND BodegaId=@BodegaId) THROW 51204,N'El presupuesto cambió. Conserva su mes y bodega y recarga la página.',1;
 IF EXISTS(SELECT 1 FROM dbo.IvPresupuesto WHERE Periodo=@Periodo AND BodegaId=@BodegaId AND Id<>@Id) THROW 51203,N'Ya existe presupuesto para esa bodega y mes. Edita el registro existente.',1;
 IF @Id=0 BEGIN INSERT dbo.IvPresupuesto(Periodo,BodegaId,Monto,Observacion) VALUES(@Periodo,@BodegaId,@Monto,@Observacion);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.IvPresupuesto SET Monto=@Monto,Observacion=@Observacion WHERE Id=@Id;
 EXEC dbo.usp_Iv_ValidarPresupuesto @BodegaId;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Presupuesto',@Id,@Permiso,(SELECT * FROM dbo.vw_Iv_Presupuesto WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ClonarOrden @UsuarioId int,@Id int,@Version binary(8),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.compras',N'Consultar';EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.compras',N'Crear';
 IF @Solicitud IS NULL THROW 51203,N'La solicitud de copia no es válida.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Nuevo int;
 IF EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Solicitud=@Solicitud)
 BEGIN
  SELECT @Nuevo=Id FROM dbo.IvOrden WHERE Solicitud=@Solicitud AND OrdenOrigenId=@Id AND OrdenOrigenVersion=@Version AND UsuarioId=@UsuarioId;
  IF @Nuevo IS NULL THROW 51203,N'La solicitud ya pertenece a otra operación.',1;
  COMMIT;SELECT @Nuevo Id;RETURN;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvOrden o JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId JOIN dbo.IvBodega b ON b.Id=o.BodegaId WHERE o.Id=@Id AND o.Tipo=N'Compra' AND o.Version=@Version AND p.Activo=1 AND b.Activo=1) THROW 51204,N'Recarga la orden y comprueba que su proveedor y bodega estén activos.',1;
 IF EXISTS(SELECT 1 FROM dbo.IvOrdenDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE l.OrdenId=@Id AND a.Activo=0) THROW 51203,N'La orden contiene artículos inactivos. Prepara una orden nueva con los artículos vigentes.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvOrdenDetalle WHERE OrdenId=@Id) THROW 51203,N'La orden original no contiene artículos.',1;
 INSERT dbo.IvOrden(Tipo,BodegaId,ProveedorId,Fecha,Observacion,UsuarioId,Solicitud,OrdenOrigenId,OrdenOrigenVersion)
 SELECT N'Compra',BodegaId,ProveedorId,CONVERT(date,GETDATE()),LEFT(CONCAT(N'Copia de OC #',Id,N'. ',Observacion),500),@UsuarioId,@Solicitud,@Id,@Version FROM dbo.IvOrden WHERE Id=@Id;SET @Nuevo=SCOPE_IDENTITY();
 INSERT dbo.IvOrdenDetalle(OrdenId,ArticuloId,Cantidad,Costo) SELECT @Nuevo,ArticuloId,Cantidad,Costo FROM dbo.IvOrdenDetalle WHERE OrdenId=@Id;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Compra',@Nuevo,N'Clonar',(SELECT @Id OrdenOrigenId,@Nuevo OrdenNuevaId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Nuevo Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_EvaluacionProveedor @UsuarioId int,@Accion nvarchar(20)=N'Registrar',@Id int=0,@Datos nvarchar(max)=NULL,@Solicitud uniqueidentifier=NULL,@Version binary(8)=NULL,@Motivo nvarchar(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Registrar' THEN N'Crear' WHEN @Accion=N'Anular' THEN N'Anular' END;
 IF @Permiso IS NULL THROW 51203,N'Operación de evaluación no permitida.',1;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.proveedores',@Permiso;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Accion=N'Registrar'
 BEGIN
  IF ISJSON(@Datos)<>1 OR @Solicitud IS NULL THROW 51203,N'La evaluación no tiene datos válidos.',1;
  DECLARE @Huella varbinary(32)=HASHBYTES('SHA2_256',@Datos);
  IF EXISTS(SELECT 1 FROM dbo.IvEvaluacionProveedor WHERE Solicitud=@Solicitud)
  BEGIN
   SET @Id=0;SELECT @Id=Id FROM dbo.IvEvaluacionProveedor WHERE Solicitud=@Solicitud AND Huella=@Huella AND UsuarioId=@UsuarioId;
   IF @Id=0 THROW 51203,N'La solicitud pertenece a otra evaluación.',1;
   COMMIT;SELECT @Id Id;RETURN;
  END;
  DECLARE @Proveedor int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ProveedorId')),@Orden int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.OrdenId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Ref nvarchar(100)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Referencia'))),N''),@Calidad int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Calidad')),@Cumplimiento int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Cumplimiento')),@Documentacion int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Documentacion')),@Servicio int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Servicio')),@Precio int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Precio')),@Obs nvarchar(500)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Observacion'))),N'');
  IF NOT EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Id=@Proveedor) OR @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) OR @Ref IS NULL OR LEN(ISNULL(@Obs,N''))<10 OR LEN(JSON_VALUE(@Datos,'$.Referencia'))>100 OR LEN(JSON_VALUE(@Datos,'$.Observacion'))>500 OR ISNULL(@Calidad,0) NOT BETWEEN 1 AND 5 OR ISNULL(@Cumplimiento,0) NOT BETWEEN 1 AND 5 OR ISNULL(@Documentacion,0) NOT BETWEEN 1 AND 5 OR ISNULL(@Servicio,0) NOT BETWEEN 1 AND 5 OR ISNULL(@Precio,0) NOT BETWEEN 1 AND 5 THROW 51203,N'Revisa proveedor, fecha, soporte, observaciones y las cinco calificaciones de uno a cinco.',1;
  IF @Orden IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.IvOrden o WHERE o.Id=@Orden AND o.Tipo=N'Compra' AND o.ProveedorId=@Proveedor AND o.Estado IN(N'Parcial',N'Completa') AND o.Fecha<=@Fecha AND EXISTS(SELECT 1 FROM dbo.IvDocumento d WHERE d.OrdenId=o.Id AND d.Tipo=N'Entrada' AND d.Estado=N'Aplicado' AND d.Fecha<=@Fecha)) THROW 51203,N'La orden debe corresponder al proveedor y tener recepción registrada.',1;
  IF @Orden IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.IvEvaluacionProveedor WHERE OrdenId=@Orden AND Estado=N'Vigente') THROW 51203,N'Esa orden ya tiene evaluación vigente. Anula con motivo la anterior si debes corregirla.',1;
  INSERT dbo.IvEvaluacionProveedor(ProveedorId,OrdenId,Fecha,Referencia,Calidad,Cumplimiento,Documentacion,Servicio,Precio,Observacion,UsuarioId,Solicitud,Huella) VALUES(@Proveedor,@Orden,@Fecha,@Ref,@Calidad,@Cumplimiento,@Documentacion,@Servicio,@Precio,@Obs,@UsuarioId,@Solicitud,@Huella);SET @Id=SCOPE_IDENTITY();
 END
 ELSE
 BEGIN
  IF LEN(ISNULL(LTRIM(RTRIM(@Motivo)),N''))<10 THROW 51203,N'Documenta el motivo de anulación con al menos diez caracteres.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.IvEvaluacionProveedor WHERE Id=@Id AND Version=@Version AND Estado=N'Vigente') THROW 51204,N'La evaluación cambió o ya está anulada.',1;
  UPDATE dbo.IvEvaluacionProveedor SET Estado=N'Anulada',MotivoAnulacion=@Motivo,AnuladaPor=@UsuarioId,Anulada=SYSDATETIMEOFFSET() WHERE Id=@Id;
 END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'EvaluacionProveedor',@Id,@Accion,(SELECT * FROM dbo.IvEvaluacionProveedor WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
