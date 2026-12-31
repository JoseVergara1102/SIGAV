-- Preparación operativa autónoma. No contiene conexiones ni consultas a sistemas de origen.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'Instala los controles en SigavInventario.',1;
IF OBJECT_ID(N'dbo.IvNivelBodega') IS NULL
 CREATE TABLE dbo.IvNivelBodega(Id int IDENTITY PRIMARY KEY,BodegaId int NOT NULL REFERENCES dbo.IvBodega(Id),ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),Minimo decimal(18,4) NOT NULL,Maximo decimal(18,4) NOT NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion,UNIQUE(BodegaId,ArticuloId),CHECK(Minimo>=0 AND (Maximo=0 OR Maximo>=Minimo)));
IF OBJECT_ID(N'dbo.IvPeriodo') IS NULL
 CREATE TABLE dbo.IvPeriodo(Periodo date PRIMARY KEY,Cerrado bit NOT NULL,FechaCambio datetimeoffset NOT NULL,UsuarioId int NOT NULL,Motivo nvarchar(500) NOT NULL,Version rowversion,CHECK(DAY(Periodo)=1));
IF OBJECT_ID(N'dbo.IvCierreSaldo') IS NULL
 CREATE TABLE dbo.IvCierreSaldo(Periodo date NOT NULL REFERENCES dbo.IvPeriodo(Periodo),SaldoId int NOT NULL REFERENCES dbo.IvSaldo(Id),Cantidad decimal(18,4) NOT NULL,Valor decimal(24,6) NOT NULL,UltimoMovimientoId bigint NOT NULL REFERENCES dbo.IvMovimiento(Id),PRIMARY KEY(Periodo,SaldoId));
IF COL_LENGTH(N'dbo.IvArticulo',N'Fabricante') IS NULL ALTER TABLE dbo.IvArticulo ADD Fabricante nvarchar(120) NULL,Presentacion nvarchar(120) NULL,Concentracion nvarchar(80) NULL,PrincipioActivo nvarchar(180) NULL,CodigoAtc nvarchar(30) NULL,Refrigerado bit NOT NULL CONSTRAINT DF_IvArticulo_Refrigerado DEFAULT 0,VigenciaRegistro date NULL;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ExigirPeriodo @Fecha date
AS
BEGIN
 SET NOCOUNT ON;
 IF @Fecha IS NULL THROW 51203,N'El movimiento no tiene fecha válida.',1;
 IF EXISTS(SELECT 1 FROM dbo.IvPeriodo WHERE Periodo>=DATEFROMPARTS(YEAR(@Fecha),MONTH(@Fecha),1) AND Cerrado=1) THROW 51206,N'El periodo de inventario o un cierre posterior está cerrado. Solicita su reapertura antes de afectar existencias.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_NivelBodega @UsuarioId int,@Id int=0,@BodegaId int,@ArticuloId int,@Minimo decimal(18,4),@Maximo decimal(18,4),@Activo bit,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.reposicion',@Accion;
 IF @Minimo IS NULL OR @Maximo IS NULL OR @Activo IS NULL OR @Minimo<0 OR (@Maximo<>0 AND @Maximo<@Minimo) THROW 51203,N'El máximo debe ser cero o mayor o igual al mínimo.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Id=@BodegaId AND (@Activo=0 OR Activo=1)) OR NOT EXISTS(SELECT 1 FROM dbo.IvArticulo WHERE Id=@ArticuloId AND (@Activo=0 OR Activo=1)) THROW 51203,N'La regla activa requiere una bodega y un artículo activos.',1;
 IF @Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.IvNivelBodega WHERE Id=@Id AND Version=@Version) THROW 51204,N'La regla cambió. Recarga antes de guardar.',1;
 IF EXISTS(SELECT 1 FROM dbo.IvNivelBodega WHERE BodegaId=@BodegaId AND ArticuloId=@ArticuloId AND Id<>@Id) THROW 51203,N'Ya existe una regla para ese artículo y bodega. Edita el registro existente.',1;
 IF @Id=0 BEGIN INSERT dbo.IvNivelBodega(BodegaId,ArticuloId,Minimo,Maximo,Activo) VALUES(@BodegaId,@ArticuloId,@Minimo,@Maximo,@Activo);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.IvNivelBodega SET BodegaId=@BodegaId,ArticuloId=@ArticuloId,Minimo=@Minimo,Maximo=@Maximo,Activo=@Activo WHERE Id=@Id;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'NivelBodega',@Id,@Accion,(SELECT n.* FROM dbo.IvNivelBodega n WHERE n.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Periodo @UsuarioId int,@Periodo date,@Cerrar bit,@Motivo nvarchar(500),@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.periodos',N'Aprobar';
 IF @Periodo IS NULL OR DAY(@Periodo)<>1 OR @Cerrar IS NULL OR NULLIF(LTRIM(RTRIM(@Motivo)),N'') IS NULL THROW 51203,N'Selecciona un periodo e indica el motivo del cambio.',1;
 IF @Periodo>=DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1) THROW 51203,N'Solo se pueden cerrar periodos de meses finalizados.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Iv_Bloqueo;
 DECLARE @Actual binary(8),@Cerrado bit,@Fin date=EOMONTH(@Periodo);
 SELECT @Actual=Version,@Cerrado=Cerrado FROM dbo.IvPeriodo WHERE Periodo=@Periodo;
 IF (@Actual IS NOT NULL AND (@Version IS NULL OR @Version<>@Actual)) OR (@Actual IS NULL AND @Version IS NOT NULL) THROW 51204,N'El periodo cambió. Recarga antes de continuar.',1;
 IF ISNULL(@Cerrado,0)=@Cerrar THROW 51203,N'El periodo ya tiene el estado solicitado.',1;
 IF @Cerrar=1 AND (EXISTS(SELECT 1 FROM dbo.IvDocumento WHERE Fecha BETWEEN @Periodo AND @Fin AND Estado=N'Borrador') OR EXISTS(SELECT 1 FROM dbo.IvConteo WHERE Fecha BETWEEN @Periodo AND @Fin AND Estado=N'Borrador')) THROW 51203,N'Hay documentos o conteos en borrador en el periodo. Resuélvelos antes de cerrar.',1;
 -- Un cierre posterior es una fotografía que depende de este periodo.
 IF EXISTS(SELECT 1 FROM dbo.IvPeriodo WHERE Periodo>@Periodo AND Cerrado=1) THROW 51203,N'Existe un cierre posterior. Reabre los periodos posteriores antes de modificar este cierre.',1;
 IF @Actual IS NULL INSERT dbo.IvPeriodo(Periodo,Cerrado,FechaCambio,UsuarioId,Motivo) VALUES(@Periodo,@Cerrar,SYSDATETIMEOFFSET(),@UsuarioId,@Motivo);
 ELSE UPDATE dbo.IvPeriodo SET Cerrado=@Cerrar,FechaCambio=SYSDATETIMEOFFSET(),UsuarioId=@UsuarioId,Motivo=@Motivo WHERE Periodo=@Periodo;
 DELETE dbo.IvCierreSaldo WHERE Periodo=@Periodo;
 IF @Cerrar=1
  INSERT dbo.IvCierreSaldo(Periodo,SaldoId,Cantidad,Valor,UltimoMovimientoId)
  SELECT @Periodo,s.Id,x.SaldoCantidad,x.SaldoValor,x.Id FROM dbo.IvSaldo s CROSS APPLY(SELECT TOP(1) m.Id,m.SaldoCantidad,m.SaldoValor FROM dbo.IvMovimiento m JOIN dbo.IvDocumento d ON d.Id=m.DocumentoId WHERE m.SaldoId=s.Id AND d.Fecha<=@Fin ORDER BY m.Id DESC)x;
 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,N'Periodo',YEAR(@Periodo)*100+MONTH(@Periodo),CASE WHEN @Cerrar=1 THEN N'Cerrar' ELSE N'Reabrir' END,(SELECT p.*,(SELECT COUNT(*) FROM dbo.IvCierreSaldo WHERE Periodo=@Periodo) Saldos,(SELECT SUM(Valor) FROM dbo.IvCierreSaldo WHERE Periodo=@Periodo) Valor FROM dbo.IvPeriodo p WHERE p.Periodo=@Periodo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 COMMIT;SELECT YEAR(@Periodo)*100+MONTH(@Periodo) Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;EXEC dbo.usp_Iv_RegistrarError @UsuarioId;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Planificacion @UsuarioId int,@Vista nvarchar(20),@Q nvarchar(150)=NULL,@BodegaId int=NULL,@Id int=NULL,@Anio int=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Modulo nvarchar(80)=CASE WHEN @Vista=N'Periodos' THEN N'inv.periodos' ELSE N'inv.reposicion' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,@Modulo,N'Consultar';
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 IF @Vista=N'Niveles'
 BEGIN
  SELECT n.*,a.Codigo,a.Nombre Articulo,u.Nombre Unidad,b.Nombre Bodega,ISNULL(s.Fisico,0) Fisico,ISNULL(s.Vencido,0) Vencido,ISNULL(s.Utilizable,0) Utilizable,
   CASE WHEN n.Activo=0 THEN N'Inactivo' WHEN ISNULL(s.Utilizable,0)<n.Minimo THEN N'Bajo mínimo' WHEN n.Maximo>0 AND ISNULL(s.Utilizable,0)>n.Maximo THEN N'Sobre máximo' ELSE N'En rango' END Estado,
   CASE WHEN n.Activo=1 AND ISNULL(s.Utilizable,0)<n.Minimo THEN CASE WHEN n.Maximo>0 THEN n.Maximo ELSE n.Minimo END-ISNULL(s.Utilizable,0) ELSE 0 END Reponer
  FROM dbo.IvNivelBodega n JOIN dbo.IvArticulo a ON a.Id=n.ArticuloId JOIN dbo.IvCatalogo u ON u.Id=a.UnidadId JOIN dbo.IvBodega b ON b.Id=n.BodegaId
  OUTER APPLY(SELECT SUM(Cantidad) Fisico,SUM(CASE WHEN Vence<>CONVERT(date,'19000101') AND Vence<CONVERT(date,GETDATE()) THEN Cantidad ELSE 0 END) Vencido,SUM(CASE WHEN Vence=CONVERT(date,'19000101') OR Vence>=CONVERT(date,GETDATE()) THEN Cantidad ELSE 0 END) Utilizable FROM dbo.IvSaldo WHERE ArticuloId=n.ArticuloId AND BodegaId=n.BodegaId)s
  WHERE (@Id IS NULL OR n.Id=@Id) AND (@BodegaId IS NULL OR n.BodegaId=@BodegaId) AND (@Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR b.Nombre LIKE N'%'+@Q+N'%')
  ORDER BY CASE WHEN n.Activo=1 AND ISNULL(s.Utilizable,0)<n.Minimo THEN 0 ELSE 1 END,a.Nombre,b.Nombre OFFSET ((@Pagina-1)*20) ROWS FETCH NEXT 20 ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.IvNivelBodega n JOIN dbo.IvArticulo a ON a.Id=n.ArticuloId JOIN dbo.IvBodega b ON b.Id=n.BodegaId WHERE (@Id IS NULL OR n.Id=@Id) AND (@BodegaId IS NULL OR n.BodegaId=@BodegaId) AND (@Q IS NULL OR a.Nombre LIKE N'%'+@Q+N'%' OR a.Codigo LIKE N'%'+@Q+N'%' OR b.Nombre LIKE N'%'+@Q+N'%');
  RETURN;
 END;
 IF @Vista=N'Periodos'
 BEGIN
  SET @Anio=ISNULL(@Anio,YEAR(GETDATE()));IF @Anio NOT BETWEEN 2000 AND 2100 THROW 51203,N'El año no está dentro del rango permitido.',1;
  SELECT DATEFROMPARTS(@Anio,v.Mes,1) Periodo,ISNULL(p.Cerrado,0) Cerrado,p.FechaCambio,p.Motivo,p.Version,usr.nombre Usuario,ISNULL(c.Saldos,0) Saldos,ISNULL(c.Valor,0) Valor FROM(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12))v(Mes) LEFT JOIN dbo.IvPeriodo p ON p.Periodo=DATEFROMPARTS(@Anio,v.Mes,1) LEFT JOIN SigavSeguridad.dbo.Usuarios usr ON usr.idCliente=p.UsuarioId OUTER APPLY(SELECT COUNT(*) Saldos,SUM(Valor) Valor FROM dbo.IvCierreSaldo WHERE Periodo=p.Periodo)c ORDER BY v.Mes;
  SELECT 12 Total;
  RETURN;
 END;
 THROW 51203,N'Consulta de planificación no disponible.',1;
END;
GO
