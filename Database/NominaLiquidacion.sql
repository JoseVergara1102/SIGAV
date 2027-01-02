-- Motor de liquidación por reglas configuradas. No transmite pagos, PILA ni documentos DIAN.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Los procesos de Nómina pertenecen a SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmReglaCalculo',N'U') IS NULL
CREATE TABLE dbo.NmReglaCalculo(Id int IDENTITY PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Desde date NOT NULL,Hasta date NULL,Metodo nvarchar(40) NOT NULL,Factor decimal(18,6) NOT NULL,Divisor decimal(18,6) NOT NULL,Fuente nvarchar(1000) NOT NULL,Activa bit NOT NULL,Version rowversion NOT NULL,
CONSTRAINT CK_NmRegla_Fechas CHECK(Hasta IS NULL OR Hasta>=Desde),CONSTRAINT CK_NmRegla_Metodo CHECK(Metodo IN(N'Salario',N'Horas',N'Fijo',N'Novedad',N'PorcentajeSalario',N'PorcentajeDevengado',N'PorcentajeIBC',N'PorcentajePrestaciones',N'SaludEmpleado2027',N'AuxilioTransporte2027',N'SaludPatronal2027',N'Icbf2027',N'Sena2027',N'Pension2027',N'Arl2027',N'Caja2027',N'Vacaciones2027',N'SaludEmpleado2026',N'AuxilioTransporte2026',N'SaludPatronal2026',N'Icbf2026',N'Sena2026',N'Pension2026',N'Arl2026',N'Caja2026',N'Vacaciones2026')),CONSTRAINT CK_NmRegla_Factor CHECK(Factor>=0 AND Divisor>0));
IF OBJECT_ID(N'dbo.NmBasePeriodo',N'U') IS NULL
CREATE TABLE dbo.NmBasePeriodo(Id int IDENTITY PRIMARY KEY,PeriodoId int NOT NULL REFERENCES dbo.NmPeriodo(Id),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),DiasSalario decimal(8,4) NOT NULL,IBC decimal(18,4) NOT NULL,BasePrestaciones decimal(18,4) NOT NULL,Fuente nvarchar(1000) NOT NULL,Version rowversion NOT NULL,
CONSTRAINT UQ_NmBase_Periodo UNIQUE(PeriodoId,ContratoId),CONSTRAINT CK_NmBase_Valores CHECK(DiasSalario BETWEEN 0 AND 31 AND IBC>=0 AND BasePrestaciones>=0));
IF OBJECT_ID(N'dbo.NmLiquidacion',N'U') IS NULL
CREATE TABLE dbo.NmLiquidacion(Id int IDENTITY PRIMARY KEY,PeriodoId int NOT NULL REFERENCES dbo.NmPeriodo(Id),Secuencia int NOT NULL,Estado nvarchar(20) NOT NULL,EsPrueba bit NOT NULL,Creada datetimeoffset NOT NULL,UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,PeriodoVersion binary(8) NOT NULL,Entrada nvarchar(max) NOT NULL,
Devengos decimal(18,2) NOT NULL,Deducciones decimal(18,2) NOT NULL,Aportes decimal(18,2) NOT NULL,Provisiones decimal(18,2) NOT NULL,Neto decimal(18,2) NOT NULL,Version rowversion NOT NULL,
CONSTRAINT UQ_NmLq_Version UNIQUE(PeriodoId,Secuencia),CONSTRAINT CK_NmLq_Estado CHECK(Estado IN(N'Calculada',N'Revisada',N'Aprobada',N'Cerrada',N'Reversada',N'Sustituida')));
IF OBJECT_ID(N'dbo.NmLiquidacionEmpleado',N'U') IS NULL
CREATE TABLE dbo.NmLiquidacionEmpleado(Id int IDENTITY PRIMARY KEY,LiquidacionId int NOT NULL REFERENCES dbo.NmLiquidacion(Id),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),EmpleadoId int NOT NULL REFERENCES dbo.NmEmpleado(Id),Identificacion nvarchar(30) NOT NULL,Nombre nvarchar(201) NOT NULL,Contrato nvarchar(40) NOT NULL,Salario decimal(18,4) NOT NULL,HorasMes decimal(18,4) NOT NULL,DiasSalario decimal(8,4) NOT NULL,IBC decimal(18,4) NOT NULL,BasePrestaciones decimal(18,4) NOT NULL,DatosContrato nvarchar(max) NOT NULL,Devengos decimal(18,2) NOT NULL,Deducciones decimal(18,2) NOT NULL,Aportes decimal(18,2) NOT NULL,Provisiones decimal(18,2) NOT NULL,Neto decimal(18,2) NOT NULL,
CONSTRAINT UQ_NmLqEmpleado UNIQUE(LiquidacionId,ContratoId));
IF OBJECT_ID(N'dbo.NmLiquidacionLinea',N'U') IS NULL
CREATE TABLE dbo.NmLiquidacionLinea(Id int IDENTITY PRIMARY KEY,LiquidacionEmpleadoId int NOT NULL REFERENCES dbo.NmLiquidacionEmpleado(Id),ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),ReglaId int NOT NULL REFERENCES dbo.NmReglaCalculo(Id),Codigo nvarchar(30) NOT NULL,Nombre nvarchar(150) NOT NULL,Naturaleza nvarchar(20) NOT NULL,Metodo nvarchar(40) NOT NULL,Base decimal(18,4) NOT NULL,Cantidad decimal(18,4) NOT NULL,Factor decimal(18,6) NOT NULL,Divisor decimal(18,6) NOT NULL,Valor decimal(18,2) NOT NULL,DetalleRegla nvarchar(max) NOT NULL,
CONSTRAINT UQ_NmLqLinea UNIQUE(LiquidacionEmpleadoId,ConceptoId));
-- Descuentos aplazados a la última quincena: en la que se aplazan queda el valor en Diferido; al cobrarlos queda en negativo.
IF COL_LENGTH(N'dbo.NmLiquidacionEmpleado',N'Diferida') IS NULL ALTER TABLE dbo.NmLiquidacionEmpleado ADD Diferida bit NOT NULL CONSTRAINT DF_NmLqEmpleado_Diferida DEFAULT 0;
IF COL_LENGTH(N'dbo.NmLiquidacionLinea',N'Diferido') IS NULL ALTER TABLE dbo.NmLiquidacionLinea ADD Diferido decimal(18,2) NOT NULL CONSTRAINT DF_NmLqLinea_Diferido DEFAULT 0;
-- Pagado: lo que ya reconoció la liquidación del contrato por esos mismos días. ValorCalculado: lo que dio la fórmula cuando alguien cambió el valor a mano.
IF COL_LENGTH(N'dbo.NmLiquidacionLinea',N'Pagado') IS NULL ALTER TABLE dbo.NmLiquidacionLinea ADD Pagado decimal(18,2) NOT NULL CONSTRAINT DF_NmLqLinea_Pagado DEFAULT 0;
IF COL_LENGTH(N'dbo.NmLiquidacionLinea',N'ValorCalculado') IS NULL ALTER TABLE dbo.NmLiquidacionLinea ADD ValorCalculado decimal(18,2) NULL;
IF OBJECT_ID(N'dbo.NmValorManual',N'U') IS NULL
CREATE TABLE dbo.NmValorManual(Id int IDENTITY PRIMARY KEY,PeriodoId int NOT NULL REFERENCES dbo.NmPeriodo(Id),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Valor decimal(18,2) NOT NULL,Motivo nvarchar(500) NOT NULL,UsuarioId int NOT NULL,Fecha datetimeoffset NOT NULL,
CONSTRAINT UQ_NmValorManual UNIQUE(PeriodoId,ContratoId,ConceptoId),CONSTRAINT CK_NmValorManual CHECK(Valor>=0 AND Valor=ROUND(Valor,0)));
IF OBJECT_ID(N'dbo.NmPrestacionDias',N'U') IS NULL AND OBJECT_ID(N'dbo.NmPrestacion',N'U') IS NOT NULL
CREATE TABLE dbo.NmPrestacionDias(Id int IDENTITY PRIMARY KEY,PrestacionId int NOT NULL REFERENCES dbo.NmPrestacion(Id),Inicio date NOT NULL,Fin date NOT NULL,ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Naturaleza nvarchar(20) NOT NULL,Metodo nvarchar(40) NOT NULL,Base decimal(18,4) NOT NULL,Cantidad decimal(18,4) NOT NULL,Factor decimal(18,6) NOT NULL,Valor decimal(18,2) NOT NULL,CONSTRAINT UQ_NmPrestacionDias UNIQUE(PrestacionId,Inicio,ConceptoId));
IF OBJECT_ID(N'dbo.NmAccionLiquidacion',N'U') IS NULL
CREATE TABLE dbo.NmAccionLiquidacion(Id bigint IDENTITY PRIMARY KEY,LiquidacionId int NOT NULL REFERENCES dbo.NmLiquidacion(Id),Fecha datetimeoffset NOT NULL,UsuarioId int NOT NULL,Accion nvarchar(20) NOT NULL,Motivo nvarchar(1000) NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarRegla @UsuarioId int,@EmpresaId int,@ConceptoId int,@Desde date,@Hasta date=NULL,@Metodo nvarchar(40),@Factor decimal(18,6),@Divisor decimal(18,6),@Fuente nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.reglas',N'Crear';
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) OR NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Activo=1) THROW 51003,N'Empresa y concepto deben estar activos.',1;
 IF @Desde IS NULL OR (@Hasta IS NOT NULL AND @Hasta<@Desde) OR @Metodo NOT IN(N'Salario',N'Horas',N'Fijo',N'Novedad',N'PorcentajeSalario',N'PorcentajeDevengado',N'PorcentajeIBC',N'PorcentajePrestaciones',N'SaludEmpleado2027',N'AuxilioTransporte2027',N'SaludPatronal2027',N'Icbf2027',N'Sena2027',N'Pension2027',N'Arl2027',N'Caja2027',N'Vacaciones2027') OR @Factor IS NULL OR @Factor<0 OR @Divisor IS NULL OR @Divisor<=0 OR ISNULL(LTRIM(RTRIM(@Fuente)),N'')=N'' THROW 51003,N'Completa método, vigencia, factor, divisor y fuente válidos.',1;
 IF @Metodo LIKE N'%2027' AND (@Desde<'20270101' OR @Hasta IS NULL OR @Hasta>'20271231') THROW 51003,N'Estos métodos requieren una vigencia explícita dentro de 2027.',1;
 IF (@Metodo=N'AuxilioTransporte2027' AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Devengo')) OR (@Metodo=N'SaludEmpleado2027' AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Deduccion')) OR (@Metodo IN(N'SaludPatronal2027',N'Icbf2027',N'Sena2027',N'Arl2027',N'Caja2027') AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Aporte')) OR (@Metodo=N'Pension2027' AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza IN(N'Deduccion',N'Aporte'))) OR (@Metodo=N'Vacaciones2027' AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Provision')) THROW 51003,N'La naturaleza del concepto no corresponde al método legal seleccionado.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmReglaCalculo WHERE EmpresaId=@EmpresaId AND ConceptoId=@ConceptoId AND Activa=1 AND (Hasta IS NULL OR Hasta>=@Desde) AND (@Hasta IS NULL OR Desde<=@Hasta)) THROW 51008,N'La regla se cruza con otra vigencia del mismo concepto y empresa.',1;
 IF @Metodo IN(N'Salario',N'Horas',N'Fijo',N'Novedad',N'PorcentajeSalario') AND @Metodo=N'Salario' AND NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Devengo') THROW 51003,N'El salario debe ser un devengo.',1;
 IF @Metodo IN(N'PorcentajeDevengado',N'PorcentajeIBC',N'PorcentajePrestaciones') AND EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Devengo') THROW 51003,N'Estos porcentajes se aplican después de los devengos; no pueden crear ciclos de cálculo.',1;
 IF (@Metodo LIKE N'Porcentaje%' OR @Metodo IN(N'Pension2027',N'Caja2027',N'Vacaciones2027')) AND @Factor>100 THROW 51003,N'El porcentaje debe estar entre cero y cien.',1;
 INSERT dbo.NmReglaCalculo(EmpresaId,ConceptoId,Desde,Hasta,Metodo,Factor,Divisor,Fuente,Activa) VALUES(@EmpresaId,@ConceptoId,@Desde,@Hasta,@Metodo,@Factor,@Divisor,LTRIM(RTRIM(@Fuente)),1);
 DECLARE @Id int=CONVERT(int,SCOPE_IDENTITY()),@Json nvarchar(max);SELECT @Json=(SELECT * FROM dbo.NmReglaCalculo WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmReglaCalculo',@Id,N'Crear',@Json);
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarBase @UsuarioId int,@PeriodoId int,@ContratoId int,@DiasSalario decimal(8,4),@IBC decimal(18,4),@BasePrestaciones decimal(18,4),@Fuente nvarchar(1000),@Id int=0,@Version binary(8)=NULL,@SinResultado bit=0
AS
BEGIN
 SET NOCOUNT ON;SET @IBC=ROUND(@IBC,0);SET @BasePrestaciones=ROUND(@BasePrestaciones,0);SET XACT_ABORT ON;DECLARE @Accion nvarchar(20)=CASE WHEN @Id=0 THEN N'Crear' ELSE N'Editar' END;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases',@Accion;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF @DiasSalario IS NULL OR @DiasSalario NOT BETWEEN 0 AND 31 OR @IBC IS NULL OR @IBC<0 OR @BasePrestaciones IS NULL OR @BasePrestaciones<0 OR ISNULL(LTRIM(RTRIM(@Fuente)),N'')=N'' THROW 51003,N'Completa días, bases y fuente de revisión válidos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo p JOIN dbo.NmContrato c ON c.Id=@ContratoId AND c.EmpresaId=p.EmpresaId AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.Periodicidad=p.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(p.GrupoId,0) JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND (e.Activo=1 OR c.RetiroId IS NOT NULL) WHERE p.Id=@PeriodoId AND p.Estado=N'Abierto' AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio)) THROW 51009,N'La base requiere un periodo abierto y un contrato vigente del mismo grupo, empresa y periodicidad.',1;
 DECLARE @Antes nvarchar(max),@Despues nvarchar(max);
 IF @Id<>0
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmBasePeriodo WHERE Id=@Id AND PeriodoId=@PeriodoId AND ContratoId=@ContratoId AND Version=@Version) THROW 51005,N'La base cambió o no corresponde al contrato y periodo.',1;
  SELECT @Antes=(SELECT * FROM dbo.NmBasePeriodo WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.NmBasePeriodo SET DiasSalario=@DiasSalario,IBC=@IBC,BasePrestaciones=@BasePrestaciones,Fuente=@Fuente WHERE Id=@Id;
 END
 ELSE
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.NmBasePeriodo WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId) THROW 51006,N'Ya existe la base del contrato para este periodo.',1;
  INSERT dbo.NmBasePeriodo(PeriodoId,ContratoId,DiasSalario,IBC,BasePrestaciones,Fuente) VALUES(@PeriodoId,@ContratoId,@DiasSalario,@IBC,@BasePrestaciones,LTRIM(RTRIM(@Fuente)));SET @Id=CONVERT(int,SCOPE_IDENTITY());
 END;
 SELECT @Despues=(SELECT * FROM dbo.NmBasePeriodo WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmBasePeriodo',@Id,@Accion,@Antes,@Despues);
 COMMIT;IF @SinResultado=0 SELECT Id,Version FROM dbo.NmBasePeriodo WHERE Id=@Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_FinalizarRegla @UsuarioId int,@Id int,@Version binary(8),@Hasta date,@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.reglas',N'Editar';
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Concepto int,@Desde date,@Actual binary(8),@Antes nvarchar(max),@Despues nvarchar(max);
 SELECT @Empresa=EmpresaId,@Concepto=ConceptoId,@Desde=Desde,@Actual=Version,@Antes=(SELECT r.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmReglaCalculo r WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id;
 IF @Actual IS NULL OR @Version IS NULL OR @Version<>@Actual THROW 51005,N'La regla cambió o no existe. Recarga la página.',1;
 IF @Hasta IS NULL OR @Hasta<@Desde OR ISNULL(LTRIM(RTRIM(@Motivo)),N'')=N'' THROW 51003,N'Registra una terminación y un motivo válidos.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE d.ReglaId=@Id AND p.Fin>@Hasta) THROW 51007,N'La terminación no puede excluir periodos que ya usaron esta regla.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmReglaCalculo WHERE Id<>@Id AND EmpresaId=@Empresa AND ConceptoId=@Concepto AND Activa=1 AND Desde<=@Hasta AND (Hasta IS NULL OR Hasta>=@Desde)) THROW 51008,N'La vigencia se cruzaría con otra regla.',1;
 UPDATE dbo.NmReglaCalculo SET Hasta=@Hasta WHERE Id=@Id;
 SELECT @Despues=(SELECT * FROM dbo.NmReglaCalculo WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmReglaCalculo',@Id,N'FinalizarVigencia',@Antes,@Despues,@Motivo);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_Liquidar @UsuarioId int,@PeriodoId int,@Version binary(8),@Solicitud uniqueidentifier,@EsPrueba bit=0,@Solo int=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',N'Crear';
 IF @EsPrueba IS NULL THROW 51003,N'Indica la modalidad del cálculo.',1;
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'La solicitud requiere una clave de operación.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int,@Empresa int,@Inicio date,@Fin date,@Grupo int,@Periodicidad nvarchar(20),@PeriodoActual binary(8),@Estado nvarchar(20),@Secuencia int,@Entrada nvarchar(max);
 SELECT @Id=Id FROM dbo.NmLiquidacion WHERE Solicitud=@Solicitud AND PeriodoId=@PeriodoId AND UsuarioId=@UsuarioId AND PeriodoVersion=@Version AND EsPrueba=@EsPrueba;
 IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE Solicitud=@Solicitud) THROW 51003,N'La clave de operación pertenece a otra solicitud.',1;
 SELECT @Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Grupo=GrupoId,@Periodicidad=Periodicidad,@PeriodoActual=Version,@Estado=Estado FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId;
 IF @PeriodoActual IS NULL THROW 51004,N'Periodo no encontrado.',1;
 IF @Version IS NULL OR @Version<>@PeriodoActual THROW 51005,N'El periodo cambió. Recarga la página.',1;
 IF @Estado<>N'Bloqueado' THROW 51007,N'Bloquea la captura del periodo antes de calcular.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId AND Estado IN(N'Revisada',N'Aprobada',N'Cerrada')) THROW 51007,N'Hay una liquidación revisada, aprobada o cerrada. Debe revertirse antes de recalcular.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@Empresa AND Activa=1) THROW 51003,N'La empresa está inactiva.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Inicio)) THROW 51003,N'Faltan los parámetros de la vigencia.',1;
 SELECT c.Id INTO #Contratos FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND (e.Activo=1 OR c.RetiroId IS NOT NULL) WHERE c.EmpresaId=@Empresa AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.Periodicidad=@Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio) AND (@Solo IS NULL OR c.EmpleadoId=@Solo);
 IF NOT EXISTS(SELECT 1 FROM #Contratos) THROW 51003,N'No hay contratos elegibles para calcular.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo q ON q.Id=l.PeriodoId JOIN dbo.NmLiquidacionEmpleado le ON le.LiquidacionId=l.Id JOIN #Contratos x ON x.Id=le.ContratoId WHERE q.Id<>@PeriodoId AND q.EmpresaId=@Empresa AND YEAR(q.Inicio)=YEAR(@Inicio) AND MONTH(q.Inicio)=MONTH(@Inicio) AND l.EsPrueba<>@EsPrueba AND l.Estado NOT IN(N'Reversada',N'Sustituida')) THROW 51020,N'El mes tiene un resultado anterior que no se puede combinar con este. Reversa primero ese resultado.',1;
 IF EXISTS(SELECT 1 FROM #Contratos c WHERE NOT EXISTS(SELECT 1 FROM dbo.NmBasePeriodo WHERE PeriodoId=@PeriodoId AND ContratoId=c.Id)) THROW 51003,N'Cada contrato requiere días y bases explícitos con fuente de revisión.',1;
 -- Los turnos programados después de un retiro ya liquidado no se trabajaron: no detienen la nómina de los demás.
 DECLARE @SinContrato nvarchar(1500)=CASE WHEN @Solo IS NULL THEN (SELECT STRING_AGG(Nombre,N', ') FROM(SELECT DISTINCT e.Nombres+N' '+e.Apellidos Nombre FROM dbo.NmNovedad n JOIN dbo.NmContrato c ON c.Id=n.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE n.PeriodoId=@PeriodoId AND NOT EXISTS(SELECT 1 FROM #Contratos WHERE Id=n.ContratoId) AND NOT(c.RetiroId IS NOT NULL AND c.Fin<@Inicio AND n.Referencia LIKE N'TURNOS-%'))q) END;
 IF @SinContrato IS NOT NULL BEGIN SET @SinContrato=LEFT(N'Hay novedades de personas sin contrato vigente en el periodo: '+@SinContrato,1400)+N'. Retíralas en Novedades.';THROW 51003,@SinContrato,1;END;
 -- No se mezclan reglas de dos vigencias dentro de un mismo periodo.
 IF EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@Empresa AND r.Activa=1 AND r.Desde<=@Fin AND (r.Hasta IS NULL OR r.Hasta>=@Inicio) AND (r.Desde>@Inicio OR (r.Hasta IS NOT NULL AND r.Hasta<@Fin))) THROW 51021,N'El periodo atraviesa un cambio de reglas. Divide el periodo antes de calcular.',1;
 SELECT r.*,r.Metodo MetodoRegla,c.Codigo,c.Nombre,c.Naturaleza,c.Salarial,c.BaseSeguridadSocial,c.BasePrestaciones INTO #Reglas FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1 WHERE r.EmpresaId=@Empresa AND r.Activa=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin);
 -- Los métodos legales llevan su año. Dentro del cálculo se tratan igual y la fórmula se elige por la vigencia del periodo.
 DECLARE @Anio int=YEAR(@Inicio);
 IF EXISTS(SELECT 1 FROM #Reglas WHERE Metodo LIKE N'%202[67]' AND (RIGHT(Metodo,4)<>CONVERT(nvarchar(4),@Anio) OR YEAR(@Fin)<>@Anio)) THROW 51021,N'Las reglas legales de un año no pueden aplicarse fuera de su vigencia.',1;
 UPDATE #Reglas SET Metodo=STUFF(Metodo,LEN(Metodo)-3,4,N'2027') WHERE Metodo LIKE N'%2026';
 EXEC dbo.usp_Nm_ExigirMesAjustable @PeriodoId;
 CREATE TABLE #Previos(ContratoId int PRIMARY KEY,IBC decimal(18,4) NOT NULL,Parafiscal decimal(18,4) NOT NULL,Dias decimal(8,4) NOT NULL);
 SELECT d.ContratoId,SUM(b.IBC) IBC,SUM(d.BaseParafiscal) Parafiscal,SUM(d.DiasTransporte) Dias,SUM(ISNULL(d.BaseArl,b.IBC)) Arl,SUM(ISNULL(d.BaseVacaciones,0)) Vacaciones INTO #Mes FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmBasePeriodo b ON b.PeriodoId=d.PeriodoId AND b.ContratoId=d.ContratoId JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId JOIN #Contratos x ON x.Id=d.ContratoId
 WHERE p.EmpresaId=@Empresa AND YEAR(p.Inicio)=YEAR(@Inicio) AND MONTH(p.Inicio)=MONTH(@Inicio) AND p.Inicio<@Inicio GROUP BY d.ContratoId;
 DECLARE @Minimo decimal(18,4),@Auxilio decimal(18,4),@Exonerado bit;
 SELECT @Minimo=SalarioMinimo,@Auxilio=AuxilioTransporte FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Inicio);
 SELECT @Exonerado=Exonerado1141 FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId=@Empresa;
 IF EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s JOIN #Contratos c ON c.Id=s.ContratoId WHERE s.Desde>@Inicio AND s.Desde<=@Fin) THROW 51021,N'El periodo atraviesa un cambio salarial. Divide el periodo para conservar la vigencia.',1;
 IF EXISTS(SELECT 1 FROM #Reglas WHERE Metodo LIKE N'%2027')
 BEGIN
  IF EXISTS(SELECT 1 FROM #Contratos c WHERE NOT EXISTS(SELECT 1 FROM dbo.NmDatoLegalPeriodo d WHERE d.PeriodoId=@PeriodoId AND d.ContratoId=c.Id)) THROW 51021,N'Completa la revisión legal de transporte y bases mensuales para cada contrato.',1;
  IF @Exonerado IS NULL AND EXISTS(SELECT 1 FROM #Reglas WHERE Metodo IN(N'SaludPatronal2027',N'Icbf2027',N'Sena2027')) THROW 51021,N'Confirma el régimen tributario de la clínica antes de calcular los aportes patronales.',1;
  IF EXISTS(SELECT c.EmpleadoId FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmContrato c ON c.Id=d.ContratoId WHERE d.PeriodoId=@PeriodoId GROUP BY c.EmpleadoId HAVING MIN(d.IbcMensual)<>MAX(d.IbcMensual) OR MIN(d.DevengoMensual)<>MAX(d.DevengoMensual) OR MIN(d.BaseParafiscalMensual)<>MAX(d.BaseParafiscalMensual)) THROW 51021,N'Las referencias mensuales de una persona deben coincidir entre los contratos del periodo.',1;
  IF EXISTS(SELECT c.EmpleadoId FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmContrato c ON c.Id=d.ContratoId JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId=@Empresa AND YEAR(p.Inicio)=YEAR(@Inicio) AND MONTH(p.Inicio)=MONTH(@Inicio) AND p.Inicio<=@Inicio GROUP BY c.EmpleadoId HAVING SUM(d.DiasTransporte)>30) THROW 51021,N'Los días de transporte de una persona no pueden exceder treinta en el mes.',1;
  -- Una novedad posterior cambia el rango del mes: el periodo liquida el acumulado mensual menos lo ya calculado.
  INSERT #Previos(ContratoId,IBC,Parafiscal,Dias)
  SELECT d.ContratoId,SUM(b.IBC),SUM(d.BaseParafiscal),SUM(d.DiasTransporte)
  FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmBasePeriodo b ON b.PeriodoId=d.PeriodoId AND b.ContratoId=d.ContratoId JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId JOIN #Contratos x ON x.Id=d.ContratoId
  WHERE p.EmpresaId=@Empresa AND YEAR(p.Inicio)=YEAR(@Inicio) AND MONTH(p.Inicio)=MONTH(@Inicio) AND p.Inicio<@Inicio
  AND EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmContrato co ON co.EmpleadoId=c.EmpleadoId JOIN dbo.NmDatoLegalPeriodo a ON a.ContratoId=co.Id JOIN dbo.NmPeriodo pa ON pa.Id=a.PeriodoId JOIN dbo.NmDatoLegalPeriodo n ON n.PeriodoId=@PeriodoId AND n.ContratoId=c.Id WHERE c.Id=d.ContratoId AND pa.EmpresaId=@Empresa AND YEAR(pa.Inicio)=YEAR(@Inicio) AND MONTH(pa.Inicio)=MONTH(@Inicio) AND pa.Inicio<@Inicio AND (a.IbcMensual<>n.IbcMensual OR a.DevengoMensual<>n.DevengoMensual OR a.BaseParafiscalMensual<>n.BaseParafiscalMensual))
  GROUP BY d.ContratoId;
  IF EXISTS(SELECT 1 FROM #Previos v JOIN dbo.NmDatoLegalPeriodo d ON d.ContratoId=v.ContratoId JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId=@Empresa AND YEAR(p.Inicio)=YEAR(@Inicio) AND MONTH(p.Inicio)=MONTH(@Inicio) AND p.Inicio<@Inicio AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id AND e.ContratoId=d.ContratoId WHERE l.PeriodoId=p.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'))) THROW 51021,N'Las bases del mes cambiaron. Calcula primero los periodos anteriores del mes para ajustar la diferencia.',1;
  IF EXISTS(SELECT 1 FROM #Previos v JOIN dbo.NmDatoLegalPeriodo d ON d.PeriodoId=@PeriodoId AND d.ContratoId=v.ContratoId JOIN dbo.NmBasePeriodo b ON b.PeriodoId=@PeriodoId AND b.ContratoId=v.ContratoId WHERE d.IbcMensual<v.IBC+b.IBC OR d.BaseParafiscalMensual<v.Parafiscal+d.BaseParafiscal) THROW 51021,N'Las bases mensuales deben cubrir la suma de los periodos del mes.',1;
  IF EXISTS(SELECT 1 FROM #Reglas WHERE Metodo=N'Arl2027') AND EXISTS(SELECT 1 FROM #Contratos c JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=c.Id WHERE k.RiesgoArl IS NULL) THROW 51021,N'Define la clase de riesgo ARL de todos los contratos en Condiciones de cotización.',1;
  -- Un salario por debajo del mínimo impide calcular.
  IF @EsPrueba=0 AND EXISTS(SELECT 1 FROM #Contratos x JOIN dbo.NmContrato c ON c.Id=x.Id OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Inicio ORDER BY s.Desde DESC)s WHERE (c.TipoSalario=N'Integral' AND COALESCE(s.Salario,c.Salario)<13*@Minimo) OR (c.TipoSalario=N'Ordinario' AND c.HorasMes=210 AND COALESCE(s.Salario,c.Salario)<@Minimo)) THROW 51021,N'Revisa los contratos por debajo del mínimo de su modalidad, incluidos los integrales. Se conserva el histórico y no se cambia su clasificación automáticamente.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmBasePeriodo b ON b.PeriodoId=d.PeriodoId AND b.ContratoId=d.ContratoId WHERE d.PeriodoId=@PeriodoId AND (d.BaseVersion<>b.Version OR d.DiasTransporte>b.DiasSalario OR d.IbcMensual<b.IBC OR d.IbcMensual>25*@Minimo OR d.BaseParafiscalMensual<d.BaseParafiscal)) THROW 51021,N'Revisa los días, los topes y las versiones de las bases mensuales legales.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmNovedad n ON n.PeriodoId=d.PeriodoId AND n.ContratoId=d.ContratoId JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE d.PeriodoId=@PeriodoId AND d.DiasTransporte>0 AND c.Codigo IN(N'DV03',N'DV17')) THROW 51021,N'El auxilio automático no puede duplicar transporte o conectividad capturados como novedad.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=@Anio AND Uvt>0) THROW 51021,N'La UVT oficial del año está pendiente de verificación. Puedes preparar la captura; el neto definitivo requiere revisar las retenciones con el valor oficial.',1;
 END;
 IF (SELECT COUNT(*) FROM #Reglas WHERE Metodo=N'Salario')<>1 THROW 51021,N'Configura exactamente un concepto de salario para la empresa y vigencia.',1;
 IF EXISTS(SELECT ConceptoId FROM #Reglas GROUP BY ConceptoId HAVING COUNT(*)>1) THROW 51021,N'Hay reglas duplicadas para un concepto.',1;
 IF EXISTS(SELECT 1 FROM #Reglas WHERE Metodo=N'Salario' AND Naturaleza<>N'Devengo') THROW 51021,N'La regla salarial debe ser un devengo.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmNovedad n WHERE n.PeriodoId=@PeriodoId AND NOT EXISTS(SELECT 1 FROM #Reglas r WHERE r.ConceptoId=n.ConceptoId AND r.Metodo IN(N'Novedad',N'Horas'))) THROW 51021,N'Todas las novedades necesitan una regla de cantidad por horas o de valor registrado; no pueden ignorarse.',1;
 IF EXISTS(SELECT 1 FROM #Reglas WHERE Naturaleza=N'Devengo' AND Metodo IN(N'PorcentajeDevengado',N'PorcentajeIBC',N'PorcentajePrestaciones')) THROW 51021,N'La matriz de reglas tiene una dependencia circular.',1;
 SELECT @Secuencia=ISNULL(MAX(Secuencia),0)+1 FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId;
 SELECT @Entrada=(SELECT (SELECT * FROM dbo.NmPeriodo WHERE Id=@PeriodoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) Periodo,(SELECT * FROM dbo.vw_Nm_Empresa WHERE Id=@Empresa FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) Empresa,(SELECT * FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Inicio) FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) Parametros,(SELECT * FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId=@Empresa FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) PerfilLegal,(SELECT * FROM dbo.NmDatoLegalPeriodo WHERE PeriodoId=@PeriodoId FOR JSON PATH) RevisionLegal,(SELECT * FROM dbo.NmBasePeriodo WHERE PeriodoId=@PeriodoId FOR JSON PATH) Bases,(SELECT * FROM dbo.NmNovedad WHERE PeriodoId=@PeriodoId FOR JSON PATH) Novedades,(SELECT * FROM dbo.NmValorManual WHERE PeriodoId=@PeriodoId FOR JSON PATH) ValoresManuales FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 UPDATE dbo.NmLiquidacion SET Estado=N'Sustituida' WHERE PeriodoId=@PeriodoId AND Estado=N'Calculada';
 INSERT dbo.NmLiquidacion(PeriodoId,Secuencia,Estado,EsPrueba,Creada,UsuarioId,Solicitud,PeriodoVersion,Entrada,Devengos,Deducciones,Aportes,Provisiones,Neto) VALUES(@PeriodoId,@Secuencia,N'Calculada',@EsPrueba,SYSDATETIMEOFFSET(),@UsuarioId,@Solicitud,@Version,@Entrada,0,0,0,0,0);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 INSERT dbo.NmLiquidacionEmpleado(LiquidacionId,ContratoId,EmpleadoId,Identificacion,Nombre,Contrato,Salario,HorasMes,DiasSalario,IBC,BasePrestaciones,DatosContrato,Devengos,Deducciones,Aportes,Provisiones,Neto)
 SELECT @Id,c.Id,e.Id,e.Identificacion,e.Nombres+N' '+e.Apellidos,c.Numero,COALESCE(s.Salario,c.Salario),dbo.fn_Nm_HorasMes(c.HorasMes,@Inicio),b.DiasSalario,b.IBC,b.BasePrestaciones,(SELECT c.*,s.Salario SalarioVigenteDesdeRegistro FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),0,0,0,0,0 FROM #Contratos elegidos JOIN dbo.NmContrato c ON c.Id=elegidos.Id JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.NmBasePeriodo b ON b.PeriodoId=@PeriodoId AND b.ContratoId=c.Id OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Inicio ORDER BY s.Desde DESC)s;
 -- La nómina no maneja centavos: cada concepto se redondea al peso y los totales suman valores enteros.
 INSERT dbo.NmLiquidacionLinea(LiquidacionEmpleadoId,ConceptoId,ReglaId,Codigo,Nombre,Naturaleza,Metodo,Base,Cantidad,Factor,Divisor,Valor,DetalleRegla)
 SELECT e.Id,r.ConceptoId,r.Id,r.Codigo,r.Nombre,r.Naturaleza,r.MetodoRegla,
 CASE r.Metodo WHEN N'Salario' THEN e.Salario WHEN N'Horas' THEN e.Salario/e.HorasMes WHEN N'PorcentajeSalario' THEN e.Salario ELSE 0 END,
 CASE r.Metodo WHEN N'Salario' THEN e.DiasSalario WHEN N'Horas' THEN ISNULL(n.Cantidad,0) ELSE 1 END,r.Factor,r.Divisor,
 ROUND(CASE r.Metodo WHEN N'Salario' THEN dbo.fn_Nm_ValorDias(e.Salario,dbo.fn_Nm_DiasPreviosMes(e.ContratoId,@PeriodoId),e.DiasSalario,r.Factor,r.Divisor) WHEN N'Horas' THEN e.Salario*ISNULL(n.Cantidad,0)*r.Factor/(e.HorasMes*r.Divisor) WHEN N'Fijo' THEN r.Factor/r.Divisor WHEN N'Novedad' THEN ISNULL(n.Valor,0) WHEN N'PorcentajeSalario' THEN e.Salario*r.Factor/100/r.Divisor END,0),
 (SELECT r.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
 FROM dbo.NmLiquidacionEmpleado e CROSS JOIN #Reglas r OUTER APPLY(SELECT SUM(Cantidad) Cantidad,SUM(Valor) Valor FROM dbo.NmNovedad WHERE PeriodoId=@PeriodoId AND ContratoId=e.ContratoId AND ConceptoId=r.ConceptoId)n
 WHERE e.LiquidacionId=@Id AND r.Metodo IN(N'Salario',N'Horas',N'Fijo',N'Novedad',N'PorcentajeSalario');
 INSERT dbo.NmLiquidacionLinea(LiquidacionEmpleadoId,ConceptoId,ReglaId,Codigo,Nombre,Naturaleza,Metodo,Base,Cantidad,Factor,Divisor,Valor,DetalleRegla)
 SELECT e.Id,r.ConceptoId,r.Id,r.Codigo,r.Nombre,r.Naturaleza,r.MetodoRegla,CASE WHEN r.Metodo=N'AuxilioTransporte2027' THEN @Auxilio WHEN r.Metodo IN(N'Icbf2027',N'Sena2027',N'Caja2027') THEN d.BaseParafiscal WHEN r.Metodo=N'Arl2027' THEN g.Arl WHEN r.Metodo=N'Vacaciones2027' THEN g.Vacaciones ELSE e.IBC END,CASE WHEN r.Metodo=N'AuxilioTransporte2027' THEN d.DiasTransporte ELSE 1 END,
 CASE r.Metodo WHEN N'Pension2027' THEN r.Factor*k.CotizaPension WHEN N'Caja2027' THEN r.Factor WHEN N'Arl2027' THEN dbo.fn_Nm_TarifaArl(k.RiesgoArl) WHEN N'Vacaciones2027' THEN r.Factor*g.Alto ELSE 1 END,CASE WHEN r.Metodo=N'AuxilioTransporte2027' THEN 30 ELSE 1 END,
 f.Valor-ISNULL(y.Valor,0),
 (SELECT r.Id,r.Fuente,d.DiasTransporte,d.DevengoMensual,d.IbcMensual,d.BaseParafiscal,d.BaseParafiscalMensual,@Exonerado Exonerado1141,k.CotizaPension,k.RiesgoArl,k.AltoRiesgo,y.Valor YaLiquidadoEnElMes FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmDatoLegalPeriodo d ON d.PeriodoId=@PeriodoId AND d.ContratoId=e.ContratoId JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=e.ContratoId CROSS JOIN #Reglas r LEFT JOIN #Previos v ON v.ContratoId=e.ContratoId
 LEFT JOIN #Mes m ON m.ContratoId=e.ContratoId AND (v.ContratoId IS NOT NULL OR (e.IBC+m.IBC<=d.IbcMensual AND d.BaseParafiscal+m.Parafiscal<=d.BaseParafiscalMensual))
 CROSS APPLY(SELECT ISNULL(d.BaseArl,e.IBC) Arl,ISNULL(d.BaseVacaciones,dbo.fn_Nm_ValorDias(e.Salario,dbo.fn_Nm_DiasPreviosMes(e.ContratoId,@PeriodoId),e.DiasSalario,1,30)) Vacaciones,CASE WHEN k.AltoRiesgo=1 THEN 2 ELSE 1 END Alto)g
 OUTER APPLY(SELECT SUM(ISNULL(li.ValorCalculado+CASE WHEN li.Diferido<0 THEN li.Diferido ELSE 0 END,li.Valor+li.Pagado+li.Diferido)) Valor FROM dbo.NmLiquidacionLinea li JOIN dbo.NmLiquidacionEmpleado le ON le.Id=li.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion ll ON ll.Id=le.LiquidacionId JOIN dbo.NmPeriodo lp ON lp.Id=ll.PeriodoId WHERE v.ContratoId IS NOT NULL AND r.Metodo IN(N'AuxilioTransporte2027',N'SaludEmpleado2027',N'SaludPatronal2027',N'Icbf2027',N'Sena2027') AND le.ContratoId=e.ContratoId AND li.ConceptoId=r.ConceptoId AND ll.Estado NOT IN(N'Reversada',N'Sustituida') AND lp.EmpresaId=@Empresa AND YEAR(lp.Inicio)=YEAR(@Inicio) AND MONTH(lp.Inicio)=MONTH(@Inicio) AND lp.Inicio<@Inicio)y
 -- Acumulado del mes con este periodo menos el acumulado sin él: el redondeo de cada quincena no suma ni quita pesos al mes. Si las bases del mes cambiaron se resta lo ya liquidado.
 CROSS APPLY(SELECT SUM(w.V) Valor FROM(SELECT z.Signo*CASE r.Metodo WHEN N'AuxilioTransporte2027' THEN dbo.fn_Nm_AuxilioTransporte2027(z.Dias,d.DevengoMensual-dbo.fn_Nm_PrestacionesPagadasMes(d.ContratoId,@Inicio),@Minimo,@Auxilio) WHEN N'SaludEmpleado2027' THEN dbo.fn_Nm_SaludDependiente(@Anio,z.IBC,d.IbcMensual,@Minimo) WHEN N'SaludPatronal2027' THEN dbo.fn_Nm_Patronal(@Anio,z.IBC,d.IbcMensual,d.DevengoMensual,@Minimo,@Exonerado,N'Salud') WHEN N'Icbf2027' THEN dbo.fn_Nm_Patronal(@Anio,z.Parafiscal,d.BaseParafiscalMensual,d.DevengoMensual,@Minimo,@Exonerado,N'ICBF') WHEN N'Sena2027' THEN dbo.fn_Nm_Patronal(@Anio,z.Parafiscal,d.BaseParafiscalMensual,d.DevengoMensual,@Minimo,@Exonerado,N'SENA')
  WHEN N'Pension2027' THEN ROUND(z.IBC*r.Factor*k.CotizaPension/100,0) WHEN N'Arl2027' THEN ROUND(z.Arl*dbo.fn_Nm_TarifaArl(k.RiesgoArl)/100,0) WHEN N'Caja2027' THEN ROUND(z.Parafiscal*r.Factor/100,0) WHEN N'Vacaciones2027' THEN ROUND(z.Vacaciones*r.Factor*g.Alto/100,0) END V
  FROM(VALUES(1,e.IBC+ISNULL(m.IBC,0),d.BaseParafiscal+ISNULL(m.Parafiscal,0),g.Arl+ISNULL(m.Arl,0),g.Vacaciones+ISNULL(m.Vacaciones,0),d.DiasTransporte+ISNULL(m.Dias,0)),(-1,ISNULL(m.IBC,0),ISNULL(m.Parafiscal,0),ISNULL(m.Arl,0),ISNULL(m.Vacaciones,0),ISNULL(m.Dias,0)))z(Signo,IBC,Parafiscal,Arl,Vacaciones,Dias)
  WHERE z.Signo=1 OR v.ContratoId IS NULL OR r.Metodo NOT IN(N'AuxilioTransporte2027',N'SaludEmpleado2027',N'SaludPatronal2027',N'Icbf2027',N'Sena2027'))w)f
 WHERE e.LiquidacionId=@Id AND r.Metodo LIKE N'%2027';
 -- Valores cambiados en Captura de novedades: reemplazan a la fórmula y dejan a la vista lo que ella dio. Los ingresos van primero porque otros conceptos dependen de su suma.
 UPDATE d SET ValorCalculado=d.Valor,Valor=v.Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmValorManual v ON v.PeriodoId=@PeriodoId AND v.ContratoId=e.ContratoId AND v.ConceptoId=d.ConceptoId WHERE e.LiquidacionId=@Id AND d.Naturaleza=N'Devengo' AND d.Valor<>v.Valor;
 INSERT dbo.NmLiquidacionLinea(LiquidacionEmpleadoId,ConceptoId,ReglaId,Codigo,Nombre,Naturaleza,Metodo,Base,Cantidad,Factor,Divisor,Valor,DetalleRegla)
 SELECT e.Id,r.ConceptoId,r.Id,r.Codigo,r.Nombre,r.Naturaleza,r.MetodoRegla,b.Base,1,r.Factor,r.Divisor,ROUND(b.Base*r.Factor/100/r.Divisor,0),(SELECT r.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
 FROM dbo.NmLiquidacionEmpleado e CROSS JOIN #Reglas r CROSS APPLY(SELECT CASE r.Metodo WHEN N'PorcentajeIBC' THEN e.IBC WHEN N'PorcentajePrestaciones' THEN e.BasePrestaciones ELSE ISNULL((SELECT SUM(l.Valor) FROM dbo.NmLiquidacionLinea l WHERE l.LiquidacionEmpleadoId=e.Id AND l.Naturaleza=N'Devengo'),0) END Base)b
 WHERE e.LiquidacionId=@Id AND r.Metodo IN(N'PorcentajeDevengado',N'PorcentajeIBC',N'PorcentajePrestaciones');
 -- La liquidación definitiva del contrato ya reconoció las prestaciones: la nómina final no vuelve a provisionarlas.
 IF @EsPrueba=0 DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId=@Id AND d.Codigo IN(N'PR-PRIMA',N'PR-CESANTIAS',N'PR-INTCES',N'PR-VACACIONES') AND EXISTS(SELECT 1 FROM dbo.NmPrestacionEmpleado pe JOIN dbo.NmPrestacion p ON p.Id=pe.PrestacionId WHERE pe.ContratoId=e.ContratoId AND p.Tipo=N'Retiro' AND p.EsPrueba=0 AND (p.Estado=N'Aprobada' OR EXISTS(SELECT 1 FROM dbo.NmContrato k WHERE k.Id=pe.ContratoId AND k.RetiroId=p.Id)));
 -- Parámetro anual «Se descuenta en ambos periodos»: en N, quien sigue trabajando en el mes recibe este periodo pleno y sus descuentos pasan al último.
 UPDATE e SET Diferida=1 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmContrato c ON c.Id=e.ContratoId WHERE e.LiquidacionId=@Id AND @Fin<DATEADD(day,-1,EOMONTH(@Fin)) AND (c.Fin IS NULL OR c.Fin>@Fin) AND EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=@Anio AND DescuentaAmbosPeriodos=N'N');
 UPDATE d SET Diferido=d.Valor,Valor=0 FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId WHERE e.LiquidacionId=@Id AND e.Diferida=1 AND d.Naturaleza=N'Deduccion' AND d.Valor<>0;
 UPDATE d SET Diferido=-p.Valor,Valor=d.Valor+p.Valor FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId CROSS APPLY(SELECT SUM(li.Diferido) Valor FROM dbo.NmLiquidacionLinea li JOIN dbo.NmLiquidacionEmpleado le ON le.Id=li.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion ll ON ll.Id=le.LiquidacionId JOIN dbo.NmPeriodo lp ON lp.Id=ll.PeriodoId WHERE le.ContratoId=e.ContratoId AND li.ConceptoId=d.ConceptoId AND ll.Estado NOT IN(N'Reversada',N'Sustituida') AND lp.EmpresaId=@Empresa AND YEAR(lp.Inicio)=YEAR(@Inicio) AND MONTH(lp.Inicio)=MONTH(@Inicio) AND lp.Inicio<@Inicio)p WHERE e.LiquidacionId=@Id AND e.Diferida=0 AND d.Naturaleza=N'Deduccion' AND p.Valor<>0;
 -- Un descuento cambiado a mano se cobra en este periodo por ese valor y no se aplaza.
 UPDATE d SET ValorCalculado=d.Valor+CASE WHEN d.Diferido>0 THEN d.Diferido ELSE 0 END,Valor=v.Valor,Diferido=CASE WHEN d.Diferido>0 THEN 0 ELSE d.Diferido END FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmValorManual v ON v.PeriodoId=@PeriodoId AND v.ContratoId=e.ContratoId AND v.ConceptoId=d.ConceptoId WHERE e.LiquidacionId=@Id AND d.Naturaleza=N'Deduccion' AND (d.Valor<>v.Valor OR d.Diferido>0);
 -- Días que ya pagó la liquidación del contrato: la nómina conserva bases y aportes, y solo reconoce la diferencia que haya.
 SELECT e.Id,e.Nombre,x.ConceptoId,x.Valor INTO #YaPagado FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmContrato c ON c.Id=e.ContratoId JOIN dbo.NmPrestacion p ON p.Id=c.RetiroId AND p.Estado<>N'Anulada' JOIN dbo.NmPrestacionDias x ON x.PrestacionId=p.Id AND x.Inicio=@Inicio WHERE e.LiquidacionId=@Id;
 IF EXISTS(SELECT 1 FROM #YaPagado)
 BEGIN
  UPDATE d SET Pagado=y.Valor,Valor=d.Valor-y.Valor FROM dbo.NmLiquidacionLinea d JOIN #YaPagado y ON y.Id=d.LiquidacionEmpleadoId AND y.ConceptoId=d.ConceptoId;
  DECLARE @Difiere nvarchar(1500)=(SELECT STRING_AGG(Nombre,N', ') FROM(SELECT DISTINCT y.Nombre FROM #YaPagado y LEFT JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=y.Id AND d.ConceptoId=y.ConceptoId WHERE d.Id IS NULL OR (d.Valor<0 AND y.Valor>0))q);
  IF @Difiere IS NOT NULL BEGIN SET @Difiere=LEFT(N'La liquidación del contrato pagó más de lo que hoy da la nómina por los mismos días: '+@Difiere,1300)+N'. Revierte esa liquidación y vuelve a calcularla.';THROW 51022,@Difiere,1;END;
 END;
 UPDATE e SET Devengos=s.Devengos,Deducciones=s.Deducciones,Aportes=s.Aportes,Provisiones=s.Provisiones,Neto=s.Devengos-s.Deducciones FROM dbo.NmLiquidacionEmpleado e CROSS APPLY(SELECT SUM(CASE WHEN Naturaleza=N'Devengo' THEN Valor ELSE 0 END) Devengos,SUM(CASE WHEN Naturaleza=N'Deduccion' THEN Valor ELSE 0 END) Deducciones,SUM(CASE WHEN Naturaleza=N'Aporte' THEN Valor ELSE 0 END) Aportes,SUM(CASE WHEN Naturaleza=N'Provision' THEN Valor ELSE 0 END) Provisiones FROM dbo.NmLiquidacionLinea WHERE LiquidacionEmpleadoId=e.Id)s WHERE e.LiquidacionId=@Id;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=@Id AND Neto<0) THROW 51022,N'La liquidación produce netos negativos. Revisa las novedades y reglas.',1;
 UPDATE l SET Devengos=s.Devengos,Deducciones=s.Deducciones,Aportes=s.Aportes,Provisiones=s.Provisiones,Neto=s.Neto FROM dbo.NmLiquidacion l CROSS APPLY(SELECT SUM(Devengos) Devengos,SUM(Deducciones) Deducciones,SUM(Aportes) Aportes,SUM(Provisiones) Provisiones,SUM(Neto) Neto FROM dbo.NmLiquidacionEmpleado WHERE LiquidacionId=l.Id)s WHERE l.Id=@Id;
 INSERT dbo.NmAccionLiquidacion(LiquidacionId,Fecha,UsuarioId,Accion,Motivo,Solicitud) VALUES(@Id,SYSDATETIMEOFFSET(),@UsuarioId,N'Calcular',N'Cálculo con las reglas vigentes del periodo.',@Solicitud);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmLiquidacion',@Id,N'Calcular',(SELECT l.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),N'Cálculo de la nómina' FROM dbo.NmLiquidacion l WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AccionLiquidacion @UsuarioId int,@Id int,@Version binary(8),@Accion nvarchar(20),@Motivo nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @Permiso nvarchar(20)=CASE WHEN @Accion=N'Reversar' THEN N'Anular' ELSE N'Aprobar' END;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',@Permiso;
 IF @Accion IS NULL OR @Accion NOT IN(N'Revisar',N'Aprobar',N'Cerrar',N'Reversar') THROW 51003,N'Acción de liquidación inválida.',1;
 IF ISNULL(LTRIM(RTRIM(@Motivo)),N'')=N'' OR @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Registra un motivo y una clave de operación.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF EXISTS(SELECT 1 FROM dbo.NmAccionLiquidacion WHERE Solicitud=@Solicitud AND LiquidacionId=@Id AND UsuarioId=@UsuarioId AND Accion=@Accion AND Motivo=@Motivo) BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF EXISTS(SELECT 1 FROM dbo.NmAccionLiquidacion WHERE Solicitud=@Solicitud) THROW 51003,N'La clave de operación pertenece a otra solicitud.',1;
 DECLARE @Estado nvarchar(20),@Actual binary(8),@Antes nvarchar(max),@Despues nvarchar(max);
 SELECT @Estado=Estado,@Actual=Version,@Antes=(SELECT l.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmLiquidacion l WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id;
 IF @Actual IS NULL THROW 51004,N'Liquidación no encontrada.',1;
 IF @Version IS NULL OR @Actual<>@Version THROW 51005,N'La liquidación cambió. Recarga la página.',1;
 IF @Accion=N'Revisar' AND @Estado=N'Calculada' SET @Estado=N'Revisada';
 ELSE IF @Accion=N'Aprobar' AND @Estado=N'Revisada' SET @Estado=N'Aprobada';
 ELSE IF @Accion=N'Cerrar' AND @Estado=N'Aprobada' SET @Estado=N'Cerrada';
 ELSE IF @Accion=N'Reversar' AND @Estado IN(N'Calculada',N'Revisada',N'Aprobada',N'Cerrada') SET @Estado=N'Reversada';
 ELSE THROW 51007,N'Transición de liquidación inválida.',1;
 -- Un contrato que se liquidó o se revirtió después del cálculo cambia lo que la nómina debe pagarle.
 IF @Accion IN(N'Revisar',N'Aprobar')
 BEGIN
  DECLARE @Cambio nvarchar(1500)=(SELECT STRING_AGG(e.Nombre,N', ') FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo q ON q.Id=l.PeriodoId JOIN dbo.NmContrato c ON c.Id=e.ContratoId JOIN dbo.NmPrestacion p ON p.Id=c.RetiroId AND p.Creado>l.Creada WHERE e.LiquidacionId=@Id AND (q.Fin>p.Hasta OR EXISTS(SELECT 1 FROM dbo.NmPrestacionDias x WHERE x.PrestacionId=p.Id AND x.Inicio=q.Inicio)));
  IF @Cambio IS NULL
  BEGIN
   SELECT @Cambio=STRING_AGG(e.Nombres+N' '+e.Apellidos,N', ') FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo q ON q.Id=l.PeriodoId JOIN dbo.NmContrato c ON c.EmpresaId=q.EmpresaId AND c.RetiroId IS NOT NULL AND c.Periodicidad=q.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(q.GrupoId,0) AND c.Inicio<=q.Fin AND c.Fin>=q.Inicio JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE l.Id=@Id AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado x WHERE x.LiquidacionId=@Id AND x.ContratoId=c.Id);
   IF @Cambio IS NOT NULL BEGIN SET @Cambio=LEFT(N'Este cálculo no tiene los días de una persona con el contrato ya liquidado: '+@Cambio,1300)+N'. Recalcula la nómina antes de continuar.';THROW 51007,@Cambio,1;END;
  END;
  IF @Cambio IS NOT NULL BEGIN SET @Cambio=LEFT(N'Después de este cálculo se liquidó el contrato de '+@Cambio,1300)+N'. Recalcula la nómina antes de continuar.';THROW 51007,@Cambio,1;END;
 END;
 IF @Accion=N'Reversar' BEGIN DECLARE @PeriodoMes int=(SELECT PeriodoId FROM dbo.NmLiquidacion WHERE Id=@Id);EXEC dbo.usp_Nm_ExigirMesAjustable @PeriodoMes;END;
 UPDATE dbo.NmLiquidacion SET Estado=@Estado WHERE Id=@Id;
 IF @Accion=N'Reversar' EXEC dbo.usp_Nm_ReversarAsientoInterno @UsuarioId,@Id,@Motivo;
 -- Saldos de prestaciones, cuotas y retiros: solo los resultados oficiales los mueven.
 IF @Accion IN(N'Aprobar',N'Reversar') EXEC dbo.usp_Nm_EfectosLiquidacion @UsuarioId,@Id,@Accion,@Motivo;
 INSERT dbo.NmAccionLiquidacion(LiquidacionId,Fecha,UsuarioId,Accion,Motivo,Solicitud) VALUES(@Id,SYSDATETIMEOFFSET(),@UsuarioId,@Accion,@Motivo,@Solicitud);
 SELECT @Despues=(SELECT * FROM dbo.NmLiquidacion WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmLiquidacion',@Id,@Accion,@Antes,@Despues,@Motivo);
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarProceso @UsuarioId int,@Vista nvarchar(30),@Id int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Modulo nvarchar(80)=CASE @Vista WHEN N'Reglas' THEN N'nom.reglas' WHEN N'Bases' THEN N'nom.bases' WHEN N'Liquidaciones' THEN N'nom.liquidaciones' WHEN N'Detalle' THEN N'nom.liquidaciones' END;
 IF @Modulo IS NULL THROW 51003,N'Consulta inválida.',1;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,@Modulo,N'Consultar';
 IF @Vista=N'Reglas' SELECT TOP(500) r.*,e.Nombre Empresa,c.Codigo,c.Nombre Concepto FROM dbo.NmReglaCalculo r JOIN dbo.vw_Nm_Empresa e ON e.Id=r.EmpresaId JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId ORDER BY r.Id DESC;
 IF @Vista=N'Bases' SELECT TOP(500) b.*,p.Codigo Periodo,c.Numero Contrato,e.Nombres+N' '+e.Apellidos Empleado FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId JOIN dbo.NmContrato c ON c.Id=b.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE @Id IS NULL OR b.Id=@Id ORDER BY b.Id DESC;
 IF @Vista=N'Liquidaciones' SELECT TOP(500) l.Id,l.PeriodoId,l.Secuencia,l.Estado,l.EsPrueba,l.Creada,l.Devengos,l.Deducciones,l.Aportes,l.Provisiones,l.Neto,l.Version,p.Codigo Periodo,e.Nombre Empresa FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId ORDER BY l.Id DESC;
 IF @Vista=N'Detalle'
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE Id=@Id) THROW 51004,N'Liquidación no encontrada.',1;
  SELECT l.Id,l.PeriodoId,l.Secuencia,l.Estado,l.EsPrueba,l.Creada,l.Devengos,l.Deducciones,l.Aportes,l.Provisiones,l.Neto,l.Version,p.Codigo Periodo,e.Nombre Empresa,ISNULL((SELECT SUM(d.Diferido) FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado x ON x.Id=d.LiquidacionEmpleadoId WHERE x.LiquidacionId=l.Id),0) Diferido FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE l.Id=@Id;
  SELECT e.Id,e.Identificacion,e.Nombre,e.Contrato,e.Salario,e.DiasSalario,e.IBC,e.BasePrestaciones,e.Devengos,e.Deducciones,e.Aportes,e.Provisiones,e.Neto,m.Manuales,m.DevengosManual,m.DeduccionesManual,m.Pagado FROM dbo.NmLiquidacionEmpleado e CROSS APPLY(SELECT COUNT(d.ValorCalculado) Manuales,COUNT(CASE WHEN d.Naturaleza=N'Devengo' THEN d.ValorCalculado END) DevengosManual,COUNT(CASE WHEN d.Naturaleza=N'Deduccion' THEN d.ValorCalculado END) DeduccionesManual,ISNULL(SUM(CASE WHEN d.Naturaleza=N'Deduccion' THEN -d.Pagado ELSE d.Pagado END),0) Pagado FROM dbo.NmLiquidacionLinea d WHERE d.LiquidacionEmpleadoId=e.Id)m WHERE e.LiquidacionId=@Id ORDER BY e.Nombre,e.Contrato;
  SELECT e.Nombre Empleado,e.Contrato,l.Codigo,l.Nombre,l.Naturaleza,l.Metodo,l.Base,l.Cantidad,l.Factor,l.Divisor,l.Valor FROM dbo.NmLiquidacionLinea l JOIN dbo.NmLiquidacionEmpleado e ON e.Id=l.LiquidacionEmpleadoId WHERE e.LiquidacionId=@Id ORDER BY e.Nombre,l.Id;
  SELECT Fecha,UsuarioId,Accion,Motivo FROM dbo.NmAccionLiquidacion WHERE LiquidacionId=@Id ORDER BY Id;
  RETURN;
 END;
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT Id,Codigo,Nombre,Naturaleza FROM dbo.NmConcepto WHERE Activo=1 ORDER BY Codigo;
 SELECT Id,Codigo,Estado,Version FROM dbo.NmPeriodo ORDER BY Inicio DESC,Id DESC;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Empleado FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE (c.Activo=1 OR (c.RetiroId IS NOT NULL AND c.Fin>=DATEADD(month,-3,GETDATE()))) AND (e.Activo=1 OR c.RetiroId IS NOT NULL) ORDER BY c.Numero;
END;
GO
-- La captura no puede reabrirse mientras exista un resultado interno no revertido.
CREATE OR ALTER TRIGGER dbo.trg_NmPeriodo_Liquidaciones ON dbo.NmPeriodo AFTER UPDATE
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.Id=i.Id WHERE i.Estado=N'Abierto' AND d.Estado<>N'Abierto' AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion l WHERE l.PeriodoId=i.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'))) THROW 51007,N'Revierte la liquidación antes de reabrir la captura.',1;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarRegistro TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_CambiarPeriodo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_Inicio TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_Preparacion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarRegla TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_FinalizarRegla TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarBase TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_Liquidar TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AccionLiquidacion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarProceso TO NmEjecutorProcesos;
GO
-- La nómina ya no distingue ensayos: lo calculado y sin aprobar pasa a ser el resultado real del periodo.
IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE EsPrueba=1 AND Estado IN(N'Calculada',N'Revisada'))
BEGIN
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) SELECT SYSDATETIMEOFFSET(),UsuarioId,N'NmLiquidacion',Id,N'PasarAReal',N'{"EsPrueba":true}',N'La nómina se trabaja como en producción, por decisión del usuario.' FROM dbo.NmLiquidacion WHERE EsPrueba=1 AND Estado IN(N'Calculada',N'Revisada');
 UPDATE dbo.NmAccionLiquidacion SET Motivo=N'Cálculo con las reglas vigentes del periodo.' WHERE Accion=N'Calcular' AND Motivo LIKE N'Prueba interna%' AND LiquidacionId IN(SELECT Id FROM dbo.NmLiquidacion WHERE EsPrueba=1 AND Estado IN(N'Calculada',N'Revisada'));
 UPDATE dbo.NmLiquidacion SET EsPrueba=0 WHERE EsPrueba=1 AND Estado IN(N'Calculada',N'Revisada');
END;
IF OBJECT_ID(N'dbo.NavModulos') IS NOT NULL EXEC(N'UPDATE dbo.NavModulos SET Nombre=N''Comprobantes de nómina'' WHERE Codigo=N''nom.comprobantes'' AND Nombre=N''Comprobantes internos''');
