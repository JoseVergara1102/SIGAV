SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'Las consultas pertenecen a SigavInventario.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvSaldo') AND name=N'IX_IvSaldo_Articulo') CREATE INDEX IX_IvSaldo_Articulo ON dbo.IvSaldo(ArticuloId,BodegaId) INCLUDE(Cantidad,Valor,Vence,Lote);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvConsignacionDetalle') AND name=N'IX_IvConsignacionDetalle_Articulo') CREATE INDEX IX_IvConsignacionDetalle_Articulo ON dbo.IvConsignacionDetalle(ArticuloId,DocumentoId) INCLUDE(Cantidad,CostoReferencia,Lote,Vence);
GO
CREATE OR ALTER VIEW dbo.vw_Iv_MovimientoClasificado
AS
 SELECT m.Id,m.DocumentoId,s.BodegaId,s.ArticuloId,s.Vence,d.Fecha,COALESCE(orig.Tipo,d.Tipo) Clase,m.Cantidad,m.Valor
 FROM dbo.IvMovimiento m JOIN dbo.IvSaldo s ON s.Id=m.SaldoId JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId LEFT JOIN dbo.IvDocumento orig ON d.Tipo=N'Reversion' AND orig.Id=d.ReferenciaId;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_AbastecimientoConsultar @UsuarioId int,@Vista nvarchar(30),@Id int=NULL,@Q nvarchar(150)=NULL,@Tipo nvarchar(20)=NULL,@Estado nvarchar(20)=NULL,@BodegaId int=NULL,@ProveedorId int=NULL,@ArticuloId int=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;
 IF @Vista NOT IN(N'Consignaciones',N'Consignacion',N'ConsignacionArticulo',N'ConsignacionSaldos',N'Presupuestos',N'Presupuesto',N'Proveedores',N'Proveedor',N'Evaluacion',N'EvaluacionOpciones') THROW 51203,N'La consulta de abastecimiento no está permitida.',1;
 DECLARE @Modulo nvarchar(80)=CASE WHEN @Vista LIKE N'Consignacion%' THEN CASE WHEN @Vista=N'ConsignacionArticulo' THEN N'inv.catalogos' ELSE N'inv.consignacion' END WHEN @Vista LIKE N'Presupuesto%' THEN N'inv.presupuesto' ELSE N'inv.proveedores' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,N'Consultar';
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Tipo=NULLIF(@Tipo,N'');SET @Estado=NULLIF(@Estado,N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 IF @Desde>@Hasta THROW 51203,N'La fecha inicial no puede superar la final.',1;
 DECLARE @Salto int=(@Pagina-1)*20;
 IF @Vista=N'Consignaciones'
 BEGIN
  SELECT c.*,p.Nombre Proveedor,b.Nombre Bodega,(SELECT COUNT(*) FROM dbo.IvConsignacionDetalle WHERE DocumentoId=c.Id) Renglones,(SELECT SUM(CONVERT(decimal(24,6),Cantidad*CostoReferencia)) FROM dbo.IvConsignacionDetalle WHERE DocumentoId=c.Id) ValorReferencia INTO #C FROM dbo.IvConsignacion c JOIN dbo.IvProveedor p ON p.Id=c.ProveedorId JOIN dbo.IvBodega b ON b.Id=c.BodegaId WHERE (@Estado IS NULL OR c.Estado=@Estado) AND (@Tipo IS NULL OR c.Tipo=@Tipo) AND (@BodegaId IS NULL OR c.BodegaId=@BodegaId) AND (@ProveedorId IS NULL OR c.ProveedorId=@ProveedorId) AND (@Desde IS NULL OR c.Fecha>=@Desde) AND (@Hasta IS NULL OR c.Fecha<=@Hasta) AND (@Q IS NULL OR c.Remision LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%' OR EXISTS(SELECT 1 FROM dbo.IvConsignacionDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE l.DocumentoId=c.Id AND (a.Codigo=@Q OR a.CodigoReferencia=@Q OR a.Nombre LIKE N'%'+@Q+N'%')));
  SELECT * FROM #C ORDER BY Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #C;RETURN;
 END;
 IF @Vista=N'Consignacion'
 BEGIN
  SELECT c.*,p.Nombre Proveedor,b.Nombre Bodega,orig.Remision RemisionOrigen FROM dbo.IvConsignacion c JOIN dbo.IvProveedor p ON p.Id=c.ProveedorId JOIN dbo.IvBodega b ON b.Id=c.BodegaId LEFT JOIN dbo.IvConsignacion orig ON orig.Id=c.ReferenciaId WHERE c.Id=@Id;
  SELECT l.*,a.Codigo,a.CodigoReferencia,a.Nombre Articulo,a.Fabricante,a.Presentacion,a.Lote ManejaLote,a.Vencimiento,u.Nombre Unidad,l.CostoReferencia Costo,CASE WHEN l.Vence=CONVERT(date,'19000101') THEN NULL ELSE l.Vence END FechaVence,ISNULL(x.Cantidad,0) Disponible,CONVERT(decimal(24,6),l.Cantidad*l.CostoReferencia) ValorReferencia FROM dbo.IvConsignacionDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId LEFT JOIN dbo.vw_Iv_ConsignacionDisponible x ON x.DetalleId=l.Id WHERE l.DocumentoId=@Id ORDER BY l.Id;
  SELECT Id,Tipo,Remision,Fecha,Estado FROM dbo.IvConsignacion WHERE ReferenciaId=@Id ORDER BY Id DESC;RETURN;
 END;
 IF @Vista IN(N'ConsignacionSaldos',N'ConsignacionArticulo')
 BEGIN
  SELECT s.*,a.Codigo,a.CodigoReferencia,a.Nombre Articulo,u.Nombre Unidad,p.Nombre Proveedor,b.Nombre Bodega,CASE WHEN s.Vence=CONVERT(date,'19000101') THEN NULL ELSE s.Vence END FechaVence INTO #CS FROM dbo.vw_Iv_ConsignacionDisponible s JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvProveedor p ON p.Id=s.ProveedorId JOIN dbo.IvBodega b ON b.Id=s.BodegaId WHERE s.Cantidad>0 AND (@ArticuloId IS NULL OR s.ArticuloId=@ArticuloId) AND (@BodegaId IS NULL OR s.BodegaId=@BodegaId) AND (@ProveedorId IS NULL OR s.ProveedorId=@ProveedorId) AND (@Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoReferencia=@Q OR s.Remision LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%');
  SELECT * FROM #CS ORDER BY Proveedor,Remision,Articulo,DetalleId OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #CS;SELECT ISNULL(SUM(ValorReferencia),0) ValorReferencia,COUNT(DISTINCT DocumentoId) Remisiones,COUNT(DISTINCT ArticuloId) Articulos,SUM(CASE WHEN CostoReferencia=0 THEN 1 ELSE 0 END) SinValor FROM #CS;RETURN;
 END;
 IF @Vista IN(N'Presupuestos',N'Presupuesto')
 BEGIN
  SELECT p.*,b.Nombre Bodega,ISNULL(hc.Valor,0) CompradoHistorico INTO #P FROM dbo.vw_Iv_Presupuesto p JOIN dbo.IvBodega b ON b.Id=p.BodegaId OUTER APPLY(SELECT SUM(l.Valor) Valor FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvHistoricoEntrada h ON h.Id=l.EntradaId AND h.Anulada=0 WHERE l.BodegaId=p.BodegaId AND h.Fecha BETWEEN p.Periodo AND EOMONTH(p.Periodo))hc WHERE (@Vista<>N'Presupuesto' OR p.Id=@Id) AND (@BodegaId IS NULL OR p.BodegaId=@BodegaId) AND (@Desde IS NULL OR p.Periodo>=DATEFROMPARTS(YEAR(@Desde),MONTH(@Desde),1)) AND (@Hasta IS NULL OR p.Periodo<=@Hasta) AND (@Q IS NULL OR b.Nombre LIKE N'%'+@Q+N'%' OR p.Observacion LIKE N'%'+@Q+N'%');
  SELECT * FROM #P ORDER BY Periodo DESC,Bodega,Id OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #P;SELECT ISNULL(SUM(Monto),0) Monto,ISNULL(SUM(Comprometido),0) Comprometido,ISNULL(SUM(Ejecutado),0) Ejecutado,ISNULL(SUM(Disponible),0) Disponible FROM #P;RETURN;
 END;
 IF @Vista IN(N'Proveedores',N'Proveedor')
 BEGIN
  SELECT p.*,ISNULL(e.Evaluaciones,0) Evaluaciones,e.Puntaje,e.UltimaEvaluacion,h.Compras,h.Devuelto,h.Ordenes,h.PorcentajeRecibido,h.DiasEntrega INTO #V FROM dbo.IvProveedor p LEFT JOIN dbo.vw_Iv_ProveedorDesempeno h ON h.ProveedorId=p.Id OUTER APPLY(SELECT COUNT(*) Evaluaciones,CONVERT(decimal(6,2),AVG(CONVERT(decimal(6,2),(Calidad+Cumplimiento+Documentacion+Servicio+Precio)*4))) Puntaje,MAX(Fecha) UltimaEvaluacion FROM dbo.IvEvaluacionProveedor WHERE ProveedorId=p.Id AND Estado=N'Vigente')e WHERE (@Vista<>N'Proveedor' OR p.Id=@Id) AND (@Estado IS NULL OR @Estado=N'activo' AND p.Activo=1 OR @Estado=N'inactivo' AND p.Activo=0) AND (@Q IS NULL OR p.Nombre LIKE N'%'+@Q+N'%' OR p.Identificacion LIKE N'%'+@Q+N'%');
  IF @Vista=N'Proveedor' SELECT * FROM #V;ELSE SELECT * FROM #V ORDER BY Nombre,Id OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;
  IF @Vista=N'Proveedor'
  BEGIN
   SELECT e.*,CONVERT(decimal(6,2),(Calidad+Cumplimiento+Documentacion+Servicio+Precio)*4) Puntaje FROM dbo.IvEvaluacionProveedor e WHERE ProveedorId=@Id ORDER BY Fecha DESC,Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;
   SELECT COUNT(*) Total FROM dbo.IvEvaluacionProveedor WHERE ProveedorId=@Id;
  END
  ELSE BEGIN SELECT COUNT(*) Total FROM #V;SELECT COUNT(*) Proveedores,SUM(CASE WHEN Evaluaciones>0 THEN 1 ELSE 0 END) Calificados,AVG(Puntaje) Promedio,SUM(CASE WHEN Puntaje<60 THEN 1 ELSE 0 END) Seguimiento FROM #V;END;
  RETURN;
 END;
 IF @Vista=N'Evaluacion'
 BEGIN
  SELECT e.*,p.Nombre Proveedor,p.Identificacion,CONVERT(decimal(6,2),(Calidad+Cumplimiento+Documentacion+Servicio+Precio)*4) Puntaje,u.usuario Responsable FROM dbo.IvEvaluacionProveedor e JOIN dbo.IvProveedor p ON p.Id=e.ProveedorId LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=e.UsuarioId WHERE e.Id=@Id;RETURN;
 END;
 IF @Vista=N'EvaluacionOpciones'
 BEGIN
  SELECT Id,ProveedorId,Fecha,Estado FROM dbo.IvOrden WHERE Tipo=N'Compra' AND Estado IN(N'Parcial',N'Completa') AND (@ProveedorId IS NULL OR ProveedorId=@ProveedorId) AND NOT EXISTS(SELECT 1 FROM dbo.IvEvaluacionProveedor WHERE OrdenId=dbo.IvOrden.Id AND Estado=N'Vigente') ORDER BY Id DESC;RETURN;
 END;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Analitica @UsuarioId int,@Vista nvarchar(20),@Desde date=NULL,@Hasta date=NULL,@BodegaId int=NULL,@CategoriaId int=NULL,@Q nvarchar(150)=NULL,@Tipo nvarchar(20)=NULL,@Estado nvarchar(20)=NULL,@Pagina int=1,@Origen nvarchar(20)=NULL,@ProveedorId int=NULL,@Exportar bit=0
AS
BEGIN
 SET NOCOUNT ON;
 IF @Vista NOT IN(N'Integral',N'Indicadores',N'Pareto') THROW 51203,N'La consulta analítica no está permitida.',1;
 DECLARE @Modulo nvarchar(80)=CASE @Vista WHEN N'Integral' THEN N'inv.consulta' ELSE N'inv.indicadores' END;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,@Permiso;
 SET @Hasta=ISNULL(@Hasta,CONVERT(date,GETDATE()));SET @Desde=ISNULL(@Desde,DATEFROMPARTS(YEAR(@Hasta),MONTH(@Hasta),1));SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Tipo=NULLIF(@Tipo,N'');SET @Estado=NULLIF(@Estado,N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 IF @Desde>@Hasta OR (@Vista<>N'Integral' AND @Hasta>CONVERT(date,GETDATE())) THROW 51203,N'El periodo debe estar ordenado y finalizar a más tardar hoy.',1;
 IF NULLIF(@Origen,N'') NOT IN(N'SIGAV',N'Historico') THROW 51203,N'Selecciona un origen de datos válido.',1;
 -- Sin movimientos propios en el periodo, los indicadores usan el historial cargado.
 SET @Origen=COALESCE(NULLIF(@Origen,N''),CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.vw_Iv_MovimientoClasificado WHERE Fecha BETWEEN @Desde AND @Hasta) AND EXISTS(SELECT 1 FROM dbo.IvCargaCompra) THEN N'Historico' ELSE N'SIGAV' END);
 IF @Vista=N'Pareto' BEGIN SET @Tipo=ISNULL(@Tipo,N'Consumo');IF @Tipo NOT IN(N'Consumo',N'Compras',N'Existencias') THROW 51203,N'Selecciona el costo de consumo, compras o existencias.',1;END;
 IF @Vista<>N'Integral' AND @Origen=N'Historico' BEGIN EXEC dbo.usp_Iv_AnaliticaHistorica @Vista,@Desde,@Hasta,@BodegaId,@CategoriaId,@Q,@Tipo,@Pagina;RETURN;END;
 DECLARE @Tam int=CASE WHEN @Exportar=1 THEN 50000 ELSE 20 END,@Salto int=CASE WHEN @Exportar=1 THEN 0 ELSE (@Pagina-1)*20 END;
 IF @Vista=N'Integral'
 BEGIN
  SELECT a.Id,a.Codigo,a.CodigoReferencia,a.Nombre,a.Fabricante,a.Presentacion,a.Activo,a.CategoriaId,c.Nombre Categoria,u.Nombre Unidad,ISNULL(s.Fisico,0) Propio,ISNULL(s.Utilizable,0) Utilizable,ISNULL(s.Vencido,0) Vencido,ISNULL(s.Valor,0) ValorPropio,ISNULL(t.Cantidad,0) Consignado,ISNULL(t.ValorReferencia,0) ValorReferencia,t.SinValor,m.UltimoMovimiento,ISNULL(h.Cantidad,0) Cargado,ISNULL(h.Vencido,0) CargadoVencido,ISNULL(h.Valor,0) ValorCargado,CONVERT(decimal(18,2),ISNULL(h.Consumo,0)/3) Mensual,CASE WHEN h.Consumo>0 THEN CONVERT(decimal(18,1),(h.Cantidad-h.Vencido)*90/h.Consumo) END Cobertura,k.Fecha UltimaCompra,k.Costo UltimoCosto,k.Proveedor UltimoProveedor,k.Anterior CostoAnterior INTO #I FROM dbo.IvArticulo a JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvCatalogo c ON c.Id=a.CategoriaId
  OUTER APPLY(SELECT SUM(Cantidad) Fisico,SUM(CASE WHEN Vence=CONVERT(date,'19000101') OR Vence>=CONVERT(date,GETDATE()) THEN Cantidad ELSE 0 END) Utilizable,SUM(CASE WHEN Vence<>CONVERT(date,'19000101') AND Vence<CONVERT(date,GETDATE()) THEN Cantidad ELSE 0 END) Vencido,SUM(Valor) Valor FROM dbo.IvSaldo WHERE ArticuloId=a.Id AND (@BodegaId IS NULL OR BodegaId=@BodegaId))s
  OUTER APPLY(SELECT SUM(Cantidad) Cantidad,SUM(ValorReferencia) ValorReferencia,SUM(CASE WHEN CostoReferencia=0 AND Cantidad>0 THEN 1 ELSE 0 END) SinValor FROM dbo.vw_Iv_ConsignacionDisponible WHERE ArticuloId=a.Id AND (@BodegaId IS NULL OR BodegaId=@BodegaId))t
  OUTER APPLY(SELECT MAX(Fecha) UltimoMovimiento FROM dbo.vw_Iv_MovimientoClasificado WHERE ArticuloId=a.Id AND (@BodegaId IS NULL OR BodegaId=@BodegaId))m
  OUTER APPLY(SELECT SUM(Cantidad) Cantidad,SUM(Vencido) Vencido,SUM(Valor) Valor,SUM(Consumo90) Consumo FROM dbo.IvResumenArticulo WHERE ArticuloId=a.Id AND (@BodegaId IS NULL OR BodegaId=@BodegaId))h
  OUTER APPLY(SELECT TOP(1) z.* FROM(SELECT e.Fecha,l.Id,CONVERT(decimal(18,6),l.Valor/l.Cantidad) Costo,p.Nombre Proveedor,CONVERT(decimal(18,6),LEAD(l.Valor/l.Cantidad) OVER(ORDER BY e.Fecha DESC,l.Id DESC)) Anterior FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvHistoricoEntrada e ON e.Id=l.EntradaId AND e.Anulada=0 JOIN dbo.IvProveedor p ON p.Id=e.ProveedorId WHERE l.ArticuloId=a.Id AND (@ProveedorId IS NULL OR e.ProveedorId=@ProveedorId))z ORDER BY z.Fecha DESC,z.Id DESC)k
  WHERE (@ProveedorId IS NULL OR k.Fecha IS NOT NULL) AND (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId) AND (@Estado IS NULL OR @Estado=N'activo' AND a.Activo=1 OR @Estado=N'inactivo' AND a.Activo=0 OR @Estado=N'conSaldo' AND ISNULL(s.Fisico,0)+ISNULL(t.Cantidad,0)+ISNULL(h.Cantidad,0)>0 OR @Estado=N'sinSaldo' AND ISNULL(s.Fisico,0)+ISNULL(t.Cantidad,0)+ISNULL(h.Cantidad,0)=0 OR @Estado=N'vencido' AND ISNULL(s.Vencido,0)+ISNULL(h.Vencido,0)>0 OR @Estado=N'agotado' AND a.Activo=1 AND h.Consumo>0 AND ISNULL(s.Utilizable,0)+ISNULL(h.Cantidad-h.Vencido,0)<=0) AND (@Tipo IS NULL OR @Tipo=N'Propio' AND ISNULL(s.Fisico,0)>0 OR @Tipo=N'Consignacion' AND ISNULL(t.Cantidad,0)>0 OR @Tipo=N'Cargado' AND ISNULL(h.Cantidad,0)>0) AND (@Q IS NULL OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoReferencia LIKE N'%'+@Q+N'%' OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Fabricante LIKE N'%'+@Q+N'%' OR a.PrincipioActivo LIKE N'%'+@Q+N'%' OR a.Cum=@Q OR a.Invima=@Q OR a.CodigoBarras=@Q);
  SELECT * FROM #I ORDER BY Nombre,Id OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;SELECT COUNT(*) Total FROM #I;SELECT COUNT(*) Articulos,SUM(CASE WHEN Propio>0 THEN 1 ELSE 0 END) ConPropio,SUM(CASE WHEN Consignado>0 THEN 1 ELSE 0 END) ConConsignado,ISNULL(SUM(ValorPropio),0) ValorPropio,ISNULL(SUM(ValorReferencia),0) ValorReferencia,ISNULL(SUM(CASE WHEN Cargado>0 THEN 1 ELSE 0 END),0) ConCargado,ISNULL(SUM(ValorCargado),0) ValorCargado,ISNULL(SUM(CASE WHEN Activo=1 AND Mensual>0 AND Cargado-CargadoVencido+Utilizable<=0 THEN 1 ELSE 0 END),0) Agotados,(SELECT MAX(Corte) FROM dbo.IvResumenArticulo) Corte FROM #I;RETURN;
 END;
 SELECT m.* INTO #M FROM dbo.vw_Iv_MovimientoClasificado m JOIN dbo.IvArticulo a ON a.Id=m.ArticuloId WHERE m.Fecha<=@Hasta AND (@BodegaId IS NULL OR m.BodegaId=@BodegaId) AND (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId);
 SELECT m.ArticuloId,m.BodegaId,m.Vence,SUM(m.Cantidad) Cantidad,SUM(m.Valor) Valor INTO #S FROM #M m GROUP BY m.ArticuloId,m.BodegaId,m.Vence;
 IF @Vista=N'Indicadores'
 BEGIN
  DECLARE @Inicial decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #M WHERE Fecha<@Desde),@Final decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #S),@Consumo decimal(24,6)=(SELECT ISNULL(-SUM(Valor),0) FROM #M WHERE Fecha>=@Desde AND Clase IN(N'Salida',N'DevolucionConsumo')),@Compras decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #M WHERE Fecha>=@Desde AND Clase IN(N'Entrada',N'DevolucionProveedor')),@Promedio decimal(24,6);
  SET @Promedio=(@Inicial+@Final)/2;
  SELECT @Inicial Inicial,@Final Final,@Promedio Promedio,@Consumo Consumo,@Compras Compras,CASE WHEN @Promedio>0 AND @Consumo>0 THEN CONVERT(decimal(18,4),@Consumo/@Promedio) END Rotacion,CASE WHEN @Consumo>0 AND @Promedio>0 THEN CONVERT(decimal(18,2),@Promedio/@Consumo*(DATEDIFF(day,@Desde,@Hasta)+1)) END DiasInventario,(SELECT COUNT(DISTINCT s.ArticuloId) FROM #S s JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId AND a.Activo=1 WHERE s.Cantidad>0 AND (s.Vence=CONVERT(date,'19000101') OR s.Vence>=@Hasta)) ArticulosDisponibles,(SELECT COUNT(*) FROM dbo.IvArticulo WHERE Activo=1 AND (@CategoriaId IS NULL OR CategoriaId=@CategoriaId)) ArticulosActivos,(SELECT ISNULL(SUM(Valor),0) FROM #S WHERE Cantidad>0 AND Vence<>CONVERT(date,'19000101') AND Vence<@Hasta) ValorVencido,(SELECT COUNT(*) FROM #M WHERE Fecha>=@Desde) Movimientos;
  SELECT DATEFROMPARTS(YEAR(Fecha),MONTH(Fecha),1) Mes,SUM(CASE WHEN Clase IN(N'Entrada',N'DevolucionProveedor') THEN Valor ELSE 0 END) Compras,-SUM(CASE WHEN Clase IN(N'Salida',N'DevolucionConsumo') THEN Valor ELSE 0 END) Consumo FROM #M WHERE Fecha>=@Desde GROUP BY YEAR(Fecha),MONTH(Fecha) ORDER BY Mes;
  SELECT COUNT(*) Ordenes,SUM(CASE WHEN Estado=N'Completa' THEN 1 ELSE 0 END) Completas FROM dbo.IvOrden WHERE Tipo=N'Compra' AND Estado IN(N'Aprobada',N'Parcial',N'Completa') AND Fecha BETWEEN @Desde AND @Hasta AND (@BodegaId IS NULL OR BodegaId=@BodegaId);
  SELECT ISNULL(SUM(Monto),0) Monto,ISNULL(SUM(Comprometido),0) Comprometido,ISNULL(SUM(Ejecutado),0) Ejecutado,ISNULL(SUM(Disponible),0) Disponible,COUNT(*) Presupuestos FROM dbo.vw_Iv_Presupuesto WHERE Periodo BETWEEN DATEFROMPARTS(YEAR(@Desde),MONTH(@Desde),1) AND @Hasta AND (@BodegaId IS NULL OR BodegaId=@BodegaId);
  DECLARE @Recibido decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #M WHERE Fecha>=@Desde AND Clase=N'Entrada'),@Devuelto decimal(24,6)=(SELECT ISNULL(-SUM(Valor),0) FROM #M WHERE Fecha>=@Desde AND Clase=N'DevolucionProveedor');
  SELECT (SELECT COUNT(DISTINCT m.ArticuloId) FROM #M m JOIN dbo.IvArticulo a ON a.Id=m.ArticuloId AND a.Activo=1 WHERE m.Fecha>=@Desde AND m.Clase=N'Salida' AND NOT EXISTS(SELECT 1 FROM #S s WHERE s.ArticuloId=m.ArticuloId AND s.Cantidad>0 AND (s.Vence=CONVERT(date,'19000101') OR s.Vence>=@Hasta))) Agotados,(SELECT COUNT(DISTINCT ArticuloId) FROM #M WHERE Fecha>=@Desde AND Clase=N'Salida') ArticulosConsumidos,(SELECT ISNULL(SUM(x.Valor),0) FROM(SELECT ArticuloId,SUM(Valor) Valor,MIN(Fecha) Primera,MAX(CASE WHEN Clase=N'Salida' THEN Fecha END) Salida FROM #M GROUP BY ArticuloId)x WHERE x.Primera<=DATEADD(day,-90,@Hasta) AND (x.Salida IS NULL OR x.Salida<=DATEADD(day,-90,@Hasta))) ValorDetenido,(SELECT ISNULL(SUM(ABS(Valor)),0) FROM #M WHERE Fecha>=@Desde AND Clase IN(N'AjusteEntrada',N'AjusteSalida',N'Conteo')) Ajustes,@Devuelto Devuelto,CASE WHEN @Recibido>0 THEN CONVERT(decimal(9,2),@Devuelto/@Recibido*100) END PorcentajeDevuelto,(SELECT CONVERT(decimal(9,1),AVG(CONVERT(decimal(9,2),DATEDIFF(day,o.Fecha,r.Fecha)))) FROM dbo.IvOrden o CROSS APPLY(SELECT MIN(Fecha) Fecha FROM dbo.IvDocumento WHERE OrdenId=o.Id AND Tipo=N'Entrada' AND Estado=N'Aplicado')r WHERE o.Tipo=N'Compra' AND o.Fecha BETWEEN @Desde AND @Hasta AND r.Fecha>=o.Fecha AND (@BodegaId IS NULL OR o.BodegaId=@BodegaId)) DiasEntrega,CONVERT(nvarchar(20),N'SIGAV') Origen,@Desde Desde,@Hasta Hasta;
  SELECT TOP(10) p.Id,p.Nombre,SUM(m.Valor) Valor,CONVERT(decimal(9,2),SUM(m.Valor)*100/NULLIF(@Compras,0)) Participacion FROM #M m JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId JOIN dbo.IvProveedor p ON p.Id=d.ProveedorId WHERE m.Fecha>=@Desde AND m.Clase IN(N'Entrada',N'DevolucionProveedor') GROUP BY p.Id,p.Nombre HAVING SUM(m.Valor)>0 ORDER BY SUM(m.Valor) DESC;
  RETURN;
 END;
 SELECT a.Id,a.Codigo,a.CodigoReferencia,a.Nombre,a.Fabricante,c.Nombre Categoria,CONVERT(decimal(24,6),CASE @Tipo WHEN N'Existencias' THEN ISNULL(s.Valor,0) WHEN N'Compras' THEN ISNULL(m.Compras,0) ELSE ISNULL(m.Consumo,0) END) Costo INTO #Base FROM dbo.IvArticulo a JOIN dbo.IvCatalogo c ON c.Id=a.CategoriaId OUTER APPLY(SELECT SUM(Valor) Valor FROM #S WHERE ArticuloId=a.Id)s OUTER APPLY(SELECT SUM(CASE WHEN Clase IN(N'Entrada',N'DevolucionProveedor') THEN Valor ELSE 0 END) Compras,-SUM(CASE WHEN Clase IN(N'Salida',N'DevolucionConsumo') THEN Valor ELSE 0 END) Consumo FROM #M WHERE ArticuloId=a.Id AND Fecha>=@Desde)m WHERE (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId) AND (@Q IS NULL OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoReferencia=@Q OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Fabricante LIKE N'%'+@Q+N'%');
 EXEC dbo.usp_Iv_Pareto @Pagina,N'SIGAV',@Desde,@Hasta;
END;
GO
