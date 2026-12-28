SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Instala la importación en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmRegistroOrigen',N'U') IS NULL
 CREATE TABLE dbo.NmRegistroOrigen(
  Id bigint IDENTITY PRIMARY KEY,Servidor nvarchar(128) NOT NULL,Base nvarchar(128) NOT NULL,Tabla nvarchar(80) NOT NULL,Clave nvarchar(100) NOT NULL,
  Datos nvarchar(max) NOT NULL CHECK(ISJSON(Datos)=1),Fecha datetimeoffset NOT NULL,UsuarioId int NOT NULL,Lote uniqueidentifier NOT NULL,
  Entidad nvarchar(80) NULL,RegistroId int NULL,Estado nvarchar(20) NOT NULL,Detalle nvarchar(500) NULL,
  CONSTRAINT UQ_NmRegistroOrigen UNIQUE(Servidor,Base,Tabla,Clave));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.NmRegistroOrigen') AND name=N'IX_NmRegistroOrigen_Tabla')
 CREATE INDEX IX_NmRegistroOrigen_Tabla ON dbo.NmRegistroOrigen(Servidor,Tabla,Clave) INCLUDE(RegistroId,Entidad,Estado);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ImportarOrigenRemoto @UsuarioId int,@Servidor nvarchar(128),@Datos nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Crear';
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.empleados',N'Crear';
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.catalogos',N'Crear';
 IF @Servidor<>N'26.1.90.101\SRVCCVC' OR ISJSON(@Datos)<>1 THROW 51003,N'Origen de importación no admitido.',1;
 SELECT Tabla,Clave,Datos INTO #Fuente FROM OPENJSON(@Datos) WITH(Tabla nvarchar(80),Clave nvarchar(100),Datos nvarchar(max) AS JSON);
 DELETE FROM #Fuente WHERE Tabla=N'contratos' AND (ISNULL(JSON_VALUE(Datos,'$.deshabilitar'),N'')<>N'0' OR JSON_VALUE(Datos,'$.fecha_liquidacion') IS NOT NULL);
 IF EXISTS(SELECT 1 FROM #Fuente WHERE Tabla IS NULL OR Clave IS NULL OR ISJSON(Datos)<>1) OR EXISTS(SELECT Tabla,Clave FROM #Fuente GROUP BY Tabla,Clave HAVING COUNT(*)>1)
 THROW 51003,N'La extracción contiene identificadores repetidos o datos inválidos.',1;
 DECLARE @Empresa int=(SELECT CASE WHEN COUNT(*)=1 THEN MIN(Id) END FROM dbo.vw_Nm_Empresa WHERE Activa=1),@Lote uniqueidentifier=NEWID(),@Ahora datetimeoffset=SYSDATETIMEOFFSET();
 IF @Empresa IS NULL THROW 51003,N'La importación requiere una única organización institucional con nombre y NIT completos.',1;
 BEGIN TRY
 BEGIN TRANSACTION;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Nuevos TABLE(Entidad nvarchar(80),Id int);
 INSERT dbo.NmRegistroOrigen(Servidor,Base,Tabla,Clave,Datos,Fecha,UsuarioId,Lote,Estado)
 SELECT @Servidor,N'nomina_externa',f.Tabla,f.Clave,f.Datos,@Ahora,@UsuarioId,@Lote,N'Referencia' FROM #Fuente f
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NmRegistroOrigen s WITH(UPDLOCK,HOLDLOCK) WHERE s.Servidor=@Servidor AND s.Base=N'nomina_externa' AND s.Tabla=f.Tabla AND s.Clave=f.Clave);
 UPDATE dbo.NmRegistroOrigen SET Estado=N'Referencia',Detalle=NULL WHERE Servidor=@Servidor AND RegistroId IS NULL AND Estado=N'Pendiente';

 -- Catálogos. Las colisiones de código con otro nombre conservan ambos registros y su correspondencia.
 DECLARE @Tabla nvarchar(80),@Clave nvarchar(100),@Tipo nvarchar(40),@Codigo nvarchar(30),@Nombre nvarchar(150),@Activo bit,@Id int,@Original nvarchar(max),@CodigoLargo nvarchar(4000),@NombreLargo nvarchar(4000);
 DECLARE catalogos CURSOR LOCAL FAST_FORWARD FOR
 SELECT s.Tabla,s.Clave,m.Tipo,s.Datos FROM dbo.NmRegistroOrigen s
 JOIN(VALUES(N'cargos',N'cargos'),(N'centros_de_costos',N'centros-costo'),(N'centros_de_trabajo',N'centros-trabajo'),(N'unidades_funcionales',N'unidades'),(N'tipo_contratos',N'tipos-contrato'),(N'tipo_de_vinculacion',N'vinculaciones'),(N'eps',N'eps'),(N'fondos_de_pension',N'pensiones'),(N'fondos_de_cesantias',N'cesantias'),(N'arl',N'arl'),(N'cajas_de_compensacion',N'cajas'),(N'entidades_financieras',N'bancos'),(N'medios_pago',N'medios-pago'),(N'profesiones',N'profesiones'),(N'tipos_de_ausencias',N'ausencias'),(N'tipo_de_incapacidades',N'incapacidades')) m(Tabla,Tipo) ON m.Tabla=s.Tabla
 WHERE s.Servidor=@Servidor AND s.RegistroId IS NULL ORDER BY s.Tabla,s.Id;
 OPEN catalogos;FETCH NEXT FROM catalogos INTO @Tabla,@Clave,@Tipo,@Original;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SET @CodigoLargo=UPPER(LTRIM(RTRIM(JSON_VALUE(@Original,'$.codigo'))));SET @NombreLargo=LTRIM(RTRIM(COALESCE(JSON_VALUE(@Original,'$.descripcion'),JSON_VALUE(@Original,'$.nombre'))));SET @Id=NULL;
  IF NULLIF(@CodigoLargo,N'') IS NOT NULL AND LEN(@CodigoLargo)<=30 AND NULLIF(@NombreLargo,N'') IS NOT NULL AND LEN(@NombreLargo)<=150
  BEGIN
   SET @Codigo=@CodigoLargo;SET @Nombre=@NombreLargo;
   SET @Activo=CASE WHEN COALESCE(JSON_VALUE(@Original,'$.deshabilitar'),JSON_VALUE(@Original,'$.deshabilitado'),N'false') IN(N'1',N'true') THEN 0 ELSE 1 END;
   SELECT @Id=Id FROM dbo.NmCatalogo WHERE Tipo=@Tipo AND Codigo=@Codigo AND Nombre=@Nombre;
   IF @Id IS NULL AND (SELECT COUNT(*) FROM dbo.NmCatalogo WHERE Tipo=@Tipo AND Nombre=@Nombre)=1 SELECT @Id=Id FROM dbo.NmCatalogo WHERE Tipo=@Tipo AND Nombre=@Nombre;
   IF @Id IS NULL
   BEGIN
    IF EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Tipo=@Tipo AND Codigo=@Codigo) SET @Codigo=N'EXT-'+@Clave;
    IF EXISTS(SELECT 1 FROM dbo.NmCatalogo WHERE Tipo=@Tipo AND Codigo=@Codigo) THROW 51003,N'Conflicto de catálogo ORIGEN. No se sobrescribieron datos.',1;
    INSERT dbo.NmCatalogo(Tipo,Codigo,Nombre,Descripcion,Activo) OUTPUT N'NmCatalogo',inserted.Id INTO @Nuevos
    VALUES(@Tipo,@Codigo,@Nombre,CONCAT(N'ORIGEN remoto / ',@Tabla,N' #',@Clave),@Activo);SET @Id=SCOPE_IDENTITY();
   END;
   UPDATE dbo.NmRegistroOrigen SET Entidad=N'NmCatalogo',RegistroId=@Id,Estado=CASE WHEN Lote=@Lote AND EXISTS(SELECT 1 FROM @Nuevos WHERE Entidad=N'NmCatalogo' AND Id=@Id) THEN N'Incorporado' ELSE N'Existente' END WHERE Servidor=@Servidor AND Tabla=@Tabla AND Clave=@Clave;
  END
  ELSE UPDATE dbo.NmRegistroOrigen SET Estado=N'Pendiente',Detalle=N'Código o nombre ausente o fuera de longitud admitida.' WHERE Servidor=@Servidor AND Tabla=@Tabla AND Clave=@Clave;
  FETCH NEXT FROM catalogos INTO @Tabla,@Clave,@Tipo,@Original;
 END;
 CLOSE catalogos;DEALLOCATE catalogos;

 -- Personas. La identificación tipada conserva los maestros que ya administra SIGAV.
 SELECT s.Id FuenteId,s.Clave,s.Datos,
  CASE UPPER(LTRIM(RTRIM(JSON_VALUE(t.Datos,'$.codigo')))) WHEN N'13' THEN N'CC' WHEN N'12' THEN N'TI' WHEN N'22' THEN N'CE' WHEN N'41' THEN N'PA' ELSE UPPER(LTRIM(RTRIM(JSON_VALUE(t.Datos,'$.codigo')))) END Tipo,
  LTRIM(RTRIM(JSON_VALUE(s.Datos,'$.identificacion'))) Documento,
  LTRIM(RTRIM(CONCAT(JSON_VALUE(s.Datos,'$.primer_nombre'),N' ',JSON_VALUE(s.Datos,'$.segundo_nombre')))) Nombres,
  LTRIM(RTRIM(CONCAT(JSON_VALUE(s.Datos,'$.primer_apellido'),N' ',JSON_VALUE(s.Datos,'$.segundo_apellido')))) Apellidos
 INTO #Personas FROM dbo.NmRegistroOrigen s LEFT JOIN dbo.NmRegistroOrigen t ON t.Servidor=@Servidor AND t.Tabla=N'tipo_identificacion' AND t.Clave=JSON_VALUE(s.Datos,'$.tipo_identificacion')
 WHERE s.Servidor=@Servidor AND s.Tabla=N'empleado' AND s.RegistroId IS NULL;
 UPDATE s SET Estado=N'Pendiente',Detalle=N'Identificación o nombres incompletos, repetidos o fuera del rango admitido.' FROM dbo.NmRegistroOrigen s JOIN #Personas p ON p.FuenteId=s.Id
 WHERE p.Tipo NOT IN(N'CC',N'CE',N'TI',N'PA',N'PEP',N'PPT',N'OTRO') OR p.Tipo IS NULL OR NULLIF(p.Documento,N'') IS NULL OR LEN(p.Documento)>30 OR NULLIF(p.Nombres,N'') IS NULL OR LEN(p.Nombres)>100 OR NULLIF(p.Apellidos,N'') IS NULL OR LEN(p.Apellidos)>100 OR EXISTS(SELECT 1 FROM #Personas p2 WHERE p2.Tipo=p.Tipo AND p2.Documento=p.Documento AND p2.FuenteId<>p.FuenteId);
 UPDATE s SET Estado=N'Pendiente',Detalle=N'Datos de contacto o nacimiento fuera del rango admitido.' FROM dbo.NmRegistroOrigen s JOIN #Personas p ON p.FuenteId=s.Id
 WHERE LEN(JSON_VALUE(p.Datos,'$.email'))>150 OR LEN(COALESCE(NULLIF(JSON_VALUE(p.Datos,'$.telefono'),N''),JSON_VALUE(p.Datos,'$.celular')))>30 OR LEN(JSON_VALUE(p.Datos,'$.direccion_de_residencia'))>200 OR TRY_CONVERT(date,JSON_VALUE(p.Datos,'$.fecha_nacimiento'))>CONVERT(date,DATEADD(hour,-5,SYSUTCDATETIME()));
 INSERT dbo.NmEmpleado(TipoIdentificacion,Identificacion,Nombres,Apellidos,Nacimiento,Correo,Telefono,Direccion,Activo)
 OUTPUT N'NmEmpleado',inserted.Id INTO @Nuevos
 SELECT p.Tipo,p.Documento,p.Nombres,p.Apellidos,TRY_CONVERT(date,JSON_VALUE(p.Datos,'$.fecha_nacimiento')),
  NULLIF(JSON_VALUE(p.Datos,'$.email'),N''),NULLIF(COALESCE(NULLIF(JSON_VALUE(p.Datos,'$.telefono'),N''),JSON_VALUE(p.Datos,'$.celular')),N''),NULLIF(JSON_VALUE(p.Datos,'$.direccion_de_residencia'),N''),
  CASE WHEN JSON_VALUE(p.Datos,'$.deshabilitar') IN(N'1',N'true') THEN 0 ELSE 1 END
 FROM #Personas p JOIN dbo.NmRegistroOrigen s ON s.Id=p.FuenteId WHERE s.Estado<>N'Pendiente'
 AND NOT EXISTS(SELECT 1 FROM dbo.NmEmpleado e WHERE e.TipoIdentificacion=p.Tipo AND e.Identificacion=p.Documento);
 UPDATE s SET Entidad=N'NmEmpleado',RegistroId=e.Id,Estado=CASE WHEN EXISTS(SELECT 1 FROM @Nuevos WHERE Entidad=N'NmEmpleado' AND Id=e.Id) THEN N'Incorporado' ELSE N'Existente' END
 FROM dbo.NmRegistroOrigen s JOIN #Personas p ON p.FuenteId=s.Id JOIN dbo.NmEmpleado e ON e.TipoIdentificacion=p.Tipo AND e.Identificacion=p.Documento WHERE s.Estado<>N'Pendiente';

 -- Contratos: únicamente activos y sin liquidación en el origen.
 DECLARE @Periodicidad nvarchar(20)=(SELECT CASE JSON_VALUE(Datos,'$.Periodicidad') WHEN N'Q' THEN N'Quincenal' WHEN N'M' THEN N'Mensual' WHEN N'S' THEN N'Semanal' END FROM #Fuente WHERE Tabla=N'configuracion_importacion');
 SELECT s.Id FuenteId,s.Clave,s.Datos,
  COALESCE(NULLIF(LTRIM(RTRIM(JSON_VALUE(s.Datos,'$.codigo'))),N''),N'EXT-'+s.Clave) Numero,
  e.RegistroId EmpleadoId,t.RegistroId TipoContratoId,c.RegistroId CargoId,cc.RegistroId CentroCostoId,
  ct.RegistroId CentroTrabajoId,u.RegistroId UnidadId,v.RegistroId VinculacionId,
  eps.RegistroId EpsId,pen.RegistroId PensionId,ces.RegistroId CesantiasId,arl.RegistroId ArlId,caja.RegistroId CajaId,banco.RegistroId BancoId,medio.RegistroId MedioPagoId,
  TRY_CONVERT(date,JSON_VALUE(s.Datos,'$.fecha_inicio_contrato')) Inicio,
  COALESCE(NULLIF(TRY_CONVERT(date,JSON_VALUE(s.Datos,'$.fecha_liquidacion')),CONVERT(date,'19000101')),NULLIF(TRY_CONVERT(date,JSON_VALUE(s.Datos,'$.fecha_vencimiento_contrato')),CONVERT(date,'19000101'))) Fin,
  TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.sueldo_basico')) Salario,TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.horas_mes')) HorasMes,
  CASE WHEN JSON_VALUE(s.Datos,'$.deshabilitar')=N'0' AND JSON_VALUE(s.Datos,'$.fecha_liquidacion') IS NULL THEN CONVERT(bit,1) ELSE CONVERT(bit,0) END Activo
 INTO #Contratos FROM dbo.NmRegistroOrigen s
 LEFT JOIN dbo.NmRegistroOrigen e ON e.Servidor=@Servidor AND e.Tabla=N'empleado' AND e.Clave=JSON_VALUE(s.Datos,'$.id_empleado')
 LEFT JOIN dbo.NmRegistroOrigen t ON t.Servidor=@Servidor AND t.Tabla=N'tipo_contratos' AND t.Clave=JSON_VALUE(s.Datos,'$.id_tipo_de_contrato')
 LEFT JOIN dbo.NmRegistroOrigen c ON c.Servidor=@Servidor AND c.Tabla=N'cargos' AND c.Clave=JSON_VALUE(s.Datos,'$.id_cargos')
 LEFT JOIN dbo.NmRegistroOrigen cc ON cc.Servidor=@Servidor AND cc.Tabla=N'centros_de_costos' AND cc.Clave=JSON_VALUE(s.Datos,'$.id_centro_de_costo')
 LEFT JOIN dbo.NmRegistroOrigen ct ON ct.Servidor=@Servidor AND ct.Tabla=N'centros_de_trabajo' AND ct.Clave=JSON_VALUE(s.Datos,'$.id_centros_de_trabajo')
 LEFT JOIN dbo.NmRegistroOrigen u ON u.Servidor=@Servidor AND u.Tabla=N'unidades_funcionales' AND u.Clave=JSON_VALUE(s.Datos,'$.id_unidades_funcionales')
 LEFT JOIN dbo.NmRegistroOrigen v ON v.Servidor=@Servidor AND v.Tabla=N'tipo_de_vinculacion' AND v.Clave=JSON_VALUE(s.Datos,'$.id_tipo_de_viculacion')
 LEFT JOIN dbo.NmRegistroOrigen eps ON eps.Servidor=@Servidor AND eps.Tabla=N'eps' AND eps.Clave=JSON_VALUE(s.Datos,'$.id_eps')
 LEFT JOIN dbo.NmRegistroOrigen pen ON pen.Servidor=@Servidor AND pen.Tabla=N'fondos_de_pension' AND pen.Clave=JSON_VALUE(s.Datos,'$.id_fondos_de_pension')
 LEFT JOIN dbo.NmRegistroOrigen ces ON ces.Servidor=@Servidor AND ces.Tabla=N'fondos_de_cesantias' AND ces.Clave=JSON_VALUE(s.Datos,'$.id_fondos_de_cesantias')
 LEFT JOIN dbo.NmRegistroOrigen arl ON arl.Servidor=@Servidor AND arl.Tabla=N'arl' AND arl.Clave=JSON_VALUE(s.Datos,'$.id_arl')
 LEFT JOIN dbo.NmRegistroOrigen caja ON caja.Servidor=@Servidor AND caja.Tabla=N'cajas_de_compensacion' AND caja.Clave=JSON_VALUE(s.Datos,'$.id_cajas_de_compensacion')
 LEFT JOIN dbo.NmRegistroOrigen banco ON banco.Servidor=@Servidor AND banco.Tabla=N'entidades_financieras' AND banco.Clave=JSON_VALUE(s.Datos,'$.id_entidad_financiera')
 LEFT JOIN dbo.NmRegistroOrigen medio ON medio.Servidor=@Servidor AND medio.Tabla=N'medios_pago' AND medio.Clave=JSON_VALUE(s.Datos,'$.id_medios_pago')
 WHERE s.Servidor=@Servidor AND s.Tabla=N'contratos' AND s.RegistroId IS NULL
 AND JSON_VALUE(s.Datos,'$.deshabilitar')=N'0' AND JSON_VALUE(s.Datos,'$.fecha_liquidacion') IS NULL;
 UPDATE s SET Estado=N'Pendiente',Detalle=CASE WHEN c.EmpleadoId IS NULL THEN N'Empleado sin correspondencia.' WHEN c.CentroCostoId IS NULL OR c.CargoId IS NULL OR c.TipoContratoId IS NULL THEN N'Cargo, centro de costo o tipo contractual sin correspondencia.' WHEN c.Inicio IS NULL OR c.Fin<c.Inicio THEN N'Fechas contractuales inconsistentes.' WHEN ISNULL(c.Salario,0)<=0 OR ISNULL(c.HorasMes,0)<=0 OR c.HorasMes>744 THEN N'Salario o jornada fuera del rango admitido.' WHEN @Periodicidad IS NULL THEN N'Periodicidad sin equivalencia.' ELSE N'Número, tipo de salario o cuenta sin equivalencia.' END
 FROM dbo.NmRegistroOrigen s JOIN #Contratos c ON c.FuenteId=s.Id
 WHERE c.EmpleadoId IS NULL OR c.TipoContratoId IS NULL OR c.CargoId IS NULL OR c.CentroCostoId IS NULL OR c.Inicio IS NULL OR c.Fin<c.Inicio OR ISNULL(c.Salario,0)<=0 OR c.Salario>999999999999 OR ISNULL(c.HorasMes,0)<=0 OR c.HorasMes>744 OR LEN(c.Numero)>40 OR @Periodicidad IS NULL OR ISNULL(JSON_VALUE(c.Datos,'$.modalidad_de_remuneracion'),N'') NOT IN(N'0',N'1') OR (NULLIF(JSON_VALUE(c.Datos,'$.cuenta_bancaria'),N'') IS NOT NULL AND (c.BancoId IS NULL OR JSON_VALUE(c.Datos,'$.tipo_de_cuenta') NOT IN(N'1',N'2')));
 UPDATE s SET Estado=N'Pendiente',Detalle=N'Hay contratos activos con fechas superpuestas para este empleado. Se conserva el origen para conciliación.' FROM dbo.NmRegistroOrigen s JOIN #Contratos c ON c.FuenteId=s.Id
 WHERE c.Activo=1 AND (EXISTS(SELECT 1 FROM #Contratos o WHERE o.FuenteId<>c.FuenteId AND o.EmpleadoId=c.EmpleadoId AND o.Activo=1 AND (o.Fin IS NULL OR o.Fin>=c.Inicio) AND (c.Fin IS NULL OR c.Fin>=o.Inicio)) OR EXISTS(SELECT 1 FROM dbo.NmContrato n WHERE n.EmpresaId=@Empresa AND n.EmpleadoId=c.EmpleadoId AND n.Activo=1 AND n.Numero<>c.Numero AND (n.Fin IS NULL OR n.Fin>=c.Inicio) AND (c.Fin IS NULL OR c.Fin>=n.Inicio)));
 UPDATE s SET Estado=N'Pendiente',Detalle=N'El número contractual ya pertenece a otra persona.' FROM dbo.NmRegistroOrigen s JOIN #Contratos c ON c.FuenteId=s.Id JOIN dbo.NmContrato n ON n.EmpresaId=@Empresa AND n.Numero=c.Numero WHERE n.EmpleadoId<>c.EmpleadoId;
 UPDATE s SET Estado=N'Pendiente',Detalle=N'Número contractual repetido en el origen; requiere conciliación.' FROM dbo.NmRegistroOrigen s JOIN #Contratos c ON c.FuenteId=s.Id WHERE EXISTS(SELECT 1 FROM #Contratos o WHERE o.FuenteId<>c.FuenteId AND o.Numero=c.Numero);
 UPDATE s SET Estado=N'Pendiente',Detalle=N'Cuenta bancaria fuera de la longitud admitida.' FROM dbo.NmRegistroOrigen s JOIN #Contratos c ON c.FuenteId=s.Id WHERE LEN(JSON_VALUE(c.Datos,'$.cuenta_bancaria'))>40;
 INSERT dbo.NmContrato(Numero,EmpresaId,EmpleadoId,TipoContratoId,VinculacionId,CargoId,CentroCostoId,CentroTrabajoId,UnidadId,Inicio,Fin,Salario,TipoSalario,Periodicidad,HorasMes,EpsId,PensionId,CesantiasId,ArlId,CajaId,BancoId,MedioPagoId,TipoCuenta,Cuenta,Observaciones,Activo)
 OUTPUT N'NmContrato',inserted.Id INTO @Nuevos
 SELECT UPPER(c.Numero),@Empresa,c.EmpleadoId,c.TipoContratoId,c.VinculacionId,c.CargoId,c.CentroCostoId,c.CentroTrabajoId,c.UnidadId,c.Inicio,c.Fin,c.Salario,
 CASE JSON_VALUE(c.Datos,'$.modalidad_de_remuneracion') WHEN N'0' THEN N'Ordinario' WHEN N'1' THEN N'Integral' END,@Periodicidad,c.HorasMes,
 c.EpsId,c.PensionId,c.CesantiasId,c.ArlId,c.CajaId,c.BancoId,c.MedioPagoId,
 CASE JSON_VALUE(c.Datos,'$.tipo_de_cuenta') WHEN N'1' THEN N'Ahorros' WHEN N'2' THEN N'Corriente' END,NULLIF(JSON_VALUE(c.Datos,'$.cuenta_bancaria'),N''),
 CONCAT(N'ORIGEN remoto / contrato #',c.Clave,N'. Se conserva configuración e histórico de origen para consulta.'),c.Activo
 FROM #Contratos c JOIN dbo.NmRegistroOrigen s ON s.Id=c.FuenteId WHERE s.Estado<>N'Pendiente' AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato n WHERE n.EmpresaId=@Empresa AND n.Numero=c.Numero);
 UPDATE s SET Entidad=N'NmContrato',RegistroId=n.Id,Estado=CASE WHEN EXISTS(SELECT 1 FROM @Nuevos WHERE Entidad=N'NmContrato' AND Id=n.Id) THEN N'Incorporado' ELSE N'Existente' END,Detalle=NULL
 FROM dbo.NmRegistroOrigen s JOIN #Contratos c ON c.FuenteId=s.Id JOIN dbo.NmContrato n ON n.EmpresaId=@Empresa AND n.Numero=c.Numero AND n.EmpleadoId=c.EmpleadoId WHERE s.Estado<>N'Pendiente';

 -- Los conceptos y parámetros conservan sus valores de origen y las coincidencias existentes.
 INSERT dbo.NmConcepto(Codigo,Nombre,Naturaleza,Unidad,Salarial,BaseSeguridadSocial,BasePrestaciones,Descripcion,Activo)
 OUTPUT N'NmConcepto',inserted.Id INTO @Nuevos
 SELECT UPPER(LTRIM(RTRIM(JSON_VALUE(s.Datos,'$.codigo')))),LTRIM(RTRIM(JSON_VALUE(s.Datos,'$.nombre'))),CASE JSON_VALUE(s.Datos,'$.tipo') WHEN N'1' THEN N'Deduccion' WHEN N'2' THEN N'Devengo' END,N'Valor',CASE JSON_VALUE(s.Datos,'$.es_salarial') WHEN N'true' THEN 1 WHEN N'1' THEN 1 ELSE 0 END,0,0,CONCAT(N'ORIGEN remoto / concepto #',s.Clave,N'. Configuración original disponible para revisión.'),1
 FROM dbo.NmRegistroOrigen s WHERE s.Servidor=@Servidor AND s.Tabla=N'concepto' AND s.RegistroId IS NULL AND JSON_VALUE(s.Datos,'$.tipo') IN(N'1',N'2') AND LEN(JSON_VALUE(s.Datos,'$.codigo')) BETWEEN 1 AND 30 AND LEN(JSON_VALUE(s.Datos,'$.nombre')) BETWEEN 1 AND 150
 AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto c WHERE c.Codigo=UPPER(LTRIM(RTRIM(JSON_VALUE(s.Datos,'$.codigo')))));
 UPDATE s SET Entidad=N'NmConcepto',RegistroId=c.Id,Estado=CASE WHEN EXISTS(SELECT 1 FROM @Nuevos WHERE Entidad=N'NmConcepto' AND Id=c.Id) THEN N'Incorporado' ELSE N'Existente' END FROM dbo.NmRegistroOrigen s JOIN dbo.NmConcepto c ON c.Codigo=UPPER(LTRIM(RTRIM(JSON_VALUE(s.Datos,'$.codigo')))) WHERE s.Servidor=@Servidor AND s.Tabla=N'concepto' AND s.RegistroId IS NULL;
 SELECT s.Id FuenteId,TRY_CONVERT(int,JSON_VALUE(s.Datos,'$.periodo')) Anio,
 TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.salario_minimo')) SalarioMinimo,TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.subsidio_de_transporte')) Auxilio,
 TRY_CONVERT(decimal(18,4),JSON_VALUE(r.Datos,'$.valor_uvt')) Uvt,
 TRY_CONVERT(decimal(18,4),JSON_VALUE(ss.Datos,'$.salud_empleado')) SaludEmpleado,TRY_CONVERT(decimal(18,4),JSON_VALUE(ss.Datos,'$.salud_empleador')) SaludEmpleador,
 TRY_CONVERT(decimal(18,4),JSON_VALUE(ss.Datos,'$.pension_empleado')) PensionEmpleado,TRY_CONVERT(decimal(18,4),JSON_VALUE(ss.Datos,'$.pension_empleador')) PensionEmpleador
 INTO #Parametros FROM dbo.NmRegistroOrigen s
 LEFT JOIN dbo.NmRegistroOrigen r ON r.Servidor=@Servidor AND r.Tabla=N'retencion_en_la_fuente' AND r.Clave=JSON_VALUE(s.Datos,'$.id_retencion_en_la_fuente')
 LEFT JOIN dbo.NmRegistroOrigen ss ON ss.Servidor=@Servidor AND ss.Tabla=N'seguridad_social' AND ss.Clave=JSON_VALUE(s.Datos,'$.id_seguridad_social')
 WHERE s.Servidor=@Servidor AND s.Tabla=N'parametros_anuales' AND s.RegistroId IS NULL;
 INSERT dbo.NmParametroAnual(Anio,SalarioMinimo,AuxilioTransporte,Uvt,SaludEmpleado,SaludEmpleador,PensionEmpleado,PensionEmpleador,Fuente)
 OUTPUT N'NmParametroAnual',inserted.Id INTO @Nuevos
 SELECT p.Anio,p.SalarioMinimo,p.Auxilio,p.Uvt,p.SaludEmpleado,p.SaludEmpleador,p.PensionEmpleado,p.PensionEmpleador,CONCAT(N'ORIGEN / ',@Servidor,N' / parámetros anuales. Valores copiados de origen; revisión de vigencia por el responsable.')
 FROM #Parametros p WHERE p.Anio BETWEEN 2000 AND 2200 AND p.SalarioMinimo>0 AND p.SalarioMinimo<=999999999 AND p.Auxilio BETWEEN 0 AND 999999999 AND p.Uvt>0 AND p.Uvt<=999999999 AND p.SaludEmpleado BETWEEN 0 AND 100 AND p.SaludEmpleador BETWEEN 0 AND 100 AND p.PensionEmpleado BETWEEN 0 AND 100 AND p.PensionEmpleador BETWEEN 0 AND 100
 AND NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual n WHERE n.Anio=p.Anio);
 UPDATE s SET Entidad=N'NmParametroAnual',RegistroId=n.Id,Estado=CASE WHEN EXISTS(SELECT 1 FROM @Nuevos WHERE Entidad=N'NmParametroAnual' AND Id=n.Id) THEN N'Incorporado' ELSE N'Existente' END FROM dbo.NmRegistroOrigen s JOIN #Parametros p ON p.FuenteId=s.Id JOIN dbo.NmParametroAnual n ON n.Anio=p.Anio;
 UPDATE s SET Estado=N'Pendiente',Detalle=N'Parámetros sin valores completos o fuera del rango admitido.' FROM dbo.NmRegistroOrigen s JOIN #Parametros p ON p.FuenteId=s.Id WHERE s.RegistroId IS NULL;

 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion) SELECT @Ahora,N'admin',Entidad,Id,N'ImportarOrigenRemoto' FROM @Nuevos;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo)
 SELECT @Ahora,@UsuarioId,n.Entidad,n.Id,N'ImportarOrigenRemoto',
  CASE n.Entidad WHEN N'NmCatalogo' THEN (SELECT c.* FROM dbo.NmCatalogo c WHERE c.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) WHEN N'NmEmpleado' THEN (SELECT e.* FROM dbo.NmEmpleado e WHERE e.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) WHEN N'NmConcepto' THEN (SELECT c.* FROM dbo.NmConcepto c WHERE c.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) WHEN N'NmParametroAnual' THEN (SELECT p.* FROM dbo.NmParametroAnual p WHERE p.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) ELSE (SELECT c.* FROM dbo.NmContrato c WHERE c.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) END,
  CONCAT(N'Lectura desde ',@Servidor,N' / nomina_externa. Lote ',CONVERT(nvarchar(36),@Lote),N'. Sin escrituras en origen.') FROM @Nuevos n;
 SELECT Entidad,COUNT(*) Incorporados FROM @Nuevos GROUP BY Entidad;
 SELECT Tabla,COUNT(*) Registros,SUM(CASE WHEN Estado=N'Pendiente' THEN 1 ELSE 0 END) Pendientes FROM dbo.NmRegistroOrigen WHERE Servidor=@Servidor GROUP BY Tabla ORDER BY Tabla;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF CURSOR_STATUS('local','catalogos')>=0 CLOSE catalogos;
 IF CURSOR_STATUS('local','catalogos')>-3 DEALLOCATE catalogos;
 IF @@TRANCOUNT>0 ROLLBACK;THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarOrigenImportado @UsuarioId int,@Tabla nvarchar(80)=NULL,@Pagina int=1,@Id bigint=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.origen-importado';
 IF @Pagina<1 OR @Pagina>100000 THROW 51003,N'Pagina fuera de rango.',1;
 SELECT Tabla,COUNT(*) Registros,SUM(CASE WHEN Estado=N'Pendiente' THEN 1 ELSE 0 END) Pendientes FROM dbo.NmRegistroOrigen GROUP BY Tabla ORDER BY Tabla;
 SELECT Id,Tabla,Clave,Estado,Detalle,Entidad,RegistroId,CASE WHEN @Id IS NOT NULL THEN Datos END Datos,
 COALESCE(JSON_VALUE(Datos,'$.nombre_completo'),JSON_VALUE(Datos,'$.nombre'),JSON_VALUE(Datos,'$.descripcion'),JSON_VALUE(Datos,'$.codigo'),JSON_VALUE(Datos,'$.periodo'),N'') Nombre
 FROM dbo.NmRegistroOrigen WHERE (@Tabla IS NULL OR Tabla=@Tabla) AND (@Id IS NULL OR Id=@Id)
 ORDER BY Id OFFSET (@Pagina-1)*20 ROWS FETCH NEXT 21 ROWS ONLY;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ReprocesarOrigenLocal @UsuarioId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Crear';
 DECLARE @Datos nvarchar(max)=(SELECT Tabla,Clave,JSON_QUERY(Datos) Datos FROM dbo.NmRegistroOrigen WHERE Servidor=N'26.1.90.101\SRVCCVC' AND Base=N'nomina_externa' FOR JSON PATH);
 IF @Datos IS NULL OR @Datos=N'[]' THROW 51003,N'No hay una extracción de ORIGEN para reprocesar.',1;
 EXEC dbo.usp_Nm_ImportarOrigenRemoto @UsuarioId=@UsuarioId,@Servidor=N'26.1.90.101\SRVCCVC',@Datos=@Datos;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ExcluirContratosInactivosOrigen @UsuarioId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 BEGIN TRY
 BEGIN TRANSACTION;EXEC dbo.usp_Nm_Bloqueo;
 SELECT DISTINCT c.Id INTO #Retirar FROM dbo.NmContrato c JOIN dbo.NmRegistroOrigen s ON s.Entidad=N'NmContrato' AND s.RegistroId=c.Id
 WHERE s.Servidor=N'26.1.90.101\SRVCCVC' AND s.Base=N'nomina_externa' AND s.Tabla=N'contratos' AND c.Activo=0
 AND (ISNULL(JSON_VALUE(s.Datos,'$.deshabilitar'),N'')<>N'0' OR JSON_VALUE(s.Datos,'$.fecha_liquidacion') IS NOT NULL)
 AND EXISTS(SELECT 1 FROM dbo.NmAuditoria a WHERE a.Entidad=N'NmContrato' AND a.RegistroId=c.Id AND a.Operacion=N'ImportarOrigenRemoto');
 IF EXISTS(SELECT 1 FROM dbo.NmNovedad n JOIN #Retirar r ON r.Id=n.ContratoId)
 OR EXISTS(SELECT 1 FROM dbo.NmBasePeriodo n JOIN #Retirar r ON r.Id=n.ContratoId)
 OR EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado n JOIN #Retirar r ON r.Id=n.ContratoId)
 OR EXISTS(SELECT 1 FROM dbo.NmObligacion n JOIN #Retirar r ON r.Id=n.ContratoId)
 OR EXISTS(SELECT 1 FROM dbo.NmMovimientoSaldo n JOIN #Retirar r ON r.Id=n.ContratoId)
 OR EXISTS(SELECT 1 FROM dbo.NmSolicitudVacacion n JOIN #Retirar r ON r.Id=n.ContratoId)
 THROW 51003,N'Un contrato inactivo importado ya tiene movimientos. Se conserva para revisar sus referencias.',1;
 DECLARE @Fecha datetimeoffset=SYSDATETIMEOFFSET(),@Retirados int=(SELECT COUNT(*) FROM #Retirar);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo)
 SELECT @Fecha,@UsuarioId,N'NmContrato',c.Id,N'ExcluirInactivos',
 (SELECT c.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),N'Ajuste solicitado: importar solo contratos activos de ORIGEN. Registro anterior conservado en auditoría.'
 FROM dbo.NmContrato c JOIN #Retirar r ON r.Id=c.Id;
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion)
 SELECT @Fecha,N'admin',N'NmContrato',Id,N'ExcluirInactivos' FROM #Retirar;
 DELETE c FROM dbo.NmContrato c JOIN #Retirar r ON r.Id=c.Id;
 SELECT s.Id INTO #Referencias FROM dbo.NmRegistroOrigen s
 WHERE s.Servidor=N'26.1.90.101\SRVCCVC' AND s.Base=N'nomina_externa' AND s.Tabla=N'contratos'
 AND (ISNULL(JSON_VALUE(s.Datos,'$.deshabilitar'),N'')<>N'0' OR JSON_VALUE(s.Datos,'$.fecha_liquidacion') IS NOT NULL)
 AND (s.RegistroId IS NULL OR EXISTS(SELECT 1 FROM #Retirar r WHERE r.Id=s.RegistroId));
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo)
 SELECT @Fecha,@UsuarioId,N'NmRegistroOrigen',CONVERT(int,s.Id),N'ExcluirInactivos',s.Datos,N'Contrato inactivo excluido de la carga y consulta de contratos por solicitud del usuario.' FROM dbo.NmRegistroOrigen s JOIN #Referencias r ON r.Id=s.Id;
 DELETE s FROM dbo.NmRegistroOrigen s JOIN #Referencias r ON r.Id=s.Id;
 SELECT @Retirados Retirados,(SELECT COUNT(*) FROM #Referencias) ReferenciasRetiradas,(SELECT COUNT(*) FROM dbo.NmContrato WHERE Activo=1) Activos;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;THROW;
 END CATCH;
END;
