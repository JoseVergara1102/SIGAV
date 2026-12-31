-- Copia local para consulta. No accede a bases de origen ni modifica saldos operativos.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'Esta actualización pertenece a SigavInventario.',1;
IF OBJECT_ID(N'dbo.IvCargaExistencia') IS NULL
BEGIN
 CREATE TABLE dbo.IvCargaExistencia(Id int IDENTITY PRIMARY KEY,Huella char(64) NOT NULL UNIQUE,Capturado datetimeoffset NOT NULL,Cargado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),CorteControl date NOT NULL,Filas int NOT NULL,TotalControl decimal(28,4) NOT NULL,PosicionesControl int NOT NULL,UsuarioId int NOT NULL);
 CREATE TABLE dbo.IvCopiaUnidad(LoteId int NOT NULL REFERENCES dbo.IvCargaExistencia(Id),Id int NOT NULL,Codigo nvarchar(80) NOT NULL,Nombre nvarchar(1000) NOT NULL,PRIMARY KEY(LoteId,Id));
 CREATE TABLE dbo.IvCopiaArticulo(LoteId int NOT NULL REFERENCES dbo.IvCargaExistencia(Id),Id int NOT NULL,Codigo nvarchar(80) NOT NULL,Nombre nvarchar(1000) NOT NULL,GrupoId int NULL,Grupo nvarchar(1000) NULL,FabricanteId int NULL,Fabricante nvarchar(1000) NULL,Activo bit NOT NULL,PRIMARY KEY(LoteId,Id));
 CREATE TABLE dbo.IvCopiaBodega(LoteId int NOT NULL REFERENCES dbo.IvCargaExistencia(Id),Id int NOT NULL,Codigo nvarchar(80) NOT NULL,Nombre nvarchar(1000) NOT NULL,UnidadId int NULL,PRIMARY KEY(LoteId,Id));
 CREATE TABLE dbo.IvCopiaUbicacion(LoteId int NOT NULL REFERENCES dbo.IvCargaExistencia(Id),Id int NOT NULL,Codigo nvarchar(80) NULL,Nombre nvarchar(1000) NOT NULL,BodegaId int NULL,PRIMARY KEY(LoteId,Id));
 CREATE TABLE dbo.IvCopiaExistencia(LoteId int NOT NULL REFERENCES dbo.IvCargaExistencia(Id),Id int NOT NULL,Periodo varchar(6) NOT NULL,Fecha date NOT NULL,UnidadId int NOT NULL,ArticuloId int NOT NULL,BodegaId int NOT NULL,UbicacionId int NULL,Lote nvarchar(50) NULL,Vence date NULL,Cantidad decimal(18,4) NOT NULL,PRIMARY KEY(LoteId,Id));
 CREATE INDEX IX_IvCopiaExistencia_Consulta ON dbo.IvCopiaExistencia(LoteId,UnidadId,Fecha,ArticuloId,BodegaId) INCLUDE(UbicacionId,Lote,Vence,Cantidad);
END;
-- IvCopiaExistencia conserva el neto de cada mes en una fila fechada con su primer movimiento: es el control de la carga.
-- El saldo a una fecha se calcula con IvCopiaMovimiento (entradas menos salidas, con su fecha real).
IF OBJECT_ID(N'dbo.IvCopiaMovimiento') IS NULL
BEGIN
 CREATE TABLE dbo.IvCopiaTipo(Tipo tinyint NOT NULL PRIMARY KEY,Nombre nvarchar(80) NOT NULL,Orden tinyint NOT NULL);
 INSERT dbo.IvCopiaTipo(Tipo,Nombre,Orden) VALUES
 (8,N'Saldo inicial',1),(1,N'Entrada de compra',2),(10,N'Entrada en consignación',3),(4,N'Devolución de consumo',4),(5,N'Traslado recibido',5),(11,N'Entrada por préstamo',6),(14,N'Devolución de préstamo entregado',7),(15,N'Traslado entre artículos: entrada',8),(17,N'Rectificación de lote: entrada',9),
 (7,N'Ajuste de inventario',10),(9,N'Toma física',11),(22,N'Conteo físico',12),
 (2,N'Salida de consumo',13),(23,N'Venta',14),(3,N'Devolución a proveedor',15),(6,N'Traslado enviado',16),(12,N'Salida por préstamo',17),(13,N'Devolución de préstamo recibido',18),(16,N'Traslado entre artículos: salida',19),(18,N'Rectificación de lote: salida',20),
 (99,N'Conciliación con el saldo mensual',21);
 CREATE TABLE dbo.IvCopiaPosicion(LoteId int NOT NULL REFERENCES dbo.IvCargaExistencia(Id),Id int NOT NULL,UnidadId int NOT NULL,ArticuloId int NOT NULL,BodegaId int NOT NULL,UbicacionId int NULL,Lote nvarchar(50) NOT NULL,Vence date NOT NULL,PRIMARY KEY(LoteId,Id));
 CREATE INDEX IX_IvCopiaPosicion_Articulo ON dbo.IvCopiaPosicion(LoteId,ArticuloId,BodegaId);
 CREATE TABLE dbo.IvCopiaMovimiento(LoteId int NOT NULL,PosicionId int NOT NULL,Fecha date NOT NULL,Tipo tinyint NOT NULL REFERENCES dbo.IvCopiaTipo(Tipo),Entrada decimal(18,4) NOT NULL CHECK(Entrada>=0),Salida decimal(18,4) NOT NULL CHECK(Salida>=0),Documentos int NOT NULL,PRIMARY KEY(LoteId,PosicionId,Fecha,Tipo),FOREIGN KEY(LoteId,PosicionId) REFERENCES dbo.IvCopiaPosicion(LoteId,Id),CHECK(Entrada>0 OR Salida>0));
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ImportarExistencias @UsuarioId int,@Paquete nvarchar(max),@Huella char(64),@Aplicar bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.catalogos',N'Crear';
 IF ISJSON(@Paquete)<>1 OR ISNULL(JSON_VALUE(@Paquete,'$.Formato'),N'')<>N'2' OR ISNULL(JSON_VALUE(@Paquete,'$.Origen'),N'')<>N'EXISTENCIAS_OPERATIVAS'
  THROW 51203,N'Paquete de existencias inválido: se requiere el formato 2, que incluye los movimientos.',1;
 -- Los controles están al final del paquete: se extraen una vez para no recorrerlo en cada lectura.
 DECLARE @Recuento nvarchar(max)=JSON_QUERY(@Paquete,'$.Recuento'),@Control nvarchar(max)=JSON_QUERY(@Paquete,'$.Control');
 DECLARE @Capturado datetimeoffset=TRY_CONVERT(datetimeoffset,JSON_VALUE(@Paquete,'$.Capturado')),@Corte date=TRY_CONVERT(date,JSON_VALUE(@Paquete,'$.Corte')),
 @Filas int=TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Existencias')),@Cantidad decimal(28,4)=TRY_CONVERT(decimal(28,4),JSON_VALUE(@Control,'$.Cantidad')),@Posiciones int=TRY_CONVERT(int,JSON_VALUE(@Control,'$.Posiciones'));
 IF @Capturado IS NULL OR @Corte IS NULL OR @Filas IS NULL OR @Filas NOT BETWEEN 1 AND 1000000 OR @Cantidad IS NULL OR @Posiciones IS NULL OR @Capturado>DATEADD(minute,5,SYSDATETIMEOFFSET()) OR @Corte>CONVERT(date,SWITCHOFFSET(@Capturado,'-05:00')) OR LEN(@Huella)<>64
  THROW 51203,N'Revisa fecha, recuentos y controles del paquete.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @Cerrojo int;EXEC @Cerrojo=sys.sp_getapplock @Resource=N'SigavInventario.CargaExistencias',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=10000;
  IF @Cerrojo<0 THROW 51203,N'Hay otra carga de existencias en curso.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvCargaExistencia WHERE Huella=@Huella)
  BEGIN
   SELECT Id,Filas,TotalControl Cantidad,PosicionesControl Posiciones,CONVERT(bit,1) Reutilizado FROM dbo.IvCargaExistencia WHERE Huella=@Huella;
   COMMIT;RETURN;
  END;
  IF EXISTS(SELECT 1 FROM dbo.IvCargaExistencia WHERE Capturado>@Capturado) THROW 51203,N'La copia es anterior a la última carga publicada.',1;
  INSERT dbo.IvCargaExistencia(Huella,Capturado,CorteControl,Filas,TotalControl,PosicionesControl,UsuarioId) VALUES(@Huella,@Capturado,@Corte,@Filas,@Cantidad,@Posiciones,@UsuarioId);
  DECLARE @Id int=SCOPE_IDENTITY();
  INSERT dbo.IvCopiaUnidad SELECT @Id,Id,Codigo,Nombre FROM OPENJSON(@Paquete,'$.Unidades') WITH(Id int,Codigo nvarchar(80),Nombre nvarchar(1000));
  INSERT dbo.IvCopiaArticulo SELECT @Id,Id,Codigo,Nombre,GrupoId,Grupo,FabricanteId,Fabricante,Activo FROM OPENJSON(@Paquete,'$.Articulos') WITH(Id int,Codigo nvarchar(80),Nombre nvarchar(1000),GrupoId int,Grupo nvarchar(1000),FabricanteId int,Fabricante nvarchar(1000),Activo bit);
  INSERT dbo.IvCopiaBodega SELECT @Id,Id,Codigo,Nombre,UnidadId FROM OPENJSON(@Paquete,'$.Bodegas') WITH(Id int,Codigo nvarchar(80),Nombre nvarchar(1000),UnidadId int);
  INSERT dbo.IvCopiaUbicacion SELECT @Id,Id,Codigo,Nombre,BodegaId FROM OPENJSON(@Paquete,'$.Ubicaciones') WITH(Id int,Codigo nvarchar(80),Nombre nvarchar(1000),BodegaId int);
  INSERT dbo.IvCopiaExistencia SELECT @Id,Id,Periodo,Fecha,UnidadId,ArticuloId,BodegaId,UbicacionId,Lote,Vence,Cantidad FROM OPENJSON(@Paquete,'$.Existencias') WITH(Id int,Periodo varchar(6),Fecha date,UnidadId int,ArticuloId int,BodegaId int,UbicacionId int,Lote nvarchar(50),Vence date,Cantidad decimal(18,4));
  INSERT dbo.IvCopiaPosicion SELECT @Id,Id,UnidadId,ArticuloId,BodegaId,UbicacionId,ISNULL(Lote,N''),ISNULL(Vence,'19000101') FROM OPENJSON(@Paquete,'$.Posiciones') WITH(Id int,UnidadId int,ArticuloId int,BodegaId int,UbicacionId int,Lote nvarchar(50),Vence date);
  -- Cada movimiento: [posición, fecha, tipo, entrada, salida, documentos].
  INSERT dbo.IvCopiaMovimiento WITH(TABLOCK) SELECT @Id,PosicionId,Fecha,Tipo,Entrada,Salida,Documentos FROM OPENJSON(@Paquete,'$.Movimientos') WITH(PosicionId int '$[0]',Fecha date '$[1]',Tipo tinyint '$[2]',Entrada decimal(18,4) '$[3]',Salida decimal(18,4) '$[4]',Documentos int '$[5]');
  IF (SELECT COUNT(*) FROM dbo.IvCopiaExistencia WHERE LoteId=@Id)<>@Filas
   OR (SELECT COUNT(*) FROM dbo.IvCopiaArticulo WHERE LoteId=@Id)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Articulos')),-1)
   OR (SELECT COUNT(*) FROM dbo.IvCopiaBodega WHERE LoteId=@Id)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Bodegas')),-1)
   OR (SELECT COUNT(*) FROM dbo.IvCopiaUbicacion WHERE LoteId=@Id)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Ubicaciones')),-1)
   OR (SELECT COUNT(*) FROM dbo.IvCopiaUnidad WHERE LoteId=@Id)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Unidades')),-1)
   OR (SELECT COUNT(*) FROM dbo.IvCopiaPosicion WHERE LoteId=@Id)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Posiciones')),-1)
   OR (SELECT COUNT(*) FROM dbo.IvCopiaMovimiento WHERE LoteId=@Id)<>ISNULL(TRY_CONVERT(int,JSON_VALUE(@Recuento,'$.Movimientos')),-1)
   THROW 51203,N'La carga está incompleta: los recuentos no coinciden.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvCopiaMovimiento WHERE LoteId=@Id AND Fecha>CONVERT(date,SWITCHOFFSET(@Capturado,'-05:00'))) THROW 51203,N'Hay movimientos posteriores a la captura.',1;
  -- Control mensual: en cada posición, entradas menos salidas del mes debe ser igual a su neto mensual de origen.
  IF EXISTS(SELECT 1 FROM(
    SELECT YEAR(m.Fecha)*100+MONTH(m.Fecha) Mes,p.UnidadId,p.ArticuloId,p.BodegaId,ISNULL(p.UbicacionId,0) UbicacionId,p.Lote,p.Vence,m.Entrada-m.Salida Neto FROM dbo.IvCopiaMovimiento m JOIN dbo.IvCopiaPosicion p ON p.LoteId=m.LoteId AND p.Id=m.PosicionId WHERE m.LoteId=@Id
    UNION ALL SELECT CONVERT(int,e.Periodo),e.UnidadId,e.ArticuloId,e.BodegaId,ISNULL(e.UbicacionId,0),ISNULL(e.Lote,N''),ISNULL(e.Vence,'19000101'),-e.Cantidad FROM dbo.IvCopiaExistencia e WHERE e.LoteId=@Id
   )x GROUP BY Mes,UnidadId,ArticuloId,BodegaId,UbicacionId,Lote,Vence HAVING SUM(Neto)<>0)
   THROW 51203,N'Los movimientos no concilian con los saldos mensuales del origen. Se conserva la carga anterior.',1;
  DECLARE @Real decimal(28,4),@FilasReales int;
  ;WITH Saldos AS(SELECT m.PosicionId,SUM(m.Entrada-m.Salida) Cantidad FROM dbo.IvCopiaMovimiento m WHERE m.LoteId=@Id AND m.Fecha<=@Corte GROUP BY m.PosicionId)
  SELECT @Real=ISNULL(SUM(s.Cantidad),0),@FilasReales=COUNT(*) FROM Saldos s JOIN dbo.IvCopiaPosicion p ON p.LoteId=@Id AND p.Id=s.PosicionId JOIN dbo.IvCopiaUnidad un ON un.LoteId=@Id AND un.Id=p.UnidadId JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Id AND a.Id=p.ArticuloId JOIN dbo.IvCopiaBodega b ON b.LoteId=@Id AND b.Id=p.BodegaId WHERE s.Cantidad>0 AND a.GrupoId IS NOT NULL AND a.FabricanteId IS NOT NULL;
  IF @Real<>@Cantidad OR @FilasReales<>@Posiciones THROW 51203,N'La copia no concilia con el total y las posiciones del origen. Se conserva la carga anterior.',1;
  INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'CopiaExistencias',@Id,N'Importar',CONCAT(N'Captura ',CONVERT(nvarchar(40),@Capturado),N'; filas ',@Filas,N'; posiciones ',@Posiciones,N'; existencia ',@Cantidad,N'; huella ',@Huella));
  IF @Aplicar=1 COMMIT;ELSE ROLLBACK;
  SELECT @Id Id,@Filas Filas,@Cantidad Cantidad,@Posiciones Posiciones,CONVERT(bit,0) Reutilizado;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ExistenciasImportadas
 @UsuarioId int,@Vista nvarchar(20)=N'Existencias',@UnidadId int=NULL,@ArticuloId int=NULL,@BodegaId int=NULL,@UbicacionId int=NULL,@GrupoId int=NULL,@FabricanteId int=NULL,@Q nvarchar(150)=NULL,@Lote nvarchar(50)=NULL,@Vence date=NULL,@Corte date=NULL,@Estado nvarchar(20)=NULL,@Orden nvarchar(20)=N'articulo',@Pagina int=1,@Exportar bit=0,@Desde date=NULL,@PosicionId int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.existencias',@Accion;
 IF @Vista NOT IN(N'Opciones',N'Existencias',N'Kardex') OR @Vista IS NULL THROW 51203,N'Consulta de existencias inválida.',1;
 DECLARE @Carga int,@Capturado datetimeoffset;
 SELECT TOP(1) @Carga=Id,@Capturado=Capturado FROM dbo.IvCargaExistencia ORDER BY Capturado DESC,Id DESC;
 IF @Vista=N'Opciones'
 BEGIN
  SELECT Id,Capturado,Cargado,CorteControl,Filas,TotalControl,PosicionesControl FROM dbo.IvCargaExistencia WHERE Id=@Carga;
  SELECT Id,Codigo,Nombre FROM dbo.IvCopiaUnidad WHERE LoteId=@Carga ORDER BY Nombre;
  SELECT Id,Codigo,Nombre,UnidadId FROM dbo.IvCopiaBodega WHERE LoteId=@Carga ORDER BY Nombre;
  SELECT Id,Codigo,Nombre,BodegaId FROM dbo.IvCopiaUbicacion WHERE LoteId=@Carga ORDER BY Nombre;
  SELECT DISTINCT GrupoId Id,Grupo Nombre FROM dbo.IvCopiaArticulo WHERE LoteId=@Carga AND GrupoId IS NOT NULL ORDER BY Grupo;
  SELECT DISTINCT FabricanteId Id,Fabricante Nombre FROM dbo.IvCopiaArticulo WHERE LoteId=@Carga AND FabricanteId IS NOT NULL ORDER BY Fabricante;
  RETURN;
 END;
 IF @Carga IS NULL THROW 51203,N'Aún no se ha cargado una copia de existencias en SigavInventario.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvCopiaMovimiento WHERE LoteId=@Carga) THROW 51203,N'La carga vigente no incluye movimientos. Genera e importa nuevamente el paquete de existencias.',1;
 DECLARE @FechaCaptura date=CONVERT(date,SWITCHOFFSET(@Capturado,'-05:00'));
 SET @Corte=ISNULL(@Corte,@FechaCaptura);
 IF @Corte>@FechaCaptura OR @Corte<'19000101' OR @Corte>'21001231' THROW 51203,N'El corte debe estar entre 1900 y la fecha de captura de la copia.',1;
 SET @Desde=ISNULL(@Desde,DATEFROMPARTS(YEAR(@Corte),MONTH(@Corte),1));
 IF @Desde>@Corte OR @Desde<'19000101' THROW 51203,N'La fecha inicial no puede ser posterior al corte.',1;
 IF @Vista=N'Kardex'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvCopiaPosicion WHERE LoteId=@Carga AND Id=@PosicionId) THROW 51203,N'La posición de inventario no existe en la carga vigente.',1;
  DECLARE @Inicial decimal(28,4)=(SELECT ISNULL(SUM(Entrada-Salida),0) FROM dbo.IvCopiaMovimiento WHERE LoteId=@Carga AND PosicionId=@PosicionId AND Fecha<@Desde);
  SELECT p.Id PosicionId,a.Codigo,a.Nombre Articulo,a.Fabricante,b.Codigo CodigoBodega,b.Nombre Bodega,p.Lote,NULLIF(p.Vence,CONVERT(date,'19000101')) Vencimiento,@Inicial SaldoInicial,ISNULL(x.Entradas,0) Entradas,ISNULL(x.Salidas,0) Salidas,@Inicial+ISNULL(x.Entradas,0)-ISNULL(x.Salidas,0) Cantidad,@Desde Desde,@Corte Corte
  FROM dbo.IvCopiaPosicion p JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=p.ArticuloId JOIN dbo.IvCopiaBodega b ON b.LoteId=@Carga AND b.Id=p.BodegaId
  OUTER APPLY(SELECT SUM(Entrada) Entradas,SUM(Salida) Salidas FROM dbo.IvCopiaMovimiento WHERE LoteId=@Carga AND PosicionId=p.Id AND Fecha BETWEEN @Desde AND @Corte)x WHERE p.LoteId=@Carga AND p.Id=@PosicionId;
  SELECT m.Fecha,t.Nombre Tipo,m.Documentos,m.Entrada,m.Salida,@Inicial+SUM(m.Entrada-m.Salida) OVER(ORDER BY m.Fecha,t.Orden ROWS UNBOUNDED PRECEDING) Saldo
  FROM dbo.IvCopiaMovimiento m JOIN dbo.IvCopiaTipo t ON t.Tipo=m.Tipo WHERE m.LoteId=@Carga AND m.PosicionId=@PosicionId AND m.Fecha BETWEEN @Desde AND @Corte ORDER BY m.Fecha,t.Orden;
  RETURN;
 END;
 IF @Orden NOT IN(N'articulo',N'codigo',N'bodega',N'vencimiento',N'cantidad') OR @Orden IS NULL OR ISNULL(@Estado,N'') NOT IN(N'',N'vencido',N'vence') THROW 51203,N'Revisa los filtros y el orden de consulta.',1;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Lote=NULLIF(LTRIM(RTRIM(@Lote)),N'');
 IF @UnidadId IS NULL AND (SELECT COUNT(*) FROM dbo.IvCopiaUnidad WHERE LoteId=@Carga)=1 SELECT @UnidadId=Id FROM dbo.IvCopiaUnidad WHERE LoteId=@Carga;
 DECLARE @Patron nvarchar(310)=N'%'+REPLACE(REPLACE(REPLACE(REPLACE(@Q,N'\',N'\\'),N'%',N'\%'),N'_',N'\_'),N'[',N'\[')+N'%';
 DECLARE @Tam int=CASE WHEN @Exportar=1 THEN 50000 ELSE 20 END;
 SET @Pagina=CASE WHEN @Pagina<1 OR @Exportar=1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 -- Existencia = saldo inicial + entradas - salidas. Se conservan las posiciones con saldo positivo al corte.
 SELECT p.Id PosicionId,p.UnidadId,p.ArticuloId,p.BodegaId,p.UbicacionId,p.Lote,p.Vence,s.SaldoInicial,s.Entradas,s.Salidas,s.Cantidad,a.Codigo,a.Nombre Articulo,a.Grupo,a.GrupoId,a.Fabricante,a.FabricanteId,b.Codigo CodigoBodega,b.Nombre Bodega,u.Nombre Ubicacion,un.Nombre UnidadNegocio,NULLIF(p.Vence,CONVERT(date,'19000101')) Vencimiento
 INTO #Filtrados
 FROM(
  SELECT m.PosicionId,SUM(CASE WHEN m.Fecha<@Desde THEN m.Entrada-m.Salida ELSE 0 END) SaldoInicial,SUM(CASE WHEN m.Fecha>=@Desde THEN m.Entrada ELSE 0 END) Entradas,SUM(CASE WHEN m.Fecha>=@Desde THEN m.Salida ELSE 0 END) Salidas,SUM(m.Entrada-m.Salida) Cantidad
  FROM dbo.IvCopiaMovimiento m WHERE m.LoteId=@Carga AND m.Fecha<=@Corte GROUP BY m.PosicionId HAVING SUM(m.Entrada-m.Salida)>0
 )s JOIN dbo.IvCopiaPosicion p ON p.LoteId=@Carga AND p.Id=s.PosicionId JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=p.ArticuloId JOIN dbo.IvCopiaBodega b ON b.LoteId=@Carga AND b.Id=p.BodegaId JOIN dbo.IvCopiaUnidad un ON un.LoteId=@Carga AND un.Id=p.UnidadId LEFT JOIN dbo.IvCopiaUbicacion u ON u.LoteId=@Carga AND u.Id=p.UbicacionId
 WHERE a.GrupoId IS NOT NULL AND a.FabricanteId IS NOT NULL
 AND (@UnidadId IS NULL OR p.UnidadId=@UnidadId) AND (@ArticuloId IS NULL OR p.ArticuloId=@ArticuloId) AND (@BodegaId IS NULL OR p.BodegaId=@BodegaId) AND (@UbicacionId IS NULL OR p.UbicacionId=@UbicacionId)
 AND (@GrupoId IS NULL OR a.GrupoId=@GrupoId) AND (@FabricanteId IS NULL OR a.FabricanteId=@FabricanteId)
 AND (@Lote IS NULL OR p.Lote=@Lote) AND (@Vence IS NULL OR p.Vence=@Vence)
 AND (@Q IS NULL OR a.Codigo LIKE @Patron ESCAPE N'\' OR a.Nombre LIKE @Patron ESCAPE N'\' OR a.Fabricante LIKE @Patron ESCAPE N'\' OR p.Lote LIKE @Patron ESCAPE N'\')
 AND (ISNULL(@Estado,N'')=N'' OR @Estado=N'vencido' AND p.Vence<>CONVERT(date,'19000101') AND p.Vence<@Corte OR @Estado=N'vence' AND p.Vence BETWEEN @Corte AND DATEADD(day,90,@Corte));
 ;WITH Numeradas AS
 (
  SELECT *,ROW_NUMBER() OVER(ORDER BY CASE WHEN @Orden=N'codigo' THEN Codigo END,CASE WHEN @Orden=N'bodega' THEN Bodega END,CASE WHEN @Orden=N'vencimiento' THEN ISNULL(Vencimiento,CONVERT(date,'99991231')) END,CASE WHEN @Orden=N'cantidad' THEN Cantidad END DESC,Articulo,Codigo,ArticuloId,BodegaId,UbicacionId,Lote,Vence,UnidadId) Numero FROM #Filtrados
 ),Totales AS
 (
  SELECT COUNT(*) Total,ISNULL(SUM(Cantidad),0) CantidadTotal,ISNULL(SUM(SaldoInicial),0) InicialTotal,ISNULL(SUM(Entradas),0) EntradasTotal,ISNULL(SUM(Salidas),0) SalidasTotal,COUNT(DISTINCT ArticuloId) Articulos,COUNT(DISTINCT BodegaId) Bodegas,
  ISNULL(SUM(CASE WHEN Vencimiento<@Corte THEN Cantidad ELSE 0 END),0) CantidadVencida,
  ISNULL(SUM(CASE WHEN Vencimiento BETWEEN @Corte AND DATEADD(day,90,@Corte) THEN Cantidad ELSE 0 END),0) CantidadPorVencer FROM #Filtrados
 ),Limites AS
 (
  SELECT *,CASE WHEN @Pagina>CASE WHEN Total=0 THEN 1 ELSE (Total+@Tam-1)/@Tam END THEN CASE WHEN Total=0 THEN 1 ELSE (Total+@Tam-1)/@Tam END ELSE @Pagina END Pagina FROM Totales
 )
 SELECT n.*,t.Total,t.CantidadTotal,t.InicialTotal,t.EntradasTotal,t.SalidasTotal,t.Articulos,t.Bodegas,t.CantidadVencida,t.CantidadPorVencer,t.Pagina,@Desde Desde,@Corte Corte,@Carga CargaId,@Capturado Capturado FROM Limites t OUTER APPLY(SELECT * FROM Numeradas WHERE Numero>(t.Pagina-1)*@Tam AND Numero<=t.Pagina*@Tam)n ORDER BY n.Numero;
 IF @Exportar=1 RETURN;
 SELECT t.Nombre Tipo,SUM(m.Entrada) Entradas,SUM(m.Salida) Salidas FROM #Filtrados f JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=f.PosicionId AND m.Fecha BETWEEN @Desde AND @Corte JOIN dbo.IvCopiaTipo t ON t.Tipo=m.Tipo GROUP BY t.Nombre,t.Orden ORDER BY t.Orden;
END;
