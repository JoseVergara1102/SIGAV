-- Formatos institucionales de Talento Humano y Sistemas, y tableros de indicadores de Sistemas (GC-FOR-13) y de Calidad (SST-FOR-18).
-- Se puede ejecutar más de una vez. No borra registros ni cambia permisos ya asignados.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.ThGestionIntegral',N'U') IS NULL THROW 51700,N'Instala antes Talento Humano integral.',1;
GO
-- Errores de los procesos: aquí se revisa qué falló, en qué procedimiento, en qué línea y a quién.
IF OBJECT_ID(N'dbo.SigavProcesoError',N'U') IS NULL
CREATE TABLE dbo.SigavProcesoError(Id bigint IDENTITY PRIMARY KEY,Fecha datetimeoffset(0) NOT NULL,UsuarioId int NULL,Procedimiento nvarchar(128) NOT NULL,Referencia nvarchar(200) NULL,Numero int NOT NULL,Linea int NULL,Mensaje nvarchar(2000) NOT NULL,INDEX IX_SigavProcesoError_Fecha(Fecha));
GO
IF OBJECT_ID(N'dbo.AfIndicador',N'U') IS NULL
CREATE TABLE dbo.AfIndicador(
 Id int IDENTITY PRIMARY KEY,Codigo nvarchar(10) NOT NULL CONSTRAINT UQ_AfIndicador_Codigo UNIQUE,Nombre nvarchar(150) NOT NULL,Objetivo nvarchar(600) NOT NULL,
 Numerador nvarchar(200) NOT NULL,Denominador nvarchar(200) NOT NULL,Unidad nvarchar(12) NOT NULL CONSTRAINT CK_AfIndicador_Unidad CHECK(Unidad IN(N'Porcentaje',N'Días',N'Por 100',N'Por 100000')),
 Meta decimal(9,2) NOT NULL CONSTRAINT CK_AfIndicador_Meta CHECK(Meta>=0),MenorEsMejor bit NOT NULL,Dominio nvarchar(60) NOT NULL,Responsable nvarchar(200) NOT NULL,
 Interpretacion nvarchar(600) NULL,Fuente nvarchar(300) NULL,Interesados nvarchar(300) NULL,PorEquipos bit NOT NULL,Orden int NOT NULL,Activo bit NOT NULL,Version rowversion);
GO
IF OBJECT_ID(N'dbo.AfIndicadorMes',N'U') IS NULL
CREATE TABLE dbo.AfIndicadorMes(
 Id int IDENTITY PRIMARY KEY,IndicadorId int NOT NULL CONSTRAINT FK_AfIndicadorMes_Indicador REFERENCES dbo.AfIndicador(Id),Anio smallint NOT NULL,Mes tinyint NOT NULL CONSTRAINT CK_AfIndicadorMes_Mes CHECK(Mes BETWEEN 1 AND 12),
 Numerador decimal(12,2) NOT NULL CONSTRAINT CK_AfIndicadorMes_Num CHECK(Numerador>=0),Denominador decimal(12,2) NOT NULL CONSTRAINT CK_AfIndicadorMes_Den CHECK(Denominador>=0),
 Meta decimal(9,2) NOT NULL,Analisis nvarchar(3000) NULL,Equipos nvarchar(1000) NULL CONSTRAINT CK_AfIndicadorMes_Equipos CHECK(Equipos IS NULL OR ISJSON(Equipos)=1),
 UsuarioId int NOT NULL,Fecha datetimeoffset(0) NOT NULL,Version rowversion,CONSTRAINT UQ_AfIndicadorMes UNIQUE(IndicadorId,Anio,Mes));
GO
IF OBJECT_ID(N'dbo.AfIndicadorAccion',N'U') IS NULL
CREATE TABLE dbo.AfIndicadorAccion(
 Id int IDENTITY PRIMARY KEY,IndicadorId int NOT NULL CONSTRAINT FK_AfIndicadorAccion_Indicador REFERENCES dbo.AfIndicador(Id),Anio smallint NOT NULL,Mes tinyint NOT NULL CONSTRAINT CK_AfIndicadorAccion_Mes CHECK(Mes BETWEEN 1 AND 12),
 Que nvarchar(600) NOT NULL,Como nvarchar(600) NULL,Quien nvarchar(150) NOT NULL,Programada date NOT NULL,Ejecutada date NULL,Comentarios nvarchar(600) NULL,Retirada bit NOT NULL CONSTRAINT DF_AfIndicadorAccion_Retirada DEFAULT 0,
 UsuarioId int NOT NULL,Fecha datetimeoffset(0) NOT NULL,Version rowversion,INDEX IX_AfIndicadorAccion(IndicadorId,Anio));
GO
IF OBJECT_ID(N'dbo.AfIndicadorPresentacion',N'U') IS NULL
CREATE TABLE dbo.AfIndicadorPresentacion(
 Id int IDENTITY PRIMARY KEY,Anio smallint NOT NULL,Mes tinyint NOT NULL CONSTRAINT CK_AfIndicadorPresentacion_Mes CHECK(Mes BETWEEN 1 AND 12),Estado nvarchar(12) NOT NULL CONSTRAINT CK_AfIndicadorPresentacion_Estado CHECK(Estado IN(N'Presentado',N'Devuelto',N'Recibido')),
 PresentadoPorId int NOT NULL,Presentado datetimeoffset(0) NOT NULL,Nota nvarchar(600) NULL,RevisadoPorId int NULL,Revisado datetimeoffset(0) NULL,Observacion nvarchar(600) NULL,Version rowversion,CONSTRAINT UQ_AfIndicadorPresentacion UNIQUE(Anio,Mes));
GO
-- El tablero sirve a dos áreas. Acumula dice cómo se obtienen el semestre y el año: Suma (cantidades sumadas), Promedio (casos sobre el promedio de personas),
-- Maximo (los mismos casos se repiten cada mes) o Ultimo (la última medición). Semestral: solo es obligatorio en junio y diciembre.
IF COL_LENGTH(N'dbo.AfIndicador',N'Area') IS NULL ALTER TABLE dbo.AfIndicador ADD Area nvarchar(20) NOT NULL CONSTRAINT DF_AfIndicador_Area DEFAULT N'Sistemas' CONSTRAINT CK_AfIndicador_Area CHECK(Area IN(N'Sistemas',N'Calidad')),
 Acumula nvarchar(10) NOT NULL CONSTRAINT DF_AfIndicador_Acumula DEFAULT N'Suma' CONSTRAINT CK_AfIndicador_Acumula CHECK(Acumula IN(N'Suma',N'Promedio',N'Maximo',N'Ultimo')),Semestral bit NOT NULL CONSTRAINT DF_AfIndicador_Semestral DEFAULT 0;
IF COL_LENGTH(N'dbo.AfIndicadorMes',N'Items') IS NULL ALTER TABLE dbo.AfIndicadorMes ADD Items nvarchar(2000) NULL CONSTRAINT CK_AfIndicadorMes_Items CHECK(Items IS NULL OR ISJSON(Items)=1);
IF COL_LENGTH(N'dbo.AfIndicadorPresentacion',N'Area') IS NULL ALTER TABLE dbo.AfIndicadorPresentacion ADD Area nvarchar(20) NOT NULL CONSTRAINT DF_AfIndicadorPresentacion_Area DEFAULT N'Sistemas';
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_AfIndicador_Unidad' AND definition LIKE N'%Por 100000%')
BEGIN
 ALTER TABLE dbo.AfIndicador DROP CONSTRAINT CK_AfIndicador_Unidad;
 ALTER TABLE dbo.AfIndicador ADD CONSTRAINT CK_AfIndicador_Unidad CHECK(Unidad IN(N'Porcentaje',N'Días',N'Por 100',N'Por 100000'));
END;
-- Preguntas de los indicadores que se miden con una lista de verificación. El peso se reparte dentro de cada grupo.
IF OBJECT_ID(N'dbo.AfIndicadorItem',N'U') IS NULL
CREATE TABLE dbo.AfIndicadorItem(
 Id int IDENTITY PRIMARY KEY,IndicadorId int NOT NULL CONSTRAINT FK_AfIndicadorItem_Indicador REFERENCES dbo.AfIndicador(Id),Grupo nvarchar(120) NOT NULL,Pregunta nvarchar(300) NOT NULL,
 Peso decimal(5,2) NOT NULL CONSTRAINT CK_AfIndicadorItem_Peso CHECK(Peso>0),Orden int NOT NULL,Activo bit NOT NULL CONSTRAINT DF_AfIndicadorItem_Activo DEFAULT 1,CONSTRAINT UQ_AfIndicadorItem UNIQUE(IndicadorId,Orden));
GO
IF (SELECT COUNT(*) FROM sys.key_constraints k JOIN sys.index_columns c ON c.object_id=k.parent_object_id AND c.index_id=k.unique_index_id WHERE k.name=N'UQ_AfIndicadorPresentacion')=2
BEGIN
 ALTER TABLE dbo.AfIndicadorPresentacion DROP CONSTRAINT UQ_AfIndicadorPresentacion;
 ALTER TABLE dbo.AfIndicadorPresentacion ADD CONSTRAINT UQ_AfIndicadorPresentacion UNIQUE(Area,Anio,Mes);
END;
GO
INSERT dbo.AfIndicador(Codigo,Nombre,Objetivo,Numerador,Denominador,Unidad,Meta,MenorEsMejor,Dominio,Responsable,Fuente,Interesados,PorEquipos,Orden,Activo)
SELECT v.* FROM(VALUES
(N'MPM',N'Mantenimiento preventivo mensual',N'Asegurar que se realicen todos los mantenimientos programados para evitar fallos y reducir tiempos de inactividad.',N'Equipos con mantenimiento preventivo realizado',N'Equipos programados en el período',N'Porcentaje',100,0,N'Efectividad',N'Coordinador de Sistemas y auxiliar de Sistemas',N'Órdenes de mantenimiento de Sistemas',N'Dirección de Proyectos y Gerencia',1,1,1),
(N'ICU',N'Índice de creación de usuarios',N'Evaluar el aumento de usuarios registrados en un período e identificar tendencias de crecimiento.',N'Usuarios creados',N'Personal que ingresa a la clínica y necesita usuario',N'Porcentaje',100,0,N'Efectividad',N'Coordinador de Sistemas y auxiliar de Sistemas',N'Actas de entrega de usuario y notificaciones de Talento Humano',N'Dirección de Proyectos y Talento Humano',0,2,1),
(N'ISU',N'Índice de salidas de usuarios',N'Comprobar que se desactiven los usuarios del personal que se retira de la clínica.',N'Usuarios desactivados',N'Personal que egresa de la clínica y tenía usuario',N'Porcentaje',100,0,N'Continuidad',N'Coordinador de Sistemas y auxiliar de Sistemas',N'Notificaciones de retiro de Talento Humano',N'Dirección de Proyectos y Talento Humano',0,3,1),
(N'TRT',N'Tasa de resolución de tickets',N'Evaluar cuántos tickets se resuelven frente al total generado, para entender la capacidad del equipo de soporte.',N'Tickets solucionados',N'Tickets en el período',N'Porcentaje',100,0,N'Oportunidad',N'Coordinador de Sistemas y auxiliar de Sistemas',N'Mesa de ayuda',N'Dirección de Proyectos y Gerencia',0,4,1),
(N'TEP',N'Tiempo de espera promedio de tickets',N'Evaluar el tiempo promedio de respuesta de las solicitudes de soporte.',N'Tiempo total de respuesta de las solicitudes (días)',N'Número total de solicitudes',N'Días',1,1,N'Oportunidad',N'Coordinador de Sistemas y auxiliar de Sistemas',N'Mesa de ayuda',N'Dirección de Proyectos y Gerencia',0,5,1),
(N'IRR',N'Índice de respuestas rápidas',N'Evaluar la rapidez con la que se responden las solicitudes o tickets.',N'Tickets respondidos dentro del tiempo acordado',N'Tickets respondidos en el período',N'Porcentaje',100,0,N'Oportunidad',N'Coordinador de Sistemas y auxiliar de Sistemas',N'Mesa de ayuda',N'Dirección de Proyectos y Gerencia',0,6,0)
)v(Codigo,Nombre,Objetivo,Numerador,Denominador,Unidad,Meta,MenorEsMejor,Dominio,Responsable,Fuente,Interesados,PorEquipos,Orden,Activo) WHERE NOT EXISTS(SELECT 1 FROM dbo.AfIndicador a WHERE a.Codigo=v.Codigo);
GO
-- Navegación. Los permisos se copian de Gestión de la Información; recibir el tablero queda al principio solo para el Administrador.
DECLARE @N TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Descripcion nvarchar(250),Icono nvarchar(40),Orden int,Area nvarchar(80),Controlador nvarchar(80),Accion nvarchar(80));
INSERT @N VALUES
(N'af.sistemas.indicadores',N'Tablero de indicadores',N'Indicadores mensuales de Sistemas: resultados, análisis, plan de acción y presentación.',N'chart-no-axes-combined',6,N'ActivoFijo',N'Indicadores',N'Index'),
(N'af.sistemas.formatos',N'Formatos de Sistemas',N'Actas, solicitudes y reportes institucionales del área de Sistemas.',N'folder',72,N'TalentoHumano',N'Formatos',N'Sistemas');
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
SELECT n.Codigo,n.Nombre,n.Descripcion,n.Icono,p.Id,n.Orden,1,1,1,n.Area,n.Controlador,n.Accion FROM @N n JOIN dbo.NavModulos p ON p.Codigo=N'af.sistemas' WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT p.RolId,m.Id,p.Consultar,p.Crear,p.Editar,0,CASE WHEN m.Codigo=N'af.sistemas.indicadores' THEN 0 ELSE p.Aprobar END,p.Anular,p.Exportar,p.Imprimir
FROM dbo.NavPermisos p JOIN dbo.NavModulos g ON g.Id=p.ModuloId AND g.Codigo=N'af.sistemas.gestion' JOIN dbo.Roles r ON r.idRol=p.RolId JOIN dbo.NavModulos m ON m.Codigo IN(SELECT Codigo FROM @N)
WHERE NOT EXISTS(SELECT 1 FROM dbo.NavPermisos x WHERE x.RolId=p.RolId AND x.ModuloId=m.Id);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Sigav_ProcesoError @UsuarioId int,@Procedimiento nvarchar(128),@Referencia nvarchar(200),@Numero int,@Linea int,@Mensaje nvarchar(2000) AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.SigavProcesoError(Fecha,UsuarioId,Procedimiento,Referencia,Numero,Linea,Mensaje) VALUES(SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time',@UsuarioId,ISNULL(@Procedimiento,N'Sin procedimiento'),@Referencia,@Numero,@Linea,@Mensaje);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Sigav_Acceso @UsuarioId int,@Modulo nvarchar(80),@Accion nvarchar(20)=N'Consultar' AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol JOIN dbo.NavPermisos p ON p.RolId=r.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId
  WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND m.Codigo=@Modulo AND m.Activo=1 AND m.Implementado=1 AND p.Consultar=1
  AND CASE @Accion WHEN N'Consultar' THEN p.Consultar WHEN N'Crear' THEN p.Crear WHEN N'Editar' THEN p.Editar WHEN N'Aprobar' THEN p.Aprobar WHEN N'Anular' THEN p.Anular WHEN N'Imprimir' THEN p.Imprimir WHEN N'Exportar' THEN p.Exportar
   -- El rol Administrador solo elimina con el parámetro general en S.
   WHEN N'Eliminar' THEN CASE WHEN r.nombre=N'Administrador' AND NOT EXISTS(SELECT 1 FROM dbo.SistemaParametros WHERE AdministradorElimina=N'S') THEN 0 ELSE p.Eliminar END ELSE 0 END=1)
  THROW 51701,N'Tu perfil no tiene autorización para esta operación.',1;
END;
GO
-- La auditoría general guarda quién, cuándo y qué etapa; nunca el contenido del expediente.
CREATE OR ALTER PROCEDURE dbo.usp_Sigav_Auditar @UsuarioId int,@Entidad nvarchar(80),@Operacion nvarchar(30),@Registro nvarchar(100),@Despues nvarchar(max)=NULL,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues,Ip) SELECT SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time',ISNULL((SELECT usuario FROM dbo.Usuarios WHERE idCliente=@UsuarioId),N'Sistema'),@Entidad,@Operacion,@Registro,@Despues,@Ip;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Guardar
 @UsuarioId int,@Modulo nvarchar(80),@Individual bit,@Id int,@Version binary(8)=NULL,@Proceso nvarchar(40),@EmpleadoId int=NULL,@Titulo nvarchar(200),@Descripcion nvarchar(3000),@Responsable nvarchar(150),@Fecha date,@Limite date,@DatosJson nvarchar(max),@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'gestion:',@Proceso,N':',@Id),@Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END,@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time';
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,@Accion;
  SELECT @Titulo=LTRIM(RTRIM(@Titulo)),@Descripcion=LTRIM(RTRIM(@Descripcion)),@Responsable=LTRIM(RTRIM(@Responsable));
  IF ISNULL(@Titulo,N'')=N'' OR ISNULL(@Descripcion,N'')=N'' OR ISNULL(@Responsable,N'')=N'' OR ISNULL(@Proceso,N'')=N'' THROW 51703,N'Completa el título, el alcance y el responsable.',1;
  IF ISJSON(@DatosJson)=0 OR @DatosJson IS NULL THROW 51703,N'Los datos del formulario no son válidos.',1;
  IF @Fecha IS NULL OR @Limite IS NULL OR YEAR(@Fecha)<1900 OR YEAR(@Limite)>2100 OR @Limite<@Fecha THROW 51703,N'Revisa las fechas y el plazo.',1;
  IF @Individual=1 AND @EmpleadoId IS NULL THROW 51703,N'Este proceso requiere un colaborador.',1;
  IF @EmpleadoId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.ThEmpleado WHERE Id=@EmpleadoId) THROW 51703,N'Selecciona un colaborador registrado.',1;
  BEGIN TRAN;
  DECLARE @Estado nvarchar(30)=N'Programado',@Actual binary(8);
  IF @Id=0
  BEGIN
   INSERT dbo.ThGestionIntegral(Proceso,EmpleadoId,Titulo,Descripcion,Responsable,Fecha,Limite,Estado,DatosJson,RegistradoPorId,Registrado,Actualizado) VALUES(@Proceso,@EmpleadoId,@Titulo,@Descripcion,@Responsable,@Fecha,@Limite,@Estado,@DatosJson,@UsuarioId,@Ahora,@Ahora);
   SET @Id=CONVERT(int,SCOPE_IDENTITY());
  END
  ELSE
  BEGIN
   SELECT @Estado=Estado,@Actual=Version FROM dbo.ThGestionIntegral WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id AND Proceso=@Proceso;
   IF @Actual IS NULL THROW 51703,N'Registro no encontrado.',1;
   IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
   IF @Estado NOT IN(N'Programado',N'EnCurso') THROW 51703,N'Solo se editan registros programados o en ejecución.',1;
   UPDATE dbo.ThGestionIntegral SET EmpleadoId=@EmpleadoId,Titulo=@Titulo,Descripcion=@Descripcion,Responsable=@Responsable,Fecha=@Fecha,Limite=@Limite,DatosJson=@DatosJson,Actualizado=@Ahora WHERE Id=@Id;
  END;
  INSERT dbo.ThSeguimientoIntegral(GestionId,Nota,Estado,UsuarioId,Fecha) VALUES(@Id,CASE WHEN @Accion=N'Crear' THEN N'Registro programado.' ELSE N'Alcance y programación actualizados.' END,@Estado,@UsuarioId,@Ahora);
  DECLARE @R nvarchar(100)=CONCAT(N'gestion:',@Proceso,N':',@Id),@O nvarchar(30)=CASE WHEN @Accion=N'Crear' THEN N'Added' ELSE N'Modified' END,@J nvarchar(max)=(SELECT @Proceso Proceso,@EmpleadoId EmpleadoId,@Estado Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'ThGestionIntegral',@O,@R,@J,@Ip;
  COMMIT;SELECT @Id Id;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Avanzar @UsuarioId int,@Modulo nvarchar(80),@Id int,@Version binary(8)=NULL,@Estado nvarchar(30),@Nota nvarchar(2000),@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'gestion:',@Id,N' → ',@Estado),@Accion nvarchar(20)=CASE WHEN @Estado=N'Anulado' THEN N'Anular' WHEN @Estado IN(N'Aprobado',N'Finalizado') THEN N'Aprobar' ELSE N'Editar' END,@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time';
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,@Accion;
  SET @Nota=LTRIM(RTRIM(@Nota));IF ISNULL(LEN(@Nota),0)<10 THROW 51703,N'Describe la actuación entre 10 y 2000 caracteres.',1;
  BEGIN TRAN;
  DECLARE @Antes nvarchar(30),@Actual binary(8),@Autor int,@Proceso nvarchar(40),@Datos nvarchar(max),@Empleado int;
  SELECT @Antes=Estado,@Actual=Version,@Autor=RegistradoPorId,@Proceso=Proceso,@Datos=DatosJson,@Empleado=EmpleadoId FROM dbo.ThGestionIntegral WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id;
  IF @Actual IS NULL THROW 51703,N'Registro no encontrado.',1;
  IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
  IF @Antes IN(N'Finalizado',N'Anulado') THROW 51703,N'El expediente cerrado se conserva sin nuevas actuaciones.',1;
  IF @Estado<>@Antes
  BEGIN
   IF NOT(@Estado=N'Anulado' OR (@Antes=N'Programado' AND @Estado=N'EnCurso') OR (@Antes=N'EnCurso' AND @Estado=N'EnRevision') OR (@Antes=N'EnRevision' AND @Estado IN(N'EnCurso',N'Aprobado')) OR (@Antes=N'Aprobado' AND @Estado=N'Finalizado')) THROW 51703,N'El cambio de estado no corresponde a la etapa actual.',1;
   IF @Estado=N'Aprobado' AND @Autor=@UsuarioId THROW 51703,N'La aprobación debe realizarla un usuario diferente al creador del registro.',1;
   IF @Estado IN(N'Aprobado',N'Finalizado') AND NOT EXISTS(SELECT 1 FROM dbo.ThEvidenciaIntegral WHERE GestionId=@Id) THROW 51703,N'Adjunta evidencia antes de aprobar o finalizar.',1;
   IF @Estado IN(N'Aprobado',N'Finalizado') AND @Proceso=N'retiros' AND (SELECT COUNT(*) FROM OPENJSON(@Datos) WHERE [key] IN(N'accesos',N'activos',N'contratos',N'documentos') AND value=N'true')<4 THROW 51703,N'Completa la verificación de accesos, activos, contratos y documentos antes de aprobar o cerrar el retiro.',1;
  END;
  UPDATE dbo.ThGestionIntegral SET Estado=@Estado,Actualizado=@Ahora,AprobadoPorId=CASE WHEN @Estado=N'Aprobado' AND @Antes<>N'Aprobado' THEN @UsuarioId ELSE AprobadoPorId END WHERE Id=@Id;
  INSERT dbo.ThSeguimientoIntegral(GestionId,Nota,Estado,UsuarioId,Fecha) VALUES(@Id,@Nota,@Estado,@UsuarioId,@Ahora);
  DECLARE @R nvarchar(100)=CONCAT(N'gestion:',@Proceso,N':',@Id),@J nvarchar(max)=(SELECT @Proceso Proceso,@Empleado EmpleadoId,@Antes Anterior,@Estado Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'ThGestionIntegral',N'Modified',@R,@J,@Ip;
  COMMIT;SELECT @Id Id;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Resultado del período. NULL significa que no hubo casos, no que el resultado sea cero.
CREATE OR ALTER FUNCTION dbo.fn_Af_Indicador(@Num decimal(14,2),@Den decimal(14,2),@Unidad nvarchar(12)) RETURNS decimal(12,2) AS
BEGIN RETURN CASE WHEN @Den>0 THEN CONVERT(decimal(12,2),ROUND(CONVERT(decimal(28,8),@Num)*CASE @Unidad WHEN N'Días' THEN 1 WHEN N'Por 100000' THEN 100000 ELSE 100 END/@Den,2)) END;END;
GO
-- 0 indicadores, 1 períodos (1-12 meses, 21 y 22 semestres, 30 año), 2 plan de acción, 3 presentaciones, 4 datos que SIGAV ya conoce, 5 años con información, 6 preguntas de las listas de verificación.
CREATE OR ALTER PROCEDURE dbo.usp_Af_Indicadores @UsuarioId int,@Anio int,@SoloEnviados bit=0,@Area nvarchar(20)=N'Sistemas' AS
BEGIN
 -- @SoloEnviados: Dirección de Proyectos ve únicamente los meses presentados o recibidos, también en los totales.
 SET NOCOUNT ON;DECLARE @Modulo nvarchar(80)=CASE WHEN @SoloEnviados=1 THEN N'th.direccion.indicadores' WHEN @Area=N'Calidad' THEN N'cal.tablero' ELSE N'af.sistemas.indicadores' END;EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,N'Consultar';
 DECLARE @Meses TABLE(Mes tinyint PRIMARY KEY);INSERT @Meses SELECT v.Mes FROM(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12))v(Mes) WHERE @SoloEnviados=0 OR EXISTS(SELECT 1 FROM dbo.AfIndicadorPresentacion x WHERE x.Area=@Area AND x.Anio=@Anio AND x.Mes=v.Mes AND x.Estado IN(N'Presentado',N'Recibido'));
 IF @Anio IS NULL OR @Anio NOT BETWEEN 2020 AND 2099 THROW 51703,N'El año no es válido.',1;
 IF @Area IS NULL OR @Area NOT IN(N'Sistemas',N'Calidad') THROW 51703,N'El área no es válida.',1;
 SELECT * FROM dbo.AfIndicador WHERE Area=@Area ORDER BY Orden,Id;
 WITH B AS(SELECT m.IndicadorId,s.Periodo,i.Acumula,m.Numerador,m.Denominador,ROW_NUMBER() OVER(PARTITION BY m.IndicadorId,s.Periodo ORDER BY m.Mes DESC) N
   FROM dbo.AfIndicadorMes m JOIN @Meses e ON e.Mes=m.Mes JOIN dbo.AfIndicador i ON i.Id=m.IndicadorId AND i.Area=@Area CROSS APPLY(VALUES(20+(m.Mes+5)/6),(30))s(Periodo) WHERE m.Anio=@Anio),
 P AS(
  SELECT m.IndicadorId,CONVERT(int,m.Mes) Periodo,m.Numerador,m.Denominador,m.Meta,m.Analisis,m.Equipos,m.Items,m.UsuarioId,m.Fecha,m.Version FROM dbo.AfIndicadorMes m JOIN @Meses e ON e.Mes=m.Mes JOIN dbo.AfIndicador i ON i.Id=m.IndicadorId AND i.Area=@Area WHERE m.Anio=@Anio
  UNION ALL SELECT IndicadorId,Periodo,CONVERT(decimal(14,2),CASE Acumula WHEN N'Maximo' THEN MAX(Numerador) WHEN N'Ultimo' THEN MAX(CASE WHEN N=1 THEN Numerador END) ELSE SUM(Numerador) END),
   CONVERT(decimal(14,2),CASE Acumula WHEN N'Suma' THEN SUM(Denominador) WHEN N'Ultimo' THEN MAX(CASE WHEN N=1 THEN Denominador END) ELSE AVG(Denominador) END),NULL,NULL,NULL,NULL,NULL,NULL,NULL FROM B GROUP BY IndicadorId,Periodo,Acumula)
 SELECT p.IndicadorId,p.Periodo,p.Numerador,p.Denominador,r.Resultado,ISNULL(p.Meta,i.Meta) Meta,CASE WHEN r.Resultado IS NULL THEN NULL WHEN i.MenorEsMejor=1 AND r.Resultado<=ISNULL(p.Meta,i.Meta) OR i.MenorEsMejor=0 AND r.Resultado>=ISNULL(p.Meta,i.Meta) THEN CONVERT(bit,1) ELSE 0 END Cumple,p.Analisis,p.Equipos,p.Items,u.nombre Usuario,p.Fecha,p.Version
 FROM P p JOIN dbo.AfIndicador i ON i.Id=p.IndicadorId CROSS APPLY(SELECT dbo.fn_Af_Indicador(p.Numerador,p.Denominador,i.Unidad) Resultado)r LEFT JOIN dbo.Usuarios u ON u.idCliente=p.UsuarioId ORDER BY i.Orden,p.Periodo;
 SELECT a.* FROM dbo.AfIndicadorAccion a JOIN @Meses e ON e.Mes=a.Mes JOIN dbo.AfIndicador i ON i.Id=a.IndicadorId AND i.Area=@Area WHERE a.Anio=@Anio AND a.Retirada=0 ORDER BY a.Mes,a.Programada,a.Id;
 SELECT x.*,p.nombre PresentadoPor,r.nombre RevisadoPor FROM dbo.AfIndicadorPresentacion x LEFT JOIN dbo.Usuarios p ON p.idCliente=x.PresentadoPorId LEFT JOIN dbo.Usuarios r ON r.idCliente=x.RevisadoPorId WHERE x.Area=@Area AND x.Anio=@Anio ORDER BY x.Mes;
 DECLARE @D date=DATEFROMPARTS(@Anio,1,1),@H date=DATEFROMPARTS(@Anio+CASE WHEN @SoloEnviados=1 OR @Area<>N'Sistemas' THEN 0 ELSE 1 END,1,1);
 WITH O AS(SELECT o.Tipo,o.Estado,o.Programada,o.Cierre,CASE WHEN c.Nombre LIKE N'Impresora%' THEN N'Impresoras' WHEN c.Nombre=N'UPS' THEN N'UPS' WHEN c.Nombre LIKE N'Computador%' OR c.Nombre LIKE N'Port_til%' OR c.Nombre=N'Servidor' THEN N'Computadores' ELSE N'Otros' END Clase
   FROM dbo.AfMantenimiento o JOIN dbo.AfEquipo e ON e.Id=o.EquipoId JOIN dbo.AfCategoria c ON c.Id=e.CategoriaId WHERE c.Especialidad=N'Sistemas' AND o.Estado<>N'Cancelado')
 SELECT N'MPM' Codigo,MONTH(Programada) Mes,N'Programados' Dato,Clase,CONVERT(decimal(12,2),COUNT(*)) Valor FROM O WHERE Tipo=N'Preventivo' AND Programada>=@D AND Programada<@H GROUP BY MONTH(Programada),Clase
 UNION ALL SELECT N'MPM',MONTH(Cierre),CASE WHEN Tipo=N'Preventivo' THEN N'Realizados' ELSE N'Correctivos' END,Clase,COUNT(*) FROM O WHERE Estado=N'Finalizado' AND Cierre>=@D AND Cierre<@H GROUP BY MONTH(Cierre),Tipo,Clase
 UNION ALL SELECT v.Codigo,MONTH(v.Fecha),v.Dato,N'',SUM(v.Valor) FROM(
   SELECT N'TRT' Codigo,t.Creado Fecha,N'Denominador' Dato,CONVERT(decimal(12,2),1) Valor FROM dbo.TkTicket t JOIN dbo.TkArea a ON a.Id=t.AreaId WHERE a.Nombre=N'Sistemas'
   UNION ALL SELECT N'TRT',t.Resuelto,N'Numerador',1 FROM dbo.TkTicket t JOIN dbo.TkArea a ON a.Id=t.AreaId WHERE a.Nombre=N'Sistemas' AND t.Resuelto IS NOT NULL
   UNION ALL SELECT N'TEP',t.PrimeraRespuesta,x.Dato,x.Valor FROM dbo.TkTicket t JOIN dbo.TkArea a ON a.Id=t.AreaId CROSS APPLY(VALUES(N'Numerador',CONVERT(decimal(12,2),DATEDIFF(MINUTE,t.Creado,t.PrimeraRespuesta)/1440.0)),(N'Denominador',1))x(Dato,Valor) WHERE a.Nombre=N'Sistemas' AND t.PrimeraRespuesta IS NOT NULL
  )v WHERE v.Fecha>=@D AND v.Fecha<@H GROUP BY v.Codigo,MONTH(v.Fecha),v.Dato;
 -- En diciembre se abre también el año siguiente.
 SELECT Anio FROM(SELECT m.Anio FROM dbo.AfIndicadorMes m JOIN dbo.AfIndicador i ON i.Id=m.IndicadorId WHERE i.Area=@Area UNION SELECT YEAR(h.Hoy) FROM(SELECT SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time' Hoy)h
  UNION SELECT YEAR(h.Hoy)+1 FROM(SELECT SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time' Hoy)h WHERE MONTH(h.Hoy)=12)x ORDER BY Anio DESC;
 SELECT t.Id,t.IndicadorId,t.Grupo,t.Pregunta,t.Peso FROM dbo.AfIndicadorItem t JOIN dbo.AfIndicador i ON i.Id=t.IndicadorId WHERE i.Area=@Area AND t.Activo=1 ORDER BY t.IndicadorId,t.Orden;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Af_IndicadorMes @UsuarioId int,@IndicadorId int,@Anio int,@Mes int,@Version binary(8)=NULL,@Numerador decimal(12,2)=NULL,@Denominador decimal(12,2)=NULL,@Equipos nvarchar(1000)=NULL,@Analisis nvarchar(3000)=NULL,@Items nvarchar(2000)=NULL,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'indicador:',@IndicadorId,N':',@Anio,N'-',@Mes),@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time',@Area nvarchar(20)=(SELECT Area FROM dbo.AfIndicador WHERE Id=@IndicadorId);
 DECLARE @Modulo nvarchar(80)=CASE WHEN @Area=N'Calidad' THEN N'cal.tablero' ELSE N'af.sistemas.indicadores' END;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,N'Editar';
  IF @Mes IS NULL OR @Mes NOT BETWEEN 1 AND 12 OR @Anio IS NULL OR @Anio NOT BETWEEN 2020 AND 2099 THROW 51703,N'El período no es válido.',1;
  IF @Anio*12+@Mes>YEAR(@Ahora)*12+MONTH(@Ahora) THROW 51703,N'Ese mes todavía no ha llegado.',1;
  DECLARE @Meta decimal(9,2),@PorEquipos bit,@Unidad nvarchar(12);SELECT @Meta=Meta,@PorEquipos=PorEquipos,@Unidad=Unidad FROM dbo.AfIndicador WHERE Id=@IndicadorId AND Activo=1;
  IF @Meta IS NULL THROW 51703,N'El indicador no existe o está inactivo.',1;
  IF @PorEquipos=1
  BEGIN
   IF ISJSON(@Equipos)=0 OR @Equipos IS NULL THROW 51703,N'Registra los equipos programados y realizados.',1;
   DECLARE @E TABLE(Clase nvarchar(20),Programados int,Realizados int,Correctivos int);
   INSERT @E SELECT Clase,ISNULL(Programados,0),ISNULL(Realizados,0),ISNULL(Correctivos,0) FROM OPENJSON(@Equipos) WITH(Clase nvarchar(20),Programados int,Realizados int,Correctivos int);
   IF EXISTS(SELECT 1 FROM @E WHERE Clase IS NULL OR Clase NOT IN(N'Computadores',N'Impresoras',N'UPS',N'Otros',N'Sin clasificar') OR Programados<0 OR Realizados<0 OR Correctivos<0 OR Programados>99999 OR Realizados>99999 OR Correctivos>99999) OR EXISTS(SELECT 1 FROM @E GROUP BY Clase HAVING COUNT(*)>1) THROW 51703,N'Las cantidades por tipo de equipo no son válidas.',1;
   SELECT @Numerador=SUM(Realizados),@Denominador=SUM(Programados) FROM @E;SET @Equipos=(SELECT * FROM @E ORDER BY Clase FOR JSON PATH);
  END
  ELSE SET @Equipos=NULL;
  DECLARE @PorItems bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.AfIndicadorItem WHERE IndicadorId=@IndicadorId AND Activo=1) THEN 1 ELSE 0 END;
  IF @PorItems=1
  BEGIN
   IF ISJSON(@Items)=0 OR @Items IS NULL THROW 51703,N'Marca lo que se cumple en la lista de verificación.',1;
   IF EXISTS(SELECT 1 FROM OPENJSON(@Items) j WHERE NOT EXISTS(SELECT 1 FROM dbo.AfIndicadorItem t WHERE t.Id=TRY_CONVERT(int,j.value) AND t.IndicadorId=@IndicadorId)) THROW 51703,N'La lista de verificación cambió. Recarga la página.',1;
   -- Cada grupo vale lo mismo: lo cumplido sobre el peso total del grupo.
   SELECT @Numerador=SUM(g.Indice),@Denominador=COUNT(*) FROM(SELECT SUM(CASE WHEN j.value IS NOT NULL THEN t.Peso ELSE 0 END)/SUM(t.Peso) Indice FROM dbo.AfIndicadorItem t LEFT JOIN(SELECT DISTINCT TRY_CONVERT(int,value) value FROM OPENJSON(@Items))j ON j.value=t.Id WHERE t.IndicadorId=@IndicadorId AND t.Activo=1 GROUP BY t.Grupo)g;
  END
  ELSE SET @Items=NULL;
  IF @Numerador IS NULL OR @Denominador IS NULL OR @Numerador<0 OR @Denominador<0 THROW 51703,N'Escribe las dos cantidades del indicador, sin valores negativos.',1;
  IF @Denominador<>FLOOR(@Denominador) OR @Unidad<>N'Días' AND @PorItems=0 AND @Numerador<>FLOOR(@Numerador) THROW 51703,N'Las cantidades deben ser números enteros.',1;
  IF @Denominador=0 AND @Numerador>0 THROW 51703,N'No se puede calcular: hay casos realizados, pero el total del período está en cero.',1;
  SET @Analisis=NULLIF(LTRIM(RTRIM(@Analisis)),N'');
  BEGIN TRAN;
  IF EXISTS(SELECT 1 FROM dbo.AfIndicadorPresentacion WITH(UPDLOCK,HOLDLOCK) WHERE Area=@Area AND Anio=@Anio AND Mes=@Mes AND Estado IN(N'Presentado',N'Recibido')) THROW 51703,N'Este mes ya se presentó. Para corregirlo, Dirección de Proyectos debe devolverlo o se elimina la presentación.',1;
  DECLARE @Id int,@Actual binary(8);SELECT @Id=Id,@Actual=Version FROM dbo.AfIndicadorMes WITH(UPDLOCK,HOLDLOCK) WHERE IndicadorId=@IndicadorId AND Anio=@Anio AND Mes=@Mes;
  IF @Id IS NOT NULL AND (@Version IS NULL OR @Version<>@Actual) THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
  IF EXISTS(SELECT 1 FROM dbo.AfIndicadorMes WHERE Id=@Id AND Numerador=@Numerador AND Denominador=@Denominador AND ISNULL(Analisis,N'')=ISNULL(@Analisis,N'') AND ISNULL(Equipos,N'')=ISNULL(@Equipos,N'') AND ISNULL(Items,N'')=ISNULL(@Items,N'')) BEGIN COMMIT;RETURN;END;
  IF @Id IS NULL INSERT dbo.AfIndicadorMes(IndicadorId,Anio,Mes,Numerador,Denominador,Meta,Analisis,Equipos,Items,UsuarioId,Fecha) VALUES(@IndicadorId,@Anio,@Mes,@Numerador,@Denominador,@Meta,@Analisis,@Equipos,@Items,@UsuarioId,@Ahora);
  ELSE UPDATE dbo.AfIndicadorMes SET Numerador=@Numerador,Denominador=@Denominador,Analisis=@Analisis,Equipos=@Equipos,Items=@Items,UsuarioId=@UsuarioId,Fecha=@Ahora WHERE Id=@Id;
  DECLARE @J nvarchar(max)=(SELECT @Numerador Numerador,@Denominador Denominador FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@O nvarchar(30)=CASE WHEN @Id IS NULL THEN N'Added' ELSE N'Modified' END,@R nvarchar(100)=@Ref;
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'AfIndicadorMes',@O,@R,@J,@Ip;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Guarda el mes completo: todos los indicadores enviados o ninguno. Los que siguen en blanco se dejan pendientes.
CREATE OR ALTER PROCEDURE dbo.usp_Af_IndicadorMesGuardar @UsuarioId int,@Anio int,@Mes int,@Datos nvarchar(max),@Area nvarchar(20)=N'Sistemas',@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Codigo nvarchar(10),@N int=0,@Modulo nvarchar(80)=CASE WHEN @Area=N'Calidad' THEN N'cal.tablero' ELSE N'af.sistemas.indicadores' END;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,N'Editar';
  IF ISJSON(@Datos)=0 OR @Datos IS NULL THROW 51703,N'Los datos del mes no son válidos.',1;
  DECLARE @F TABLE(Fila int IDENTITY PRIMARY KEY,IndicadorId int,Version nvarchar(20),Numerador decimal(12,2),Denominador decimal(12,2),Equipos nvarchar(max),Analisis nvarchar(max),Items nvarchar(max));
  INSERT @F SELECT IndicadorId,Version,Numerador,Denominador,Equipos,Analisis,Items FROM OPENJSON(@Datos) WITH(IndicadorId int,Version nvarchar(20),Numerador decimal(12,2),Denominador decimal(12,2),Equipos nvarchar(max) AS JSON,Analisis nvarchar(max),Items nvarchar(max) AS JSON)
   WHERE NULLIF(Version,N'') IS NOT NULL OR Numerador IS NOT NULL OR Denominador IS NOT NULL OR Equipos IS NOT NULL OR Items IS NOT NULL OR NULLIF(LTRIM(Analisis),N'') IS NOT NULL;
  IF NOT EXISTS(SELECT 1 FROM @F) THROW 51703,N'Registra por lo menos un indicador.',1;
  IF EXISTS(SELECT 1 FROM @F WHERE LEN(Analisis)>3000) THROW 51703,N'Cada análisis admite hasta 3000 caracteres.',1;
  IF EXISTS(SELECT 1 FROM @F f WHERE NOT EXISTS(SELECT 1 FROM dbo.AfIndicador i WHERE i.Id=f.IndicadorId AND i.Area=@Area)) THROW 51703,N'El indicador no corresponde a este tablero.',1;
  BEGIN TRAN;
  DECLARE @I int=1,@T int=(SELECT MAX(Fila) FROM @F),@Ind int,@V binary(8),@Num decimal(12,2),@Den decimal(12,2),@Eq nvarchar(1000),@An nvarchar(3000),@It nvarchar(2000);
  WHILE @I<=@T
  BEGIN
   SELECT @Ind=f.IndicadorId,@V=CASE WHEN NULLIF(f.Version,N'') IS NULL THEN NULL ELSE CONVERT(binary(8),f.Version,1) END,@Num=f.Numerador,@Den=f.Denominador,@Eq=LEFT(f.Equipos,1000),@It=LEFT(f.Items,2000),@An=f.Analisis,@Codigo=(SELECT Codigo FROM dbo.AfIndicador WHERE Id=f.IndicadorId) FROM @F f WHERE f.Fila=@I;
   EXEC dbo.usp_Af_IndicadorMes @UsuarioId=@UsuarioId,@IndicadorId=@Ind,@Anio=@Anio,@Mes=@Mes,@Version=@V,@Numerador=@Num,@Denominador=@Den,@Equipos=@Eq,@Analisis=@An,@Items=@It,@Ip=@Ip;
   SELECT @I+=1,@N+=1;
  END;
  COMMIT;SELECT @N Guardados;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE(),@Ref nvarchar(200)=CONCAT(N'mes:',@Anio,N'-',@Mes);
  -- El detalle por indicador ya quedó anotado por el procedimiento interno.
  IF ISNULL(@EP,N'') NOT LIKE N'%usp_Af_IndicadorMes' EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;
  IF @EN BETWEEN 51700 AND 51799 AND @Codigo IS NOT NULL BEGIN SET @EM=@Codigo+N': '+@EM;THROW @EN,@EM,1;END;
  THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Af_IndicadorAccion @UsuarioId int,@Id int=0,@Version binary(8)=NULL,@Retirar bit=0,@IndicadorId int,@Anio int,@Mes int,@Que nvarchar(600)=NULL,@Como nvarchar(600)=NULL,@Quien nvarchar(150)=NULL,@Programada date=NULL,@Ejecutada date=NULL,@Comentarios nvarchar(600)=NULL,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'accion:',@Id,N':indicador:',@IndicadorId,N':',@Anio,N'-',@Mes),@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time';
 -- Con una acción existente manda el indicador guardado, no el que envíe la pantalla.
 DECLARE @Area nvarchar(20)=(SELECT Area FROM dbo.AfIndicador WHERE Id=CASE WHEN @Id>0 THEN (SELECT IndicadorId FROM dbo.AfIndicadorAccion WHERE Id=@Id) ELSE @IndicadorId END);
 DECLARE @Modulo nvarchar(80)=CASE WHEN @Area=N'Calidad' THEN N'cal.tablero' ELSE N'af.sistemas.indicadores' END;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,N'Editar';
  BEGIN TRAN;
  DECLARE @Actual binary(8);
  IF @Id>0
  BEGIN
   SELECT @Actual=Version,@IndicadorId=IndicadorId,@Anio=Anio,@Mes=CASE WHEN @Retirar=1 THEN Mes ELSE @Mes END FROM dbo.AfIndicadorAccion WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id AND Retirada=0;
   IF @Actual IS NULL THROW 51703,N'La acción no existe.',1;
   IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
  END;
  IF @Retirar=1 BEGIN IF ISNULL(@Id,0)=0 THROW 51703,N'La acción no existe.',1;UPDATE dbo.AfIndicadorAccion SET Retirada=1,UsuarioId=@UsuarioId,Fecha=@Ahora WHERE Id=@Id;END
  ELSE
  BEGIN
   SELECT @Que=NULLIF(LTRIM(RTRIM(@Que)),N''),@Como=NULLIF(LTRIM(RTRIM(@Como)),N''),@Quien=NULLIF(LTRIM(RTRIM(@Quien)),N''),@Comentarios=NULLIF(LTRIM(RTRIM(@Comentarios)),N'');
   IF @Que IS NULL OR @Quien IS NULL OR @Programada IS NULL THROW 51703,N'Completa qué se hará, quién responde y la fecha programada.',1;
   IF @Mes IS NULL OR @Mes NOT BETWEEN 1 AND 12 OR @Anio IS NULL OR @Anio NOT BETWEEN 2020 AND 2099 OR YEAR(@Programada) NOT BETWEEN 2020 AND 2099 THROW 51703,N'Revisa el período y la fecha programada.',1;
   IF @Ejecutada>CONVERT(date,@Ahora) THROW 51703,N'La fecha de ejecución no puede ser futura.',1;
   IF NOT EXISTS(SELECT 1 FROM dbo.AfIndicador WHERE Id=@IndicadorId) THROW 51703,N'El indicador no existe.',1;
   IF @Id>0 UPDATE dbo.AfIndicadorAccion SET Mes=@Mes,Que=@Que,Como=@Como,Quien=@Quien,Programada=@Programada,Ejecutada=@Ejecutada,Comentarios=@Comentarios,UsuarioId=@UsuarioId,Fecha=@Ahora WHERE Id=@Id;
   ELSE BEGIN INSERT dbo.AfIndicadorAccion(IndicadorId,Anio,Mes,Que,Como,Quien,Programada,Ejecutada,Comentarios,UsuarioId,Fecha) VALUES(@IndicadorId,@Anio,@Mes,@Que,@Como,@Quien,@Programada,@Ejecutada,@Comentarios,@UsuarioId,@Ahora);SET @Id=CONVERT(int,SCOPE_IDENTITY());END;
  END;
  DECLARE @R nvarchar(100)=CONCAT(N'accion:',@Id,N':indicador:',@IndicadorId),@O nvarchar(30)=CASE WHEN @Retirar=1 THEN N'Retirada' WHEN @Actual IS NULL THEN N'Added' ELSE N'Modified' END;
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'AfIndicadorAccion',@O,@R,NULL,@Ip;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- La ficha se puede ajustar sin tocar la fórmula. La meta nueva rige para los meses que se registren después.
CREATE OR ALTER PROCEDURE dbo.usp_Af_IndicadorFicha @UsuarioId int,@Id int,@Version binary(8)=NULL,@Objetivo nvarchar(600),@Meta decimal(9,2),@Responsable nvarchar(200),@Interpretacion nvarchar(600)=NULL,@Fuente nvarchar(300)=NULL,@Interesados nvarchar(300)=NULL,@Activo bit,@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'ficha:',@Id),@Area nvarchar(20),@Menor bit;SELECT @Area=Area,@Menor=MenorEsMejor FROM dbo.AfIndicador WHERE Id=@Id;
 DECLARE @Modulo nvarchar(80)=CASE WHEN @Area=N'Calidad' THEN N'cal.tablero' ELSE N'af.sistemas.indicadores' END;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,N'Editar';
  SELECT @Objetivo=NULLIF(LTRIM(RTRIM(@Objetivo)),N''),@Responsable=NULLIF(LTRIM(RTRIM(@Responsable)),N'');
  IF @Objetivo IS NULL OR @Responsable IS NULL THROW 51703,N'Completa el objetivo y el responsable.',1;
  IF @Meta IS NULL OR @Meta<0 OR @Meta=0 AND ISNULL(@Menor,0)=0 OR @Meta>100000 THROW 51703,N'La meta debe ser mayor que cero.',1;
  BEGIN TRAN;
  DECLARE @Actual binary(8),@MetaAntes decimal(9,2);SELECT @Actual=Version,@MetaAntes=Meta FROM dbo.AfIndicador WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id;
  IF @Actual IS NULL THROW 51703,N'El indicador no existe.',1;
  IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'El registro cambió en otra sesión. Recarga la página.',1;
  UPDATE dbo.AfIndicador SET Objetivo=@Objetivo,Meta=@Meta,Responsable=@Responsable,Interpretacion=NULLIF(LTRIM(RTRIM(@Interpretacion)),N''),Fuente=NULLIF(LTRIM(RTRIM(@Fuente)),N''),Interesados=NULLIF(LTRIM(RTRIM(@Interesados)),N''),Activo=@Activo WHERE Id=@Id;
  DECLARE @R nvarchar(100)=@Ref,@J nvarchar(max)=(SELECT @MetaAntes MetaAnterior,@Meta Meta,@Activo Activo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'AfIndicador',N'Modified',@R,@J,@Ip;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Reportes enviados a Dirección de Proyectos. Con @Avisos=1: lo que está por revisar y lo devuelto a quien lo presentó.
CREATE OR ALTER PROCEDURE dbo.usp_Af_IndicadorEntregas @UsuarioId int,@Avisos bit=0 AS
BEGIN
 SET NOCOUNT ON;IF @Avisos=0 EXEC dbo.usp_Sigav_Acceso @UsuarioId,N'th.direccion.indicadores',N'Consultar';
 DECLARE @Recibe bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol JOIN dbo.NavPermisos p ON p.RolId=u.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND m.Codigo=N'th.direccion.indicadores' AND p.Consultar=1 AND p.Aprobar=1) THEN 1 ELSE 0 END;
 SELECT x.Id,x.Area,x.Anio,x.Mes,x.Estado,ISNULL(u.nombre,u.usuario) PresentadoPor,x.Presentado,x.Nota,x.Observacion,ISNULL(c.Cumplen,0) Cumplen,ISNULL(c.Medidos,0) Medidos
 FROM dbo.AfIndicadorPresentacion x LEFT JOIN dbo.Usuarios u ON u.idCliente=x.PresentadoPorId
 OUTER APPLY(SELECT COUNT(r.R) Medidos,SUM(CASE WHEN i.MenorEsMejor=1 AND r.R<=m.Meta OR i.MenorEsMejor=0 AND r.R>=m.Meta THEN 1 ELSE 0 END) Cumplen FROM dbo.AfIndicadorMes m JOIN dbo.AfIndicador i ON i.Id=m.IndicadorId CROSS APPLY(SELECT dbo.fn_Af_Indicador(m.Numerador,m.Denominador,i.Unidad) R)r WHERE i.Area=x.Area AND m.Anio=x.Anio AND m.Mes=x.Mes)c
 WHERE @Avisos=0 OR @Recibe=1 AND x.Estado=N'Presentado' OR x.Estado=N'Devuelto' AND x.PresentadoPorId=@UsuarioId
 ORDER BY CASE WHEN x.Estado=N'Presentado' THEN 0 ELSE 1 END,x.Anio DESC,x.Mes DESC,x.Area;
END;
GO
-- Sistemas o Calidad presenta el mes; el Director de Proyecto lo recibe o lo devuelve. Eliminar quita la presentación y reabre el mes sin tocar sus datos.
CREATE OR ALTER PROCEDURE dbo.usp_Af_IndicadorPresentar @UsuarioId int,@Accion nvarchar(12),@Anio int,@Mes int,@Nota nvarchar(600)=NULL,@Area nvarchar(20)=N'Sistemas',@Ip nvarchar(64)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'tablero:',CASE WHEN @Area<>N'Sistemas' THEN LOWER(@Area)+N':' END,@Anio,N'-',@Mes,N':',@Accion),@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time',@P nvarchar(20)=CASE @Accion WHEN N'Presentar' THEN N'Editar' WHEN N'Eliminar' THEN N'Eliminar' ELSE N'Aprobar' END,@Modulo nvarchar(80)=CASE WHEN @Accion IN(N'Recibir',N'Devolver') THEN N'th.direccion.indicadores' WHEN @Area=N'Calidad' THEN N'cal.tablero' ELSE N'af.sistemas.indicadores' END;
 BEGIN TRY
  EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,@P;
  IF @Accion IS NULL OR @Accion NOT IN(N'Presentar',N'Recibir',N'Devolver',N'Eliminar') THROW 51703,N'La acción no es válida.',1;
  IF @Area IS NULL OR @Area NOT IN(N'Sistemas',N'Calidad') THROW 51703,N'El área no es válida.',1;
  IF @Mes IS NULL OR @Mes NOT BETWEEN 1 AND 12 OR @Anio IS NULL OR @Anio NOT BETWEEN 2020 AND 2099 THROW 51703,N'El período no es válido.',1;
  SET @Nota=NULLIF(LTRIM(RTRIM(@Nota)),N'');
  BEGIN TRAN;
  DECLARE @Estado nvarchar(12),@Por int,@M nvarchar(600),@Fecha datetimeoffset(0);SELECT @Estado=Estado,@Por=PresentadoPorId,@Fecha=Presentado FROM dbo.AfIndicadorPresentacion WITH(UPDLOCK,HOLDLOCK) WHERE Area=@Area AND Anio=@Anio AND Mes=@Mes;
  IF @Accion=N'Presentar'
  BEGIN
   IF @Estado IN(N'Presentado',N'Recibido') THROW 51703,N'Este mes ya se presentó.',1;
   IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol WHERE u.estado=1 AND r.estado=1 AND r.nombre=N'Director de Proyecto') THROW 51703,N'No hay una persona activa con el rol Director de Proyecto para recibir los indicadores.',1;
   SELECT @M=STRING_AGG(i.Codigo,N', ') WITHIN GROUP(ORDER BY i.Orden) FROM dbo.AfIndicador i WHERE i.Area=@Area AND i.Activo=1 AND (i.Semestral=0 OR @Mes IN(6,12)) AND NOT EXISTS(SELECT 1 FROM dbo.AfIndicadorMes m WHERE m.IndicadorId=i.Id AND m.Anio=@Anio AND m.Mes=@Mes);
   IF @M IS NOT NULL BEGIN SET @M=N'Faltan indicadores por registrar en este mes: '+@M+N'.';THROW 51703,@M,1;END;
   SELECT @M=STRING_AGG(i.Codigo,N', ') WITHIN GROUP(ORDER BY i.Orden) FROM dbo.AfIndicador i JOIN dbo.AfIndicadorMes m ON m.IndicadorId=i.Id AND m.Anio=@Anio AND m.Mes=@Mes CROSS APPLY(SELECT dbo.fn_Af_Indicador(m.Numerador,m.Denominador,i.Unidad) R)r
    WHERE i.Area=@Area AND i.Activo=1 AND m.Analisis IS NULL AND (i.MenorEsMejor=0 AND r.R<m.Meta OR i.MenorEsMejor=1 AND r.R>m.Meta);
   IF @M IS NOT NULL BEGIN SET @M=N'Explica en el análisis por qué no se cumplió la meta: '+@M+N'.';THROW 51703,@M,1;END;
   IF @Estado IS NULL INSERT dbo.AfIndicadorPresentacion(Area,Anio,Mes,Estado,PresentadoPorId,Presentado,Nota) VALUES(@Area,@Anio,@Mes,N'Presentado',@UsuarioId,@Ahora,@Nota);
   ELSE UPDATE dbo.AfIndicadorPresentacion SET Estado=N'Presentado',PresentadoPorId=@UsuarioId,Presentado=@Ahora,Nota=@Nota,RevisadoPorId=NULL,Revisado=NULL WHERE Area=@Area AND Anio=@Anio AND Mes=@Mes;
  END
  ELSE IF @Accion=N'Eliminar'
  BEGIN
   IF @Estado IS NULL THROW 51703,N'Este mes no tiene una presentación para eliminar.',1;
   DELETE dbo.AfIndicadorPresentacion WHERE Area=@Area AND Anio=@Anio AND Mes=@Mes;
  END
  ELSE
  BEGIN
   IF @Accion=N'Recibir' AND ISNULL(@Estado,N'')<>N'Presentado' OR @Accion=N'Devolver' AND ISNULL(@Estado,N'') NOT IN(N'Presentado',N'Recibido') THROW 51703,N'Este mes no está presentado.',1;
   IF @Accion=N'Recibir' AND @Por=@UsuarioId THROW 51703,N'Lo recibe una persona diferente a quien lo presentó.',1;
   IF @Accion=N'Devolver' AND ISNULL(LEN(@Nota),0)<10 THROW 51703,N'Explica qué se debe corregir.',1;
   UPDATE dbo.AfIndicadorPresentacion SET Estado=CASE WHEN @Accion=N'Recibir' THEN N'Recibido' ELSE N'Devuelto' END,RevisadoPorId=@UsuarioId,Revisado=@Ahora,Observacion=@Nota WHERE Area=@Area AND Anio=@Anio AND Mes=@Mes;
  END;
  DECLARE @R nvarchar(100)=CONCAT(N'tablero:',CASE WHEN @Area<>N'Sistemas' THEN LOWER(@Area)+N':' END,@Anio,N'-',@Mes),@J nvarchar(max)=(SELECT @Estado Anterior,@Accion Accion,CASE WHEN @Accion=N'Eliminar' THEN @Por END PresentadoPorId,CASE WHEN @Accion=N'Eliminar' THEN @Fecha END Presentado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Op nvarchar(30)=CASE WHEN @Accion=N'Eliminar' THEN N'Deleted' ELSE N'Modified' END;
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'AfIndicadorPresentacion',@Op,@R,@J,@Ip;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
