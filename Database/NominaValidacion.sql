-- Conceptos asignados a cada contrato, reglas de 2026 y comparación de una nómina calculada con la del sistema anterior.
-- El origen ya está importado en NmRegistroOrigen: aquí solo se lee esa copia.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS
 THROW 51000,N'Este proceso pertenece exclusivamente a la base de trabajo de Nómina.',1;
IF OBJECT_ID(N'dbo.NmContratoConcepto',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.NmContratoConcepto(Id int IDENTITY PRIMARY KEY,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id) ON DELETE CASCADE,ConceptoId int NOT NULL REFERENCES dbo.NmConcepto(Id),Valor decimal(18,2) NULL,Aplica nvarchar(10) NOT NULL,Activo bit NOT NULL,Version rowversion NOT NULL,
  CONSTRAINT UQ_NmContratoConcepto UNIQUE(ContratoId,ConceptoId),CONSTRAINT CK_NmContratoConcepto CHECK((Valor IS NULL OR Valor>0) AND Aplica IN(N'Todos',N'Primero',N'Ultimo')));
 -- Siembra única desde los conceptos por contrato del origen: solo los de valor fijo, que allá se descuentan en la segunda quincena.
 IF OBJECT_ID(N'dbo.NmRegistroOrigen',N'U') IS NOT NULL
 INSERT dbo.NmContratoConcepto(ContratoId,ConceptoId,Valor,Aplica,Activo)
 SELECT c.Id,q.Id,MAX(CONVERT(decimal(18,2),JSON_VALUE(x.Datos,'$.valor_defecto'))),N'Ultimo',1
 FROM dbo.NmRegistroOrigen x JOIN dbo.NmRegistroOrigen ko ON ko.Tabla=N'contratos' AND JSON_VALUE(ko.Datos,'$.id')=JSON_VALUE(x.Datos,'$.id_contrato') JOIN dbo.NmContrato c ON c.Id=ko.RegistroId
 JOIN dbo.NmRegistroOrigen qo ON qo.Tabla=N'concepto' AND JSON_VALUE(qo.Datos,'$.id')=JSON_VALUE(x.Datos,'$.id_concepto') JOIN dbo.NmConcepto q ON q.Id=qo.RegistroId
 WHERE x.Tabla=N'conceptos_contratos_empleados' AND ISNULL(JSON_VALUE(x.Datos,'$.deshabilitar'),N'false')=N'false' AND ISNULL(JSON_VALUE(x.Datos,'$.eliminadoCapturaNovedades'),N'false')=N'false' AND CONVERT(decimal(18,2),JSON_VALUE(x.Datos,'$.valor_defecto'))>0
 GROUP BY c.Id,q.Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConceptosContrato @UsuarioId int,@ContratoId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId) THROW 51004,N'Contrato no encontrado.',1;
 SELECT c.Id,c.Numero,c.Periodicidad,c.TipoSalario,c.Activo,COALESCE(s.Salario,c.Salario) Salario,e.Nombres+N' '+e.Apellidos Colaborador,e.Identificacion,k.CotizaPension
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.vw_Nm_CondicionContrato k ON k.ContratoId=c.Id OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=CONVERT(date,GETDATE()) ORDER BY s.Desde DESC)s WHERE c.Id=@ContratoId;
 -- Los automáticos valen para todo contrato; solo el transporte y la retención pueden desactivarse aquí. Pensión se define en Condiciones de cotización.
 SELECT x.Id,x.ConceptoId,x.Codigo,x.Nombre,x.Naturaleza,x.Automatico,x.Detalle,x.Valor,x.Aplica,x.Activo,x.Version FROM(
  SELECT k.Id,c.Id ConceptoId,c.Codigo,c.Nombre,c.Naturaleza,CONVERT(bit,1) Automatico,CASE WHEN c.Codigo=N'DX03' AND n.CotizaPension=0 THEN N'No cotiza: definido en Condiciones de cotización' WHEN c.Codigo=N'DV03' AND t.TipoSalario=N'Integral' THEN N'No aplica al salario integral' ELSE a.Detalle END Detalle,CONVERT(decimal(18,2),NULL) Valor,N'Todos' Aplica,CONVERT(bit,CASE WHEN c.Codigo=N'DX03' THEN n.CotizaPension WHEN c.Codigo=N'DV03' AND t.TipoSalario=N'Integral' THEN 0 WHEN c.Codigo IN(N'DV03',N'DX01') THEN ISNULL(k.Activo,1) ELSE 1 END) Activo,k.Version,a.Orden
  FROM(VALUES(1,N'DV01',N'Salario del contrato por los días trabajados'),(2,N'DV03',N'Si devenga hasta 2 salarios mínimos'),(3,N'DX02',N'Porcentaje legal sobre la base de cotización'),(4,N'DX03',N'4 % sobre la base de cotización'),(5,N'DX05',N'Desde 4 salarios mínimos de base'),(6,N'DX01',N'Si la base del mes pasa del tramo sin retención, en la última nómina del mes'))a(Orden,Codigo,Detalle)
  JOIN dbo.NmConcepto c ON c.Codigo=a.Codigo JOIN dbo.vw_Nm_CondicionContrato n ON n.ContratoId=@ContratoId JOIN dbo.NmContrato t ON t.Id=@ContratoId LEFT JOIN dbo.NmContratoConcepto k ON k.ContratoId=@ContratoId AND k.ConceptoId=c.Id
  UNION ALL SELECT k.Id,c.Id,c.Codigo,c.Nombre,c.Naturaleza,CONVERT(bit,0),N'Valor fijo',k.Valor,k.Aplica,k.Activo,k.Version,100 FROM dbo.NmContratoConcepto k JOIN dbo.NmConcepto c ON c.Id=k.ConceptoId WHERE k.ContratoId=@ContratoId AND k.Valor IS NOT NULL AND c.Codigo<>N'DX01')x ORDER BY x.Orden,x.Naturaleza DESC,x.Codigo;
 SELECT c.Id,c.Codigo,c.Nombre,c.Naturaleza FROM dbo.NmConcepto c WHERE c.Activo=1 AND c.Naturaleza IN(N'Devengo',N'Deduccion') AND c.Codigo NOT IN(N'DV01',N'DV03',N'DX01',N'DX02',N'DX03',N'DX05') AND NOT EXISTS(SELECT 1 FROM dbo.NmContratoConcepto k WHERE k.ContratoId=@ContratoId AND k.ConceptoId=c.Id) AND NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.ConceptoId=c.Id AND r.Activa=1 AND r.Metodo<>N'Novedad') ORDER BY c.Naturaleza DESC,c.Codigo;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarConceptoContrato @UsuarioId int,@ContratoId int,@ConceptoId int,@Valor decimal(18,2)=NULL,@Aplica nvarchar(10)=N'Todos',@Activo bit=1,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET @Valor=ROUND(@Valor,0);SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Codigo nvarchar(30);SELECT @Codigo=Codigo FROM dbo.NmConcepto WHERE Id=@ConceptoId AND Activo=1 AND Naturaleza IN(N'Devengo',N'Deduccion');
 IF @Codigo IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId AND Activo=1) THROW 51003,N'Selecciona un contrato activo y un devengo o una deducción vigente.',1;
 IF @Codigo IN(N'DV01',N'DX02',N'DX03',N'DX05') THROW 51003,N'Este concepto es obligatorio y se calcula solo. La pensión se define en Condiciones de cotización.',1;
 IF @Codigo IN(N'DV03',N'DX01') SELECT @Valor=NULL,@Aplica=N'Todos';
 ELSE IF EXISTS(SELECT 1 FROM dbo.NmReglaCalculo WHERE ConceptoId=@ConceptoId AND Activa=1 AND Metodo<>N'Novedad') THROW 51003,N'Este concepto se calcula por horas o porcentaje: regístralo como novedad del periodo.',1;
 ELSE IF @Valor IS NULL OR @Valor<=0 THROW 51003,N'Registra el valor que se paga o descuenta.',1;
 IF @Activo IS NULL OR ISNULL(@Aplica,N'') NOT IN(N'Todos',N'Primero',N'Ultimo') THROW 51003,N'Selecciona cuándo se aplica el concepto.',1;
 DECLARE @Id int,@Actual binary(8),@Antes nvarchar(max);
 SELECT @Id=Id,@Actual=Version,@Antes=(SELECT k.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmContratoConcepto k WITH(UPDLOCK,HOLDLOCK) WHERE ContratoId=@ContratoId AND ConceptoId=@ConceptoId;
 IF @Id IS NULL AND @Version IS NOT NULL OR @Id IS NOT NULL AND (@Version IS NULL OR @Version<>@Actual) THROW 51005,N'Los conceptos del contrato cambiaron. Recarga la página.',1;
 IF @Id IS NULL BEGIN INSERT dbo.NmContratoConcepto(ContratoId,ConceptoId,Valor,Aplica,Activo) VALUES(@ContratoId,@ConceptoId,@Valor,@Aplica,@Activo);SET @Id=CONVERT(int,SCOPE_IDENTITY());END
 ELSE UPDATE dbo.NmContratoConcepto SET Valor=@Valor,Aplica=@Aplica,Activo=@Activo WHERE Id=@Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContratoConcepto',@Id,CASE WHEN @Antes IS NULL THEN N'Crear' ELSE N'Editar' END,@Antes,(SELECT * FROM dbo.NmContratoConcepto WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Reglas de 2026 a partir de las de 2027: mismos conceptos, con las fórmulas y los recargos que regían en 2026.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PrepararReglas2026 @UsuarioId int,@EmpresaId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.reglas',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId WHERE r.EmpresaId=@EmpresaId AND r.Activa=1 AND c.Codigo=N'AP-CAJA' AND r.Desde='20270101') THROW 51003,N'Completa primero las reglas de 2027: las de 2026 se preparan a partir de ellas.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=2026 AND Uvt>0) THROW 51003,N'Registra los parámetros de 2026: salario mínimo, auxilio de transporte y UVT.',1;
 SELECT x.* INTO #Reglas FROM(
  SELECT r.ConceptoId,CONVERT(date,'20260101') Desde,CONVERT(date,'20261231') Hasta,CASE WHEN r.Metodo LIKE N'%2027' THEN STUFF(r.Metodo,LEN(r.Metodo)-3,4,N'2026') ELSE r.Metodo END Metodo,r.Factor,r.Divisor,CASE WHEN r.Metodo LIKE N'%2027' THEN N'Vigencia 2026: salud 4 %, pensión 4 % y 12 %, y exoneración del artículo 114-1 ET por debajo de 10 salarios mínimos.' ELSE N'Vigencia 2026: igual a la regla de 2027.' END Fuente
  FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.Activa=1 AND r.Metodo<>N'Horas' AND r.Desde='20270101' AND r.Hasta='20271231'
  UNION ALL SELECT c.Id,s.Desde,s.Hasta,N'Horas',CASE WHEN s.Desde='20260101' THEN h.F1 ELSE h.F2 END,1,N'Vigencia 2026. Dominical y festivo: 80 % hasta el 30/06/2026 y 90 % desde el 01/07/2026 (Ley 2466 de 2025).'
  FROM(VALUES(N'DV05',0.35,0.35),(N'DV06',0.80,0.90),(N'DV07',1.15,1.25),(N'DV08',1.25,1.25),(N'DV09',1.75,1.75),(N'DV10',2.05,2.15),(N'DV11',2.55,2.65))h(Codigo,F1,F2) CROSS JOIN(VALUES(CONVERT(date,'20260101'),CONVERT(date,'20260630')),(CONVERT(date,'20260701'),CONVERT(date,'20261231')))s(Desde,Hasta) JOIN dbo.NmConcepto c ON c.Codigo=h.Codigo AND c.Activo=1)x
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.ConceptoId=x.ConceptoId AND r.Activa=1 AND r.Desde<=x.Hasta AND (r.Hasta IS NULL OR r.Hasta>=x.Desde));
 INSERT dbo.NmReglaCalculo(EmpresaId,ConceptoId,Desde,Hasta,Metodo,Factor,Divisor,Fuente,Activa) SELECT @EmpresaId,ConceptoId,Desde,Hasta,Metodo,Factor,Divisor,Fuente,1 FROM #Reglas;
 DECLARE @Creadas int=@@ROWCOUNT;
 IF @Creadas>0 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmReglaCalculo',@EmpresaId,N'Preparar2026',(SELECT * FROM #Reglas FOR JSON PATH),N'Reglas de 2026 para calcular el año y compararlo con el sistema anterior.';
 COMMIT;SELECT @Creadas Creadas;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Conceptos pagados por el sistema anterior en las quincenas cerradas que inician dentro de un rango. Lee primero cada tabla y une por claves enteras.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_LeerOrigen @Desde date,@Hasta date
AS
BEGIN
 SET NOCOUNT ON;
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,CONVERT(date,LEFT(JSON_VALUE(Datos,'$.fecha_inicial'),10)) Inicio INTO #N FROM dbo.NmRegistroOrigen WHERE Tabla=N'nomina' AND JSON_VALUE(Datos,'$.cerrada')=N'true';
 DELETE #N WHERE Inicio NOT BETWEEN @Desde AND @Hasta;
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,CONVERT(int,JSON_VALUE(Datos,'$.id_nomina')) NominaId,CONVERT(int,JSON_VALUE(Datos,'$.id_contrato')) Contrato INTO #E FROM dbo.NmRegistroOrigen WHERE Tabla=N'nomina_empleados' AND JSON_VALUE(Datos,'$.estado')=N'true';
 DELETE #E WHERE NominaId NOT IN(SELECT Id FROM #N);
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,RegistroId INTO #K FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND RegistroId IS NOT NULL;
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,RegistroId INTO #Q FROM dbo.NmRegistroOrigen WHERE Tabla=N'concepto' AND RegistroId IS NOT NULL;
 SELECT CONVERT(int,JSON_VALUE(Datos,'$.id')) Id,CONVERT(int,JSON_VALUE(Datos,'$.id_nomina_empleados')) EmpleadoId,CONVERT(int,JSON_VALUE(Datos,'$.id_concepto')) Concepto,CONVERT(decimal(18,4),JSON_VALUE(Datos,'$.cantidad')) Cantidad,CONVERT(decimal(18,2),JSON_VALUE(Datos,'$.total')) Total INTO #X FROM dbo.NmRegistroOrigen WHERE Tabla=N'nomina_empleados_conceptos';
 SELECT x.Id,n.Inicio,e.Contrato,k.RegistroId,q.RegistroId,x.Cantidad,x.Total FROM #X x JOIN #E e ON e.Id=x.EmpleadoId JOIN #N n ON n.Id=e.NominaId JOIN #Q q ON q.Id=x.Concepto LEFT JOIN #K k ON k.Id=e.Contrato;
END;
GO
-- Trae las novedades de una quincena cerrada del sistema anterior. Lo que SIGAV calcula solo no se copia: es lo que se quiere comprobar.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_TraerNovedadesOrigen @UsuarioId int,@PeriodoId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.novedades',N'Crear';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.ausencias',N'Crear';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Inicio date,@Fin date,@Estado nvarchar(20),@Grupo int,@Periodicidad nvarchar(20);
 SELECT @Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Estado=Estado,@Grupo=GrupoId,@Periodicidad=Periodicidad FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId;
 IF @Empresa IS NULL THROW 51004,N'Periodo no encontrado.',1;
 IF @Estado<>N'Abierto' THROW 51007,N'Abre la captura del periodo antes de traer novedades.',1;
 CREATE TABLE #R(Id int,Inicio date,Origen int,ContratoId int,ConceptoId int,Cantidad decimal(18,4),Total decimal(18,2));
 DECLARE @Antes date=DATEADD(day,-16,@Inicio);INSERT #R EXEC dbo.usp_Nm_LeerOrigen @Antes,@Inicio;
 IF NOT EXISTS(SELECT 1 FROM #R WHERE Inicio=@Inicio) THROW 51021,N'El sistema anterior no tiene una nómina cerrada e importada para este periodo.',1;
 -- Allá las vacaciones se pagan completas al salir: los días que pasan de la quincena corresponden a la siguiente.
 SELECT r.Inicio,r.ContratoId,SUM(r.Cantidad)-15 Dias INTO #Exceso FROM #R r JOIN dbo.NmConcepto q ON q.Id=r.ConceptoId AND q.Codigo IN(N'DV01',N'DV20',N'DV21',N'DV25',N'DV50',N'DV51',N'DV52',N'DV53',N'DV54',N'DV55',N'DV59',N'DV71',N'DV72') GROUP BY r.Inicio,r.ContratoId HAVING SUM(r.Cantidad)>15;
 SELECT r.Id,r.ContratoId,r.ConceptoId,q.Codigo,z.Cantidad,CASE WHEN z.Cantidad=r.Cantidad THEN r.Total ELSE ROUND(r.Total*z.Cantidad/r.Cantidad,2) END Total,v.Ini,v.Fin
 INTO #Origen FROM #R r JOIN dbo.NmConcepto q ON q.Id=r.ConceptoId JOIN dbo.NmContrato c ON c.Id=r.ContratoId AND c.EmpresaId=@Empresa AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.Periodicidad=@Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio) JOIN dbo.NmEmpleado p ON p.Id=c.EmpleadoId AND (p.Activo=1 OR c.RetiroId IS NOT NULL)
 LEFT JOIN #Exceso x ON x.Inicio=r.Inicio AND x.ContratoId=r.ContratoId AND q.Codigo=N'DV25' AND x.Dias<r.Cantidad
 CROSS APPLY(SELECT CASE WHEN r.Inicio=@Inicio THEN r.Cantidad-ISNULL(x.Dias,0) ELSE x.Dias END Cantidad)z
 CROSS APPLY(SELECT CASE WHEN c.Inicio>@Inicio THEN c.Inicio ELSE @Inicio END Ini,CASE WHEN c.Fin<@Fin THEN c.Fin ELSE @Fin END Fin)v
 WHERE r.Inicio=@Inicio OR x.Dias>0;
 DELETE dbo.NmNovedad WHERE PeriodoId=@PeriodoId AND Referencia LIKE N'ORIGEN-%';
 DELETE dbo.NmAusencia WHERE Soporte LIKE N'ORIGEN-%' AND Inicio BETWEEN @Inicio AND @Fin AND ContratoId IN(SELECT Id FROM dbo.NmContrato WHERE EmpresaId=@Empresa);
 INSERT dbo.NmNovedad(PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,Referencia,Observaciones)
 SELECT @PeriodoId,o.ContratoId,o.ConceptoId,o.Ini,CASE WHEN o.Cantidad>0 THEN o.Cantidad ELSE 1 END,o.Total,CONCAT(N'ORIGEN-',o.Id),N'Traída del sistema anterior para validar la liquidación.'
 FROM #Origen o WHERE o.Total>0 AND o.Codigo NOT IN(N'DV01',N'DV03',N'DX02',N'DX03',N'DX05',N'DV20',N'DV72') AND NOT EXISTS(SELECT 1 FROM dbo.NmContratoConcepto k WHERE k.ContratoId=o.ContratoId AND k.ConceptoId=o.ConceptoId AND k.Activo=1 AND k.Valor IS NOT NULL);
 DECLARE @Novedades int=@@ROWCOUNT;
 -- Licencia no remunerada e incapacidad que paga el fondo de pensiones: la empresa no paga esos días.
 INSERT dbo.NmAusencia(ContratoId,Tipo,Inicio,Fin,DiasPrevios,Soporte,Estado,UsuarioId,Solicitud)
 SELECT o.ContratoId,N'LicenciaNoRemunerada',o.Ini,CASE WHEN DATEADD(day,SUM(o.Cantidad)-1,o.Ini)>=DATEADD(day,-1,o.Fin) THEN o.Fin ELSE DATEADD(day,SUM(o.Cantidad)-1,o.Ini) END,0,CONCAT(N'ORIGEN-',MIN(o.Id),N' · días sin pago de la empresa en el sistema anterior'),N'Registrada',@UsuarioId,NEWID()
 FROM #Origen o WHERE o.Codigo IN(N'DV20',N'DV72') AND o.Cantidad>=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmAusencia a WHERE a.ContratoId=o.ContratoId AND a.Estado=N'Registrada' AND a.Inicio<=o.Fin AND a.Fin>=o.Ini) GROUP BY o.ContratoId,o.Ini,o.Fin;
 DECLARE @Ausencias int=@@ROWCOUNT;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,N'TraerOrigen',(SELECT @Novedades Novedades,@Ausencias Ausencias FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),N'Novedades del sistema anterior para validar la liquidación.');
 COMMIT;SELECT @Novedades Novedades,@Ausencias Ausencias;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Compara el mes completo: el sistema anterior descuenta todo en la segunda quincena y SIGAV en cada una.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ValidarMes @UsuarioId int,@EmpresaId int=NULL,@Anio int,@Mes int,@ContratoId int=NULL,@Origen int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.historial';EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones';
 IF @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12 THROW 51003,N'Selecciona un mes válido.',1;
 SET @EmpresaId=ISNULL(@EmpresaId,(SELECT TOP(1) Id FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Id));
 DECLARE @Desde date=DATEFROMPARTS(@Anio,@Mes,1),@Hasta date=EOMONTH(DATEFROMPARTS(@Anio,@Mes,1));
 SELECT l.Id,l.EsPrueba INTO #L FROM dbo.NmPeriodo p JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida') WHERE p.EmpresaId=@EmpresaId AND p.Inicio>=@Desde AND p.Fin<=@Hasta;
 CREATE TABLE #R(Id int,Inicio date,Origen int,ContratoId int,ConceptoId int,Cantidad decimal(18,4),Total decimal(18,2));INSERT #R EXEC dbo.usp_Nm_LeerOrigen @Desde,@Hasta;
 SELECT r.Origen,c.Id ContratoId,q.Codigo,q.Nombre,q.Naturaleza,SUM(r.Total) Valor INTO #O FROM #R r JOIN dbo.NmConcepto q ON q.Id=r.ConceptoId AND q.Naturaleza IN(N'Devengo',N'Deduccion') AND q.Codigo<>N'DV72' LEFT JOIN dbo.NmContrato c ON c.Id=r.ContratoId AND c.EmpresaId=@EmpresaId WHERE r.ContratoId IS NULL OR c.Id IS NOT NULL GROUP BY r.Origen,c.Id,q.Codigo,q.Nombre,q.Naturaleza;
 SELECT e.ContratoId,d.Codigo,MAX(d.Nombre) Nombre,d.Naturaleza,SUM(d.Valor) Valor INTO #S FROM #L l JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id AND d.Naturaleza IN(N'Devengo',N'Deduccion') AND d.Valor<>0 GROUP BY e.ContratoId,d.Codigo,d.Naturaleza;
 SELECT ISNULL(s.ContratoId,o.ContratoId) ContratoId,CASE WHEN o.ContratoId IS NULL THEN o.Origen END Origen,ISNULL(s.Codigo,o.Codigo) Codigo,ISNULL(o.Nombre,s.Nombre) Nombre,ISNULL(s.Naturaleza,o.Naturaleza) Naturaleza,ISNULL(s.Valor,0) Sigav,ISNULL(o.Valor,0) Anterior INTO #C FROM #S s FULL JOIN #O o ON o.ContratoId=s.ContratoId AND o.Codigo=s.Codigo;
 IF @ContratoId IS NOT NULL OR @Origen IS NOT NULL
 BEGIN
  DELETE #C WHERE NOT(ContratoId=@ContratoId AND @ContratoId IS NOT NULL OR @ContratoId IS NULL AND Origen=@Origen AND Origen IS NOT NULL) OR ContratoId IS NULL AND @ContratoId IS NOT NULL OR Origen IS NULL AND @ContratoId IS NULL;
  IF NOT EXISTS(SELECT 1 FROM #C) THROW 51004,N'No hay valores de este contrato en el mes.',1;
  SELECT COALESCE((SELECT e.Nombres+N' '+e.Apellidos FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId WHERE c.Id=@ContratoId),CONCAT(N'Contrato retirado n.º ',@Origen,N' del sistema anterior')) Nombre,(SELECT Numero FROM dbo.NmContrato WHERE Id=@ContratoId) Numero,(SELECT COUNT(*) FROM #L) Calculados,(SELECT COUNT(DISTINCT Inicio) FROM #R) Cerradas;
  SELECT Codigo,Nombre,Naturaleza,Sigav,Anterior,Sigav-Anterior Diferencia FROM #C ORDER BY Naturaleza DESC,Codigo;RETURN;
 END;
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT @EmpresaId EmpresaId,(SELECT COUNT(*) FROM #L) Calculados,(SELECT COUNT(DISTINCT Inicio) FROM #R) Cerradas,(SELECT COUNT(*) FROM dbo.NmPeriodo p WHERE p.EmpresaId=@EmpresaId AND p.Inicio>=@Desde AND p.Fin<=@Hasta) Periodos,
 CONVERT(bit,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@EmpresaId AND r.Activa=1 AND r.Metodo=N'Salario' AND r.Desde<=@Desde AND (r.Hasta IS NULL OR r.Hasta>=@Hasta)) THEN 1 ELSE 0 END) ConReglas;
 SELECT x.ContratoId,x.Origen,COALESCE(e.Nombres+N' '+e.Apellidos,CONCAT(N'Contrato retirado n.º ',x.Origen,N' del sistema anterior')) Nombre,c.Numero,x.Sigav,x.Anterior,x.Sigav-x.Anterior Diferencia,x.Detalle,x.EnSigav,x.EnAnterior
 FROM(SELECT ContratoId,Origen,SUM(CASE WHEN Naturaleza=N'Devengo' THEN Sigav ELSE -Sigav END) Sigav,SUM(CASE WHEN Naturaleza=N'Devengo' THEN Anterior ELSE -Anterior END) Anterior,MAX(CASE WHEN Sigav<>0 THEN 1 ELSE 0 END) EnSigav,MAX(CASE WHEN Anterior<>0 THEN 1 ELSE 0 END) EnAnterior,
  STRING_AGG(CASE WHEN ABS(Sigav-Anterior)>=1000 THEN CONCAT(CONVERT(nvarchar(max),Nombre),N' ',CASE WHEN Sigav>Anterior THEN N'+' ELSE N'−' END,FORMAT(ABS(Sigav-Anterior),N'N0',N'es-CO')) END,N' · ') WITHIN GROUP(ORDER BY ABS(Sigav-Anterior) DESC) Detalle FROM #C GROUP BY ContratoId,Origen)x
 LEFT JOIN dbo.NmContrato c ON c.Id=x.ContratoId LEFT JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId ORDER BY ABS(x.Sigav-x.Anterior) DESC,2;
 SELECT Codigo,MAX(Nombre) Nombre,Naturaleza,SUM(Sigav) Sigav,SUM(Anterior) Anterior,SUM(Sigav-Anterior) Diferencia,SUM(CASE WHEN ABS(Sigav-Anterior)>=1000 THEN 1 ELSE 0 END) Personas FROM #C GROUP BY Codigo,Naturaleza ORDER BY Naturaleza DESC,Codigo;
 SELECT p.Id,p.Codigo,p.Inicio,p.Fin,p.Estado,l.Id LiquidacionId,(SELECT COUNT(*) FROM dbo.NmNovedad n WHERE n.PeriodoId=p.Id AND n.Referencia LIKE N'ORIGEN-%') Traidas,CONVERT(bit,CASE WHEN EXISTS(SELECT 1 FROM #R r WHERE r.Inicio=p.Inicio) THEN 1 ELSE 0 END) EnAnterior FROM dbo.NmPeriodo p LEFT JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id AND l.Estado NOT IN(N'Reversada',N'Sustituida') WHERE p.EmpresaId=@EmpresaId AND p.Inicio>=@Desde AND p.Fin<=@Hasta ORDER BY p.Inicio,p.Id;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConceptosContrato TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarConceptoContrato TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PrepararReglas2026 TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_TraerNovedadesOrigen TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ValidarMes TO NmEjecutorProcesos;
