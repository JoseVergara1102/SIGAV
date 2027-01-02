-- Reglas de negocio de Nómina. Ejecutar únicamente en SigavSeguridad.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Instala los procesos en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmEmpresa',N'U') IS NULL THROW 51000,N'Prepara primero la base de Nómina.',1;
IF OBJECT_ID(N'dbo.NmTrazaProceso',N'U') IS NULL
CREATE TABLE dbo.NmTrazaProceso(Id bigint IDENTITY PRIMARY KEY,Fecha datetimeoffset NOT NULL,UsuarioId int NOT NULL,Entidad nvarchar(80) NOT NULL,RegistroId int NOT NULL,Operacion nvarchar(30) NOT NULL,Antes nvarchar(max) NULL,Despues nvarchar(max) NULL,Motivo nvarchar(1000) NULL);
-- Liquidación definitiva que cerró el contrato. La nómina lo sigue incluyendo hasta su fecha final para pagar los últimos días.
IF COL_LENGTH(N'dbo.NmContrato',N'RetiroId') IS NULL ALTER TABLE dbo.NmContrato ADD RetiroId int NULL;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ExigirAcceso @UsuarioId int,@Modulo nvarchar(80),@Accion nvarchar(20)=N'Consultar'
AS
BEGIN
 SET NOCOUNT ON;
 IF @Accion NOT IN(N'Consultar',N'Crear',N'Editar',N'Aprobar',N'Anular',N'Exportar') THROW 51001,N'Acción no autorizada.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol
 JOIN dbo.NavPermisos p ON p.RolId=r.idRol JOIN dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE u.idCliente=@UsuarioId AND u.usuario COLLATE Latin1_General_100_BIN2=N'admin' AND r.nombre COLLATE Latin1_General_100_BIN2=N'Administrador' AND u.estado=1 AND r.estado=1
 AND m.Codigo=@Modulo AND m.Activo=1 AND m.Implementado=1 AND p.Consultar=1 AND
 CASE @Accion WHEN N'Consultar' THEN p.Consultar WHEN N'Crear' THEN p.Crear WHEN N'Editar' THEN p.Editar WHEN N'Aprobar' THEN p.Aprobar WHEN N'Anular' THEN p.Anular WHEN N'Exportar' THEN p.Exportar END=1)
 THROW 51001,N'Acceso reservado a admin con rol Administrador y permiso de la operación.',1;
 DECLARE @Inactivos int;
 ;WITH Jerarquia AS(SELECT Id,PadreId,Activo,Implementado FROM dbo.NavModulos WHERE Codigo=@Modulo UNION ALL SELECT m.Id,m.PadreId,m.Activo,m.Implementado FROM dbo.NavModulos m JOIN Jerarquia j ON j.PadreId=m.Id)
 SELECT @Inactivos=COUNT(*) FROM Jerarquia WHERE Activo=0 OR Implementado=0;
 IF @Inactivos>0 THROW 51001,N'El módulo o uno de sus grupos está deshabilitado.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_Inicio @UsuarioId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.panel',N'Consultar';
 SELECT (SELECT COUNT(*) FROM dbo.vw_Nm_Empresa WHERE Activa=1) Empresas,(SELECT COUNT(*) FROM dbo.NmEmpleado WHERE Activo=1) Empleados,(SELECT COUNT(*) FROM dbo.NmContrato WHERE Activo=1) Contratos,(SELECT COUNT(*) FROM dbo.NmPeriodo WHERE Estado=N'Abierto') PeriodosAbiertos,(SELECT COUNT(*) FROM dbo.NmConcepto WHERE Activo=1) Conceptos,(SELECT COUNT(*) FROM dbo.NmNovedad) Novedades;
 SELECT TOP(5) p.Id,p.Codigo,p.Nombre,p.Inicio,p.Fin,p.Estado,p.EmpresaId,e.Nombre Empresa FROM dbo.NmPeriodo p JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId ORDER BY p.Inicio DESC,p.Id DESC;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_Preparacion @UsuarioId int,@EmpresaId int=NULL,@Anio int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.produccion',N'Consultar';
 IF @Anio NOT BETWEEN 2000 AND 2200 THROW 51003,N'Vigencia inválida.',1;
 IF @EmpresaId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId) THROW 51004,N'Empresa no encontrada.',1;
 IF @EmpresaId IS NULL SELECT TOP(1) @EmpresaId=Id FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT Id,Nombre,Nit,Activa,CASE WHEN Id=@EmpresaId THEN CONVERT(bit,1) ELSE CONVERT(bit,0) END Seleccionada FROM dbo.vw_Nm_Empresa ORDER BY Nombre;
 DECLARE @Contratos int,@Inactivos int,@Afiliaciones int,@Medios int,@Conceptos int,@Periodos int,@Fuente nvarchar(500);
 SELECT @Fuente=Fuente FROM dbo.NmParametroAnual WHERE Anio=@Anio AND SalarioMinimo>0 AND Uvt>0 AND ISNULL(LTRIM(RTRIM(Fuente)),N'')<>N'';
 SELECT @Contratos=COUNT(*),@Inactivos=ISNULL(SUM(CASE WHEN e.Activo=0 THEN 1 ELSE 0 END),0),@Afiliaciones=ISNULL(SUM(CASE WHEN c.EpsId IS NULL OR c.PensionId IS NULL OR c.ArlId IS NULL OR c.CajaId IS NULL OR c.CesantiasId IS NULL THEN 1 ELSE 0 END),0),@Medios=ISNULL(SUM(CASE WHEN c.MedioPagoId IS NULL THEN 1 ELSE 0 END),0)
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND c.Inicio<=DATEFROMPARTS(@Anio,12,31) AND (c.Fin IS NULL OR c.Fin>=DATEFROMPARTS(@Anio,1,1));
 SELECT @Conceptos=COUNT(*) FROM dbo.NmConcepto WHERE Activo=1;SELECT @Periodos=COUNT(*) FROM dbo.NmPeriodo WHERE EmpresaId=@EmpresaId AND YEAR(Inicio)=@Anio;
 SELECT Nombre,CONVERT(bit,Cumple) Cumple,Evidencia FROM (VALUES
 (N'Empresa activa',CASE WHEN EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),ISNULL((SELECT Nombre FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId),N'Registra y selecciona una empresa.'))),
 (N'Parámetros de la vigencia registrados',CASE WHEN @Fuente IS NOT NULL THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),ISNULL(N'Fuente registrada: '+@Fuente+N'. Requiere revisión normativa.',N'No hay parámetros válidos registrados para la vigencia.'))),
 (N'Conceptos activos',CASE WHEN @Conceptos>0 THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),CONCAT(@Conceptos,N' conceptos activos. Verifica sus reglas y bases antes de calcular.'))),
 (N'Contratos registrados para la vigencia',CASE WHEN @Contratos>0 THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),CONCAT(@Contratos,N' contratos activos con vigencia coincidente.'))),
 (N'Empleados de los contratos activos',CASE WHEN @Contratos>0 AND @Inactivos=0 THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),CONCAT(@Inactivos,N' contratos relacionados con empleados inactivos.'))),
 (N'Campos de afiliación para revisión',CASE WHEN @Contratos>0 AND @Afiliaciones=0 THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),CONCAT(@Afiliaciones,N' contratos con entidades por registrar. Las excepciones legales requieren revisión por régimen.'))),
 (N'Medios de pago registrados',CASE WHEN @Contratos>0 AND @Medios=0 THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),CONCAT(@Medios,N' contratos sin medio de pago. Falta la verificación bancaria.'))),
 (N'Periodos de la empresa',CASE WHEN @Periodos>0 THEN 1 ELSE 0 END,CONVERT(nvarchar(1200),CONCAT(@Periodos,N' periodos registrados en la vigencia seleccionada.')))) controles(Nombre,Cumple,Evidencia);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_Bloqueo
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @r int;
 EXEC @r=sys.sp_getapplock @Resource=N'Sigav.Nomina.Procesos',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=15000;
 IF @r<0 THROW 51002,N'Hay otro proceso de Nómina en curso. Intenta nuevamente.',1;
END;
GO
-- Código y nombre salen de las fechas: 202612 mensual, 202612-1 y 202612-2 por quincena, 202612-S1 por semana. El grupo se agrega al final.
CREATE OR ALTER FUNCTION dbo.fn_Nm_NombrePeriodo(@Inicio date,@Periodicidad nvarchar(20),@GrupoId int)
RETURNS TABLE AS RETURN
 SELECT CONVERT(nvarchar(40),CONVERT(char(6),@Inicio,112)+CASE @Periodicidad WHEN N'Quincenal' THEN CASE WHEN DAY(@Inicio)<16 THEN N'-1' ELSE N'-2' END WHEN N'Semanal' THEN N'-S'+CONVERT(nvarchar(2),(DAY(@Inicio)-1)/7+1) ELSE N'' END+ISNULL(N'-'+LEFT((SELECT Codigo FROM dbo.NmCatalogo WHERE Id=@GrupoId),24),N'')) Codigo,
 CONVERT(nvarchar(120),CHOOSE(MONTH(@Inicio),N'Enero',N'Febrero',N'Marzo',N'Abril',N'Mayo',N'Junio',N'Julio',N'Agosto',N'Septiembre',N'Octubre',N'Noviembre',N'Diciembre')+N' '+CONVERT(nvarchar(4),YEAR(@Inicio))+CASE @Periodicidad WHEN N'Quincenal' THEN CASE WHEN DAY(@Inicio)<16 THEN N' · primera quincena' ELSE N' · segunda quincena' END WHEN N'Semanal' THEN N' · semana '+CONVERT(nvarchar(2),(DAY(@Inicio)-1)/7+1) ELSE N'' END+ISNULL(N' · '+LEFT((SELECT Nombre FROM dbo.NmCatalogo WHERE Id=@GrupoId),70),N'')) Nombre;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarRegistro
 @UsuarioId int,@Entidad nvarchar(80),@Datos nvarchar(max),@Id int=0 OUTPUT,@Version binary(8)=NULL,@SinResultado bit=0
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Modulo nvarchar(80)=CASE @Entidad WHEN N'NmEmpresa' THEN N'nom.empresas' WHEN N'NmEmpleado' THEN N'nom.empleados' WHEN N'NmCatalogo' THEN N'nom.catalogos' WHEN N'NmContrato' THEN N'nom.contratos' WHEN N'NmPeriodo' THEN N'nom.periodos' WHEN N'NmConcepto' THEN N'nom.conceptos' WHEN N'NmNovedad' THEN N'nom.novedades' WHEN N'NmParametroAnual' THEN N'nom.parametros' END;
 IF @Modulo IS NULL OR ISJSON(@Datos)<>1 OR LEFT(LTRIM(@Datos),1)<>N'{' THROW 51003,N'Registro inválido.',1;
 DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,@Modulo,@Accion;
 IF @Entidad=N'NmEmpresa' THROW 51003,N'La empresa se administra en Configuración / Organización institucional.',1;
 BEGIN TRY
 BEGIN TRAN;
 EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Antes nvarchar(max),@Despues nvarchar(max),@Actual binary(8),@Sql nvarchar(max),@Tabla nvarchar(260)=N'dbo.'+QUOTENAME(@Entidad);
 IF @Id<>0
 BEGIN
  SET @Sql=N'SELECT @V=Version,@A=(SELECT t.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM '+@Tabla+N' t WITH(UPDLOCK,HOLDLOCK) WHERE Id=@I;';
  EXEC sys.sp_executesql @Sql,N'@I int,@V binary(8) OUTPUT,@A nvarchar(max) OUTPUT',@Id,@Actual OUTPUT,@Antes OUTPUT;
  IF @Actual IS NULL THROW 51004,N'El registro no existe.',1;
  IF @Version IS NULL OR @Actual<>@Version THROW 51005,N'El registro cambió. Recarga la página antes de guardar.',1;
 END;
 -- Únicamente se aceptan columnas físicas de las ocho entidades permitidas.
 IF EXISTS(SELECT 1 FROM OPENJSON(@Datos) j LEFT JOIN sys.columns c ON c.object_id=OBJECT_ID(@Tabla) AND c.name=j.[key] COLLATE DATABASE_DEFAULT WHERE c.column_id IS NULL OR c.is_identity=1 OR c.system_type_id=189 OR j.type IN(4,5))
 OR EXISTS(SELECT [key] FROM OPENJSON(@Datos) GROUP BY [key] HAVING COUNT(*)>1) THROW 51003,N'El registro contiene campos inválidos o repetidos.',1;
 IF EXISTS(SELECT 1 FROM sys.columns c LEFT JOIN OPENJSON(@Datos) j ON j.[key] COLLATE DATABASE_DEFAULT=c.name WHERE c.object_id=OBJECT_ID(@Tabla) AND c.is_identity=0 AND c.system_type_id<>189 AND c.is_nullable=0 AND c.default_object_id=0 AND (j.[key] IS NULL OR j.type=0)) THROW 51003,N'Completa todos los campos obligatorios.',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@Datos) j JOIN sys.columns c ON c.object_id=OBJECT_ID(@Tabla) AND c.name=j.[key] COLLATE DATABASE_DEFAULT WHERE c.system_type_id IN(167,175,231,239) AND c.max_length<>-1 AND DATALENGTH(j.value)>CASE WHEN c.system_type_id IN(231,239) THEN c.max_length ELSE c.max_length*2 END) THROW 51003,N'Un campo supera la longitud permitida.',1;
 DECLARE @Nombre nvarchar(4000)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Nombre'))),@Codigo nvarchar(4000)=UPPER(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Codigo')))),@Tipo nvarchar(40)=JSON_VALUE(@Datos,'$.Tipo');
 IF JSON_VALUE(@Datos,'$.Nombre') IS NOT NULL SET @Datos=JSON_MODIFY(@Datos,'$.Nombre',@Nombre);
 IF JSON_VALUE(@Datos,'$.Codigo') IS NOT NULL SET @Datos=JSON_MODIFY(@Datos,'$.Codigo',@Codigo);
 -- El dinero se guarda en pesos enteros.
 IF @Entidad=N'NmNovedad' AND TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Valor')) IS NOT NULL SET @Datos=JSON_MODIFY(@Datos,'$.Valor',CONVERT(bigint,ROUND(TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Valor')),0)));
 IF @Entidad=N'NmContrato' AND TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Salario')) IS NOT NULL SET @Datos=JSON_MODIFY(@Datos,'$.Salario',CONVERT(bigint,ROUND(TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Salario')),0)));
 -- Un periodo sin código o sin nombre los recibe según sus fechas; si el código ya existe se numera.
 IF @Entidad=N'NmPeriodo' AND (ISNULL(@Codigo,N'')=N'' OR ISNULL(@Nombre,N'')=N'') AND TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Inicio'),23) IS NOT NULL
 BEGIN
  DECLARE @CodigoBase nvarchar(40),@NombreBase nvarchar(120),@Orden int=1;
  SELECT @CodigoBase=UPPER(Codigo),@NombreBase=Nombre FROM dbo.fn_Nm_NombrePeriodo(TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Inicio'),23),JSON_VALUE(@Datos,'$.Periodicidad'),TRY_CONVERT(int,JSON_VALUE(@Datos,'$.GrupoId')));
  IF ISNULL(@Codigo,N'')=N''
  BEGIN
   SET @Codigo=@CodigoBase;
   WHILE EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id<>@Id AND EmpresaId=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.EmpresaId')) AND Codigo=@Codigo) BEGIN SET @Orden+=1;SET @Codigo=LEFT(@CodigoBase,36)+N'.'+CONVERT(nvarchar(3),@Orden);END;
   SET @Datos=JSON_MODIFY(@Datos,'$.Codigo',@Codigo);
  END;
  IF ISNULL(@Nombre,N'')=N'' BEGIN SET @Nombre=@NombreBase;SET @Datos=JSON_MODIFY(@Datos,'$.Nombre',@Nombre);END;
 END;
 IF @Entidad IN(N'NmCatalogo',N'NmConcepto',N'NmPeriodo') AND ISNULL(@Nombre,N'')=N'' THROW 51003,N'Ingresa el nombre.',1;
 IF @Entidad IN(N'NmCatalogo',N'NmConcepto',N'NmPeriodo') AND ISNULL(@Codigo,N'')=N'' THROW 51003,N'Ingresa el código.',1;
 DECLARE @Empresa int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.EmpresaId')),@Empleado int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.EmpleadoId')),@Grupo int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.GrupoId')),
 @Inicio date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Inicio'),23),@Fin date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fin'),23),@Periodicidad nvarchar(20)=JSON_VALUE(@Datos,'$.Periodicidad'),@Activo bit=CASE JSON_VALUE(@Datos,'$.Activo') WHEN N'true' THEN 1 WHEN N'false' THEN 0 END;
 IF @Entidad=N'NmCatalogo'
 BEGIN
  IF @Tipo NOT IN(N'cargos',N'centros-costo',N'centros-trabajo',N'unidades',N'grupos',N'tipos-contrato',N'vinculaciones',N'eps',N'pensiones',N'cesantias',N'arl',N'cajas',N'bancos',N'medios-pago',N'ausencias',N'incapacidades',N'retiros',N'profesiones',N'niveles-estudio',N'generos',N'estados-civiles',N'tipos-sangre') THROW 51003,N'Catálogo inválido.',1;
  IF @Id<>0 AND JSON_VALUE(@Antes,'$.Tipo')<>@Tipo THROW 51003,N'No se puede cambiar el tipo del catálogo.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Tipo=@Tipo AND Codigo=@Codigo AND Id<>@Id) THROW 51006,N'Ya existe ese código en el catálogo.',1;
 END;
 IF @Entidad=N'NmEmpleado'
 BEGIN
  DECLARE @Identificacion nvarchar(4000)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Identificacion'))),@TipoIdentificacion nvarchar(10)=JSON_VALUE(@Datos,'$.TipoIdentificacion'),@Nombres nvarchar(4000)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Nombres'))),@Apellidos nvarchar(4000)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Apellidos')));
  IF @TipoIdentificacion NOT IN(N'CC',N'CE',N'TI',N'PA',N'PEP',N'PPT',N'OTRO') OR ISNULL(@Identificacion,N'')=N'' OR ISNULL(@Nombres,N'')=N'' OR ISNULL(@Apellidos,N'')=N'' THROW 51003,N'Completa identificación, nombres y apellidos válidos.',1;
  IF TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Nacimiento'),23)>CONVERT(date,DATEADD(hour,-5,SYSUTCDATETIME())) THROW 51003,N'La fecha de nacimiento no puede ser futura.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmEmpleado WHERE Id<>@Id AND TipoIdentificacion=@TipoIdentificacion AND Identificacion=@Identificacion) THROW 51006,N'Ya existe un empleado con esa identificación.',1;
  -- El nombre del municipio de residencia siempre sale del catálogo; una versión anterior que no envía el campo conserva lo registrado.
  IF EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key]=N'MunicipioResidenciaId')
  BEGIN
   IF EXISTS(SELECT 1 FROM (VALUES(JSON_VALUE(@Datos,'$.MunicipioResidenciaId')),(JSON_VALUE(@Datos,'$.MunicipioNacimientoId'))) v(Valor) WHERE v.Valor IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmMunicipio m WHERE m.Id=TRY_CONVERT(int,v.Valor))) THROW 51003,N'Selecciona un municipio válido.',1;
   SET @Datos=JSON_MODIFY(@Datos,'$.Municipio',(SELECT Nombre FROM dbo.NmMunicipio WHERE Id=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.MunicipioResidenciaId'))));
   IF JSON_VALUE(@Datos,'$.MunicipioResidenciaId') IS NULL SET @Datos=JSON_MODIFY(JSON_MODIFY(@Datos,'$.Municipio',N''),'strict $.Municipio',NULL);
  END;
  -- Una opción desactivada solo se conserva si la ficha ya la tenía.
  IF EXISTS(SELECT 1 FROM (VALUES(N'ProfesionId',N'profesiones'),(N'NivelEstudioId',N'niveles-estudio'),(N'GeneroId',N'generos'),(N'EstadoCivilId',N'estados-civiles'),(N'TipoSangreId',N'tipos-sangre')) campos(Campo,Tipo)
  CROSS APPLY(SELECT JSON_VALUE(@Datos,N'$.'+Campo) Valor,JSON_VALUE(@Antes,N'$.'+Campo) Anterior) valor
  WHERE valor.Valor IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Id=TRY_CONVERT(int,valor.Valor) AND Tipo=campos.Tipo AND (Activo=1 OR valor.Valor=valor.Anterior))) THROW 51003,N'Selecciona una profesión y datos personales válidos de los catálogos.',1;
  IF EXISTS(SELECT 1 FROM (VALUES(JSON_VALUE(@Datos,'$.NumeroHijos')),(JSON_VALUE(@Datos,'$.PersonasACargo'))) v(Valor) WHERE v.Valor IS NOT NULL AND ISNULL(TRY_CONVERT(int,v.Valor),-1) NOT BETWEEN 0 AND 30) THROW 51003,N'El número de hijos y de personas a cargo debe estar entre 0 y 30.',1;
  SET @Datos=JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(@Datos,'$.Identificacion',@Identificacion),'$.Nombres',@Nombres),'$.Apellidos',@Apellidos);
 END;
 IF @Entidad IN(N'NmContrato',N'NmPeriodo')
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@Empresa AND Activa=1) THROW 51003,N'Selecciona una empresa activa.',1;
  IF @Inicio IS NULL OR (@Fin IS NOT NULL AND @Fin<@Inicio) THROW 51003,N'Revisa las fechas de inicio y terminación.',1;
  IF @Periodicidad NOT IN(N'Mensual',N'Quincenal',N'Semanal') THROW 51003,N'Periodicidad inválida.',1;
 END;
 IF @Entidad IN(N'NmContrato',N'NmPeriodo')
 AND EXISTS(SELECT 1 FROM (VALUES(N'TipoContratoId',N'tipos-contrato'),(N'CargoId',N'cargos'),(N'CentroCostoId',N'centros-costo'),(N'CentroTrabajoId',N'centros-trabajo'),(N'UnidadId',N'unidades'),(N'GrupoId',N'grupos'),(N'EpsId',N'eps'),(N'PensionId',N'pensiones'),(N'CesantiasId',N'cesantias'),(N'ArlId',N'arl'),(N'CajaId',N'cajas'),(N'BancoId',N'bancos'),(N'VinculacionId',N'vinculaciones'),(N'MedioPagoId',N'medios-pago')) campos(Campo,Tipo)
 CROSS APPLY(SELECT JSON_VALUE(@Datos,N'$.'+Campo) Valor) valor
 WHERE valor.Valor IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Id=TRY_CONVERT(int,valor.Valor) AND Tipo=campos.Tipo AND Activo=1)) THROW 51003,N'Una entidad o catálogo no corresponde al tipo requerido o está inactivo.',1;
 IF @Entidad=N'NmContrato'
 BEGIN
  DECLARE @Numero nvarchar(4000)=UPPER(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Numero')))),@Salario decimal(18,4)=TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Salario')),@Horas decimal(18,4)=TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.HorasMes'));
  IF ISNULL(@Numero,N'')=N'' OR ISNULL(@Salario,0)<=0 OR ISNULL(@Horas,0)<=0 OR @Horas>744 OR JSON_VALUE(@Datos,'$.TipoSalario') NOT IN(N'Ordinario',N'Integral') THROW 51003,N'Completa número, salario, horas y tipo de salario válidos.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NmEmpleado WHERE Id=@Empleado AND Activo=1) THROW 51003,N'Selecciona un empleado activo.',1;
  SET @Datos=JSON_MODIFY(@Datos,'$.RetiroId',NULL);-- Solo la liquidación definitiva marca o libera el contrato.
  IF EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@Id AND RetiroId IS NOT NULL) THROW 51007,N'El contrato está liquidado. Para modificarlo o activarlo, revierte primero su liquidación.',1;
  IF @Id<>0 AND (EXISTS(SELECT 1 FROM dbo.NmNovedad WHERE ContratoId=@Id) OR EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado WHERE ContratoId=@Id)) THROW 51007,N'El contrato ya tiene novedades o resultados. Se conservan sus condiciones históricas.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id<>@Id AND EmpresaId=@Empresa AND Numero=@Numero) THROW 51006,N'Ya existe ese número de contrato en la empresa.',1;
  IF @Activo=1 AND EXISTS(SELECT 1 FROM dbo.NmContrato WITH(UPDLOCK,HOLDLOCK) WHERE Id<>@Id AND Activo=1 AND EmpresaId=@Empresa AND EmpleadoId=@Empleado AND (Fin IS NULL OR Fin>=@Inicio) AND (@Fin IS NULL OR Inicio<=@Fin)) THROW 51008,N'El empleado ya tiene un contrato activo con fechas cruzadas.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Id=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.TipoContratoId')) AND Tipo=N'tipos-contrato' AND Activo=1)
   OR NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Id=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CargoId')) AND Tipo=N'cargos' AND Activo=1)
   OR NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Id=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.CentroCostoId')) AND Tipo=N'centros-costo' AND Activo=1) THROW 51003,N'Tipo de contrato, cargo y centro de costo son obligatorios.',1;
  IF ISNULL(JSON_VALUE(@Datos,'$.Cuenta'),N'')<>N'' AND (JSON_VALUE(@Datos,'$.BancoId') IS NULL OR ISNULL(JSON_VALUE(@Datos,'$.TipoCuenta'),N'') NOT IN(N'Ahorros',N'Corriente')) THROW 51003,N'Completa banco y tipo de cuenta.',1;
  SET @Datos=JSON_MODIFY(@Datos,'$.Numero',@Numero);
 END;
 IF @Entidad=N'NmPeriodo'
 BEGIN
  IF @Fin IS NULL OR TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Pago'),23)<@Fin THROW 51003,N'Revisa las fechas del periodo y del pago previsto.',1;
  IF @Id<>0 AND JSON_VALUE(@Antes,'$.Estado')<>N'Borrador' THROW 51007,N'Solo pueden editarse periodos en borrador.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id<>@Id AND EmpresaId=@Empresa AND Codigo=@Codigo) THROW 51006,N'Ya existe ese código de periodo.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id<>@Id AND EmpresaId=@Empresa AND ISNULL(GrupoId,0)=ISNULL(@Grupo,0) AND Periodicidad=@Periodicidad AND Inicio<=@Fin AND Fin>=@Inicio) THROW 51008,N'El periodo se cruza con otro de la misma empresa, grupo y periodicidad.',1;
  SET @Datos=JSON_MODIFY(@Datos,'$.Estado',N'Borrador');
 END;
 IF @Entidad=N'NmConcepto'
 BEGIN
  IF JSON_VALUE(@Datos,'$.Naturaleza') NOT IN(N'Devengo',N'Deduccion',N'Aporte',N'Provision') OR JSON_VALUE(@Datos,'$.Unidad') NOT IN(N'Valor',N'Dias',N'Horas',N'Unidades') THROW 51003,N'Naturaleza o unidad inválida.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Codigo=@Codigo AND Id<>@Id) THROW 51006,N'Ya existe ese código de concepto.',1;
  IF @Id<>0 AND (EXISTS(SELECT 1 FROM dbo.NmNovedad WHERE ConceptoId=@Id) OR EXISTS(SELECT 1 FROM dbo.NmLiquidacionLinea WHERE ConceptoId=@Id)) AND EXISTS(SELECT [key],value FROM OPENJSON(@Datos) WHERE [key] IN(N'Naturaleza',N'Unidad',N'Salarial',N'BaseSeguridadSocial',N'BasePrestaciones') EXCEPT SELECT [key],value FROM OPENJSON(@Antes) WHERE [key] IN(N'Naturaleza',N'Unidad',N'Salarial',N'BaseSeguridadSocial',N'BasePrestaciones')) THROW 51007,N'El concepto ya tiene novedades o resultados. Conserva su naturaleza y sus bases.',1;
 END;
 IF @Entidad=N'NmNovedad'
 BEGIN
  IF @Id<>0 AND EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo WHERE NovedadId=@Id) THROW 51007,N'La novedad pertenece a una cuota. Cancela la cuota desde Obligaciones antes de corregirla.',1;
  DECLARE @Periodo int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.PeriodoId')),@Contrato int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ContratoId')),@Concepto int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.ConceptoId')),@Fecha date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.Fecha'),23),@Referencia nvarchar(4000)=LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Referencia')));
  IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo p WITH(UPDLOCK,HOLDLOCK) JOIN dbo.NmContrato c ON c.Id=@Contrato AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.EmpresaId=p.EmpresaId AND ISNULL(c.GrupoId,0)=ISNULL(p.GrupoId,0) AND c.Periodicidad=p.Periodicidad JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND (e.Activo=1 OR c.RetiroId IS NOT NULL) WHERE p.Id=@Periodo AND p.Estado=N'Abierto' AND @Fecha BETWEEN p.Inicio AND p.Fin AND @Fecha>=c.Inicio AND (c.Fin IS NULL OR @Fecha<=c.Fin)) THROW 51009,N'El periodo debe estar abierto y coincidir con la empresa, grupo, periodicidad y vigencia del contrato.',1;
  IF @Id<>0 AND TRY_CONVERT(int,JSON_VALUE(@Antes,'$.PeriodoId'))<>@Periodo THROW 51003,N'No puede trasladarse una novedad a otro periodo.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@Concepto AND Activo=1) OR ISNULL(TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Cantidad')),0)<=0 OR ISNULL(TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Valor')),0)<=0 OR ISNULL(@Referencia,N'')=N'' THROW 51003,N'Completa concepto activo, cantidad, valor y referencia válidos.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmNovedad WHERE Id<>@Id AND PeriodoId=@Periodo AND ContratoId=@Contrato AND ConceptoId=@Concepto AND Referencia=@Referencia) THROW 51006,N'La referencia ya fue registrada para ese contrato, concepto y periodo.',1;
  SET @Datos=JSON_MODIFY(@Datos,'$.Referencia',@Referencia);
 END;
 IF @Entidad=N'NmParametroAnual'
 BEGIN
  DECLARE @Anio int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Anio'));
  IF @Anio IS NULL OR @Anio NOT BETWEEN 2000 AND 2200 OR ISNULL(TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.SalarioMinimo')),0)<=0 OR (JSON_VALUE(@Datos,'$.Uvt') IS NOT NULL AND ISNULL(TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.Uvt')),0)<=0) OR ISNULL(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Fuente'))),N'')=N'' THROW 51003,N'Completa vigencia, valores de referencia y fuente válidos. La UVT puede quedar pendiente hasta verificar el acto oficial.',1;
  IF EXISTS(SELECT 1 FROM OPENJSON(@Datos) WHERE [key] IN(N'SaludEmpleado',N'SaludEmpleador',N'PensionEmpleado',N'PensionEmpleador') AND (TRY_CONVERT(decimal(18,4),value) IS NULL OR TRY_CONVERT(decimal(18,4),value) NOT BETWEEN 0 AND 100)) OR TRY_CONVERT(decimal(18,4),JSON_VALUE(@Datos,'$.AuxilioTransporte'))<0 THROW 51003,N'Porcentajes y auxilio inválidos.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Id<>@Id AND Anio=@Anio) THROW 51006,N'Ya existe la parametrización de ese año.',1;
 END;
 -- La estructura del INSERT/UPDATE procede exclusivamente de los metadatos de tablas permitidas.
 DECLARE @Columnas nvarchar(max),@Definicion nvarchar(max),@Asignaciones nvarchar(max);
 SELECT @Columnas=STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),N',') WITHIN GROUP(ORDER BY c.column_id),
 @Definicion=STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)+N' '+t.name+CASE WHEN t.name IN(N'nvarchar',N'nchar') THEN N'('+CASE WHEN c.max_length=-1 THEN N'max' ELSE CONVERT(nvarchar(10),c.max_length/2) END+N')' WHEN t.name IN(N'varchar',N'char',N'varbinary',N'binary') THEN N'('+CASE WHEN c.max_length=-1 THEN N'max' ELSE CONVERT(nvarchar(10),c.max_length) END+N')' WHEN t.name IN(N'decimal',N'numeric') THEN N'('+CONVERT(nvarchar(10),c.precision)+N','+CONVERT(nvarchar(10),c.scale)+N')' ELSE N'' END+N' ''$.'+c.name+N''''),N',') WITHIN GROUP(ORDER BY c.column_id),
 @Asignaciones=STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)+N'=j.'+QUOTENAME(c.name)),N',') WITHIN GROUP(ORDER BY c.column_id)
 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(@Tabla) AND c.is_identity=0 AND c.system_type_id<>189 AND EXISTS(SELECT 1 FROM OPENJSON(@Datos) j WHERE j.[key] COLLATE DATABASE_DEFAULT=c.name);
 IF @Id=0 SET @Sql=N'INSERT '+@Tabla+N'('+@Columnas+N') SELECT '+@Columnas+N' FROM OPENJSON(@J) WITH('+@Definicion+N'); SET @I=CONVERT(int,SCOPE_IDENTITY());';
 ELSE SET @Sql=N'UPDATE t SET '+@Asignaciones+N' FROM '+@Tabla+N' t CROSS APPLY OPENJSON(@J) WITH('+@Definicion+N') j WHERE t.Id=@I;';
 EXEC sys.sp_executesql @Sql,N'@J nvarchar(max),@I int OUTPUT',@Datos,@Id OUTPUT;
 SET @Sql=N'SELECT @J=(SELECT * FROM '+@Tabla+N' WHERE Id=@I FOR JSON PATH,WITHOUT_ARRAY_WRAPPER); SELECT @V=Version FROM '+@Tabla+N' WHERE Id=@I;';
 EXEC sys.sp_executesql @Sql,N'@I int,@J nvarchar(max) OUTPUT,@V binary(8) OUTPUT',@Id,@Despues OUTPUT,@Actual OUTPUT;
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion) VALUES(SYSDATETIMEOFFSET(),N'admin',@Entidad,@Id,CASE WHEN @Antes IS NULL THEN N'Crear' ELSE N'Editar' END);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,@Entidad,@Id,@Accion,@Antes,@Despues);
 COMMIT;
 IF @SinResultado=0 SELECT @Id Id,@Actual Version;
 END TRY
 BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 IF ERROR_NUMBER() IN(2601,2627) THROW 51006,N'Ya existe un registro con esa identificación o código.',1;
 THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CambiarPeriodo @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.periodos',N'Aprobar';
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Estado nvarchar(20),@Empresa int,@Inicio date,@Fin date,@Grupo int,@Periodicidad nvarchar(20),@Actual binary(8),@Antes nvarchar(max),@Despues nvarchar(max);
 SELECT @Estado=Estado,@Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Grupo=GrupoId,@Periodicidad=Periodicidad,@Actual=Version,@Antes=(SELECT p.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmPeriodo p WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id;
 IF @Actual IS NULL THROW 51004,N'Periodo no encontrado.',1;
 IF @Version IS NULL OR @Version<>@Actual THROW 51005,N'El periodo cambió. Recarga la página.',1;
 IF @Accion=N'abrir'
 BEGIN
  IF @Estado<>N'Borrador' THROW 51007,N'Solo puede abrirse un periodo en borrador.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@Empresa AND Activa=1) THROW 51003,N'La empresa debe estar activa.',1;
  IF YEAR(@Inicio)<>YEAR(@Fin) OR NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Inicio)) THROW 51003,N'Registra parámetros de la vigencia y un periodo dentro de un mismo año.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Activo=1) THROW 51003,N'Registra al menos un concepto activo.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND (e.Activo=1 OR c.RetiroId IS NOT NULL) WHERE c.EmpresaId=@Empresa AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Periodicidad=@Periodicidad AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio)) THROW 51003,N'No hay contratos vigentes de la empresa, grupo y periodicidad.',1;
  SET @Estado=N'Abierto';
 END
 ELSE IF @Accion=N'bloquear' AND @Estado=N'Abierto' SET @Estado=N'Bloqueado';
 ELSE IF @Accion=N'reabrir' AND @Estado=N'Bloqueado' SET @Estado=N'Abierto';
 ELSE THROW 51007,N'Transición de periodo inválida.',1;
 UPDATE dbo.NmPeriodo SET Estado=@Estado WHERE Id=@Id;
 SELECT @Despues=(SELECT * FROM dbo.NmPeriodo WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion) VALUES(SYSDATETIMEOFFSET(),N'admin',N'NmPeriodo',@Id,N'CambiarEstado');
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@Id,N'CambiarEstado',@Antes,@Despues,@Accion);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
