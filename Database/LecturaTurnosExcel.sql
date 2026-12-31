-- Lector de cuadros de turnos en Excel: qué significa cada letra y a quién corresponde cada nombre.
-- Se instala después de FormatosIndicadores.sql y ActualizarTurnosTalento.sql. Se puede ejecutar más de una vez.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.usp_Sigav_Acceso',N'P') IS NULL THROW 51700,N'Instala antes FormatosIndicadores.sql.',1;
IF OBJECT_ID(N'dbo.ThTipoTurno',N'U') IS NULL THROW 51700,N'Instala antes ActualizarTurnosTalento.sql.',1;
-- Clase: Turno (usa TipoTurnoId), Libre o Novedad (vacaciones, incapacidad…). Horas NULL: vale para cualquier cantidad.
IF OBJECT_ID(N'dbo.ThLecturaTurno',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.ThLecturaTurno(Id int IDENTITY CONSTRAINT PK_ThLecturaTurno PRIMARY KEY,Formato nvarchar(40) NOT NULL,Letra nvarchar(6) NOT NULL,Horas decimal(5,2) NULL,
  Clase nvarchar(10) NOT NULL CONSTRAINT CK_ThLecturaTurno_Clase CHECK(Clase IN(N'Turno',N'Libre',N'Novedad')),
  TipoTurnoId int NULL CONSTRAINT FK_ThLecturaTurno_Tipo REFERENCES dbo.ThTipoTurno(Id) ON DELETE CASCADE,Significado nvarchar(100) NULL,
  CONSTRAINT UQ_ThLecturaTurno UNIQUE(Formato,Letra,Horas),CONSTRAINT CK_ThLecturaTurno_Tipo CHECK(Clase=N'Turno' AND TipoTurnoId IS NOT NULL OR Clase<>N'Turno' AND TipoTurnoId IS NULL));
 INSERT dbo.ThLecturaTurno(Formato,Letra,Horas,Clase,Significado) VALUES
  (N'General',N'L',NULL,N'Libre',N'Libre'),(N'General',N'D',NULL,N'Libre',N'Descanso'),(N'General',N'V',NULL,N'Novedad',N'Vacaciones'),(N'General',N'I',NULL,N'Novedad',N'Incapacidad'),
  (N'General',N'P',NULL,N'Novedad',N'Permiso'),(N'General',N'CC',NULL,N'Novedad',N'Compensatorio de cumpleaños'),(N'Laboratorio',N'R',NULL,N'Novedad',N'Renuncia');
 -- La sigla del tipo de turno es única. Se omite la letra cuyo tipo ya no exista.
 INSERT dbo.ThLecturaTurno(Formato,Letra,Horas,Clase,TipoTurnoId,Significado)
 SELECT v.Formato,v.Letra,v.Horas,N'Turno',t.Id,v.Nota FROM(VALUES
  (N'General',N'M',4,N'M4',NULL),(N'General',N'M',5,N'M',NULL),(N'General',N'M',6,N'M6',NULL),(N'General',N'M',7,N'M7',NULL),
  (N'General',N'T',6,N'T6',NULL),(N'General',N'T',7,N'T7',NULL),(N'General',N'N',12,N'N',NULL),(N'General',N'C',8,N'C',NULL),(N'General',N'C',12,N'C12',NULL),(N'General',N'M',12,N'C12',NULL),
  (N'General',N'R',6,N'M6',N'Refuerzo'),(N'General',N'R',8,N'C',N'Refuerzo'),
  (N'Laboratorio',N'M',4,N'M4',NULL),(N'Laboratorio',N'M',5,N'M2',NULL),(N'Laboratorio',N'M',6,N'M1',NULL),(N'Laboratorio',N'M',7,N'M7',NULL),(N'Laboratorio',N'M',8,N'C',NULL),
  (N'Laboratorio',N'C',10,N'CR',NULL),(N'Laboratorio',N'C',12,N'MT',NULL),(N'Laboratorio',N'T',6,N'TL',NULL),(N'Laboratorio',N'M1',6,N'M1',NULL),(N'Laboratorio',N'M2',5,N'M2',NULL),
  (N'Laboratorio',N'MT',12,N'MT',NULL),(N'Laboratorio',N'TT',7,N'T7',NULL),(N'Laboratorio',N'T2',6,N'T6',NULL),(N'Laboratorio',N'MM',7,N'MM',NULL),
  (N'Auxiliar de laboratorio',N'MM',8,N'A8',NULL),(N'Auxiliar de laboratorio',N'M',7,N'A7',NULL),(N'Auxiliar de laboratorio',N'M',8,N'A8',NULL),(N'Auxiliar de laboratorio',N'MS',4,N'MS',NULL))v(Formato,Letra,Horas,Sigla,Nota)
 JOIN dbo.ThTipoTurno t ON t.Codigo=v.Sigla;
END;
-- Nombre como viene en el Excel, sin tildes y en mayúsculas. EmpleadoId NULL: esa persona no se carga. Sin llave foránea: ThEmpleado es una vista.
IF OBJECT_ID(N'dbo.ThLecturaPersona',N'U') IS NULL
 CREATE TABLE dbo.ThLecturaPersona(Id int IDENTITY CONSTRAINT PK_ThLecturaPersona PRIMARY KEY,Nombre nvarchar(150) NOT NULL CONSTRAINT UQ_ThLecturaPersona UNIQUE,
  EmpleadoId int NULL);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Th_LecturaTurnos @UsuarioId int AS
BEGIN
 SET NOCOUNT ON;
 EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'th.turnos',N'Crear';
 SELECT l.Id,l.Formato,l.Letra,l.Horas,l.Clase,l.TipoTurnoId,l.Significado FROM dbo.ThLecturaTurno l ORDER BY l.Formato,l.Letra,l.Horas;
 SELECT p.Id,p.Nombre,p.EmpleadoId FROM dbo.ThLecturaPersona p ORDER BY p.Nombre;
END;
GO
-- @Personas: [{"nombre","empleadoId"}]; @Letras: [{"formato","letra","horas","clase","tipoId"}]. Lo que ya existe se actualiza.
CREATE OR ALTER PROCEDURE dbo.usp_Th_LecturaTurnosGuardar @UsuarioId int,@Personas nvarchar(max),@Letras nvarchar(max),@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'th.turnos',N'Crear';
  DECLARE @P TABLE(Nombre nvarchar(150) PRIMARY KEY,EmpleadoId int NULL);
  DECLARE @L TABLE(Formato nvarchar(40),Letra nvarchar(6),Horas decimal(5,2) NULL,Clase nvarchar(10),TipoId int NULL);
  INSERT @P SELECT nombre,MAX(empleadoId) FROM OPENJSON(@Personas) WITH(nombre nvarchar(150),empleadoId int) WHERE NULLIF(LTRIM(nombre),N'') IS NOT NULL GROUP BY nombre;
  INSERT @L SELECT DISTINCT formato,letra,horas,clase,tipoId FROM OPENJSON(@Letras) WITH(formato nvarchar(40),letra nvarchar(6),horas decimal(5,2),clase nvarchar(10),tipoId int);
  IF EXISTS(SELECT 1 FROM @P p WHERE p.EmpleadoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.ThEmpleado e WHERE e.Id=p.EmpleadoId AND e.Activo=1)) THROW 51703,N'Uno de los colaboradores elegidos ya no está activo. Recarga la página.',1;
  IF EXISTS(SELECT 1 FROM @L WHERE NULLIF(LTRIM(Letra),N'') IS NULL OR NULLIF(LTRIM(Formato),N'') IS NULL OR Clase IS NULL OR Clase NOT IN(N'Turno',N'Libre',N'Novedad')) THROW 51703,N'Una de las letras no es válida. Recarga la página.',1;
  IF EXISTS(SELECT 1 FROM @L l WHERE l.Clase=N'Turno' AND NOT EXISTS(SELECT 1 FROM dbo.ThTipoTurno t WHERE t.Id=l.TipoId AND t.Activo=1)) THROW 51703,N'Uno de los turnos elegidos ya no está disponible. Recarga la página.',1;
  BEGIN TRAN;
  UPDATE x SET EmpleadoId=p.EmpleadoId FROM dbo.ThLecturaPersona x WITH(UPDLOCK,HOLDLOCK) JOIN @P p ON p.Nombre=x.Nombre;
  INSERT dbo.ThLecturaPersona(Nombre,EmpleadoId) SELECT p.Nombre,p.EmpleadoId FROM @P p WHERE NOT EXISTS(SELECT 1 FROM dbo.ThLecturaPersona x WITH(UPDLOCK,HOLDLOCK) WHERE x.Nombre=p.Nombre);
  DELETE x FROM dbo.ThLecturaTurno x WITH(UPDLOCK,HOLDLOCK) JOIN @L l ON l.Formato=x.Formato AND l.Letra=x.Letra AND ISNULL(l.Horas,-1)=ISNULL(x.Horas,-1);
  INSERT dbo.ThLecturaTurno(Formato,Letra,Horas,Clase,TipoTurnoId,Significado) SELECT Formato,Letra,Horas,Clase,CASE WHEN Clase=N'Turno' THEN TipoId END,CASE Clase WHEN N'Libre' THEN N'Libre' WHEN N'Novedad' THEN N'Novedad' END FROM @L;
  DECLARE @J nvarchar(max)=(SELECT JSON_QUERY(ISNULL(@Personas,N'[]')) Personas,JSON_QUERY(ISNULL(@Letras,N'[]')) Letras FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'ThLecturaTurno',N'Modified',N'turnos-excel:equivalencias',@J,@Ip;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,N'turnos-excel',@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Th_LecturaTurnosOlvidar @UsuarioId int,@Clase nvarchar(10),@Id int,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(100)=CONCAT(N'turnos-excel:',@Clase,N':',@Id);
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'th.turnos',N'Editar';
  DECLARE @J nvarchar(max)=CASE WHEN @Clase=N'persona' THEN(SELECT Nombre,EmpleadoId FROM dbo.ThLecturaPersona WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) ELSE(SELECT Formato,Letra,Horas,Clase,TipoTurnoId FROM dbo.ThLecturaTurno WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) END;
  IF @J IS NULL THROW 51703,N'Esa equivalencia ya no existe. Recarga la página.',1;
  BEGIN TRAN;
  IF @Clase=N'persona' DELETE dbo.ThLecturaPersona WHERE Id=@Id;ELSE DELETE dbo.ThLecturaTurno WHERE Id=@Id;
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'ThLecturaTurno',N'Deleted',@Ref,@J,@Ip;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
