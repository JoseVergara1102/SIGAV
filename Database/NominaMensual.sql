-- Consulta mensual de pagos y preparación por lotes sobre el motor existente.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS OR CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) LIKE N'%SRVCCVC%'
 THROW 51000,N'Este proceso pertenece exclusivamente a la base de trabajo de Nómina.',1;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarMes @UsuarioId int,@EmpresaId int,@Anio int,@Mes int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona un mes y una vigencia válidos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId) THROW 51004,N'Empresa no encontrada.',1;
 DECLARE @Desde date=DATEFROMPARTS(@Anio,@Mes,1),@Hasta date=DATEADD(month,1,DATEFROMPARTS(@Anio,@Mes,1));
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 OR Id=@EmpresaId ORDER BY Nombre;
 SELECT p.*,l.Id LiquidacionId,l.Estado EstadoLiquidacion,l.Neto,l.Devengos,l.Deducciones,l.Aportes,l.Provisiones,l.Secuencia,
 CONVERT(bit,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=p.EmpresaId AND r.Activa=1 AND r.Metodo LIKE N'%2027' AND r.Desde<=p.Inicio AND (r.Hasta IS NULL OR r.Hasta>=p.Fin)) THEN 1 ELSE 0 END) RequiereLegal,
 CONVERT(bit,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmPerfilLegalEmpresa q WHERE q.EmpresaId=p.EmpresaId AND q.Exonerado1141 IS NOT NULL) AND EXISTS(SELECT 1 FROM dbo.NmParametroAnual a WHERE a.Anio=YEAR(p.Inicio) AND a.Uvt>0) THEN 1 ELSE 0 END) ConfigLegal,
 (SELECT COUNT(*) FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmBasePeriodo b ON b.PeriodoId=d.PeriodoId AND b.ContratoId=d.ContratoId AND b.Version=d.BaseVersion WHERE d.PeriodoId=p.Id) RevisionesLegales,
 (SELECT COUNT(*) FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=p.EmpresaId AND c.Periodicidad=p.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(p.GrupoId,0) AND c.Activo=1 AND e.Activo=1 AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio)) Contratos,
 (SELECT COUNT(*) FROM dbo.NmBasePeriodo b JOIN dbo.NmContrato c ON c.Id=b.ContratoId JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE b.PeriodoId=p.Id AND c.EmpresaId=p.EmpresaId AND c.Periodicidad=p.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(p.GrupoId,0) AND c.Activo=1 AND e.Activo=1 AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio)) Bases,
 (SELECT COUNT(*) FROM dbo.NmNovedad n WHERE n.PeriodoId=p.Id) Novedades,
 (SELECT COUNT(*) FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1 WHERE r.EmpresaId=p.EmpresaId AND r.Activa=1 AND r.Desde<=p.Inicio AND (r.Hasta IS NULL OR r.Hasta>=p.Fin) AND r.Metodo=N'Salario') ReglasSalario,
 (SELECT COUNT(*) FROM dbo.NmNovedad n WHERE n.PeriodoId=p.Id AND NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1 WHERE r.EmpresaId=p.EmpresaId AND r.Activa=1 AND r.Desde<=p.Inicio AND (r.Hasta IS NULL OR r.Hasta>=p.Fin) AND r.ConceptoId=n.ConceptoId AND r.Metodo IN(N'Novedad',N'Horas'))) NovedadesSinRegla
 INTO #Periodos FROM dbo.NmPeriodo p OUTER APPLY(SELECT TOP(1) * FROM dbo.NmLiquidacion x WHERE x.PeriodoId=p.Id AND x.Estado NOT IN(N'Reversada',N'Sustituida') ORDER BY x.Secuencia DESC)x
 OUTER APPLY(SELECT x.Id,x.Estado,x.Neto,x.Devengos,x.Deducciones,x.Aportes,x.Provisiones,x.Secuencia)l
 WHERE p.EmpresaId=@EmpresaId AND p.Pago>=@Desde AND p.Pago<@Hasta;
 SELECT * FROM #Periodos ORDER BY Inicio,Id;
 SELECT e.EmpleadoId,MAX(e.Identificacion) Identificacion,MAX(e.Nombre) Nombre,COUNT(DISTINCT e.ContratoId) Contratos,COUNT(DISTINCT p.Id) Periodos,
 SUM(e.Devengos) Devengos,SUM(e.Deducciones) Deducciones,SUM(e.Aportes) Aportes,SUM(e.Provisiones) Provisiones,SUM(e.Neto) Neto,
 SUM(CASE WHEN p.EstadoLiquidacion IN(N'Aprobada',N'Cerrada') THEN e.Neto ELSE 0 END) NetoAprobado
 FROM #Periodos p JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=p.LiquidacionId GROUP BY e.EmpleadoId ORDER BY Nombre,e.EmpleadoId;
 SELECT d.Codigo,d.Nombre,d.Naturaleza,SUM(d.Valor) Valor FROM #Periodos p JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=p.LiquidacionId JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id GROUP BY d.Codigo,d.Nombre,d.Naturaleza ORDER BY d.Naturaleza,d.Codigo;
 ;WITH Grupos AS(SELECT DISTINCT c.Periodicidad,c.GrupoId FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND e.Activo=1 AND c.Inicio<@Hasta AND (c.Fin IS NULL OR c.Fin>=@Desde)),
 Ventanas AS(SELECT g.Periodicidad,g.GrupoId,CASE WHEN s.n=2 THEN DATEADD(day,15,@Desde) ELSE @Desde END Inicio,CASE WHEN g.Periodicidad=N'Quincenal' AND s.n=1 THEN DATEADD(day,14,@Desde) ELSE EOMONTH(@Desde) END Fin FROM Grupos g CROSS JOIN(VALUES(1),(2))s(n) WHERE g.Periodicidad=N'Quincenal' OR (g.Periodicidad=N'Mensual' AND s.n=1))
 SELECT COUNT(*) ContratosActivos,COUNT(DISTINCT c.EmpleadoId) Colaboradores,
 (SELECT COUNT(*) FROM Ventanas v WHERE EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND e.Activo=1 AND c.Periodicidad=v.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(v.GrupoId,0) AND c.Inicio<=v.Fin AND (c.Fin IS NULL OR c.Fin>=v.Inicio)) AND NOT EXISTS(SELECT 1 FROM #Periodos p WHERE p.Periodicidad=v.Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(v.GrupoId,0) AND p.Inicio<=v.Inicio AND p.Fin>=v.Fin)) PeriodosSinCrear
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND e.Activo=1 AND c.Inicio<@Hasta AND (c.Fin IS NULL OR c.Fin>=@Desde);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PrepararPeriodo @UsuarioId int,@PeriodoId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id=@PeriodoId) THROW 51004,N'Periodo no encontrado.',1;
 SELECT p.*,e.Nombre Empresa FROM dbo.NmPeriodo p JOIN dbo.vw_Nm_Empresa e ON e.Id=p.EmpresaId WHERE p.Id=@PeriodoId;
 SELECT c.Id ContratoId,c.Numero,e.Nombres+N' '+e.Apellidos Nombre,e.Identificacion,COALESCE(s.Salario,c.Salario) Salario,c.HorasMes,
 CONVERT(varchar(18),CONVERT(varbinary(8),c.Version),1) ContratoVersion,ISNULL(b.Id,0) Id,CONVERT(varchar(18),CONVERT(varbinary(8),b.Version),1) BaseVersion,b.Fuente,
 COALESCE(b.DiasSalario,CONVERT(decimal(8,4),d.Dias)) DiasSalario,
 COALESCE(b.IBC,ROUND(COALESCE(s.Salario,c.Salario)/30*d.Dias,4)) IBC,COALESCE(b.BasePrestaciones,ROUND(COALESCE(s.Salario,c.Salario)/30*d.Dias,4)) BasePrestaciones,
 (SELECT COUNT(*) FROM dbo.NmNovedad n WHERE n.PeriodoId=p.Id AND n.ContratoId=c.Id) Novedades
 FROM dbo.NmPeriodo p JOIN dbo.NmContrato c ON c.EmpresaId=p.EmpresaId AND c.Periodicidad=p.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(p.GrupoId,0)
 JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId LEFT JOIN dbo.NmBasePeriodo b ON b.PeriodoId=p.Id AND b.ContratoId=c.Id
 OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=p.Inicio ORDER BY s.Desde DESC)s
 CROSS APPLY(SELECT CASE WHEN c.Inicio>p.Inicio THEN c.Inicio ELSE p.Inicio END Inicio,CASE WHEN c.Fin<p.Fin THEN c.Fin ELSE p.Fin END Fin)vig
 CROSS APPLY(SELECT CASE WHEN DATEDIFF(month,vig.Inicio,vig.Fin)*30+CASE WHEN DAY(vig.Fin)=DAY(EOMONTH(vig.Fin)) OR DAY(vig.Fin)>30 THEN 30 ELSE DAY(vig.Fin) END-CASE WHEN DAY(vig.Inicio)>30 THEN 30 ELSE DAY(vig.Inicio) END+1>31 THEN 31 ELSE DATEDIFF(month,vig.Inicio,vig.Fin)*30+CASE WHEN DAY(vig.Fin)=DAY(EOMONTH(vig.Fin)) OR DAY(vig.Fin)>30 THEN 30 ELSE DAY(vig.Fin) END-CASE WHEN DAY(vig.Inicio)>30 THEN 30 ELSE DAY(vig.Inicio) END+1 END Dias)d
 WHERE p.Id=@PeriodoId AND c.Activo=1 AND e.Activo=1 AND c.Inicio<=p.Fin AND (c.Fin IS NULL OR c.Fin>=p.Inicio)
 ORDER BY e.Apellidos,e.Nombres,c.Numero;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarBasesLote @UsuarioId int,@PeriodoId int,@Version binary(8),@Filas nvarchar(max),@Fuente nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.bases',N'Crear';
 IF ISJSON(@Filas)<>1 OR ISNULL(LTRIM(RTRIM(@Fuente)),N'')=N'' THROW 51003,N'Registra las bases y el criterio de revisión.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId AND Version=@Version AND Estado=N'Abierto') THROW 51005,N'El periodo cambió o su captura no está abierta. Recarga la preparación.',1;
 SELECT * INTO #Filas FROM OPENJSON(@Filas) WITH(Id int,ContratoId int,ContratoVersion varchar(18),BaseVersion varchar(18),DiasSalario decimal(8,4),IBC decimal(18,4),BasePrestaciones decimal(18,4));
 IF NOT EXISTS(SELECT 1 FROM #Filas) OR (SELECT COUNT(*) FROM #Filas)>2000 OR EXISTS(SELECT ContratoId FROM #Filas GROUP BY ContratoId HAVING COUNT(*)<>1) THROW 51003,N'El lote debe contener contratos únicos y al menos una fila.',1;
 IF EXISTS(SELECT 1 FROM #Filas f LEFT JOIN dbo.NmContrato c WITH(UPDLOCK,HOLDLOCK) ON c.Id=f.ContratoId WHERE c.Id IS NULL OR TRY_CONVERT(binary(8),f.ContratoVersion,1) IS NULL OR c.Version<>TRY_CONVERT(binary(8),f.ContratoVersion,1)) THROW 51005,N'Un contrato cambió desde la consulta. Recarga la preparación antes de guardar.',1;
 IF EXISTS(SELECT 1 FROM #Filas f LEFT JOIN dbo.NmBasePeriodo b ON b.PeriodoId=@PeriodoId AND b.ContratoId=f.ContratoId WHERE (ISNULL(f.Id,0)=0 AND b.Id IS NOT NULL) OR (ISNULL(f.Id,0)<>0 AND (b.Id IS NULL OR b.Id<>f.Id OR TRY_CONVERT(binary(8),f.BaseVersion,1) IS NULL OR b.Version<>TRY_CONVERT(binary(8),f.BaseVersion,1)))) THROW 51005,N'Una base cambió desde la consulta. Recarga la preparación antes de guardar.',1;
 DECLARE @Id int,@ContratoId int,@BaseVersion binary(8),@Dias decimal(8,4),@IBC decimal(18,4),@Prestaciones decimal(18,4);
 DECLARE filas CURSOR LOCAL FAST_FORWARD FOR SELECT ISNULL(Id,0),ContratoId,TRY_CONVERT(binary(8),BaseVersion,1),DiasSalario,IBC,BasePrestaciones FROM #Filas;
 OPEN filas;FETCH NEXT FROM filas INTO @Id,@ContratoId,@BaseVersion,@Dias,@IBC,@Prestaciones;
 WHILE @@FETCH_STATUS=0
 BEGIN
  EXEC dbo.usp_Nm_GuardarBase @UsuarioId,@PeriodoId,@ContratoId,@Dias,@IBC,@Prestaciones,@Fuente,@Id,@BaseVersion,1;
  FETCH NEXT FROM filas INTO @Id,@ContratoId,@BaseVersion,@Dias,@IBC,@Prestaciones;
 END;
 CLOSE filas;DEALLOCATE filas;
 COMMIT;SELECT COUNT(*) Guardadas FROM #Filas;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CrearCalendarioMes @UsuarioId int,@EmpresaId int,@Anio int,@Mes int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.periodos',N'Crear';
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona mes y año válidos.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @InicioMes date=DATEFROMPARTS(@Anio,@Mes,1),@FinMes date=EOMONTH(DATEFROMPARTS(@Anio,@Mes,1));
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Nm_Empresa WHERE Id=@EmpresaId AND Activa=1) THROW 51003,N'La empresa debe estar activa y tener sus datos institucionales completos.',1;
 SELECT DISTINCT c.Periodicidad,c.GrupoId INTO #Grupos FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND e.Activo=1 AND c.Inicio<=@FinMes AND (c.Fin IS NULL OR c.Fin>=@InicioMes);
 IF NOT EXISTS(SELECT 1 FROM #Grupos) THROW 51003,N'No hay contratos activos para este mes.',1;
 IF EXISTS(SELECT 1 FROM #Grupos WHERE Periodicidad NOT IN(N'Mensual',N'Quincenal')) THROW 51003,N'Prepara manualmente el calendario de las periodicidades diferentes de mensual o quincenal.',1;
 DECLARE @Grupo int,@Periodicidad nvarchar(20),@Inicio date,@Fin date,@Codigo nvarchar(30),@Datos nvarchar(max),@Creados int=0;
 DECLARE @NuevoId int;
 DECLARE calendario CURSOR LOCAL FAST_FORWARD FOR SELECT g.GrupoId,g.Periodicidad,v.Inicio,v.Fin FROM #Grupos g CROSS JOIN(VALUES(1),(2))s(n)
 CROSS APPLY(SELECT CASE WHEN s.n=2 THEN DATEADD(day,15,@InicioMes) ELSE @InicioMes END Inicio,CASE WHEN g.Periodicidad=N'Quincenal' AND s.n=1 THEN DATEADD(day,14,@InicioMes) ELSE @FinMes END Fin)v
 WHERE (g.Periodicidad=N'Quincenal' OR s.n=1) AND EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND e.Activo=1 AND c.Periodicidad=g.Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(g.GrupoId,0) AND c.Inicio<=v.Fin AND (c.Fin IS NULL OR c.Fin>=v.Inicio));
 OPEN calendario;FETCH NEXT FROM calendario INTO @Grupo,@Periodicidad,@Inicio,@Fin;
 WHILE @@FETCH_STATUS=0
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE EmpresaId=@EmpresaId AND ISNULL(GrupoId,0)=ISNULL(@Grupo,0) AND Periodicidad=@Periodicidad AND Inicio=@Inicio AND Fin=@Fin)
  BEGIN
   SET @Codigo=CONVERT(char(6),@Inicio,112)+CASE WHEN @Periodicidad=N'Mensual' THEN N'M' WHEN DAY(@Inicio)=1 THEN N'Q1' ELSE N'Q2' END+N'E'+CONVERT(nvarchar(10),@EmpresaId)+CASE WHEN @Grupo IS NOT NULL THEN N'G'+CONVERT(nvarchar(10),@Grupo) ELSE N'' END;
   SELECT @Datos=(SELECT @EmpresaId EmpresaId,@Codigo Codigo,N'Nómina '+CONVERT(nvarchar(10),@Inicio,103)+N' a '+CONVERT(nvarchar(10),@Fin,103) Nombre,@Periodicidad Periodicidad,@Grupo GrupoId,@Inicio Inicio,@Fin Fin,@Fin Pago,N'Borrador' Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
   SET @NuevoId=0;
   EXEC dbo.usp_Nm_GuardarRegistro @UsuarioId,N'NmPeriodo',@Datos,@NuevoId OUTPUT,NULL,1;
   SET @Creados+=1;
  END;
  FETCH NEXT FROM calendario INTO @Grupo,@Periodicidad,@Inicio,@Fin;
 END;
 CLOSE calendario;DEALLOCATE calendario;
 COMMIT;SELECT @Creados Creados;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_ConsultarMes TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PrepararPeriodo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarBasesLote TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_CrearCalendarioMes TO NmEjecutorProcesos;
