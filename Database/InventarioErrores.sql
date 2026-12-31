-- Registro de errores de los procesos de Inventario. Se consulta directamente: SELECT * FROM dbo.vw_Iv_Errores ORDER BY Id DESC;
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'El registro de errores pertenece a SigavInventario.',1;
IF OBJECT_ID(N'dbo.IvErrorProceso') IS NULL
 CREATE TABLE dbo.IvErrorProceso(Id bigint IDENTITY PRIMARY KEY,Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Llamada nvarchar(128) NULL,Proceso nvarchar(128) NULL,Linea int NULL,Numero int NOT NULL,Mensaje nvarchar(2048) NOT NULL,Datos nvarchar(max) NULL,Aplicacion nvarchar(128) NULL,Equipo nvarchar(128) NULL,Revisado datetimeoffset NULL,RevisadoPor int NULL,Solucion nvarchar(500) NULL);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.IvErrorProceso') AND name=N'IX_IvErrorProceso_Fecha') CREATE INDEX IX_IvErrorProceso_Fecha ON dbo.IvErrorProceso(Fecha DESC) INCLUDE(Numero,Revisado);
GO
CREATE OR ALTER VIEW dbo.vw_Iv_Errores
AS
 SELECT e.Id,e.Fecha,CASE WHEN e.Numero BETWEEN 51200 AND 51299 THEN N'Validación' ELSE N'Sistema' END Clase,e.Llamada,e.Proceso,e.Linea,e.Numero,e.Mensaje,e.Datos,e.UsuarioId,u.usuario Usuario,e.Aplicacion,e.Equipo,e.Revisado,r.usuario RevisadoPor,e.Solucion
 FROM dbo.IvErrorProceso e LEFT JOIN SigavSeguridad.dbo.Usuarios u ON u.idCliente=e.UsuarioId LEFT JOIN SigavSeguridad.dbo.Usuarios r ON r.idCliente=e.RevisadoPor;
GO
-- Se llama dentro del CATCH, después de deshacer la transacción: así el error permanece aunque la operación se revierta.
-- La aplicación lo llama otra vez con los datos enviados; ese segundo aviso completa la misma fila y no la duplica.
CREATE OR ALTER PROCEDURE dbo.usp_Iv_RegistrarError @UsuarioId int,@Llamada nvarchar(128)=NULL,@Numero int=NULL,@Mensaje nvarchar(2048)=NULL,@Proceso nvarchar(128)=NULL,@Linea int=NULL,@Datos nvarchar(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;
 SELECT @Numero=COALESCE(@Numero,ERROR_NUMBER()),@Mensaje=COALESCE(@Mensaje,ERROR_MESSAGE()),@Proceso=COALESCE(@Proceso,ERROR_PROCEDURE()),@Linea=COALESCE(@Linea,ERROR_LINE());
 IF @Numero IS NULL OR XACT_STATE()=-1 RETURN;
 DECLARE @Id bigint;
 SELECT TOP(1) @Id=Id FROM dbo.IvErrorProceso WHERE UsuarioId=ISNULL(@UsuarioId,0) AND Numero=@Numero AND Mensaje=@Mensaje AND Datos IS NULL AND Fecha>=DATEADD(second,-5,SYSDATETIMEOFFSET()) ORDER BY Id DESC;
 IF @Id IS NOT NULL UPDATE dbo.IvErrorProceso SET Llamada=COALESCE(@Llamada,Llamada),Datos=@Datos WHERE Id=@Id;
 ELSE INSERT dbo.IvErrorProceso(UsuarioId,Llamada,Proceso,Linea,Numero,Mensaje,Datos,Aplicacion,Equipo) VALUES(ISNULL(@UsuarioId,0),@Llamada,@Proceso,@Linea,@Numero,ISNULL(@Mensaje,N'Sin mensaje'),@Datos,APP_NAME(),HOST_NAME());
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_Errores @UsuarioId int,@Accion nvarchar(20)=N'Consultar',@Id bigint=NULL,@Q nvarchar(150)=NULL,@Estado nvarchar(20)=NULL,@Tipo nvarchar(20)=NULL,@Desde date=NULL,@Hasta date=NULL,@Solucion nvarchar(500)=NULL,@Pagina int=1
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Revisar' THEN N'Editar' ELSE N'Consultar' END;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.auditoria',@Permiso;
 IF @Accion=N'Revisar'
 BEGIN
  IF LEN(ISNULL(LTRIM(RTRIM(@Solucion)),N''))<5 THROW 51203,N'Describe cómo se atendió el error.',1;
  UPDATE dbo.IvErrorProceso SET Revisado=SYSDATETIMEOFFSET(),RevisadoPor=@UsuarioId,Solucion=@Solucion WHERE Id=@Id;
  IF @@ROWCOUNT=0 THROW 51204,N'El error ya no existe.',1;
  SELECT @Id Id;RETURN;
 END;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Estado=NULLIF(@Estado,N'');SET @Tipo=NULLIF(@Tipo,N'');SET @Pagina=CASE WHEN @Pagina<1 THEN 1 WHEN @Pagina>100000 THEN 100000 ELSE @Pagina END;
 SELECT * INTO #E FROM dbo.vw_Iv_Errores WHERE (@Id IS NULL OR Id=@Id) AND (@Tipo IS NULL OR Clase=@Tipo) AND (@Estado IS NULL OR @Estado=N'pendiente' AND Revisado IS NULL OR @Estado=N'revisado' AND Revisado IS NOT NULL) AND (@Desde IS NULL OR CONVERT(date,Fecha)>=@Desde) AND (@Hasta IS NULL OR CONVERT(date,Fecha)<=@Hasta) AND (@Q IS NULL OR Mensaje LIKE N'%'+@Q+N'%' OR Proceso LIKE N'%'+@Q+N'%' OR Llamada LIKE N'%'+@Q+N'%' OR Usuario LIKE N'%'+@Q+N'%');
 DECLARE @Salto int=(@Pagina-1)*20;
 SELECT * FROM #E ORDER BY Id DESC OFFSET @Salto ROWS FETCH NEXT 20 ROWS ONLY;
 SELECT COUNT(*) Total FROM #E;
 SELECT COUNT(*) Errores,ISNULL(SUM(CASE WHEN Clase=N'Sistema' THEN 1 ELSE 0 END),0) Sistema,ISNULL(SUM(CASE WHEN Revisado IS NULL THEN 1 ELSE 0 END),0) Pendientes FROM #E;
END;
GO
