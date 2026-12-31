-- Planeación de abastecimiento sobre la carga local de existencias. Solo lectura de la copia: no genera órdenes ni altera saldos.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'Esta actualización pertenece a SigavInventario.',1;
IF OBJECT_ID(N'dbo.IvCargaReferencia') IS NULL
BEGIN
 -- Costos y tiempos de entrega que complementan una carga de existencias ya publicada.
 CREATE TABLE dbo.IvCargaReferencia(LoteId int NOT NULL PRIMARY KEY REFERENCES dbo.IvCargaExistencia(Id),Huella char(64) NOT NULL,Capturado datetimeoffset NOT NULL,Cargado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Costos int NOT NULL,Entregas int NOT NULL,ValorControl decimal(28,4) NOT NULL,UsuarioId int NOT NULL);
 -- Costo promedio vigente al terminar cada día con cambios.
 CREATE TABLE dbo.IvCopiaCosto(LoteId int NOT NULL,ArticuloId int NOT NULL,Fecha date NOT NULL,Costo decimal(18,4) NOT NULL,PRIMARY KEY(LoteId,ArticuloId,Fecha),FOREIGN KEY(LoteId,ArticuloId) REFERENCES dbo.IvCopiaArticulo(LoteId,Id));
 CREATE TABLE dbo.IvCopiaEntrega(LoteId int NOT NULL,EntradaId int NOT NULL,ArticuloId int NOT NULL,BodegaId int NOT NULL,Ordenado date NOT NULL,Recibido date NOT NULL,Cantidad decimal(18,4) NOT NULL,PRIMARY KEY(LoteId,EntradaId,ArticuloId,BodegaId),FOREIGN KEY(LoteId,ArticuloId) REFERENCES dbo.IvCopiaArticulo(LoteId,Id),FOREIGN KEY(LoteId,BodegaId) REFERENCES dbo.IvCopiaBodega(LoteId,Id));
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ImportarReferencias @UsuarioId int,@Paquete nvarchar(max),@Huella char(64),@Aplicar bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.catalogos',N'Crear';
 IF ISJSON(@Paquete)<>1 OR ISNULL(JSON_VALUE(@Paquete,'$.Formato'),N'')<>N'1' OR ISNULL(JSON_VALUE(@Paquete,'$.Origen'),N'')<>N'REFERENCIAS_ABASTECIMIENTO' OR LEN(@Huella)<>64 THROW 51203,N'Paquete de costos y entregas inválido.',1;
 DECLARE @Capturado datetimeoffset=TRY_CONVERT(datetimeoffset,JSON_VALUE(@Paquete,'$.Capturado')),@Corte date=TRY_CONVERT(date,JSON_VALUE(@Paquete,'$.Corte')),@Costos int=TRY_CONVERT(int,JSON_VALUE(@Paquete,'$.Recuento.Costos')),@Entregas int=TRY_CONVERT(int,JSON_VALUE(@Paquete,'$.Recuento.Entregas')),@Valor decimal(28,4)=TRY_CONVERT(decimal(28,4),JSON_VALUE(@Paquete,'$.Control.Valor'));
 IF @Capturado IS NULL OR @Corte IS NULL OR @Costos IS NULL OR @Entregas IS NULL OR @Valor IS NULL THROW 51203,N'Revisa fecha, recuentos y control de valor del paquete.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @Cerrojo int;EXEC @Cerrojo=sys.sp_getapplock @Resource=N'SigavInventario.CargaExistencias',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=10000;
  IF @Cerrojo<0 THROW 51203,N'Hay otra carga de existencias en curso.',1;
  DECLARE @Id int,@CorteCarga date;SELECT TOP(1) @Id=Id,@CorteCarga=CorteControl FROM dbo.IvCargaExistencia ORDER BY Capturado DESC,Id DESC;
  IF @Id IS NULL OR @Corte<>@CorteCarga THROW 51203,N'El corte del paquete no corresponde a la carga de existencias vigente.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvCargaReferencia WHERE LoteId=@Id AND Huella=@Huella)
  BEGIN
   SELECT @Id Id,@Costos Costos,@Entregas Entregas,@Valor Valor,CONVERT(bit,1) Reutilizado;COMMIT;RETURN;
  END;
  DELETE dbo.IvCopiaCosto WHERE LoteId=@Id;DELETE dbo.IvCopiaEntrega WHERE LoteId=@Id;DELETE dbo.IvCargaReferencia WHERE LoteId=@Id;
  -- Costo: [artículo, fecha, costo]. Entrega: [entrada, artículo, bodega, fecha de orden, fecha de recepción, cantidad].
  INSERT dbo.IvCopiaCosto SELECT @Id,ArticuloId,Fecha,Costo FROM OPENJSON(@Paquete,'$.Costos') WITH(ArticuloId int '$[0]',Fecha date '$[1]',Costo decimal(18,4) '$[2]');
  IF @@ROWCOUNT<>@Costos THROW 51203,N'La carga está incompleta: el recuento de costos no coincide.',1;
  INSERT dbo.IvCopiaEntrega SELECT @Id,EntradaId,ArticuloId,BodegaId,Ordenado,Recibido,Cantidad FROM OPENJSON(@Paquete,'$.Entregas') WITH(EntradaId int '$[0]',ArticuloId int '$[1]',BodegaId int '$[2]',Ordenado date '$[3]',Recibido date '$[4]',Cantidad decimal(18,4) '$[5]');
  IF @@ROWCOUNT<>@Entregas THROW 51203,N'La carga está incompleta: el recuento de entregas no coincide.',1;
  DECLARE @Real decimal(28,4);
  SELECT @Real=ISNULL(SUM(CONVERT(decimal(28,4),s.Cantidad*ISNULL(c.Costo,0))),0) FROM(SELECT PosicionId,SUM(Entrada-Salida) Cantidad FROM dbo.IvCopiaMovimiento WHERE LoteId=@Id AND Fecha<=@Corte GROUP BY PosicionId HAVING SUM(Entrada-Salida)>0)s JOIN dbo.IvCopiaPosicion p ON p.LoteId=@Id AND p.Id=s.PosicionId JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Id AND a.Id=p.ArticuloId AND a.GrupoId IS NOT NULL AND a.FabricanteId IS NOT NULL OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Id AND ArticuloId=p.ArticuloId AND Fecha<=@Corte ORDER BY Fecha DESC)c;
  IF ABS(@Real-@Valor)>0.01 THROW 51203,N'El valor del inventario no concilia con el control del origen. Se conservan las referencias anteriores.',1;
  INSERT dbo.IvCargaReferencia(LoteId,Huella,Capturado,Costos,Entregas,ValorControl,UsuarioId) VALUES(@Id,@Huella,@Capturado,@Costos,@Entregas,@Valor,@UsuarioId);
  INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'CopiaExistencias',@Id,N'Referencias',CONCAT(N'Costos ',@Costos,N'; entregas ',@Entregas,N'; valor ',@Valor,N'; huella ',@Huella));
  EXEC dbo.usp_Iv_ActualizarResumen;
  IF @Aplicar=1 COMMIT;ELSE ROLLBACK;
  SELECT @Id Id,@Costos Costos,@Entregas Entregas,@Valor Valor,CONVERT(bit,0) Reutilizado;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Proyeccion
 @UsuarioId int,@Vista nvarchar(20),@Nivel nvarchar(20)=NULL,@Corte date=NULL,@Meses int=3,@DiasPedido int=30,@EntregaDefecto int=10,@DiasSin int=90,@Traslados bit=0,@BodegaId int=NULL,@GrupoId int=NULL,@Q nvarchar(150)=NULL,@Estado nvarchar(20)=NULL,@Pagina int=1,@Exportar bit=0
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.proyeccion',@Accion;
 IF @Vista IS NULL OR @Vista NOT IN(N'Opciones',N'Pedido',N'SinMovimiento',N'Vencimientos',N'Valorizacion') THROW 51203,N'La consulta de planeación no está permitida.',1;
 DECLARE @Carga int,@Capturado datetimeoffset;SELECT TOP(1) @Carga=Id,@Capturado=Capturado FROM dbo.IvCargaExistencia ORDER BY Capturado DESC,Id DESC;
 IF @Vista=N'Opciones'
 BEGIN
  SELECT c.Id,c.Capturado,r.Cargado ReferenciasCargadas,r.Costos,r.Entregas FROM dbo.IvCargaExistencia c LEFT JOIN dbo.IvCargaReferencia r ON r.LoteId=c.Id WHERE c.Id=@Carga;
  SELECT Id,Codigo,Nombre FROM dbo.IvCopiaBodega WHERE LoteId=@Carga ORDER BY Nombre;
  SELECT DISTINCT GrupoId Id,Grupo Nombre FROM dbo.IvCopiaArticulo WHERE LoteId=@Carga AND GrupoId IS NOT NULL ORDER BY Grupo;
  RETURN;
 END;
 IF @Carga IS NULL THROW 51203,N'Aún no se ha cargado una copia de existencias en SigavInventario.',1;
 DECLARE @Captura date=CONVERT(date,SWITCHOFFSET(@Capturado,'-05:00')),@SinFecha date='19000101';
 SET @Corte=ISNULL(@Corte,@Captura);SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Estado=NULLIF(@Estado,N'');SET @Nivel=NULLIF(@Nivel,N'');
 IF @Corte>@Captura OR @Corte<'20000101' THROW 51203,N'El corte debe estar entre 2000 y la fecha de captura de la copia.',1;
 IF @Meses IS NULL OR @Meses NOT BETWEEN 1 AND 24 OR @DiasPedido IS NULL OR @DiasPedido NOT BETWEEN 1 AND 365 OR @EntregaDefecto IS NULL OR @EntregaDefecto NOT BETWEEN 0 AND 180 OR @DiasSin IS NULL OR @DiasSin NOT BETWEEN 1 AND 3650 THROW 51203,N'Revisa los parámetros: de 1 a 24 meses, de 1 a 365 días de pedido, de 0 a 180 días de entrega y de 1 a 3650 días sin salidas.',1;
 -- Con una bodega elegida, el pedido se calcula para ella y no para la institución.
 IF @Vista=N'Pedido' AND @BodegaId IS NOT NULL SET @Nivel=N'bodega';
 -- El riesgo de vencimiento se evalúa en toda la institución: las bodegas se surten entre sí. La bodega solo filtra el listado.
 DECLARE @BodegaAlcance int=CASE WHEN @Vista=N'Vencimientos' THEN NULL ELSE @BodegaId END;
 DECLARE @Patron nvarchar(310)=N'%'+REPLACE(REPLACE(REPLACE(REPLACE(@Q,N'\',N'\\'),N'%',N'\%'),N'_',N'\_'),N'[',N'\[')+N'%';
 DECLARE @Tam int=CASE WHEN @Exportar=1 THEN 50000 ELSE 20 END;SET @Pagina=CASE WHEN @Exportar=1 OR @Pagina<1 OR @Pagina IS NULL THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 DECLARE @Salto int=(@Pagina-1)*@Tam,@Inicio date=DATEADD(day,1,DATEADD(month,-@Meses,@Corte));
 -- Artículos y posiciones del alcance: mismas exclusiones que la consulta de existencias.
 SELECT p.Id PosicionId,p.ArticuloId,p.BodegaId,p.Lote,p.Vence INTO #P FROM dbo.IvCopiaPosicion p JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=p.ArticuloId WHERE p.LoteId=@Carga AND a.GrupoId IS NOT NULL AND a.FabricanteId IS NOT NULL AND (@BodegaAlcance IS NULL OR p.BodegaId=@BodegaAlcance) AND (@GrupoId IS NULL OR a.GrupoId=@GrupoId);
 CREATE UNIQUE CLUSTERED INDEX IX_P ON #P(PosicionId);
 SELECT p.PosicionId,p.ArticuloId,p.BodegaId,p.Lote,p.Vence,SUM(m.Entrada-m.Salida) Cantidad INTO #S FROM #P p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId WHERE m.Fecha<=@Corte GROUP BY p.PosicionId,p.ArticuloId,p.BodegaId,p.Lote,p.Vence HAVING SUM(m.Entrada-m.Salida)>0;
 SELECT x.ArticuloId,c.Costo INTO #C FROM(SELECT DISTINCT ArticuloId FROM #P)x OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Carga AND ArticuloId=x.ArticuloId AND Fecha<=@Corte ORDER BY Fecha DESC)c;
 -- Demanda diaria neta: salidas de consumo y ventas menos devoluciones; opcionalmente, traslados enviados por la bodega.
 SELECT p.ArticuloId,p.BodegaId,m.Fecha,SUM(m.Salida-m.Entrada) Neto INTO #D FROM #P p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId WHERE m.Fecha BETWEEN @Inicio AND @Corte AND (m.Tipo IN(2,4,23) OR @Traslados=1 AND @Nivel=N'bodega' AND m.Tipo=6) GROUP BY p.ArticuloId,p.BodegaId,m.Fecha;

 IF @Vista=N'Pedido'
 BEGIN
  SET @Nivel=ISNULL(@Nivel,N'articulo');
  IF @Nivel NOT IN(N'articulo',N'bodega') OR ISNULL(@Estado,N'agotado') NOT IN(N'agotado',N'critico',N'reordenar',N'adecuado',N'exceso',N'sinconsumo',N'pedir') THROW 51203,N'Revisa el nivel y el estado de abastecimiento.',1;
  DECLARE @PorBodega int=CASE WHEN @Nivel=N'bodega' THEN 1 ELSE 0 END;
  SELECT p.ArticuloId,p.BodegaId*@PorBodega BodegaId,MIN(m.Fecha) Primera INTO #K FROM #P p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId AND m.Fecha<=@Corte GROUP BY p.ArticuloId,p.BodegaId*@PorBodega;
  -- La base de días descuenta el tiempo anterior al primer movimiento, con un mínimo de 30 para no exagerar artículos nuevos.
  SELECT k.ArticuloId,k.BodegaId,b.Dias,ISNULL(d.Neto,0) Consumo,ISNULL(d.Cuadrados,0) Cuadrados,ISNULL(d.DiasConsumo,0) DiasConsumo,ISNULL(s.Utilizable,0) Utilizable,ISNULL(s.Vencida,0) Vencida INTO #B
  FROM #K k CROSS APPLY(SELECT DATEDIFF(day,@Inicio,@Corte)+1 Rango,DATEDIFF(day,k.Primera,@Corte)+1 Edad)r CROSS APPLY(SELECT CASE WHEN r.Edad>=r.Rango OR r.Rango<=30 THEN r.Rango WHEN r.Edad<30 THEN 30 ELSE r.Edad END Dias)b
  LEFT JOIN(SELECT ArticuloId,BodegaId,SUM(Neto) Neto,SUM(CONVERT(float,Neto)*CONVERT(float,Neto)) Cuadrados,SUM(CASE WHEN Neto>0 THEN 1 ELSE 0 END) DiasConsumo FROM(SELECT ArticuloId,BodegaId*@PorBodega BodegaId,Fecha,SUM(Neto) Neto FROM #D GROUP BY ArticuloId,BodegaId*@PorBodega,Fecha)z GROUP BY ArticuloId,BodegaId)d ON d.ArticuloId=k.ArticuloId AND d.BodegaId=k.BodegaId
  LEFT JOIN(SELECT ArticuloId,BodegaId*@PorBodega BodegaId,SUM(CASE WHEN Vence=@SinFecha OR Vence>=@Corte THEN Cantidad ELSE 0 END) Utilizable,SUM(CASE WHEN Vence<>@SinFecha AND Vence<@Corte THEN Cantidad ELSE 0 END) Vencida FROM #S GROUP BY ArticuloId,BodegaId*@PorBodega)s ON s.ArticuloId=k.ArticuloId AND s.BodegaId=k.BodegaId;
  -- Tiempo de entrega: orden a recepción. Se excluyen fechas invertidas y demoras mayores a 180 días, que distorsionan el promedio.
  SELECT ArticuloId,BodegaId,CONVERT(float,DATEDIFF(day,Ordenado,Recibido)) Dias INTO #E FROM dbo.IvCopiaEntrega WHERE LoteId=@Carga AND Recibido<=@Corte AND DATEDIFF(day,Ordenado,Recibido) BETWEEN 0 AND 180;
  DECLARE @General float=(SELECT AVG(Dias) FROM #E),@GeneralDesv float=(SELECT ISNULL(STDEV(Dias),0) FROM #E);
  SELECT b.*,a.Codigo,a.Nombre Articulo,a.Fabricante,a.Grupo,a.Activo,bo.Nombre Bodega,c.Costo,CONVERT(bit,CASE WHEN b.Consumo>0 AND b.DiasConsumo<2*@Meses THEN 1 ELSE 0 END) Esporadico,CONVERT(decimal(18,1),l.Entrega) Entrega,l.OrigenEntrega,l.Entregas,
   CONVERT(decimal(18,4),q.Diario) Diario,CONVERT(decimal(18,2),q.Diario*30) Mensual,CONVERT(decimal(18,2),g.Seguridad) Seguridad,CONVERT(decimal(18,2),q.Diario*l.Entrega+g.Seguridad) Reorden,
   CASE WHEN q.Diario>0 THEN CONVERT(decimal(18,1),b.Utilizable/q.Diario) END Cobertura,CONVERT(decimal(28,4),CASE WHEN b.Consumo>0 THEN b.Consumo*c.Costo ELSE 0 END) ValorConsumo,CONVERT(decimal(28,4),(b.Utilizable+b.Vencida)*c.Costo) Valor,
   CASE WHEN q.Diario<=0 THEN N'sinconsumo' WHEN b.Utilizable<=0 THEN N'agotado' WHEN b.Utilizable<=q.Diario*l.Entrega THEN N'critico' WHEN b.Utilizable<=q.Diario*l.Entrega+g.Seguridad THEN N'reordenar' WHEN b.Utilizable>q.Diario*(l.Entrega+180) THEN N'exceso' ELSE N'adecuado' END Estado,
   CASE WHEN a.Activo=1 AND q.Diario>0 AND b.Utilizable<=q.Diario*l.Entrega+g.Seguridad THEN CONVERT(decimal(18,0),CEILING(ROUND(q.Diario*(l.Entrega+@DiasPedido)+g.Seguridad-CONVERT(float,b.Utilizable),6))) ELSE 0 END Sugerido
  INTO #R FROM #B b JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=b.ArticuloId LEFT JOIN dbo.IvCopiaBodega bo ON bo.LoteId=@Carga AND bo.Id=b.BodegaId JOIN #C c ON c.ArticuloId=b.ArticuloId
  OUTER APPLY(SELECT AVG(Dias) Media,STDEV(Dias) Desv,COUNT(*) N FROM #E WHERE ArticuloId=b.ArticuloId AND BodegaId=b.BodegaId)eb OUTER APPLY(SELECT AVG(Dias) Media,STDEV(Dias) Desv,COUNT(*) N FROM #E WHERE ArticuloId=b.ArticuloId)ea
  CROSS APPLY(SELECT COALESCE(eb.Media,ea.Media,@General,@EntregaDefecto) Entrega,CASE WHEN eb.N>0 THEN ISNULL(eb.Desv,0) WHEN ea.N>0 THEN ISNULL(ea.Desv,0) ELSE ISNULL(@GeneralDesv,0) END Desv,CASE WHEN eb.N>0 THEN N'Bodega' WHEN ea.N>0 THEN N'Artículo' WHEN @General IS NOT NULL THEN N'Promedio general' ELSE N'Valor indicado' END OrigenEntrega,CASE WHEN eb.N>0 THEN eb.N ELSE ea.N END Entregas)l
  CROSS APPLY(SELECT CASE WHEN b.Consumo>0 THEN CONVERT(float,b.Consumo)/b.Dias ELSE 0 END Diario)q
  CROSS APPLY(SELECT CASE WHEN q.Diario<=0 OR b.Cuadrados-b.Dias*q.Diario*q.Diario<=0 THEN 0 ELSE (b.Cuadrados-b.Dias*q.Diario*q.Diario)/(b.Dias-1) END Varianza)v
  -- Reserva para un nivel de servicio cercano al 95 %: variación de la demanda y de la entrega.
  CROSS APPLY(SELECT CASE WHEN q.Diario>0 THEN 1.65*SQRT(l.Entrega*v.Varianza+q.Diario*q.Diario*l.Desv*l.Desv) ELSE 0 END Seguridad)g
  WHERE b.Consumo>0 AND (a.Activo=1 OR b.Utilizable>0) OR b.Utilizable+b.Vencida>0;
  SELECT *,CASE WHEN ISNULL(ValorConsumo,0)<=0 THEN NULL WHEN (SUM(ValorConsumo) OVER(ORDER BY ValorConsumo DESC,ArticuloId,BodegaId ROWS UNBOUNDED PRECEDING)-ValorConsumo)/NULLIF(SUM(ValorConsumo) OVER(),0)<0.8 THEN N'A' WHEN (SUM(ValorConsumo) OVER(ORDER BY ValorConsumo DESC,ArticuloId,BodegaId ROWS UNBOUNDED PRECEDING)-ValorConsumo)/NULLIF(SUM(ValorConsumo) OVER(),0)<0.95 THEN N'B' ELSE N'C' END Clase INTO #T FROM #R;
  DELETE #T WHERE @Q IS NOT NULL AND NOT(Codigo LIKE @Patron ESCAPE N'\' OR Articulo LIKE @Patron ESCAPE N'\' OR ISNULL(Fabricante,N'') LIKE @Patron ESCAPE N'\');
  SELECT *,CONVERT(decimal(28,4),Sugerido*Costo) ValorSugerido FROM #T WHERE @Estado IS NULL OR Estado=@Estado OR @Estado=N'pedir' AND Sugerido>0 ORDER BY CASE Estado WHEN N'agotado' THEN 1 WHEN N'critico' THEN 2 WHEN N'reordenar' THEN 3 WHEN N'adecuado' THEN 4 WHEN N'exceso' THEN 5 ELSE 6 END,ISNULL(ValorConsumo,0) DESC,Articulo,ArticuloId,BodegaId OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM #T WHERE @Estado IS NULL OR Estado=@Estado OR @Estado=N'pedir' AND Sugerido>0;
  SELECT @Corte Corte,@Inicio Inicio,COUNT(*) Lineas,ISNULL(SUM(CASE WHEN Estado=N'agotado' THEN 1 ELSE 0 END),0) Agotado,ISNULL(SUM(CASE WHEN Estado=N'critico' THEN 1 ELSE 0 END),0) Critico,ISNULL(SUM(CASE WHEN Estado=N'reordenar' THEN 1 ELSE 0 END),0) Reordenar,ISNULL(SUM(CASE WHEN Estado=N'adecuado' THEN 1 ELSE 0 END),0) Adecuado,ISNULL(SUM(CASE WHEN Estado=N'exceso' THEN 1 ELSE 0 END),0) Exceso,ISNULL(SUM(CASE WHEN Estado=N'sinconsumo' THEN 1 ELSE 0 END),0) SinConsumo,ISNULL(SUM(CASE WHEN Sugerido>0 THEN 1 ELSE 0 END),0) Pedir,SUM(CASE WHEN Esporadico=0 THEN Sugerido*Costo ELSE 0 END) ValorSugerido,SUM(CASE WHEN Esporadico=1 THEN Sugerido*Costo ELSE 0 END) ValorEsporadico,ISNULL(SUM(CASE WHEN Sugerido>0 AND Esporadico=1 THEN 1 ELSE 0 END),0) Esporadicos,ISNULL(SUM(CASE WHEN Sugerido>0 AND Costo IS NULL THEN 1 ELSE 0 END),0) SinCosto FROM #T;
  RETURN;
 END;
 IF @Vista=N'SinMovimiento'
 BEGIN
  SELECT x.*,a.Codigo,a.Nombre Articulo,a.Fabricante,a.Grupo,b.Nombre Bodega,DATEDIFF(day,q.Ultimo,@Corte) DiasSin,CONVERT(decimal(28,4),x.Cantidad*c.Costo) Valor INTO #N
  FROM(SELECT s.ArticuloId,s.BodegaId,s.Cantidad,s.Vencida,u.UltimaEntrada,u.UltimaSalida,u.PrimeraEntrada FROM(SELECT ArticuloId,BodegaId,SUM(Cantidad) Cantidad,SUM(CASE WHEN Vence<>@SinFecha AND Vence<@Corte THEN Cantidad ELSE 0 END) Vencida FROM #S GROUP BY ArticuloId,BodegaId)s
   JOIN(SELECT p.ArticuloId,p.BodegaId,MIN(m.Fecha) PrimeraEntrada,MAX(CASE WHEN m.Tipo IN(1,5,8,10,11,14) THEN m.Fecha END) UltimaEntrada,MAX(CASE WHEN m.Tipo IN(2,6,12,23) THEN m.Fecha END) UltimaSalida FROM #P p JOIN dbo.IvCopiaMovimiento m ON m.LoteId=@Carga AND m.PosicionId=p.PosicionId AND m.Fecha<=@Corte GROUP BY p.ArticuloId,p.BodegaId)u ON u.ArticuloId=s.ArticuloId AND u.BodegaId=s.BodegaId)x
  JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=x.ArticuloId JOIN dbo.IvCopiaBodega b ON b.LoteId=@Carga AND b.Id=x.BodegaId JOIN #C c ON c.ArticuloId=x.ArticuloId
  -- Una reposición reciente también reinicia la cuenta: no es existencia detenida.
  CROSS APPLY(SELECT MAX(f) Ultimo FROM(VALUES(x.PrimeraEntrada),(x.UltimaEntrada),(x.UltimaSalida))v(f))q
  WHERE DATEDIFF(day,q.Ultimo,@Corte)>=@DiasSin AND (@Q IS NULL OR a.Codigo LIKE @Patron ESCAPE N'\' OR a.Nombre LIKE @Patron ESCAPE N'\' OR a.Fabricante LIKE @Patron ESCAPE N'\');
  SELECT * FROM #N ORDER BY ISNULL(Valor,0) DESC,Articulo,ArticuloId,BodegaId OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM #N;
  SELECT @Corte Corte,COUNT(DISTINCT ArticuloId) Articulos,ISNULL(SUM(Cantidad),0) Cantidad,SUM(Valor) Valor,ISNULL(SUM(CASE WHEN UltimaSalida IS NULL THEN 1 ELSE 0 END),0) NuncaSalio FROM #N;
  RETURN;
 END;
 IF @Vista=N'Vencimientos'
 BEGIN
  IF ISNULL(@Estado,N'vencido') NOT IN(N'vencido',N'm3',N'm6',N'm12',N'mas',N'riesgo') THROW 51203,N'Selecciona un rango de vencimiento válido.',1;
  -- Consumo por orden de vencimiento: F(i)=S(i)+min(0,min(d·T(j)-S(j))). Lo que no alcanza a salir antes de vencer queda en riesgo.
  SELECT s.*,DATEDIFF(day,@Corte,s.Vence) Dias,CASE WHEN ISNULL(d.Neto,0)>0 THEN CONVERT(float,d.Neto)/(DATEDIFF(day,@Inicio,@Corte)+1) ELSE 0 END Diario INTO #V0 FROM #S s LEFT JOIN(SELECT ArticuloId,SUM(Neto) Neto FROM #D GROUP BY ArticuloId)d ON d.ArticuloId=s.ArticuloId WHERE s.Vence<>@SinFecha;
  WITH A AS(SELECT *,SUM(Cantidad) OVER(PARTITION BY ArticuloId ORDER BY Vence,PosicionId ROWS UNBOUNDED PRECEDING) Acumulado FROM #V0 WHERE Dias>=0),
  M AS(SELECT *,MIN(Diario*Dias-Acumulado) OVER(PARTITION BY ArticuloId ORDER BY Vence,PosicionId ROWS UNBOUNDED PRECEDING) Minimo FROM A),
  F AS(SELECT *,ISNULL(LAG(Minimo) OVER(PARTITION BY ArticuloId ORDER BY Vence,PosicionId),0) Previo FROM M)
  SELECT z.PosicionId,z.ArticuloId,z.BodegaId,z.Lote,z.Vence,z.Cantidad,z.Dias,CONVERT(decimal(18,2),z.Diario*30) Mensual,CONVERT(decimal(18,2),z.Riesgo) Riesgo,CASE WHEN z.Dias<0 THEN N'vencido' WHEN z.Vence<DATEADD(month,3,@Corte) THEN N'm3' WHEN z.Vence<DATEADD(month,6,@Corte) THEN N'm6' WHEN z.Vence<DATEADD(month,12,@Corte) THEN N'm12' ELSE N'mas' END Rango,a.Codigo,a.Nombre Articulo,a.Fabricante,a.Grupo,b.Nombre Bodega,CONVERT(decimal(28,4),z.Cantidad*c.Costo) Valor,CONVERT(decimal(28,4),z.Riesgo*c.Costo) ValorRiesgo INTO #V
  FROM(SELECT PosicionId,ArticuloId,BodegaId,Lote,Vence,Cantidad,Dias,Diario,CASE WHEN Previo<0 THEN Previo ELSE 0 END-CASE WHEN Minimo<0 THEN Minimo ELSE 0 END Riesgo FROM F UNION ALL SELECT PosicionId,ArticuloId,BodegaId,Lote,Vence,Cantidad,Dias,Diario,Cantidad FROM #V0 WHERE Dias<0)z
  JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=z.ArticuloId JOIN dbo.IvCopiaBodega b ON b.LoteId=@Carga AND b.Id=z.BodegaId JOIN #C c ON c.ArticuloId=z.ArticuloId
  WHERE (@BodegaId IS NULL OR z.BodegaId=@BodegaId) AND (@Q IS NULL OR a.Codigo LIKE @Patron ESCAPE N'\' OR a.Nombre LIKE @Patron ESCAPE N'\' OR a.Fabricante LIKE @Patron ESCAPE N'\' OR z.Lote LIKE @Patron ESCAPE N'\');
  SELECT * FROM #V WHERE @Estado IS NULL OR Rango=@Estado OR @Estado=N'riesgo' AND Dias>=0 AND Riesgo>0 ORDER BY Vence,Articulo,PosicionId OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
  SELECT COUNT(*) Total FROM #V WHERE @Estado IS NULL OR Rango=@Estado OR @Estado=N'riesgo' AND Dias>=0 AND Riesgo>0;
  SELECT @Corte Corte,@Inicio Inicio,ISNULL(SUM(CASE WHEN Dias>=0 THEN Riesgo ELSE 0 END),0) Riesgo,SUM(CASE WHEN Dias>=0 THEN ValorRiesgo END) ValorRiesgo FROM #V;
  SELECT r.Rango,r.Nombre,COUNT(v.PosicionId) Lotes,ISNULL(SUM(v.Cantidad),0) Cantidad,SUM(v.Valor) Valor FROM(VALUES(N'vencido',N'Vencidos',1),(N'm3',N'Hasta 3 meses',2),(N'm6',N'De 3 a 6 meses',3),(N'm12',N'De 6 a 12 meses',4),(N'mas',N'Más de 12 meses',5))r(Rango,Nombre,Orden) LEFT JOIN #V v ON v.Rango=r.Rango GROUP BY r.Rango,r.Nombre,r.Orden ORDER BY r.Orden;
  RETURN;
 END;
 -- Valorización: cantidad por el costo promedio vigente. El consumo del rango se valora con el costo de cada fecha.
 SET @Nivel=ISNULL(@Nivel,N'grupo');IF @Nivel NOT IN(N'grupo',N'bodega',N'articulo') THROW 51203,N'Selecciona la agrupación por grupo, bodega o artículo.',1;
 SELECT x.ArticuloId,x.BodegaId,SUM(x.Cantidad) Cantidad,SUM(x.Valor) Valor,SUM(x.ValorVencido) ValorVencido,SUM(x.Consumo) Consumo,SUM(x.ValorConsumo) ValorConsumo,MAX(x.SinCosto) SinCosto INTO #W FROM(
  SELECT s.ArticuloId,s.BodegaId,s.Cantidad,CONVERT(decimal(28,4),s.Cantidad*c.Costo) Valor,CONVERT(decimal(28,4),CASE WHEN s.Vence<>@SinFecha AND s.Vence<@Corte THEN s.Cantidad*c.Costo ELSE 0 END) ValorVencido,CONVERT(decimal(18,4),0) Consumo,CONVERT(decimal(28,4),0) ValorConsumo,CASE WHEN ISNULL(c.Costo,0)=0 THEN 1 ELSE 0 END SinCosto FROM #S s JOIN #C c ON c.ArticuloId=s.ArticuloId
  UNION ALL SELECT d.ArticuloId,d.BodegaId,0,0,0,d.Neto,CONVERT(decimal(28,4),d.Neto*c.Costo),0 FROM #D d OUTER APPLY(SELECT TOP(1) Costo FROM dbo.IvCopiaCosto WHERE LoteId=@Carga AND ArticuloId=d.ArticuloId AND Fecha<=d.Fecha ORDER BY Fecha DESC)c)x GROUP BY x.ArticuloId,x.BodegaId;
 SELECT CASE @Nivel WHEN N'grupo' THEN a.GrupoId WHEN N'bodega' THEN w.BodegaId ELSE w.ArticuloId END Clave,MAX(CASE @Nivel WHEN N'grupo' THEN a.Grupo WHEN N'bodega' THEN b.Nombre ELSE a.Nombre END) Nombre,MAX(CASE WHEN @Nivel=N'articulo' THEN a.Codigo WHEN @Nivel=N'bodega' THEN b.Codigo END) Codigo,COUNT(DISTINCT CASE WHEN w.Cantidad>0 THEN w.ArticuloId END) Articulos,SUM(w.Cantidad) Cantidad,SUM(w.Valor) Valor,SUM(w.ValorVencido) ValorVencido,SUM(w.Consumo) Consumo,SUM(w.ValorConsumo) ValorConsumo INTO #G
 FROM #W w JOIN dbo.IvCopiaArticulo a ON a.LoteId=@Carga AND a.Id=w.ArticuloId JOIN dbo.IvCopiaBodega b ON b.LoteId=@Carga AND b.Id=w.BodegaId WHERE @Q IS NULL OR a.Codigo LIKE @Patron ESCAPE N'\' OR a.Nombre LIKE @Patron ESCAPE N'\' OR a.Fabricante LIKE @Patron ESCAPE N'\' OR a.Grupo LIKE @Patron ESCAPE N'\'
 GROUP BY CASE @Nivel WHEN N'grupo' THEN a.GrupoId WHEN N'bodega' THEN w.BodegaId ELSE w.ArticuloId END;
 SELECT *,CONVERT(decimal(9,2),Valor*100/NULLIF(SUM(Valor) OVER(),0)) Participacion FROM #G ORDER BY ISNULL(Valor,0) DESC,Nombre,Clave OFFSET @Salto ROWS FETCH NEXT @Tam ROWS ONLY;
 SELECT COUNT(*) Total FROM #G;
 SELECT @Corte Corte,@Inicio Inicio,ISNULL(SUM(Cantidad),0) Cantidad,SUM(Valor) Valor,SUM(ValorVencido) ValorVencido,SUM(ValorConsumo) ValorConsumo,(SELECT COUNT(DISTINCT ArticuloId) FROM #W WHERE SinCosto=1) SinCosto FROM #G;
END;
