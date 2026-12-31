CREATE OR ALTER PROCEDURE dbo.usp_Iv_Consultar
 @UsuarioId int,@Vista nvarchar(30),@Tipo nvarchar(20)=NULL,@Id int=NULL,@Q nvarchar(150)=NULL,@BodegaId int=NULL,@ArticuloId int=NULL,@Estado nvarchar(20)=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1,@Exportar bit=0
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Modulo nvarchar(80)=CASE @Vista WHEN N'Panel' THEN N'inv.panel' WHEN N'Precios' THEN N'inv.catalogos' WHEN N'Maestros' THEN N'inv.catalogos' WHEN N'Maestro' THEN N'inv.catalogos' WHEN N'Ordenes' THEN CASE WHEN @Tipo=N'Compra' THEN N'inv.compras' ELSE N'inv.solicitudes' END WHEN N'Orden' THEN CASE WHEN @Tipo=N'Compra' THEN N'inv.compras' ELSE N'inv.solicitudes' END WHEN N'Documentos' THEN N'inv.movimientos' WHEN N'Documento' THEN N'inv.movimientos' WHEN N'Prestamos' THEN N'inv.movimientos' WHEN N'Conteos' THEN N'inv.conteos' WHEN N'Conteo' THEN N'inv.conteos' WHEN N'Auditoria' THEN N'inv.auditoria' ELSE N'inv.existencias' END;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,@Accion;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Estado=NULLIF(@Estado,N'');
 SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 DECLARE @Tam int=CASE WHEN @Exportar=1 THEN 50000 ELSE 20 END,@Salto int=CASE WHEN @Exportar=1 THEN 0 ELSE (@Pagina-1)*20 END;
 IF @Vista=N'Opciones'
 BEGIN
  SELECT a.Id,a.Codigo,a.Nombre,a.UnidadId,a.CategoriaId,a.Lote,a.Vencimiento,u.Nombre Unidad,a.Activo FROM dbo.IvArticulo a JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId ORDER BY a.Nombre;
  SELECT Id,Codigo,Nombre,Activo FROM dbo.IvBodega ORDER BY Nombre;
  SELECT Id,Identificacion,Nombre,Activo FROM dbo.IvProveedor ORDER BY Nombre;
  SELECT Id,Tipo,Codigo,Nombre,Activo FROM dbo.IvCatalogo ORDER BY Nombre;
  SELECT Id,Nombre FROM SigavSeguridad.dbo.Sedes WHERE Activa=1 ORDER BY Nombre;
  SELECT Id,Nombre,SedeId FROM SigavSeguridad.dbo.Dependencias WHERE Activa=1 ORDER BY Nombre;
  RETURN;
 END;
 IF @Vista=N'BuscarArticulos'
 BEGIN
  SELECT TOP(25) a.Id,a.Codigo,a.Nombre,u.Nombre Unidad,a.Lote,a.Vencimiento,a.CodigoBarras,a.Cum,a.Invima,a.CodigoReferencia,a.Fabricante,a.Presentacion FROM dbo.IvArticulo a JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId WHERE a.Activo=1 AND (@Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoBarras=@Q OR a.Cum=@Q OR a.CodigoReferencia=@Q) ORDER BY a.Nombre;
  RETURN;
 END;
 IF @Vista=N'Lotes'
 BEGIN
  SELECT Id,Lote,CASE WHEN Vence=CONVERT(date,'19000101') THEN NULL ELSE Vence END Vence,Cantidad,CONVERT(decimal(18,6),Valor/NULLIF(Cantidad,0)) Costo FROM dbo.IvSaldo WHERE ArticuloId=@ArticuloId AND BodegaId=@BodegaId AND Cantidad>0 AND (@Estado=N'todos' OR Vence=CONVERT(date,'19000101') OR Vence>=CONVERT(date,GETDATE())) ORDER BY CASE WHEN Vence=CONVERT(date,'19000101') THEN 1 ELSE 0 END,Vence,Lote;
  RETURN;
 END;
 IF @Vista=N'Precios'
 BEGIN
  SELECT p.Id,a.Codigo,a.CodigoReferencia,a.Nombre Articulo,COALESCE(f.Nombre,a.Fabricante) Fabricante,v.Nombre Proveedor,v.Identificacion,p.Precio,p.Moneda,p.Capturado FROM dbo.IvReferenciaPrecio p JOIN dbo.IvArticulo a ON a.Id=p.ArticuloId JOIN dbo.IvProveedor v ON v.Id=p.ProveedorId LEFT JOIN dbo.IvCatalogo f ON f.Id=p.FabricanteId WHERE @Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoReferencia LIKE N'%'+@Q+N'%' OR v.Nombre LIKE N'%'+@Q+N'%' OR v.Identificacion LIKE N'%'+@Q+N'%' ORDER BY a.Nombre,v.Nombre,p.Id OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvReferenciaPrecio p JOIN dbo.IvArticulo a ON a.Id=p.ArticuloId JOIN dbo.IvProveedor v ON v.Id=p.ProveedorId WHERE @Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoReferencia LIKE N'%'+@Q+N'%' OR v.Nombre LIKE N'%'+@Q+N'%' OR v.Identificacion LIKE N'%'+@Q+N'%';RETURN;
 END;
 IF @Vista=N'Panel'
 BEGIN
  SELECT (SELECT COUNT(*) FROM dbo.IvArticulo WHERE Activo=1) Articulos,(SELECT COUNT(*) FROM dbo.IvBodega WHERE Activo=1) Bodegas,
  (SELECT ISNULL(SUM(Valor),0) FROM dbo.IvSaldo) Valor,
  (SELECT COUNT(*) FROM dbo.IvDocumento WHERE Estado=N'Borrador') Borradores,
  (SELECT COUNT(*) FROM dbo.IvOrden WHERE Tipo=N'Compra' AND Estado IN(N'Aprobada',N'Parcial')) ComprasPendientes,
  (SELECT COUNT(*) FROM dbo.IvOrden WHERE Tipo=N'Solicitud' AND Estado IN(N'Aprobada',N'Parcial')) SolicitudesPendientes,
  (SELECT COUNT(*) FROM dbo.IvSaldo WHERE Cantidad>0 AND Vence<>CONVERT(date,'19000101') AND Vence<=DATEADD(day,90,CONVERT(date,GETDATE()))) AlertasVencimiento;
  SELECT TOP(8) a.Id,a.Codigo,a.Nombre,u.Nombre Unidad,a.Minimo,ISNULL(s.Cantidad,0) Cantidad FROM dbo.IvArticulo a JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId OUTER APPLY(SELECT SUM(Cantidad) Cantidad FROM dbo.IvSaldo WHERE ArticuloId=a.Id)s WHERE a.Activo=1 AND a.Minimo>ISNULL(s.Cantidad,0) ORDER BY ISNULL(s.Cantidad,0),a.Nombre;
  SELECT TOP(8) a.Nombre Articulo,b.Nombre Bodega,s.Lote,s.Vence,s.Cantidad FROM dbo.IvSaldo s JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId JOIN dbo.IvBodega b ON b.Id=s.BodegaId WHERE s.Cantidad>0 AND s.Vence<>CONVERT(date,'19000101') AND s.Vence<=DATEADD(day,90,CONVERT(date,GETDATE())) ORDER BY s.Vence;
  SELECT TOP(8) d.Id,d.Tipo,d.Fecha,d.Estado,b.Nombre Bodega,d.Referencia FROM dbo.IvDocumento d JOIN dbo.IvBodega b ON b.Id=d.BodegaId ORDER BY d.Id DESC;
  RETURN;
 END;
 IF @Vista IN(N'Maestros',N'Maestro')
 BEGIN
  IF @Tipo NOT IN(N'Articulo',N'Bodega',N'Proveedor',N'Unidad',N'Categoria',N'Fabricante',N'Clasificacion',N'TipoArticulo',N'Embalaje',N'PrincipioActivo',N'MotivoNota') THROW 51203,N'Catálogo inválido.',1;
  IF @Tipo=N'Articulo'
   SELECT a.*,u.Nombre Unidad,c.Nombre Categoria,ISNULL(s.Cantidad,0) Existencia,ISNULL(s.Valor,0) Valor FROM dbo.IvArticulo a JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvCatalogo c ON c.Id=a.CategoriaId OUTER APPLY(SELECT SUM(Cantidad) Cantidad,SUM(Valor) Valor FROM dbo.IvSaldo WHERE ArticuloId=a.Id)s WHERE (@Vista=N'Maestros' OR a.Id=@Id) AND (@Q IS NULL OR a.Codigo LIKE N'%'+@Q+N'%' OR a.Nombre LIKE N'%'+@Q+N'%' OR a.CodigoBarras LIKE N'%'+@Q+N'%' OR a.Cum LIKE N'%'+@Q+N'%' OR a.CodigoReferencia LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR a.Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END) ORDER BY a.Nombre OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  IF @Tipo=N'Bodega'
   SELECT b.*,s.Nombre Sede,d.Nombre Dependencia FROM dbo.IvBodega b LEFT JOIN SigavSeguridad.dbo.Sedes s ON s.Id=b.SedeId LEFT JOIN SigavSeguridad.dbo.Dependencias d ON d.Id=b.DependenciaId WHERE (@Vista=N'Maestros' OR b.Id=@Id) AND (@Q IS NULL OR b.Codigo LIKE N'%'+@Q+N'%' OR b.Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR b.Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END) ORDER BY b.Nombre OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  IF @Tipo=N'Proveedor'
   SELECT p.* FROM dbo.IvProveedor p WHERE (@Vista=N'Maestros' OR p.Id=@Id) AND (@Q IS NULL OR p.Identificacion LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR p.Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END) ORDER BY p.Nombre OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  IF @Tipo IN(N'Unidad',N'Categoria',N'Fabricante',N'Clasificacion',N'TipoArticulo',N'Embalaje',N'PrincipioActivo',N'MotivoNota')
   SELECT c.* FROM dbo.IvCatalogo c WHERE c.Tipo=@Tipo AND (@Vista=N'Maestros' OR c.Id=@Id) AND (@Q IS NULL OR c.Codigo LIKE N'%'+@Q+N'%' OR c.Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR c.Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END) ORDER BY c.Nombre OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT CASE @Tipo
   WHEN N'Articulo' THEN (SELECT COUNT(*) FROM dbo.IvArticulo a WHERE (@Q IS NULL OR Codigo LIKE N'%'+@Q+N'%' OR Nombre LIKE N'%'+@Q+N'%' OR CodigoBarras LIKE N'%'+@Q+N'%' OR Cum LIKE N'%'+@Q+N'%' OR CodigoReferencia LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END))
   WHEN N'Bodega' THEN (SELECT COUNT(*) FROM dbo.IvBodega WHERE (@Q IS NULL OR Codigo LIKE N'%'+@Q+N'%' OR Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END))
   WHEN N'Proveedor' THEN (SELECT COUNT(*) FROM dbo.IvProveedor WHERE (@Q IS NULL OR Identificacion LIKE N'%'+@Q+N'%' OR Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END))
   ELSE (SELECT COUNT(*) FROM dbo.IvCatalogo WHERE Tipo=@Tipo AND (@Q IS NULL OR Codigo LIKE N'%'+@Q+N'%' OR Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR Activo=CASE WHEN @Estado=N'activo' THEN 1 ELSE 0 END)) END Total;
  RETURN;
 END;
 IF @Vista=N'Ordenes'
 BEGIN
  SELECT o.*,b.Nombre Bodega,COALESCE(p.Nombre,dep.Nombre) Tercero,(SELECT SUM(Cantidad*Costo) FROM dbo.IvOrdenDetalle WHERE OrdenId=o.Id) Valor FROM dbo.IvOrden o JOIN dbo.IvBodega b ON b.Id=o.BodegaId LEFT JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId LEFT JOIN SigavSeguridad.dbo.Dependencias dep ON dep.Id=o.DependenciaId WHERE o.Tipo=@Tipo AND (@Q IS NULL OR CONVERT(nvarchar(20),o.Id)=@Q OR o.Observacion LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%' OR dep.Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR o.Estado=@Estado) ORDER BY o.Id DESC OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvOrden o LEFT JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId LEFT JOIN SigavSeguridad.dbo.Dependencias dep ON dep.Id=o.DependenciaId WHERE o.Tipo=@Tipo AND (@Q IS NULL OR CONVERT(nvarchar(20),o.Id)=@Q OR o.Observacion LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%' OR dep.Nombre LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR o.Estado=@Estado);
  RETURN;
 END;
 IF @Vista=N'Orden'
 BEGIN
  SELECT o.*,b.Nombre Bodega,COALESCE(p.Nombre,dep.Nombre) Tercero FROM dbo.IvOrden o JOIN dbo.IvBodega b ON b.Id=o.BodegaId LEFT JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId LEFT JOIN SigavSeguridad.dbo.Dependencias dep ON dep.Id=o.DependenciaId WHERE o.Id=@Id AND o.Tipo=@Tipo;
  SELECT d.*,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,a.Lote ManejaLote,a.Vencimiento,ISNULL(x.Cantidad,0) Atendido,d.Cantidad-ISNULL(x.Cantidad,0) Pendiente FROM dbo.IvOrdenDetalle d JOIN dbo.IvArticulo a ON a.Id=d.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId OUTER APPLY(SELECT SUM(l.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle l JOIN dbo.IvDocumento c ON c.Id=l.DocumentoId AND c.Estado=N'Aplicado' WHERE l.OrdenDetalleId=d.Id)x WHERE d.OrdenId=@Id ORDER BY d.Id;
  SELECT d.*,b.Nombre Bodega FROM dbo.IvDocumento d JOIN dbo.IvBodega b ON b.Id=d.BodegaId WHERE d.OrdenId=@Id ORDER BY d.Id DESC;
  RETURN;
 END;
 IF @Vista=N'Documentos'
 BEGIN
  SELECT d.*,b.Nombre Bodega,bd.Nombre Destino,p.Nombre Proveedor,(SELECT SUM(Valor) FROM dbo.IvDocumentoDetalle WHERE DocumentoId=d.Id) Valor FROM dbo.IvDocumento d JOIN dbo.IvBodega b ON b.Id=d.BodegaId LEFT JOIN dbo.IvBodega bd ON bd.Id=d.DestinoId LEFT JOIN dbo.IvProveedor p ON p.Id=d.ProveedorId WHERE (@Tipo IS NULL OR d.Tipo=@Tipo) AND (@Estado IS NULL OR d.Estado=@Estado) AND (@BodegaId IS NULL OR d.BodegaId=@BodegaId OR d.DestinoId=@BodegaId) AND (@Q IS NULL OR CONVERT(nvarchar(20),d.Id)=@Q OR d.Referencia LIKE N'%'+@Q+N'%' OR d.Observacion LIKE N'%'+@Q+N'%') ORDER BY d.Id DESC OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvDocumento d WHERE (@Tipo IS NULL OR d.Tipo=@Tipo) AND (@Estado IS NULL OR d.Estado=@Estado) AND (@BodegaId IS NULL OR d.BodegaId=@BodegaId OR d.DestinoId=@BodegaId) AND (@Q IS NULL OR CONVERT(nvarchar(20),d.Id)=@Q OR d.Referencia LIKE N'%'+@Q+N'%' OR d.Observacion LIKE N'%'+@Q+N'%');
  RETURN;
 END;
 IF @Vista=N'Prestamos'
 BEGIN
  -- Saldo de cada préstamo aplicado: lo prestado menos sus devoluciones aplicadas.
  SELECT d.Id,d.Tipo,d.Fecha,DATEDIFF(day,d.Fecha,GETDATE()) Dias,d.Referencia,b.Nombre Bodega,p.Nombre Tercero,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,l.Lote,l.Cantidad,ISNULL(r.Cantidad,0) Devuelto,l.Cantidad-ISNULL(r.Cantidad,0) Pendiente,CONVERT(decimal(24,6),(l.Cantidad-ISNULL(r.Cantidad,0))*l.Costo) Valor INTO #Prestamos
  FROM dbo.IvDocumento d JOIN dbo.IvDocumentoDetalle l ON l.DocumentoId=d.Id JOIN dbo.IvBodega b ON b.Id=d.BodegaId JOIN dbo.IvProveedor p ON p.Id=d.ProveedorId JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId
  OUTER APPLY(SELECT SUM(x.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle x JOIN dbo.IvDocumento v ON v.Id=x.DocumentoId AND v.Estado=N'Aplicado' AND v.Tipo IN(N'DevPrestamoEntregado',N'DevPrestamoRecibido') WHERE x.ReferenciaDetalleId=l.Id)r
  WHERE d.Estado=N'Aplicado' AND d.Tipo IN(N'PrestamoEntregado',N'PrestamoRecibido') AND l.Cantidad>ISNULL(r.Cantidad,0) AND (@Tipo IS NULL OR d.Tipo=@Tipo) AND (@BodegaId IS NULL OR d.BodegaId=@BodegaId) AND (@Q IS NULL OR p.Nombre LIKE N'%'+@Q+N'%' OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR d.Referencia LIKE N'%'+@Q+N'%' OR CONVERT(nvarchar(20),d.Id)=@Q);
  SELECT * FROM #Prestamos ORDER BY Fecha,Id,Articulo OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total,ISNULL(SUM(CASE WHEN Tipo=N'PrestamoEntregado' THEN Valor ELSE 0 END),0) PorCobrar,ISNULL(SUM(CASE WHEN Tipo=N'PrestamoRecibido' THEN Valor ELSE 0 END),0) PorDevolver FROM #Prestamos;
  RETURN;
 END;
 IF @Vista=N'Documento'
 BEGIN
  SELECT d.*,b.Nombre Bodega,bd.Nombre Destino,p.Nombre Proveedor,usr.nombre Usuario FROM dbo.IvDocumento d JOIN dbo.IvBodega b ON b.Id=d.BodegaId LEFT JOIN dbo.IvBodega bd ON bd.Id=d.DestinoId LEFT JOIN dbo.IvProveedor p ON p.Id=d.ProveedorId LEFT JOIN SigavSeguridad.dbo.Usuarios usr ON usr.idCliente=d.UsuarioId WHERE d.Id=@Id;
  SELECT l.*,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,a.Lote ManejaLote,a.Vencimiento,l.Cantidad-ISNULL(r.Cantidad,0) PendienteDevolver FROM dbo.IvDocumentoDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId OUTER APPLY(SELECT SUM(x.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle x JOIN dbo.IvDocumento d ON d.Id=x.DocumentoId AND d.Estado=N'Aplicado' AND d.Tipo IN(N'DevolucionProveedor',N'DevolucionConsumo',N'DevPrestamoEntregado',N'DevPrestamoRecibido') WHERE x.ReferenciaDetalleId=l.Id)r WHERE l.DocumentoId=@Id ORDER BY l.Id;
  SELECT m.*,b.Nombre Bodega,a.Nombre Articulo,s.Lote,s.Vence FROM dbo.IvMovimiento m JOIN dbo.IvSaldo s ON s.Id=m.SaldoId JOIN dbo.IvBodega b ON b.Id=s.BodegaId JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId WHERE m.DocumentoId=@Id ORDER BY m.Id;
  SELECT x.*,u.nombre Usuario FROM dbo.IvAuditoria x LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=x.UsuarioId WHERE x.Entidad=N'Documento' AND x.RegistroId=@Id ORDER BY x.Id DESC;
  RETURN;
 END;
 IF @Vista=N'Existencias'
 BEGIN
  SELECT s.Id,a.Id ArticuloId,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,c.Nombre Categoria,b.Nombre Bodega,s.Lote,CASE WHEN s.Vence=CONVERT(date,'19000101') THEN NULL ELSE s.Vence END Vence,s.Cantidad,s.Valor,CONVERT(decimal(18,6),s.Valor/NULLIF(s.Cantidad,0)) Costo,a.Minimo,a.Maximo FROM dbo.IvSaldo s JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvCatalogo c ON c.Id=a.CategoriaId JOIN dbo.IvBodega b ON b.Id=s.BodegaId WHERE s.Cantidad>0 AND (@BodegaId IS NULL OR s.BodegaId=@BodegaId) AND (@ArticuloId IS NULL OR s.ArticuloId=@ArticuloId) AND (@Q IS NULL OR a.Codigo LIKE N'%'+@Q+N'%' OR a.Nombre LIKE N'%'+@Q+N'%' OR s.Lote LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR (@Estado=N'vencido' AND s.Vence<>CONVERT(date,'19000101') AND s.Vence<CONVERT(date,GETDATE())) OR (@Estado=N'vence' AND s.Vence<>CONVERT(date,'19000101') AND s.Vence BETWEEN CONVERT(date,GETDATE()) AND DATEADD(day,90,CONVERT(date,GETDATE())))) ORDER BY a.Nombre,b.Nombre,s.Vence,s.Id OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total,ISNULL(SUM(s.Valor),0) Valor FROM dbo.IvSaldo s JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId WHERE s.Cantidad>0 AND (@BodegaId IS NULL OR s.BodegaId=@BodegaId) AND (@ArticuloId IS NULL OR s.ArticuloId=@ArticuloId) AND (@Q IS NULL OR a.Codigo LIKE N'%'+@Q+N'%' OR a.Nombre LIKE N'%'+@Q+N'%' OR s.Lote LIKE N'%'+@Q+N'%') AND (@Estado IS NULL OR (@Estado=N'vencido' AND s.Vence<>CONVERT(date,'19000101') AND s.Vence<CONVERT(date,GETDATE())) OR (@Estado=N'vence' AND s.Vence<>CONVERT(date,'19000101') AND s.Vence BETWEEN CONVERT(date,GETDATE()) AND DATEADD(day,90,CONVERT(date,GETDATE()))));
  RETURN;
 END;
 IF @Vista=N'Kardex'
 BEGIN
  SELECT m.Id,m.DocumentoId,d.Tipo,d.Fecha,m.Fecha Registrado,b.Nombre Bodega,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,s.Lote,CASE WHEN s.Vence=CONVERT(date,'19000101') THEN NULL ELSE s.Vence END Vence,m.Cantidad,m.Valor,m.SaldoCantidad,m.SaldoValor,d.Referencia,d.Estado,usr.nombre Usuario FROM dbo.IvMovimiento m JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId JOIN dbo.IvSaldo s ON s.Id=m.SaldoId JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvBodega b ON b.Id=s.BodegaId LEFT JOIN SigavSeguridad.dbo.Usuarios usr ON usr.idCliente=m.UsuarioId WHERE (@BodegaId IS NULL OR s.BodegaId=@BodegaId) AND (@ArticuloId IS NULL OR s.ArticuloId=@ArticuloId) AND (@Desde IS NULL OR d.Fecha>=@Desde) AND (@Hasta IS NULL OR d.Fecha<=@Hasta) AND (@Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR s.Lote LIKE N'%'+@Q+N'%' OR d.Referencia LIKE N'%'+@Q+N'%') ORDER BY m.Id DESC OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvMovimiento m JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId JOIN dbo.IvSaldo s ON s.Id=m.SaldoId JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId WHERE (@BodegaId IS NULL OR s.BodegaId=@BodegaId) AND (@ArticuloId IS NULL OR s.ArticuloId=@ArticuloId) AND (@Desde IS NULL OR d.Fecha>=@Desde) AND (@Hasta IS NULL OR d.Fecha<=@Hasta) AND (@Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR s.Lote LIKE N'%'+@Q+N'%' OR d.Referencia LIKE N'%'+@Q+N'%');
  RETURN;
 END;
 IF @Vista=N'Conteos'
 BEGIN
  SELECT c.*,b.Nombre Bodega FROM dbo.IvConteo c JOIN dbo.IvBodega b ON b.Id=c.BodegaId WHERE (@Q IS NULL OR c.Observacion LIKE N'%'+@Q+N'%' OR CONVERT(nvarchar(20),c.Id)=@Q) AND (@Estado IS NULL OR c.Estado=@Estado) ORDER BY c.Id DESC OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvConteo c WHERE (@Q IS NULL OR c.Observacion LIKE N'%'+@Q+N'%' OR CONVERT(nvarchar(20),c.Id)=@Q) AND (@Estado IS NULL OR c.Estado=@Estado);
  RETURN;
 END;
 IF @Vista=N'Conteo'
 BEGIN
  SELECT c.*,b.Nombre Bodega FROM dbo.IvConteo c JOIN dbo.IvBodega b ON b.Id=c.BodegaId WHERE c.Id=@Id;
  SELECT l.*,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,s.Lote,CASE WHEN s.Vence=CONVERT(date,'19000101') THEN NULL ELSE s.Vence END Vence,s.Cantidad Actual,CASE WHEN s.Version=l.VersionSaldo THEN 0 ELSE 1 END Cambio FROM dbo.IvConteoDetalle l JOIN dbo.IvSaldo s ON s.Id=l.SaldoId JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId WHERE l.ConteoId=@Id ORDER BY a.Nombre,s.Lote;
  RETURN;
 END;
 IF @Vista=N'Auditoria'
 BEGIN
  SELECT a.Id,a.Fecha,u.nombre Usuario,a.Entidad,a.RegistroId,a.Operacion,a.Detalle FROM dbo.IvAuditoria a LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=a.UsuarioId WHERE @Q IS NULL OR a.Entidad LIKE N'%'+@Q+N'%' OR a.Operacion LIKE N'%'+@Q+N'%' OR CONVERT(nvarchar(20),a.RegistroId)=@Q ORDER BY a.Id DESC OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvAuditoria a WHERE @Q IS NULL OR a.Entidad LIKE N'%'+@Q+N'%' OR a.Operacion LIKE N'%'+@Q+N'%' OR CONVERT(nvarchar(20),a.RegistroId)=@Q;
  RETURN;
 END;
 THROW 51203,N'Consulta de inventario no disponible.',1;
END;
GO
