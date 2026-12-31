-- Historial de compras del sistema de origen, notas a proveedor y procesos que se apoyan en ese historial.
-- El historial es de consulta: no crea saldos, órdenes ni movimientos propios.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'El historial de compras pertenece a SigavInventario.',1;
IF OBJECT_ID(N'dbo.IvCargaCompra') IS NULL
BEGIN
 CREATE TABLE dbo.IvCargaCompra(Id int IDENTITY PRIMARY KEY,Huella char(64) NOT NULL,Capturado datetimeoffset NOT NULL,Cargado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Control nvarchar(max) NOT NULL CHECK(ISJSON(Control)=1));
 -- Los identificadores son los del origen: repetir la carga actualiza y no duplica.
 CREATE TABLE dbo.IvHistoricoOrden(Id int NOT NULL PRIMARY KEY,Numero nvarchar(40) NOT NULL,Fecha date NOT NULL,ProveedorId int NOT NULL REFERENCES dbo.IvProveedor(Id),Estado nvarchar(20) NOT NULL CHECK(Estado IN(N'Pendiente',N'Aprobada',N'Parcial',N'Completa',N'Anulada')),Aprobada date NULL);
 CREATE TABLE dbo.IvHistoricoOrdenDetalle(Id int NOT NULL PRIMARY KEY,OrdenId int NOT NULL REFERENCES dbo.IvHistoricoOrden(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),Cantidad decimal(18,4) NOT NULL,Costo decimal(18,6) NOT NULL,Recibido decimal(18,4) NOT NULL);
 CREATE TABLE dbo.IvHistoricoEntrada(Id int NOT NULL PRIMARY KEY,Numero nvarchar(40) NOT NULL,Fecha date NOT NULL,ProveedorId int NOT NULL REFERENCES dbo.IvProveedor(Id),OrdenId int NULL REFERENCES dbo.IvHistoricoOrden(Id),Factura nvarchar(100) NULL,FechaFactura date NULL,VenceFactura date NULL,Anulada bit NOT NULL,Remision bit NOT NULL,FacturadaCon nvarchar(100) NULL);
 CREATE TABLE dbo.IvHistoricoEntradaDetalle(Id int NOT NULL PRIMARY KEY,EntradaId int NOT NULL REFERENCES dbo.IvHistoricoEntrada(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),Lote nvarchar(60) NOT NULL,Vence date NOT NULL,Cantidad decimal(18,4) NOT NULL CHECK(Cantidad>0),Valor decimal(24,6) NOT NULL);
 CREATE TABLE dbo.IvHistoricoDevolucion(Id int NOT NULL PRIMARY KEY,Numero nvarchar(40) NOT NULL,Fecha date NOT NULL,EntradaId int NOT NULL REFERENCES dbo.IvHistoricoEntrada(Id),Anulada bit NOT NULL,Motivo nvarchar(20) NOT NULL);
 CREATE TABLE dbo.IvHistoricoDevolucionDetalle(Id int NOT NULL PRIMARY KEY,DevolucionId int NOT NULL REFERENCES dbo.IvHistoricoDevolucion(Id),LineaId int NOT NULL REFERENCES dbo.IvHistoricoEntradaDetalle(Id),Cantidad decimal(18,4) NOT NULL,Valor decimal(24,6) NOT NULL);
 CREATE INDEX IX_IvHistoricoOrden_Proveedor ON dbo.IvHistoricoOrden(ProveedorId,Fecha);
 CREATE INDEX IX_IvHistoricoOrdenDetalle_Orden ON dbo.IvHistoricoOrdenDetalle(OrdenId) INCLUDE(ArticuloId,Cantidad,Costo,Recibido);
 CREATE INDEX IX_IvHistoricoEntrada_Proveedor ON dbo.IvHistoricoEntrada(ProveedorId,Fecha);
 CREATE INDEX IX_IvHistoricoEntrada_Orden ON dbo.IvHistoricoEntrada(OrdenId) INCLUDE(Fecha,Anulada);
 CREATE INDEX IX_IvHistoricoEntradaDetalle_Entrada ON dbo.IvHistoricoEntradaDetalle(EntradaId) INCLUDE(ArticuloId,BodegaId,Cantidad,Valor);
 CREATE INDEX IX_IvHistoricoEntradaDetalle_Articulo ON dbo.IvHistoricoEntradaDetalle(ArticuloId) INCLUDE(EntradaId,BodegaId,Cantidad,Valor);
 CREATE INDEX IX_IvHistoricoDevolucionDetalle_Linea ON dbo.IvHistoricoDevolucionDetalle(LineaId) INCLUDE(DevolucionId,Cantidad,Valor);
END;
-- Resumen por artículo y bodega de la copia de existencias, para que las consultas no recorran los movimientos.
IF OBJECT_ID(N'dbo.IvResumenArticulo') IS NULL
 CREATE TABLE dbo.IvResumenArticulo(ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),LoteId int NOT NULL,Corte date NOT NULL,Cantidad decimal(18,4) NOT NULL,Vencido decimal(18,4) NOT NULL,Valor decimal(24,6) NOT NULL,Consumo90 decimal(18,4) NOT NULL,PRIMARY KEY(ArticuloId,BodegaId));
IF COL_LENGTH(N'dbo.IvOrden',N'HistoricoOrdenId') IS NULL ALTER TABLE dbo.IvOrden ADD HistoricoOrdenId int NULL REFERENCES dbo.IvHistoricoOrden(Id);
IF OBJECT_ID(N'dbo.IvNotaProveedor') IS NULL
BEGIN
 CREATE TABLE dbo.IvNotaProveedor(Id int IDENTITY PRIMARY KEY,Tipo nvarchar(20) NOT NULL CHECK(Tipo IN(N'Devolucion',N'Averia',N'Valor')),MotivoId int NOT NULL REFERENCES dbo.IvCatalogo(Id),ProveedorId int NOT NULL REFERENCES dbo.IvProveedor(Id),DocumentoId int NULL REFERENCES dbo.IvDocumento(Id),HistoricoEntradaId int NULL REFERENCES dbo.IvHistoricoEntrada(Id),Factura nvarchar(100) NOT NULL,EstadoFactura nvarchar(20) NOT NULL CHECK(EstadoFactura IN(N'SinInformar',N'SinPagar',N'Abonada',N'Pagada')),NumeroNota nvarchar(60) NULL,Fecha date NOT NULL,Observacion nvarchar(500) NOT NULL,AfectaExistencias bit NOT NULL,Impuestos decimal(24,6) NOT NULL DEFAULT 0 CHECK(Impuestos>=0),MovimientoId int NULL REFERENCES dbo.IvDocumento(Id),Estado nvarchar(20) NOT NULL DEFAULT N'Borrador' CHECK(Estado IN(N'Borrador',N'Aplicada',N'Anulada',N'Revertida')),UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Aplicado datetimeoffset NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Huella varbinary(32) NOT NULL,Version rowversion,CHECK((DocumentoId IS NULL AND HistoricoEntradaId IS NOT NULL) OR (DocumentoId IS NOT NULL AND HistoricoEntradaId IS NULL)),CHECK(Tipo<>N'Valor' OR AfectaExistencias=0));
 CREATE TABLE dbo.IvNotaProveedorDetalle(Id int IDENTITY PRIMARY KEY,NotaId int NOT NULL REFERENCES dbo.IvNotaProveedor(Id),DocumentoDetalleId int NULL REFERENCES dbo.IvDocumentoDetalle(Id),HistoricoDetalleId int NULL REFERENCES dbo.IvHistoricoEntradaDetalle(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),Lote nvarchar(60) NOT NULL,Vence date NOT NULL,Cantidad decimal(18,4) NOT NULL CHECK(Cantidad>0),ValorUnitario decimal(18,6) NOT NULL CHECK(ValorUnitario>0),Valor decimal(24,6) NOT NULL);
 CREATE TABLE dbo.IvNotaAplicacion(Id int IDENTITY PRIMARY KEY,NotaId int NOT NULL REFERENCES dbo.IvNotaProveedor(Id),Tipo nvarchar(20) NOT NULL CHECK(Tipo IN(N'Factura',N'Reembolso',N'Reposicion')),Fecha date NOT NULL,Referencia nvarchar(100) NOT NULL,Valor decimal(24,6) NOT NULL CHECK(Valor>0),Observacion nvarchar(500) NULL,Anulada bit NOT NULL DEFAULT 0,MotivoAnulacion nvarchar(500) NULL,UsuarioId int NOT NULL,Registrada datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Solicitud uniqueidentifier NOT NULL UNIQUE);
 CREATE INDEX IX_IvNotaProveedorDetalle_Nota ON dbo.IvNotaProveedorDetalle(NotaId);
 CREATE INDEX IX_IvNotaProveedorDetalle_Documento ON dbo.IvNotaProveedorDetalle(DocumentoDetalleId) INCLUDE(NotaId,Cantidad,Valor) WHERE DocumentoDetalleId IS NOT NULL;
 CREATE INDEX IX_IvNotaProveedorDetalle_Historico ON dbo.IvNotaProveedorDetalle(HistoricoDetalleId) INCLUDE(NotaId,Cantidad,Valor) WHERE HistoricoDetalleId IS NOT NULL;
 CREATE INDEX IX_IvNotaAplicacion_Nota ON dbo.IvNotaAplicacion(NotaId) INCLUDE(Valor,Anulada);
END;
-- Motivos configurables desde Artículos y catálogos.
IF NOT EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Tipo=N'MotivoNota')
 INSERT dbo.IvCatalogo(Tipo,Codigo,Nombre) VALUES(N'MotivoNota',N'AVERIA',N'Mercancía dañada o con avería'),(N'MotivoNota',N'VENCIMIENTO',N'Vencida o próxima a vencer'),(N'MotivoNota',N'ROTACION',N'Baja rotación'),(N'MotivoNota',N'NEGOCIACION',N'Nueva negociación con el proveedor'),(N'MotivoNota',N'RETIRO',N'Retiro del proveedor o alerta sanitaria'),(N'MotivoNota',N'PRECIO',N'Diferencia de precio'),(N'MotivoNota',N'FACTURACION',N'Error de facturación'),(N'MotivoNota',N'REFERENCIA',N'Referencia o artículo errado'),(N'MotivoNota',N'TRASLADO',N'Traslado entre instituciones'),(N'MotivoNota',N'OTRO',N'Otro motivo documentado');
GO
-- Cada renglón comprado, propio o del historial, con lo que ya se devolvió o acreditó.
CREATE OR ALTER VIEW dbo.vw_Iv_CompraLinea
AS
 SELECT N'SIGAV' Origen,d.Id LineaId,h.Id CompraId,h.ProveedorId,h.BodegaId,h.Fecha,h.Referencia Factura,d.ArticuloId,d.Lote,d.Vence,d.Cantidad,d.Valor,ISNULL(r.Cantidad,0)+ISNULL(n.Cantidad,0) CantidadUsada,CONVERT(decimal(24,6),ISNULL(r.Cantidad,0)*d.Valor/d.Cantidad+ISNULL(n.Valor,0)) ValorUsado
 FROM dbo.IvDocumento h JOIN dbo.IvDocumentoDetalle d ON d.DocumentoId=h.Id
 OUTER APPLY(SELECT SUM(x.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle x JOIN dbo.IvDocumento c ON c.Id=x.DocumentoId WHERE x.ReferenciaDetalleId=d.Id AND c.Tipo=N'DevolucionProveedor' AND c.Estado=N'Aplicado' AND NOT EXISTS(SELECT 1 FROM dbo.IvNotaProveedor p WHERE p.MovimientoId=c.Id AND p.Estado=N'Aplicada'))r
 OUTER APPLY(SELECT SUM(CASE WHEN p.Tipo<>N'Valor' THEN x.Cantidad ELSE 0 END) Cantidad,SUM(x.Valor) Valor FROM dbo.IvNotaProveedorDetalle x JOIN dbo.IvNotaProveedor p ON p.Id=x.NotaId AND p.Estado=N'Aplicada' WHERE x.DocumentoDetalleId=d.Id)n
 WHERE h.Tipo=N'Entrada' AND h.Estado=N'Aplicado'
 UNION ALL
 SELECT N'Historico',d.Id,h.Id,h.ProveedorId,d.BodegaId,h.Fecha,COALESCE(h.FacturadaCon,h.Factura,h.Numero),d.ArticuloId,d.Lote,d.Vence,d.Cantidad,d.Valor,ISNULL(r.Cantidad,0)+ISNULL(n.Cantidad,0),CONVERT(decimal(24,6),ISNULL(r.Valor,0)+ISNULL(n.Valor,0))
 FROM dbo.IvHistoricoEntrada h JOIN dbo.IvHistoricoEntradaDetalle d ON d.EntradaId=h.Id
 OUTER APPLY(SELECT SUM(x.Cantidad) Cantidad,SUM(x.Valor) Valor FROM dbo.IvHistoricoDevolucionDetalle x JOIN dbo.IvHistoricoDevolucion c ON c.Id=x.DevolucionId AND c.Anulada=0 WHERE x.LineaId=d.Id)r
 OUTER APPLY(SELECT SUM(CASE WHEN p.Tipo<>N'Valor' THEN x.Cantidad ELSE 0 END) Cantidad,SUM(x.Valor) Valor FROM dbo.IvNotaProveedorDetalle x JOIN dbo.IvNotaProveedor p ON p.Id=x.NotaId AND p.Estado=N'Aplicada' WHERE x.HistoricoDetalleId=d.Id)n
 WHERE h.Anulada=0;
GO
CREATE OR ALTER VIEW dbo.vw_Iv_Nota
AS
 SELECT n.*,p.Nombre Proveedor,p.Identificacion,m.Nombre Motivo,CONVERT(decimal(24,6),ISNULL(d.Valor,0)) Subtotal,CONVERT(decimal(24,6),ISNULL(d.Valor,0)+n.Impuestos) Total,ISNULL(d.Renglones,0) Renglones,CONVERT(decimal(24,6),ISNULL(a.Valor,0)) Usado,CONVERT(decimal(24,6),CASE WHEN n.Estado=N'Aplicada' THEN ISNULL(d.Valor,0)+n.Impuestos-ISNULL(a.Valor,0) ELSE 0 END) Saldo
 FROM dbo.IvNotaProveedor n JOIN dbo.IvProveedor p ON p.Id=n.ProveedorId JOIN dbo.IvCatalogo m ON m.Id=n.MotivoId
 OUTER APPLY(SELECT SUM(Valor) Valor,COUNT(*) Renglones FROM dbo.IvNotaProveedorDetalle WHERE NotaId=n.Id)d OUTER APPLY(SELECT SUM(Valor) Valor FROM dbo.IvNotaAplicacion WHERE NotaId=n.Id AND Anulada=0)a;
GO
-- Desempeño medido con el historial: últimos doce meses hasta la última compra cargada.
CREATE OR ALTER VIEW dbo.vw_Iv_ProveedorDesempeno
AS
 SELECT p.Id ProveedorId,f.Desde,f.Hasta,ISNULL(e.Entradas,0) Entradas,CONVERT(decimal(24,6),ISNULL(e.Valor,0)) Compras,CONVERT(decimal(24,6),ISNULL(d.Valor,0)) Devuelto,ISNULL(o.Ordenes,0) Ordenes,ISNULL(o.Completas,0) Completas,CONVERT(decimal(9,2),o.Recibido*100/NULLIF(o.Pedido,0)) PorcentajeRecibido,CONVERT(decimal(9,1),t.Dias) DiasEntrega
 FROM dbo.IvProveedor p CROSS JOIN(SELECT DATEADD(day,1,DATEADD(month,-12,MAX(Fecha))) Desde,MAX(Fecha) Hasta FROM dbo.IvHistoricoEntrada)f
 OUTER APPLY(SELECT COUNT(DISTINCT h.Id) Entradas,SUM(l.Valor) Valor FROM dbo.IvHistoricoEntrada h JOIN dbo.IvHistoricoEntradaDetalle l ON l.EntradaId=h.Id WHERE h.ProveedorId=p.Id AND h.Anulada=0 AND h.Fecha BETWEEN f.Desde AND f.Hasta)e
 OUTER APPLY(SELECT SUM(l.Valor) Valor FROM dbo.IvHistoricoDevolucion v JOIN dbo.IvHistoricoDevolucionDetalle l ON l.DevolucionId=v.Id JOIN dbo.IvHistoricoEntrada h ON h.Id=v.EntradaId WHERE h.ProveedorId=p.Id AND v.Anulada=0 AND v.Fecha BETWEEN f.Desde AND f.Hasta)d
 OUTER APPLY(SELECT COUNT(DISTINCT h.Id) Ordenes,COUNT(DISTINCT CASE WHEN h.Estado=N'Completa' THEN h.Id END) Completas,SUM(l.Cantidad*l.Costo) Pedido,SUM(CASE WHEN l.Recibido>l.Cantidad THEN l.Cantidad ELSE l.Recibido END*l.Costo) Recibido FROM dbo.IvHistoricoOrden h JOIN dbo.IvHistoricoOrdenDetalle l ON l.OrdenId=h.Id WHERE h.ProveedorId=p.Id AND h.Estado IN(N'Aprobada',N'Parcial',N'Completa') AND h.Fecha BETWEEN f.Desde AND f.Hasta)o
 OUTER APPLY(SELECT AVG(CONVERT(decimal(9,2),DATEDIFF(day,h.Fecha,r.Fecha))) Dias FROM dbo.IvHistoricoOrden h CROSS APPLY(SELECT MIN(Fecha) Fecha FROM dbo.IvHistoricoEntrada WHERE OrdenId=h.Id AND Anulada=0)r WHERE h.ProveedorId=p.Id AND h.Fecha BETWEEN f.Desde AND f.Hasta AND DATEDIFF(day,h.Fecha,r.Fecha) BETWEEN 0 AND 180)t;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ActualizarResumen
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @@TRANCOUNT=0 THROW 51203,N'El resumen se actualiza dentro de una carga.',1;
 DECLARE @Carga int,@Corte date;SELECT TOP(1) @Carga=Id,@Corte=CorteControl FROM dbo.IvCargaExistencia ORDER BY Capturado DESC,Id DESC;
 DELETE dbo.IvResumenArticulo;
 IF @Carga IS NULL RETURN;
 SELECT p.Id PosicionId,p.ArticuloId OrigenId,ra.RegistroId ArticuloId,rb.RegistroId BodegaId,p.Vence INTO #ResumenPos FROM dbo.IvCopiaPosicion p JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=p.ArticuloId AND a.GrupoId IS NOT NULL AND a.FabricanteId IS NOT NULL JOIN dbo.IvReferenciaMaestro ra ON ra.Entidad=N'Articulo' AND ra.Clave=CONVERT(nvarchar(100),p.ArticuloId) JOIN dbo.IvReferenciaMaestro rb ON rb.Entidad=N'Bodega' AND rb.Clave=CONVERT(nvarchar(100),p.BodegaId) WHERE p.LoteId=@Carga;
 CREATE UNIQUE CLUSTERED INDEX IX_ResumenPos ON #ResumenPos(PosicionId);
 SELECT p.OrigenId,p.ArticuloId,p.BodegaId,p.Vence,SUM(m.Entrada-m.Salida) Cantidad,SUM(CASE WHEN m.Tipo IN(2,4,23) AND m.Fecha>DATEADD(day,-90,@Corte) THEN m.Salida-m.Entrada ELSE 0 END) Consumo INTO #ResumenMov FROM #ResumenPos p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId AND m.Fecha<=@Corte GROUP BY p.PosicionId,p.OrigenId,p.ArticuloId,p.BodegaId,p.Vence;
 INSERT dbo.IvResumenArticulo(ArticuloId,BodegaId,LoteId,Corte,Cantidad,Vencido,Valor,Consumo90)
 SELECT m.ArticuloId,m.BodegaId,@Carga,@Corte,SUM(CASE WHEN m.Cantidad>0 THEN m.Cantidad ELSE 0 END),SUM(CASE WHEN m.Cantidad>0 AND m.Vence<>CONVERT(date,'19000101') AND m.Vence<@Corte THEN m.Cantidad ELSE 0 END),SUM(CASE WHEN m.Cantidad>0 THEN CONVERT(decimal(24,6),m.Cantidad*ISNULL(c.Costo,0)) ELSE 0 END),SUM(m.Consumo)
 FROM #ResumenMov m LEFT JOIN(SELECT x.OrigenId,k.Costo FROM(SELECT DISTINCT OrigenId FROM #ResumenPos)x OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Carga AND ArticuloId=x.OrigenId AND Fecha<=@Corte ORDER BY Fecha DESC)k)c ON c.OrigenId=m.OrigenId GROUP BY m.ArticuloId,m.BodegaId;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ImportarCompras @UsuarioId int,@Paquete nvarchar(max),@Huella char(64),@Aplicar bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.catalogos',N'Crear';
 IF ISJSON(@Paquete)<>1 OR ISNULL(JSON_VALUE(@Paquete,'$.Formato'),N'')<>N'1' OR ISNULL(JSON_VALUE(@Paquete,'$.Origen'),N'')<>N'HISTORICO_COMPRAS' OR LEN(@Huella)<>64 OR TRY_CONVERT(datetimeoffset,JSON_VALUE(@Paquete,'$.Capturado')) IS NULL THROW 51203,N'El paquete del historial de compras no es válido.',1;
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Capturado datetimeoffset=TRY_CONVERT(datetimeoffset,JSON_VALUE(@Paquete,'$.Capturado')),@Control nvarchar(max)=JSON_QUERY(@Paquete,'$.Control');
 IF EXISTS(SELECT 1 FROM dbo.IvCargaCompra WHERE Capturado>@Capturado) THROW 51203,N'Ya hay un historial de compras más reciente que este paquete.',1;
 SELECT Id,Numero,Fecha,Proveedor,Estado,Aprobada INTO #O FROM OPENJSON(@Paquete,'$.Ordenes') WITH(Id int '$[0]',Numero nvarchar(40) '$[1]',Fecha date '$[2]',Proveedor nvarchar(100) '$[3]',Estado int '$[4]',Aprobada date '$[5]');
 SELECT Id,OrdenId,Articulo,Cantidad,Precio,Iva,Recibido INTO #OL FROM OPENJSON(@Paquete,'$.OrdenLineas') WITH(Id int '$[0]',OrdenId int '$[1]',Articulo nvarchar(100) '$[2]',Cantidad decimal(18,4) '$[3]',Precio decimal(18,4) '$[4]',Iva decimal(9,4) '$[5]',Recibido decimal(18,4) '$[6]');
 SELECT Id,Numero,Fecha,Proveedor,OrdenId,Factura,FechaFactura,VenceFactura,Anulada,Remision,FacturadaCon INTO #E FROM OPENJSON(@Paquete,'$.Entradas') WITH(Id int '$[0]',Numero nvarchar(40) '$[1]',Fecha date '$[2]',Proveedor nvarchar(100) '$[3]',OrdenId int '$[4]',Factura nvarchar(100) '$[5]',FechaFactura date '$[6]',VenceFactura date '$[7]',Anulada int '$[8]',Remision int '$[9]',FacturadaCon nvarchar(100) '$[10]');
 SELECT Id,EntradaId,Articulo,Bodega,Lote,Vence,Cantidad,Precio,Iva,Neto INTO #EL FROM OPENJSON(@Paquete,'$.EntradaLineas') WITH(Id int '$[0]',EntradaId int '$[1]',Articulo nvarchar(100) '$[2]',Bodega nvarchar(100) '$[3]',Lote nvarchar(60) '$[4]',Vence date '$[5]',Cantidad decimal(18,4) '$[6]',Precio decimal(18,4) '$[7]',Iva decimal(9,4) '$[8]',Neto decimal(18,4) '$[9]');
 SELECT Id,Numero,Fecha,EntradaId,Anulada,Motivo INTO #D FROM OPENJSON(@Paquete,'$.Devoluciones') WITH(Id int '$[0]',Numero nvarchar(40) '$[1]',Fecha date '$[2]',EntradaId int '$[3]',Anulada int '$[4]',Motivo nvarchar(20) '$[5]');
 SELECT Id,DevolucionId,Articulo,Bodega,Lote,Vence,Cantidad,Neto,Iva INTO #DL FROM OPENJSON(@Paquete,'$.DevolucionLineas') WITH(Id int '$[0]',DevolucionId int '$[1]',Articulo nvarchar(100) '$[2]',Bodega nvarchar(100) '$[3]',Lote nvarchar(60) '$[4]',Vence date '$[5]',Cantidad decimal(18,4) '$[6]',Neto decimal(18,4) '$[7]',Iva decimal(9,4) '$[8]');
 IF (SELECT COUNT(*) FROM #O)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Control,'$.Ordenes')),-1) OR (SELECT COUNT(*) FROM #OL)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Control,'$.OrdenLineas')),-1) OR (SELECT COUNT(*) FROM #E)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Control,'$.Entradas')),-1) OR (SELECT COUNT(*) FROM #EL)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Control,'$.EntradaLineas')),-1) OR (SELECT COUNT(*) FROM #D)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Control,'$.Devoluciones')),-1) OR (SELECT COUNT(*) FROM #DL)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Control,'$.DevolucionLineas')),-1) THROW 51203,N'La carga está incompleta: los recuentos no coinciden con el control del origen.',1;
 IF ABS((SELECT ISNULL(SUM(Neto),0) FROM #EL)-ISNULL(TRY_CONVERT(decimal(28,4),JSON_VALUE(@Control,'$.ValorEntradas')),-1))>0.01 OR ABS((SELECT ISNULL(SUM(Cantidad*Precio),0) FROM #OL)-ISNULL(TRY_CONVERT(decimal(28,4),JSON_VALUE(@Control,'$.ValorOrdenes')),-1))>0.01 OR ABS((SELECT ISNULL(SUM(Neto),0) FROM #DL)-ISNULL(TRY_CONVERT(decimal(28,4),JSON_VALUE(@Control,'$.ValorDevoluciones')),-1))>0.01 THROW 51203,N'Los valores del paquete no concilian con el control del origen.',1;
 -- Equivalencias con los maestros ya cargados. Si falta una, se informa y no se carga nada a medias.
 SELECT Clave,MIN(RegistroId) Id INTO #A FROM dbo.IvReferenciaMaestro WHERE Entidad=N'Articulo' GROUP BY Clave;SELECT Clave,MIN(RegistroId) Id INTO #P FROM dbo.IvReferenciaMaestro WHERE Entidad=N'Proveedor' GROUP BY Clave;SELECT Clave,MIN(RegistroId) Id INTO #B FROM dbo.IvReferenciaMaestro WHERE Entidad=N'Bodega' GROUP BY Clave;
 CREATE UNIQUE CLUSTERED INDEX IX_A ON #A(Clave);
 DECLARE @Falta nvarchar(2000)=(SELECT STRING_AGG(CONVERT(nvarchar(max),t),N', ') FROM(SELECT TOP(20) t FROM(SELECT N'artículo '+Articulo t FROM #OL WHERE Articulo NOT IN(SELECT Clave FROM #A) UNION SELECT N'artículo '+Articulo FROM #EL WHERE Articulo NOT IN(SELECT Clave FROM #A) UNION SELECT N'proveedor '+Proveedor FROM #O WHERE Proveedor NOT IN(SELECT Clave FROM #P) UNION SELECT N'proveedor '+Proveedor FROM #E WHERE Proveedor NOT IN(SELECT Clave FROM #P) UNION SELECT N'bodega '+Bodega FROM #EL WHERE Bodega NOT IN(SELECT Clave FROM #B))x ORDER BY t)y);
 IF @Falta IS NOT NULL BEGIN SET @Falta=LEFT(N'Carga primero los maestros que faltan en SIGAV: '+@Falta+N'.',2000);THROW 51203,@Falta,1;END;
 DECLARE @SinFecha date='19000101';
 SELECT o.Id,o.Numero,o.Fecha,p.Id ProveedorId,o.Aprobada,CASE WHEN o.Estado=4 THEN N'Anulada' WHEN o.Estado=0 THEN N'Pendiente' WHEN x.Falta=0 THEN N'Completa' WHEN x.Recibido>0 THEN N'Parcial' ELSE N'Aprobada' END Estado INTO #NO FROM #O o JOIN #P p ON p.Clave=o.Proveedor OUTER APPLY(SELECT SUM(CASE WHEN Recibido<Cantidad THEN 1 ELSE 0 END) Falta,SUM(Recibido) Recibido FROM #OL WHERE OrdenId=o.Id)x;
 UPDATE h SET Numero=n.Numero,Fecha=n.Fecha,ProveedorId=n.ProveedorId,Estado=n.Estado,Aprobada=n.Aprobada FROM dbo.IvHistoricoOrden h JOIN #NO n ON n.Id=h.Id;
 INSERT dbo.IvHistoricoOrden(Id,Numero,Fecha,ProveedorId,Estado,Aprobada) SELECT Id,Numero,Fecha,ProveedorId,Estado,Aprobada FROM #NO n WHERE NOT EXISTS(SELECT 1 FROM dbo.IvHistoricoOrden WHERE Id=n.Id);
 DELETE dbo.IvHistoricoOrdenDetalle;
 -- El costo incluye el IVA que el origen lleva como mayor valor del artículo.
 INSERT dbo.IvHistoricoOrdenDetalle(Id,OrdenId,ArticuloId,Cantidad,Costo,Recibido) SELECT l.Id,l.OrdenId,a.Id,l.Cantidad,l.Precio*(1+l.Iva/100),l.Recibido FROM #OL l JOIN #A a ON a.Clave=l.Articulo;
 UPDATE h SET Numero=e.Numero,Fecha=e.Fecha,ProveedorId=p.Id,OrdenId=e.OrdenId,Factura=e.Factura,FechaFactura=e.FechaFactura,VenceFactura=e.VenceFactura,Anulada=e.Anulada,Remision=e.Remision,FacturadaCon=e.FacturadaCon FROM dbo.IvHistoricoEntrada h JOIN #E e ON e.Id=h.Id JOIN #P p ON p.Clave=e.Proveedor;
 INSERT dbo.IvHistoricoEntrada(Id,Numero,Fecha,ProveedorId,OrdenId,Factura,FechaFactura,VenceFactura,Anulada,Remision,FacturadaCon) SELECT e.Id,e.Numero,e.Fecha,p.Id,e.OrdenId,e.Factura,e.FechaFactura,e.VenceFactura,e.Anulada,e.Remision,e.FacturadaCon FROM #E e JOIN #P p ON p.Clave=e.Proveedor WHERE NOT EXISTS(SELECT 1 FROM dbo.IvHistoricoEntrada WHERE Id=e.Id);
 DELETE dbo.IvHistoricoDevolucionDetalle;DELETE dbo.IvHistoricoDevolucion;
 SELECT l.Id,l.EntradaId,a.Id ArticuloId,b.Id BodegaId,COALESCE(NULLIF(UPPER(LTRIM(RTRIM(l.Lote))),N''),N'-') Lote,ISNULL(l.Vence,@SinFecha) Vence,l.Cantidad,CONVERT(decimal(24,6),l.Neto*(1+l.Iva/100)) Valor INTO #NL FROM #EL l JOIN #A a ON a.Clave=l.Articulo JOIN #B b ON b.Clave=l.Bodega;
 -- Las líneas con notas conservan su registro; por eso se actualizan en lugar de reemplazarse.
 UPDATE h SET EntradaId=n.EntradaId,ArticuloId=n.ArticuloId,BodegaId=n.BodegaId,Lote=n.Lote,Vence=n.Vence,Cantidad=n.Cantidad,Valor=n.Valor FROM dbo.IvHistoricoEntradaDetalle h JOIN #NL n ON n.Id=h.Id;
 INSERT dbo.IvHistoricoEntradaDetalle(Id,EntradaId,ArticuloId,BodegaId,Lote,Vence,Cantidad,Valor) SELECT Id,EntradaId,ArticuloId,BodegaId,Lote,Vence,Cantidad,Valor FROM #NL n WHERE NOT EXISTS(SELECT 1 FROM dbo.IvHistoricoEntradaDetalle WHERE Id=n.Id);
 INSERT dbo.IvHistoricoDevolucion(Id,Numero,Fecha,EntradaId,Anulada,Motivo) SELECT Id,Numero,Fecha,EntradaId,Anulada,Motivo FROM #D;
 INSERT dbo.IvHistoricoDevolucionDetalle(Id,DevolucionId,LineaId,Cantidad,Valor) SELECT l.Id,l.DevolucionId,x.Id,l.Cantidad,CONVERT(decimal(24,6),l.Neto*(1+l.Iva/100)) FROM #DL l JOIN #D d ON d.Id=l.DevolucionId JOIN #A a ON a.Clave=l.Articulo CROSS APPLY(SELECT TOP(1) Id FROM #NL n WHERE n.EntradaId=d.EntradaId AND n.ArticuloId=a.Id ORDER BY CASE WHEN n.Lote=COALESCE(NULLIF(UPPER(LTRIM(RTRIM(l.Lote))),N''),N'-') THEN 0 ELSE 1 END,CASE WHEN n.Vence=ISNULL(l.Vence,@SinFecha) THEN 0 ELSE 1 END,CASE WHEN n.Cantidad>=l.Cantidad THEN 0 ELSE 1 END,n.Id)x;
 IF @@ROWCOUNT<>(SELECT COUNT(*) FROM #DL) THROW 51203,N'Hay devoluciones sin su renglón de entrada. No se cargó el historial.',1;
 INSERT dbo.IvCargaCompra(Huella,Capturado,UsuarioId,Control) VALUES(@Huella,@Capturado,@UsuarioId,@Control);DECLARE @Id int=SCOPE_IDENTITY();
 EXEC dbo.usp_Iv_ActualizarResumen;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'HistoricoCompras',@Id,N'Importar',@Control);
 DECLARE @Resultado nvarchar(max)=(SELECT (SELECT COUNT(*) FROM dbo.IvHistoricoOrden) Ordenes,(SELECT COUNT(*) FROM dbo.IvHistoricoEntrada) Entradas,(SELECT COUNT(*) FROM dbo.IvHistoricoEntradaDetalle) LineasEntrada,(SELECT COUNT(*) FROM dbo.IvHistoricoDevolucion) Devoluciones,(SELECT CONVERT(decimal(24,2),SUM(d.Valor)) FROM dbo.IvHistoricoEntradaDetalle d JOIN dbo.IvHistoricoEntrada h ON h.Id=d.EntradaId AND h.Anulada=0) ComprasVigentes,(SELECT CONVERT(decimal(24,2),SUM(Valor)) FROM dbo.IvResumenArticulo) ValorExistencias FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @Aplicar=1 COMMIT;ELSE ROLLBACK;
 SELECT @Id Id,@Resultado Resumen,@Aplicar Aplicado;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_HistoricoConsultar @UsuarioId int,@Vista nvarchar(30),@Id int=NULL,@Q nvarchar(150)=NULL,@Estado nvarchar(20)=NULL,@BodegaId int=NULL,@ProveedorId int=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;
 IF @Vista IS NULL OR @Vista NOT IN(N'Ordenes',N'Orden',N'Entradas',N'Entrada',N'Articulo',N'Proveedor',N'Consignacion') THROW 51203,N'La consulta del historial no está permitida.',1;
 DECLARE @Modulo nvarchar(80)=CASE @Vista WHEN N'Articulo' THEN N'inv.catalogos' WHEN N'Proveedor' THEN N'inv.proveedores' WHEN N'Consignacion' THEN N'inv.consignacion' ELSE N'inv.historico' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,N'Consultar';
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Estado=NULLIF(@Estado,N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 IF @Desde>@Hasta THROW 51203,N'La fecha inicial no puede superar la final.',1;
 DECLARE @Salto int=(@Pagina-1)*20,@SinFecha date='19000101';
 IF @Vista=N'Ordenes'
 BEGIN
  SELECT o.Id,o.Numero,o.Fecha,o.Estado,p.Nombre Proveedor,x.Renglones,x.Valor,x.Recibido INTO #O FROM dbo.IvHistoricoOrden o JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId OUTER APPLY(SELECT COUNT(*) Renglones,SUM(Cantidad*Costo) Valor,CONVERT(decimal(9,2),SUM(CASE WHEN Recibido>Cantidad THEN Cantidad ELSE Recibido END*Costo)*100/NULLIF(SUM(Cantidad*Costo),0)) Recibido FROM dbo.IvHistoricoOrdenDetalle WHERE OrdenId=o.Id)x WHERE (@Estado IS NULL OR o.Estado=@Estado) AND (@ProveedorId IS NULL OR o.ProveedorId=@ProveedorId) AND (@Desde IS NULL OR o.Fecha>=@Desde) AND (@Hasta IS NULL OR o.Fecha<=@Hasta) AND (@Q IS NULL OR o.Numero LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%' OR EXISTS(SELECT 1 FROM dbo.IvHistoricoOrdenDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE l.OrdenId=o.Id AND (a.Codigo=@Q OR a.CodigoReferencia=@Q OR a.Nombre LIKE N'%'+@Q+N'%')));
  SELECT * FROM #O ORDER BY Fecha DESC,Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #O;SELECT COUNT(*) Documentos,ISNULL(SUM(Valor),0) Valor,ISNULL(SUM(CASE WHEN Estado=N'Completa' THEN 1 ELSE 0 END),0) Completas,ISNULL(SUM(CASE WHEN Estado IN(N'Aprobada',N'Parcial') THEN 1 ELSE 0 END),0) Abiertas,(SELECT MAX(Capturado) FROM dbo.IvCargaCompra) Capturado FROM #O;RETURN;
 END;
 IF @Vista=N'Orden'
 BEGIN
  SELECT o.*,p.Nombre Proveedor,p.Identificacion,p.Activo ProveedorActivo FROM dbo.IvHistoricoOrden o JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId WHERE o.Id=@Id;
  SELECT l.*,a.Codigo,a.Nombre Articulo,a.Fabricante,a.Activo,u.Nombre Unidad,l.Cantidad*l.Costo Valor,c.Costo UltimoCosto,c.Fecha UltimaCompra FROM dbo.IvHistoricoOrdenDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId OUTER APPLY(SELECT TOP(1) d.Valor/d.Cantidad Costo,h.Fecha FROM dbo.IvHistoricoEntradaDetalle d JOIN dbo.IvHistoricoEntrada h ON h.Id=d.EntradaId AND h.Anulada=0 WHERE d.ArticuloId=l.ArticuloId ORDER BY h.Fecha DESC,d.Id DESC)c WHERE l.OrdenId=@Id ORDER BY a.Nombre,l.Id;
  SELECT Id,Numero,Factura,Fecha,Anulada,Remision FROM dbo.IvHistoricoEntrada WHERE OrdenId=@Id ORDER BY Fecha,Id;
  SELECT Id,Fecha,Estado FROM dbo.IvOrden WHERE HistoricoOrdenId=@Id ORDER BY Id DESC;
  -- Bodega habitual de esa compra, para proponerla al clonar.
  SELECT TOP(1) d.BodegaId FROM dbo.IvHistoricoEntradaDetalle d JOIN dbo.IvHistoricoEntrada h ON h.Id=d.EntradaId AND h.Anulada=0 JOIN dbo.IvBodega b ON b.Id=d.BodegaId AND b.Activo=1 WHERE h.OrdenId=@Id OR h.ProveedorId=(SELECT ProveedorId FROM dbo.IvHistoricoOrden WHERE Id=@Id) GROUP BY d.BodegaId ORDER BY SUM(CASE WHEN h.OrdenId=@Id THEN 1 ELSE 0 END) DESC,COUNT(*) DESC;RETURN;
 END;
 IF @Vista=N'Entradas'
 BEGIN
  SELECT e.Id,e.Numero,e.Fecha,e.Factura,e.FacturadaCon,e.VenceFactura,e.Remision,p.Nombre Proveedor,CASE WHEN e.Anulada=1 THEN N'Anulada' WHEN e.Remision=1 AND e.FacturadaCon IS NULL THEN N'Sin facturar' WHEN e.Remision=1 THEN N'Facturada' ELSE N'Recibida' END Estado,x.Renglones,x.Valor,x.Bodega,ISNULL(r.Valor,0) Devuelto INTO #E FROM dbo.IvHistoricoEntrada e JOIN dbo.IvProveedor p ON p.Id=e.ProveedorId OUTER APPLY(SELECT COUNT(*) Renglones,SUM(l.Valor) Valor,CASE WHEN COUNT(DISTINCT l.BodegaId)>1 THEN N'Varias bodegas' ELSE MAX(b.Nombre) END Bodega FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvBodega b ON b.Id=l.BodegaId WHERE l.EntradaId=e.Id)x OUTER APPLY(SELECT SUM(l.Valor) Valor FROM dbo.IvHistoricoDevolucion d JOIN dbo.IvHistoricoDevolucionDetalle l ON l.DevolucionId=d.Id WHERE d.EntradaId=e.Id AND d.Anulada=0)r
  WHERE (@ProveedorId IS NULL OR e.ProveedorId=@ProveedorId) AND (@BodegaId IS NULL OR EXISTS(SELECT 1 FROM dbo.IvHistoricoEntradaDetalle WHERE EntradaId=e.Id AND BodegaId=@BodegaId)) AND (@Desde IS NULL OR e.Fecha>=@Desde) AND (@Hasta IS NULL OR e.Fecha<=@Hasta) AND (@Estado IS NULL OR @Estado=N'Anulada' AND e.Anulada=1 OR @Estado=N'Remision' AND e.Remision=1 AND e.Anulada=0 OR @Estado=N'SinFacturar' AND e.Remision=1 AND e.Anulada=0 AND e.FacturadaCon IS NULL OR @Estado=N'Factura' AND e.Remision=0 AND e.Anulada=0 OR @Estado=N'Devuelta' AND r.Valor>0) AND (@Q IS NULL OR e.Numero LIKE N'%'+@Q+N'%' OR e.Factura LIKE N'%'+@Q+N'%' OR e.FacturadaCon LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%' OR EXISTS(SELECT 1 FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE l.EntradaId=e.Id AND (a.Codigo=@Q OR a.CodigoReferencia=@Q OR l.Lote=@Q OR a.Nombre LIKE N'%'+@Q+N'%')));
  SELECT * FROM #E ORDER BY Fecha DESC,Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #E;SELECT COUNT(*) Documentos,ISNULL(SUM(CASE WHEN Estado<>N'Anulada' THEN Valor ELSE 0 END),0) Valor,ISNULL(SUM(Devuelto),0) Devuelto,ISNULL(SUM(CASE WHEN Estado=N'Sin facturar' THEN 1 ELSE 0 END),0) SinFacturar,(SELECT MAX(Capturado) FROM dbo.IvCargaCompra) Capturado FROM #E;RETURN;
 END;
 IF @Vista IN(N'Entrada',N'Consignacion')
 BEGIN
  SELECT e.*,p.Nombre Proveedor,p.Identificacion,p.Activo ProveedorActivo,o.Numero Orden FROM dbo.IvHistoricoEntrada e JOIN dbo.IvProveedor p ON p.Id=e.ProveedorId LEFT JOIN dbo.IvHistoricoOrden o ON o.Id=e.OrdenId WHERE e.Id=@Id;
  -- Lote y vencimiento se ajustan al manejo del artículo en SIGAV.
  SELECT l.Id,l.ArticuloId,l.BodegaId,CASE WHEN @Vista=N'Consignacion' AND a.Lote=0 THEN N'-' ELSE l.Lote END Lote,CASE WHEN l.Vence=@SinFecha OR @Vista=N'Consignacion' AND a.Vencimiento=0 THEN NULL ELSE l.Vence END FechaVence,l.Cantidad,CONVERT(decimal(18,6),l.Valor/l.Cantidad) Costo,l.Valor,a.Codigo,a.Nombre Articulo,a.Fabricante,a.Activo,b.Nombre Bodega,u.Nombre Unidad,ISNULL(c.CantidadUsada,0) CantidadUsada FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId JOIN dbo.IvBodega b ON b.Id=l.BodegaId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId LEFT JOIN dbo.vw_Iv_CompraLinea c ON c.Origen=N'Historico' AND c.LineaId=l.Id WHERE l.EntradaId=@Id ORDER BY l.Id;
  SELECT d.Id,d.Numero,d.Fecha,d.Anulada,COALESCE(m.Nombre,d.Motivo) Motivo,SUM(l.Cantidad) Cantidad,SUM(l.Valor) Valor FROM dbo.IvHistoricoDevolucion d JOIN dbo.IvHistoricoDevolucionDetalle l ON l.DevolucionId=d.Id LEFT JOIN dbo.IvCatalogo m ON m.Tipo=N'MotivoNota' AND m.Codigo=d.Motivo WHERE d.EntradaId=@Id GROUP BY d.Id,d.Numero,d.Fecha,d.Anulada,m.Nombre,d.Motivo ORDER BY d.Id;
  SELECT Id,Fecha,Estado,Total,Motivo FROM dbo.vw_Iv_Nota WHERE HistoricoEntradaId=@Id ORDER BY Id DESC;RETURN;
 END;
 IF @Vista=N'Articulo'
 BEGIN
  SELECT MAX(Corte) Corte,SUM(Cantidad) Cantidad,SUM(Vencido) Vencido,SUM(Valor) Valor,SUM(Consumo90)/3 Mensual,CASE WHEN SUM(Consumo90)>0 THEN CONVERT(decimal(18,1),(SUM(Cantidad)-SUM(Vencido))*90/SUM(Consumo90)) END Cobertura FROM dbo.IvResumenArticulo WHERE ArticuloId=@Id;
  SELECT b.Nombre Bodega,r.Cantidad,r.Vencido,r.Valor,r.Consumo90/3 Mensual FROM dbo.IvResumenArticulo r JOIN dbo.IvBodega b ON b.Id=r.BodegaId WHERE r.ArticuloId=@Id AND (r.Cantidad<>0 OR r.Consumo90<>0) ORDER BY r.Cantidad DESC,b.Nombre;
  SELECT TOP(15) h.Id,h.Numero,h.Fecha,COALESCE(h.FacturadaCon,h.Factura) Factura,h.Remision,p.Nombre Proveedor,l.Lote,l.Cantidad,CONVERT(decimal(18,6),l.Valor/l.Cantidad) Costo,l.Valor FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvHistoricoEntrada h ON h.Id=l.EntradaId AND h.Anulada=0 JOIN dbo.IvProveedor p ON p.Id=h.ProveedorId WHERE l.ArticuloId=@Id ORDER BY h.Fecha DESC,l.Id DESC;
  SELECT p.Id,p.Nombre Proveedor,COUNT(DISTINCT h.Id) Compras,SUM(l.Cantidad) Cantidad,CONVERT(decimal(18,6),MIN(l.Valor/l.Cantidad)) Minimo,CONVERT(decimal(18,6),SUM(l.Valor)/SUM(l.Cantidad)) Promedio,MAX(h.Fecha) Ultima,(SELECT TOP(1) CONVERT(decimal(18,6),d.Valor/d.Cantidad) FROM dbo.IvHistoricoEntradaDetalle d JOIN dbo.IvHistoricoEntrada e ON e.Id=d.EntradaId AND e.Anulada=0 WHERE d.ArticuloId=@Id AND e.ProveedorId=p.Id ORDER BY e.Fecha DESC,d.Id DESC) UltimoCosto FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvHistoricoEntrada h ON h.Id=l.EntradaId AND h.Anulada=0 JOIN dbo.IvProveedor p ON p.Id=h.ProveedorId WHERE l.ArticuloId=@Id GROUP BY p.Id,p.Nombre ORDER BY UltimoCosto,p.Nombre;
  DECLARE @Carga int,@Corte date;SELECT TOP(1) @Carga=Id,@Corte=CorteControl FROM dbo.IvCargaExistencia ORDER BY Capturado DESC,Id DESC;
  SELECT DATEFROMPARTS(YEAR(m.Fecha),MONTH(m.Fecha),1) Mes,SUM(CASE WHEN m.Tipo IN(2,4,23) THEN m.Salida-m.Entrada ELSE 0 END) Consumo,SUM(CASE WHEN m.Tipo=1 THEN m.Entrada ELSE 0 END) Compras FROM dbo.IvReferenciaMaestro r JOIN dbo.IvCopiaPosicion p ON p.LoteId=@Carga AND p.ArticuloId=TRY_CONVERT(int,r.Clave) JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.Id WHERE r.Entidad=N'Articulo' AND r.RegistroId=@Id AND m.Fecha>=DATEADD(month,-11,DATEFROMPARTS(YEAR(@Corte),MONTH(@Corte),1)) AND m.Fecha<=@Corte GROUP BY YEAR(m.Fecha),MONTH(m.Fecha) ORDER BY Mes;RETURN;
 END;
 IF @Vista=N'Proveedor'
 BEGIN
  SELECT * FROM dbo.vw_Iv_ProveedorDesempeno WHERE ProveedorId=@Id;
  SELECT TOP(10) a.Id,a.Codigo,a.Nombre Articulo,SUM(l.Cantidad) Cantidad,SUM(l.Valor) Valor FROM dbo.IvHistoricoEntradaDetalle l JOIN dbo.IvHistoricoEntrada h ON h.Id=l.EntradaId AND h.Anulada=0 JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId JOIN dbo.vw_Iv_ProveedorDesempeno v ON v.ProveedorId=h.ProveedorId AND h.Fecha BETWEEN v.Desde AND v.Hasta WHERE h.ProveedorId=@Id GROUP BY a.Id,a.Codigo,a.Nombre ORDER BY SUM(l.Valor) DESC;
  SELECT COALESCE(m.Nombre,d.Motivo) Motivo,COUNT(DISTINCT d.Id) Devoluciones,SUM(l.Valor) Valor FROM dbo.IvHistoricoDevolucion d JOIN dbo.IvHistoricoDevolucionDetalle l ON l.DevolucionId=d.Id JOIN dbo.IvHistoricoEntrada h ON h.Id=d.EntradaId LEFT JOIN dbo.IvCatalogo m ON m.Tipo=N'MotivoNota' AND m.Codigo=d.Motivo WHERE h.ProveedorId=@Id AND d.Anulada=0 GROUP BY m.Nombre,d.Motivo ORDER BY SUM(l.Valor) DESC;RETURN;
 END;
END;
GO
-- Crea una orden nueva en borrador a partir de una orden del historial. Los artículos inactivos se omiten y se informan.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ClonarOrdenHistorica @UsuarioId int,@Id int,@BodegaId int,@UltimoCosto bit=1,@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.historico',N'Consultar';EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.compras',N'Crear';
 IF @Solicitud IS NULL THROW 51203,N'La solicitud de copia no es válida.',1;
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Nuevo int,@Omitidos int;
 IF EXISTS(SELECT 1 FROM dbo.IvOrden WHERE Solicitud=@Solicitud)
 BEGIN
  SELECT @Nuevo=Id FROM dbo.IvOrden WHERE Solicitud=@Solicitud AND HistoricoOrdenId=@Id AND UsuarioId=@UsuarioId;
  IF @Nuevo IS NULL THROW 51203,N'La solicitud ya pertenece a otra operación.',1;
  COMMIT;SELECT @Nuevo Id,0 Omitidos;RETURN;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvHistoricoOrden o JOIN dbo.IvProveedor p ON p.Id=o.ProveedorId AND p.Activo=1 WHERE o.Id=@Id) THROW 51203,N'La orden no existe o su proveedor está inactivo.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@BodegaId AND Activo=1) THROW 51203,N'Selecciona una bodega activa para la nueva orden.',1;
 SELECT l.ArticuloId,SUM(l.Cantidad) Cantidad,CONVERT(decimal(18,6),COALESCE(CASE WHEN @UltimoCosto=1 THEN MAX(c.Costo) END,SUM(l.Cantidad*l.Costo)/SUM(l.Cantidad))) Costo INTO #L FROM dbo.IvHistoricoOrdenDetalle l JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId AND a.Activo=1 OUTER APPLY(SELECT TOP(1) d.Valor/d.Cantidad Costo FROM dbo.IvHistoricoEntradaDetalle d JOIN dbo.IvHistoricoEntrada h ON h.Id=d.EntradaId AND h.Anulada=0 WHERE d.ArticuloId=l.ArticuloId ORDER BY h.Fecha DESC,d.Id DESC)c WHERE l.OrdenId=@Id GROUP BY l.ArticuloId;
 IF NOT EXISTS(SELECT 1 FROM #L) THROW 51203,N'La orden no conserva artículos activos para copiar.',1;
 SELECT @Omitidos=COUNT(DISTINCT ArticuloId) FROM dbo.IvHistoricoOrdenDetalle WHERE OrdenId=@Id AND ArticuloId NOT IN(SELECT ArticuloId FROM #L);
 INSERT dbo.IvOrden(Tipo,BodegaId,ProveedorId,Fecha,Observacion,UsuarioId,Solicitud,HistoricoOrdenId) SELECT N'Compra',@BodegaId,ProveedorId,CONVERT(date,GETDATE()),CONCAT(N'Copia de la orden ',Numero,N'.'),@UsuarioId,@Solicitud,Id FROM dbo.IvHistoricoOrden WHERE Id=@Id;SET @Nuevo=SCOPE_IDENTITY();
 INSERT dbo.IvOrdenDetalle(OrdenId,ArticuloId,Cantidad,Costo) SELECT @Nuevo,ArticuloId,Cantidad,Costo FROM #L;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Compra',@Nuevo,N'Clonar',(SELECT @Id HistoricoOrdenId,@Nuevo OrdenNuevaId,@Omitidos Omitidos,@UltimoCosto UltimoCosto FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Nuevo Id,@Omitidos Omitidos;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
-- Notas a proveedor: mercancía devuelta, dañada o ajuste de valor. El pago de la factura no impide registrarlas:
-- solo cambia el uso del saldo (descuento en factura, reembolso o reposición).
CREATE OR ALTER PROCEDURE dbo.usp_Iv_NotaGuardar @UsuarioId int,@Id int=0,@Version binary(8)=NULL,@Solicitud uniqueidentifier,@Datos nvarchar(max),@Items nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 BEGIN TRY
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.notas',@Permiso;
 IF @Solicitud IS NULL OR ISJSON(@Datos)<>1 OR ISJSON(@Items)<>1 OR LEFT(LTRIM(@Items),1)<>N'[' OR (SELECT COUNT(*) FROM OPENJSON(@Items)) NOT BETWEEN 1 AND 200 THROW 51203,N'Incluye entre 1 y 200 renglones de la compra en la nota.',1;
 DECLARE @Huella varbinary(32)=HASHBYTES('SHA2_256',@Datos+NCHAR(10)+@Items);
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Id=0 AND EXISTS(SELECT 1 FROM dbo.IvNotaProveedor WHERE Solicitud=@Solicitud)
 BEGIN
  SELECT @Id=Id FROM dbo.IvNotaProveedor WHERE Solicitud=@Solicitud AND UsuarioId=@UsuarioId AND Huella=@Huella;
  IF @Id=0 THROW 51203,N'La solicitud ya pertenece a otra nota o contenido.',1;
  COMMIT;SELECT @Id Id;RETURN;
 END;
 IF @Id<>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvNotaProveedor WHERE Id=@Id AND Estado=N'Borrador' AND Version=@Version) THROW 51204,N'La nota cambió o ya fue procesada. Recarga la página.',1;
 DECLARE @Origen nvarchar(20)=JSON_VALUE(@Datos,'$.Origen'),@Compra int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CompraId')),@Tipo nvarchar(20)=JSON_VALUE(@Datos,'$.Tipo'),@Motivo int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.MotivoId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha')),@EstadoFactura nvarchar(20)=JSON_VALUE(@Datos,'$.EstadoFactura'),@Numero nvarchar(60)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.NumeroNota'))),N''),@Obs nvarchar(500)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Observacion'))),N''),@Afecta bit=ISNULL(TRY_CONVERT(bit,JSON_VALUE(@Datos,'$.AfectaExistencias')),0),@Impuestos decimal(24,6)=ISNULL(TRY_CONVERT(decimal(24,6),JSON_VALUE(@Datos,'$.Impuestos')),0);
 IF @Tipo IS NULL OR @Tipo NOT IN(N'Devolucion',N'Averia',N'Valor') OR @EstadoFactura IS NULL OR @EstadoFactura NOT IN(N'SinInformar',N'SinPagar',N'Abonada',N'Pagada') OR @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) OR LEN(ISNULL(@Obs,N''))<10 OR LEN(JSON_VALUE(@Datos,'$.Observacion'))>500 OR LEN(JSON_VALUE(@Datos,'$.NumeroNota'))>60 OR @Impuestos<0 THROW 51203,N'Revisa la clase de nota, la fecha, el estado de la factura y describe lo ocurrido con al menos diez caracteres.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Id=@Motivo AND Tipo=N'MotivoNota' AND Activo=1) THROW 51203,N'Selecciona un motivo activo.',1;
 IF @Tipo=N'Valor' SET @Afecta=0;
 DECLARE @Proveedor int,@Factura nvarchar(100),@FechaCompra date;
 SELECT TOP(1) @Proveedor=ProveedorId,@Factura=Factura,@FechaCompra=Fecha FROM dbo.vw_Iv_CompraLinea WHERE Origen=@Origen AND CompraId=@Compra;
 IF @Proveedor IS NULL THROW 51203,N'La compra no existe, no está aplicada o fue anulada.',1;
 IF @Fecha<@FechaCompra THROW 51203,N'La nota no puede ser anterior a la compra.',1;
 IF @Id<>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvNotaProveedor WHERE Id=@Id AND ISNULL(DocumentoId,0)=CASE WHEN @Origen=N'SIGAV' THEN @Compra ELSE 0 END AND ISNULL(HistoricoEntradaId,0)=CASE WHEN @Origen=N'Historico' THEN @Compra ELSE 0 END) THROW 51203,N'Conserva la compra original de la nota.',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@Items) WITH(LineaId int,Cantidad decimal(28,8),ValorUnitario decimal(28,8)) WHERE LineaId IS NULL OR Cantidad IS NULL OR Cantidad NOT BETWEEN 0.0001 AND 999999999 OR ROUND(Cantidad,4)<>Cantidad OR ValorUnitario IS NULL OR ValorUnitario NOT BETWEEN 0.000001 AND 999999999 OR ROUND(ValorUnitario,6)<>ValorUnitario) THROW 51203,N'Revisa las cantidades y los valores unitarios; ambos deben ser mayores que cero.',1;
 DECLARE @L TABLE(LineaId int PRIMARY KEY,Cantidad decimal(18,4),ValorUnitario decimal(18,6));
 IF EXISTS(SELECT 1 FROM OPENJSON(@Items) WITH(LineaId int) GROUP BY LineaId HAVING COUNT(*)>1) THROW 51203,N'No repitas un renglón de la compra.',1;
 INSERT @L SELECT LineaId,Cantidad,ValorUnitario FROM OPENJSON(@Items) WITH(LineaId int,Cantidad decimal(18,4),ValorUnitario decimal(18,6));
 IF EXISTS(SELECT 1 FROM @L l WHERE NOT EXISTS(SELECT 1 FROM dbo.vw_Iv_CompraLinea c WHERE c.Origen=@Origen AND c.CompraId=@Compra AND c.LineaId=l.LineaId)) THROW 51203,N'Cada renglón debe pertenecer a la compra seleccionada.',1;
 IF @Afecta=1 AND (SELECT COUNT(DISTINCT c.BodegaId) FROM @L l JOIN dbo.vw_Iv_CompraLinea c ON c.Origen=@Origen AND c.LineaId=l.LineaId)>1 THROW 51203,N'Para descontar existencias prepara una nota por cada bodega.',1;
 IF @Id=0
 BEGIN
  INSERT dbo.IvNotaProveedor(Tipo,MotivoId,ProveedorId,DocumentoId,HistoricoEntradaId,Factura,EstadoFactura,NumeroNota,Fecha,Observacion,AfectaExistencias,Impuestos,UsuarioId,Solicitud,Huella) VALUES(@Tipo,@Motivo,@Proveedor,CASE WHEN @Origen=N'SIGAV' THEN @Compra END,CASE WHEN @Origen=N'Historico' THEN @Compra END,@Factura,@EstadoFactura,@Numero,@Fecha,@Obs,@Afecta,@Impuestos,@UsuarioId,@Solicitud,@Huella);SET @Id=SCOPE_IDENTITY();
 END
 ELSE UPDATE dbo.IvNotaProveedor SET Tipo=@Tipo,MotivoId=@Motivo,EstadoFactura=@EstadoFactura,NumeroNota=@Numero,Fecha=@Fecha,Observacion=@Obs,AfectaExistencias=@Afecta,Impuestos=@Impuestos,Huella=@Huella WHERE Id=@Id;
 DELETE dbo.IvNotaProveedorDetalle WHERE NotaId=@Id;
 INSERT dbo.IvNotaProveedorDetalle(NotaId,DocumentoDetalleId,HistoricoDetalleId,ArticuloId,BodegaId,Lote,Vence,Cantidad,ValorUnitario,Valor) SELECT @Id,CASE WHEN @Origen=N'SIGAV' THEN l.LineaId END,CASE WHEN @Origen=N'Historico' THEN l.LineaId END,c.ArticuloId,c.BodegaId,c.Lote,c.Vence,l.Cantidad,l.ValorUnitario,CONVERT(decimal(24,6),l.Cantidad*l.ValorUnitario) FROM @L l JOIN dbo.vw_Iv_CompraLinea c ON c.Origen=@Origen AND c.LineaId=l.LineaId;
 EXEC dbo.usp_Iv_NotaValidar @Id;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'NotaProveedor',@Id,N'Guardar',(SELECT n.*,(SELECT d.* FROM dbo.IvNotaProveedorDetalle d WHERE d.NotaId=n.Id FOR JSON PATH) Items FROM dbo.IvNotaProveedor n WHERE n.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
-- Límites de la nota frente a la compra, contando devoluciones y notas ya aplicadas.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_NotaValidar @Id int
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Texto nvarchar(600);
 SELECT TOP(1) @Texto=CONCAT(N'La nota supera lo disponible de ',a.Nombre,CASE WHEN c.Lote<>N'-' THEN N' (lote '+c.Lote+N')' END,N': quedan ',FORMAT(c.Cantidad-c.CantidadUsada,N'0.####'),N' unidades por ',FORMAT(c.Valor-c.ValorUsado,N'#,##0.00',N'es-CO'),N' de esa compra.')
 FROM dbo.IvNotaProveedor n JOIN dbo.IvNotaProveedorDetalle d ON d.NotaId=n.Id JOIN dbo.vw_Iv_CompraLinea c ON c.Origen=CASE WHEN n.DocumentoId IS NULL THEN N'Historico' ELSE N'SIGAV' END AND c.LineaId=COALESCE(d.DocumentoDetalleId,d.HistoricoDetalleId) JOIN dbo.IvArticulo a ON a.Id=d.ArticuloId
 WHERE n.Id=@Id AND (d.Cantidad>c.Cantidad-CASE WHEN n.Tipo=N'Valor' THEN 0 ELSE c.CantidadUsada END OR d.Valor>c.Valor-c.ValorUsado+0.01) ORDER BY d.Id;
 IF @Texto IS NOT NULL THROW 51205,@Texto,1;
 IF EXISTS(SELECT 1 FROM dbo.vw_Iv_Nota WHERE Id=@Id AND Impuestos>Subtotal*0.5) THROW 51203,N'El impuesto de la nota no corresponde a su valor.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_NotaProcesar @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Confirmar' THEN N'Aprobar' ELSE N'Anular' END;
 BEGIN TRY
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.notas',@Permiso;
 IF @Accion IS NULL OR @Accion NOT IN(N'Confirmar',N'Anular',N'Revertir') THROW 51203,N'La operación de la nota no está permitida.',1;
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Estado nvarchar(20),@Fecha date,@Afecta bit,@Documento int,@Proveedor int,@Mov int,@MovVersion binary(8),@Bodega int;
 SELECT @Estado=Estado,@Fecha=Fecha,@Afecta=AfectaExistencias,@Documento=DocumentoId,@Proveedor=ProveedorId,@Mov=MovimientoId FROM dbo.IvNotaProveedor WHERE Id=@Id AND Version=@Version;
 IF @Estado IS NULL THROW 51204,N'La nota cambió o no existe. Recarga la página.',1;
 IF (@Accion IN(N'Confirmar',N'Anular') AND @Estado<>N'Borrador') OR (@Accion=N'Revertir' AND @Estado<>N'Aplicada') THROW 51203,N'El estado actual de la nota no permite esta operación.',1;
 IF @Accion<>N'Confirmar' AND LEN(ISNULL(LTRIM(RTRIM(@Motivo)),N''))<10 THROW 51203,N'Documenta el motivo con al menos diez caracteres.',1;
 IF @Accion<>N'Anular' EXEC dbo.usp_Iv_ExigirPeriodo @Fecha;
 IF @Accion=N'Confirmar'
 BEGIN
  EXEC dbo.usp_Iv_NotaValidar @Id;
  IF @Afecta=1
  BEGIN
   -- Compra propia: devolución ligada a su entrada. Compra del historial: ajuste de salida, porque su entrada no está en SIGAV.
   SELECT TOP(1) @Bodega=BodegaId FROM dbo.IvNotaProveedorDetalle WHERE NotaId=@Id;
   DECLARE @D nvarchar(max)=(SELECT CASE WHEN @Documento IS NULL THEN N'AjusteSalida' ELSE N'DevolucionProveedor' END Tipo,@Bodega BodegaId,CASE WHEN @Documento IS NOT NULL THEN @Proveedor END ProveedorId,@Documento ReferenciaId,@Fecha Fecha,CONCAT(N'NP-',@Id) Referencia,LEFT(CONCAT(N'Nota a proveedor #',@Id,N', factura ',Factura,N'. ',Observacion),500) Observacion FROM dbo.IvNotaProveedor WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
    @I nvarchar(max)=(SELECT ArticuloId,CASE WHEN Lote<>N'-' THEN Lote END Lote,CASE WHEN Vence<>CONVERT(date,'19000101') THEN Vence END Vence,SUM(Cantidad) Cantidad,0 Costo,MAX(DocumentoDetalleId) ReferenciaDetalleId FROM dbo.IvNotaProveedorDetalle WHERE NotaId=@Id GROUP BY ArticuloId,Lote,Vence FOR JSON PATH),@Envio uniqueidentifier=NEWID();
   SET @Mov=0;EXEC dbo.usp_Iv_GuardarDocumento @UsuarioId,@Mov OUTPUT,NULL,@D,@I,@Envio,1;
   SELECT @MovVersion=Version FROM dbo.IvDocumento WHERE Id=@Mov;
   -- La nota queda aplicada antes de mover existencias para que el renglón no se cuente dos veces.
   UPDATE dbo.IvNotaProveedor SET MovimientoId=@Mov,Estado=N'Aplicada',Aplicado=SYSDATETIMEOFFSET() WHERE Id=@Id;
   EXEC dbo.usp_Iv_ProcesarDocumento @UsuarioId,@Mov,@MovVersion,N'Confirmar',NULL,1;
  END
  ELSE UPDATE dbo.IvNotaProveedor SET Estado=N'Aplicada',Aplicado=SYSDATETIMEOFFSET() WHERE Id=@Id;
 END;
 IF @Accion=N'Anular' UPDATE dbo.IvNotaProveedor SET Estado=N'Anulada' WHERE Id=@Id;
 IF @Accion=N'Revertir'
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.IvNotaAplicacion WHERE NotaId=@Id AND Anulada=0) THROW 51203,N'La nota ya se usó. Anula primero sus aplicaciones.',1;
  IF @Mov IS NOT NULL
  BEGIN
   SELECT @MovVersion=Version FROM dbo.IvDocumento WHERE Id=@Mov;
   EXEC dbo.usp_Iv_ProcesarDocumento @UsuarioId,@Mov,@MovVersion,N'Revertir',@Motivo,1;
  END;
  UPDATE dbo.IvNotaProveedor SET Estado=N'Revertida' WHERE Id=@Id;
 END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'NotaProveedor',@Id,@Accion,(SELECT @Motivo Motivo,n.Estado,n.Total,n.MovimientoId FROM dbo.vw_Iv_Nota n WHERE n.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_NotaAplicar @UsuarioId int,@NotaId int,@Accion nvarchar(20)=N'Registrar',@Id int=0,@Tipo nvarchar(20)=NULL,@Fecha date=NULL,@Referencia nvarchar(100)=NULL,@Valor decimal(24,6)=NULL,@Observacion nvarchar(500)=NULL,@Solicitud uniqueidentifier=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Anular' THEN N'Anular' ELSE N'Aprobar' END;
 BEGIN TRY
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.notas',@Permiso;
 IF @Accion IS NULL OR @Accion NOT IN(N'Registrar',N'Anular') THROW 51203,N'La operación no está permitida.',1;
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Accion=N'Registrar'
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.IvNotaAplicacion WHERE Solicitud=@Solicitud AND NotaId=@NotaId) BEGIN COMMIT;SELECT @NotaId Id;RETURN;END;
  DECLARE @Saldo decimal(24,6),@FechaNota date;SELECT @Saldo=Saldo,@FechaNota=Fecha FROM dbo.vw_Iv_Nota WHERE Id=@NotaId AND Estado=N'Aplicada';
  IF @Saldo IS NULL THROW 51203,N'Solo se usa el saldo de una nota aplicada.',1;
  IF @Solicitud IS NULL OR @Tipo IS NULL OR @Tipo NOT IN(N'Factura',N'Reembolso',N'Reposicion') OR @Fecha IS NULL OR @Fecha>CONVERT(date,GETDATE()) OR @Fecha<@FechaNota OR NULLIF(LTRIM(RTRIM(@Referencia)),N'') IS NULL OR ISNULL(@Valor,0)<=0 THROW 51203,N'Indica cómo se usó la nota, la fecha desde su registro, el soporte y un valor mayor que cero.',1;
  IF @Valor>ROUND(@Saldo,2)+0.01 THROW 51205,N'El valor supera el saldo a favor de la nota.',1;
  -- El último peso de redondeo cierra la nota en cero.
  IF @Valor>@Saldo OR @Saldo-@Valor<0.01 SET @Valor=@Saldo;
  INSERT dbo.IvNotaAplicacion(NotaId,Tipo,Fecha,Referencia,Valor,Observacion,UsuarioId,Solicitud) VALUES(@NotaId,@Tipo,@Fecha,LTRIM(RTRIM(@Referencia)),@Valor,NULLIF(LTRIM(RTRIM(@Observacion)),N''),@UsuarioId,@Solicitud);SET @Id=SCOPE_IDENTITY();
 END
 ELSE
 BEGIN
  IF LEN(ISNULL(LTRIM(RTRIM(@Observacion)),N''))<10 THROW 51203,N'Documenta el motivo con al menos diez caracteres.',1;
  UPDATE dbo.IvNotaAplicacion SET Anulada=1,MotivoAnulacion=@Observacion WHERE Id=@Id AND NotaId=@NotaId AND Anulada=0;
  IF @@ROWCOUNT=0 THROW 51204,N'La aplicación ya estaba anulada o no existe.',1;
 END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'NotaProveedor',@NotaId,CASE WHEN @Accion=N'Registrar' THEN N'Usar saldo' ELSE N'Anular uso' END,(SELECT * FROM dbo.IvNotaAplicacion WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @NotaId Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_NotaConsultar @UsuarioId int,@Vista nvarchar(20),@Id int=NULL,@Origen nvarchar(20)=NULL,@Q nvarchar(150)=NULL,@Tipo nvarchar(20)=NULL,@Estado nvarchar(20)=NULL,@ProveedorId int=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;
 IF @Vista IS NULL OR @Vista NOT IN(N'Notas',N'Nota',N'Compras',N'Compra') THROW 51203,N'La consulta de notas no está permitida.',1;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.notas',N'Consultar';
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Estado=NULLIF(@Estado,N'');SET @Tipo=NULLIF(@Tipo,N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 DECLARE @Salto int=(@Pagina-1)*20,@SinFecha date='19000101';
 IF @Vista=N'Notas'
 BEGIN
  SELECT * INTO #N FROM dbo.vw_Iv_Nota WHERE (@Tipo IS NULL OR Tipo=@Tipo) AND (@Estado IS NULL OR Estado=@Estado OR @Estado=N'ConSaldo' AND Saldo>0) AND (@ProveedorId IS NULL OR ProveedorId=@ProveedorId) AND (@Desde IS NULL OR Fecha>=@Desde) AND (@Hasta IS NULL OR Fecha<=@Hasta) AND (@Q IS NULL OR CONVERT(nvarchar(20),Id)=@Q OR Factura LIKE N'%'+@Q+N'%' OR NumeroNota LIKE N'%'+@Q+N'%' OR Proveedor LIKE N'%'+@Q+N'%' OR Observacion LIKE N'%'+@Q+N'%');
  SELECT * FROM #N ORDER BY Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #N;
  SELECT COUNT(*) Notas,ISNULL(SUM(CASE WHEN Estado=N'Aplicada' THEN Total ELSE 0 END),0) Aplicado,ISNULL(SUM(Saldo),0) Saldo,ISNULL(SUM(CASE WHEN EstadoFactura=N'Pagada' THEN Saldo ELSE 0 END),0) SaldoPagadas,ISNULL(SUM(CASE WHEN Estado=N'Borrador' THEN 1 ELSE 0 END),0) Borradores FROM #N;RETURN;
 END;
 IF @Vista=N'Nota'
 BEGIN
  SELECT n.*,u.usuario Responsable,CASE WHEN n.DocumentoId IS NULL THEN N'Historico' ELSE N'SIGAV' END Origen,COALESCE(n.DocumentoId,n.HistoricoEntradaId) CompraId FROM dbo.vw_Iv_Nota n LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=n.UsuarioId WHERE n.Id=@Id;
  SELECT d.*,COALESCE(d.DocumentoDetalleId,d.HistoricoDetalleId) LineaId,a.Codigo,a.Nombre Articulo,b.Nombre Bodega,u.Nombre Unidad,CASE WHEN d.Vence=@SinFecha THEN NULL ELSE d.Vence END FechaVence FROM dbo.IvNotaProveedorDetalle d JOIN dbo.IvArticulo a ON a.Id=d.ArticuloId JOIN dbo.IvBodega b ON b.Id=d.BodegaId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId WHERE d.NotaId=@Id ORDER BY d.Id;
  SELECT a.*,u.usuario Usuario FROM dbo.IvNotaAplicacion a LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=a.UsuarioId WHERE a.NotaId=@Id ORDER BY a.Id;
  SELECT a.Operacion,a.Fecha,u.usuario Usuario FROM dbo.IvAuditoria a LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=a.UsuarioId WHERE a.Entidad=N'NotaProveedor' AND a.RegistroId=@Id ORDER BY a.Id;RETURN;
 END;
 IF @Vista=N'Compras'
 BEGIN
  SELECT c.Origen,c.CompraId,c.ProveedorId,p.Nombre Proveedor,c.Fecha,c.Factura,COUNT(*) Renglones,SUM(c.Valor) Valor,SUM(c.ValorUsado) Usado INTO #C FROM dbo.vw_Iv_CompraLinea c JOIN dbo.IvProveedor p ON p.Id=c.ProveedorId WHERE (@ProveedorId IS NULL OR c.ProveedorId=@ProveedorId) AND (@Desde IS NULL OR c.Fecha>=@Desde) AND (@Hasta IS NULL OR c.Fecha<=@Hasta) AND (@Q IS NULL OR c.Factura LIKE N'%'+@Q+N'%' OR p.Nombre LIKE N'%'+@Q+N'%' OR EXISTS(SELECT 1 FROM dbo.vw_Iv_CompraLinea x JOIN dbo.IvArticulo a ON a.Id=x.ArticuloId WHERE x.Origen=c.Origen AND x.CompraId=c.CompraId AND (x.Lote=@Q OR a.Codigo=@Q OR a.CodigoReferencia=@Q OR a.Nombre LIKE N'%'+@Q+N'%'))) GROUP BY c.Origen,c.CompraId,c.ProveedorId,p.Nombre,c.Fecha,c.Factura;
  SELECT * FROM #C ORDER BY Fecha DESC,CompraId DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #C;RETURN;
 END;
 -- Compra que respalda una nota, con lo que todavía se puede devolver o acreditar.
 SELECT TOP(1) c.Origen,c.CompraId,c.ProveedorId,p.Nombre Proveedor,c.Fecha,c.Factura,CASE WHEN c.Origen=N'SIGAV' THEN 1 ELSE 0 END Propia FROM dbo.vw_Iv_CompraLinea c JOIN dbo.IvProveedor p ON p.Id=c.ProveedorId WHERE c.Origen=@Origen AND c.CompraId=@Id;
 SELECT c.LineaId,c.ArticuloId,a.Codigo,a.Nombre Articulo,a.Fabricante,u.Nombre Unidad,c.BodegaId,b.Nombre Bodega,c.Lote,CASE WHEN c.Vence=@SinFecha THEN NULL ELSE c.Vence END FechaVence,c.Cantidad,c.Cantidad-c.CantidadUsada Disponible,CONVERT(decimal(18,6),c.Valor/c.Cantidad) Costo,c.Valor-c.ValorUsado ValorDisponible,ISNULL(s.Cantidad,0) Existencia FROM dbo.vw_Iv_CompraLinea c JOIN dbo.IvArticulo a ON a.Id=c.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvBodega b ON b.Id=c.BodegaId LEFT JOIN dbo.IvSaldo s ON s.BodegaId=c.BodegaId AND s.ArticuloId=c.ArticuloId AND s.Lote=c.Lote AND s.Vence=c.Vence WHERE c.Origen=@Origen AND c.CompraId=@Id ORDER BY c.LineaId;
END;
GO
-- Propone o crea los cupos de un mes para las bodegas que aún no lo tienen.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_PresupuestoPreparar @UsuarioId int,@Periodo date,@Base nvarchar(20)=N'Compras',@Meses int=3,@Ajuste decimal(9,2)=0,@Aplicar bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Aplicar=1 THEN N'Crear' ELSE N'Consultar' END;
 BEGIN TRY
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.presupuesto',@Permiso;
 IF @Periodo IS NULL OR DAY(@Periodo)<>1 OR @Base IS NULL OR @Base NOT IN(N'Compras',N'Anterior') OR @Meses IS NULL OR @Meses NOT BETWEEN 1 AND 12 OR @Ajuste IS NULL OR @Ajuste NOT BETWEEN -90 AND 200 THROW 51203,N'Selecciona el mes, la base, de 1 a 12 meses y un ajuste entre -90 % y 200 %.',1;
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 -- El promedio usa meses completos: termina antes del mes presupuestado y del último mes con compras incompletas.
 DECLARE @Fin date=DATEADD(day,-1,CASE WHEN @Periodo>DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1) THEN DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1) ELSE @Periodo END);
 DECLARE @Ini date=DATEADD(month,1-@Meses,DATEFROMPARTS(YEAR(@Fin),MONTH(@Fin),1));
 SELECT b.Id BodegaId,b.Nombre Bodega,CONVERT(decimal(24,6),CASE WHEN @Base=N'Anterior' THEN a.Monto ELSE c.Valor/@Meses END) Referencia INTO #B FROM dbo.IvBodega b
 OUTER APPLY(SELECT Monto FROM dbo.IvPresupuesto WHERE BodegaId=b.Id AND Periodo=DATEADD(month,-1,@Periodo))a
 OUTER APPLY(SELECT SUM(Valor-ValorUsado) Valor FROM dbo.vw_Iv_CompraLinea WHERE BodegaId=b.Id AND Fecha BETWEEN @Ini AND @Fin)c
 WHERE b.Activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.IvPresupuesto WHERE BodegaId=b.Id AND Periodo=@Periodo);
 DELETE #B WHERE ISNULL(Referencia,0)<=0;
 -- Se redondea hacia arriba al millar.
 SELECT *,CONVERT(decimal(24,6),CEILING(Referencia*(1+@Ajuste/100)/1000)*1000) Monto INTO #N FROM #B;
 IF @Aplicar=1
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM #N) THROW 51203,N'No hay bodegas con base para ese mes o ya todas tienen presupuesto.',1;
  DECLARE @Nuevos TABLE(Id int);
  INSERT dbo.IvPresupuesto(Periodo,BodegaId,Monto,Observacion) OUTPUT inserted.Id INTO @Nuevos SELECT @Periodo,BodegaId,Monto,CASE WHEN @Base=N'Anterior' THEN CONCAT(N'Cupo del mes anterior con ajuste de ',FORMAT(@Ajuste,N'0.##'),N' %.') ELSE CONCAT(N'Promedio de compras de ',@Meses,N' mes(es) hasta ',FORMAT(@Fin,N'yyyy-MM-dd'),N' con ajuste de ',FORMAT(@Ajuste,N'0.##'),N' %.') END FROM #N;
  IF EXISTS(SELECT 1 FROM dbo.vw_Iv_Presupuesto p JOIN @Nuevos n ON n.Id=p.Id WHERE p.Disponible<0) THROW 51207,N'Una bodega ya tiene compras del mes por encima del cupo propuesto. Asigna ese cupo de forma individual.',1;
  INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) SELECT @UsuarioId,N'Presupuesto',p.Id,N'Preparar',(SELECT p.Periodo,p.BodegaId,p.Monto,@Base Base,@Meses Meses,@Ajuste Ajuste FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.IvPresupuesto p JOIN @Nuevos n ON n.Id=p.Id;
 END;
 SELECT * FROM #N ORDER BY Monto DESC,Bodega;SELECT COUNT(*) Bodegas,ISNULL(SUM(Referencia),0) Referencia,ISNULL(SUM(Monto),0) Monto,@Ini Desde,@Fin Hasta FROM #N;
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
-- Indicadores y Pareto calculados con la copia de movimientos y el historial de compras. Mismos resultados que la versión propia.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_AnaliticaHistorica @Vista nvarchar(20),@Desde date,@Hasta date,@BodegaId int=NULL,@CategoriaId int=NULL,@Q nvarchar(150)=NULL,@Tipo nvarchar(20)=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Carga int,@Corte date,@SinFecha date='19000101';SELECT TOP(1) @Carga=Id,@Corte=CorteControl FROM dbo.IvCargaExistencia ORDER BY Capturado DESC,Id DESC;
 IF @Carga IS NULL THROW 51203,N'Aún no se ha cargado el historial de inventario.',1;
 IF @Hasta>@Corte SET @Hasta=@Corte;IF @Desde>@Hasta SET @Desde=DATEFROMPARTS(YEAR(@Hasta),MONTH(@Hasta),1);
 SELECT p.Id PosicionId,p.ArticuloId OrigenId,ra.RegistroId ArticuloId,rb.RegistroId BodegaId,p.Vence INTO #P FROM dbo.IvCopiaPosicion p JOIN dbo.IvCopiaArticulo c ON c.LoteId=@Carga AND c.Id=p.ArticuloId AND c.GrupoId IS NOT NULL AND c.FabricanteId IS NOT NULL JOIN dbo.IvReferenciaMaestro ra ON ra.Entidad=N'Articulo' AND ra.Clave=CONVERT(nvarchar(100),p.ArticuloId) JOIN dbo.IvReferenciaMaestro rb ON rb.Entidad=N'Bodega' AND rb.Clave=CONVERT(nvarchar(100),p.BodegaId) JOIN dbo.IvArticulo a ON a.Id=ra.RegistroId WHERE p.LoteId=@Carga AND (@BodegaId IS NULL OR rb.RegistroId=@BodegaId) AND (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId);
 CREATE UNIQUE CLUSTERED INDEX IX_P ON #P(PosicionId);
 -- Movimiento diario por artículo, valorado al costo promedio vigente ese día.
 SELECT p.OrigenId,p.ArticuloId,m.Fecha,m.Tipo,SUM(m.Entrada) Entrada,SUM(m.Salida) Salida INTO #D FROM #P p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId WHERE m.Fecha BETWEEN @Desde AND @Hasta AND m.Tipo IN(2,4,7,9,22,23) GROUP BY p.OrigenId,p.ArticuloId,m.Fecha,m.Tipo;
 SELECT d.*,CONVERT(decimal(24,6),(d.Salida-d.Entrada)*ISNULL(c.Costo,0)) Valor,CONVERT(decimal(24,6),(d.Salida+d.Entrada)*ISNULL(c.Costo,0)) Bruto INTO #V FROM #D d OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Carga AND ArticuloId=d.OrigenId AND Fecha<=d.Fecha ORDER BY Fecha DESC)c;
 SELECT p.PosicionId,p.OrigenId,p.ArticuloId,p.Vence,SUM(CASE WHEN m.Fecha<@Desde THEN m.Entrada-m.Salida ELSE 0 END) Inicial,SUM(m.Entrada-m.Salida) Final,MAX(CASE WHEN m.Tipo IN(2,23) THEN m.Fecha END) UltimaSalida,MIN(m.Fecha) Primera INTO #S FROM #P p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId WHERE m.Fecha<=@Hasta GROUP BY p.PosicionId,p.OrigenId,p.ArticuloId,p.Vence;
 SELECT x.OrigenId,ISNULL(i.Costo,0) Inicial,ISNULL(f.Costo,0) Final INTO #C FROM(SELECT DISTINCT OrigenId FROM #P)x OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Carga AND ArticuloId=x.OrigenId AND Fecha<@Desde ORDER BY Fecha DESC)i OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Carga AND ArticuloId=x.OrigenId AND Fecha<=@Hasta ORDER BY Fecha DESC)f;
 SELECT s.ArticuloId,SUM(CASE WHEN s.Inicial>0 THEN CONVERT(decimal(24,6),s.Inicial*c.Inicial) ELSE 0 END) Inicial,SUM(CASE WHEN s.Final>0 THEN CONVERT(decimal(24,6),s.Final*c.Final) ELSE 0 END) Final,SUM(CASE WHEN s.Final>0 AND s.Vence<>@SinFecha AND s.Vence<@Hasta THEN CONVERT(decimal(24,6),s.Final*c.Final) ELSE 0 END) Vencido,SUM(CASE WHEN s.Final>0 AND (s.Vence=@SinFecha OR s.Vence>=@Hasta) THEN s.Final ELSE 0 END) Utilizable,MAX(s.UltimaSalida) UltimaSalida,MIN(s.Primera) Primera INTO #X FROM #S s JOIN #C c ON c.OrigenId=s.OrigenId GROUP BY s.ArticuloId;
 SELECT l.ArticuloId,h.ProveedorId,h.Fecha,l.Valor INTO #E FROM dbo.IvHistoricoEntrada h JOIN dbo.IvHistoricoEntradaDetalle l ON l.EntradaId=h.Id JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE h.Anulada=0 AND h.Fecha BETWEEN @Desde AND @Hasta AND (@BodegaId IS NULL OR l.BodegaId=@BodegaId) AND (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId);
 SELECT l.ArticuloId,h.ProveedorId,d.Fecha,x.Valor INTO #R FROM dbo.IvHistoricoDevolucion d JOIN dbo.IvHistoricoDevolucionDetalle x ON x.DevolucionId=d.Id JOIN dbo.IvHistoricoEntradaDetalle l ON l.Id=x.LineaId JOIN dbo.IvHistoricoEntrada h ON h.Id=d.EntradaId JOIN dbo.IvArticulo a ON a.Id=l.ArticuloId WHERE d.Anulada=0 AND d.Fecha BETWEEN @Desde AND @Hasta AND (@BodegaId IS NULL OR l.BodegaId=@BodegaId) AND (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId);
 IF @Vista=N'Indicadores'
 BEGIN
  DECLARE @Inicial decimal(24,6)=(SELECT ISNULL(SUM(Inicial),0) FROM #X),@Final decimal(24,6)=(SELECT ISNULL(SUM(Final),0) FROM #X),@Consumo decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #V WHERE Tipo IN(2,4,23)),@Devuelto decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #R),@Recibido decimal(24,6)=(SELECT ISNULL(SUM(Valor),0) FROM #E);
  DECLARE @Promedio decimal(24,6)=(@Inicial+@Final)/2;
  SELECT @Inicial Inicial,@Final Final,@Promedio Promedio,@Consumo Consumo,@Recibido-@Devuelto Compras,CASE WHEN @Promedio>0 AND @Consumo>0 THEN CONVERT(decimal(18,4),@Consumo/@Promedio) END Rotacion,CASE WHEN @Consumo>0 AND @Promedio>0 THEN CONVERT(decimal(18,2),@Promedio/@Consumo*(DATEDIFF(day,@Desde,@Hasta)+1)) END DiasInventario,(SELECT COUNT(*) FROM #X x JOIN dbo.IvArticulo a ON a.Id=x.ArticuloId AND a.Activo=1 WHERE x.Utilizable>0) ArticulosDisponibles,(SELECT COUNT(*) FROM dbo.IvArticulo WHERE Activo=1 AND (@CategoriaId IS NULL OR CategoriaId=@CategoriaId)) ArticulosActivos,(SELECT ISNULL(SUM(Vencido),0) FROM #X) ValorVencido,(SELECT COUNT(*) FROM #D) Movimientos;
  SELECT Mes,SUM(Compras) Compras,SUM(Consumo) Consumo FROM(SELECT DATEFROMPARTS(YEAR(Fecha),MONTH(Fecha),1) Mes,Valor Compras,0 Consumo FROM #E UNION ALL SELECT DATEFROMPARTS(YEAR(Fecha),MONTH(Fecha),1),-Valor,0 FROM #R UNION ALL SELECT DATEFROMPARTS(YEAR(Fecha),MONTH(Fecha),1),0,Valor FROM #V WHERE Tipo IN(2,4,23))z GROUP BY Mes ORDER BY Mes;
  SELECT COUNT(*) Ordenes,ISNULL(SUM(CASE WHEN Estado=N'Completa' THEN 1 ELSE 0 END),0) Completas FROM dbo.IvHistoricoOrden WHERE Estado IN(N'Aprobada',N'Parcial',N'Completa') AND Fecha BETWEEN @Desde AND @Hasta;
  SELECT ISNULL(SUM(Monto),0) Monto,ISNULL(SUM(Comprometido),0) Comprometido,ISNULL(SUM(Ejecutado),0) Ejecutado,ISNULL(SUM(Disponible),0) Disponible,COUNT(*) Presupuestos FROM dbo.vw_Iv_Presupuesto WHERE Periodo BETWEEN DATEFROMPARTS(YEAR(@Desde),MONTH(@Desde),1) AND @Hasta AND (@BodegaId IS NULL OR BodegaId=@BodegaId);
  SELECT (SELECT COUNT(DISTINCT v.ArticuloId) FROM #V v JOIN dbo.IvArticulo a ON a.Id=v.ArticuloId AND a.Activo=1 LEFT JOIN #X x ON x.ArticuloId=v.ArticuloId WHERE v.Tipo IN(2,23) AND ISNULL(x.Utilizable,0)<=0) Agotados,(SELECT COUNT(DISTINCT ArticuloId) FROM #V WHERE Tipo IN(2,23)) ArticulosConsumidos,(SELECT ISNULL(SUM(Final),0) FROM #X WHERE Primera<=DATEADD(day,-90,@Hasta) AND (UltimaSalida IS NULL OR UltimaSalida<=DATEADD(day,-90,@Hasta))) ValorDetenido,(SELECT ISNULL(SUM(Bruto),0) FROM #V WHERE Tipo IN(7,9,22)) Ajustes,@Devuelto Devuelto,CASE WHEN @Recibido>0 THEN CONVERT(decimal(9,2),@Devuelto/@Recibido*100) END PorcentajeDevuelto,(SELECT CONVERT(decimal(9,1),AVG(CONVERT(decimal(9,2),DATEDIFF(day,o.Fecha,r.Fecha)))) FROM dbo.IvHistoricoOrden o CROSS APPLY(SELECT MIN(Fecha) Fecha FROM dbo.IvHistoricoEntrada WHERE OrdenId=o.Id AND Anulada=0)r WHERE o.Fecha BETWEEN @Desde AND @Hasta AND DATEDIFF(day,o.Fecha,r.Fecha) BETWEEN 0 AND 180) DiasEntrega,CONVERT(nvarchar(20),N'Historico') Origen,@Desde Desde,@Hasta Hasta;
  SELECT TOP(10) p.Id,p.Nombre,SUM(z.Valor) Valor,CONVERT(decimal(9,2),SUM(z.Valor)*100/NULLIF(@Recibido-@Devuelto,0)) Participacion FROM(SELECT ProveedorId,Valor FROM #E UNION ALL SELECT ProveedorId,-Valor FROM #R)z JOIN dbo.IvProveedor p ON p.Id=z.ProveedorId GROUP BY p.Id,p.Nombre HAVING SUM(z.Valor)>0 ORDER BY SUM(z.Valor) DESC;
  RETURN;
 END;
 SELECT a.Id,a.Codigo,a.CodigoReferencia,a.Nombre,a.Fabricante,c.Nombre Categoria,CONVERT(decimal(24,6),CASE @Tipo WHEN N'Existencias' THEN ISNULL(x.Final,0) WHEN N'Compras' THEN ISNULL(e.Valor,0)-ISNULL(r.Valor,0) ELSE ISNULL(v.Valor,0) END) Costo INTO #Base FROM dbo.IvArticulo a JOIN dbo.IvCatalogo c ON c.Id=a.CategoriaId LEFT JOIN #X x ON x.ArticuloId=a.Id LEFT JOIN(SELECT ArticuloId,SUM(Valor) Valor FROM #E GROUP BY ArticuloId)e ON e.ArticuloId=a.Id LEFT JOIN(SELECT ArticuloId,SUM(Valor) Valor FROM #R GROUP BY ArticuloId)r ON r.ArticuloId=a.Id LEFT JOIN(SELECT ArticuloId,SUM(Valor) Valor FROM #V WHERE Tipo IN(2,4,23) GROUP BY ArticuloId)v ON v.ArticuloId=a.Id WHERE (@CategoriaId IS NULL OR a.CategoriaId=@CategoriaId) AND (@Q IS NULL OR a.Codigo LIKE N'%'+@Q+N'%' OR a.CodigoReferencia=@Q OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Fabricante LIKE N'%'+@Q+N'%');
 EXEC dbo.usp_Iv_Pareto @Pagina,N'Historico',@Desde,@Hasta;
END;
GO
-- Clasificación ABC sobre la tabla #Base preparada por quien la llama. Una sola regla para ambos orígenes.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Pareto @Pagina int,@Origen nvarchar(20),@Desde date,@Hasta date
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Salto int=(@Pagina-1)*20;
 SELECT *,SUM(Costo) OVER(ORDER BY Costo DESC,Id ROWS UNBOUNDED PRECEDING) Acumulado,SUM(Costo) OVER() TotalCosto,ROW_NUMBER() OVER(ORDER BY Costo DESC,Id) Posicion INTO #Ordenado FROM #Base WHERE Costo>0;
 SELECT *,CONVERT(decimal(9,4),Costo/NULLIF(TotalCosto,0)*100) Porcentaje,CONVERT(decimal(9,4),Acumulado/NULLIF(TotalCosto,0)*100) PorcentajeAcumulado,CASE WHEN (Acumulado-Costo)/NULLIF(TotalCosto,0)<0.8 THEN N'A' WHEN (Acumulado-Costo)/NULLIF(TotalCosto,0)<0.95 THEN N'B' ELSE N'C' END ClaseABC INTO #Pareto FROM #Ordenado;
 SELECT * FROM #Pareto ORDER BY Posicion OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #Pareto;SELECT ISNULL(SUM(Costo),0) TotalCosto,COUNT(*) Articulos,SUM(CASE WHEN ClaseABC=N'A' THEN 1 ELSE 0 END) ClaseA,SUM(CASE WHEN ClaseABC=N'B' THEN 1 ELSE 0 END) ClaseB,SUM(CASE WHEN ClaseABC=N'C' THEN 1 ELSE 0 END) ClaseC,(SELECT ISNULL(SUM(Costo),0) FROM #Base WHERE Costo<0) NetoNegativo FROM #Pareto;SELECT TOP(12) * FROM #Pareto ORDER BY Posicion;
 SELECT ClaseABC Clase,COUNT(*) Articulos,SUM(Costo) Costo,CONVERT(decimal(9,2),SUM(Costo)*100/NULLIF(MAX(TotalCosto),0)) Participacion FROM #Pareto GROUP BY ClaseABC ORDER BY ClaseABC;
 SELECT @Origen Origen,@Desde Desde,@Hasta Hasta;
END;
GO
