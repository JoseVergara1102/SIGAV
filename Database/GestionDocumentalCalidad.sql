-- Gestión documental de Calidad: lectura por usuario, aprobación y nueva versión.
-- Se instala después de ActualizarCalidad.sql y FormatosIndicadores.sql. Se puede ejecutar más de una vez.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.usp_Sigav_Acceso',N'P') IS NULL THROW 51700,N'Instala antes FormatosIndicadores.sql.',1;
-- Se lee una versión: cuando el documento cambia de versión vuelve a quedar por leer.
IF OBJECT_ID(N'dbo.CalLecturas',N'U') IS NULL
 CREATE TABLE dbo.CalLecturas(RegistroId int NOT NULL CONSTRAINT FK_CalLecturas_Registro REFERENCES dbo.CalRegistros(Id),
  UsuarioId int NOT NULL,Revision nvarchar(30) NOT NULL,Fecha datetimeoffset NOT NULL,CONSTRAINT PK_CalLecturas PRIMARY KEY(UsuarioId,RegistroId));
GO
-- @Ids: arreglo JSON de identificadores; NULL marca todos los documentos en revisión.
CREATE OR ALTER PROCEDURE dbo.usp_Cal_DocumentoLeer @UsuarioId int,@Ids nvarchar(max)=NULL,@Leido bit=1,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'cal.documentos',N'Consultar';
  DECLARE @D TABLE(Id int PRIMARY KEY,Revision nvarchar(30));
  INSERT @D SELECT r.Id,ISNULL(r.Revision,N'') FROM dbo.CalRegistros r WHERE r.Tipo=N'documentos'
   AND(@Ids IS NULL AND r.Estado=N'En revisión' OR r.Id IN(SELECT TRY_CAST(value AS int) FROM OPENJSON(@Ids)));
  IF @Ids IS NOT NULL AND NOT EXISTS(SELECT 1 FROM @D) THROW 51703,N'Selecciona al menos un documento.',1;
  DECLARE @N int;
  BEGIN TRAN;
  IF @Leido=1
  BEGIN
   UPDATE l SET Revision=d.Revision,Fecha=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time' FROM dbo.CalLecturas l WITH(UPDLOCK,HOLDLOCK) JOIN @D d ON d.Id=l.RegistroId WHERE l.UsuarioId=@UsuarioId AND l.Revision<>d.Revision;
   SET @N=@@ROWCOUNT;
   INSERT dbo.CalLecturas(RegistroId,UsuarioId,Revision,Fecha) SELECT d.Id,@UsuarioId,d.Revision,SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time' FROM @D d
    WHERE NOT EXISTS(SELECT 1 FROM dbo.CalLecturas l WITH(UPDLOCK,HOLDLOCK) WHERE l.UsuarioId=@UsuarioId AND l.RegistroId=d.Id);
   SET @N+=@@ROWCOUNT;
  END
  ELSE BEGIN DELETE l FROM dbo.CalLecturas l JOIN @D d ON d.Id=l.RegistroId WHERE l.UsuarioId=@UsuarioId;SET @N=@@ROWCOUNT;END;
  COMMIT;
  SELECT @N Total;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,N'documentos:leer',@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Termina el proceso: todos los documentos elegidos quedan aprobados o no se aprueba ninguno.
CREATE OR ALTER PROCEDURE dbo.usp_Cal_DocumentoAprobar @UsuarioId int,@Ids nvarchar(max),@Nota nvarchar(2000)=NULL,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'cal.documentos',N'Aprobar';
  DECLARE @Usuario nvarchar(100),@Nombre nvarchar(200),@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time',@M nvarchar(2000);
  SELECT @Usuario=usuario,@Nombre=LEFT(nombre,150) FROM dbo.Usuarios WHERE idCliente=@UsuarioId;
  SET @Nota=ISNULL(NULLIF(LTRIM(RTRIM(@Nota)),N''),N'Documento revisado y aprobado.');
  BEGIN TRAN;
  DECLARE @D TABLE(Id int PRIMARY KEY,Codigo nvarchar(40),Estado nvarchar(20));
  INSERT @D SELECT r.Id,r.Codigo,r.Estado FROM dbo.CalRegistros r WITH(UPDLOCK,HOLDLOCK) WHERE r.Tipo=N'documentos' AND r.Id IN(SELECT TRY_CAST(value AS int) FROM OPENJSON(@Ids));
  IF NOT EXISTS(SELECT 1 FROM @D) THROW 51703,N'Selecciona al menos un documento.',1;
  SELECT @M=STRING_AGG(Codigo,N', ') FROM @D WHERE Estado IN(N'Cerrado',N'Anulado');
  IF @M IS NOT NULL BEGIN SET @M=LEFT(N'Ya están finalizados: '+@M,1900)+N'.';THROW 51703,@M,1;END;
  SELECT @M=STRING_AGG(d.Codigo,N', ') FROM @D d JOIN dbo.CalRegistros r ON r.Id=d.Id WHERE NULLIF(r.Enlace,N'') IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.CalEvidencias e WHERE e.RegistroId=d.Id);
  IF @M IS NOT NULL BEGIN SET @M=LEFT(N'Adjunta el archivo antes de aprobar: '+@M,1900)+N'.';THROW 51703,@M,1;END;
  IF EXISTS(SELECT 1 FROM dbo.CalConfiguracion WHERE ExigirCompromisosCerrados=1)
  BEGIN
   SELECT @M=STRING_AGG(d.Codigo,N', ') FROM @D d WHERE EXISTS(SELECT 1 FROM dbo.CalCompromisos c WHERE c.RegistroId=d.Id AND c.Completado=0);
   IF @M IS NOT NULL BEGIN SET @M=LEFT(N'Tienen compromisos pendientes: '+@M,1900)+N'.';THROW 51703,@M,1;END;
  END;
  -- Los que atienden un ticket se cierran desde su seguimiento, que también resuelve el caso.
  SELECT @M=STRING_AGG(d.Codigo,N', ') FROM @D d WHERE EXISTS(SELECT 1 FROM dbo.CalVinculos v WHERE v.RegistroId=d.Id AND v.Fuente=N'ticket' AND v.Sincronizar=1 AND v.Retirado=0);
  IF @M IS NOT NULL BEGIN SET @M=LEFT(N'Atienden un ticket y se cierran desde su seguimiento: '+@M,1900)+N'.';THROW 51703,@M,1;END;
  UPDATE r SET Estado=N'Cerrado',Analisis=ISNULL(NULLIF(r.Analisis,N''),@Nota),Actualizado=@Ahora,
   DatosJson=JSON_MODIFY(JSON_MODIFY(r.DatosJson,'$.aprobador',@Nombre),'$.revisor',ISNULL(NULLIF(JSON_VALUE(r.DatosJson,'$.revisor'),N''),@Nombre))
  FROM dbo.CalRegistros r JOIN @D d ON d.Id=r.Id;
  INSERT dbo.CalSeguimientos(RegistroId,Fecha,Usuario,Nota,Estado) SELECT Id,@Ahora,@Usuario,N'Documento aprobado. '+@Nota,N'Cerrado' FROM @D;
  DELETE l FROM dbo.CalLecturas l JOIN @D d ON d.Id=l.RegistroId WHERE l.UsuarioId=@UsuarioId;
  INSERT dbo.CalLecturas(RegistroId,UsuarioId,Revision,Fecha) SELECT r.Id,@UsuarioId,ISNULL(r.Revision,N''),@Ahora FROM dbo.CalRegistros r JOIN @D d ON d.Id=r.Id;
  DECLARE @N int=(SELECT COUNT(*) FROM @D),@J nvarchar(max)=(SELECT Codigo FROM @D FOR JSON PATH);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'CalRegistro',N'Approved',N'documentos:aprobar',@J,@Ip;
  COMMIT;
  SELECT @N Total;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,N'documentos:aprobar',@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Reabre un documento aprobado con otra versión y conserva la anterior para consulta.
CREATE OR ALTER PROCEDURE dbo.usp_Cal_DocumentoNuevaVersion @UsuarioId int,@Id int,@Version binary(8)=NULL,@Revision nvarchar(30),@Motivo nvarchar(2000),@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(100)=CONCAT(N'documentos:version:',@Id);
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'cal.documentos',N'Editar';
  SELECT @Revision=NULLIF(LTRIM(RTRIM(@Revision)),N''),@Motivo=NULLIF(LTRIM(RTRIM(@Motivo)),N'');
  IF @Revision IS NULL OR @Motivo IS NULL THROW 51703,N'Indica la nueva versión y el motivo del cambio.',1;
  DECLARE @Actual binary(8),@Estado nvarchar(20),@Anterior nvarchar(30),@Usuario nvarchar(100)=(SELECT usuario FROM dbo.Usuarios WHERE idCliente=@UsuarioId),@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time';
  BEGIN TRAN;
  SELECT @Actual=Version,@Estado=Estado,@Anterior=ISNULL(Revision,N'') FROM dbo.CalRegistros WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id AND Tipo=N'documentos';
  IF @Actual IS NULL THROW 51703,N'El documento no existe.',1;
  IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
  IF @Estado<>N'Cerrado' THROW 51703,N'Solo un documento aprobado admite una nueva versión.',1;
  IF @Revision=@Anterior THROW 51703,N'La nueva versión debe ser distinta de la actual.',1;
  INSERT dbo.CalRevisiones(RegistroId,DatosJson,Usuario,Fecha) SELECT @Id,(SELECT r.* FROM dbo.CalRegistros r WHERE r.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Usuario,@Ahora;
  UPDATE dbo.CalRegistros SET Estado=N'En gestión',Revision=@Revision,Analisis=NULL,Actualizado=@Ahora,DatosJson=JSON_MODIFY(JSON_MODIFY(DatosJson,'$.aprobador',N''),'$.revisor',N'') WHERE Id=@Id;
  INSERT dbo.CalSeguimientos(RegistroId,Fecha,Usuario,Nota,Estado) VALUES(@Id,@Ahora,@Usuario,N'Nueva versión '+@Revision+N' (antes '+@Anterior+N'). '+@Motivo,N'En gestión');
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'CalRegistro',N'Modified',@Ref,NULL,@Ip;
  COMMIT;
  SELECT 1 Total;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Elimina por completo un documento que nunca se aprobó. La auditoría conserva quién, qué y por qué; devuelve los archivos por borrar del disco.
CREATE OR ALTER PROCEDURE dbo.usp_Cal_DocumentoEliminar @UsuarioId int,@Id int,@Version binary(8)=NULL,@Motivo nvarchar(2000)=NULL,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(100)=CONCAT(N'documentos:eliminar:',@Id);
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'cal.documentos',N'Eliminar';
  SET @Motivo=NULLIF(LTRIM(RTRIM(@Motivo)),N'');
  IF @Motivo IS NULL THROW 51703,N'Escribe el motivo de la eliminación.',1;
  DECLARE @Actual binary(8),@Estado nvarchar(20),@J nvarchar(max);
  BEGIN TRAN;
  SELECT @Actual=Version,@Estado=Estado FROM dbo.CalRegistros WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id AND Tipo=N'documentos';
  IF @Actual IS NULL THROW 51703,N'El documento no existe.',1;
  IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
  IF @Estado=N'Cerrado' OR EXISTS(SELECT 1 FROM dbo.CalSeguimientos WHERE RegistroId=@Id AND Estado=N'Cerrado') THROW 51703,N'Un documento que ya fue aprobado se conserva y no se puede eliminar.',1;
  IF EXISTS(SELECT 1 FROM dbo.CalVinculos WITH(UPDLOCK,HOLDLOCK) WHERE RegistroId=@Id AND Fuente=N'ticket' AND Retirado=0) THROW 51703,N'El documento está vinculado a un ticket y no se puede eliminar.',1;
  DECLARE @A TABLE(Clave nvarchar(200));INSERT @A SELECT Clave FROM dbo.CalEvidencias WITH(UPDLOCK,HOLDLOCK) WHERE RegistroId=@Id;
  SET @J=(SELECT r.Codigo,r.Titulo,r.Revision,r.Estado,@Motivo Motivo,(SELECT e.Nombre,e.Sha256 FROM dbo.CalEvidencias e WHERE e.RegistroId=@Id FOR JSON PATH) Archivos FROM dbo.CalRegistros r WHERE r.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  DELETE dbo.CalLecturas WHERE RegistroId=@Id;DELETE dbo.CalVinculos WHERE RegistroId=@Id;DELETE dbo.CalCompromisos WHERE RegistroId=@Id;
  DELETE dbo.CalRevisiones WHERE RegistroId=@Id;DELETE dbo.CalEvidencias WHERE RegistroId=@Id;DELETE dbo.CalSeguimientos WHERE RegistroId=@Id;
  DELETE dbo.CalRegistros WHERE Id=@Id;
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'CalRegistro',N'Deleted',@Ref,@J,@Ip;
  COMMIT;
  SELECT 1 Total;SELECT Clave FROM @A;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
