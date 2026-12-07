SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.AfMovimiento',N'OrdenId') IS NULL
 ALTER TABLE dbo.AfMovimiento ADD OrdenId int NULL;
IF COL_LENGTH(N'dbo.AfMantenimiento',N'Eliminado') IS NULL
 ALTER TABLE dbo.AfMantenimiento ADD Eliminado bit NOT NULL CONSTRAINT DF_AfMantenimiento_Eliminado DEFAULT(0);
IF OBJECT_ID(N'dbo.AfBackupNas',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AfBackupNas(
  Id int IDENTITY PRIMARY KEY,Origen nvarchar(200) NOT NULL,Nas nvarchar(150) NOT NULL,Ruta nvarchar(500) NOT NULL,
  FechaCopia date NOT NULL,Tipo nvarchar(30) NOT NULL,TamanoGb decimal(18,2) NOT NULL,
  ConservarHasta date NULL,Verificada date NULL,Observaciones nvarchar(2000) NULL,Disponible bit NOT NULL,
  UsuarioId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Registrado datetimeoffset NOT NULL,Version rowversion NOT NULL,
  CONSTRAINT CK_AfBackupNas_Datos CHECK(TamanoGb>=0 AND Tipo IN(N'Completa',N'Incremental',N'Diferencial') AND (ConservarHasta IS NULL OR ConservarHasta>=FechaCopia) AND (Verificada IS NULL OR Verificada>=FechaCopia))
 );
 CREATE INDEX IX_AfBackupNas_Origen_FechaCopia ON dbo.AfBackupNas(Origen,FechaCopia);
 CREATE INDEX IX_AfBackupNas_UsuarioId ON dbo.AfBackupNas(UsuarioId);
END;

-- Permisos: el administrador puede retirar órdenes; Sistemas puede reprogramar.
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas');
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.backups')
 INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 VALUES(N'af.sistemas.backups',N'Copias de seguridad NAS',@Padre,N'hard-drive',55,N'ActivoFijo',N'BackupsNas',N'Index',1,1,1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE r.nombre IN(N'Administrador',N'Sistemas') AND m.Codigo=N'af.sistemas.backups'
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
UPDATE p SET Editar=1 FROM dbo.NavPermisos p JOIN dbo.Roles r ON r.idRol=p.RolId JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE r.nombre=N'Sistemas' AND m.Codigo=N'af.sistemas.mantenimientos';
UPDATE p SET Eliminar=1 FROM dbo.NavPermisos p JOIN dbo.Roles r ON r.idRol=p.RolId JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE r.nombre=N'Administrador' AND m.Codigo IN(N'af.sistemas.mantenimientos',N'af.biomedica.mantenimientos',N'af.mantenimiento.mantenimientos');

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMantenimiento_GestionarProgramacion
 @Id int,@Version binary(8),@UsuarioId int,@Especialidad nvarchar(30),@Fecha date=NULL,@Motivo nvarchar(max)=NULL,@Tecnico nvarchar(max)=NULL,@Eliminar bit=0
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Ahora datetimeoffset=TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),''-05:00'');
 SET @Motivo=LTRIM(RTRIM(@Motivo)); SET @Tecnico=NULLIF(LTRIM(RTRIM(@Tecnico)),'''');
 IF @Motivo IS NULL OR LEN(@Motivo)=0 OR LEN(@Motivo)>700 THROW 50001,N''Indica por qué no se realiza el mantenimiento (máximo 700 caracteres).'',1;
 IF @Especialidad NOT IN(N''Sistemas'',N''Biomedica'',N''Mantenimiento'') THROW 50001,N''Especialidad inválida.'',1;
 DECLARE @Modulo nvarchar(100)=N''af.''+LOWER(@Especialidad)+N''.mantenimientos'';
 IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol
  JOIN dbo.NavPermisos p ON p.RolId=r.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId
  WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND p.Consultar=1 AND m.Activo=1 AND m.Implementado=1 AND m.Codigo=@Modulo
   AND ((@Eliminar=0 AND p.Editar=1) OR (@Eliminar=1 AND p.Eliminar=1 AND r.nombre=N''Administrador'')))
  THROW 50001,N''No tienes permiso para esta operación.'',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @EquipoId int,@Anterior date,@TecnicoAnterior nvarchar(150),@Estado nvarchar(30),@EstadoPrevio nvarchar(30),@Antes nvarchar(max),@Despues nvarchar(max);
 SELECT @EquipoId=o.EquipoId,@Anterior=o.Programada,@TecnicoAnterior=o.Tecnico,@Estado=o.Estado,@EstadoPrevio=o.EstadoPrevio
 FROM dbo.AfMantenimiento o WITH(UPDLOCK,HOLDLOCK) JOIN dbo.AfEquipo e ON e.Id=o.EquipoId
 WHERE o.Id=@Id AND o.Version=@Version AND o.Eliminado=0 AND e.Especialidad=@Especialidad;
 IF @EquipoId IS NULL THROW 50001,N''La orden cambió o no está disponible. Recarga la página.'',1;
 IF @Eliminar=0 AND @Estado NOT IN(N''Programado'',N''EnCurso'') THROW 50001,N''Solo puedes reprogramar órdenes pendientes o en curso.'',1;
 IF (@Eliminar=0 OR @Estado=N''EnCurso'') AND EXISTS(SELECT 1 FROM dbo.AfMovimientoRepuesto WITH(UPDLOCK,HOLDLOCK) WHERE OrdenId=@Id AND Tipo=N''Salida'')
  THROW 50001,N''La orden tiene repuestos consumidos. Completa el cierre técnico antes de retirarla o reprogramarla.'',1;
 IF @Eliminar=0 AND (@Fecha IS NULL OR @Fecha<CONVERT(date,@Ahora) OR YEAR(@Fecha)>2100 OR (@Fecha=@Anterior AND (@Tecnico IS NULL OR @Tecnico=@TecnicoAnterior)))
  THROW 50001,N''Selecciona una nueva fecha desde hoy o un técnico diferente.'',1;
 IF LEN(@Tecnico)>150 THROW 50001,N''El técnico admite hasta 150 caracteres.'',1;
 IF @Eliminar=0 AND NOT EXISTS(SELECT 1 FROM dbo.AfEquipo WHERE Id=@EquipoId AND Activo=1 AND Estado<>N''Baja'')
  THROW 50001,N''El equipo ya no está vigente.'',1;
 IF (@Eliminar=0 OR @Estado=N''EnCurso'') AND EXISTS(SELECT 1 FROM dbo.AfSalidaEquipo WHERE EquipoId=@EquipoId AND Estado=N''Fuera'')
  THROW 50001,N''Registra el retorno del equipo antes de gestionar la orden.'',1;
 SELECT @Antes=(SELECT o.Id,o.Programada,o.Tecnico,o.Estado,o.Eliminado,e.Estado AS EstadoEquipo,
  JSON_QUERY((SELECT Actividad,Resultado,Observacion,UsuarioId,Fecha FROM dbo.AfComprobacion WHERE OrdenId=@Id FOR JSON PATH)) AS Comprobaciones
  FROM dbo.AfMantenimiento o JOIN dbo.AfEquipo e ON e.Id=o.EquipoId WHERE o.Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @Estado=N''EnCurso''
 BEGIN
  -- La orden vuelve a pendiente; no libera un equipo que requiere atención técnica.
  UPDATE dbo.AfEquipo SET Estado=N''FueraServicio'',Actualizado=@Ahora WHERE Id=@EquipoId;
  UPDATE dbo.AfComprobacion SET Resultado=N''Pendiente'',Observacion=NULL,UsuarioId=NULL,Fecha=NULL WHERE OrdenId=@Id;
 END;
 UPDATE dbo.AfMantenimiento SET Eliminado=@Eliminar,Estado=CASE WHEN @Eliminar=1 THEN CASE WHEN @Estado IN(N''Programado'',N''EnCurso'') THEN N''Cancelado'' ELSE @Estado END ELSE N''Programado'' END,
  Programada=CASE WHEN @Eliminar=1 THEN Programada ELSE @Fecha END,Tecnico=CASE WHEN @Eliminar=1 THEN Tecnico ELSE COALESCE(@Tecnico,Tecnico) END,Inicio=CASE WHEN @Eliminar=1 THEN Inicio ELSE NULL END
 WHERE Id=@Id;
 UPDATE dbo.AfEquipo SET Actualizado=@Ahora WHERE Id=@EquipoId;
 SELECT @Despues=(SELECT Id,Programada,Tecnico,Estado,Eliminado FROM dbo.AfMantenimiento WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 DECLARE @Accion nvarchar(40)=CASE WHEN @Eliminar=1 THEN N''Eliminación administrativa'' ELSE N''Reprogramación / reasignación'' END;
 DECLARE @Nota nvarchar(1000)=CONCAT(@Accion,N'' MT-'',@Id,N''. No realizado: '',@Motivo);
 INSERT dbo.AfMovimiento(EquipoId,OrdenId,Tipo,Motivo,Antes,Despues,UsuarioId,Fecha)VALUES(@EquipoId,@Id,N''Mantenimiento'',@Nota,@Antes,@Despues,@UsuarioId,@Ahora);
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues)
 SELECT @Ahora,usuario,N''AfMantenimiento'',@Accion,CONVERT(nvarchar(100),@Id),@Antes,@Despues FROM dbo.Usuarios WHERE idCliente=@UsuarioId;
 COMMIT;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH;
END');

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBackupNas_Guardar
 @Id int=0,@Version binary(8)=NULL,@UsuarioId int,@Origen nvarchar(max),@Nas nvarchar(max),@Ruta nvarchar(max),@FechaCopia date,
 @Tipo nvarchar(max),@TamanoGb decimal(18,2),@ConservarHasta date=NULL,@Verificada date=NULL,@Observaciones nvarchar(max)=NULL,@Disponible bit=1
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Ahora datetimeoffset=TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),''-05:00''),@Antes nvarchar(max),@Despues nvarchar(max);
 SET @Origen=LTRIM(RTRIM(@Origen)); SET @Nas=LTRIM(RTRIM(@Nas)); SET @Ruta=LTRIM(RTRIM(@Ruta));
 IF NULLIF(@Origen,'''') IS NULL OR LEN(@Origen)>200 OR NULLIF(@Nas,'''') IS NULL OR LEN(@Nas)>150 OR NULLIF(@Ruta,'''') IS NULL OR LEN(@Ruta)>500
  THROW 50001,N''Completa el origen, NAS y ruta dentro de las longitudes indicadas.'',1;
 IF @FechaCopia IS NULL OR YEAR(@FechaCopia)<2000 OR @FechaCopia>CONVERT(date,@Ahora) OR @TamanoGb<0 OR @Tipo IS NULL OR @Tipo NOT IN(N''Completa'',N''Incremental'',N''Diferencial'')
  OR @ConservarHasta<@FechaCopia OR @Verificada<@FechaCopia OR @Verificada>CONVERT(date,@Ahora) OR LEN(@Observaciones)>2000
  THROW 50001,N''Revisa las fechas, el tipo de copia y el tamaño. La copia y su verificación no pueden ser futuras.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol JOIN dbo.NavPermisos p ON p.RolId=r.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId
  WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND m.Codigo=N''af.sistemas.backups'' AND m.Activo=1 AND p.Consultar=1 AND ((@Id=0 AND p.Crear=1) OR (@Id>0 AND p.Editar=1)))
  THROW 50001,N''No tienes permiso para registrar o modificar copias.'',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF @Id>0
 BEGIN
  SELECT @Antes=(SELECT * FROM dbo.AfBackupNas WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.AfBackupNas SET Origen=@Origen,Nas=@Nas,Ruta=@Ruta,FechaCopia=@FechaCopia,Tipo=@Tipo,TamanoGb=@TamanoGb,
   ConservarHasta=@ConservarHasta,Verificada=@Verificada,Observaciones=@Observaciones,Disponible=@Disponible WHERE Id=@Id AND Version=@Version;
  IF @@ROWCOUNT=0 THROW 50001,N''La copia cambió o no existe. Recarga la página.'',1;
 END
 ELSE
 BEGIN
  INSERT dbo.AfBackupNas(Origen,Nas,Ruta,FechaCopia,Tipo,TamanoGb,ConservarHasta,Verificada,Observaciones,Disponible,UsuarioId,Registrado)
   VALUES(@Origen,@Nas,@Ruta,@FechaCopia,@Tipo,@TamanoGb,@ConservarHasta,@Verificada,@Observaciones,@Disponible,@UsuarioId,@Ahora);
  SET @Id=CONVERT(int,SCOPE_IDENTITY());
 END;
 SELECT @Despues=(SELECT * FROM dbo.AfBackupNas WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues)
 SELECT @Ahora,usuario,N''AfBackupNas'',CASE WHEN @Antes IS NULL THEN N''Added'' ELSE N''Modified'' END,CONVERT(nvarchar(100),@Id),@Antes,@Despues FROM dbo.Usuarios WHERE idCliente=@UsuarioId;
 COMMIT;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH;
END');
