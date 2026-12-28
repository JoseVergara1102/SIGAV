-- Preparación automática del periodo: bases por concepto, ausencias, control del historial y simulación de retiros.
-- No paga, no transmite PILA ni documentos DIAN. Las propuestas se revisan antes de aplicarse.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS OR CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) LIKE N'%SRVCCVC%'
 THROW 51000,N'Este proceso pertenece exclusivamente a la base de trabajo de Nómina.',1;
IF OBJECT_ID(N'dbo.NmConceptoBase',N'U') IS NULL
 CREATE TABLE dbo.NmConceptoBase(ConceptoId int NOT NULL PRIMARY KEY REFERENCES dbo.NmConcepto(Id),Ibc decimal(5,2) NOT NULL,Parafiscal decimal(5,2) NOT NULL,Prestaciones decimal(5,2) NOT NULL,Vacaciones decimal(5,2) NOT NULL,Arl decimal(5,2) NOT NULL,Fuente nvarchar(1000) NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT CK_NmConceptoBase CHECK(Ibc BETWEEN 0 AND 100 AND Parafiscal BETWEEN 0 AND 100 AND Prestaciones BETWEEN 0 AND 100 AND Vacaciones BETWEEN 0 AND 100 AND Arl BETWEEN 0 AND 100));
IF OBJECT_ID(N'dbo.NmAusencia',N'U') IS NULL
 CREATE TABLE dbo.NmAusencia(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Tipo nvarchar(30) NOT NULL,Inicio date NOT NULL,Fin date NOT NULL,DiasPrevios int NOT NULL,Soporte nvarchar(1000) NOT NULL,Estado nvarchar(20) NOT NULL,Motivo nvarchar(1000) NULL,UsuarioId int NOT NULL,Solicitud uniqueidentifier NOT NULL UNIQUE,Version rowversion NOT NULL,
 CONSTRAINT CK_NmAusencia CHECK(Fin>=Inicio AND DiasPrevios BETWEEN 0 AND 720 AND Estado IN(N'Registrada',N'Anulada') AND Tipo IN(N'IncapacidadGeneral',N'AccidenteTrabajo',N'EnfermedadLaboral',N'MaternidadPaternidad',N'Luto',N'LicenciaRemunerada',N'LicenciaNoRemunerada',N'Suspension')),INDEX IX_NmAusencia_Contrato(ContratoId,Inicio));
GO
-- Siembra única: respeta lo que el responsable haya cambiado después.
;WITH Semilla(Codigo,Ibc,Parafiscal,Prestaciones,Vacaciones,Arl) AS(SELECT * FROM(VALUES
 (N'DV01',100,100,100,100,100),(N'DV03',0,0,100,0,0),(N'DV04',100,0,0,0,100),(N'DV05',100,100,100,100,100),(N'DV06',100,100,100,100,100),(N'DV07',100,100,100,100,100),(N'DV08',100,100,100,100,100),(N'DV09',100,100,100,100,100),(N'DV10',100,100,100,0,100),(N'DV11',100,100,100,0,100),(N'DV12',100,100,100,100,100),
 (N'DV14',70,70,0,100,70),(N'DV17',0,0,100,0,0),(N'DV20',0,0,0,0,0),(N'DV21',100,100,100,100,0),(N'DV24',0,100,0,0,0),(N'DV25',100,100,100,100,0),(N'DV50',100,0,100,100,0),(N'DV51',100,0,100,100,0),(N'DV52',100,0,100,100,0),(N'DV53',100,0,100,100,0),(N'DV54',100,0,100,100,0),(N'DV55',100,0,100,100,0),(N'DV59',100,0,100,100,0),
 (N'DV66',100,100,100,0,100),(N'DV68',100,100,100,0,100),(N'DV70',100,100,100,0,100),(N'DV71',100,100,100,100,0))x(Codigo,Ibc,Parafiscal,Prestaciones,Vacaciones,Arl))
SELECT c.Id,s.* INTO #Semilla FROM Semilla s JOIN dbo.NmConcepto c ON c.Codigo=s.Codigo WHERE NOT EXISTS(SELECT 1 FROM dbo.NmConceptoBase b WHERE b.ConceptoId=c.Id);
INSERT dbo.NmConceptoBase(ConceptoId,Ibc,Parafiscal,Prestaciones,Vacaciones,Arl,Fuente)
 SELECT Id,Ibc,Parafiscal,Prestaciones,Vacaciones,Arl,CASE WHEN Codigo IN(N'DV07',N'DV10',N'DV11',N'DV12',N'DV55',N'DV66',N'DV70') THEN N'Configuración del origen, con la base de prestaciones corregida: es salario o su reemplazo y el origen lo omitía.' WHEN Codigo=N'DV20' THEN N'Licencia sin salario: no forma base. El origen la incluía en salud y pensión.' ELSE N'Configuración de bases del origen de nómina. ARL solo sobre tiempo laborado.' END FROM #Semilla;
-- El origen guarda el indicador salarial invertido (sueldo en falso, transporte en verdadero). Se corrige una sola vez, al sembrar.
UPDATE c SET Salarial=CASE WHEN s.Codigo IN(N'DV01',N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11',N'DV12',N'DV14',N'DV66',N'DV68',N'DV70') THEN 1 ELSE 0 END,BaseSeguridadSocial=CASE WHEN s.Ibc>0 THEN 1 ELSE 0 END,BasePrestaciones=CASE WHEN s.Prestaciones>0 THEN 1 ELSE 0 END FROM dbo.NmConcepto c JOIN #Semilla s ON s.Id=c.Id;
UPDATE dbo.NmConcepto SET Salarial=0 WHERE Codigo IN(N'DX01',N'DX68',N'DX79',N'DV32',N'DV67',N'DV72') AND Salarial=1 AND EXISTS(SELECT 1 FROM #Semilla);
DROP TABLE #Semilla;
GO
IF OBJECT_ID(N'dbo.NmRegistroOrigen',N'U') IS NOT NULL
INSERT dbo.NmCondicionContrato(ContratoId,CotizaPension,RiesgoArl,AltoRiesgo,Fuente)
 SELECT c.Id,CASE WHEN JSON_VALUE(r.Datos,'$.pensionadoVejezActivo')=N'true' THEN 0 ELSE 1 END,k.RiesgoArl,CASE WHEN JSON_VALUE(r.Datos,'$.altoRiesgo')=N'true' THEN 1 ELSE 0 END,
 N'Contrato importado: condición de pensionado, alto riesgo y centro de trabajo del origen.'
 FROM dbo.NmContrato c JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=c.Id JOIN dbo.NmRegistroOrigen r ON r.Tabla=N'contratos' AND r.RegistroId=c.Id
 WHERE k.RiesgoArl IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.NmCondicionContrato x WHERE x.ContratoId=c.Id);
GO
-- Días comerciales: meses de 30, el último día del mes equivale al 30.
CREATE OR ALTER FUNCTION dbo.fn_Nm_Dias30(@Inicio date,@Fin date) RETURNS int
AS
BEGIN
 IF @Inicio IS NULL OR @Fin IS NULL OR @Fin<@Inicio RETURN 0;
 RETURN DATEDIFF(month,@Inicio,@Fin)*30+CASE WHEN @Fin=EOMONTH(@Fin) THEN 30 ELSE DAY(@Fin) END-CASE WHEN DAY(@Inicio)>30 THEN 30 ELSE DAY(@Inicio) END+1;
END;
GO
-- Fondo de solidaridad de la Ley 100 de 1993, artículo 27. Desde el 01/04/2027 rige la Ley 2381 de 2024 y la tabla debe confirmarse.
CREATE OR ALTER FUNCTION dbo.fn_Nm_Solidaridad(@Ibc decimal(18,4),@Minimo decimal(18,4)) RETURNS decimal(6,3)
AS
BEGIN
 RETURN CASE WHEN @Ibc<4*@Minimo THEN 0 WHEN @Ibc<16*@Minimo THEN 1 WHEN @Ibc<=17*@Minimo THEN 1.2 WHEN @Ibc<=18*@Minimo THEN 1.4 WHEN @Ibc<=19*@Minimo THEN 1.6 WHEN @Ibc<=20*@Minimo THEN 1.8 ELSE 2 END;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarCondiciones @UsuarioId int,@EmpresaId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.condiciones';
 SET @EmpresaId=ISNULL(@EmpresaId,(SELECT TOP(1) Id FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Id));
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Colaborador,e.Identificacion,c.TipoSalario,t.Nombre CentroTrabajo,k.CotizaPension,CONVERT(int,k.RiesgoArl) RiesgoArl,dbo.fn_Nm_TarifaArl(k.RiesgoArl) TarifaArl,k.AltoRiesgo,k.Fuente,k.Version
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=c.Id LEFT JOIN dbo.NmCatalogo t ON t.Id=c.CentroTrabajoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 ORDER BY e.Apellidos,e.Nombres;
 SELECT c.Id,c.Codigo,c.Nombre,c.Salarial,ISNULL(b.Ibc,0) Ibc,ISNULL(b.Parafiscal,0) Parafiscal,ISNULL(b.Prestaciones,0) Prestaciones,ISNULL(b.Vacaciones,0) Vacaciones,ISNULL(b.Arl,0) Arl,b.Fuente,b.Version
 FROM dbo.NmConcepto c LEFT JOIN dbo.NmConceptoBase b ON b.ConceptoId=c.Id WHERE c.Activo=1 AND c.Naturaleza=N'Devengo' ORDER BY c.Codigo;
 SELECT c.Codigo,c.Nombre,c.Naturaleza,r.Metodo,r.Factor,r.Desde,r.Hasta FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId=@EmpresaId AND r.Activa=1 AND r.Desde<='20271231' AND (r.Hasta IS NULL OR r.Hasta>='20270101') ORDER BY c.Naturaleza,c.Codigo,r.Desde;
 SELECT @EmpresaId EmpresaId,(SELECT COUNT(*) FROM dbo.NmConcepto c WHERE c.Activo=1 AND c.Naturaleza IN(N'Devengo',N'Deduccion') AND NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.ConceptoId=c.Id AND r.Activa=1 AND r.Desde<='20271231' AND (r.Hasta IS NULL OR r.Hasta>='20270101'))) ConceptosSinRegla;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarCondicion @UsuarioId int,@ContratoId int,@CotizaPension bit,@RiesgoArl tinyint,@AltoRiesgo bit,@Fuente nvarchar(1000),@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.condiciones',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF @CotizaPension IS NULL OR @AltoRiesgo IS NULL OR @RiesgoArl IS NULL OR @RiesgoArl NOT BETWEEN 1 AND 5 OR ISNULL(LTRIM(RTRIM(@Fuente)),N'')=N'' OR NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId AND Activo=1) THROW 51003,N'Selecciona un contrato activo, su clase de riesgo y registra el soporte.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE e.ContratoId=@ContratoId AND l.Estado=N'Calculada') THROW 51007,N'El contrato tiene un cálculo sin revisar. Reversa ese cálculo antes de cambiar sus condiciones.',1;
 DECLARE @Antes nvarchar(max)=(SELECT * FROM dbo.NmCondicionContrato WHERE ContratoId=@ContratoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @Antes IS NULL AND @Version IS NULL INSERT dbo.NmCondicionContrato(ContratoId,CotizaPension,RiesgoArl,AltoRiesgo,Fuente) VALUES(@ContratoId,@CotizaPension,@RiesgoArl,@AltoRiesgo,LTRIM(RTRIM(@Fuente)));
 ELSE BEGIN
  UPDATE dbo.NmCondicionContrato SET CotizaPension=@CotizaPension,RiesgoArl=@RiesgoArl,AltoRiesgo=@AltoRiesgo,Fuente=LTRIM(RTRIM(@Fuente)) WHERE ContratoId=@ContratoId AND Version=@Version;
  IF @@ROWCOUNT<>1 THROW 51005,N'Las condiciones cambiaron. Recarga la página.',1;
 END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmCondicionContrato',@ContratoId,N'Guardar',@Antes,(SELECT * FROM dbo.NmCondicionContrato WHERE ContratoId=@ContratoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Fuente;
 COMMIT;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarConceptoBase @UsuarioId int,@ConceptoId int,@Ibc decimal(5,2),@Parafiscal decimal(5,2),@Prestaciones decimal(5,2),@Vacaciones decimal(5,2),@Arl decimal(5,2),@Fuente nvarchar(1000),@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.condiciones',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF EXISTS(SELECT 1 FROM(VALUES(@Ibc),(@Parafiscal),(@Prestaciones),(@Vacaciones),(@Arl))v(x) WHERE x IS NULL OR x NOT BETWEEN 0 AND 100) OR ISNULL(LTRIM(RTRIM(@Fuente)),N'')=N'' OR NOT EXISTS(SELECT 1 FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Naturaleza=N'Devengo' AND Activo=1) THROW 51003,N'Los porcentajes van de 0 a 100, sobre un devengo activo y con su soporte.',1;
 DECLARE @Antes nvarchar(max)=(SELECT * FROM dbo.NmConceptoBase WHERE ConceptoId=@ConceptoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @Antes IS NULL AND @Version IS NULL INSERT dbo.NmConceptoBase(ConceptoId,Ibc,Parafiscal,Prestaciones,Vacaciones,Arl,Fuente) VALUES(@ConceptoId,@Ibc,@Parafiscal,@Prestaciones,@Vacaciones,@Arl,LTRIM(RTRIM(@Fuente)));
 ELSE BEGIN
  UPDATE dbo.NmConceptoBase SET Ibc=@Ibc,Parafiscal=@Parafiscal,Prestaciones=@Prestaciones,Vacaciones=@Vacaciones,Arl=@Arl,Fuente=LTRIM(RTRIM(@Fuente)) WHERE ConceptoId=@ConceptoId AND Version=@Version;
  IF @@ROWCOUNT<>1 THROW 51005,N'Las bases del concepto cambiaron. Recarga la página.',1;
 END;
 UPDATE dbo.NmConcepto SET BaseSeguridadSocial=CASE WHEN @Ibc>0 THEN 1 ELSE 0 END,BasePrestaciones=CASE WHEN @Prestaciones>0 THEN 1 ELSE 0 END WHERE Id=@ConceptoId;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmConceptoBase',@ConceptoId,N'Guardar',@Antes,(SELECT * FROM dbo.NmConceptoBase WHERE ConceptoId=@ConceptoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Fuente;
 COMMIT;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CompletarReglas2027 @UsuarioId int,@EmpresaId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.reglas',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId=@EmpresaId AND c.Codigo=N'DV01' AND r.Desde='20270101' AND r.Activa=1) THROW 51003,N'Prepara primero las reglas de 2027 en Normativa de nómina.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@EmpresaId AND YEAR(p.Inicio)=2027 AND l.Estado NOT IN(N'Reversada',N'Sustituida')) THROW 51007,N'Ya hay resultados vigentes de 2027. Reversa los cálculos antes de completar las reglas.',1;
 DECLARE @Nuevos TABLE(Codigo nvarchar(30),Nombre nvarchar(150),Naturaleza nvarchar(20),Metodo nvarchar(40),Factor decimal(18,6),Fuente nvarchar(500));
 INSERT @Nuevos VALUES(N'AP-CAJA',N'Caja de compensación familiar',N'Aporte',N'Caja2027',4,N'Ley 21 de 1982: 4 % de la nómina salarial.'),(N'AP-ARL',N'Riesgos laborales a cargo del empleador',N'Aporte',N'Arl2027',1,N'Tarifa inicial de la clase de riesgo del contrato: 0,522; 1,044; 2,436; 4,35 y 6,96 %.'),
 (N'PR-PRIMA',N'Provisión prima de servicios',N'Provision',N'PorcentajePrestaciones',8.333333,N'Un doceavo de la base prestacional.'),(N'PR-CESANTIAS',N'Provisión cesantías',N'Provision',N'PorcentajePrestaciones',8.333333,N'Un doceavo de la base prestacional.'),(N'PR-INTCES',N'Provisión intereses sobre cesantías',N'Provision',N'PorcentajePrestaciones',1,N'12 % anual sobre las cesantías causadas.'),(N'PR-VACACIONES',N'Provisión vacaciones',N'Provision',N'Vacaciones2027',4.166667,N'15 días por año; se duplica en contratos marcados de alto riesgo.');
 IF EXISTS(SELECT 1 FROM @Nuevos n JOIN dbo.NmConcepto c ON c.Codigo=n.Codigo WHERE c.Naturaleza<>n.Naturaleza OR c.Activo=0) THROW 51003,N'Un concepto de aportes o provisiones está inactivo o tiene otra naturaleza.',1;
 INSERT dbo.NmConcepto(Codigo,Nombre,Naturaleza,Unidad,Salarial,BaseSeguridadSocial,BasePrestaciones,Descripcion,Activo) SELECT Codigo,Nombre,Naturaleza,N'Valor',0,0,0,Fuente,1 FROM @Nuevos n WHERE NOT EXISTS(SELECT 1 FROM dbo.NmConcepto c WHERE c.Codigo=n.Codigo);
 SELECT c.Id ConceptoId,x.Desde,x.Hasta,x.Metodo,x.Factor,x.Fuente INTO #Reglas FROM(
  SELECT Codigo,CONVERT(date,'20270101') Desde,CONVERT(date,'20271231') Hasta,Metodo,Factor,Fuente FROM @Nuevos
  UNION ALL SELECT h.Codigo,s.Desde,s.Hasta,N'Horas',CASE WHEN s.Desde='20270101' THEN h.F1 ELSE h.F2 END,N'Horas registradas × salario / horas del mes. Dominical y festivo: 90 % hasta el 30/06/2027 y 100 % desde el 01/07/2027 (Ley 2466 de 2025).'
  FROM(VALUES(N'DV05',0.35,0.35),(N'DV06',0.90,1.00),(N'DV07',1.25,1.35),(N'DV08',1.25,1.25),(N'DV09',1.75,1.75),(N'DV10',2.15,2.25),(N'DV11',2.65,2.75))h(Codigo,F1,F2) CROSS JOIN(VALUES(CONVERT(date,'20270101'),CONVERT(date,'20270630')),(CONVERT(date,'20270701'),CONVERT(date,'20271231')))s(Desde,Hasta)
  UNION ALL SELECT c.Codigo,'20270101','20271231',N'Novedad',1,N'Valor registrado y soportado en la novedad.' FROM dbo.NmConcepto c WHERE c.Activo=1 AND (c.Codigo LIKE N'DV[0-9][0-9]' OR c.Codigo LIKE N'DX[0-9][0-9]') AND c.Naturaleza IN(N'Devengo',N'Deduccion') AND c.Codigo NOT IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11')
 )x JOIN dbo.NmConcepto c ON c.Codigo=x.Codigo AND c.Activo=1
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.ConceptoId=c.Id AND r.Activa=1 AND r.Desde<=x.Hasta AND (r.Hasta IS NULL OR r.Hasta>=x.Desde));
 INSERT dbo.NmReglaCalculo(EmpresaId,ConceptoId,Desde,Hasta,Metodo,Factor,Divisor,Fuente,Activa) SELECT @EmpresaId,ConceptoId,Desde,Hasta,Metodo,Factor,1,Fuente,1 FROM #Reglas;
 DECLARE @Creadas int=@@ROWCOUNT;
 IF @Creadas>0 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmReglaCalculo',@EmpresaId,N'Completar2027',(SELECT * FROM #Reglas FOR JSON PATH),N'Aportes, provisiones, recargos por horas y conceptos por valor de 2027.';
 COMMIT;SELECT @Creadas Creadas;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarAusencias @UsuarioId int,@Desde date=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.ausencias';
 SELECT TOP(500) a.Id,a.Tipo,a.Inicio,a.Fin,DATEDIFF(day,a.Inicio,a.Fin)+1 Dias,a.DiasPrevios,a.Soporte,a.Estado,a.Motivo,a.Version,c.Numero,e.Nombres+N' '+e.Apellidos Colaborador FROM dbo.NmAusencia a JOIN dbo.NmContrato c ON c.Id=a.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE @Desde IS NULL OR a.Fin>=@Desde ORDER BY a.Inicio DESC,a.Id DESC;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Empleado FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.Activo=1 AND e.Activo=1 ORDER BY e.Apellidos,e.Nombres;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RegistrarAusencia @UsuarioId int,@ContratoId int,@Tipo nvarchar(30),@Inicio date,@Fin date,@DiasPrevios int,@Soporte nvarchar(1000),@Solicitud uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.ausencias',N'Crear';
 IF @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' THROW 51003,N'Clave de operación inválida.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Id int;SELECT @Id=Id FROM dbo.NmAusencia WHERE Solicitud=@Solicitud AND ContratoId=@ContratoId AND Tipo=@Tipo AND Inicio=@Inicio AND Fin=@Fin;
 IF @Id IS NOT NULL BEGIN COMMIT;SELECT @Id Id;RETURN;END;
 IF EXISTS(SELECT 1 FROM dbo.NmAusencia WHERE Solicitud=@Solicitud) THROW 51006,N'Clave utilizada en otra ausencia.',1;
 IF @Inicio IS NULL OR @Fin IS NULL OR @Fin<@Inicio OR DATEDIFF(day,@Inicio,@Fin)>730 OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' OR @DiasPrevios IS NULL OR @DiasPrevios NOT BETWEEN 0 AND 720 OR ISNULL(@Tipo,N'') NOT IN(N'IncapacidadGeneral',N'AccidenteTrabajo',N'EnfermedadLaboral',N'MaternidadPaternidad',N'Luto',N'LicenciaRemunerada',N'LicenciaNoRemunerada',N'Suspension') THROW 51003,N'Registra tipo, fechas, días de prórroga y soporte válidos.',1;
 IF @DiasPrevios>0 AND @Tipo<>N'IncapacidadGeneral' THROW 51003,N'Los días de prórroga solo corresponden a incapacidades de origen general.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 WHERE c.Id=@ContratoId AND c.Activo=1 AND @Inicio>=c.Inicio AND (c.Fin IS NULL OR @Fin<=c.Fin)) THROW 51003,N'La ausencia debe pertenecer a un contrato activo y quedar dentro de su vigencia.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmAusencia WHERE ContratoId=@ContratoId AND Estado=N'Registrada' AND Inicio<=@Fin AND Fin>=@Inicio) OR EXISTS(SELECT 1 FROM dbo.NmSolicitudVacacion WHERE ContratoId=@ContratoId AND Estado=N'Aprobada' AND Inicio<=@Fin AND Fin>=@Inicio) THROW 51008,N'Las fechas se cruzan con otra ausencia o con vacaciones aprobadas del contrato.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE e.ContratoId=@ContratoId AND p.Inicio<=@Fin AND p.Fin>=@Inicio) THROW 51007,N'La ausencia toca un periodo ya calculado. Reversa el cálculo o registra una novedad de ajuste en el periodo abierto.',1;
 INSERT dbo.NmAusencia(ContratoId,Tipo,Inicio,Fin,DiasPrevios,Soporte,Estado,UsuarioId,Solicitud) VALUES(@ContratoId,@Tipo,@Inicio,@Fin,@DiasPrevios,LTRIM(RTRIM(@Soporte)),N'Registrada',@UsuarioId,@Solicitud);SET @Id=CONVERT(int,SCOPE_IDENTITY());
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmAusencia',@Id,N'Registrar',(SELECT * FROM dbo.NmAusencia WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AnularAusencia @UsuarioId int,@Id int,@Version binary(8),@Motivo nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.ausencias',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF ISNULL(LTRIM(RTRIM(@Motivo)),N'')=N'' THROW 51003,N'Registra el motivo de la anulación.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmAusencia a JOIN dbo.NmLiquidacionEmpleado e ON e.ContratoId=a.ContratoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE a.Id=@Id AND p.Inicio<=a.Fin AND p.Fin>=a.Inicio) THROW 51007,N'La ausencia ya forma parte de un periodo calculado. Reversa ese cálculo antes de anularla.',1;
 UPDATE dbo.NmAusencia SET Estado=N'Anulada',Motivo=LTRIM(RTRIM(@Motivo)) WHERE Id=@Id AND Version=@Version AND Estado=N'Registrada';
 IF @@ROWCOUNT<>1 THROW 51005,N'La ausencia cambió, no existe o ya fue anulada.',1;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmAusencia',@Id,N'Anular',(SELECT * FROM dbo.NmAusencia WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo;
 COMMIT;END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Propuesta completa del periodo. Sin @Aplicar solo consulta; con @Aplicar exige que nada haya cambiado desde la vista previa.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PropuestaPeriodo @UsuarioId int,@PeriodoId int,@Aplicar bit=0,@Version binary(8)=NULL,@Huella varchar(64)=NULL,@Fuente nvarchar(1000)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases';
 IF @Aplicar=1 BEGIN EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases',N'Crear';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases',N'Editar';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.novedades',N'Crear';END;
 BEGIN TRY
 IF @Aplicar=1 BEGIN BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;END;
 DECLARE @Empresa int,@Inicio date,@Fin date,@Grupo int,@Periodicidad nvarchar(20),@Estado nvarchar(20),@Actual binary(8),@Minimo decimal(18,4),@Auxilio decimal(18,4),@Uvt decimal(18,4);
 SELECT @Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Grupo=GrupoId,@Periodicidad=Periodicidad,@Estado=Estado,@Actual=Version FROM dbo.NmPeriodo WHERE Id=@PeriodoId;
 IF @Empresa IS NULL THROW 51004,N'Periodo no encontrado.',1;
 IF YEAR(@Inicio)<>2027 OR YEAR(@Fin)<>2027 OR MONTH(@Inicio)<>MONTH(@Fin) THROW 51021,N'La preparación automática cubre periodos de 2027 dentro de un mismo mes.',1;
 SELECT @Minimo=SalarioMinimo,@Auxilio=AuxilioTransporte,@Uvt=Uvt FROM dbo.NmParametroAnual WHERE Anio=2027;
 IF @Minimo IS NULL THROW 51003,N'Faltan los parámetros de 2027.',1;
 IF @Aplicar=1 AND (@Version IS NULL OR @Version<>@Actual OR @Estado<>N'Abierto') THROW 51005,N'El periodo cambió o su captura no está abierta. Vuelve a consultar la propuesta.',1;
 IF @Aplicar=1 AND ISNULL(LTRIM(RTRIM(@Fuente)),N'')=N'' THROW 51003,N'Registra el soporte de la revisión.',1;
 DECLARE @FinMes date=EOMONTH(@Fin),@InicioMes date=DATEFROMPARTS(2027,MONTH(@Inicio),1);

 CREATE TABLE #Prop(ContratoId int PRIMARY KEY,EmpleadoId int,Factor decimal(5,2),Integral bit,Salario decimal(18,4),HorasMes decimal(18,4),VigIni date,VigFin date,Dias int,CotizaPension bit,RiesgoArl int,AltoRiesgo bit,
  DiasPagados decimal(8,4) DEFAULT 0,DiasSinPago decimal(8,4) DEFAULT 0,DiasSalario decimal(8,4) DEFAULT 0,Exceso bit DEFAULT 0,Dev decimal(18,4) DEFAULT 0,Ibc decimal(18,4) DEFAULT 0,Paraf decimal(18,4) DEFAULT 0,Prest decimal(18,4) DEFAULT 0,Vac decimal(18,4) DEFAULT 0,Arl decimal(18,4) DEFAULT 0,NoSalarial decimal(18,4) DEFAULT 0,
  PrevIbc decimal(18,4) DEFAULT 0,PrevParaf decimal(18,4) DEFAULT 0,PrevDev decimal(18,4) DEFAULT 0,PrevDias decimal(8,4) DEFAULT 0,PrevTransporte decimal(18,4) DEFAULT 0,PrevSolidaridad decimal(18,4) DEFAULT 0,DiasFuturos int DEFAULT 0,
  IbcMes decimal(18,4) DEFAULT 0,DevMes decimal(18,4) DEFAULT 0,ParafMes decimal(18,4) DEFAULT 0,DiasTransporte decimal(8,4) DEFAULT 0,Transporte decimal(18,4) DEFAULT 0,Solidaridad decimal(18,2) DEFAULT 0,Retencion decimal(18,2) NULL,Avisos nvarchar(2000) DEFAULT N'');
 CREATE TABLE #Nov(ContratoId int,Codigo nvarchar(30),Referencia nvarchar(100),Fecha date,Cantidad decimal(18,4),Valor decimal(18,2),Detalle nvarchar(300));

 INSERT #Prop(ContratoId,EmpleadoId,Factor,Integral,Salario,HorasMes,VigIni,VigFin,Dias,CotizaPension,RiesgoArl,AltoRiesgo,DiasFuturos)
 SELECT c.Id,c.EmpleadoId,CASE WHEN c.TipoSalario=N'Integral' THEN 0.7 ELSE 1 END,CASE WHEN c.TipoSalario=N'Integral' THEN 1 ELSE 0 END,COALESCE(s.Salario,c.Salario),c.HorasMes,v.Ini,v.Fin,dbo.fn_Nm_Dias30(v.Ini,v.Fin),k.CotizaPension,k.RiesgoArl,k.AltoRiesgo,
 dbo.fn_Nm_Dias30(CASE WHEN c.Inicio>@Fin THEN c.Inicio ELSE DATEADD(day,1,@Fin) END,CASE WHEN c.Fin<@FinMes THEN c.Fin ELSE @FinMes END)
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=c.Id
 OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Inicio ORDER BY s.Desde DESC)s
 CROSS APPLY(SELECT CASE WHEN c.Inicio>@Inicio THEN c.Inicio ELSE @Inicio END Ini,CASE WHEN c.Fin<@Fin THEN c.Fin ELSE @Fin END Fin)v
 WHERE c.EmpresaId=@Empresa AND c.Activo=1 AND c.Periodicidad=@Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio);
 IF NOT EXISTS(SELECT 1 FROM #Prop) THROW 51003,N'No hay contratos elegibles para este periodo.',1;

 -- Ausencias del periodo; el día 31 no suma ni resta en el mes de 30 días.
 SELECT a.*,CASE WHEN x.Ini=p.VigIni AND x.Fin=p.VigFin THEN p.Dias ELSE CASE WHEN n.N>p.Dias THEN p.Dias ELSE n.N END END Dias,a.DiasPrevios+DATEDIFF(day,a.Inicio,x.Ini)+1 Primero,p.Salario,x.Ini
 INTO #Aus FROM(SELECT CONCAT(N'A',Id) Clave,ContratoId,Tipo,Inicio,Fin,DiasPrevios FROM dbo.NmAusencia WHERE Estado=N'Registrada' UNION ALL SELECT CONCAT(N'V',Id),ContratoId,N'Vacaciones',Inicio,Fin,0 FROM dbo.NmSolicitudVacacion WHERE Estado=N'Aprobada')a
 JOIN #Prop p ON p.ContratoId=a.ContratoId AND a.Inicio<=p.VigFin AND a.Fin>=p.VigIni
 CROSS APPLY(SELECT CASE WHEN a.Inicio>p.VigIni THEN a.Inicio ELSE p.VigIni END Ini,CASE WHEN a.Fin<p.VigFin THEN a.Fin ELSE p.VigFin END Fin)x
 CROSS APPLY(SELECT DATEDIFF(day,x.Ini,x.Fin)+1-CASE WHEN DAY(x.Fin)=31 THEN 1 ELSE 0 END N)n;
 INSERT #Nov(ContratoId,Codigo,Referencia,Fecha,Cantidad,Valor,Detalle)
 SELECT a.ContratoId,t.Codigo,CONCAT(N'AUTO-',a.Clave,N'-',t.Tramo),a.Ini,q.N,ROUND(q.N*CASE WHEN t.Piso=1 AND a.Salario/30*t.Pct<m.Dia THEN m.Dia ELSE a.Salario/30*t.Pct END,2),CONCAT(t.Texto,N' · ',CONVERT(int,q.N),N' días')
 FROM #Aus a JOIN(VALUES
  (N'IncapacidadGeneral',1,N'DV55',1,2,CONVERT(decimal(9,6),2.0/3),1,N'Incapacidad general, días 1 y 2 a cargo de la empresa (66,67 %)'),(N'IncapacidadGeneral',2,N'DV50',3,90,CONVERT(decimal(9,6),2.0/3),1,N'Incapacidad general, días 3 a 90 (66,67 %)'),(N'IncapacidadGeneral',3,N'DV50',91,180,0.5,1,N'Incapacidad general, días 91 a 180 (50 %)'),
  (N'AccidenteTrabajo',1,N'DV53',1,9999,1,0,N'Incapacidad por accidente de trabajo (100 %)'),(N'EnfermedadLaboral',1,N'DV59',1,9999,1,0,N'Incapacidad por enfermedad laboral (100 %)'),(N'MaternidadPaternidad',1,N'DV52',1,9999,1,0,N'Licencia de maternidad o paternidad'),
  (N'Luto',1,N'DV71',1,9999,1,0,N'Licencia por luto'),(N'LicenciaRemunerada',1,N'DV21',1,9999,1,0,N'Licencia remunerada'),(N'Vacaciones',1,N'DV25',1,9999,1,0,N'Vacaciones disfrutadas'))t(Tipo,Tramo,Codigo,Desde,Hasta,Pct,Piso,Texto) ON t.Tipo=a.Tipo
 CROSS APPLY(SELECT CONVERT(decimal(9,2),CASE WHEN a.Primero+a.Dias-1<t.Hasta THEN a.Primero+a.Dias-1 ELSE t.Hasta END-CASE WHEN a.Primero>t.Desde THEN a.Primero ELSE t.Desde END+1) N)q
 CROSS APPLY(SELECT CASE WHEN a.Salario<@Minimo THEN a.Salario ELSE @Minimo END/30 Dia)m WHERE q.N>0;
 UPDATE p SET DiasPagados=ISNULL(a.Pagados,0),DiasSinPago=ISNULL(a.Total,0)-ISNULL(a.Pagados,0),DiasSalario=CASE WHEN p.Dias>ISNULL(a.Total,0) THEN p.Dias-ISNULL(a.Total,0) ELSE 0 END,Exceso=CASE WHEN ISNULL(a.Total,0)>p.Dias THEN 1 ELSE 0 END
 FROM #Prop p OUTER APPLY(SELECT (SELECT SUM(Dias) FROM #Aus WHERE ContratoId=p.ContratoId) Total,(SELECT SUM(Cantidad) FROM #Nov WHERE ContratoId=p.ContratoId) Pagados)a;

 -- Valores del periodo con la misma fórmula del motor: sueldo, novedades capturadas y ausencias propuestas.
 SELECT v.ContratoId,v.ConceptoId,SUM(v.Valor) Valor INTO #Val FROM(
  SELECT p.ContratoId,c.Id ConceptoId,ROUND(p.Salario/30*p.DiasSalario,2) Valor FROM #Prop p JOIN dbo.NmConcepto c ON c.Codigo=N'DV01'
  UNION ALL SELECT n.ContratoId,n.ConceptoId,CASE WHEN r.Metodo=N'Horas' THEN ROUND(p.Salario/p.HorasMes*n.Cantidad*r.Factor/r.Divisor,2) ELSE n.Valor END FROM dbo.NmNovedad n JOIN #Prop p ON p.ContratoId=n.ContratoId JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId AND c.Naturaleza=N'Devengo' OUTER APPLY(SELECT TOP(1) * FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@Empresa AND r.ConceptoId=n.ConceptoId AND r.Activa=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin))r WHERE n.PeriodoId=@PeriodoId AND n.Referencia NOT LIKE N'AUTO-%'
  UNION ALL SELECT n.ContratoId,c.Id,n.Valor FROM #Nov n JOIN dbo.NmConcepto c ON c.Codigo=n.Codigo)v GROUP BY v.ContratoId,v.ConceptoId;
 UPDATE p SET Dev=s.Dev,Ibc=ROUND(s.Ibc*p.Factor,4),Paraf=ROUND(s.Paraf*p.Factor,4),Prest=CASE WHEN p.Integral=1 THEN 0 ELSE s.Prest END,Vac=s.Vac,Arl=ROUND(s.Arl*p.Factor,4),NoSalarial=s.Dev-s.Ibc
 FROM #Prop p CROSS APPLY(SELECT ISNULL(SUM(CASE WHEN c.Codigo NOT IN(N'DV03',N'DV17') THEN v.Valor END),0) Dev,ISNULL(SUM(v.Valor*b.Ibc/100),0) Ibc,ISNULL(SUM(v.Valor*b.Parafiscal/100),0) Paraf,ISNULL(SUM(v.Valor*b.Prestaciones/100),0) Prest,ISNULL(SUM(v.Valor*b.Vacaciones/100),0) Vac,ISNULL(SUM(v.Valor*b.Arl/100),0) Arl FROM #Val v JOIN dbo.NmConcepto c ON c.Id=v.ConceptoId LEFT JOIN dbo.NmConceptoBase b ON b.ConceptoId=v.ConceptoId WHERE v.ContratoId=p.ContratoId)s;

 -- Periodos anteriores del mes, tal como quedaron guardados.
 UPDATE p SET PrevIbc=s.Ibc,PrevParaf=s.Paraf,PrevDias=s.Dias,PrevDev=s.Dev,PrevTransporte=s.Transporte,PrevSolidaridad=s.Solidaridad FROM #Prop p CROSS APPLY(
  SELECT ISNULL(SUM(y.Ibc),0) Ibc,ISNULL(SUM(y.Paraf),0) Paraf,ISNULL(SUM(y.Dias),0) Dias,ISNULL(SUM(y.Dev),0) Dev,ISNULL(SUM(y.Transporte),0) Transporte,ISNULL(SUM(y.Solidaridad),0) Solidaridad FROM(
  SELECT b.IBC Ibc,d.BaseParafiscal Paraf,d.DiasTransporte Dias,ROUND(ISNULL(sv.Salario,p.Salario)/30*b.DiasSalario,2)+ISNULL(nv.Dev,0) Dev,COALESCE(lq.Transporte,dbo.fn_Nm_AuxilioTransporte2027(d.DiasTransporte,d.DevengoMensual,@Minimo,@Auxilio)) Transporte,nv.Solidaridad
  FROM dbo.NmPeriodo q JOIN dbo.NmBasePeriodo b ON b.PeriodoId=q.Id AND b.ContratoId=p.ContratoId LEFT JOIN dbo.NmDatoLegalPeriodo d ON d.PeriodoId=q.Id AND d.ContratoId=p.ContratoId
  OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=p.ContratoId AND s.Desde<=q.Inicio ORDER BY s.Desde DESC)sv
  OUTER APPLY(SELECT SUM(w.Dev) Dev,SUM(w.Solidaridad) Solidaridad FROM(SELECT CASE WHEN c.Naturaleza=N'Devengo' AND c.Codigo NOT IN(N'DV03',N'DV17') THEN CASE WHEN r.Metodo=N'Horas' THEN ROUND(ISNULL(sv.Salario,p.Salario)/p.HorasMes*n.Cantidad*r.Factor/r.Divisor,2) ELSE n.Valor END ELSE 0 END Dev,CASE WHEN c.Codigo=N'DX05' THEN n.Valor ELSE 0 END Solidaridad FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId OUTER APPLY(SELECT TOP(1) * FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@Empresa AND r.ConceptoId=n.ConceptoId AND r.Activa=1 AND r.Desde<=q.Inicio AND (r.Hasta IS NULL OR r.Hasta>=q.Fin))r WHERE n.PeriodoId=q.Id AND n.ContratoId=p.ContratoId)w)nv
  OUTER APPLY(SELECT SUM(li.Valor) Transporte FROM dbo.NmLiquidacion l JOIN dbo.NmLiquidacionEmpleado le ON le.LiquidacionId=l.Id AND le.ContratoId=p.ContratoId JOIN dbo.NmLiquidacionLinea li ON li.LiquidacionEmpleadoId=le.Id AND li.Codigo=N'DV03' WHERE l.PeriodoId=q.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida'))lq
  WHERE q.EmpresaId=@Empresa AND q.Inicio>=@InicioMes AND q.Inicio<@Inicio)y)s;

 -- IBC: nunca menos del mínimo proporcional a los días cotizados ni más de 25 mínimos en el mes.
 UPDATE p SET Ibc=CASE WHEN x.V+p.PrevIbc>25*@Minimo THEN CASE WHEN p.PrevIbc>=25*@Minimo THEN 0 ELSE 25*@Minimo-p.PrevIbc END ELSE x.V END FROM #Prop p CROSS APPLY(SELECT CASE WHEN p.Ibc>0 AND p.HorasMes>=210 AND p.Ibc<@Minimo/30*(p.DiasSalario+p.DiasPagados) THEN ROUND(@Minimo/30*(p.DiasSalario+p.DiasPagados),4) ELSE p.Ibc END V)x;
 UPDATE #Prop SET Arl=CASE WHEN Arl>Ibc THEN Ibc ELSE Arl END;
 -- Mes completo de la persona: lo anterior, este periodo y el sueldo proyectado de los días que faltan.
 ;WITH Mes AS(SELECT EmpleadoId,SUM(PrevIbc+Ibc+ROUND(Salario*Factor/30*DiasFuturos,4)) Ibc,SUM(PrevDev+Dev+ROUND(Salario/30*DiasFuturos,4)) Dev,SUM(PrevParaf+Paraf+ROUND(Salario*Factor/30*DiasFuturos,4)) Paraf,SUM(PrevIbc+Ibc) Real FROM #Prop GROUP BY EmpleadoId)
 UPDATE p SET IbcMes=CASE WHEN m.Ibc>25*@Minimo THEN 25*@Minimo ELSE m.Ibc END,DevMes=m.Dev,ParafMes=m.Paraf,Avisos+=CASE WHEN m.Real>25*@Minimo THEN N'Entre sus contratos supera el tope de 25 mínimos: distribuye el IBC. ' ELSE N'' END FROM #Prop p JOIN Mes m ON m.EmpleadoId=p.EmpleadoId;
 UPDATE p SET DiasTransporte=CASE WHEN p.Integral=1 OR EXISTS(SELECT 1 FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.PeriodoId=@PeriodoId AND n.ContratoId=p.ContratoId AND c.Codigo IN(N'DV03',N'DV17')) THEN 0 WHEN p.PrevDias+p.DiasSalario>30 THEN 30-p.PrevDias ELSE p.DiasSalario END FROM #Prop p;
 UPDATE #Prop SET Transporte=dbo.fn_Nm_AuxilioTransporte2027(PrevDias+DiasTransporte,DevMes,@Minimo,@Auxilio)-PrevTransporte;
 UPDATE #Prop SET Prest=CASE WHEN Integral=1 THEN 0 WHEN Prest+Transporte<0 THEN 0 ELSE Prest+Transporte END;
 -- Solidaridad: tabla vigente solo hasta marzo de 2027.
 IF @Fin<'20270401'
 BEGIN
  UPDATE p SET Solidaridad=ROUND((p.PrevIbc+p.Ibc)*dbo.fn_Nm_Solidaridad(p.IbcMes,@Minimo)/100,0)-p.PrevSolidaridad FROM #Prop p WHERE p.CotizaPension=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmNovedad n JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.PeriodoId=@PeriodoId AND n.ContratoId=p.ContratoId AND c.Codigo=N'DX05' AND n.Referencia NOT LIKE N'AUTO-%');
  INSERT #Nov(ContratoId,Codigo,Referencia,Fecha,Cantidad,Valor,Detalle) SELECT ContratoId,N'DX05',N'AUTO-SOLIDARIDAD',VigIni,1,Solidaridad,CONCAT(N'Fondo de solidaridad ',FORMAT(dbo.fn_Nm_Solidaridad(IbcMes,@Minimo),N'0.0',N'es-CO'),N' % sobre el IBC') FROM #Prop WHERE Solidaridad>0;
 END;
 -- Referencia de retención: procedimiento 1 sin deducciones personales, solo con UVT oficial.
 IF @Uvt>0 UPDATE p SET Retencion=ROUND(dbo.fn_Nm_RetencionUvt2027((z.Neta-CASE WHEN z.Neta*0.25>65.83*@Uvt THEN 65.83*@Uvt ELSE z.Neta*0.25 END)/@Uvt)*@Uvt,-3) FROM #Prop p CROSS APPLY(SELECT CASE WHEN n<0 THEN 0 ELSE n END Neta FROM(SELECT p.DevMes-dbo.fn_Nm_SaludDependiente2027(p.IbcMes,p.IbcMes,@Minimo)-CASE WHEN p.CotizaPension=1 THEN p.IbcMes*(4+dbo.fn_Nm_Solidaridad(p.IbcMes,@Minimo))/100 ELSE 0 END n)y)z;

 UPDATE p SET Avisos+=CONCAT(
  CASE WHEN p.Exceso=1 THEN N'Las ausencias superan los días del periodo. ' ELSE N'' END,
  CASE WHEN p.RiesgoArl IS NULL THEN N'Falta la clase de riesgo ARL. ' ELSE N'' END,
  CASE WHEN p.Salario<@Minimo AND p.HorasMes>=210 AND p.Integral=0 THEN N'Salario inferior al mínimo de 2027. ' WHEN p.Integral=1 AND p.Salario<13*@Minimo THEN N'Salario integral inferior a 13 mínimos. ' ELSE N'' END,
  CASE WHEN p.CotizaPension=0 THEN N'No cotiza pensión. ' ELSE N'' END,
  CASE WHEN p.AltoRiesgo=1 AND p.CotizaPension=1 THEN N'Alto riesgo: confirma los 10 puntos adicionales de pensión. ' ELSE N'' END,
  CASE WHEN p.DiasSinPago>0 THEN CONCAT(CONVERT(int,p.DiasSinPago),N' días sin pago: verifica los aportes del empleador. ') ELSE N'' END,
  CASE WHEN p.Dev>0 AND p.Integral=0 AND p.NoSalarial>0.4*p.Dev THEN N'Pagos no salariales por encima del 40 %: el exceso forma IBC (Ley 1393 de 2010). ' ELSE N'' END,
  CASE WHEN p.Solidaridad<0 THEN N'La solidaridad anterior del mes supera la que corresponde: registra la devolución. ' ELSE N'' END,
  CASE WHEN @Fin>='20270401' AND p.CotizaPension=1 AND p.IbcMes>=4*@Minimo THEN N'Solidaridad pensional pendiente: confirma la tabla de la Ley 2381 y regístrala como novedad. ' ELSE N'' END,
  CASE WHEN p.PrevIbc>0 AND NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo q JOIN dbo.NmLiquidacion l ON l.PeriodoId=q.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id AND e.ContratoId=p.ContratoId WHERE q.EmpresaId=@Empresa AND q.Inicio>=@InicioMes AND q.Inicio<@Inicio) THEN N'Calcula primero el periodo anterior del mes. ' ELSE N'' END,
  CASE WHEN EXISTS(SELECT 1 FROM #Val v LEFT JOIN dbo.NmConceptoBase b ON b.ConceptoId=v.ConceptoId WHERE v.ContratoId=p.ContratoId AND v.Valor>0 AND b.ConceptoId IS NULL) THEN N'Tiene devengos sin bases definidas: se tratan como no salariales. ' ELSE N'' END,
  CASE WHEN EXISTS(SELECT 1 FROM #Aus a WHERE a.ContratoId=p.ContratoId AND a.Tipo=N'IncapacidadGeneral' AND a.Primero+a.Dias-1>180) THEN N'Incapacidad mayor de 180 días: corresponde al fondo de pensiones. ' ELSE N'' END,
  CASE WHEN EXISTS(SELECT 1 FROM dbo.NmObligacion o WHERE o.ContratoId=p.ContratoId AND o.Activa=1 AND o.Desde<=@Fin AND (o.Hasta IS NULL OR o.Hasta>=@Inicio) AND NOT EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo q WHERE q.ObligacionId=o.Id AND q.PeriodoId=@PeriodoId)) THEN N'Tiene obligaciones sin cuota programada en este periodo. ' ELSE N'' END) FROM #Prop p;

 DECLARE @Json nvarchar(max)=CONCAT((SELECT * FROM #Prop ORDER BY ContratoId FOR JSON PATH),(SELECT * FROM #Nov ORDER BY ContratoId,Referencia FOR JSON PATH));
 DECLARE @Hash varchar(64)=CONVERT(varchar(64),HASHBYTES('SHA2_256',@Json),2);
 DECLARE @SinRegla nvarchar(1000)=(SELECT STRING_AGG(x.Codigo,N', ') FROM(SELECT DISTINCT n.Codigo FROM #Nov n WHERE NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId=@Empresa AND r.Activa=1 AND r.Metodo=N'Novedad' AND c.Codigo=n.Codigo AND c.Activo=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin)))x);
 IF @Aplicar=1
 BEGIN
  IF @Huella IS NULL OR @Huella<>@Hash THROW 51005,N'Las novedades, ausencias o condiciones cambiaron desde la vista previa. Revisa la propuesta actualizada.',1;
  IF @SinRegla IS NOT NULL THROW 51021,N'Hay conceptos de la propuesta sin regla de cálculo. Completa las reglas de 2027 en Condiciones de cotización.',1;
  DECLARE @Antes nvarchar(max)=(SELECT (SELECT * FROM dbo.NmBasePeriodo WHERE PeriodoId=@PeriodoId FOR JSON PATH) Bases,(SELECT * FROM dbo.NmNovedad WHERE PeriodoId=@PeriodoId AND Referencia LIKE N'AUTO-%' FOR JSON PATH) Novedades FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  DELETE dbo.NmNovedad WHERE PeriodoId=@PeriodoId AND Referencia LIKE N'AUTO-%';
  INSERT dbo.NmNovedad(PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,Referencia,Observaciones) SELECT @PeriodoId,n.ContratoId,c.Id,n.Fecha,n.Cantidad,n.Valor,n.Referencia,n.Detalle FROM #Nov n JOIN dbo.NmConcepto c ON c.Codigo=n.Codigo;
  UPDATE b SET DiasSalario=p.DiasSalario,IBC=p.Ibc,BasePrestaciones=p.Prest,Fuente=LTRIM(RTRIM(@Fuente)) FROM dbo.NmBasePeriodo b JOIN #Prop p ON p.ContratoId=b.ContratoId WHERE b.PeriodoId=@PeriodoId;
  INSERT dbo.NmBasePeriodo(PeriodoId,ContratoId,DiasSalario,IBC,BasePrestaciones,Fuente) SELECT @PeriodoId,p.ContratoId,p.DiasSalario,p.Ibc,p.Prest,LTRIM(RTRIM(@Fuente)) FROM #Prop p WHERE NOT EXISTS(SELECT 1 FROM dbo.NmBasePeriodo b WHERE b.PeriodoId=@PeriodoId AND b.ContratoId=p.ContratoId);
  DELETE dbo.NmDatoLegalPeriodo WHERE PeriodoId=@PeriodoId;
  INSERT dbo.NmDatoLegalPeriodo(PeriodoId,ContratoId,DiasTransporte,DevengoMensual,IbcMensual,BaseParafiscal,BaseParafiscalMensual,BaseArl,BaseVacaciones,Fuente,BaseVersion) SELECT @PeriodoId,p.ContratoId,p.DiasTransporte,p.DevMes,p.IbcMes,p.Paraf,p.ParafMes,p.Arl,p.Vac,LTRIM(RTRIM(@Fuente)),b.Version FROM #Prop p JOIN dbo.NmBasePeriodo b ON b.PeriodoId=@PeriodoId AND b.ContratoId=p.ContratoId;
  INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,N'PrepararAutomatico',@Antes,@Json,@Fuente);
  COMMIT;SELECT (SELECT COUNT(*) FROM #Prop) Contratos,(SELECT COUNT(*) FROM #Nov) Novedades;RETURN;
 END;
 SELECT p.*,e.Nombre Empresa,@Hash Huella,@SinRegla SinRegla,@Uvt Uvt FROM dbo.NmPeriodo p JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE p.Id=@PeriodoId;
 SELECT p.*,c.Numero,e.Nombres+N' '+e.Apellidos Nombre,e.Identificacion FROM #Prop p JOIN dbo.NmContrato c ON c.Id=p.ContratoId JOIN dbo.NmEmpleado e ON e.Id=p.EmpleadoId ORDER BY CASE WHEN p.Avisos<>N'' THEN 0 ELSE 1 END,e.Apellidos,e.Nombres;
 SELECT n.*,c.Nombre Concepto,k.Numero,e.Nombres+N' '+e.Apellidos Colaborador FROM #Nov n JOIN dbo.NmConcepto c ON c.Codigo=n.Codigo JOIN dbo.NmContrato k ON k.Id=n.ContratoId JOIN dbo.NmEmpleado e ON e.Id=k.EmpleadoId ORDER BY e.Apellidos,n.Codigo;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Historial del origen, ya importado. Solo lectura: compara lo registrado con la regla y no corrige el origen.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarHistorial @UsuarioId int,@NominaId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.historial';
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,CONVERT(date,LEFT(JSON_VALUE(Datos,'$.fecha_inicial'),10)) Inicio,CONVERT(date,LEFT(JSON_VALUE(Datos,'$.fecha_final'),10)) Fin,CASE WHEN JSON_VALUE(Datos,'$.cerrada')=N'true' THEN 1 ELSE 0 END Cerrada INTO #n FROM dbo.NmRegistroOrigen WHERE Tabla=N'nomina';
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,CONVERT(int,JSON_VALUE(Datos,'$.id_nomina')) NominaId,CONVERT(int,JSON_VALUE(Datos,'$.id_contrato')) Contrato,CONVERT(decimal(9,2),JSON_VALUE(Datos,'$.dias_trabajados')) Dias,CONVERT(decimal(18,2),JSON_VALUE(Datos,'$.sueldo_empleado')) Sueldo INTO #e FROM dbo.NmRegistroOrigen WHERE Tabla=N'nomina_empleados' AND JSON_VALUE(Datos,'$.estado')=N'true';
 SELECT CONVERT(int,JSON_VALUE(k.Datos,'$.id')) Id,c.Codigo,c.Nombre INTO #q FROM dbo.NmRegistroOrigen k JOIN dbo.NmConcepto c ON c.Id=k.RegistroId WHERE k.Tabla=N'concepto';
 SELECT x.*,q.Codigo,q.Nombre INTO #c FROM(SELECT CONVERT(int,JSON_VALUE(x.Datos,'$.id_nomina_empleados')) EmpleadoId,CONVERT(int,JSON_VALUE(x.Datos,'$.id_concepto')) ConceptoId,CONVERT(decimal(18,4),JSON_VALUE(x.Datos,'$.cantidad')) Cantidad,CONVERT(decimal(18,2),JSON_VALUE(x.Datos,'$.total')) Total FROM dbo.NmRegistroOrigen x WHERE x.Tabla=N'nomina_empleados_conceptos')x JOIN #q q ON q.Id=x.ConceptoId;
 SELECT CONVERT(int,JSON_VALUE(r.Datos,'$.id')) Contrato,c.Numero,e.Nombres+N' '+e.Apellidos Nombre,JSON_VALUE(r.Datos,'$.pensionadoVejezActivo') Pensionado INTO #k FROM dbo.NmRegistroOrigen r JOIN dbo.NmContrato c ON c.Id=r.RegistroId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE r.Tabla=N'contratos';
 IF @NominaId IS NOT NULL
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM #n WHERE Id=@NominaId) THROW 51004,N'Nómina histórica no encontrada.',1;
  SELECT * FROM #n WHERE Id=@NominaId;
  SELECT e.Contrato,COALESCE(k.Nombre,N'Contrato histórico '+CONVERT(nvarchar(20),e.Contrato)) Nombre,k.Numero,e.Dias,e.Sueldo,s.Devengos,s.Deducciones,s.Devengos-s.Deducciones Neto FROM #e e LEFT JOIN #k k ON k.Contrato=e.Contrato OUTER APPLY(SELECT ISNULL(SUM(CASE WHEN Codigo LIKE N'DV%' AND Codigo<>N'DV72' THEN Total ELSE 0 END),0) Devengos,ISNULL(SUM(CASE WHEN Codigo LIKE N'DX%' THEN Total ELSE 0 END),0) Deducciones FROM #c WHERE EmpleadoId=e.Id)s WHERE e.NominaId=@NominaId ORDER BY 2;
  SELECT c.Codigo,MAX(c.Nombre) Nombre,COUNT(*) Registros,SUM(c.Cantidad) Cantidad,SUM(c.Total) Total FROM #c c JOIN #e e ON e.Id=c.EmpleadoId WHERE e.NominaId=@NominaId GROUP BY c.Codigo ORDER BY c.Codigo;
  RETURN;
 END;
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id_apertura_periodo')) NominaId,CONVERT(int,JSON_VALUE(Datos,'$.id_contrato')) Contrato,CONVERT(decimal(18,2),JSON_VALUE(Datos,'$.base_arl')) BaseArl,CONVERT(decimal(9,4),JSON_VALUE(Datos,'$.porcentaje_arl_empleado')) TarifaArl,CONVERT(decimal(18,2),JSON_VALUE(Datos,'$.valor_arl_empleado')) Arl,CONVERT(decimal(18,2),JSON_VALUE(Datos,'$.base_salud')) BaseSalud INTO #o0 FROM dbo.NmRegistroOrigen WHERE Tabla=N'otros_conceptos_nomina';
 -- En el origen la segunda quincena ya acumula el mes: por contrato y mes se toma solo el último registro cerrado.
 SELECT * INTO #o FROM(SELECT o.*,CONVERT(char(7),n.Inicio,126) Mes,ROW_NUMBER() OVER(PARTITION BY o.Contrato,CONVERT(char(7),n.Inicio,126) ORDER BY n.Inicio DESC) Orden FROM #o0 o JOIN #n n ON n.Id=o.NominaId AND n.Cerrada=1 AND DAY(n.Inicio)>=16)o WHERE Orden=1;
 SELECT n.*,s.Empleados,s.Devengos,s.Deducciones,s.Devengos-s.Deducciones Neto FROM #n n CROSS APPLY(SELECT COUNT(DISTINCT e.Id) Empleados,ISNULL(SUM(CASE WHEN c.Codigo LIKE N'DV%' AND c.Codigo<>N'DV72' THEN c.Total ELSE 0 END),0) Devengos,ISNULL(SUM(CASE WHEN c.Codigo LIKE N'DX%' THEN c.Total ELSE 0 END),0) Deducciones FROM #e e LEFT JOIN #c c ON c.EmpleadoId=e.Id WHERE e.NominaId=n.Id)s ORDER BY n.Inicio DESC;
 -- Cada control: casos, diferencias y dinero. La tarifa ARL de las clases II a V quedó con un cero de más en el origen.
 ;WITH Mes AS(SELECT CONVERT(char(7),n.Inicio,126) Mes,e.Contrato,SUM(CASE WHEN c.Codigo=N'DX02' THEN c.Total ELSE 0 END) Salud,SUM(CASE WHEN c.Codigo=N'DV03' THEN c.Total ELSE 0 END) Transporte,SUM(CASE WHEN c.Codigo=N'DV03' THEN c.Cantidad ELSE 0 END) DiasTransporte,SUM(CASE WHEN c.Codigo=N'DX03' THEN c.Total ELSE 0 END) Pension,MAX(CONVERT(int,n.Cerrada)) Cerrada FROM #e e JOIN #n n ON n.Id=e.NominaId JOIN #c c ON c.EmpleadoId=e.Id GROUP BY CONVERT(char(7),n.Inicio,126),e.Contrato),
 Filas AS(
  SELECT 1 Orden,N'ARL de clases II a V' Control,o.Arl Registrado,ROUND(o.BaseArl*o.TarifaArl/10/100,0) Esperado FROM #o o WHERE o.TarifaArl>7
  UNION ALL SELECT 2,N'ARL de clase I',o.Arl,ROUND(o.BaseArl*0.522/100,0) FROM #o o WHERE o.TarifaArl<=7 AND o.BaseArl>0
  UNION ALL SELECT 3,N'Auxilio de transporte',m.Transporte,ROUND(a.AuxilioTransporte/30*m.DiasTransporte,0) FROM Mes m CROSS JOIN dbo.NmParametroAnual a WHERE a.Anio=2026 AND m.Transporte>0
  UNION ALL SELECT 4,N'Salud del trabajador (4 %)',m.Salud,ROUND(o.BaseSalud*0.04,0) FROM Mes m JOIN #o o ON o.Mes=m.Mes AND o.Contrato=m.Contrato WHERE m.Salud>0
  UNION ALL SELECT 5,N'Pensión en pensionados',m.Pension,0 FROM Mes m JOIN #k k ON k.Contrato=m.Contrato AND k.Pensionado=N'true')
 SELECT Orden,Control,COUNT(*) Casos,SUM(CASE WHEN ABS(Registrado-Esperado)>101 THEN 1 ELSE 0 END) Diferencias,SUM(Registrado) Registrado,SUM(Esperado) Esperado,SUM(Registrado-Esperado) Diferencia FROM Filas GROUP BY Orden,Control ORDER BY Orden;
END;
GO
-- Simulación de liquidación de contrato: no guarda ni paga.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_SimularRetiro @UsuarioId int,@ContratoId int=NULL,@Retiro date=NULL,@Causa nvarchar(30)=NULL,@Variable decimal(18,2)=NULL,@DiasVacaciones decimal(9,2)=NULL,@DesdePrima date=NULL,@DesdeCesantias date=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.retiro';
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Empleado FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.Activo=1 ORDER BY e.Apellidos,e.Nombres;
 IF @ContratoId IS NULL RETURN;
 IF @Retiro IS NULL OR ISNULL(@Causa,N'') NOT IN(N'Voluntario',N'JustaCausa',N'SinJustaCausa',N'Vencimiento') OR @Variable<0 OR @DiasVacaciones<0 THROW 51003,N'Selecciona contrato, fecha y causa de retiro válidos.',1;
 DECLARE @Inicio date,@Fin date,@Tipo nvarchar(30),@Integral bit,@Salario decimal(18,4),@Minimo decimal(18,4),@Auxilio decimal(18,4),@Avisos nvarchar(2000)=N'',@EstVar bit=0;
 SELECT @Inicio=c.Inicio,@Fin=c.Fin,@Tipo=t.Codigo,@Integral=CASE WHEN c.TipoSalario=N'Integral' THEN 1 ELSE 0 END,@Salario=COALESCE(s.Salario,c.Salario) FROM dbo.NmContrato c JOIN dbo.NmCatalogo t ON t.Id=c.TipoContratoId OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Retiro ORDER BY s.Desde DESC)s WHERE c.Id=@ContratoId;
 IF @Inicio IS NULL THROW 51004,N'Contrato no encontrado.',1;
 IF @Retiro<@Inicio OR (@Fin IS NOT NULL AND @Retiro>@Fin) THROW 51003,N'La fecha de retiro debe estar dentro de la vigencia del contrato.',1;
 SELECT @Minimo=SalarioMinimo,@Auxilio=AuxilioTransporte FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Retiro);
 IF @Minimo IS NULL THROW 51003,N'Faltan los parámetros del año de retiro.',1;
 DECLARE @Origen int=(SELECT TOP(1) CONVERT(int,JSON_VALUE(Datos,'$.id')) FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND RegistroId=@ContratoId);
 IF @Variable IS NULL
 BEGIN
  -- Promedio mensual de recargos y horas extra de los últimos seis meses del historial.
  SELECT CONVERT(int,JSON_VALUE(k.Datos,'$.id')) Id,c.Codigo,c.Nombre INTO #q FROM dbo.NmRegistroOrigen k JOIN dbo.NmConcepto c ON c.Id=k.RegistroId WHERE k.Tabla=N'concepto';
  ;WITH N AS(SELECT TOP(12) CONVERT(int,JSON_VALUE(e.Datos,'$.id')) Id FROM dbo.NmRegistroOrigen e JOIN dbo.NmRegistroOrigen n ON n.Tabla=N'nomina' AND n.Clave=JSON_VALUE(e.Datos,'$.id_nomina') WHERE e.Tabla=N'nomina_empleados' AND JSON_VALUE(e.Datos,'$.estado')=N'true' AND CONVERT(int,JSON_VALUE(e.Datos,'$.id_contrato'))=@Origen AND LEFT(JSON_VALUE(n.Datos,'$.fecha_final'),10)<=CONVERT(char(10),@Retiro,126) ORDER BY JSON_VALUE(n.Datos,'$.fecha_inicial') DESC)
  SELECT @Variable=ROUND(ISNULL(SUM(CONVERT(decimal(18,2),JSON_VALUE(x.Datos,'$.total'))),0)/NULLIF((SELECT COUNT(*) FROM N),0)*2,2) FROM dbo.NmRegistroOrigen x JOIN N ON N.Id=CONVERT(int,JSON_VALUE(x.Datos,'$.id_nomina_empleados')) JOIN #q c ON c.Id=CONVERT(int,JSON_VALUE(x.Datos,'$.id_concepto')) AND c.Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11',N'DV66',N'DV68') WHERE x.Tabla=N'nomina_empleados_conceptos';
  SET @Avisos+=CASE WHEN @Variable IS NULL THEN N'Sin historial de recargos: el promedio variable queda en cero. ' ELSE N'Promedio variable tomado de las últimas quincenas importadas. ' END;SET @Variable=ISNULL(@Variable,0);
 END;
 DECLARE @Semestre date=CASE WHEN MONTH(@Retiro)<=6 THEN DATEFROMPARTS(YEAR(@Retiro),1,1) ELSE DATEFROMPARTS(YEAR(@Retiro),7,1) END,@Enero date=DATEFROMPARTS(YEAR(@Retiro),1,1);
 SET @DesdePrima=ISNULL(@DesdePrima,CASE WHEN @Inicio>@Semestre THEN @Inicio ELSE @Semestre END);SET @DesdeCesantias=ISNULL(@DesdeCesantias,CASE WHEN @Inicio>@Enero THEN @Inicio ELSE @Enero END);
 IF @DesdePrima<@Inicio OR @DesdePrima>@Retiro OR @DesdeCesantias<@Inicio OR @DesdeCesantias>@Retiro THROW 51003,N'Las fechas de causación deben quedar entre el ingreso y el retiro.',1;
 IF @DiasVacaciones IS NULL
 BEGIN
  SELECT @DiasVacaciones=SUM(Valor) FROM dbo.NmMovimientoSaldo WHERE ContratoId=@ContratoId AND Tipo=N'VacacionesDias' AND Fecha<=@Retiro;
  IF @DiasVacaciones IS NULL
  BEGIN
   DECLARE @Ultima date=(SELECT TOP(1) TRY_CONVERT(date,LEFT(JSON_VALUE(Datos,'$.ultimaFechaVacaciones'),10)) FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND RegistroId=@ContratoId);
   IF @Ultima IS NULL OR @Ultima<@Inicio OR @Ultima>@Retiro SET @Ultima=@Inicio;
   SET @DiasVacaciones=ROUND(dbo.fn_Nm_Dias30(@Ultima,@Retiro)*15/360.0,2);
   SET @Avisos+=CONCAT(N'No hay saldo de vacaciones registrado: la causación desde el ',CONVERT(char(10),@Ultima,103),N' es de ',FORMAT(@DiasVacaciones,N'0.##',N'es-CO'),N' días sin descontar las disfrutadas',CASE WHEN @DiasVacaciones>30 THEN N'; se proponen 30 (dos periodos) hasta que registres el saldo real. ' ELSE N'. ' END);
   IF @DiasVacaciones>30 SET @DiasVacaciones=30;
  END;
 END;
 DECLARE @Transporte decimal(18,4)=CASE WHEN @Integral=0 AND @Salario+@Variable<=2*@Minimo THEN @Auxilio ELSE 0 END,@BasePrest decimal(18,4),@DiasPrima int=dbo.fn_Nm_Dias30(@DesdePrima,@Retiro),@DiasCes int=dbo.fn_Nm_Dias30(@DesdeCesantias,@Retiro),@DiasTotal int=dbo.fn_Nm_Dias30(@Inicio,@Retiro),@Ces decimal(18,2),@DiasInd decimal(9,2)=0,@Norma nvarchar(300)=N'';
 SET @BasePrest=@Salario+@Variable+@Transporte;SET @Ces=ROUND(@BasePrest*@DiasCes/360,0);
 IF @Causa=N'SinJustaCausa'
 BEGIN
  IF @Fin IS NOT NULL BEGIN SET @DiasInd=dbo.fn_Nm_Dias30(DATEADD(day,1,@Retiro),@Fin);IF @Tipo IN(N'OBRA',N'02') AND @DiasInd<15 SET @DiasInd=15;SET @Norma=N'Salarios del tiempo que falta para terminar el contrato';END
  ELSE IF @Tipo IN(N'OBRA',N'02') BEGIN SET @DiasInd=15;SET @Norma=N'Mínimo de 15 días en obra o labor';SET @Avisos+=N'Obra sin fecha final: ajusta la indemnización al tiempo que falte. ';END
  ELSE IF @Salario+@Variable<10*@Minimo BEGIN SET @DiasInd=30+CASE WHEN @DiasTotal>360 THEN 20.0*(@DiasTotal-360)/360 ELSE 0 END;SET @Norma=N'30 días por el primer año y 20 por cada año adicional, proporcional';END
  ELSE BEGIN SET @DiasInd=20+CASE WHEN @DiasTotal>360 THEN 15.0*(@DiasTotal-360)/360 ELSE 0 END;SET @Norma=N'20 días por el primer año y 15 por cada año adicional, proporcional';END;
 END;
 IF @Integral=1 SET @Avisos+=N'Salario integral: prima, cesantías e intereses ya están compensados. ';
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Colaborador,e.Identificacion,g.Nombre Cargo,m.Nombre Empresa,m.Nit,c.Inicio,c.Fin,@Retiro Retiro,@Causa Causa,@Salario Salario,@Variable Variable,@Transporte Transporte,@DiasVacaciones DiasVacaciones,@DesdePrima DesdePrima,@DesdeCesantias DesdeCesantias,@DiasTotal DiasTotal,@Avisos+N'Suma aparte el sueldo pendiente y descuenta obligaciones, aportes y retención. ' Avisos FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.NmCatalogo g ON g.Id=c.CargoId JOIN dbo.vw_Nm_Empresa m ON m.Id=c.EmpresaId WHERE c.Id=@ContratoId;
 SELECT * FROM(VALUES
  (1,N'Prima de servicios',@BasePrest,CONVERT(decimal(9,2),@DiasPrima),N'Base × días / 360',CASE WHEN @Integral=1 THEN 0 ELSE ROUND(@BasePrest*@DiasPrima/360,0) END),
  (2,N'Cesantías',@BasePrest,CONVERT(decimal(9,2),@DiasCes),N'Base × días / 360',CASE WHEN @Integral=1 THEN 0 ELSE @Ces END),
  (3,N'Intereses sobre cesantías',@Ces,CONVERT(decimal(9,2),@DiasCes),N'Cesantías × días × 12 % / 360',CASE WHEN @Integral=1 THEN 0 ELSE ROUND(@Ces*@DiasCes*0.12/360,0) END),
  (4,N'Vacaciones compensadas',@Salario,@DiasVacaciones,N'Salario / 30 × días pendientes',ROUND(@Salario/30*@DiasVacaciones,0)),
  (5,N'Indemnización',@Salario+@Variable,@DiasInd,@Norma,ROUND((@Salario+@Variable)/30*@DiasInd,0)))x(Orden,Concepto,Base,Dias,Formula,Valor) WHERE Valor>0 ORDER BY Orden;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_ConsultarCondiciones TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarCondicion TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarConceptoBase TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_CompletarReglas2027 TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarAusencias TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_RegistrarAusencia TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AnularAusencia TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PropuestaPeriodo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarHistorial TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_SimularRetiro TO NmEjecutorProcesos;
