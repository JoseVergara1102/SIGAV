SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.SigavConsulta',N'U') IS NULL
 CREATE TABLE dbo.SigavConsulta(
  Clave char(64) NOT NULL PRIMARY KEY,Origen nvarchar(500) NOT NULL,Texto nvarchar(max) NOT NULL,Declaraciones nvarchar(max) NOT NULL,
  Activa bit NOT NULL CONSTRAINT DF_SigavConsulta_Activa DEFAULT(1),Creada datetimeoffset NOT NULL CONSTRAINT DF_SigavConsulta_Creada DEFAULT(SYSDATETIMEOFFSET()),
  Actualizada datetimeoffset NULL,Version rowversion NOT NULL
 );
IF OBJECT_ID(N'dbo.SigavConsultaConfiguracion',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SigavConsultaConfiguracion(Id int NOT NULL PRIMARY KEY,PermitirRegistro bit NOT NULL);
 INSERT dbo.SigavConsultaConfiguracion VALUES(1,1);
END;
IF OBJECT_ID(N'dbo.SigavConsultaRevision',N'U') IS NULL
 CREATE TABLE dbo.SigavConsultaRevision(Id bigint IDENTITY PRIMARY KEY,Clave char(64) NOT NULL,Fecha datetimeoffset NOT NULL,
  Usuario nvarchar(100) NOT NULL,Motivo nvarchar(1000) NOT NULL,TextoAnterior nvarchar(max) NOT NULL,TextoNuevo nvarchar(max) NOT NULL,
  DeclaracionesAnteriores nvarchar(max) NOT NULL,DeclaracionesNuevas nvarchar(max) NOT NULL);
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sigav_Consultar
 @Clave char(64),@TextoInicial nvarchar(max),@DeclaracionesIniciales nvarchar(max),@Datos nvarchar(max),@Origen nvarchar(500)
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Texto nvarchar(max),@Declaraciones nvarchar(max),@Activa bit;
 SELECT @Texto=Texto,@Declaraciones=Declaraciones,@Activa=Activa FROM dbo.SigavConsulta WITH(READCOMMITTED) WHERE Clave=@Clave;
 IF @Texto IS NULL
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.SigavConsultaConfiguracion WHERE Id=1 AND PermitirRegistro=1)
   THROW 50001,N''Consulta no registrada en el catálogo SQL. Revisa la migración de consultas.'',1;
  IF @Clave IS NULL OR @Clave LIKE ''%[^0-9A-F]%'' OR ISJSON(@Datos)<>1 OR @TextoInicial IS NULL
   THROW 50001,N''Contrato de consulta inválido.'',1;
  -- Solo registra plantillas recibidas de la capa de datos de la aplicación; nunca parámetros de usuario.
  BEGIN TRY
   BEGIN TRANSACTION;
   IF NOT EXISTS(SELECT 1 FROM dbo.SigavConsulta WITH(UPDLOCK,HOLDLOCK) WHERE Clave=@Clave)
    INSERT dbo.SigavConsulta(Clave,Origen,Texto,Declaraciones)VALUES(@Clave,COALESCE(@Origen,N''''),@TextoInicial,@DeclaracionesIniciales);
   SELECT @Texto=Texto,@Declaraciones=Declaraciones,@Activa=Activa FROM dbo.SigavConsulta WHERE Clave=@Clave;
   COMMIT;
  END TRY
  BEGIN CATCH
   IF @@TRANCOUNT>0 ROLLBACK;
   THROW;
  END CATCH;
 END;
 IF @Activa=0 THROW 50001,N''Esta consulta está deshabilitada en la base de datos.'',1;
 IF ISJSON(@Datos)<>1 THROW 50001,N''Parámetros de consulta inválidos.'',1;
 DECLARE @Ejecucion nvarchar(max)=@Declaraciones+NCHAR(10)+@Texto;
 EXEC sys.sp_executesql @Ejecucion,N''@sigavDatos nvarchar(max)'',@sigavDatos=@Datos;
END');

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sigav_ActualizarConsulta
 @Clave char(64),@Texto nvarchar(max),@Version binary(8),@Usuario nvarchar(100),@Motivo nvarchar(1000),@Declaraciones nvarchar(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF NULLIF(LTRIM(RTRIM(@Texto)),N'''') IS NULL OR NULLIF(LTRIM(RTRIM(@Usuario)),N'''') IS NULL OR NULLIF(LTRIM(RTRIM(@Motivo)),N'''') IS NULL
  THROW 50001,N''Indica consulta, responsable y motivo de la corrección.'',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @Antes nvarchar(max),@ParametrosAntes nvarchar(max);
 SELECT @Antes=Texto,@ParametrosAntes=Declaraciones FROM dbo.SigavConsulta WITH(UPDLOCK,HOLDLOCK) WHERE Clave=@Clave AND Version=@Version;
 IF @Antes IS NULL THROW 50001,N''La consulta no existe o cambió. Recarga su versión.'',1;
 SET @Declaraciones=COALESCE(@Declaraciones,@ParametrosAntes);
 UPDATE dbo.SigavConsulta SET Texto=@Texto,Declaraciones=@Declaraciones,Actualizada=SYSDATETIMEOFFSET() WHERE Clave=@Clave;
 INSERT dbo.SigavConsultaRevision(Clave,Fecha,Usuario,Motivo,TextoAnterior,TextoNuevo,DeclaracionesAnteriores,DeclaracionesNuevas)
  VALUES(@Clave,SYSDATETIMEOFFSET(),@Usuario,@Motivo,@Antes,@Texto,@ParametrosAntes,@Declaraciones);
 COMMIT;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH;
END');

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPostulacion_CambiarEleccion @Id int,@EleccionId int
AS BEGIN SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.ThPostulacion SET EleccionId=@EleccionId WHERE Id=@Id;
END');
