-- Inventario autónomo. Destino exclusivo: conexión independiente SigavInventarioContext / SigavInventario.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'Instala Inventario en la base de trabajo configurada.',1;
IF OBJECT_ID(N'dbo.IvCatalogo') IS NULL
BEGIN
 CREATE TABLE dbo.IvCatalogo(Id int IDENTITY PRIMARY KEY,Tipo nvarchar(20) NOT NULL,Codigo nvarchar(30) NOT NULL,Nombre nvarchar(120) NOT NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion,UNIQUE(Tipo,Codigo),CHECK(Tipo IN(N'Unidad',N'Categoria')));
 CREATE TABLE dbo.IvArticulo(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(40) NOT NULL UNIQUE,Nombre nvarchar(180) NOT NULL,UnidadId int NOT NULL REFERENCES dbo.IvCatalogo(Id),CategoriaId int NOT NULL REFERENCES dbo.IvCatalogo(Id),Lote bit NOT NULL,Vencimiento bit NOT NULL,Minimo decimal(18,4) NOT NULL DEFAULT 0,Maximo decimal(18,4) NOT NULL DEFAULT 0,CodigoBarras nvarchar(60) NULL,Cum nvarchar(40) NULL,Invima nvarchar(60) NULL,Descripcion nvarchar(500) NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion,CHECK(Minimo>=0 AND (Maximo=0 OR Maximo>=Minimo)),CHECK(Vencimiento=0 OR Lote=1));
 CREATE TABLE dbo.IvBodega(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(30) NOT NULL UNIQUE,Nombre nvarchar(120) NOT NULL,SedeId int NULL,DependenciaId int NULL,Descripcion nvarchar(500) NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion);
 CREATE TABLE dbo.IvProveedor(Id int IDENTITY PRIMARY KEY,Identificacion nvarchar(30) NOT NULL UNIQUE,Nombre nvarchar(180) NOT NULL,Correo nvarchar(150) NULL,Telefono nvarchar(40) NULL,Direccion nvarchar(200) NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion);
 CREATE TABLE dbo.IvOrden(Id int IDENTITY PRIMARY KEY,Tipo nvarchar(20) NOT NULL,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),ProveedorId int NULL REFERENCES dbo.IvProveedor(Id),DependenciaId int NULL,Fecha date NOT NULL,Observacion nvarchar(500) NOT NULL,Estado nvarchar(20) NOT NULL DEFAULT N'Borrador',UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion,CHECK(Tipo IN(N'Compra',N'Solicitud')),CHECK(Estado IN(N'Borrador',N'Aprobada',N'Parcial',N'Completa',N'Anulada')),CHECK((Tipo=N'Compra' AND ProveedorId IS NOT NULL) OR (Tipo=N'Solicitud' AND ProveedorId IS NULL)));
 CREATE TABLE dbo.IvOrdenDetalle(Id int IDENTITY PRIMARY KEY,OrdenId int NOT NULL REFERENCES dbo.IvOrden(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),Cantidad decimal(18,4) NOT NULL,Costo decimal(18,6) NOT NULL,UNIQUE(OrdenId,ArticuloId),CHECK(Cantidad>0 AND Costo>=0));
 CREATE TABLE dbo.IvDocumento(Id int IDENTITY PRIMARY KEY,Tipo nvarchar(30) NOT NULL,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),DestinoId int NULL REFERENCES dbo.IvBodega(Id),ProveedorId int NULL REFERENCES dbo.IvProveedor(Id),OrdenId int NULL REFERENCES dbo.IvOrden(Id),ReferenciaId int NULL REFERENCES dbo.IvDocumento(Id),Fecha date NOT NULL,Referencia nvarchar(100) NOT NULL,Observacion nvarchar(500) NOT NULL,Estado nvarchar(20) NOT NULL DEFAULT N'Borrador',UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Confirmado datetimeoffset NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion,CHECK(Tipo IN(N'SaldoInicial',N'Entrada',N'Salida',N'Traslado',N'AjusteEntrada',N'AjusteSalida',N'DevolucionProveedor',N'DevolucionConsumo',N'Reversion',N'Conteo')),CHECK(Estado IN(N'Borrador',N'Aplicado',N'Anulado',N'Revertido')),CHECK(DestinoId IS NULL OR DestinoId<>BodegaId));
 CREATE TABLE dbo.IvDocumentoDetalle(Id int IDENTITY PRIMARY KEY,DocumentoId int NOT NULL REFERENCES dbo.IvDocumento(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),Lote nvarchar(60) NOT NULL, Vence date NOT NULL,Cantidad decimal(18,4) NOT NULL,Costo decimal(18,6) NOT NULL,OrdenDetalleId int NULL REFERENCES dbo.IvOrdenDetalle(Id),ReferenciaDetalleId int NULL REFERENCES dbo.IvDocumentoDetalle(Id),CHECK(Cantidad>0 AND Costo>=0));
 CREATE TABLE dbo.IvSaldo(Id int IDENTITY PRIMARY KEY,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),Lote nvarchar(60) NOT NULL,Vence date NOT NULL,Cantidad decimal(18,4) NOT NULL DEFAULT 0,Valor decimal(24,6) NOT NULL DEFAULT 0,Version rowversion,UNIQUE(BodegaId,ArticuloId,Lote,Vence),CHECK(Cantidad>=0 AND Valor>=0),CHECK(Cantidad<>0 OR Valor=0));
 CREATE TABLE dbo.IvMovimiento(Id bigint IDENTITY PRIMARY KEY,DocumentoId int NOT NULL REFERENCES dbo.IvDocumento(Id),DetalleId int NOT NULL REFERENCES dbo.IvDocumentoDetalle(Id),SaldoId int NOT NULL REFERENCES dbo.IvSaldo(Id),Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Cantidad decimal(18,4) NOT NULL,Valor decimal(24,6) NOT NULL,SaldoCantidad decimal(18,4) NOT NULL,SaldoValor decimal(24,6) NOT NULL,UsuarioId int NOT NULL,OriginalId bigint NULL REFERENCES dbo.IvMovimiento(Id),CHECK(Cantidad<>0));
 CREATE UNIQUE INDEX UX_IvMovimiento_Reversion ON dbo.IvMovimiento(OriginalId) WHERE OriginalId IS NOT NULL;
 CREATE INDEX IX_IvMovimiento_Saldo ON dbo.IvMovimiento(SaldoId,Id) INCLUDE(DocumentoId,Cantidad,Valor);
 CREATE INDEX IX_IvDocumento_Orden ON dbo.IvDocumento(OrdenId,Estado);
 CREATE INDEX IX_IvDocumentoDetalle_Documento ON dbo.IvDocumentoDetalle(DocumentoId);
 CREATE TABLE dbo.IvConteo(Id int IDENTITY PRIMARY KEY,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),Fecha date NOT NULL,Observacion nvarchar(500) NOT NULL,Estado nvarchar(20) NOT NULL DEFAULT N'Borrador',DocumentoId int NULL REFERENCES dbo.IvDocumento(Id),UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion,CHECK(Estado IN(N'Borrador',N'Aplicado',N'Anulado')));
 CREATE TABLE dbo.IvConteoDetalle(Id int IDENTITY PRIMARY KEY,ConteoId int NOT NULL REFERENCES dbo.IvConteo(Id),SaldoId int NOT NULL REFERENCES dbo.IvSaldo(Id),Esperado decimal(18,4) NOT NULL,Contado decimal(18,4) NULL,VersionSaldo binary(8) NOT NULL,UNIQUE(ConteoId,SaldoId),CHECK(Contado>=0));
 CREATE TABLE dbo.IvAuditoria(Id bigint IDENTITY PRIMARY KEY,Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Entidad nvarchar(30) NOT NULL,RegistroId int NOT NULL,Operacion nvarchar(30) NOT NULL,Detalle nvarchar(max) NOT NULL);
 INSERT dbo.IvCatalogo(Tipo,Codigo,Nombre) VALUES(N'Unidad',N'UND',N'Unidad'),(N'Unidad',N'CAJA',N'Caja'),(N'Unidad',N'ML',N'Mililitro'),(N'Unidad',N'GR',N'Gramo'),(N'Categoria',N'MED',N'Medicamentos'),(N'Categoria',N'INS',N'Insumos clínicos'),(N'Categoria',N'ADM',N'Suministros administrativos'),(N'Categoria',N'ASE',N'Aseo y limpieza');
END;
GO
IF COL_LENGTH(N'dbo.IvDocumentoDetalle',N'Valor') IS NULL ALTER TABLE dbo.IvDocumentoDetalle ADD Valor decimal(24,6) NOT NULL CONSTRAINT DF_IvDocumentoDetalle_Valor DEFAULT 0;
IF COL_LENGTH(N'dbo.IvArticulo',N'Fabricante') IS NULL ALTER TABLE dbo.IvArticulo ADD Fabricante nvarchar(120) NULL,Presentacion nvarchar(120) NULL,Concentracion nvarchar(80) NULL,PrincipioActivo nvarchar(180) NULL,CodigoAtc nvarchar(30) NULL,Refrigerado bit NOT NULL CONSTRAINT DF_IvArticulo_Refrigerado DEFAULT 0,VigenciaRegistro date NULL;
IF COL_LENGTH(N'dbo.IvArticulo',N'CodigoReferencia') IS NULL ALTER TABLE dbo.IvArticulo ADD CodigoReferencia nvarchar(80) NULL;
IF COL_LENGTH(N'dbo.IvArticulo',N'FechaRegistroSanitario') IS NULL ALTER TABLE dbo.IvArticulo ADD FechaRegistroSanitario date NULL;
IF COL_LENGTH(N'dbo.IvArticulo',N'TipoArticulo') IS NULL ALTER TABLE dbo.IvArticulo ADD TipoArticulo nvarchar(60) NULL,Clasificacion nvarchar(120) NULL,FormaFarmaceutica nvarchar(250) NULL,Regulado bit NULL,Antibiotico bit NULL,RegistroVerificado bit NULL;
IF COL_LENGTH(N'dbo.IvDocumentoDetalle',N'LoteDestino') IS NULL ALTER TABLE dbo.IvDocumentoDetalle ADD LoteDestino nvarchar(60) NULL,VenceDestino date NULL;
IF OBJECT_ID(N'dbo.CK_IvDocumento_TipoOperacion') IS NULL
BEGIN
 -- Préstamos con terceros y rectificación de lote amplían los tipos del documento.
 DECLARE @QuitarTipo nvarchar(max)=(SELECT STRING_AGG(N'ALTER TABLE dbo.IvDocumento DROP CONSTRAINT '+QUOTENAME(name)+N';',N'') FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.IvDocumento') AND definition LIKE N'%SaldoInicial%');
 IF @QuitarTipo IS NOT NULL EXEC sys.sp_executesql @QuitarTipo;
 ALTER TABLE dbo.IvDocumento ADD CONSTRAINT CK_IvDocumento_TipoOperacion CHECK(Tipo IN(N'SaldoInicial',N'Entrada',N'Salida',N'Traslado',N'AjusteEntrada',N'AjusteSalida',N'DevolucionProveedor',N'DevolucionConsumo',N'Reversion',N'Conteo',N'PrestamoEntregado',N'DevPrestamoEntregado',N'PrestamoRecibido',N'DevPrestamoRecibido',N'RectificacionLote'));
END;
IF COL_LENGTH(N'dbo.IvProveedor',N'TipoIdentificacion') IS NULL ALTER TABLE dbo.IvProveedor ADD TipoIdentificacion nvarchar(10) NULL;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Orden @UsuarioId int,@Accion nvarchar(20),@Tipo nvarchar(20),@Id int=0,@Version binary(8)=NULL,@Datos nvarchar(max)=NULL,@Items nvarchar(max)=NULL,@Solicitud uniqueidentifier=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @Tipo NOT IN(N'Compra',N'Solicitud') OR @Accion NOT IN(N'Guardar',N'Aprobar',N'Anular') THROW 51203,N'Operación de orden inválida.',1;
 DECLARE @Modulo nvarchar(80)=CASE @Tipo WHEN N'Compra' THEN N'inv.compras' ELSE N'inv.solicitudes' END,@Permiso nvarchar(20)=CASE WHEN @Accion=N'Aprobar' THEN N'Aprobar' WHEN @Accion=N'Anular' THEN N'Anular' WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,@Permiso;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Id=@Id AND Tipo=@Tipo AND Version=@Version) THROW 51204,N'La orden cambió o no existe. Recarga la página.',1;
 IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Id=@Id AND Estado<>N'Borrador') AND @Accion<>N'Anular' THROW 51203,N'Solo se puede editar o aprobar una orden en borrador.',1;
 IF @Accion=N'Guardar'
 BEGIN
  IF ISJSON(@Datos)<>1 OR ISJSON(@Items)<>1 OR LEFT(LTRIM(@Items),1)<>N'[' OR (SELECT COUNT(*) FROM OPENJSON(@Items)) NOT BETWEEN 1 AND 200 THROW 51203,N'Agrega entre 1 y 200 artículos.',1;
  DECLARE @Bodega int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.BodegaId')),@Proveedor int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ProveedorId')),@Dependencia int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.DependenciaId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Obs nvarchar(500)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Observacion')));
  IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Bodega AND Activo=1) OR @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) OR NULLIF(@Obs,N'') IS NULL THROW 51203,N'Revisa bodega, fecha y descripción de la orden.',1;
  IF @Tipo=N'Compra' AND NOT EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Id=@Proveedor AND Activo=1) THROW 51203,N'Selecciona un proveedor activo.',1;
  IF @Tipo=N'Solicitud' AND NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Dependencias WHERE Id=@Dependencia AND Activa=1) THROW 51203,N'Selecciona la dependencia solicitante.',1;
  DECLARE @Lineas TABLE(ArticuloId int,Cantidad decimal(18,4),Costo decimal(18,6));
  INSERT @Lineas SELECT ArticuloId,Cantidad,ISNULL(Costo,0) FROM OPENJSON(@Items) WITH(ArticuloId int,Cantidad decimal(18,4),Costo decimal(18,6));
  IF EXISTS(SELECT 1 FROM @Lineas l LEFT JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE a.Id IS NULL OR a.Activo=0 OR ISNULL(l.Cantidad,0)<=0 OR l.Costo<0 OR (@Tipo=N'Compra' AND l.Costo=0)) OR EXISTS(SELECT ArticuloId FROM @Lineas GROUP BY ArticuloId HAVING COUNT(*)>1) THROW 51203,N'Revisa artículos activos, cantidades y costos; no repitas un artículo.',1;
  IF @Id=0 BEGIN INSERT dbo.IvOrden(Tipo,BodegaId,ProveedorId,DependenciaId,Fecha,Observacion,UsuarioId,Solicitud) VALUES(@Tipo,@Bodega,CASE WHEN @Tipo=N'Compra' THEN @Proveedor END,@Dependencia,@Fecha,@Obs,@UsuarioId,@Solicitud);SET @Id=SCOPE_IDENTITY();END
  ELSE UPDATE dbo.IvOrden SET BodegaId=@Bodega,ProveedorId=CASE WHEN @Tipo=N'Compra' THEN @Proveedor END,DependenciaId=@Dependencia,Fecha=@Fecha,Observacion=@Obs WHERE Id=@Id;
  IF EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE OrdenId=@Id) THROW 51203,N'La orden ya está asociada a documentos.',1;
  DELETE dbo.IvOrdenDetalle WHERE OrdenId=@Id;
  INSERT dbo.IvOrdenDetalle(OrdenId,ArticuloId,Cantidad,Costo) SELECT @Id,ArticuloId,Cantidad,CASE WHEN @Tipo=N'Compra' THEN Costo ELSE 0 END FROM @Lineas;
 END;
 IF @Accion=N'Aprobar' UPDATE dbo.IvOrden SET Estado=N'Aprobada' WHERE Id=@Id;
 IF @Accion=N'Anular'
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Id=@Id AND Estado IN(N'Completa',N'Anulada')) OR EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE OrdenId=@Id AND Estado IN(N'Borrador',N'Aplicado')) THROW 51203,N'La orden tiene documentos pendientes o aplicados. Anúlalos o reviértelos antes.',1;
  UPDATE dbo.IvOrden SET Estado=N'Anulada' WHERE Id=@Id;
 END;
 IF @Tipo=N'Compra' BEGIN DECLARE @BodegaPresupuesto int=(SELECT BodegaId FROM dbo.IvOrden WHERE Id=@Id);EXEC dbo.usp_Iv_ValidarPresupuesto @BodegaPresupuesto;END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,@Tipo,@Id,@Accion,(SELECT o.*,(SELECT d.* FROM dbo.IvOrdenDetalle d WHERE d.OrdenId=o.Id FOR JSON PATH) Items FROM dbo.IvOrden o WHERE o.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_GuardarDocumento @UsuarioId int,@Id int=0 OUTPUT,@Version binary(8)=NULL,@Datos nvarchar(max),@Items nvarchar(max),@Solicitud uniqueidentifier,@Interno bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.movimientos',@Permiso;
 IF ISJSON(@Datos)<>1 OR ISJSON(@Items)<>1 OR LEFT(LTRIM(@Items),1)<>N'[' OR (SELECT COUNT(*) FROM OPENJSON(@Items)) NOT BETWEEN 1 AND 200 THROW 51203,N'Agrega entre 1 y 200 líneas al documento.',1;
 DECLARE @Tipo nvarchar(30)=JSON_VALUE(@Datos,'$.Tipo'),@Bodega int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.BodegaId')),@Destino int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.DestinoId')),@Proveedor int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ProveedorId')),@Orden int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.OrdenId')),@ReferenciaId int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ReferenciaId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@Referencia nvarchar(100)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Referencia'))),@Obs nvarchar(500)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Observacion')));
 IF @Tipo NOT IN(N'SaldoInicial',N'Entrada',N'Salida',N'Traslado',N'AjusteEntrada',N'AjusteSalida',N'DevolucionProveedor',N'DevolucionConsumo',N'PrestamoEntregado',N'DevPrestamoEntregado',N'PrestamoRecibido',N'DevPrestamoRecibido',N'RectificacionLote') OR @Tipo IS NULL OR @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) OR NULLIF(@Obs,N'') IS NULL OR NULLIF(@Referencia,N'') IS NULL THROW 51203,N'Revisa tipo, fecha, referencia y motivo del documento.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Bodega AND Activo=1) OR (@Tipo=N'Traslado' AND (@Destino IS NULL OR @Destino=@Bodega OR NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Destino AND Activo=1))) OR (@Tipo<>N'Traslado' AND @Destino IS NOT NULL) THROW 51203,N'Revisa la bodega de origen y el destino del traslado.',1;
 IF @Tipo IN(N'Entrada',N'DevolucionProveedor',N'PrestamoEntregado',N'DevPrestamoEntregado',N'PrestamoRecibido',N'DevPrestamoRecibido')
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Id=@Proveedor AND Activo=1) THROW 51203,N'La operación requiere un proveedor o tercero activo.',1;
 END
 ELSE IF @Proveedor IS NOT NULL THROW 51203,N'El proveedor o tercero solo se utiliza en entradas, devoluciones a proveedor y préstamos.',1;
 DECLARE @Lineas TABLE(ArticuloId int,Lote nvarchar(60),Vence date,Cantidad decimal(18,4),Costo decimal(18,6),OrdenDetalleId int,ReferenciaDetalleId int,LoteDestino nvarchar(60),VenceDestino date);
 INSERT @Lineas SELECT ArticuloId,COALESCE(NULLIF(UPPER(LTRIM(RTRIM(Lote))),N''),N'-'),COALESCE(Vence,CONVERT(date,'19000101')),Cantidad,ISNULL(Costo,0),OrdenDetalleId,ReferenciaDetalleId,CASE WHEN @Tipo=N'RectificacionLote' THEN COALESCE(NULLIF(UPPER(LTRIM(RTRIM(LoteDestino))),N''),N'-') END,CASE WHEN @Tipo=N'RectificacionLote' THEN COALESCE(VenceDestino,CONVERT(date,'19000101')) END FROM OPENJSON(@Items) WITH(ArticuloId int,Lote nvarchar(60),Vence date,Cantidad decimal(18,4),Costo decimal(18,6),OrdenDetalleId int,ReferenciaDetalleId int,LoteDestino nvarchar(60),VenceDestino date);
 IF EXISTS(SELECT 1 FROM @Lineas l LEFT JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE a.Id IS NULL OR a.Activo=0 OR ISNULL(l.Cantidad,0)<=0 OR l.Costo<0 OR (a.Lote=1 AND l.Lote=N'-') OR (a.Lote=0 AND l.Lote<>N'-') OR (a.Vencimiento=1 AND l.Vence=CONVERT(date,'19000101')) OR (a.Vencimiento=0 AND l.Vence<>CONVERT(date,'19000101')) OR (@Tipo IN(N'SaldoInicial',N'Entrada',N'AjusteEntrada',N'PrestamoRecibido') AND l.Costo<=0)) THROW 51203,N'Revisa artículos, cantidades, costo unitario neto, lotes y vencimientos.',1;
 IF EXISTS(SELECT ArticuloId,Lote,Vence FROM @Lineas GROUP BY ArticuloId,Lote,Vence HAVING COUNT(*)>1) THROW 51203,N'No repitas el mismo artículo, lote y vencimiento; consolida su cantidad.',1;
 IF @Tipo=N'RectificacionLote' AND EXISTS(SELECT 1 FROM @Lineas l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE a.Lote=0 OR l.LoteDestino=N'-' OR (l.LoteDestino=l.Lote AND l.VenceDestino=l.Vence) OR (a.Vencimiento=1 AND l.VenceDestino=CONVERT(date,'19000101')) OR (a.Vencimiento=0 AND l.VenceDestino<>CONVERT(date,'19000101'))) THROW 51203,N'La rectificación requiere artículos con control de lote y un lote o vencimiento correcto diferente del registrado.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE Id=@Id AND Estado=N'Borrador' AND Version=@Version AND Tipo NOT IN(N'Reversion',N'Conteo')) THROW 51204,N'El documento cambió o ya fue confirmado. Recarga la página.',1;
 IF @Orden IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Id=@Orden AND Estado IN(N'Aprobada',N'Parcial') AND BodegaId=@Bodega AND ((Tipo=N'Compra' AND @Tipo=N'Entrada' AND ProveedorId=@Proveedor) OR (Tipo=N'Solicitud' AND @Tipo=N'Salida'))) THROW 51203,N'La orden debe estar aprobada y corresponder a la bodega, proveedor y operación.',1;
 IF EXISTS(SELECT 1 FROM @Lineas l WHERE (@Orden IS NULL AND l.OrdenDetalleId IS NOT NULL) OR (@Orden IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.IvOrdenDetalle o WHERE o.Id=l.OrdenDetalleId AND o.OrdenId=@Orden AND o.ArticuloId=l.ArticuloId))) THROW 51203,N'Cada línea debe corresponder al artículo de la orden seleccionada.',1;
 IF @Tipo IN(N'DevolucionProveedor',N'DevolucionConsumo',N'DevPrestamoEntregado',N'DevPrestamoRecibido')
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE Id=@ReferenciaId AND Estado=N'Aplicado' AND BodegaId=@Bodega AND ((@Tipo=N'DevPrestamoEntregado' AND Tipo=N'PrestamoEntregado' AND ProveedorId=@Proveedor) OR (@Tipo=N'DevPrestamoRecibido' AND Tipo=N'PrestamoRecibido' AND ProveedorId=@Proveedor) OR (@Tipo=N'DevolucionProveedor' AND Tipo=N'Entrada' AND ProveedorId=@Proveedor) OR (@Tipo=N'DevolucionConsumo' AND Tipo=N'Salida'))) THROW 51203,N'Selecciona un documento original aplicado de la misma bodega y proveedor.',1;
  -- Un préstamo se devuelve con el mismo artículo, pero el tercero puede entregar otro lote.
  IF EXISTS(SELECT 1 FROM @Lineas l WHERE NOT EXISTS(SELECT 1 FROM dbo.IvDocumentoDetalle d WHERE d.Id=l.ReferenciaDetalleId AND d.DocumentoId=@ReferenciaId AND d.ArticuloId=l.ArticuloId AND (@Tipo IN(N'DevPrestamoEntregado',N'DevPrestamoRecibido') OR d.Lote=l.Lote AND d.Vence=l.Vence))) THROW 51203,N'La devolución debe conservar el artículo de su documento original y, si no es un préstamo, también su lote y vencimiento.',1;
 END
 ELSE IF @ReferenciaId IS NOT NULL OR EXISTS(SELECT 1 FROM @Lineas WHERE ReferenciaDetalleId IS NOT NULL) THROW 51203,N'Las referencias a líneas originales solo se utilizan en devoluciones.',1;
 IF @Id=0 BEGIN INSERT dbo.IvDocumento(Tipo,BodegaId,DestinoId,ProveedorId,OrdenId,ReferenciaId,Fecha,Referencia,Observacion,UsuarioId,Solicitud) VALUES(@Tipo,@Bodega,@Destino,@Proveedor,@Orden,@ReferenciaId,@Fecha,@Referencia,@Obs,@UsuarioId,@Solicitud);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.IvDocumento SET Tipo=@Tipo,BodegaId=@Bodega,DestinoId=@Destino,ProveedorId=@Proveedor,OrdenId=@Orden,ReferenciaId=@ReferenciaId,Fecha=@Fecha,Referencia=@Referencia,Observacion=@Obs WHERE Id=@Id;
 DELETE dbo.IvDocumentoDetalle WHERE DocumentoId=@Id;
 INSERT dbo.IvDocumentoDetalle(DocumentoId,ArticuloId,Lote,Vence,Cantidad,Costo,OrdenDetalleId,ReferenciaDetalleId,LoteDestino,VenceDestino) SELECT @Id,ArticuloId,Lote,Vence,Cantidad,Costo,OrdenDetalleId,ReferenciaDetalleId,LoteDestino,VenceDestino FROM @Lineas;
 UPDATE dbo.IvDocumentoDetalle SET Valor=CONVERT(decimal(24,6),Cantidad*Costo) WHERE DocumentoId=@Id;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Documento',@Id,N'Guardar',(SELECT d.*,(SELECT i.* FROM dbo.IvDocumentoDetalle i WHERE i.DocumentoId=d.Id FOR JSON PATH) Items FROM dbo.IvDocumento d WHERE d.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;IF @Interno=0 SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
-- Asiento interno de existencias: siempre dentro de la transacción de confirmación.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Asentar @UsuarioId int,@DocumentoId int,@DetalleId int,@BodegaId int,@ArticuloId int,@Lote nvarchar(60),@Vence date,@Cantidad decimal(18,4),@Valor decimal(24,6),@OriginalId bigint=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51203,N'El movimiento requiere una transacción.',1;
 DECLARE @FechaDocumento date=(SELECT Fecha FROM dbo.IvDocumento WHERE Id=@DocumentoId);
 EXEC dbo.usp_Iv_ExigirPeriodo @FechaDocumento;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.movimientos',N'Aprobar';
 DECLARE @SaldoId int,@Actual decimal(18,4),@ValorActual decimal(24,6);
 SELECT @SaldoId=Id,@Actual=Cantidad,@ValorActual=Valor FROM dbo.IvSaldo WITH(UPDLOCK,HOLDLOCK) WHERE BodegaId=@BodegaId AND ArticuloId=@ArticuloId AND Lote=@Lote AND Vence=@Vence;
 IF @SaldoId IS NULL
 BEGIN
  INSERT dbo.IvSaldo(BodegaId,ArticuloId,Lote,Vence) VALUES(@BodegaId,@ArticuloId,@Lote,@Vence);SET @SaldoId=SCOPE_IDENTITY();SET @Actual=0;SET @ValorActual=0;
 END;
 IF @Cantidad=0 OR @Cantidad IS NULL OR @Valor IS NULL OR (@Cantidad>0 AND @Valor<0) OR (@Cantidad<0 AND @Valor>0) OR @Actual+@Cantidad<0 OR @ValorActual+@Valor<0 THROW 51205,N'Existencia o valor insuficiente para el movimiento. Revisa el kardex.',1;
 IF @Actual+@Cantidad=0 AND ABS(@ValorActual+@Valor)>0.000001 THROW 51205,N'La salida completa debe conservar la valoración del saldo.',1;
 UPDATE dbo.IvSaldo SET Cantidad=@Actual+@Cantidad,Valor=CASE WHEN @Actual+@Cantidad=0 THEN 0 ELSE @ValorActual+@Valor END WHERE Id=@SaldoId;
 INSERT dbo.IvMovimiento(DocumentoId,DetalleId,SaldoId,Cantidad,Valor,SaldoCantidad,SaldoValor,UsuarioId,OriginalId) SELECT @DocumentoId,@DetalleId,@SaldoId,@Cantidad,@Valor,Cantidad,Valor,@UsuarioId,@OriginalId FROM dbo.IvSaldo WHERE Id=@SaldoId;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ActualizarOrden @OrdenId int
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51203,N'La actualización requiere una transacción.',1;
 IF @OrdenId IS NULL RETURN;
 DECLARE @Pendiente int,@Recibido decimal(18,4);
 SELECT @Pendiente=SUM(CASE WHEN o.Cantidad>ISNULL(x.Cantidad,0) THEN 1 ELSE 0 END),@Recibido=SUM(ISNULL(x.Cantidad,0)) FROM dbo.IvOrdenDetalle o OUTER APPLY(SELECT SUM(d.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle d JOIN dbo.IvDocumento c ON c.Id=d.DocumentoId AND c.Estado=N'Aplicado' WHERE d.OrdenDetalleId=o.Id)x WHERE o.OrdenId=@OrdenId;
 UPDATE dbo.IvOrden SET Estado=CASE WHEN @Pendiente=0 THEN N'Completa' WHEN @Recibido>0 THEN N'Parcial' ELSE N'Aprobada' END WHERE Id=@OrdenId;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ProcesarDocumento @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(500)=NULL,@Interno bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Confirmar' THEN N'Aprobar' ELSE N'Anular' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.movimientos',@Permiso;
 IF @Accion NOT IN(N'Confirmar',N'Anular',N'Revertir') THROW 51203,N'Operación inválida.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Tipo nvarchar(30),@Estado nvarchar(20),@Bodega int,@Destino int,@Orden int,@Fecha date,@Ref int;
 SELECT @Tipo=Tipo,@Estado=Estado,@Bodega=BodegaId,@Destino=DestinoId,@Orden=OrdenId,@Fecha=Fecha,@Ref=ReferenciaId FROM dbo.IvDocumento WHERE Id=@Id AND Version=@Version;
 IF @Tipo IS NULL THROW 51204,N'El documento cambió o no existe. Recarga la página.',1;
 IF @Accion IN(N'Confirmar',N'Revertir') EXEC dbo.usp_Iv_ExigirPeriodo @Fecha;
 IF @Interno=0 AND EXISTS(SELECT 1 FROM dbo.IvNotaProveedor WHERE MovimientoId=@Id AND Estado=N'Aplicada') THROW 51203,N'Este documento pertenece a una nota a proveedor. Reviértelo desde la nota.',1;
 IF @Accion=N'Anular'
 BEGIN
  IF @Estado<>N'Borrador' THROW 51203,N'Solo puedes anular un borrador. Un documento aplicado requiere reversión.',1;
  IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51203,N'Indica el motivo de anulación.',1;
  UPDATE dbo.IvDocumento SET Estado=N'Anulado' WHERE Id=@Id;
 END;
 IF @Accion=N'Confirmar'
 BEGIN
  IF @Estado<>N'Borrador' OR @Tipo IN(N'Reversion',N'Conteo') THROW 51203,N'El documento ya fue procesado o requiere su flujo específico.',1;
  IF @Fecha>CONVERT(date,GETDATE()) OR NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Bodega AND Activo=1) OR (@Destino IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@Destino AND Activo=1)) THROW 51203,N'Revisa la fecha y el estado de las bodegas.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.IvDocumentoDetalle WHERE DocumentoId=@Id) OR EXISTS(SELECT 1 FROM dbo.IvDocumentoDetalle d JOIN dbo.IvArticulo a ON a.Id=d.ArticuloId WHERE d.DocumentoId=@Id AND a.Activo=0) THROW 51203,N'El documento requiere artículos activos.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvDocumento d JOIN dbo.IvProveedor p ON p.Id=d.ProveedorId WHERE d.Id=@Id AND p.Activo=0) THROW 51203,N'El proveedor está inactivo.',1;
  IF @Orden IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Id=@Orden AND Estado IN(N'Aprobada',N'Parcial')) THROW 51203,N'La orden ya fue completada o anulada.',1;
  IF @Orden IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.IvOrdenDetalle o OUTER APPLY(SELECT SUM(d.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle d JOIN dbo.IvDocumento c ON c.Id=d.DocumentoId WHERE d.OrdenDetalleId=o.Id AND (c.Estado=N'Aplicado' OR c.Id=@Id))x WHERE o.OrdenId=@Orden AND ISNULL(x.Cantidad,0)>o.Cantidad) THROW 51205,N'La cantidad supera el pendiente de la orden.',1;
  IF @Tipo IN(N'DevolucionProveedor',N'DevolucionConsumo',N'DevPrestamoEntregado',N'DevPrestamoRecibido')
  BEGIN
   IF NOT EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE Id=@Ref AND Estado=N'Aplicado') THROW 51203,N'El documento original ya no está aplicado.',1;
   IF EXISTS(SELECT 1 FROM dbo.IvDocumentoDetalle orig JOIN dbo.IvDocumentoDetalle l ON l.ReferenciaDetalleId=orig.Id AND l.DocumentoId=@Id OUTER APPLY(SELECT SUM(x.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle x JOIN dbo.IvDocumento c ON c.Id=x.DocumentoId WHERE x.ReferenciaDetalleId=orig.Id AND (c.Estado=N'Aplicado' OR c.Id=@Id))r WHERE ISNULL(r.Cantidad,0)>orig.Cantidad) THROW 51205,N'La devolución supera la cantidad original pendiente de devolver.',1;
   -- Lo que ya se acreditó con una nota tampoco puede devolverse otra vez.
   IF @Interno=0 AND @Tipo=N'DevolucionProveedor' AND EXISTS(SELECT 1 FROM dbo.IvDocumentoDetalle l JOIN dbo.vw_Iv_CompraLinea c ON c.Origen=N'SIGAV' AND c.LineaId=l.ReferenciaDetalleId WHERE l.DocumentoId=@Id AND l.Cantidad>c.Cantidad-c.CantidadUsada) THROW 51205,N'Parte de esa cantidad ya se acreditó con una nota a proveedor.',1;
  END;
  DECLARE @Detalle int,@Articulo int,@Lote nvarchar(60),@Vence date,@Cantidad decimal(18,4),@Costo decimal(18,6),@RefDetalle int,@Valor decimal(24,6),@Saldo decimal(18,4),@SaldoValor decimal(24,6),@Signo int,@LoteDestino nvarchar(60),@VenceDestino date;
  SET @Signo=CASE WHEN @Tipo IN(N'Salida',N'Traslado',N'AjusteSalida',N'DevolucionProveedor',N'PrestamoEntregado',N'DevPrestamoRecibido',N'RectificacionLote') THEN -1 ELSE 1 END;
  DECLARE lineas CURSOR LOCAL FAST_FORWARD FOR SELECT Id,ArticuloId,Lote,Vence,Cantidad,Costo,ReferenciaDetalleId,LoteDestino,VenceDestino FROM dbo.IvDocumentoDetalle WHERE DocumentoId=@Id ORDER BY Id;
  OPEN lineas;FETCH NEXT FROM lineas INTO @Detalle,@Articulo,@Lote,@Vence,@Cantidad,@Costo,@RefDetalle,@LoteDestino,@VenceDestino;
  WHILE @@FETCH_STATUS=0
  BEGIN
   IF @Vence<>CONVERT(date,'19000101') AND @Vence<CONVERT(date,GETDATE()) AND @Tipo NOT IN(N'DevolucionProveedor',N'AjusteSalida') THROW 51205,N'No se pueden ingresar, trasladar o consumir productos vencidos. Utiliza devolución a proveedor o ajuste de salida.',1;
   IF @VenceDestino<>CONVERT(date,'19000101') AND @VenceDestino<CONVERT(date,GETDATE()) THROW 51205,N'El lote corregido estaría vencido. Utiliza un ajuste de salida con soporte.',1;
   IF EXISTS(SELECT 1 FROM dbo.IvSaldo s JOIN dbo.IvMovimiento m ON m.SaldoId=s.Id JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId WHERE s.ArticuloId=@Articulo AND (s.Lote=@Lote AND s.Vence=@Vence OR s.Lote=@LoteDestino AND s.Vence=@VenceDestino) AND s.BodegaId IN(@Bodega,ISNULL(@Destino,@Bodega)) AND d.Fecha>@Fecha) THROW 51205,N'La fecha es anterior a movimientos ya registrados para este saldo.',1;
   IF @Tipo=N'SaldoInicial' AND EXISTS(SELECT 1 FROM dbo.IvSaldo s JOIN dbo.IvMovimiento m ON m.SaldoId=s.Id WHERE s.BodegaId=@Bodega AND s.ArticuloId=@Articulo AND s.Lote=@Lote AND s.Vence=@Vence) THROW 51205,N'El saldo ya tiene movimientos. Usa una entrada o un ajuste.',1;
   SET @Saldo=0;SET @SaldoValor=0;
   SELECT @Saldo=Cantidad,@SaldoValor=Valor FROM dbo.IvSaldo WHERE BodegaId=@Bodega AND ArticuloId=@Articulo AND Lote=@Lote AND Vence=@Vence;
   IF @Signo=-1 AND @Saldo<@Cantidad THROW 51205,N'Existencias insuficientes para la salida. Revisa artículo, lote y bodega.',1;
   IF @RefDetalle IS NOT NULL
    SELECT @Costo=Costo FROM dbo.IvDocumentoDetalle WHERE Id=@RefDetalle;
   IF @Signo=-1 SET @Costo=CONVERT(decimal(18,6),@SaldoValor/NULLIF(@Saldo,0));
   SET @Valor=CONVERT(decimal(24,6),@Cantidad*@Costo);
   IF @Signo=-1 SET @Valor=CONVERT(decimal(24,6),@Cantidad*@SaldoValor/NULLIF(@Saldo,0));
   IF @Signo=-1 AND @Cantidad=@Saldo SET @Valor=@SaldoValor;
   UPDATE dbo.IvDocumentoDetalle SET Costo=CONVERT(decimal(18,6),@Valor/@Cantidad),Valor=@Valor WHERE Id=@Detalle;
   DECLARE @Delta decimal(18,4)=@Signo*@Cantidad,@DeltaValor decimal(24,6)=@Signo*@Valor;
   EXEC dbo.usp_Iv_Asentar @UsuarioId,@Id,@Detalle,@Bodega,@Articulo,@Lote,@Vence,@Delta,@DeltaValor;
   IF @Tipo=N'Traslado' EXEC dbo.usp_Iv_Asentar @UsuarioId,@Id,@Detalle,@Destino,@Articulo,@Lote,@Vence,@Cantidad,@Valor;
   IF @Tipo=N'RectificacionLote' EXEC dbo.usp_Iv_Asentar @UsuarioId,@Id,@Detalle,@Bodega,@Articulo,@LoteDestino,@VenceDestino,@Cantidad,@Valor;
   FETCH NEXT FROM lineas INTO @Detalle,@Articulo,@Lote,@Vence,@Cantidad,@Costo,@RefDetalle,@LoteDestino,@VenceDestino;
  END;
  CLOSE lineas;DEALLOCATE lineas;
  UPDATE dbo.IvDocumento SET Estado=N'Aplicado',Confirmado=SYSDATETIMEOFFSET() WHERE Id=@Id;
  EXEC dbo.usp_Iv_ActualizarOrden @Orden;
 END;
 IF @Accion=N'Revertir'
 BEGIN
  IF @Estado<>N'Aplicado' OR @Tipo IN(N'Reversion',N'Conteo') THROW 51203,N'El documento no admite reversión. Los conteos se corrigen con un nuevo conteo.',1;
  IF NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51203,N'Indica el motivo de reversión.',1;
  -- Revertir en orden inverso impide romper consumos, costos y referencias posteriores.
  IF EXISTS(SELECT 1 FROM dbo.IvNotaProveedor WHERE DocumentoId=@Id AND Estado IN(N'Aplicada',N'Borrador')) THROW 51205,N'La compra tiene notas a proveedor. Revierte o anula esas notas primero.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE ReferenciaId=@Id AND Estado IN(N'Aplicado',N'Borrador')) THROW 51205,N'Hay devoluciones asociadas. Revierte o anula esos documentos primero.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvMovimiento m JOIN dbo.IvMovimiento posterior ON posterior.SaldoId=m.SaldoId AND posterior.Id>m.Id JOIN dbo.IvDocumento d ON d.Id=posterior.DocumentoId WHERE m.DocumentoId=@Id AND posterior.DocumentoId<>@Id AND d.Estado=N'Aplicado' AND d.Tipo<>N'Reversion') THROW 51205,N'Existen movimientos posteriores. Reviértelos primero para conservar la trazabilidad del saldo.',1;
  DECLARE @Reversion int;
  INSERT dbo.IvDocumento(Tipo,BodegaId,DestinoId,ProveedorId,ReferenciaId,Fecha,Referencia,Observacion,Estado,UsuarioId,Solicitud,Confirmado) SELECT N'Reversion',BodegaId,DestinoId,ProveedorId,Id,CONVERT(date,GETDATE()),CONCAT(N'RV-',Id),@Motivo,N'Aplicado',@UsuarioId,NEWID(),SYSDATETIMEOFFSET() FROM dbo.IvDocumento WHERE Id=@Id;SET @Reversion=SCOPE_IDENTITY();
  DECLARE @Mov bigint,@OrigDetalle int,@B int,@A int,@L nvarchar(60),@V date,@Q decimal(18,4),@M decimal(24,6),@NuevoDetalle int;
  DECLARE movimientos CURSOR LOCAL FAST_FORWARD FOR SELECT m.Id,m.DetalleId,s.BodegaId,s.ArticuloId,s.Lote,s.Vence,-m.Cantidad,-m.Valor FROM dbo.IvMovimiento m JOIN dbo.IvSaldo s ON s.Id=m.SaldoId WHERE m.DocumentoId=@Id ORDER BY m.Id DESC;
  OPEN movimientos;FETCH NEXT FROM movimientos INTO @Mov,@OrigDetalle,@B,@A,@L,@V,@Q,@M;
  WHILE @@FETCH_STATUS=0
  BEGIN
   INSERT dbo.IvDocumentoDetalle(DocumentoId,ArticuloId,Lote,Vence,Cantidad,Costo,ReferenciaDetalleId,Valor) VALUES(@Reversion,@A,@L,@V,ABS(@Q),ABS(@M/@Q),@OrigDetalle,ABS(@M));SET @NuevoDetalle=SCOPE_IDENTITY();
   EXEC dbo.usp_Iv_Asentar @UsuarioId,@Reversion,@NuevoDetalle,@B,@A,@L,@V,@Q,@M,@Mov;
   FETCH NEXT FROM movimientos INTO @Mov,@OrigDetalle,@B,@A,@L,@V,@Q,@M;
  END;
  CLOSE movimientos;DEALLOCATE movimientos;
  UPDATE dbo.IvDocumento SET Estado=N'Revertido' WHERE Id=@Id;
  EXEC dbo.usp_Iv_ActualizarOrden @Orden;
 END;
 IF @Tipo IN(N'Entrada',N'DevolucionProveedor') EXEC dbo.usp_Iv_ValidarPresupuesto @Bodega;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Documento',@Id,@Accion,COALESCE(NULLIF(@Motivo,N''),(SELECT d.* FROM dbo.IvDocumento d WHERE d.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)));
 COMMIT;IF @Interno=0 SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Acceso @UsuarioId int,@Modulo nvarchar(80),@Accion nvarchar(20)=N'Consultar'
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Usuarios u JOIN SigavSeguridad.dbo.Roles r ON r.idRol=u.idRol JOIN SigavSeguridad.dbo.NavPermisos p ON p.RolId=r.idRol JOIN SigavSeguridad.dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND u.usuario COLLATE Latin1_General_100_BIN2=N'admin' AND r.nombre COLLATE Latin1_General_100_BIN2=N'Administrador' AND m.Codigo=@Modulo AND m.Activo=1 AND m.Implementado=1 AND p.Consultar=1 AND CASE @Accion WHEN N'Consultar' THEN p.Consultar WHEN N'Crear' THEN p.Crear WHEN N'Editar' THEN p.Editar WHEN N'Aprobar' THEN p.Aprobar WHEN N'Anular' THEN p.Anular WHEN N'Exportar' THEN p.Exportar ELSE 0 END=1)
 THROW 51201,N'No tienes permiso para esta operación de Inventario.',1;
 IF EXISTS(SELECT 1 FROM SigavSeguridad.dbo.NavModulos WHERE Codigo=N'inv' AND (Activo=0 OR Implementado=0)) THROW 51201,N'Inventario está deshabilitado.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Bloqueo
AS
BEGIN
 DECLARE @Resultado int;
 EXEC @Resultado=sys.sp_getapplock @Resource=N'SIGAV.Inventario.Operacion',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
 IF @Resultado<0 THROW 51202,N'Hay otra operación de inventario en curso. Inténtalo nuevamente.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Maestro @UsuarioId int,@Tipo nvarchar(20),@Datos nvarchar(max),@Id int=0,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.catalogos',@Accion;
 IF @Tipo NOT IN(N'Articulo',N'Bodega',N'Proveedor',N'Unidad',N'Categoria',N'Fabricante',N'Clasificacion',N'TipoArticulo',N'Embalaje',N'PrincipioActivo',N'MotivoNota') OR ISJSON(@Datos)<>1 THROW 51203,N'Tipo o datos inválidos.',1;
 DECLARE @Codigo nvarchar(80)=UPPER(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Codigo')))),@Nombre nvarchar(180)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Nombre'))),@Activo bit=TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.Activo')),@Descripcion nvarchar(500)=JSON_VALUE(@Datos,'$.Descripcion');
 IF NULLIF(@Nombre,N'') IS NULL OR @Activo IS NULL THROW 51203,N'Completa el nombre y el estado.',1;
 IF @Tipo<>N'Proveedor' AND NULLIF(@Codigo,N'') IS NULL THROW 51203,N'Completa el código.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Tabla nvarchar(80)=CASE @Tipo WHEN N'Articulo' THEN N'IvArticulo' WHEN N'Bodega' THEN N'IvBodega' WHEN N'Proveedor' THEN N'IvProveedor' ELSE N'IvCatalogo' END,@Actual binary(8),@Antes nvarchar(max),@Despues nvarchar(max),@Sql nvarchar(max);
 IF @Id>0
 BEGIN
  SET @Sql=N'SELECT @V=Version,@J=(SELECT t.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.'+QUOTENAME(@Tabla)+N' t WHERE Id=@I;';
  EXEC sys.sp_executesql @Sql,N'@I int,@V binary(8) OUTPUT,@J nvarchar(max) OUTPUT',@Id,@Actual OUTPUT,@Antes OUTPUT;
  IF @Actual IS NULL OR @Version IS NULL OR @Actual<>@Version THROW 51204,N'El registro cambió. Recarga la página antes de guardar.',1;
 END;
 IF @Tipo IN(N'Unidad',N'Categoria',N'Fabricante',N'Clasificacion',N'TipoArticulo',N'Embalaje',N'PrincipioActivo',N'MotivoNota')
 BEGIN
  IF LEN(@Codigo)>80 OR LEN(@Nombre)>120 OR EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Tipo=@Tipo AND Codigo=@Codigo AND Id<>@Id) THROW 51203,N'Código repetido o longitud inválida.',1;
  IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Id=@Id AND Tipo=@Tipo) THROW 51203,N'El catálogo no corresponde al tipo seleccionado.',1;
  IF @Id=0 BEGIN INSERT dbo.IvCatalogo(Tipo,Codigo,Nombre,Activo) VALUES(@Tipo,@Codigo,@Nombre,@Activo);SET @Id=SCOPE_IDENTITY();END
  ELSE UPDATE dbo.IvCatalogo SET Codigo=@Codigo,Nombre=@Nombre,Activo=@Activo WHERE Id=@Id;
 END;
 IF @Tipo=N'Articulo'
 BEGIN
  DECLARE @Unidad int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.UnidadId')),@Categoria int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CategoriaId')),@Lote bit=TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.Lote')),@Vence bit=TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.Vencimiento')),@Min decimal(18,4)=TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Minimo')),@Max decimal(18,4)=TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Maximo'));
  IF NOT EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Id=@Unidad AND Tipo=N'Unidad' AND Activo=1) OR NOT EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Id=@Categoria AND Tipo=N'Categoria' AND Activo=1) OR @Lote IS NULL OR @Vence IS NULL OR (@Vence=1 AND @Lote=0) OR @Min IS NULL OR @Max IS NULL OR @Min<0 OR (@Max<>0 AND @Max<@Min) THROW 51203,N'Revisa unidad, categoría, lotes y niveles de existencia.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvArticulo WHERE Codigo=@Codigo AND Id<>@Id) THROW 51203,N'Ya existe un artículo con ese código.',1;
  IF @Id>0 AND EXISTS(SELECT 1 FROM dbo.IvDocumentoDetalle WHERE ArticuloId=@Id) AND EXISTS(SELECT 1 FROM dbo.IvArticulo WHERE Id=@Id AND (UnidadId<>@Unidad OR Lote<>@Lote OR Vencimiento<>@Vence)) THROW 51203,N'Un artículo con documentos conserva su unidad y manejo de lotes y vencimientos.',1;
  IF @Id=0 BEGIN INSERT dbo.IvArticulo(Codigo,Nombre,UnidadId,CategoriaId,Lote,Vencimiento,Minimo,Maximo,Activo) VALUES(@Codigo,@Nombre,@Unidad,@Categoria,@Lote,@Vence,@Min,@Max,@Activo);SET @Id=SCOPE_IDENTITY();END;
  UPDATE dbo.IvArticulo SET Codigo=@Codigo,Nombre=@Nombre,UnidadId=@Unidad,CategoriaId=@Categoria,Lote=@Lote,Vencimiento=@Vence,Minimo=@Min,Maximo=@Max,Activo=@Activo,CodigoBarras=NULLIF(JSON_VALUE(@Datos,'$.CodigoBarras'),N''),Cum=NULLIF(JSON_VALUE(@Datos,'$.Cum'),N''),Invima=NULLIF(JSON_VALUE(@Datos,'$.Invima'),N''),Descripcion=@Descripcion WHERE Id=@Id;
  UPDATE dbo.IvArticulo SET
   Fabricante=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Fabricante') THEN NULLIF(JSON_VALUE(@Datos,'$.Fabricante'),N'') ELSE Fabricante END,
   Presentacion=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Presentacion') THEN NULLIF(JSON_VALUE(@Datos,'$.Presentacion'),N'') ELSE Presentacion END,
   Concentracion=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Concentracion') THEN NULLIF(JSON_VALUE(@Datos,'$.Concentracion'),N'') ELSE Concentracion END,
   PrincipioActivo=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'PrincipioActivo') THEN NULLIF(JSON_VALUE(@Datos,'$.PrincipioActivo'),N'') ELSE PrincipioActivo END,
   CodigoAtc=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'CodigoAtc') THEN NULLIF(JSON_VALUE(@Datos,'$.CodigoAtc'),N'') ELSE CodigoAtc END,
   Refrigerado=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Refrigerado') THEN ISNULL(TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.Refrigerado')),0) ELSE Refrigerado END,
   VigenciaRegistro=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'VigenciaRegistro') THEN TRY_CONVERT(date,JSON_VALUE(@Datos,'$.VigenciaRegistro')) ELSE VigenciaRegistro END
  WHERE Id=@Id;
  UPDATE dbo.IvArticulo SET
   CodigoReferencia=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'CodigoReferencia') THEN NULLIF(JSON_VALUE(@Datos,'$.CodigoReferencia'),N'') ELSE CodigoReferencia END,
   TipoArticulo=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'TipoArticulo') THEN NULLIF(JSON_VALUE(@Datos,'$.TipoArticulo'),N'') ELSE TipoArticulo END,
   Clasificacion=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Clasificacion') THEN NULLIF(JSON_VALUE(@Datos,'$.Clasificacion'),N'') ELSE Clasificacion END,
   FormaFarmaceutica=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'FormaFarmaceutica') THEN NULLIF(JSON_VALUE(@Datos,'$.FormaFarmaceutica'),N'') ELSE FormaFarmaceutica END,
   Regulado=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Regulado') THEN TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.Regulado')) ELSE Regulado END,
   Antibiotico=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'Antibiotico') THEN TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.Antibiotico')) ELSE Antibiotico END,
   RegistroVerificado=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'RegistroVerificado') THEN TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.RegistroVerificado')) ELSE RegistroVerificado END,
   FechaRegistroSanitario=CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'FechaRegistroSanitario') THEN TRY_CONVERT(date,JSON_VALUE(@Datos,'$.FechaRegistroSanitario')) ELSE FechaRegistroSanitario END WHERE Id=@Id;
 END;
 IF @Tipo=N'Bodega'
 BEGIN
  DECLARE @Sede int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.SedeId')),@Dependencia int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.DependenciaId'));
  IF LEN(@Codigo)>30 OR LEN(@Nombre)>120 OR EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Codigo=@Codigo AND Id<>@Id) THROW 51203,N'Código repetido o longitud inválida.',1;
  IF (@Sede IS NOT NULL AND NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Sedes WHERE Id=@Sede)) OR (@Dependencia IS NOT NULL AND NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Dependencias WHERE Id=@Dependencia AND (@Sede IS NULL OR SedeId=@Sede))) THROW 51203,N'La sede y dependencia deben corresponder a la organización institucional.',1;
  IF @Id=0 BEGIN INSERT dbo.IvBodega(Codigo,Nombre) VALUES(@Codigo,@Nombre);SET @Id=SCOPE_IDENTITY();END;
  UPDATE dbo.IvBodega SET Codigo=@Codigo,Nombre=@Nombre,SedeId=@Sede,DependenciaId=@Dependencia,Descripcion=@Descripcion,Activo=@Activo WHERE Id=@Id;
 END;
 IF @Tipo=N'Proveedor'
 BEGIN
  DECLARE @Identificacion nvarchar(30)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Identificacion')));
  IF NULLIF(@Identificacion,N'') IS NULL OR EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Identificacion=@Identificacion AND Id<>@Id) THROW 51203,N'La identificación del proveedor es obligatoria y única.',1;
  IF @Id=0 BEGIN INSERT dbo.IvProveedor(Identificacion,Nombre) VALUES(@Identificacion,@Nombre);SET @Id=SCOPE_IDENTITY();END;
  UPDATE dbo.IvProveedor SET Identificacion=@Identificacion,Nombre=@Nombre,Correo=JSON_VALUE(@Datos,'$.Correo'),Telefono=JSON_VALUE(@Datos,'$.Telefono'),Direccion=JSON_VALUE(@Datos,'$.Direccion'),Activo=@Activo WHERE Id=@Id;
  IF EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'TipoIdentificacion') UPDATE dbo.IvProveedor SET TipoIdentificacion=JSON_VALUE(@Datos,'$.TipoIdentificacion') WHERE Id=@Id;
 END;
 SET @Sql=N'SELECT @J=(SELECT * FROM dbo.'+QUOTENAME(@Tabla)+N' WHERE Id=@I FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);';
 EXEC sys.sp_executesql @Sql,N'@I int,@J nvarchar(max) OUTPUT',@Id,@Despues OUTPUT;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,@Tipo,@Id,@Accion,(SELECT JSON_QUERY(@Antes) Antes,JSON_QUERY(@Despues) Despues FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
