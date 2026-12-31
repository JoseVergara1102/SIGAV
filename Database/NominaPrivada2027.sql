-- Régimen privado: valores oficiales y cambios de la Ley 2646/2026.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS
 THROW 51000,N'La normativa solo se instala en la base de trabajo del proyecto.',1;
ALTER TABLE dbo.NmParametroAnual ALTER COLUMN Uvt decimal(18,4) NULL;
-- S: los descuentos se reparten en las dos quincenas. N: la primera se paga plena y la última del mes descuenta todo.
IF COL_LENGTH(N'dbo.NmParametroAnual',N'DescuentaAmbosPeriodos') IS NULL ALTER TABLE dbo.NmParametroAnual ADD DescuentaAmbosPeriodos nvarchar(1) NOT NULL CONSTRAINT DF_NmParametroAnual_DescuentaAmbos DEFAULT N'N' CONSTRAINT CK_NmParametroAnual_DescuentaAmbos CHECK(DescuentaAmbosPeriodos IN(N'S',N'N'));
IF OBJECT_ID(N'dbo.NmPerfilLegalEmpresa',N'U') IS NULL
 CREATE TABLE dbo.NmPerfilLegalEmpresa(EmpresaId int NOT NULL PRIMARY KEY REFERENCES dbo.NmEmpresa(Id),Regimen nvarchar(40) NOT NULL,Exonerado1141 bit NULL,Soporte nvarchar(1000) NULL,Version rowversion NOT NULL);
IF OBJECT_ID(N'dbo.NmSalarioVigencia',N'U') IS NULL
 CREATE TABLE dbo.NmSalarioVigencia(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Desde date NOT NULL,Salario decimal(18,4) NOT NULL CHECK(Salario>0),Fuente nvarchar(1000) NOT NULL,CONSTRAINT UQ_NmSalarioVigencia UNIQUE(ContratoId,Desde));
IF OBJECT_ID(N'dbo.NmDatoLegalPeriodo',N'U') IS NULL
 CREATE TABLE dbo.NmDatoLegalPeriodo(PeriodoId int NOT NULL REFERENCES dbo.NmPeriodo(Id),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),DiasTransporte decimal(8,4) NOT NULL CHECK(DiasTransporte BETWEEN 0 AND 31),DevengoMensual decimal(18,4) NOT NULL CHECK(DevengoMensual>=0),IbcMensual decimal(18,4) NOT NULL CHECK(IbcMensual>=0),BaseParafiscal decimal(18,4) NOT NULL CHECK(BaseParafiscal>=0),BaseParafiscalMensual decimal(18,4) NOT NULL CHECK(BaseParafiscalMensual>=0),Fuente nvarchar(1000) NOT NULL,BaseVersion binary(8) NOT NULL,Version rowversion NOT NULL,CONSTRAINT PK_NmDatoLegalPeriodo PRIMARY KEY(PeriodoId,ContratoId));
IF NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=2027)
 INSERT dbo.NmParametroAnual(Anio,SalarioMinimo,AuxilioTransporte,Uvt,SaludEmpleado,SaludEmpleador,PensionEmpleado,PensionEmpleador,Fuente)
 VALUES(2027,1927746,294254,55673,4,8.5,4,12,N'Decretos 1985 y 1986 del 23/12/2026; Ley 2646/2026 art.25: salud dependiente por tramos. UVT 2027: $55.673, Resolución DIAN 000045 del 23/12/2026, Diario Oficial 53.733 del 24/12/2026. Valor confirmado en publicaciones tributarias; verifica el texto oficial de la DIAN.');
-- Completa solo una vigencia que seguía pendiente; un valor ya registrado por el responsable no se cambia.
UPDATE dbo.NmParametroAnual SET Uvt=55673,Fuente=N'Decretos 1985 y 1986 del 23/12/2026; Ley 2646/2026 art.25: salud dependiente por tramos. UVT 2027: $55.673, Resolución DIAN 000045 del 23/12/2026, Diario Oficial 53.733 del 24/12/2026. Valor confirmado en publicaciones tributarias; verifica el texto oficial de la DIAN.' WHERE Anio=2027 AND Uvt IS NULL;
IF EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=2027 AND (SalarioMinimo<>1927746 OR AuxilioTransporte<>294254))
 THROW 51003,N'La vigencia 2027 tiene valores diferentes a los decretos oficiales. Revisa la parametrización antes de aplicar las reglas.',1;
INSERT dbo.NmPerfilLegalEmpresa(EmpresaId,Regimen)
 SELECT e.Id,N'Privado' FROM dbo.vw_Nm_Empresa e WHERE e.Activa=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmPerfilLegalEmpresa p WHERE p.EmpresaId=e.Id);
-- Columna sin uso: la nómina ya no se separa por modalidad. Se conserva por los datos existentes.
IF COL_LENGTH(N'dbo.NmPerfilLegalEmpresa',N'NominaOficialDesde') IS NULL ALTER TABLE dbo.NmPerfilLegalEmpresa ADD NominaOficialDesde date NULL;
IF COL_LENGTH(N'dbo.NmDatoLegalPeriodo',N'BaseArl') IS NULL ALTER TABLE dbo.NmDatoLegalPeriodo ADD BaseArl decimal(18,4) NULL,BaseVacaciones decimal(18,4) NULL;
-- Condiciones propias de cada contrato que cambian la cotización; sin registro se deducen del centro de trabajo.
IF OBJECT_ID(N'dbo.NmCondicionContrato',N'U') IS NULL
 CREATE TABLE dbo.NmCondicionContrato(ContratoId int NOT NULL PRIMARY KEY REFERENCES dbo.NmContrato(Id),CotizaPension bit NOT NULL,RiesgoArl tinyint NOT NULL CHECK(RiesgoArl BETWEEN 1 AND 5),AltoRiesgo bit NOT NULL,Fuente nvarchar(1000) NOT NULL,Version rowversion NOT NULL);
GO
CREATE OR ALTER VIEW dbo.vw_Nm_CondicionContrato AS
 SELECT c.Id ContratoId,ISNULL(k.CotizaPension,CONVERT(bit,1)) CotizaPension,COALESCE(k.RiesgoArl,CASE WHEN t.Nombre LIKE N'RIESGO V %' THEN 5 WHEN t.Nombre LIKE N'RIESGO IV %' THEN 4 WHEN t.Nombre LIKE N'RIESGO III %' THEN 3 WHEN t.Nombre LIKE N'RIESGO II %' THEN 2 WHEN t.Nombre LIKE N'RIESGO I %' THEN 1 END) RiesgoArl,ISNULL(k.AltoRiesgo,CONVERT(bit,0)) AltoRiesgo,k.Fuente,k.Version
 FROM dbo.NmContrato c LEFT JOIN dbo.NmCondicionContrato k ON k.ContratoId=c.Id LEFT JOIN dbo.NmCatalogo t ON t.Id=c.CentroTrabajoId;
GO
-- Tarifas iniciales por clase de riesgo (Decreto 1772 de 1994, compilado en el Decreto 1072 de 2015).
CREATE OR ALTER FUNCTION dbo.fn_Nm_TarifaArl(@Clase tinyint) RETURNS decimal(9,4)
AS
BEGIN
 RETURN CASE @Clase WHEN 1 THEN 0.522 WHEN 2 THEN 1.044 WHEN 3 THEN 2.436 WHEN 4 THEN 4.35 WHEN 5 THEN 6.96 END;
END;
GO
-- Un periodo no cambia si otro posterior del mismo mes ya ajustó sus valores.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ExigirMesAjustable @PeriodoId int
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM dbo.NmPeriodo p JOIN dbo.NmPeriodo q ON q.EmpresaId=p.EmpresaId AND q.Inicio>p.Inicio AND YEAR(q.Inicio)=YEAR(p.Inicio) AND MONTH(q.Inicio)=MONTH(p.Inicio) JOIN dbo.NmLiquidacion l ON l.PeriodoId=q.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmDatoLegalPeriodo a ON a.PeriodoId=p.Id JOIN dbo.NmDatoLegalPeriodo n ON n.PeriodoId=q.Id AND n.ContratoId=a.ContratoId WHERE p.Id=@PeriodoId AND (a.IbcMensual<>n.IbcMensual OR a.DevengoMensual<>n.DevengoMensual OR a.BaseParafiscalMensual<>n.BaseParafiscalMensual))
  THROW 51007,N'Un periodo posterior del mes ya ajustó estos valores. Reversa primero ese periodo.',1;
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_SaludDependiente2027(@IbcPeriodo decimal(18,4),@IbcMes decimal(18,4),@Minimo decimal(18,4)) RETURNS decimal(18,2)
AS
BEGIN
 IF @Minimo IS NULL OR @Minimo<=0 OR @IbcPeriodo IS NULL OR @IbcMes IS NULL OR @IbcMes<@IbcPeriodo OR @IbcPeriodo<0 RETURN NULL;
 DECLARE @Factor decimal(9,6)=CASE WHEN @IbcMes<=3*@Minimo THEN 0.04 WHEN @IbcMes<=4*@Minimo THEN 0.045 WHEN @IbcMes<=10*@Minimo THEN 0.055 WHEN @IbcMes<=20*@Minimo THEN 0.06 ELSE 0.065 END;
 RETURN ROUND(@IbcPeriodo*@Factor,0);
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_Patronal2027(@BasePeriodo decimal(18,4),@BaseMes decimal(18,4),@DevengoMes decimal(18,4),@Minimo decimal(18,4),@Exonerado bit,@Aporte nvarchar(10)) RETURNS decimal(18,2)
AS
BEGIN
 IF @Minimo IS NULL OR @Minimo<=0 OR @BasePeriodo IS NULL OR @BaseMes IS NULL OR @BaseMes<@BasePeriodo OR @BasePeriodo<0 OR @Exonerado IS NULL OR @DevengoMes IS NULL OR @DevengoMes<0 OR @Aporte IS NULL OR @Aporte NOT IN(N'Salud',N'ICBF',N'SENA') RETURN NULL;
 IF @Exonerado=0 RETURN ROUND(@BasePeriodo*CASE @Aporte WHEN N'Salud' THEN 0.085 WHEN N'ICBF' THEN 0.03 ELSE 0.02 END,0);
 IF @DevengoMes<=3*@Minimo OR @BaseMes<=3*@Minimo RETURN 0;
 RETURN ROUND(@BasePeriodo*(@BaseMes-3*@Minimo)/NULLIF(@BaseMes,0)*CASE @Aporte WHEN N'Salud' THEN 0.15 WHEN N'ICBF' THEN 0.05 ELSE 0.03 END,0);
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_AuxilioTransporte2027(@Dias decimal(8,4),@DevengoMes decimal(18,4),@Minimo decimal(18,4),@Auxilio decimal(18,4)) RETURNS decimal(18,2)
AS
BEGIN
 IF @Dias IS NULL OR @Dias<0 OR @Dias>30 OR @DevengoMes IS NULL OR @DevengoMes<0 OR @Minimo IS NULL OR @Minimo<=0 OR @Auxilio IS NULL OR @Auxilio<0 RETURN NULL;
 RETURN CASE WHEN @DevengoMes<=2*@Minimo THEN ROUND(@Auxilio*@Dias/30,0) ELSE 0 END;
END;
GO
-- Artículo 383 ET modificado por la Ley 2646/2026: base ya depurada, expresada en UVT.
-- No aplica deducciones ni exenciones personales por presunción.
CREATE OR ALTER FUNCTION dbo.fn_Nm_RetencionUvt2027(@BaseUvt decimal(18,6)) RETURNS decimal(18,6)
AS
BEGIN
 IF @BaseUvt IS NULL OR @BaseUvt<0 RETURN NULL;
 RETURN CASE WHEN @BaseUvt<=65 THEN 0 WHEN @BaseUvt<=95 THEN (@BaseUvt-65)*0.09 WHEN @BaseUvt<=150 THEN (@BaseUvt-95)*0.19+3 WHEN @BaseUvt<=360 THEN (@BaseUvt-150)*0.28+13 WHEN @BaseUvt<=640 THEN (@BaseUvt-360)*0.33+72 WHEN @BaseUvt<=945 THEN (@BaseUvt-640)*0.35+164 WHEN @BaseUvt<=2300 THEN (@BaseUvt-945)*0.37+271 ELSE (@BaseUvt-2300)*0.39+772 END;
END;
GO
-- Fórmulas por vigencia. Hasta 2026: salud 4 % para todos, exoneración patronal por debajo de 10 mínimos y tabla anterior del artículo 383 ET.
CREATE OR ALTER FUNCTION dbo.fn_Nm_SaludDependiente(@Anio int,@IbcPeriodo decimal(18,4),@IbcMes decimal(18,4),@Minimo decimal(18,4)) RETURNS decimal(18,2)
AS
BEGIN
 IF @Anio>=2027 RETURN dbo.fn_Nm_SaludDependiente2027(@IbcPeriodo,@IbcMes,@Minimo);
 IF @IbcPeriodo IS NULL OR @IbcPeriodo<0 OR @IbcMes IS NULL OR @IbcMes<@IbcPeriodo RETURN NULL;
 RETURN ROUND(@IbcPeriodo*0.04,0);
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_Patronal(@Anio int,@BasePeriodo decimal(18,4),@BaseMes decimal(18,4),@DevengoMes decimal(18,4),@Minimo decimal(18,4),@Exonerado bit,@Aporte nvarchar(10)) RETURNS decimal(18,2)
AS
BEGIN
 IF @Anio>=2027 RETURN dbo.fn_Nm_Patronal2027(@BasePeriodo,@BaseMes,@DevengoMes,@Minimo,@Exonerado,@Aporte);
 IF @Minimo IS NULL OR @Minimo<=0 OR @BasePeriodo IS NULL OR @BasePeriodo<0 OR @Exonerado IS NULL OR @DevengoMes IS NULL OR @DevengoMes<0 OR @Aporte IS NULL OR @Aporte NOT IN(N'Salud',N'ICBF',N'SENA') RETURN NULL;
 IF @Exonerado=1 AND @DevengoMes<10*@Minimo RETURN 0;
 RETURN ROUND(@BasePeriodo*CASE @Aporte WHEN N'Salud' THEN 0.085 WHEN N'ICBF' THEN 0.03 ELSE 0.02 END,0);
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_RetencionUvt(@Anio int,@BaseUvt decimal(18,6)) RETURNS decimal(18,6)
AS
BEGIN
 IF @Anio>=2027 RETURN dbo.fn_Nm_RetencionUvt2027(@BaseUvt);
 IF @BaseUvt IS NULL OR @BaseUvt<0 RETURN NULL;
 RETURN CASE WHEN @BaseUvt<=95 THEN 0 WHEN @BaseUvt<=150 THEN (@BaseUvt-95)*0.19 WHEN @BaseUvt<=360 THEN (@BaseUvt-150)*0.28+10 WHEN @BaseUvt<=640 THEN (@BaseUvt-360)*0.33+69 WHEN @BaseUvt<=945 THEN (@BaseUvt-640)*0.35+162 WHEN @BaseUvt<=2300 THEN (@BaseUvt-945)*0.37+268 ELSE (@BaseUvt-2300)*0.39+770 END;
END;
GO
-- Prestaciones sociales, indemnizaciones y reintegros pagados en el mes: no cuentan para el tope de dos mínimos del auxilio de transporte.
CREATE OR ALTER FUNCTION dbo.fn_Nm_PrestacionesPagadasMes(@ContratoId int,@Inicio date) RETURNS decimal(18,4)
AS
BEGIN
 RETURN ISNULL((SELECT SUM(n.Valor) FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId JOIN dbo.NmConcepto c ON c.Id=n.ConceptoId WHERE n.ContratoId=@ContratoId AND p.Inicio>=DATEFROMPARTS(YEAR(@Inicio),MONTH(@Inicio),1) AND p.Inicio<=@Inicio AND c.Codigo IN(N'DV26',N'DV27',N'DV28',N'DV29',N'DV30',N'DV32',N'DV40',N'DV47',N'DV61')),0);
END;
GO
-- Valor de unos días dentro del mes: el acumulado redondeado menos el acumulado anterior. Así la suma de las quincenas da exactamente el valor mensual.
CREATE OR ALTER FUNCTION dbo.fn_Nm_ValorDias(@Valor decimal(18,4),@Previos decimal(8,4),@Dias decimal(8,4),@Factor decimal(18,6),@Divisor decimal(18,6)) RETURNS decimal(18,2)
AS
BEGIN
 RETURN ROUND(@Valor*(@Previos+@Dias)*@Factor/@Divisor,0)-ROUND(@Valor*@Previos*@Factor/@Divisor,0);
END;
GO
-- Días de sueldo de los periodos anteriores del mismo mes, solo los que se pagaron con el mismo salario.
CREATE OR ALTER FUNCTION dbo.fn_Nm_DiasPreviosMes(@ContratoId int,@PeriodoId int) RETURNS decimal(8,4)
AS
BEGIN
 RETURN ISNULL((SELECT SUM(b.DiasSalario) FROM dbo.NmPeriodo p JOIN dbo.NmPeriodo q ON q.EmpresaId=p.EmpresaId AND YEAR(q.Inicio)=YEAR(p.Inicio) AND MONTH(q.Inicio)=MONTH(p.Inicio) AND q.Inicio<p.Inicio JOIN dbo.NmBasePeriodo b ON b.PeriodoId=q.Id AND b.ContratoId=@ContratoId
 WHERE p.Id=@PeriodoId AND NOT EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=@ContratoId AND s.Desde>q.Inicio AND s.Desde<=p.Inicio)),0);
END;
GO
-- Jornada completa (Ley 2101 de 2021): 220 horas al mes hasta el 14/07/2026 y 210 desde el 15/07/2026.
CREATE OR ALTER FUNCTION dbo.fn_Nm_HorasMes(@Horas decimal(18,4),@Inicio date) RETURNS decimal(18,4)
AS
BEGIN
 RETURN CASE WHEN @Horas=210 AND @Inicio<'20260715' THEN 220 ELSE @Horas END;
END;
GO
CREATE OR ALTER TRIGGER dbo.tr_NmSalarioVigencia_Integridad ON dbo.NmSalarioVigencia AFTER INSERT,UPDATE,DELETE
AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM (SELECT ContratoId,Desde FROM inserted UNION SELECT ContratoId,Desde FROM deleted)s JOIN dbo.NmLiquidacionEmpleado e ON e.ContratoId=s.ContratoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.Fin>=s.Desde)
 THROW 51007,N'La condición salarial alcanza resultados históricos. Revisa la vigencia sin modificar periodos ya calculados.',1;
 UPDATE c SET Salario=c.Salario FROM dbo.NmContrato c WHERE c.Id IN(SELECT ContratoId FROM inserted UNION SELECT ContratoId FROM deleted);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PerfilLegal @UsuarioId int,@EmpresaId int,@Exonerado bit,@Soporte nvarchar(1000),@Version binary(8)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.parametros',N'Editar';
 IF @Exonerado IS NULL OR ISNULL(LTRIM(RTRIM(@Soporte)),N'')=N'' THROW 51003,N'Define la calidad tributaria y su soporte antes de aplicar exoneraciones.',1;
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@EmpresaId AND YEAR(p.Inicio)>=2026 AND l.Estado NOT IN(N'Reversada',N'Sustituida')) BEGIN ROLLBACK;THROW 51007,N'El perfil tiene resultados vigentes. Deben revisarse antes de modificar el tratamiento.',1;END;
 UPDATE dbo.NmPerfilLegalEmpresa SET Exonerado1141=@Exonerado,Soporte=LTRIM(RTRIM(@Soporte)) WHERE EmpresaId=@EmpresaId AND Version=@Version;
 IF @@ROWCOUNT<>1 BEGIN ROLLBACK;THROW 51005,N'El perfil cambió. Recarga la configuración.',1;END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPerfilLegalEmpresa',@EmpresaId,N'Configurar',(SELECT p.* FROM dbo.NmPerfilLegalEmpresa p WHERE p.EmpresaId=@EmpresaId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Soporte;
 COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_DatoLegalPeriodo @UsuarioId int,@PeriodoId int,@ContratoId int,@DiasTransporte decimal(8,4),@DevengoMensual decimal(18,4),@IbcMensual decimal(18,4),@BaseParafiscal decimal(18,4),@BaseParafiscalMensual decimal(18,4),@Fuente nvarchar(1000),@Version binary(8)=NULL,@BaseVersion binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SELECT @DevengoMensual=ROUND(@DevengoMensual,0),@IbcMensual=ROUND(@IbcMensual,0),@BaseParafiscal=ROUND(@BaseParafiscal,0),@BaseParafiscalMensual=ROUND(@BaseParafiscalMensual,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases',N'Editar';
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.Id=@PeriodoId AND b.ContratoId=@ContratoId AND b.Version=@BaseVersion AND p.Estado=N'Abierto' AND YEAR(p.Inicio) IN(2026,2027) AND @DiasTransporte BETWEEN 0 AND b.DiasSalario AND @DiasTransporte<=30 AND @IbcMensual>=b.IBC AND @BaseParafiscalMensual>=@BaseParafiscal AND @DevengoMensual>=0 AND @BaseParafiscal>=0 AND NULLIF(LTRIM(RTRIM(@Fuente)),N'') IS NOT NULL) THROW 51003,N'Revisa el periodo abierto, los días de transporte y las bases mensuales. Recarga la consulta si los días y bases del contrato cambiaron.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmDatoLegalPeriodo WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId)
 BEGIN
  UPDATE dbo.NmDatoLegalPeriodo SET DiasTransporte=@DiasTransporte,DevengoMensual=@DevengoMensual,IbcMensual=@IbcMensual,BaseParafiscal=@BaseParafiscal,BaseParafiscalMensual=@BaseParafiscalMensual,Fuente=@Fuente,BaseVersion=@BaseVersion,BaseArl=CASE WHEN BaseVersion=@BaseVersion THEN BaseArl END,BaseVacaciones=CASE WHEN BaseVersion=@BaseVersion THEN BaseVacaciones END WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId AND Version=@Version;
  IF @@ROWCOUNT<>1 THROW 51005,N'Los datos legales cambiaron; recarga antes de guardar.',1;
 END
 ELSE
 BEGIN
  IF @Version IS NOT NULL THROW 51005,N'El registro cambió o no existe.',1;
  INSERT dbo.NmDatoLegalPeriodo(PeriodoId,ContratoId,DiasTransporte,DevengoMensual,IbcMensual,BaseParafiscal,BaseParafiscalMensual,Fuente,BaseVersion) VALUES(@PeriodoId,@ContratoId,@DiasTransporte,@DevengoMensual,@IbcMensual,@BaseParafiscal,@BaseParafiscalMensual,@Fuente,@BaseVersion);
 END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmDatoLegalPeriodo',@ContratoId,N'Revisar',(SELECT d.* FROM dbo.NmDatoLegalPeriodo d WHERE d.PeriodoId=@PeriodoId AND d.ContratoId=@ContratoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Fuente;
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarLegalPeriodo @UsuarioId int,@PeriodoId int,@ContratoId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases';
 SELECT p.Codigo Periodo,p.Estado,e.Nombres+N' '+e.Apellidos Colaborador,c.Numero Contrato,b.DiasSalario,b.IBC,b.BasePrestaciones,
 d.DiasTransporte,d.DevengoMensual,d.IbcMensual,d.BaseParafiscal,d.BaseParafiscalMensual,d.Fuente,d.Version,b.Version BaseVersion,
 COALESCE(s.Salario,c.Salario) SalarioVigente
 FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId JOIN dbo.NmContrato c ON c.Id=b.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId
 LEFT JOIN dbo.NmDatoLegalPeriodo d ON d.PeriodoId=p.Id AND d.ContratoId=c.Id
 OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=p.Inicio ORDER BY Desde DESC)s
 WHERE b.PeriodoId=@PeriodoId AND b.ContratoId=@ContratoId AND YEAR(p.Inicio) IN(2026,2027);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarRetencion2027 @UsuarioId int,@BaseMensual decimal(18,4)
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.parametros';
 IF @BaseMensual IS NULL OR @BaseMensual<0 THROW 51003,N'Ingresa una base gravable mensual depurada y revisada.',1;
 DECLARE @Uvt decimal(18,4)=(SELECT Uvt FROM dbo.NmParametroAnual WHERE Anio=2027);
 IF @Uvt IS NULL OR @Uvt<=0 THROW 51021,N'La UVT oficial de 2027 está pendiente. No se utiliza la cifra del proyecto DIAN para liquidar retenciones.',1;
 DECLARE @Pesos decimal(18,4)=dbo.fn_Nm_RetencionUvt2027(@BaseMensual/@Uvt)*@Uvt;
 SELECT @BaseMensual BaseMensual,@Uvt Uvt,dbo.fn_Nm_RetencionUvt2027(@BaseMensual/@Uvt) RetencionUvt,ROUND(@Pesos,CASE WHEN @Pesos<=100 THEN 0 WHEN @Pesos<=10000 THEN -2 ELSE -3 END) RetencionPesos;
END;
GO
-- Las nuevas fórmulas son métodos explícitos. Los años previos conservan sus reglas.
IF OBJECT_ID(N'dbo.NmReglaCalculo',N'U') IS NOT NULL
BEGIN
 IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_NmRegla_Metodo') ALTER TABLE dbo.NmReglaCalculo DROP CONSTRAINT CK_NmRegla_Metodo;
 ALTER TABLE dbo.NmReglaCalculo ADD CONSTRAINT CK_NmRegla_Metodo CHECK(Metodo IN(N'Salario',N'Horas',N'Fijo',N'Novedad',N'PorcentajeSalario',N'PorcentajeDevengado',N'PorcentajeIBC',N'PorcentajePrestaciones',N'SaludEmpleado2027',N'AuxilioTransporte2027',N'SaludPatronal2027',N'Icbf2027',N'Sena2027',N'Pension2027',N'Arl2027',N'Caja2027',N'Vacaciones2027',N'SaludEmpleado2026',N'AuxilioTransporte2026',N'SaludPatronal2026',N'Icbf2026',N'Sena2026',N'Pension2026',N'Arl2026',N'Caja2026',N'Vacaciones2026'));
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarNormativa @UsuarioId int,@EmpresaId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.parametros';
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT p.*,e.Nombre FROM dbo.NmPerfilLegalEmpresa p JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE p.EmpresaId=@EmpresaId;
 SELECT * FROM dbo.NmParametroAnual WHERE Anio=2027;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Colaborador,c.TipoSalario,c.Salario SalarioActual,COALESCE(s.Salario,c.Salario) Salario2027,
 CASE WHEN c.TipoSalario=N'Integral' AND COALESCE(s.Salario,c.Salario)<13*p.SalarioMinimo THEN N'Revisar salario integral y clasificación' WHEN c.TipoSalario=N'Ordinario' AND c.HorasMes=210 AND COALESCE(s.Salario,c.Salario)<p.SalarioMinimo THEN N'Ajuste mínimo pendiente' ELSE N'Conservado' END Revision
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId CROSS JOIN dbo.NmParametroAnual p OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<='20270101' ORDER BY Desde DESC)s
 WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND p.Anio=2027 ORDER BY e.Apellidos,e.Nombres;
 SELECT r.Id,c.Codigo,c.Nombre,c.Naturaleza,r.Desde,r.Hasta,r.Metodo,r.Factor,r.Divisor,r.Fuente FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId=@EmpresaId AND r.Desde<='20271231' AND (r.Hasta IS NULL OR r.Hasta>='20270101') AND r.Activa=1 ORDER BY c.Codigo;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AplicarPrivada2027 @UsuarioId int,@EmpresaId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.reglas',N'Crear';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId=@EmpresaId AND Regimen=N'Privado') THROW 51003,N'La empresa requiere un perfil de régimen privado.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=2027 AND SalarioMinimo=1927746 AND AuxilioTransporte=294254) THROW 51003,N'Verifica los parámetros oficiales de 2027.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@EmpresaId AND YEAR(p.Inicio)=2027) THROW 51007,N'Ya hay resultados de 2027. La configuración requiere revisar sus vigencias y resultados.',1;
 DECLARE @Mapa TABLE(Codigo nvarchar(30),Nombre nvarchar(150),Naturaleza nvarchar(20),Metodo nvarchar(40),Factor decimal(18,6),Divisor decimal(18,6));
 INSERT @Mapa VALUES(N'DV01',N'Sueldo Básico',N'Devengo',N'Salario',1,30),(N'DV03',N'Subsidio De Transporte',N'Devengo',N'AuxilioTransporte2027',1,30),(N'DX02',N'Salud',N'Deduccion',N'SaludEmpleado2027',1,1),(N'DX03',N'Pensión',N'Deduccion',N'Pension2027',4,1),(N'DX01',N'Retención En La Fuente',N'Deduccion',N'Novedad',1,1),(N'DX05',N'Solidaridad',N'Deduccion',N'Novedad',1,1),(N'AP-SALUD',N'Salud a cargo del empleador',N'Aporte',N'SaludPatronal2027',1,1),(N'AP-ICBF',N'ICBF a cargo del empleador',N'Aporte',N'Icbf2027',1,1),(N'AP-SENA',N'SENA a cargo del empleador',N'Aporte',N'Sena2027',1,1),(N'AP-PENSION',N'Pensión a cargo del empleador',N'Aporte',N'Pension2027',12,1);
 IF EXISTS(SELECT 1 FROM @Mapa m JOIN dbo.NmConcepto c ON c.Codigo=m.Codigo WHERE c.Naturaleza<>m.Naturaleza OR c.Activo=0) THROW 51003,N'Un concepto base está inactivo o tiene otra naturaleza. Revisa su clasificación.',1;
 INSERT dbo.NmConcepto(Codigo,Nombre,Naturaleza,Unidad,Salarial,BaseSeguridadSocial,BasePrestaciones,Descripcion,Activo)
 SELECT m.Codigo,m.Nombre,m.Naturaleza,N'Valor',CASE WHEN m.Codigo=N'DV01' THEN 1 ELSE 0 END,CASE WHEN m.Codigo=N'DV01' THEN 1 ELSE 0 END,CASE WHEN m.Codigo IN(N'DV01',N'DV03') THEN 1 ELSE 0 END,N'Régimen privado 2027: norma y base revisada por periodo.',1 FROM @Mapa m WHERE NOT EXISTS(SELECT 1 FROM dbo.NmConcepto c WHERE c.Codigo=m.Codigo);
  -- La pensión pasa de porcentaje directo a método por condición del contrato, solo en reglas sin resultados.
 UPDATE r SET Metodo=N'Pension2027' FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId=@EmpresaId AND r.Activa=1 AND r.Desde='20270101' AND r.Hasta='20271231' AND r.Metodo=N'PorcentajeIBC' AND ((c.Codigo=N'DX03' AND r.Factor=4) OR (c.Codigo=N'AP-PENSION' AND r.Factor=12)) AND NOT EXISTS(SELECT 1 FROM dbo.NmLiquidacionLinea l WHERE l.ReglaId=r.Id);
 IF EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId JOIN @Mapa m ON m.Codigo=c.Codigo WHERE r.EmpresaId=@EmpresaId AND r.Activa=1 AND r.Desde<='20271231' AND (r.Hasta IS NULL OR r.Hasta>='20270101') AND (r.Desde<>'20270101' OR r.Hasta IS NULL OR r.Hasta<>'20271231' OR r.Metodo<>m.Metodo OR r.Factor<>m.Factor OR r.Divisor<>m.Divisor)) THROW 51008,N'Una regla existente se cruza con la configuración de 2027; no se reemplazó.',1;
 INSERT dbo.NmReglaCalculo(EmpresaId,ConceptoId,Desde,Hasta,Metodo,Factor,Divisor,Fuente,Activa)
 SELECT @EmpresaId,c.Id,'20270101','20271231',m.Metodo,m.Factor,m.Divisor,N'Decretos 1985 y 1986/2026; Ley 2646/2026 arts.23,25 y 53. Pensión ordinaria 4%/12%. Retención y solidaridad: valor revisado mediante novedad, sin presumir depuración ni transición pensional.',1 FROM @Mapa m JOIN dbo.NmConcepto c ON c.Codigo=m.Codigo WHERE NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.ConceptoId=c.Id AND r.Desde='20270101' AND r.Activa=1);
 INSERT dbo.NmSalarioVigencia(ContratoId,Desde,Salario,Fuente)
 SELECT c.Id,'20270101',p.SalarioMinimo,N'Decreto 1985 del 23/12/2026: ajuste del mínimo desde 01/01/2027. Conserva salario contractual histórico y salarios superiores.' FROM dbo.NmContrato c CROSS JOIN dbo.NmParametroAnual p WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND c.TipoSalario=N'Ordinario' AND c.HorasMes=210 AND c.Salario<p.SalarioMinimo AND c.Inicio<='20270101' AND (c.Fin IS NULL OR c.Fin>='20270101') AND p.Anio=2027 AND NOT EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<='20270101');
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPerfilLegalEmpresa',@EmpresaId,N'Aplicar2027',(SELECT s.* FROM dbo.NmSalarioVigencia s JOIN dbo.NmContrato c ON c.Id=s.ContratoId WHERE c.EmpresaId=@EmpresaId FOR JSON PATH),N'Configuración por vigencia de reglas y mínimos 2027; el histórico contractual se conserva.';
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PerfilLegal TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_DatoLegalPeriodo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarNormativa TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AplicarPrivada2027 TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarLegalPeriodo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarRetencion2027 TO NmEjecutorProcesos;
