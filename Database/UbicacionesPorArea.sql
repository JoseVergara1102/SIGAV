-- Ubicaciones de Biomédica y Mantenimiento: las mismas de Sistemas, cada una bajo la dependencia de su área.
-- Se instala después de FormatosIndicadores.sql. Se puede ejecutar más de una vez.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.usp_Sigav_Acceso',N'P') IS NULL THROW 51700,N'Instala antes FormatosIndicadores.sql.',1;
GO
-- @DependenciaId NULL usa la dependencia que lleva el nombre del área. No repite nombres que el área ya tenga.
CREATE OR ALTER PROCEDURE dbo.usp_Af_UbicacionesCopiar @UsuarioId int,@Especialidad nvarchar(30),@DependenciaId int=NULL,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(100)=CONCAT(N'ubicaciones:',@Especialidad);
 BEGIN TRY
  IF @Especialidad IS NULL OR @Especialidad NOT IN(N'Biomedica',N'Mantenimiento') THROW 51703,N'Las ubicaciones de Sistemas son el origen de esta copia.',1;
  DECLARE @Modulo nvarchar(80)=N'af.'+LOWER(@Especialidad)+N'.catalogos';
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,N'Crear';
  IF @DependenciaId IS NULL SELECT TOP 1 @DependenciaId=d.Id FROM dbo.Dependencias d JOIN dbo.Sedes s ON s.Id=d.SedeId WHERE d.Activa=1 AND s.Activa=1 AND d.Nombre COLLATE Latin1_General_CI_AI=@Especialidad ORDER BY d.Id;
  IF NOT EXISTS(SELECT 1 FROM dbo.Dependencias d JOIN dbo.Sedes s ON s.Id=d.SedeId WHERE d.Id=@DependenciaId AND d.Activa=1 AND s.Activa=1) THROW 51703,N'Selecciona una dependencia activa.',1;
  BEGIN TRAN;
  INSERT dbo.AfUbicacion(Especialidad,DependenciaId,Nombre,Activa)
   SELECT DISTINCT @Especialidad,@DependenciaId,o.Nombre,1 FROM dbo.AfUbicacion o WHERE o.Especialidad=N'Sistemas' AND o.Activa=1
   AND NOT EXISTS(SELECT 1 FROM dbo.AfUbicacion p WITH(UPDLOCK,HOLDLOCK) WHERE p.Especialidad=@Especialidad AND p.Nombre=o.Nombre);
  DECLARE @N int=@@ROWCOUNT;
  IF @N=0 THROW 51703,N'Todas las ubicaciones de Sistemas ya existen en esta área.',1;
  DECLARE @J nvarchar(max)=(SELECT @N Copiadas,@DependenciaId DependenciaId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'AfUbicacion',N'Added',@Ref,@J,@Ip;
  COMMIT;
  SELECT @N Total;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Puesta al día: lo que Biomédica o Mantenimiento tengan bajo SISTEMAS pasa a su dependencia, y se completa lo que falte.
BEGIN TRAN;
DECLARE @A TABLE(Especialidad nvarchar(30),Dep int,Origen int);
INSERT @A SELECT v.E,d.Id,o.Id FROM(VALUES(N'Biomedica'),(N'Mantenimiento'))v(E) JOIN dbo.Dependencias o ON o.Nombre=N'SISTEMAS' AND o.Activa=1
 JOIN dbo.Dependencias d ON d.SedeId=o.SedeId AND d.Activa=1 AND d.Nombre COLLATE Latin1_General_CI_AI=v.E;
IF (SELECT COUNT(DISTINCT Especialidad) FROM @A)<>2 THROW 51700,N'Faltan las dependencias BIOMEDICA o MANTENIMIENTO en la sede de Sistemas.',1;
UPDATE u SET DependenciaId=a.Dep FROM dbo.AfUbicacion u JOIN @A a ON a.Especialidad=u.Especialidad AND a.Origen=u.DependenciaId
 WHERE NOT EXISTS(SELECT 1 FROM dbo.AfUbicacion x WHERE x.Especialidad=u.Especialidad AND x.DependenciaId=a.Dep AND x.Nombre=u.Nombre);
INSERT dbo.AfUbicacion(Especialidad,DependenciaId,Nombre,Activa) SELECT a.Especialidad,a.Dep,o.Nombre,1 FROM @A a JOIN dbo.AfUbicacion o ON o.Especialidad=N'Sistemas' AND o.Activa=1 AND o.DependenciaId=a.Origen
 WHERE NOT EXISTS(SELECT 1 FROM dbo.AfUbicacion p WHERE p.Especialidad=a.Especialidad AND p.Nombre=o.Nombre);
COMMIT;
GO
