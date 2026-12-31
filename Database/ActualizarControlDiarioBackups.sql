SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.SistemaParametros',N'U') IS NOT NULL UPDATE dbo.SistemaParametros SET ResultadosBusqueda=15 WHERE ResultadosBusqueda<>15;
IF OBJECT_ID(N'dbo.AfOrigenBackup',N'U') IS NULL
 CREATE TABLE dbo.AfOrigenBackup(Id int IDENTITY PRIMARY KEY,Nombre nvarchar(200) NOT NULL,Descripcion nvarchar(1000) NULL,
  Nas nvarchar(150) NULL,RutaNas nvarchar(500) NULL,RutaNube nvarchar(500) NULL,RutaEquipo nvarchar(500) NULL,RutaServidorLocal nvarchar(500) NULL,
  Activo bit NOT NULL,Version rowversion NOT NULL,CONSTRAINT UX_AfOrigenBackup_Nombre UNIQUE(Nombre));
IF COL_LENGTH(N'dbo.AfBackupNas',N'OrigenId') IS NULL ALTER TABLE dbo.AfBackupNas ADD OrigenId int NULL;
IF COL_LENGTH(N'dbo.AfBackupNas',N'Realizada') IS NULL
 ALTER TABLE dbo.AfBackupNas ADD ControlDiario bit NOT NULL CONSTRAINT DF_Ab_Diario DEFAULT(0),
  Realizada bit NOT NULL CONSTRAINT DF_Ab_Realizada DEFAULT(1),ExisteCopia bit NOT NULL CONSTRAINT DF_Ab_Existe DEFAULT(1),
  EstadoVerificado bit NOT NULL CONSTRAINT DF_Ab_Verif DEFAULT(0),PruebaRealizada bit NOT NULL CONSTRAINT DF_Ab_Prueba DEFAULT(0),
  EnNas bit NOT NULL CONSTRAINT DF_Ab_Nas DEFAULT(0),EnNube bit NOT NULL CONSTRAINT DF_Ab_Nube DEFAULT(0),
  EliminadaNas bit NOT NULL CONSTRAINT DF_Ab_ElimNas DEFAULT(0),EliminadaEquipo bit NOT NULL CONSTRAINT DF_Ab_ElimEquipo DEFAULT(0),EliminadaServidorLocal bit NOT NULL CONSTRAINT DF_Ab_ElimServidor DEFAULT(0),
  FechaPrueba date NULL,ResultadoVerificacion nvarchar(1000) NULL,ResultadoPrueba nvarchar(1000) NULL,RutaNube nvarchar(500) NULL,RutaEquipo nvarchar(500) NULL,RutaServidorLocal nvarchar(500) NULL;
-- Programación de cada copia (lunes=1 … domingo=64) y fecha en que se subió al NAS.
IF COL_LENGTH(N'dbo.AfOrigenBackup',N'DiasSemana') IS NULL
 ALTER TABLE dbo.AfOrigenBackup ADD DiasSemana int NOT NULL CONSTRAINT DF_AfOrigenBackup_Dias DEFAULT(127) CONSTRAINT CK_AfOrigenBackup_Dias CHECK(DiasSemana BETWEEN 1 AND 127),HoraProgramada time(0) NULL;
IF COL_LENGTH(N'dbo.AfBackupNas',N'FechaSubidaNas') IS NULL ALTER TABLE dbo.AfBackupNas ADD FechaSubidaNas date NULL;
-- Conserva las copias anteriores y crea sus orígenes; no inventa verificaciones ni pruebas.
EXEC(N'INSERT dbo.AfOrigenBackup(Nombre,Activo)
 SELECT DISTINCT COALESCE(NULLIF(LTRIM(RTRIM(b.Origen)),N''''),N''Origen anterior sin identificar''),1 FROM dbo.AfBackupNas b
 WHERE NOT EXISTS(SELECT 1 FROM dbo.AfOrigenBackup o WHERE o.Nombre=COALESCE(NULLIF(LTRIM(RTRIM(b.Origen)),N''''),N''Origen anterior sin identificar''));
 UPDATE b SET OrigenId=o.Id,ExisteCopia=b.Disponible,EstadoVerificado=CASE WHEN b.Verificada IS NULL THEN 0 ELSE 1 END,
 EnNas=CASE WHEN b.Disponible=1 AND NULLIF(b.Nas,N'''') IS NOT NULL THEN 1 ELSE 0 END,
 ResultadoVerificacion=CASE WHEN b.Verificada IS NOT NULL THEN N''Fecha de verificación conservada del registro anterior; sin resultado documentado.'' ELSE NULL END
 FROM dbo.AfBackupNas b JOIN dbo.AfOrigenBackup o ON o.Nombre=COALESCE(NULLIF(LTRIM(RTRIM(b.Origen)),N''''),N''Origen anterior sin identificar'') WHERE b.OrigenId IS NULL;');
ALTER TABLE dbo.AfBackupNas ALTER COLUMN OrigenId int NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_AfBackupNas_Origen')
 ALTER TABLE dbo.AfBackupNas ADD CONSTRAINT FK_AfBackupNas_Origen FOREIGN KEY(OrigenId) REFERENCES dbo.AfOrigenBackup(Id);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBackupNas') AND name=N'UX_AfBackupNas_ControlDiario')
 EXEC(N'CREATE UNIQUE INDEX UX_AfBackupNas_ControlDiario ON dbo.AfBackupNas(OrigenId,FechaCopia) WHERE ControlDiario=1');
UPDATE dbo.NavModulos SET Nombre=N'Copias de seguridad y control diario' WHERE Codigo=N'af.sistemas.backups';

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfOrigenBackup_Guardar @Id int=0,@Version binary(8)=NULL,@UsuarioId int,@Datos nvarchar(max)
AS BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol JOIN dbo.NavPermisos p ON p.RolId=r.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND p.Consultar=1 AND p.Editar=1 AND m.Codigo=N''af.sistemas.backups'' AND m.Activo=1)
  THROW 50001,N''No tienes permiso para configurar orígenes de respaldo.'',1;
 IF ISJSON(@Datos)<>1 THROW 50001,N''Configuración inválida.'',1;
 DECLARE @Nombre nvarchar(max)=LTRIM(RTRIM(JSON_VALUE(@Datos,''$.Nombre''))),@Descripcion nvarchar(max),@Nas nvarchar(max),@RutaNas nvarchar(max),@RutaNube nvarchar(max),@RutaEquipo nvarchar(max),@RutaServidorLocal nvarchar(max),@Activo bit,@Dias int,@Hora time(0);
 SELECT @Descripcion=Descripcion,@Nas=Nas,@RutaNas=RutaNas,@RutaNube=RutaNube,@RutaEquipo=RutaEquipo,@RutaServidorLocal=RutaServidorLocal,@Activo=Activo,@Dias=COALESCE(DiasSemana,127),@Hora=HoraProgramada
 FROM OPENJSON(@Datos)WITH(Descripcion nvarchar(max),Nas nvarchar(max),RutaNas nvarchar(max),RutaNube nvarchar(max),RutaEquipo nvarchar(max),RutaServidorLocal nvarchar(max),Activo bit,DiasSemana int,HoraProgramada time(0));
 IF NULLIF(@Nombre,N'''') IS NULL OR LEN(@Nombre)>200 OR LEN(@Descripcion)>1000 OR LEN(@Nas)>150 OR LEN(@RutaNas)>500 OR LEN(@RutaNube)>500 OR LEN(@RutaEquipo)>500 OR LEN(@RutaServidorLocal)>500 OR @Activo IS NULL
  THROW 50001,N''Completa el nombre y revisa las longitudes de las rutas y descripción.'',1;
 IF @Dias NOT BETWEEN 1 AND 127 THROW 50001,N''Selecciona al menos un día de la semana para la copia programada.'',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dbo.AfOrigenBackup WITH(UPDLOCK,HOLDLOCK) WHERE Nombre=@Nombre AND Id<>@Id) THROW 50001,N''Ya existe un origen con ese nombre.'',1;
 DECLARE @Antes nvarchar(max),@Despues nvarchar(max);
 IF @Id>0
 BEGIN
  SELECT @Antes=(SELECT * FROM dbo.AfOrigenBackup WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.AfOrigenBackup SET Nombre=@Nombre,Descripcion=@Descripcion,Nas=@Nas,RutaNas=@RutaNas,RutaNube=@RutaNube,RutaEquipo=@RutaEquipo,RutaServidorLocal=@RutaServidorLocal,DiasSemana=@Dias,HoraProgramada=@Hora,Activo=@Activo WHERE Id=@Id AND Version=@Version;
  IF @@ROWCOUNT=0 THROW 50001,N''El origen cambió o ya no existe. Recarga el formulario.'',1;
 END
 ELSE BEGIN
  INSERT dbo.AfOrigenBackup(Nombre,Descripcion,Nas,RutaNas,RutaNube,RutaEquipo,RutaServidorLocal,DiasSemana,HoraProgramada,Activo)VALUES(@Nombre,@Descripcion,@Nas,@RutaNas,@RutaNube,@RutaEquipo,@RutaServidorLocal,@Dias,@Hora,@Activo);
  SET @Id=CONVERT(int,SCOPE_IDENTITY());
 END;
 SELECT @Despues=(SELECT * FROM dbo.AfOrigenBackup WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues)
 SELECT SYSDATETIMEOFFSET(),usuario,N''AfOrigenBackup'',CASE WHEN @Antes IS NULL THEN N''Added'' ELSE N''Modified'' END,CONVERT(nvarchar(100),@Id),@Antes,@Despues FROM dbo.Usuarios WHERE idCliente=@UsuarioId;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK;THROW;END CATCH;
END');

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBackupNas_RegistrarControl @Id int=0,@Version binary(8)=NULL,@UsuarioId int,@Datos nvarchar(max)
AS BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol JOIN dbo.NavPermisos p ON p.RolId=r.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND p.Consultar=1 AND m.Activo=1 AND m.Codigo=N''af.sistemas.backups'' AND ((@Id=0 AND p.Crear=1) OR (@Id>0 AND p.Editar=1)))
  THROW 50001,N''No tienes permiso para registrar o modificar controles de respaldo.'',1;
 IF ISJSON(@Datos)<>1 THROW 50001,N''Control de respaldo inválido.'',1;
 DECLARE @Hoy date=CONVERT(date,DATEADD(HOUR,-5,SYSUTCDATETIME())),@OrigenId int,@Fecha date,@Realizada bit,@Existe bit,@Verificado bit,@Probada bit,@EnNas bit,@EnNube bit,@ElimNas bit,@ElimEquipo bit,@ElimServidor bit,
 @Nas nvarchar(max),@Ruta nvarchar(max),@Nube nvarchar(max),@Equipo nvarchar(max),@Servidor nvarchar(max),@Verificada date,@FechaPrueba date,@ResultadoVerif nvarchar(max),@ResultadoPrueba nvarchar(max),@Notas nvarchar(max),@Tipo nvarchar(max),@Tamano decimal(18,2),@Conservar date,@Subida date;
 SELECT @OrigenId=OrigenId,@Fecha=FechaCopia,@Realizada=Realizada,@Existe=ExisteCopia,@Verificado=EstadoVerificado,@Probada=PruebaRealizada,@EnNas=EnNas,@EnNube=EnNube,@ElimNas=EliminadaNas,@ElimEquipo=EliminadaEquipo,@ElimServidor=EliminadaServidorLocal,
 @Nas=Nas,@Ruta=Ruta,@Nube=RutaNube,@Equipo=RutaEquipo,@Servidor=RutaServidorLocal,@Verificada=Verificada,@FechaPrueba=FechaPrueba,@ResultadoVerif=ResultadoVerificacion,@ResultadoPrueba=ResultadoPrueba,@Notas=Observaciones,@Tipo=Tipo,@Tamano=TamanoGb,@Conservar=ConservarHasta,@Subida=FechaSubidaNas
 FROM OPENJSON(@Datos) WITH(OrigenId int,FechaCopia date,Realizada bit,ExisteCopia bit,EstadoVerificado bit,PruebaRealizada bit,EnNas bit,EnNube bit,EliminadaNas bit,EliminadaEquipo bit,EliminadaServidorLocal bit,
 Nas nvarchar(max),Ruta nvarchar(max),RutaNube nvarchar(max),RutaEquipo nvarchar(max),RutaServidorLocal nvarchar(max),Verificada date,FechaPrueba date,ResultadoVerificacion nvarchar(max),ResultadoPrueba nvarchar(max),Observaciones nvarchar(max),Tipo nvarchar(max),TamanoGb decimal(18,2),ConservarHasta date,FechaSubidaNas date);
 IF @OrigenId IS NULL OR @Fecha IS NULL OR YEAR(@Fecha)<2000 OR @Fecha>@Hoy OR @Realizada IS NULL OR @Existe IS NULL OR @Tamano IS NULL OR @Tamano<0 OR @Tipo IS NULL OR @Tipo NOT IN(N''Completa'',N''Incremental'',N''Diferencial'')
  THROW 50001,N''Selecciona el origen, una fecha hasta hoy y si la copia se realizó y existe.'',1;
 IF @Verificado IS NULL OR @Probada IS NULL OR @EnNas IS NULL OR @EnNube IS NULL OR @ElimNas IS NULL OR @ElimEquipo IS NULL OR @ElimServidor IS NULL
  THROW 50001,N''Completa los controles del respaldo.'',1;
 IF (@Existe=0 AND (@EnNas=1 OR @EnNube=1 OR @Probada=1)) OR (@EnNas=1 AND @ElimNas=1)
  THROW 50001,N''Una copia inexistente no puede estar almacenada ni probada. Una copia eliminada del NAS no puede seguir marcada en el NAS.'',1;
 IF (@Realizada=0 OR @Existe=0) AND NULLIF(LTRIM(RTRIM(@Notas)),N'''') IS NULL THROW 50001,N''Indica por qué no se realizó la copia o por qué no existe.'',1;
 IF @Verificado=1 AND (@Verificada IS NULL OR @Verificada<@Fecha OR @Verificada>@Hoy OR NULLIF(LTRIM(RTRIM(@ResultadoVerif)),N'''') IS NULL)
  THROW 50001,N''Indica fecha y resultado de la verificación del estado de la copia.'',1;
 IF @Probada=1 AND (@FechaPrueba IS NULL OR @FechaPrueba<@Fecha OR @FechaPrueba>@Hoy OR NULLIF(LTRIM(RTRIM(@ResultadoPrueba)),N'''') IS NULL)
  THROW 50001,N''Indica fecha y resultado de la prueba o restauración de la copia.'',1;
 IF @EnNas=0 AND @ElimNas=0 SET @Subida=NULL;
 IF @Subida<@Fecha OR @Subida>@Hoy THROW 50001,N''La fecha de subida al NAS debe estar entre el día de la copia y hoy.'',1;
 IF LEN(@Nas)>150 OR LEN(@Ruta)>500 OR LEN(@Nube)>500 OR LEN(@Equipo)>500 OR LEN(@Servidor)>500 OR LEN(@ResultadoVerif)>1000 OR LEN(@ResultadoPrueba)>1000 OR LEN(@Notas)>2000 OR @Conservar<@Fecha
  THROW 50001,N''Revisa las longitudes de las rutas, resultados y observaciones y la fecha de conservación.'',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @Nombre nvarchar(200),@Antes nvarchar(max),@Despues nvarchar(max),@OrigenAnterior int;
 IF @Id>0 SELECT @OrigenAnterior=OrigenId,@Antes=(SELECT * FROM dbo.AfBackupNas WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.AfBackupNas WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id AND Version=@Version;
 IF @Id>0 AND @OrigenAnterior IS NULL THROW 50001,N''El control cambió o ya no existe. Recarga el formulario.'',1;
 SELECT @Nombre=Nombre,@Nas=COALESCE(NULLIF(@Nas,N''''),Nas),@Ruta=COALESCE(NULLIF(@Ruta,N''''),RutaNas),@Nube=COALESCE(NULLIF(@Nube,N''''),RutaNube),@Equipo=COALESCE(NULLIF(@Equipo,N''''),RutaEquipo),@Servidor=COALESCE(NULLIF(@Servidor,N''''),RutaServidorLocal)
 FROM dbo.AfOrigenBackup WITH(UPDLOCK,HOLDLOCK) WHERE Id=@OrigenId AND (Activo=1 OR @OrigenId=@OrigenAnterior);
 IF @Nombre IS NULL THROW 50001,N''Selecciona un origen de respaldo activo.'',1;
 IF (@EnNas=1 AND (NULLIF(LTRIM(RTRIM(@Nas)),N'''') IS NULL OR NULLIF(LTRIM(RTRIM(@Ruta)),N'''') IS NULL)) OR (@EnNube=1 AND NULLIF(LTRIM(RTRIM(@Nube)),N'''') IS NULL)
  THROW 50001,N''Indica NAS y ruta cuando está montada en NAS, y la ubicación cuando está montada en nube.'',1;
 IF EXISTS(SELECT 1 FROM dbo.AfBackupNas WITH(UPDLOCK,HOLDLOCK) WHERE OrigenId=@OrigenId AND FechaCopia=@Fecha AND ControlDiario=1 AND Id<>@Id)
  THROW 50001,N''Este origen ya tiene control para ese día. Edita el registro existente.'',1;
 IF @Verificado=0 BEGIN SET @Verificada=NULL;SET @ResultadoVerif=NULL;END;
 IF @Probada=0 BEGIN SET @FechaPrueba=NULL;SET @ResultadoPrueba=NULL;END;
 IF @Id>0
  UPDATE dbo.AfBackupNas SET OrigenId=@OrigenId,Origen=CASE WHEN OrigenId=@OrigenId THEN Origen ELSE @Nombre END,ControlDiario=1,FechaCopia=@Fecha,Realizada=@Realizada,ExisteCopia=@Existe,
  EstadoVerificado=@Verificado,PruebaRealizada=@Probada,EnNas=@EnNas,FechaSubidaNas=@Subida,EnNube=@EnNube,EliminadaNas=@ElimNas,EliminadaEquipo=@ElimEquipo,EliminadaServidorLocal=@ElimServidor,
  Nas=COALESCE(@Nas,N''''),Ruta=COALESCE(@Ruta,N''''),RutaNube=@Nube,RutaEquipo=@Equipo,RutaServidorLocal=@Servidor,Verificada=@Verificada,FechaPrueba=@FechaPrueba,ResultadoVerificacion=@ResultadoVerif,ResultadoPrueba=@ResultadoPrueba,
  Observaciones=@Notas,Tipo=@Tipo,TamanoGb=@Tamano,ConservarHasta=@Conservar,Disponible=@Existe WHERE Id=@Id;
 ELSE BEGIN
  INSERT dbo.AfBackupNas(OrigenId,Origen,ControlDiario,FechaCopia,Realizada,ExisteCopia,EstadoVerificado,PruebaRealizada,EnNas,FechaSubidaNas,EnNube,EliminadaNas,EliminadaEquipo,EliminadaServidorLocal,Nas,Ruta,RutaNube,RutaEquipo,RutaServidorLocal,Verificada,FechaPrueba,ResultadoVerificacion,ResultadoPrueba,Observaciones,Tipo,TamanoGb,ConservarHasta,Disponible,UsuarioId,Registrado)
  VALUES(@OrigenId,@Nombre,1,@Fecha,@Realizada,@Existe,@Verificado,@Probada,@EnNas,@Subida,@EnNube,@ElimNas,@ElimEquipo,@ElimServidor,COALESCE(@Nas,N''''),COALESCE(@Ruta,N''''),@Nube,@Equipo,@Servidor,@Verificada,@FechaPrueba,@ResultadoVerif,@ResultadoPrueba,@Notas,@Tipo,@Tamano,@Conservar,@Existe,@UsuarioId,SYSDATETIMEOFFSET());
  SET @Id=CONVERT(int,SCOPE_IDENTITY());
 END;
 SELECT @Despues=(SELECT * FROM dbo.AfBackupNas WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues)
 SELECT SYSDATETIMEOFFSET(),usuario,N''AfBackupNas'',CASE WHEN @Antes IS NULL THEN N''Added'' ELSE N''Modified'' END,CONVERT(nvarchar(100),@Id),@Antes,@Despues FROM dbo.Usuarios WHERE idCliente=@UsuarioId;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK;THROW;END CATCH;
END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBackupNas_Guardar @Id int=0,@Version binary(8)=NULL,@UsuarioId int,@Origen nvarchar(max),@Nas nvarchar(max),@Ruta nvarchar(max),@FechaCopia date,@Tipo nvarchar(max),@TamanoGb decimal(18,2),@ConservarHasta date=NULL,@Verificada date=NULL,@Observaciones nvarchar(max)=NULL,@Disponible bit=1
AS BEGIN THROW 50001,N''Utiliza el control diario de respaldos con un origen configurado.'',1;END');
