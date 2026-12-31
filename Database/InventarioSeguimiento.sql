-- Seguimiento operativo autónomo: no abre conexiones a sistemas externos.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'El seguimiento pertenece a SigavInventario.',1;
IF OBJECT_ID(N'dbo.IvRangoAmbiental') IS NULL
 CREATE TABLE dbo.IvRangoAmbiental(Id int IDENTITY PRIMARY KEY,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),Punto nvarchar(80) NOT NULL,TemperaturaMin decimal(6,2) NOT NULL,TemperaturaMax decimal(6,2) NOT NULL,HumedadMin decimal(5,2) NOT NULL,HumedadMax decimal(5,2) NOT NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion,UNIQUE(BodegaId,Punto),CHECK(TemperaturaMin>=-100 AND TemperaturaMax<=150 AND TemperaturaMin<TemperaturaMax),CHECK(HumedadMin>=0 AND HumedadMax<=100 AND HumedadMin<HumedadMax));
IF OBJECT_ID(N'dbo.IvLecturaAmbiental') IS NULL
 CREATE TABLE dbo.IvLecturaAmbiental(Id int IDENTITY PRIMARY KEY,RangoId int NOT NULL REFERENCES dbo.IvRangoAmbiental(Id),Fecha datetimeoffset NOT NULL,Temperatura decimal(6,2) NOT NULL,Humedad decimal(5,2) NOT NULL,TemperaturaMin decimal(6,2) NOT NULL,TemperaturaMax decimal(6,2) NOT NULL,HumedadMin decimal(5,2) NOT NULL,HumedadMax decimal(5,2) NOT NULL,Equipo nvarchar(80) NOT NULL,Observacion nvarchar(500) NULL,FueraRango bit NOT NULL,Estado nvarchar(20) NOT NULL,UsuarioId int NOT NULL,Registrada datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Gestion nvarchar(500) NULL,GestionUsuarioId int NULL,GestionFecha datetimeoffset NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion,CHECK(Temperatura BETWEEN -100 AND 150 AND Humedad BETWEEN 0 AND 100),CHECK(Estado IN(N'EnRango',N'Pendiente',N'Resuelta',N'Anulada')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvLecturaAmbiental') AND name=N'IX_IvLecturaAmbiental_RangoFecha') CREATE INDEX IX_IvLecturaAmbiental_RangoFecha ON dbo.IvLecturaAmbiental(RangoId,Fecha DESC);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_RangoAmbiental @UsuarioId int,@Id int=0,@BodegaId int,@Punto nvarchar(80),@TemperaturaMin decimal(9,4),@TemperaturaMax decimal(9,4),@HumedadMin decimal(9,4),@HumedadMax decimal(9,4),@Activo bit,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.ambiental',@Accion;
 IF @Id<0 THROW 51203,N'El identificador del punto no es válido.',1;
 SET @Punto=NULLIF(LTRIM(RTRIM(@Punto)),N'');
 IF @Punto IS NULL OR @Activo IS NULL OR @TemperaturaMin IS NULL OR @TemperaturaMax IS NULL OR @HumedadMin IS NULL OR @HumedadMax IS NULL OR @TemperaturaMin< -100 OR @TemperaturaMax>150 OR @TemperaturaMin>=@TemperaturaMax OR @HumedadMin<0 OR @HumedadMax>100 OR @HumedadMin>=@HumedadMax OR ROUND(@TemperaturaMin,2)<>@TemperaturaMin OR ROUND(@TemperaturaMax,2)<>@TemperaturaMax OR ROUND(@HumedadMin,2)<>@HumedadMin OR ROUND(@HumedadMax,2)<>@HumedadMax THROW 51203,N'Revisa el punto, los límites ordenados y la precisión de dos decimales.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@BodegaId AND (@Activo=0 OR Activo=1)) THROW 51203,N'El punto activo requiere una bodega habilitada.',1;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvRangoAmbiental WHERE Id=@Id AND Version=@Version) THROW 51204,N'La configuración cambió. Recarga antes de guardar.',1;
 IF EXISTS(SELECT 1 FROM dbo.IvRangoAmbiental r WHERE r.Id=@Id AND (r.BodegaId<>@BodegaId OR r.Punto<>@Punto) AND EXISTS(SELECT 1 FROM dbo.IvLecturaAmbiental WHERE RangoId=r.Id)) THROW 51203,N'El punto tiene lecturas: conserva su nombre y bodega o crea otro punto.',1;
 IF EXISTS(SELECT 1 FROM dbo.IvRangoAmbiental WHERE BodegaId=@BodegaId AND Punto=@Punto AND Id<>@Id) THROW 51203,N'Ya existe ese punto en la bodega.',1;
 IF @Id=0 BEGIN INSERT dbo.IvRangoAmbiental(BodegaId,Punto,TemperaturaMin,TemperaturaMax,HumedadMin,HumedadMax,Activo) VALUES(@BodegaId,@Punto,@TemperaturaMin,@TemperaturaMax,@HumedadMin,@HumedadMax,@Activo);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.IvRangoAmbiental SET BodegaId=@BodegaId,Punto=@Punto,TemperaturaMin=@TemperaturaMin,TemperaturaMax=@TemperaturaMax,HumedadMin=@HumedadMin,HumedadMax=@HumedadMax,Activo=@Activo WHERE Id=@Id;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'RangoAmbiental',@Id,@Accion,(SELECT * FROM dbo.IvRangoAmbiental WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_LecturaAmbiental @UsuarioId int,@Accion nvarchar(20)=N'Registrar',@Id int=0,@RangoId int=NULL,@Fecha datetimeoffset=NULL,@Temperatura decimal(9,4)=NULL,@Humedad decimal(9,4)=NULL,@Equipo nvarchar(80)=NULL,@Observacion nvarchar(500)=NULL,@Solicitud uniqueidentifier=NULL,@Version binary(8)=NULL,@Gestion nvarchar(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE @Accion WHEN N'Registrar' THEN N'Crear' WHEN N'Resolver' THEN N'Aprobar' WHEN N'Anular' THEN N'Anular' END;
 IF @Permiso IS NULL THROW 51203,N'La operación ambiental no está permitida.',1;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.ambiental',@Permiso;
 SET @Equipo=NULLIF(LTRIM(RTRIM(@Equipo)),N'');SET @Observacion=NULLIF(LTRIM(RTRIM(@Observacion)),N'');SET @Gestion=NULLIF(LTRIM(RTRIM(@Gestion)),N'');
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF @Accion=N'Registrar'
 BEGIN
  IF @Solicitud IS NULL OR @Fecha IS NULL OR @Fecha>SYSDATETIMEOFFSET() OR @Temperatura IS NULL OR @Humedad IS NULL OR @Equipo IS NULL OR @Temperatura NOT BETWEEN -100 AND 150 OR @Humedad NOT BETWEEN 0 AND 100 OR ROUND(@Temperatura,2)<>@Temperatura OR ROUND(@Humedad,2)<>@Humedad THROW 51203,N'Revisa fecha y hora, instrumento, temperatura y humedad con hasta dos decimales.',1;
  IF EXISTS(SELECT 1 FROM dbo.IvLecturaAmbiental WHERE Solicitud=@Solicitud)
  BEGIN
   SET @Id=0;SELECT @Id=Id FROM dbo.IvLecturaAmbiental WHERE Solicitud=@Solicitud AND UsuarioId=@UsuarioId AND RangoId=@RangoId AND Fecha=@Fecha AND Temperatura=@Temperatura AND Humedad=@Humedad AND Equipo=@Equipo AND ISNULL(Observacion,N'')=ISNULL(@Observacion,N'');
   IF @Id=0 THROW 51203,N'La solicitud de registro ya pertenece a otra lectura.',1;
   COMMIT;SELECT @Id Id;RETURN;
  END;
  IF NOT EXISTS(SELECT 1 FROM dbo.IvRangoAmbiental r JOIN dbo.IvBodega b ON b.Id=r.BodegaId WHERE r.Id=@RangoId AND r.Activo=1 AND b.Activo=1) THROW 51203,N'Selecciona un punto y una bodega activos.',1;
  INSERT dbo.IvLecturaAmbiental(RangoId,Fecha,Temperatura,Humedad,TemperaturaMin,TemperaturaMax,HumedadMin,HumedadMax,Equipo,Observacion,FueraRango,Estado,UsuarioId,Solicitud)
  SELECT Id,@Fecha,@Temperatura,@Humedad,TemperaturaMin,TemperaturaMax,HumedadMin,HumedadMax,@Equipo,@Observacion,CASE WHEN @Temperatura NOT BETWEEN TemperaturaMin AND TemperaturaMax OR @Humedad NOT BETWEEN HumedadMin AND HumedadMax THEN 1 ELSE 0 END,CASE WHEN @Temperatura NOT BETWEEN TemperaturaMin AND TemperaturaMax OR @Humedad NOT BETWEEN HumedadMin AND HumedadMax THEN N'Pendiente' ELSE N'EnRango' END,@UsuarioId,@Solicitud FROM dbo.IvRangoAmbiental WHERE Id=@RangoId;
  SET @Id=SCOPE_IDENTITY();
 END
 ELSE
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvLecturaAmbiental WHERE Id=@Id AND Version=@Version) THROW 51204,N'La lectura cambió. Recarga antes de continuar.',1;
  IF LEN(ISNULL(@Gestion,N''))<10 THROW 51203,N'Describe la acción correctiva o el motivo de anulación con al menos diez caracteres.',1;
  IF @Accion=N'Resolver' AND NOT EXISTS(SELECT 1 FROM dbo.IvLecturaAmbiental WHERE Id=@Id AND Estado=N'Pendiente') THROW 51203,N'Solo se resuelven desviaciones pendientes.',1;
  IF @Accion=N'Anular' AND EXISTS(SELECT 1 FROM dbo.IvLecturaAmbiental WHERE Id=@Id AND Estado=N'Anulada') THROW 51203,N'La lectura ya está anulada.',1;
  UPDATE dbo.IvLecturaAmbiental SET Estado=CASE @Accion WHEN N'Resolver' THEN N'Resuelta' ELSE N'Anulada' END,Gestion=@Gestion,GestionUsuarioId=@UsuarioId,GestionFecha=SYSDATETIMEOFFSET() WHERE Id=@Id;
 END;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'LecturaAmbiental',@Id,@Accion,(SELECT * FROM dbo.IvLecturaAmbiental WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER VIEW dbo.vw_Iv_Alertas
AS
 SELECT CAST(N'Vencimiento' AS nvarchar(20)) Clase,CAST(CASE WHEN s.Vence<CONVERT(date,GETDATE()) THEN N'Critica' WHEN s.Vence<=DATEADD(day,30,CONVERT(date,GETDATE())) THEN N'Alta' ELSE N'Media' END AS nvarchar(10)) Prioridad,s.Id RegistroId,a.Id ArticuloId,b.Id BodegaId,a.Codigo,a.Nombre Articulo,b.Nombre Bodega,CAST(s.Lote AS nvarchar(100)) Referencia,s.Vence Fecha,s.Cantidad,CAST(CASE WHEN s.Vence<CONVERT(date,GETDATE()) THEN N'Lote vencido con existencia' ELSE N'Lote próximo a vencer' END AS nvarchar(180)) Motivo
 FROM dbo.IvSaldo s JOIN dbo.IvArticulo a ON a.Id=s.ArticuloId JOIN dbo.IvBodega b ON b.Id=s.BodegaId WHERE s.Cantidad>0 AND s.Vence<>CONVERT(date,'19000101') AND s.Vence<=DATEADD(day,90,CONVERT(date,GETDATE()))
 UNION ALL
 SELECT N'Reposicion',CASE WHEN ISNULL(x.Utilizable,0)=0 THEN N'Alta' ELSE N'Media' END,n.Id,a.Id,b.Id,a.Codigo,a.Nombre,b.Nombre,N'Mínimo '+CONVERT(nvarchar(30),n.Minimo),CONVERT(date,GETDATE()),ISNULL(x.Utilizable,0),N'Existencia utilizable inferior al mínimo de la bodega'
 FROM dbo.IvNivelBodega n JOIN dbo.IvArticulo a ON a.Id=n.ArticuloId JOIN dbo.IvBodega b ON b.Id=n.BodegaId OUTER APPLY(SELECT SUM(CASE WHEN s.Vence=CONVERT(date,'19000101') OR s.Vence>=CONVERT(date,GETDATE()) THEN s.Cantidad ELSE 0 END) Utilizable FROM dbo.IvSaldo s WHERE s.ArticuloId=n.ArticuloId AND s.BodegaId=n.BodegaId)x WHERE n.Activo=1 AND a.Activo=1 AND b.Activo=1 AND ISNULL(x.Utilizable,0)<n.Minimo
 UNION ALL
 SELECT N'Reposicion',CASE WHEN ISNULL(x.Utilizable,0)=0 THEN N'Alta' ELSE N'Media' END,-a.Id,a.Id,NULL,a.Codigo,a.Nombre,N'Institucional',N'Mínimo institucional '+CONVERT(nvarchar(30),a.Minimo),CONVERT(date,GETDATE()),ISNULL(x.Utilizable,0),N'Existencia utilizable inferior al mínimo institucional del artículo'
 FROM dbo.IvArticulo a OUTER APPLY(SELECT SUM(s.Cantidad) Utilizable FROM dbo.IvSaldo s WHERE s.ArticuloId=a.Id AND (s.Vence=CONVERT(date,'19000101') OR s.Vence>=CONVERT(date,GETDATE())))x WHERE a.Activo=1 AND a.Minimo>ISNULL(x.Utilizable,0)
 UNION ALL
 SELECT N'Registro',CASE WHEN a.VigenciaRegistro<CONVERT(date,GETDATE()) THEN N'Critica' ELSE N'Media' END,a.Id,a.Id,NULL,a.Codigo,a.Nombre,N'',a.Invima,a.VigenciaRegistro,NULL,N'Revisar vigencia del registro sanitario de la ficha'
 FROM dbo.IvArticulo a WHERE a.Activo=1 AND a.VigenciaRegistro<=DATEADD(day,90,CONVERT(date,GETDATE()))
 UNION ALL
 SELECT N'Ambiental',N'Alta',l.Id,NULL,b.Id,N'',N'Condiciones ambientales',b.Nombre,r.Punto,CONVERT(date,SWITCHOFFSET(l.Fecha,'-05:00')),NULL,N'Desviación de temperatura o humedad pendiente de seguimiento'
 FROM dbo.IvLecturaAmbiental l JOIN dbo.IvRangoAmbiental r ON r.Id=l.RangoId JOIN dbo.IvBodega b ON b.Id=r.BodegaId WHERE l.Estado=N'Pendiente';
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Seguimiento @UsuarioId int,@Vista nvarchar(30),@Id int=NULL,@Q nvarchar(150)=NULL,@Tipo nvarchar(20)=NULL,@Estado nvarchar(20)=NULL,@BodegaId int=NULL,@ArticuloId int=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;
 IF @Vista NOT IN(N'Articulo',N'Alertas',N'Resumen',N'Rangos',N'Rango',N'Puntos',N'Lecturas',N'Lectura') THROW 51203,N'La consulta de seguimiento no está permitida.',1;
 DECLARE @Modulo nvarchar(80)=CASE WHEN @Vista=N'Articulo' THEN N'inv.catalogos' WHEN @Vista=N'Alertas' THEN N'inv.alertas' WHEN @Vista=N'Resumen' THEN N'inv.panel' ELSE N'inv.ambiental' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,N'Consultar';
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Tipo=NULLIF(@Tipo,N'');SET @Estado=NULLIF(@Estado,N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 DECLARE @Salto int=(@Pagina-1)*20;
 IF @Desde>@Hasta THROW 51203,N'La fecha inicial no puede superar la final.',1;
 IF @Vista=N'Articulo'
 BEGIN
  SELECT a.*,u.Nombre Unidad,c.Nombre Categoria FROM dbo.IvArticulo a JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvCatalogo c ON c.Id=a.CategoriaId WHERE a.Id=@Id;
  SELECT ISNULL(SUM(Cantidad),0) Fisico,ISNULL(SUM(CASE WHEN Vence=CONVERT(date,'19000101') OR Vence>=CONVERT(date,GETDATE()) THEN Cantidad ELSE 0 END),0) Utilizable,ISNULL(SUM(CASE WHEN Vence<>CONVERT(date,'19000101') AND Vence<CONVERT(date,GETDATE()) THEN Cantidad ELSE 0 END),0) Vencido,ISNULL(SUM(Valor),0) Valor FROM dbo.IvSaldo WHERE ArticuloId=@Id;
  SELECT TOP(100) s.*,b.Nombre Bodega,CASE WHEN Vence=CONVERT(date,'19000101') THEN NULL ELSE Vence END FechaVence,CASE WHEN Vence<>CONVERT(date,'19000101') AND Vence<CONVERT(date,GETDATE()) THEN N'Vencido' WHEN Vence<>CONVERT(date,'19000101') AND Vence<=DATEADD(day,90,CONVERT(date,GETDATE())) THEN N'Por vencer' ELSE N'Utilizable' END Condicion FROM dbo.IvSaldo s JOIN dbo.IvBodega b ON b.Id=s.BodegaId WHERE s.ArticuloId=@Id AND s.Cantidad<>0 ORDER BY CASE WHEN Vence=CONVERT(date,'19000101') THEN 1 ELSE 0 END,Vence,b.Nombre,Lote;
  SELECT TOP(20) m.Id,m.DocumentoId,d.Tipo,m.Fecha,m.Cantidad,m.Valor,b.Nombre Bodega,d.Referencia,d.Estado FROM dbo.IvMovimiento m JOIN dbo.IvSaldo s ON s.Id=m.SaldoId JOIN dbo.IvBodega b ON b.Id=s.BodegaId JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId WHERE s.ArticuloId=@Id ORDER BY m.Id DESC;
  SELECT TOP(10) p.Id,p.Precio,p.Moneda,p.Capturado,v.Nombre Proveedor,COALESCE(f.Nombre,a.Fabricante) Fabricante FROM dbo.IvReferenciaPrecio p JOIN dbo.IvProveedor v ON v.Id=p.ProveedorId JOIN dbo.IvArticulo a ON a.Id=p.ArticuloId LEFT JOIN dbo.IvCatalogo f ON f.Id=p.FabricanteId WHERE p.ArticuloId=@Id ORDER BY p.Precio,p.Id;
  SELECT TOP(10) o.Id,o.Tipo,o.Fecha,o.Estado,b.Nombre Bodega,d.Cantidad-ISNULL(x.Cantidad,0) Pendiente FROM dbo.IvOrdenDetalle d JOIN dbo.IvOrden o ON o.Id=d.OrdenId JOIN dbo.IvBodega b ON b.Id=o.BodegaId OUTER APPLY(SELECT SUM(l.Cantidad) Cantidad FROM dbo.IvDocumentoDetalle l JOIN dbo.IvDocumento c ON c.Id=l.DocumentoId AND c.Estado=N'Aplicado' WHERE l.OrdenDetalleId=d.Id)x WHERE d.ArticuloId=@Id AND o.Estado IN(N'Aprobada',N'Parcial') AND d.Cantidad>ISNULL(x.Cantidad,0) ORDER BY o.Fecha,o.Id;
  SELECT * FROM dbo.vw_Iv_Alertas WHERE ArticuloId=@Id ORDER BY CASE Prioridad WHEN N'Critica' THEN 0 WHEN N'Alta' THEN 1 ELSE 2 END,Fecha;
  RETURN;
 END;
 IF @Vista=N'Resumen'
 BEGIN
  SELECT COUNT(*) Alertas,ISNULL(SUM(CASE WHEN Prioridad=N'Critica' THEN 1 ELSE 0 END),0) Criticas,ISNULL(SUM(CASE WHEN Clase=N'Reposicion' THEN 1 ELSE 0 END),0) Reposicion,ISNULL(SUM(CASE WHEN Clase=N'Ambiental' THEN 1 ELSE 0 END),0) Ambientales FROM dbo.vw_Iv_Alertas;
  SELECT TOP(6) b.Id,b.Nombre,ISNULL(SUM(s.Valor),0) Valor,COUNT(DISTINCT CASE WHEN s.Cantidad>0 THEN s.ArticuloId END) Articulos FROM dbo.IvBodega b LEFT JOIN dbo.IvSaldo s ON s.BodegaId=b.Id GROUP BY b.Id,b.Nombre HAVING ISNULL(SUM(s.Valor),0)>0 ORDER BY Valor DESC,b.Nombre;
  SELECT TOP(8) a.Id,a.Codigo,a.Nombre,u.Nombre Unidad,b.Nombre Bodega,n.Minimo,ISNULL(x.Cantidad,0) Cantidad FROM dbo.IvNivelBodega n JOIN dbo.IvArticulo a ON a.Id=n.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvBodega b ON b.Id=n.BodegaId OUTER APPLY(SELECT SUM(s.Cantidad) Cantidad FROM dbo.IvSaldo s WHERE s.ArticuloId=a.Id AND s.BodegaId=b.Id AND (s.Vence=CONVERT(date,'19000101') OR s.Vence>=CONVERT(date,GETDATE())))x WHERE n.Activo=1 AND a.Activo=1 AND b.Activo=1 AND ISNULL(x.Cantidad,0)<n.Minimo ORDER BY ISNULL(x.Cantidad,0),a.Nombre,b.Nombre;
  RETURN;
 END;
 IF @Vista=N'Alertas'
 BEGIN
  SELECT * INTO #Alertas FROM dbo.vw_Iv_Alertas a WHERE (@Tipo IS NULL OR Clase=@Tipo) AND (@Estado IS NULL OR Prioridad=@Estado) AND (@BodegaId IS NULL OR BodegaId=@BodegaId) AND (@ArticuloId IS NULL OR ArticuloId=@ArticuloId) AND (@Q IS NULL OR Articulo LIKE N'%'+@Q+N'%' OR Codigo LIKE N'%'+@Q+N'%' OR Bodega LIKE N'%'+@Q+N'%' OR Referencia LIKE N'%'+@Q+N'%' OR Motivo LIKE N'%'+@Q+N'%' OR EXISTS(SELECT 1 FROM dbo.IvArticulo f WHERE f.Id=a.ArticuloId AND f.CodigoReferencia=@Q));
  SELECT * FROM #Alertas ORDER BY CASE Prioridad WHEN N'Critica' THEN 0 WHEN N'Alta' THEN 1 ELSE 2 END,Fecha,Clase,RegistroId OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;
  SELECT COUNT(*) Total FROM #Alertas;
  SELECT COUNT(*) Total,ISNULL(SUM(CASE WHEN Prioridad=N'Critica' THEN 1 ELSE 0 END),0) Criticas,ISNULL(SUM(CASE WHEN Prioridad=N'Alta' THEN 1 ELSE 0 END),0) Altas,ISNULL(SUM(CASE WHEN Prioridad=N'Media' THEN 1 ELSE 0 END),0) Medias FROM #Alertas;RETURN;
 END;
 IF @Vista=N'Puntos'
 BEGIN
  SELECT r.*,b.Nombre Bodega FROM dbo.IvRangoAmbiental r JOIN dbo.IvBodega b ON b.Id=r.BodegaId WHERE r.Activo=1 AND b.Activo=1 ORDER BY b.Nombre,r.Punto;RETURN;
 END;
 IF @Vista IN(N'Rangos',N'Rango')
 BEGIN
  SELECT r.*,b.Nombre Bodega,(SELECT COUNT(*) FROM dbo.IvLecturaAmbiental WHERE RangoId=r.Id AND Estado=N'Pendiente') Pendientes INTO #Rangos FROM dbo.IvRangoAmbiental r JOIN dbo.IvBodega b ON b.Id=r.BodegaId WHERE (@Vista<>N'Rango' OR r.Id=@Id) AND (@BodegaId IS NULL OR r.BodegaId=@BodegaId) AND (@Estado IS NULL OR @Estado=N'activo' AND r.Activo=1 OR @Estado=N'inactivo' AND r.Activo=0) AND (@Q IS NULL OR r.Punto LIKE N'%'+@Q+N'%' OR b.Nombre LIKE N'%'+@Q+N'%');
  SELECT * FROM #Rangos ORDER BY Bodega,Punto,Id OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #Rangos;RETURN;
 END;
 IF @Vista IN(N'Lecturas',N'Lectura')
 BEGIN
  SELECT l.*,r.Punto,b.Id BodegaId,b.Nombre Bodega,u.usuario Responsable,g.usuario ResponsableGestion INTO #Lecturas FROM dbo.IvLecturaAmbiental l JOIN dbo.IvRangoAmbiental r ON r.Id=l.RangoId JOIN dbo.IvBodega b ON b.Id=r.BodegaId LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=l.UsuarioId LEFT JOIN SigavSeguridad.dbo.Usuarios g ON g.idCliente=l.GestionUsuarioId WHERE (@Vista<>N'Lectura' OR l.Id=@Id) AND (@BodegaId IS NULL OR b.Id=@BodegaId) AND (@Estado IS NULL OR l.Estado=@Estado) AND (@Desde IS NULL OR l.Fecha>=TODATETIMEOFFSET(CONVERT(datetime2,@Desde),'-05:00')) AND (@Hasta IS NULL OR l.Fecha<TODATETIMEOFFSET(DATEADD(day,1,CONVERT(datetime2,@Hasta)),'-05:00')) AND (@Q IS NULL OR r.Punto LIKE N'%'+@Q+N'%' OR b.Nombre LIKE N'%'+@Q+N'%' OR l.Equipo LIKE N'%'+@Q+N'%' OR l.Observacion LIKE N'%'+@Q+N'%');
  SELECT * FROM #Lecturas ORDER BY Fecha DESC,Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;SELECT COUNT(*) Total FROM #Lecturas;
  SELECT COUNT(*) Total,ISNULL(SUM(CASE WHEN Estado=N'Pendiente' THEN 1 ELSE 0 END),0) Pendientes,ISNULL(SUM(CASE WHEN Estado=N'Resuelta' THEN 1 ELSE 0 END),0) Resueltas,ISNULL(SUM(CASE WHEN Estado=N'EnRango' THEN 1 ELSE 0 END),0) EnRango FROM #Lecturas;RETURN;
 END;
END;
GO
