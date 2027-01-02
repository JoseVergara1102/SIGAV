-- Comprobantes de nómina por mes: listado por colaborador, documento soporte en XML y envío al correo.
-- El documento queda preparado y numerado. Este archivo no transmite nada a la DIAN.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Los comprobantes de Nómina se instalan en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmEtiquetaDian',N'U') IS NULL
CREATE TABLE dbo.NmEtiquetaDian(Etiqueta nvarchar(40) NOT NULL PRIMARY KEY,Nombre nvarchar(120) NOT NULL,Naturaleza nvarchar(20) NOT NULL CHECK(Naturaleza IN(N'Devengo',N'Deduccion')),Orden int NOT NULL);
IF OBJECT_ID(N'dbo.NmConceptoElectronico',N'U') IS NULL
CREATE TABLE dbo.NmConceptoElectronico(ConceptoId int NOT NULL PRIMARY KEY REFERENCES dbo.NmConcepto(Id) ON DELETE CASCADE,Etiqueta nvarchar(40) NOT NULL REFERENCES dbo.NmEtiquetaDian(Etiqueta),UsuarioId int NULL,Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
IF OBJECT_ID(N'dbo.NmNominaElectronica',N'U') IS NULL
CREATE TABLE dbo.NmNominaElectronica(EmpresaId int NOT NULL PRIMARY KEY REFERENCES dbo.NmEmpresa(Id) ON DELETE CASCADE,Prefijo nvarchar(10) NOT NULL DEFAULT N'NE',Siguiente int NOT NULL DEFAULT 1 CHECK(Siguiente>0),Ambiente nvarchar(1) NOT NULL DEFAULT N'1' CHECK(Ambiente IN(N'1',N'2')),MunicipioId int NULL REFERENCES dbo.NmMunicipio(Id),ExigeAprobada nvarchar(1) NOT NULL DEFAULT N'S' CHECK(ExigeAprobada IN(N'S',N'N')),Asunto nvarchar(150) NOT NULL DEFAULT N'Comprobante de nómina de {mes}',Mensaje nvarchar(2000) NOT NULL DEFAULT N'Hola, {nombre}.

Adjuntamos tu comprobante de nómina de {mes}.

Si tienes alguna duda, comunícate con Talento Humano.',Version rowversion NOT NULL);
IF OBJECT_ID(N'dbo.NmDocumentoElectronico',N'U') IS NULL
CREATE TABLE dbo.NmDocumentoElectronico(Id int IDENTITY PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),Mes date NOT NULL CHECK(DAY(Mes)=1),ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Prefijo nvarchar(10) NOT NULL,Consecutivo int NOT NULL,Numero AS (Prefijo+CONVERT(nvarchar(12),Consecutivo)),Devengos decimal(18,2) NOT NULL,Deducciones decimal(18,2) NOT NULL,Total decimal(18,2) NOT NULL,Origen nvarchar(400) NOT NULL,Estado nvarchar(20) NOT NULL DEFAULT N'Pendiente' CHECK(Estado IN(N'Pendiente',N'Enviado',N'Aceptado',N'Rechazado')),Cune nvarchar(96) NULL,Xml nvarchar(max) NOT NULL,Generado datetimeoffset NOT NULL,UsuarioId int NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT UQ_NmDocumentoElectronico_Mes UNIQUE(EmpresaId,Mes,ContratoId),CONSTRAINT UQ_NmDocumentoElectronico_Numero UNIQUE(EmpresaId,Prefijo,Consecutivo),CONSTRAINT CK_NmDocumentoElectronico CHECK(Total=Devengos-Deducciones));
IF OBJECT_ID(N'dbo.NmComprobanteEnvio',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.NmComprobanteEnvio(Id uniqueidentifier NOT NULL PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),Mes date NOT NULL,ContratoId int NOT NULL REFERENCES dbo.NmContrato(Id),Destinatario nvarchar(150) NOT NULL,Total decimal(18,2) NOT NULL,Estado nvarchar(20) NOT NULL CHECK(Estado IN(N'Enviando',N'Enviado',N'Fallido',N'Por confirmar')),Detalle nvarchar(500) NULL,UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL,Terminado datetimeoffset NULL);
 CREATE INDEX IX_NmComprobanteEnvio ON dbo.NmComprobanteEnvio(EmpresaId,Mes,ContratoId,Creado);
END;
GO
-- Método de pago del XML: ZZZ (acuerdo mutuo, como se ha informado siempre) o 42 (consignación, con banco y cuenta).
IF COL_LENGTH(N'dbo.NmNominaElectronica',N'MetodoPago') IS NULL ALTER TABLE dbo.NmNominaElectronica ADD MetodoPago nvarchar(3) NOT NULL CONSTRAINT DF_NmNominaElectronica_Metodo DEFAULT N'ZZZ' CONSTRAINT CK_NmNominaElectronica_Metodo CHECK(MetodoPago IN(N'ZZZ',N'42'));
-- Xml guarda el documento pendiente; XmlFirmado, el mismo documento con CUNE, código QR y firma.
IF COL_LENGTH(N'dbo.NmDocumentoElectronico',N'XmlFirmado') IS NULL ALTER TABLE dbo.NmDocumentoElectronico ADD XmlFirmado nvarchar(max) NULL,Firmado datetimeoffset NULL;
-- El PIN y el certificado llegan cifrados desde la aplicación; nunca se escriben en la traza.
IF OBJECT_ID(N'dbo.NmFirmaElectronica') IS NULL
CREATE TABLE dbo.NmFirmaElectronica(EmpresaId int NOT NULL PRIMARY KEY REFERENCES dbo.NmEmpresa(Id) ON DELETE CASCADE,SoftwareId nvarchar(36) NOT NULL,Pin nvarchar(max) NOT NULL,Certificado varbinary(max) NOT NULL,Titular nvarchar(300) NOT NULL,Vence datetimeoffset NOT NULL,UsuarioId int NOT NULL,Fecha datetimeoffset NOT NULL);
GO
-- Clasificación de la DIAN: grupos del documento soporte de nómina, en el orden del anexo técnico.
MERGE dbo.NmEtiquetaDian d USING(VALUES
(N'Basico',N'Sueldo básico',N'Devengo',1),(N'Transporte',N'Auxilio de transporte',N'Devengo',2),(N'HED',N'Hora extra diurna',N'Devengo',3),(N'HEN',N'Hora extra nocturna',N'Devengo',4),(N'HRN',N'Recargo nocturno',N'Devengo',5),(N'HEDDF',N'Hora extra diurna dominical o festiva',N'Devengo',6),(N'HRDDF',N'Recargo diurno dominical o festivo',N'Devengo',7),(N'HENDF',N'Hora extra nocturna dominical o festiva',N'Devengo',8),(N'HRNDF',N'Recargo nocturno dominical o festivo',N'Devengo',9),
(N'VacacionesComunes',N'Vacaciones disfrutadas',N'Devengo',10),(N'VacacionesCompensadas',N'Vacaciones compensadas en dinero',N'Devengo',11),(N'Primas',N'Prima de servicios',N'Devengo',12),(N'PrimasNS',N'Prima no salarial',N'Devengo',13),(N'Cesantias',N'Cesantías',N'Devengo',14),(N'InteresesCesantias',N'Intereses de cesantías',N'Devengo',15),
(N'IncapacidadComun',N'Incapacidad de origen común',N'Devengo',16),(N'IncapacidadProfesional',N'Incapacidad por enfermedad profesional',N'Devengo',17),(N'IncapacidadLaboral',N'Incapacidad por accidente de trabajo',N'Devengo',18),(N'LicenciaMP',N'Licencia de maternidad o paternidad',N'Devengo',19),(N'LicenciaR',N'Licencia remunerada',N'Devengo',20),(N'LicenciaNR',N'Licencia no remunerada',N'Devengo',21),
(N'BonificacionS',N'Bonificación salarial',N'Devengo',22),(N'BonificacionNS',N'Bonificación no salarial',N'Devengo',23),(N'AuxilioS',N'Auxilio salarial',N'Devengo',24),(N'AuxilioNS',N'Auxilio no salarial',N'Devengo',25),(N'OtroConceptoS',N'Otro concepto salarial',N'Devengo',26),(N'OtroConceptoNS',N'Otro concepto no salarial',N'Devengo',27),(N'Comision',N'Comisión',N'Devengo',28),(N'PagoTercero',N'Pago a tercero',N'Devengo',29),(N'Anticipo',N'Anticipo de nómina',N'Devengo',30),(N'Dotacion',N'Dotación',N'Devengo',31),(N'ApoyoSost',N'Apoyo de sostenimiento',N'Devengo',32),(N'Teletrabajo',N'Teletrabajo',N'Devengo',33),(N'BonifRetiro',N'Bonificación por retiro',N'Devengo',34),(N'Indemnizacion',N'Indemnización',N'Devengo',35),(N'Reintegro',N'Reintegro al trabajador',N'Devengo',36),
(N'Salud',N'Salud',N'Deduccion',50),(N'FondoPension',N'Fondo de pensión',N'Deduccion',51),(N'FondoSP',N'Fondo de solidaridad pensional',N'Deduccion',52),(N'Sindicato',N'Sindicato',N'Deduccion',53),(N'SancionPublic',N'Sanción pública',N'Deduccion',54),(N'SancionPriv',N'Sanción privada',N'Deduccion',55),(N'Libranza',N'Libranza',N'Deduccion',56),(N'PagoTerceroDeduccion',N'Pago a tercero descontado',N'Deduccion',57),(N'AnticipoDeduccion',N'Anticipo descontado',N'Deduccion',58),(N'OtraDeduccion',N'Otra deducción',N'Deduccion',59),(N'PensionVoluntaria',N'Pensión voluntaria',N'Deduccion',60),(N'RetencionFuente',N'Retención en la fuente',N'Deduccion',61),(N'AFC',N'Ahorro para fomento a la construcción',N'Deduccion',62),(N'Cooperativa',N'Cooperativa',N'Deduccion',63),(N'EmbargoFiscal',N'Embargo',N'Deduccion',64),(N'PlanComplementarios',N'Plan complementario de salud',N'Deduccion',65),(N'Educacion',N'Educación',N'Deduccion',66),(N'ReintegroDeduccion',N'Reintegro a la empresa',N'Deduccion',67),(N'Deuda',N'Deuda con la empresa',N'Deduccion',68)
)x(Etiqueta,Nombre,Naturaleza,Orden) ON d.Etiqueta=x.Etiqueta
WHEN MATCHED AND(d.Nombre<>x.Nombre OR d.Orden<>x.Orden) THEN UPDATE SET Nombre=x.Nombre,Orden=x.Orden
WHEN NOT MATCHED THEN INSERT(Etiqueta,Nombre,Naturaleza,Orden) VALUES(x.Etiqueta,x.Nombre,x.Naturaleza,x.Orden);
-- Clasificación inicial de los conceptos. Solo agrega los que faltan: lo que se cambie en la pantalla se conserva.
-- Las prestaciones se pagan con el concepto de su provisión.
INSERT dbo.NmConceptoElectronico(ConceptoId,Etiqueta)
SELECT c.Id,x.Etiqueta FROM(VALUES
(N'DV01',N'Basico'),(N'DV14',N'Basico'),(N'DV03',N'Transporte'),(N'DV04',N'ApoyoSost'),(N'DV64',N'ApoyoSost'),(N'DV05',N'HRN'),(N'DV06',N'HRDDF'),(N'DV07',N'HRNDF'),(N'DV08',N'HED'),(N'DV09',N'HEN'),(N'DV10',N'HEDDF'),(N'DV11',N'HENDF'),(N'DV12',N'OtroConceptoS'),(N'DV66',N'OtroConceptoS'),(N'DV70',N'OtroConceptoS'),(N'DV67',N'OtroConceptoNS'),(N'DV16',N'Comision'),(N'DV17',N'AuxilioNS'),(N'DV20',N'LicenciaNR'),(N'DV21',N'LicenciaR'),(N'DV71',N'LicenciaR'),(N'DV52',N'LicenciaMP'),(N'DV24',N'VacacionesCompensadas'),(N'DV25',N'VacacionesComunes'),(N'DV28',N'Primas'),(N'DV29',N'Cesantias'),(N'DV30',N'Cesantias'),(N'DV26',N'InteresesCesantias'),(N'DV40',N'InteresesCesantias'),(N'DV47',N'InteresesCesantias'),(N'DV32',N'Indemnizacion'),(N'PR-PRIMA',N'Primas'),(N'PR-CESANTIAS',N'Cesantias'),(N'PR-INTCES',N'InteresesCesantias'),(N'PR-VACACIONES',N'VacacionesCompensadas'),(N'DV33',N'BonificacionNS'),(N'DV68',N'BonificacionS'),(N'DV27',N'Reintegro'),(N'DV61',N'Reintegro'),(N'DV50',N'IncapacidadComun'),(N'DV51',N'IncapacidadComun'),(N'DV54',N'IncapacidadComun'),(N'DV55',N'IncapacidadComun'),(N'DV53',N'IncapacidadLaboral'),(N'DV59',N'IncapacidadProfesional'),
(N'DX01',N'RetencionFuente'),(N'DX79',N'RetencionFuente'),(N'DX02',N'Salud'),(N'DX03',N'FondoPension'),(N'DX05',N'FondoSP'),(N'DX09',N'PensionVoluntaria'),(N'DX12',N'PensionVoluntaria'),(N'DX07',N'Libranza'),(N'DX16',N'Libranza'),(N'DX68',N'Libranza'),(N'DX73',N'Libranza'),(N'DX74',N'Libranza'),(N'DX75',N'Libranza'),(N'DX76',N'Libranza'),(N'DX77',N'Libranza'),(N'DX78',N'Libranza'),(N'DX15',N'PlanComplementarios'),(N'DX61',N'AnticipoDeduccion'),(N'DX62',N'AnticipoDeduccion'),(N'DX63',N'Deuda'),(N'DX66',N'EmbargoFiscal'),(N'DX67',N'EmbargoFiscal'),(N'DX08',N'SancionPriv'),(N'DX65',N'SancionPriv'),(N'DX06',N'OtraDeduccion'),(N'DX10',N'OtraDeduccion'),(N'DX11',N'OtraDeduccion'),(N'DX13',N'OtraDeduccion'),(N'DX14',N'OtraDeduccion'),(N'DX17',N'OtraDeduccion'),(N'DX22',N'OtraDeduccion'),(N'DX25',N'OtraDeduccion'),(N'DX30',N'OtraDeduccion'),(N'DX69',N'OtraDeduccion'),(N'DX70',N'OtraDeduccion'),(N'DX71',N'OtraDeduccion'),(N'DX72',N'OtraDeduccion'),(N'DV72',N'OtraDeduccion')
)x(Codigo,Etiqueta) JOIN dbo.NmConcepto c ON c.Codigo=x.Codigo JOIN dbo.NmEtiquetaDian t ON t.Etiqueta=x.Etiqueta AND t.Naturaleza=CASE c.Naturaleza WHEN N'Provision' THEN N'Devengo' ELSE c.Naturaleza END
WHERE NOT EXISTS(SELECT 1 FROM dbo.NmConceptoElectronico k WHERE k.ConceptoId=c.Id);
INSERT dbo.NmNominaElectronica(EmpresaId) SELECT Id FROM dbo.NmEmpresa e WHERE NOT EXISTS(SELECT 1 FROM dbo.NmNominaElectronica n WHERE n.EmpresaId=e.Id);
-- La Institución está en Montería; se puede cambiar en la configuración de comprobantes.
UPDATE n SET MunicipioId=m.Id FROM dbo.NmNominaElectronica n JOIN dbo.vw_Nm_Empresa e ON e.Id=n.EmpresaId JOIN dbo.NmMunicipio m ON m.Codigo=N'23001' WHERE n.MunicipioId IS NULL AND dbo.fn_Nm_NitBase(e.Nit)=N'800215019';
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_DigitoNit(@Nit nvarchar(30)) RETURNS int
AS
BEGIN
 -- Dígito de verificación de la DIAN (módulo 11).
 IF @Nit IS NULL OR @Nit LIKE N'%[^0-9]%' OR LEN(@Nit) NOT BETWEEN 1 AND 15 RETURN NULL;
 DECLARE @r int=(SELECT SUM(CONVERT(int,SUBSTRING(REVERSE(@Nit),p,1))*f)%11 FROM(VALUES(1,3),(2,7),(3,13),(4,17),(5,19),(6,23),(7,29),(8,37),(9,41),(10,43),(11,47),(12,53),(13,59),(14,67),(15,71))x(p,f) WHERE p<=LEN(@Nit));
 RETURN CASE WHEN @r>1 THEN 11-@r ELSE @r END;
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_PrimeraPalabra(@Texto nvarchar(200)) RETURNS nvarchar(200)
AS
BEGIN
 -- Primer nombre o apellido; las partículas («de la», «del») van con la palabra que sigue.
 SET @Texto=LTRIM(RTRIM(@Texto));DECLARE @i int=1,@f int=CHARINDEX(N' ',@Texto+N' ');
 WHILE @f<=LEN(@Texto) AND UPPER(SUBSTRING(@Texto,@i,@f-@i)) IN(N'DE',N'DEL',N'LA',N'LAS',N'LOS',N'SAN',N'SANTA',N'') SELECT @i=@f+1,@f=CHARINDEX(N' ',@Texto+N' ',@f+1);
 RETURN LEFT(@Texto,@f-1);
END;
GO
-- Un resultado por contrato: las quincenas vigentes del mes más las prestaciones aprobadas que se pagan al colaborador.
CREATE OR ALTER FUNCTION dbo.fn_Nm_ComprobantesMes(@EmpresaId int,@Mes date) RETURNS TABLE
AS RETURN
WITH R AS(
 SELECT e.ContratoId,e.Devengos,e.Deducciones,e.Neto,l.Id LiquidacionId,e.Id EmpleadoLiquidacionId,CONVERT(int,NULL) PrestacionId,CASE WHEN l.Estado IN(N'Aprobada',N'Cerrada') THEN 1 ELSE 0 END Firme,p.Inicio,e.Salario,CONCAT(N'L',l.Id) Origen
 FROM dbo.NmPeriodo p JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id
 WHERE p.EmpresaId=@EmpresaId AND p.Fin BETWEEN DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1) AND EOMONTH(@Mes) AND l.Estado NOT IN(N'Reversada',N'Sustituida') AND l.EsPrueba=0
 UNION ALL
 SELECT e.ContratoId,e.Devengos,e.Deducciones,e.Neto,NULL,NULL,p.Id,1,p.Hasta,e.Salario,CONCAT(N'P',p.Id)
 FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado e ON e.PrestacionId=p.Id
 WHERE p.EmpresaId=@EmpresaId AND p.Hasta BETWEEN DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1) AND EOMONTH(@Mes) AND p.Estado=N'Aprobada' AND p.EsPrueba=0 AND p.Tipo<>N'Cesantias'),
O AS(SELECT *,ROW_NUMBER() OVER(PARTITION BY ContratoId ORDER BY CASE WHEN LiquidacionId IS NULL THEN 1 ELSE 0 END,Inicio DESC,LiquidacionId DESC) n FROM R)
SELECT ContratoId,SUM(Devengos) Devengos,SUM(Deducciones) Deducciones,SUM(Neto) Neto,MAX(CASE WHEN n=1 THEN LiquidacionId END) LiquidacionId,MAX(CASE WHEN n=1 THEN EmpleadoLiquidacionId END) EmpleadoLiquidacionId,MAX(PrestacionId) PrestacionId,MAX(CASE WHEN n=1 THEN Salario END) Salario,CONVERT(bit,MIN(Firme)) Aprobado,CONVERT(nvarchar(400),STRING_AGG(CONVERT(nvarchar(max),Origen),N',') WITHIN GROUP(ORDER BY Origen)) Origen
FROM O GROUP BY ContratoId;
GO
CREATE OR ALTER FUNCTION dbo.fn_Nm_LineasMes(@EmpresaId int,@Mes date) RETURNS TABLE
AS RETURN
 SELECT e.ContratoId,d.ConceptoId,d.Codigo,d.Nombre,d.Naturaleza,k.Etiqueta,d.Factor,CASE WHEN d.Metodo=N'Novedad' THEN(SELECT SUM(n.Cantidad) FROM dbo.NmNovedad n WHERE n.PeriodoId=l.PeriodoId AND n.ContratoId=e.ContratoId AND n.ConceptoId=d.ConceptoId) ELSE d.Cantidad END Cantidad,d.Valor,CONVERT(bit,0) Retiro
 FROM dbo.NmPeriodo p JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id LEFT JOIN dbo.NmConceptoElectronico k ON k.ConceptoId=d.ConceptoId
 WHERE p.EmpresaId=@EmpresaId AND p.Fin BETWEEN DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1) AND EOMONTH(@Mes) AND l.Estado NOT IN(N'Reversada',N'Sustituida') AND l.EsPrueba=0 AND d.Naturaleza IN(N'Devengo',N'Deduccion')
 UNION ALL
 SELECT e.ContratoId,d.ConceptoId,c.Codigo,d.Concepto,d.Naturaleza,k.Etiqueta,1,d.Dias,d.Valor,CONVERT(bit,CASE WHEN p.Tipo=N'Retiro' THEN 1 ELSE 0 END)
 FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado e ON e.PrestacionId=p.Id JOIN dbo.NmPrestacionLinea d ON d.PrestacionEmpleadoId=e.Id JOIN dbo.NmConcepto c ON c.Id=d.ConceptoId LEFT JOIN dbo.NmConceptoElectronico k ON k.ConceptoId=d.ConceptoId
 WHERE p.EmpresaId=@EmpresaId AND p.Hasta BETWEEN DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1) AND EOMONTH(@Mes) AND p.Estado=N'Aprobada' AND p.EsPrueba=0 AND NOT(p.IncluyeDias=1 AND d.Orden IN(0,40))
 UNION ALL
 -- Los días laborados que pagó la liquidación del contrato conservan su concepto, sus días y sus horas.
 SELECT e.ContratoId,x.ConceptoId,c.Codigo,c.Nombre,x.Naturaleza,k.Etiqueta,x.Factor,x.Cantidad,x.Valor,CONVERT(bit,0)
 FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado e ON e.PrestacionId=p.Id JOIN dbo.NmPrestacionDias x ON x.PrestacionId=p.Id JOIN dbo.NmConcepto c ON c.Id=x.ConceptoId LEFT JOIN dbo.NmConceptoElectronico k ON k.ConceptoId=x.ConceptoId
 WHERE p.EmpresaId=@EmpresaId AND p.Hasta BETWEEN DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1) AND EOMONTH(@Mes) AND p.Estado=N'Aprobada' AND p.EsPrueba=0;
GO
-- Totales del documento electrónico: los del comprobante más las cesantías consignadas al fondo, que la DIAN recibe en el mes de su corte.
CREATE OR ALTER FUNCTION dbo.fn_Nm_DocumentoMes(@EmpresaId int,@Mes date) RETURNS TABLE
AS RETURN
 SELECT m.ContratoId,m.Devengos+ISNULL(z.Valor,0) Devengos,m.Deducciones,m.Neto+ISNULL(z.Valor,0) Neto,m.Salario,m.Aprobado,CONVERT(nvarchar(400),m.Origen+ISNULL(z.Origen,N'')) Origen
 FROM dbo.fn_Nm_ComprobantesMes(@EmpresaId,@Mes) m OUTER APPLY(SELECT SUM(e.Neto) Valor,STRING_AGG(N',P'+CONVERT(nvarchar(12),p.Id),N'') WITHIN GROUP(ORDER BY p.Id) Origen FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado e ON e.PrestacionId=p.Id
  WHERE e.ContratoId=m.ContratoId AND p.EmpresaId=@EmpresaId AND p.Hasta BETWEEN DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1) AND EOMONTH(@Mes) AND p.Estado=N'Aprobada' AND p.EsPrueba=0 AND p.Tipo=N'Cesantias')z;
GO
-- Listado del mes. Sin mes, abre el último con resultados.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ComprobantesMes @UsuarioId int,@EmpresaId int=NULL,@Mes date=NULL,@Estado nvarchar(20)=NULL,@Buscar nvarchar(100)=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Consultar';
 IF @EmpresaId IS NULL SELECT TOP(1) @EmpresaId=e.Id FROM dbo.vw_Nm_Empresa e ORDER BY CASE WHEN EXISTS(SELECT 1 FROM dbo.NmPeriodo p JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id WHERE p.EmpresaId=e.Id) THEN 0 ELSE 1 END,e.Nombre;
 IF @Mes IS NULL SELECT @Mes=MAX(p.Fin) FROM dbo.NmPeriodo p JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id WHERE p.EmpresaId=@EmpresaId AND l.EsPrueba=0 AND l.Estado NOT IN(N'Reversada',N'Sustituida');
 SET @Mes=ISNULL(@Mes,CONVERT(date,SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time'));SET @Mes=DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1);SET @Buscar=NULLIF(LTRIM(RTRIM(@Buscar)),N'');
 SELECT Id,Nombre,CONVERT(bit,CASE WHEN Id=@EmpresaId THEN 1 ELSE 0 END) Seleccionada,@Mes Mes FROM dbo.vw_Nm_Empresa ORDER BY Nombre;
 SELECT m.*,c.Numero Contrato,k.TipoIdentificacion,k.Identificacion,LTRIM(RTRIM(k.Nombres))+N' '+LTRIM(RTRIM(k.Apellidos)) Nombre,k.Correo,d.Numero Documento,CASE WHEN d.Id IS NULL THEN N'Sin generar' WHEN d.Estado=N'Pendiente' AND(d.Origen<>t.Origen OR d.Total<>t.Neto) THEN N'Por actualizar' WHEN d.Estado=N'Pendiente' AND d.XmlFirmado IS NOT NULL THEN N'Firmado' ELSE d.Estado END DocumentoEstado,v.Estado EnvioEstado,CONVERT(datetime2(0),ISNULL(v.Terminado,v.Creado) AT TIME ZONE N'SA Pacific Standard Time') EnvioFecha,v.Destinatario EnvioCorreo,CONVERT(bit,CASE WHEN v.Total<>m.Neto THEN 1 ELSE 0 END) EnvioAnterior
 INTO #Listado FROM dbo.fn_Nm_ComprobantesMes(@EmpresaId,@Mes) m JOIN dbo.fn_Nm_DocumentoMes(@EmpresaId,@Mes) t ON t.ContratoId=m.ContratoId JOIN dbo.NmContrato c ON c.Id=m.ContratoId JOIN dbo.NmEmpleado k ON k.Id=c.EmpleadoId
 LEFT JOIN dbo.NmDocumentoElectronico d ON d.EmpresaId=@EmpresaId AND d.Mes=@Mes AND d.ContratoId=m.ContratoId
 OUTER APPLY(SELECT TOP(1) x.* FROM dbo.NmComprobanteEnvio x WHERE x.EmpresaId=@EmpresaId AND x.Mes=@Mes AND x.ContratoId=m.ContratoId ORDER BY x.Creado DESC)v;
 SELECT * FROM #Listado WHERE(@Buscar IS NULL OR NOT EXISTS(SELECT 1 FROM STRING_SPLIT(@Buscar,N' ') p WHERE p.value<>N'' AND CHARINDEX(p.value COLLATE Latin1_General_CI_AI,CONCAT(Nombre,N' ',Identificacion,N' ',Contrato,N' ',Documento) COLLATE Latin1_General_CI_AI)=0))
 AND(@Estado IS NULL OR @Estado=N'Aprobado' AND Aprobado=1 OR @Estado=N'SinAprobar' AND Aprobado=0 OR @Estado=N'Enviado' AND EnvioEstado=N'Enviado' OR @Estado=N'SinEnviar' AND ISNULL(EnvioEstado,N'')<>N'Enviado') ORDER BY Nombre,Contrato;
 SELECT l.Id,p.Codigo,p.Inicio Desde,p.Fin Hasta,l.Secuencia,l.Estado,l.Neto,CONVERT(bit,CASE WHEN l.Estado IN(N'Reversada',N'Sustituida') THEN 0 ELSE 1 END) Vigente FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId=@EmpresaId AND p.Fin BETWEEN @Mes AND EOMONTH(@Mes) ORDER BY Vigente DESC,p.Inicio,l.Id DESC;
 SELECT ISNULL(n.ExigeAprobada,N'S') ExigeAprobada,(SELECT COUNT(*) FROM #Listado) Total,(SELECT STRING_AGG(CONVERT(nvarchar(max),x.Nombre),N', ') FROM(SELECT DISTINCT Codigo+N' '+Nombre Nombre FROM dbo.fn_Nm_LineasMes(@EmpresaId,@Mes) WHERE Valor<>0 AND Etiqueta IS NULL)x) SinClasificar,CONVERT(bit,CASE WHEN EXISTS(SELECT 1 FROM dbo.NmFirmaElectronica f WHERE f.EmpresaId=@EmpresaId) THEN 1 ELSE 0 END) FirmaLista FROM(SELECT 1 x)u LEFT JOIN dbo.NmNominaElectronica n ON n.EmpresaId=@EmpresaId;
END;
GO
-- Arma el documento soporte (NominaIndividual, anexo técnico 1.0). {FechaGen} y {HoraGen} se completan al guardarlo.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ArmarNominaElectronica @EmpresaId int,@Mes date,@ContratoId int,@Prefijo nvarchar(10),@Consecutivo int,@Xml nvarchar(max) OUTPUT
AS
BEGIN
 SET NOCOUNT ON;SET @Mes=DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1);
 DECLARE @FinMes date=EOMONTH(@Mes),@Dev decimal(18,2),@Ded decimal(18,2),@Total decimal(18,2),@Salario decimal(18,2),@Quien nvarchar(260),@Falta nvarchar(1500),@SaludPct decimal(9,2),@PensionPct decimal(9,2),@Ibc decimal(18,2);
 SELECT @Dev=Devengos,@Ded=Deducciones,@Total=Neto,@Salario=Salario FROM dbo.fn_Nm_DocumentoMes(@EmpresaId,@Mes) WHERE ContratoId=@ContratoId;
 IF @Total IS NULL THROW 51004,N'El colaborador no tiene resultados en el mes.',1;
 SELECT @Quien=k.Nombres+N' '+k.Apellidos FROM dbo.NmContrato c JOIN dbo.NmEmpleado k ON k.Id=c.EmpleadoId WHERE c.Id=@ContratoId;
 SELECT Codigo,MAX(Nombre) Nombre,Naturaleza,CASE WHEN Retiro=1 AND Etiqueta=N'VacacionesComunes' THEN N'VacacionesCompensadas' ELSE Etiqueta END Etiqueta,MAX(Factor) Factor,CONVERT(decimal(18,2),SUM(ISNULL(Cantidad,0))) Cantidad,CONVERT(decimal(18,2),SUM(Valor)) Valor
 INTO #NeLineas FROM dbo.fn_Nm_LineasMes(@EmpresaId,@Mes) WHERE ContratoId=@ContratoId AND(Valor<>0 OR Etiqueta=N'LicenciaNR' AND Cantidad>0) GROUP BY Codigo,Naturaleza,CASE WHEN Retiro=1 AND Etiqueta=N'VacacionesComunes' THEN N'VacacionesCompensadas' ELSE Etiqueta END,CASE WHEN Etiqueta LIKE N'H%' THEN Factor ELSE 1 END;
 SELECT @Falta=STRING_AGG(CONVERT(nvarchar(max),Codigo+N' '+Nombre),N', ') FROM #NeLineas WHERE Etiqueta IS NULL;
 IF @Falta IS NOT NULL BEGIN SET @Falta=LEFT(N'Clasifica estos conceptos en la configuración de comprobantes antes de generar el XML: '+@Falta,1400)+N'.';THROW 51003,@Falta,1;END;
 IF @Dev<>(SELECT ISNULL(SUM(Valor),0) FROM #NeLineas WHERE Naturaleza=N'Devengo') OR @Ded<>(SELECT ISNULL(SUM(Valor),0) FROM #NeLineas WHERE Naturaleza=N'Deduccion')
 BEGIN SET @Falta=LEFT(N'Los conceptos de '+@Quien+N' no suman lo mismo que su comprobante. Vuelve a calcular la nómina del mes.',1400);THROW 51024,@Falta,1;END;
 SELECT @SaludPct=SaludEmpleado,@PensionPct=PensionEmpleado FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Mes);
 SELECT @Ibc=SUM(e.IBC) FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE e.ContratoId=@ContratoId AND p.EmpresaId=@EmpresaId AND p.Fin BETWEEN @Mes AND @FinMes AND l.EsPrueba=0 AND l.Estado NOT IN(N'Reversada',N'Sustituida');
 -- Fechas de cada ausencia dentro del mes.
 SELECT Tipo,CASE WHEN MIN(Inicio)<@Mes THEN @Mes ELSE MIN(Inicio) END Inicio,CASE WHEN MAX(Fin)>@FinMes THEN @FinMes ELSE MAX(Fin) END Fin INTO #NeFechas FROM(SELECT CASE a.Tipo WHEN N'Vacaciones' THEN N'VacacionesComunes' WHEN N'IncapacidadGeneral' THEN N'IncapacidadComun' WHEN N'MaternidadPaternidad' THEN N'LicenciaMP' WHEN N'LicenciaRemunerada' THEN N'LicenciaR' WHEN N'Luto' THEN N'LicenciaR' WHEN N'LicenciaNoRemunerada' THEN N'LicenciaNR' END Tipo,a.Inicio,a.Fin
  FROM dbo.NmAusenciaPeriodo a JOIN dbo.NmPeriodo p ON p.Id=a.PeriodoId WHERE a.ContratoId=@ContratoId AND p.EmpresaId=@EmpresaId AND p.Fin BETWEEN @Mes AND @FinMes AND a.Inicio<=@FinMes AND a.Fin>=@Mes)f WHERE Tipo IS NOT NULL GROUP BY Tipo;
 DECLARE @Devengados xml=(SELECT
  (SELECT CONVERT(int,ISNULL(SUM(CASE WHEN Etiqueta IN(N'Basico',N'ApoyoSost') THEN Cantidad END),0)) [@DiasTrabajados],CONVERT(decimal(18,2),ISNULL(SUM(CASE WHEN Etiqueta=N'Basico' THEN Valor END),0)) [@SueldoTrabajado] FROM #NeLineas FOR XML PATH(N'Basico'),TYPE),
  (SELECT SUM(Valor) [@AuxilioTransporte] FROM #NeLineas WHERE Etiqueta=N'Transporte' HAVING SUM(Valor)<>0 FOR XML PATH(N'Transporte'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),(Factor-1)*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HED' FOR XML PATH(N'HED'),ROOT(N'HEDs'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),(Factor-1)*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HEN' FOR XML PATH(N'HEN'),ROOT(N'HENs'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),Factor*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HRN' FOR XML PATH(N'HRN'),ROOT(N'HRNs'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),(Factor-1)*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HEDDF' FOR XML PATH(N'HEDDF'),ROOT(N'HEDDFs'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),Factor*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HRDDF' FOR XML PATH(N'HRDDF'),ROOT(N'HRDDFs'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),(Factor-1)*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HENDF' FOR XML PATH(N'HENDF'),ROOT(N'HENDFs'),TYPE),
  (SELECT Cantidad [@Cantidad],CONVERT(decimal(9,2),Factor*100) [@Porcentaje],Valor [@Pago] FROM #NeLineas WHERE Etiqueta=N'HRNDF' FOR XML PATH(N'HRNDF'),ROOT(N'HRNDFs'),TYPE),
  (SELECT(SELECT f.Inicio [@FechaInicio],f.Fin [@FechaFin],CONVERT(int,ROUND(v.Cantidad,0)) [@Cantidad],v.Valor [@Pago] FROM(SELECT SUM(Cantidad) Cantidad,SUM(Valor) Valor FROM #NeLineas WHERE Etiqueta=N'VacacionesComunes' HAVING COUNT(*)>0)v LEFT JOIN #NeFechas f ON f.Tipo=N'VacacionesComunes' FOR XML PATH(N'VacacionesComunes'),TYPE),
   (SELECT CONVERT(int,ROUND(SUM(Cantidad),0)) [@Cantidad],SUM(Valor) [@Pago] FROM #NeLineas WHERE Etiqueta=N'VacacionesCompensadas' HAVING COUNT(*)>0 FOR XML PATH(N'VacacionesCompensadas'),TYPE) WHERE EXISTS(SELECT 1 FROM #NeLineas WHERE Etiqueta LIKE N'Vacaciones%') FOR XML PATH(N'Vacaciones'),TYPE),
  (SELECT CONVERT(int,ROUND(SUM(CASE WHEN Etiqueta=N'Primas' THEN Cantidad ELSE 0 END),0)) [@Cantidad],SUM(CASE WHEN Etiqueta=N'Primas' THEN Valor ELSE 0 END) [@Pago],NULLIF(SUM(CASE WHEN Etiqueta=N'PrimasNS' THEN Valor ELSE 0 END),0) [@PagoNS] FROM #NeLineas WHERE Etiqueta IN(N'Primas',N'PrimasNS') HAVING COUNT(*)>0 FOR XML PATH(N'Primas'),TYPE),
  (SELECT SUM(CASE WHEN Etiqueta=N'Cesantias' THEN Valor ELSE 0 END) [@Pago],CONVERT(decimal(9,2),12) [@Porcentaje],SUM(CASE WHEN Etiqueta=N'InteresesCesantias' THEN Valor ELSE 0 END) [@PagoIntereses] FROM #NeLineas WHERE Etiqueta IN(N'Cesantias',N'InteresesCesantias') HAVING COUNT(*)>0 FOR XML PATH(N'Cesantias'),TYPE),
  (SELECT f.Inicio [@FechaInicio],f.Fin [@FechaFin],CONVERT(int,ROUND(v.Cantidad,0)) [@Cantidad],CASE v.Etiqueta WHEN N'IncapacidadComun' THEN 1 WHEN N'IncapacidadProfesional' THEN 2 ELSE 3 END [@Tipo],v.Valor [@Pago] FROM(SELECT Etiqueta,SUM(Cantidad) Cantidad,SUM(Valor) Valor FROM #NeLineas WHERE Etiqueta LIKE N'Incapacidad%' GROUP BY Etiqueta)v LEFT JOIN #NeFechas f ON f.Tipo=v.Etiqueta ORDER BY v.Etiqueta FOR XML PATH(N'Incapacidad'),ROOT(N'Incapacidades'),TYPE),
  (SELECT(SELECT f.Inicio [@FechaInicio],f.Fin [@FechaFin],CONVERT(int,ROUND(v.Cantidad,0)) [@Cantidad],v.Valor [@Pago] FROM(SELECT SUM(Cantidad) Cantidad,SUM(Valor) Valor FROM #NeLineas WHERE Etiqueta=N'LicenciaMP' HAVING COUNT(*)>0)v LEFT JOIN #NeFechas f ON f.Tipo=N'LicenciaMP' FOR XML PATH(N'LicenciaMP'),TYPE),
   (SELECT f.Inicio [@FechaInicio],f.Fin [@FechaFin],CONVERT(int,ROUND(v.Cantidad,0)) [@Cantidad],v.Valor [@Pago] FROM(SELECT SUM(Cantidad) Cantidad,SUM(Valor) Valor FROM #NeLineas WHERE Etiqueta=N'LicenciaR' HAVING COUNT(*)>0)v LEFT JOIN #NeFechas f ON f.Tipo=N'LicenciaR' FOR XML PATH(N'LicenciaR'),TYPE),
   (SELECT f.Inicio [@FechaInicio],f.Fin [@FechaFin],CONVERT(int,ROUND(v.Cantidad,0)) [@Cantidad] FROM(SELECT SUM(Cantidad) Cantidad FROM #NeLineas WHERE Etiqueta=N'LicenciaNR' HAVING COUNT(*)>0)v LEFT JOIN #NeFechas f ON f.Tipo=N'LicenciaNR' FOR XML PATH(N'LicenciaNR'),TYPE) WHERE EXISTS(SELECT 1 FROM #NeLineas WHERE Etiqueta LIKE N'Licencia%') FOR XML PATH(N'Licencias'),TYPE),
  (SELECT CASE WHEN Etiqueta=N'BonificacionS' THEN Valor END [@BonificacionS],CASE WHEN Etiqueta=N'BonificacionNS' THEN Valor END [@BonificacionNS] FROM #NeLineas WHERE Etiqueta IN(N'BonificacionS',N'BonificacionNS') FOR XML PATH(N'Bonificacion'),ROOT(N'Bonificaciones'),TYPE),
  (SELECT CASE WHEN Etiqueta=N'AuxilioS' THEN Valor END [@AuxilioS],CASE WHEN Etiqueta=N'AuxilioNS' THEN Valor END [@AuxilioNS] FROM #NeLineas WHERE Etiqueta IN(N'AuxilioS',N'AuxilioNS') FOR XML PATH(N'Auxilio'),ROOT(N'Auxilios'),TYPE),
  (SELECT Nombre [@DescripcionConcepto],CASE WHEN Etiqueta=N'OtroConceptoS' THEN Valor END [@ConceptoS],CASE WHEN Etiqueta=N'OtroConceptoNS' THEN Valor END [@ConceptoNS] FROM #NeLineas WHERE Etiqueta IN(N'OtroConceptoS',N'OtroConceptoNS') FOR XML PATH(N'OtroConcepto'),ROOT(N'OtrosConceptos'),TYPE),
  (SELECT Valor [text()] FROM #NeLineas WHERE Etiqueta=N'Comision' FOR XML PATH(N'Comision'),ROOT(N'Comisiones'),TYPE),
  (SELECT Valor [text()] FROM #NeLineas WHERE Etiqueta=N'PagoTercero' FOR XML PATH(N'PagoTercero'),ROOT(N'PagosTerceros'),TYPE),
  (SELECT Valor [text()] FROM #NeLineas WHERE Etiqueta=N'Anticipo' FOR XML PATH(N'Anticipo'),ROOT(N'Anticipos'),TYPE),
  (SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Dotacion') Dotacion,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'ApoyoSost') ApoyoSost,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Teletrabajo') Teletrabajo,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'BonifRetiro') BonifRetiro,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Indemnizacion') Indemnizacion,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Reintegro') Reintegro
  FOR XML PATH(N'Devengados'),TYPE);
 DECLARE @Deducciones xml=(SELECT
  (SELECT CASE WHEN SUM(Valor)>0 THEN @SaludPct ELSE 0.00 END [@Porcentaje],ISNULL(SUM(Valor),0.00) [@Deduccion] FROM #NeLineas WHERE Etiqueta=N'Salud' FOR XML PATH(N'Salud'),TYPE),
  (SELECT CASE WHEN SUM(Valor)>0 THEN @PensionPct ELSE 0.00 END [@Porcentaje],ISNULL(SUM(Valor),0.00) [@Deduccion] FROM #NeLineas WHERE Etiqueta=N'FondoPension' FOR XML PATH(N'FondoPension'),TYPE),
  (SELECT CONVERT(decimal(9,2),CASE WHEN @Ibc>0 THEN ROUND(SUM(Valor)*100/@Ibc,1) ELSE 0 END) [@Porcentaje],SUM(Valor) [@DeduccionSP] FROM #NeLineas WHERE Etiqueta=N'FondoSP' HAVING COUNT(*)>0 FOR XML PATH(N'FondoSP'),TYPE),
  (SELECT CONVERT(decimal(9,2),CASE WHEN @Salario>0 THEN Valor*100/@Salario ELSE 0 END) [@Porcentaje],Valor [@Deduccion] FROM #NeLineas WHERE Etiqueta=N'Sindicato' FOR XML PATH(N'Sindicato'),ROOT(N'Sindicatos'),TYPE),
  (SELECT CASE WHEN Etiqueta=N'SancionPublic' THEN Valor ELSE 0.00 END [@SancionPublic],CASE WHEN Etiqueta=N'SancionPriv' THEN Valor ELSE 0.00 END [@SancionPriv] FROM #NeLineas WHERE Etiqueta LIKE N'Sancion%' FOR XML PATH(N'Sancion'),ROOT(N'Sanciones'),TYPE),
  (SELECT Nombre [@Descripcion],Valor [@Deduccion] FROM #NeLineas WHERE Etiqueta=N'Libranza' FOR XML PATH(N'Libranza'),ROOT(N'Libranzas'),TYPE),
  (SELECT Valor [text()] FROM #NeLineas WHERE Etiqueta=N'PagoTerceroDeduccion' FOR XML PATH(N'PagoTercero'),ROOT(N'PagosTerceros'),TYPE),
  (SELECT Valor [text()] FROM #NeLineas WHERE Etiqueta=N'AnticipoDeduccion' FOR XML PATH(N'Anticipo'),ROOT(N'Anticipos'),TYPE),
  (SELECT Valor [text()] FROM #NeLineas WHERE Etiqueta=N'OtraDeduccion' FOR XML PATH(N'OtraDeduccion'),ROOT(N'OtrasDeducciones'),TYPE),
  (SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'PensionVoluntaria') PensionVoluntaria,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'RetencionFuente') RetencionFuente,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'AFC') AFC,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Cooperativa') Cooperativa,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'EmbargoFiscal') EmbargoFiscal,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'PlanComplementarios') PlanComplementarios,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Educacion') Educacion,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'ReintegroDeduccion') Reintegro,(SELECT SUM(Valor) FROM #NeLineas WHERE Etiqueta=N'Deuda') Deuda
  FOR XML PATH(N'Deducciones'),TYPE);
 DECLARE @Pagos xml=(SELECT DISTINCT CONVERT(nvarchar(10),Fecha,23) [text()] FROM(
  SELECT ISNULL(g.Fecha,p.Pago) Fecha FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId OUTER APPLY(SELECT MAX(q.Fecha) Fecha FROM dbo.NmPago q JOIN dbo.NmPagoDetalle d ON d.PagoId=q.Id WHERE q.Origen=N'Liquidacion' AND q.OrigenId=l.Id AND q.Estado=N'Pagado' AND d.ContratoId=e.ContratoId)g
   WHERE e.ContratoId=@ContratoId AND p.EmpresaId=@EmpresaId AND p.Fin BETWEEN @Mes AND @FinMes AND l.EsPrueba=0 AND l.Estado NOT IN(N'Reversada',N'Sustituida')
  UNION SELECT ISNULL(g.Fecha,p.Hasta) FROM dbo.NmPrestacion p JOIN dbo.NmPrestacionEmpleado e ON e.PrestacionId=p.Id OUTER APPLY(SELECT MAX(q.Fecha) Fecha FROM dbo.NmPago q JOIN dbo.NmPagoDetalle d ON d.PagoId=q.Id WHERE q.Origen=N'Prestacion' AND q.OrigenId=p.Id AND q.Estado=N'Pagado' AND d.ContratoId=e.ContratoId)g
   WHERE e.ContratoId=@ContratoId AND p.EmpresaId=@EmpresaId AND p.Hasta BETWEEN @Mes AND @FinMes AND p.Estado=N'Aprobada' AND p.EsPrueba=0 AND p.Tipo<>N'Cesantias')f ORDER BY 1 FOR XML PATH(N'FechaPago'),ROOT(N'FechasPagos'),TYPE);
 DECLARE @Doc xml;
 SELECT @Doc=(SELECT
  c.Inicio [Periodo/@FechaIngreso],r.Retiro [Periodo/@FechaRetiro],@Mes [Periodo/@FechaLiquidacionInicio],CASE WHEN DAY(@FinMes)=31 AND ISNULL(DAY(r.Retiro),0)<>31 THEN DATEADD(DAY,-1,@FinMes) ELSE @FinMes END [Periodo/@FechaLiquidacionFin],dbo.fn_Nm_Dias30(c.Inicio,ISNULL(r.Retiro,@FinMes)) [Periodo/@TiempoLaborado],N'{FechaGen}' [Periodo/@FechaGen],
  c.Numero [NumeroSecuenciaXML/@CodigoTrabajador],@Prefijo [NumeroSecuenciaXML/@Prefijo],@Consecutivo [NumeroSecuenciaXML/@Consecutivo],@Prefijo+CONVERT(nvarchar(12),@Consecutivo) [NumeroSecuenciaXML/@Numero],
  N'CO' [LugarGeneracionXML/@Pais],LEFT(me.Codigo,2) [LugarGeneracionXML/@DepartamentoEstado],me.Codigo [LugarGeneracionXML/@MunicipioCiudad],N'es' [LugarGeneracionXML/@Idioma],
  em.Nombre [ProveedorXML/@RazonSocial],nit.Nit [ProveedorXML/@NIT],nit.Dv [ProveedorXML/@DV],N'' [ProveedorXML/@SoftwareID],N'' [ProveedorXML/@SoftwareSC],
  N'' CodigoQR,
  N'V1.0: Documento Soporte de Pago de Nómina Electrónica' [InformacionGeneral/@Version],n.Ambiente [InformacionGeneral/@Ambiente],N'102' [InformacionGeneral/@TipoXML],N'{FechaGen}' [InformacionGeneral/@FechaGen],N'{HoraGen}' [InformacionGeneral/@HoraGen],CASE WHEN c.Periodicidad=N'Quincenal' THEN 4 ELSE 5 END [InformacionGeneral/@PeriodoNomina],N'COP' [InformacionGeneral/@TipoMoneda],0 [InformacionGeneral/@TRM],N'' [InformacionGeneral/@CUNE],N'CUNE-SHA384' [InformacionGeneral/@EncripCUNE],
  em.Nombre [Empleador/@RazonSocial],nit.Nit [Empleador/@NIT],nit.Dv [Empleador/@DV],N'CO' [Empleador/@Pais],LEFT(me.Codigo,2) [Empleador/@DepartamentoEstado],me.Codigo [Empleador/@MunicipioCiudad],em.Direccion [Empleador/@Direccion],
  COALESCE(NULLIF(vi.CodigoExterno,N''),CASE vi.Codigo WHEN N'7' THEN N'12' WHEN N'8' THEN N'19' ELSE N'01' END) [Trabajador/@TipoTrabajador],CASE WHEN co.CotizaPension=0 AND ISNULL(vi.Codigo,N'') NOT IN(N'7',N'8',N'9') THEN N'01' ELSE N'00' END [Trabajador/@SubTipoTrabajador],CASE WHEN co.AltoRiesgo=1 THEN N'true' ELSE N'false' END [Trabajador/@AltoRiesgoPension],
  CASE UPPER(k.TipoIdentificacion) WHEN N'RC' THEN N'11' WHEN N'TI' THEN N'12' WHEN N'TE' THEN N'21' WHEN N'CE' THEN N'22' WHEN N'NIT' THEN N'31' WHEN N'PA' THEN N'41' WHEN N'PEP' THEN N'47' WHEN N'PPT' THEN N'48' ELSE N'13' END [Trabajador/@TipoDocumento],k.Identificacion [Trabajador/@NumeroDocumento],
  UPPER(a.Uno) [Trabajador/@PrimerApellido],UPPER(LTRIM(STUFF(LTRIM(k.Apellidos),1,LEN(a.Uno),N''))) [Trabajador/@SegundoApellido],UPPER(b.Uno) [Trabajador/@PrimerNombre],NULLIF(UPPER(LTRIM(STUFF(LTRIM(k.Nombres),1,LEN(b.Uno),N''))),N'') [Trabajador/@OtrosNombres],
  N'CO' [Trabajador/@LugarTrabajoPais],LEFT(mt.Codigo,2) [Trabajador/@LugarTrabajoDepartamentoEstado],mt.Codigo [Trabajador/@LugarTrabajoMunicipioCiudad],em.Direccion [Trabajador/@LugarTrabajoDireccion],CASE WHEN c.TipoSalario=N'Integral' THEN N'true' ELSE N'false' END [Trabajador/@SalarioIntegral],
  COALESCE(NULLIF(tc.CodigoExterno,N''),CASE WHEN vi.Codigo IN(N'7',N'8') THEN N'4' WHEN vi.Codigo=N'9' THEN N'5' WHEN tc.Nombre LIKE N'Indef%' THEN N'2' WHEN tc.Nombre LIKE N'%obra%' THEN N'3' ELSE N'1' END) [Trabajador/@TipoContrato],CONVERT(decimal(18,0),@Salario) [Trabajador/@Sueldo],
  1 [Pago/@Forma],CASE WHEN cu.Cuenta IS NOT NULL THEN N'42' ELSE N'ZZZ' END [Pago/@Metodo],CASE WHEN cu.Cuenta IS NOT NULL THEN ba.Nombre END [Pago/@Banco],CASE WHEN cu.Cuenta IS NOT NULL THEN CASE WHEN c.TipoCuenta LIKE N'Corr%' THEN N'CORRIENTE' ELSE N'AHORRO' END END [Pago/@TipoCuenta],cu.Cuenta [Pago/@NumeroCuenta],
  @Pagos,@Devengados,@Deducciones,0 Redondeo,@Dev DevengadosTotal,@Ded DeduccionesTotal,@Total ComprobanteTotal
  FOR XML PATH(N'NominaIndividual'),TYPE)
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado k ON k.Id=c.EmpleadoId JOIN dbo.vw_Nm_Empresa em ON em.Id=@EmpresaId JOIN dbo.NmNominaElectronica n ON n.EmpresaId=@EmpresaId JOIN dbo.vw_Nm_CondicionContrato co ON co.ContratoId=c.Id
 LEFT JOIN dbo.NmMunicipio me ON me.Id=n.MunicipioId LEFT JOIN dbo.NmMunicipio mt ON mt.Id=ISNULL(c.MunicipioId,n.MunicipioId) LEFT JOIN dbo.NmCatalogo vi ON vi.Id=c.VinculacionId LEFT JOIN dbo.NmCatalogo tc ON tc.Id=c.TipoContratoId LEFT JOIN dbo.NmCatalogo ba ON ba.Id=c.BancoId
 CROSS APPLY(SELECT CASE WHEN n.MetodoPago=N'42' AND ba.Id IS NOT NULL THEN NULLIF(c.Cuenta,N'') END Cuenta)cu
 CROSS APPLY(SELECT dbo.fn_Nm_NitBase(em.Nit) Nit,dbo.fn_Nm_DigitoNit(dbo.fn_Nm_NitBase(em.Nit)) Dv)nit
 CROSS APPLY(SELECT CASE WHEN c.Fin BETWEEN @Mes AND @FinMes AND(c.RetiroId IS NOT NULL OR c.Activo=0) THEN c.Fin END Retiro)r
 CROSS APPLY(SELECT dbo.fn_Nm_PrimeraPalabra(k.Apellidos) Uno)a CROSS APPLY(SELECT dbo.fn_Nm_PrimeraPalabra(k.Nombres) Uno)b WHERE c.Id=@ContratoId;
 IF @Doc IS NULL OR @Doc.value(N'(/NominaIndividual/Empleador/@DV)[1]',N'nvarchar(5)') IS NULL OR @Doc.value(N'(/NominaIndividual/Empleador/@MunicipioCiudad)[1]',N'nvarchar(5)') IS NULL OR ISNULL(@Doc.value(N'(/NominaIndividual/Empleador/@Direccion)[1]',N'nvarchar(200)'),N'')=N''
  THROW 51003,N'Completa el NIT y la dirección de la empresa, y su municipio en la configuración de comprobantes, antes de generar el XML.',1;
 -- Los espacios de nombres, el CUNE, el código QR y la firma se agregan al firmar.
 SET @Xml=CONVERT(nvarchar(max),@Doc);
END;
GO
-- Genera o actualiza los documentos del mes y devuelve sus XML. Conserva el número y no cambia los que ya se hayan enviado.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_PrepararNominaElectronica @UsuarioId int,@EmpresaId int,@Mes date,@ContratoId int=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Exportar';
 SET @Mes=DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1);
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 SELECT m.*,k.Apellidos,k.Nombres INTO #NeMes FROM dbo.fn_Nm_DocumentoMes(@EmpresaId,@Mes) m JOIN dbo.NmContrato c ON c.Id=m.ContratoId JOIN dbo.NmEmpleado k ON k.Id=c.EmpleadoId WHERE @ContratoId IS NULL OR m.ContratoId=@ContratoId;
 IF NOT EXISTS(SELECT 1 FROM #NeMes) THROW 51004,N'El mes no tiene comprobantes para generar.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmNominaElectronica WHERE EmpresaId=@EmpresaId) INSERT dbo.NmNominaElectronica(EmpresaId) VALUES(@EmpresaId);
 DECLARE @C int,@Id int,@Prefijo nvarchar(10),@Numero int,@Estado nvarchar(20),@Xml nvarchar(max),@Previo nvarchar(max),@Generado datetimeoffset,@Ahora datetimeoffset=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time',@Listo nvarchar(max);
 DECLARE c CURSOR LOCAL STATIC FOR SELECT ContratoId FROM #NeMes ORDER BY Apellidos,Nombres,ContratoId;OPEN c;FETCH NEXT FROM c INTO @C;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SELECT @Id=NULL,@Estado=NULL,@Previo=NULL,@Xml=NULL;SELECT @Id=Id,@Prefijo=Prefijo,@Numero=Consecutivo,@Estado=Estado,@Previo=Xml,@Generado=Generado FROM dbo.NmDocumentoElectronico WHERE EmpresaId=@EmpresaId AND Mes=@Mes AND ContratoId=@C;
  IF @Id IS NULL OR @Estado IN(N'Pendiente',N'Rechazado')
  BEGIN
   IF @Id IS NULL UPDATE dbo.NmNominaElectronica SET @Prefijo=Prefijo,@Numero=Siguiente,Siguiente=Siguiente+1 WHERE EmpresaId=@EmpresaId;
   EXEC dbo.usp_Nm_ArmarNominaElectronica @EmpresaId,@Mes,@C,@Prefijo,@Numero,@Xml OUTPUT;
   -- Si nada cambió conserva la fecha de generación.
   SET @Generado=@Generado AT TIME ZONE N'SA Pacific Standard Time';
   SET @Listo=CASE WHEN @Id IS NOT NULL THEN REPLACE(REPLACE(@Xml,N'{FechaGen}',CONVERT(nvarchar(10),@Generado,23)),N'{HoraGen}',CONVERT(nvarchar(8),@Generado,108)+N'-05:00') END;
   IF @Id IS NULL OR @Listo<>@Previo COLLATE Latin1_General_100_BIN2
   BEGIN
    SET @Listo=REPLACE(REPLACE(@Xml,N'{FechaGen}',CONVERT(nvarchar(10),@Ahora,23)),N'{HoraGen}',CONVERT(nvarchar(8),@Ahora,108)+N'-05:00');
    IF @Id IS NULL BEGIN INSERT dbo.NmDocumentoElectronico(EmpresaId,Mes,ContratoId,Prefijo,Consecutivo,Devengos,Deducciones,Total,Origen,Xml,Generado,UsuarioId) SELECT @EmpresaId,@Mes,@C,@Prefijo,@Numero,Devengos,Deducciones,Neto,Origen,@Listo,@Ahora,@UsuarioId FROM #NeMes WHERE ContratoId=@C;SET @Id=CONVERT(int,SCOPE_IDENTITY());END
    ELSE UPDATE d SET Devengos=m.Devengos,Deducciones=m.Deducciones,Total=m.Neto,Origen=m.Origen,Xml=@Listo,Generado=@Ahora,UsuarioId=@UsuarioId,Estado=N'Pendiente',Cune=NULL,XmlFirmado=NULL,Firmado=NULL FROM dbo.NmDocumentoElectronico d JOIN #NeMes m ON m.ContratoId=d.ContratoId WHERE d.Id=@Id;
    INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmDocumentoElectronico',Id,CASE WHEN @Previo IS NULL THEN N'Generar' ELSE N'Actualizar' END,(SELECT d.Numero,d.Mes,d.ContratoId,d.Devengos,d.Deducciones,d.Total,d.Origen FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmDocumentoElectronico d WHERE Id=@Id;
   END
   ELSE UPDATE d SET Origen=m.Origen FROM dbo.NmDocumentoElectronico d JOIN #NeMes m ON m.ContratoId=d.ContratoId WHERE d.Id=@Id AND d.Origen<>m.Origen;
  END;
  FETCH NEXT FROM c INTO @C;
 END;CLOSE c;DEALLOCATE c;
 COMMIT;
 SELECT d.Numero,k.Identificacion,d.Estado,d.Xml,d.XmlFirmado,d.Id,d.Version FROM dbo.NmDocumentoElectronico d JOIN #NeMes m ON m.ContratoId=d.ContratoId JOIN dbo.NmContrato c ON c.Id=d.ContratoId JOIN dbo.NmEmpleado k ON k.Id=c.EmpleadoId WHERE d.EmpresaId=@EmpresaId AND d.Mes=@Mes ORDER BY d.Consecutivo;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_IniciarEnvioComprobante @UsuarioId int,@Id uniqueidentifier,@EmpresaId int,@Mes date,@ContratoId int
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Crear';
 SET @Mes=DATEFROMPARTS(YEAR(@Mes),MONTH(@Mes),1);
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Neto decimal(18,2),@Aprobado bit,@L int,@E int,@P int,@Correo nvarchar(150),@Nombre nvarchar(250),@Error nvarchar(400);
 SELECT @Neto=m.Neto,@Aprobado=m.Aprobado,@L=m.LiquidacionId,@E=m.EmpleadoLiquidacionId,@P=m.PrestacionId,@Correo=NULLIF(LTRIM(RTRIM(k.Correo)),N''),@Nombre=LTRIM(RTRIM(k.Nombres))+N' '+LTRIM(RTRIM(k.Apellidos)) FROM dbo.fn_Nm_ComprobantesMes(@EmpresaId,@Mes) m JOIN dbo.NmContrato c ON c.Id=m.ContratoId JOIN dbo.NmEmpleado k ON k.Id=c.EmpleadoId WHERE m.ContratoId=@ContratoId;
 IF @Neto IS NULL THROW 51004,N'El colaborador no tiene comprobante en el mes.',1;
 IF @Aprobado=0 AND NOT EXISTS(SELECT 1 FROM dbo.NmNominaElectronica WHERE EmpresaId=@EmpresaId AND ExigeAprobada=N'N') THROW 51005,N'La nómina del mes está sin aprobar. Apruébala antes de enviar comprobantes, o cambia ese parámetro en la configuración.',1;
 IF @Correo IS NULL OR @Correo NOT LIKE N'%_@_%._%' OR @Correo LIKE N'% %' BEGIN SET @Error=@Nombre+N' no tiene un correo válido. Actualiza su ficha.';THROW 51003,@Error,1;END;
 IF EXISTS(SELECT 1 FROM dbo.NmComprobanteEnvio WHERE Id=@Id) THROW 51006,N'Este envío ya se registró. Actualiza el listado para ver su resultado.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmComprobanteEnvio WHERE EmpresaId=@EmpresaId AND Mes=@Mes AND ContratoId=@ContratoId AND Estado=N'Enviando' AND Creado>DATEADD(minute,-3,SYSDATETIMEOFFSET())) THROW 51006,N'Ya hay un envío en curso para este colaborador.',1;
 UPDATE dbo.NmComprobanteEnvio SET Estado=N'Por confirmar',Detalle=N'El envío se interrumpió antes de conocer el resultado.',Terminado=SYSDATETIMEOFFSET() WHERE EmpresaId=@EmpresaId AND Mes=@Mes AND ContratoId=@ContratoId AND Estado=N'Enviando';
 INSERT dbo.NmComprobanteEnvio(Id,EmpresaId,Mes,ContratoId,Destinatario,Total,Estado,UsuarioId,Creado) VALUES(@Id,@EmpresaId,@Mes,@ContratoId,@Correo,@Neto,N'Enviando',@UsuarioId,SYSDATETIMEOFFSET());
 COMMIT;
 SELECT @Correo Correo,@Nombre Nombre,@L LiquidacionId,@E EmpleadoLiquidacionId,@P PrestacionId,@Neto Neto,n.Asunto,n.Mensaje FROM dbo.NmNominaElectronica n WHERE n.EmpresaId=@EmpresaId;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_TerminarEnvioComprobante @UsuarioId int,@Id uniqueidentifier,@Estado nvarchar(20),@Detalle nvarchar(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Crear';
 IF @Estado NOT IN(N'Enviado',N'Fallido',N'Por confirmar') THROW 51003,N'Resultado de envío inválido.',1;
 UPDATE dbo.NmComprobanteEnvio SET Estado=@Estado,Detalle=@Detalle,Terminado=SYSDATETIMEOFFSET() WHERE Id=@Id AND Estado=N'Enviando';
 IF @@ROWCOUNT=0 THROW 51004,N'El envío no está en curso.',1;
 SELECT @Id Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarNominaElectronica @UsuarioId int,@EmpresaId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Consultar';
 IF @EmpresaId IS NULL SELECT TOP(1) @EmpresaId=e.Id FROM dbo.vw_Nm_Empresa e ORDER BY CASE WHEN EXISTS(SELECT 1 FROM dbo.NmPeriodo p JOIN dbo.NmLiquidacion l ON l.PeriodoId=p.Id WHERE p.EmpresaId=e.Id) THEN 0 ELSE 1 END,e.Nombre;
 SELECT e.Id EmpresaId,e.Nombre,e.Nit,n.Prefijo,n.Siguiente,n.Ambiente,n.MunicipioId,n.ExigeAprobada,n.MetodoPago,n.Asunto,n.Mensaje,n.Version,f.SoftwareId,f.Titular,CONVERT(date,f.Vence AT TIME ZONE N'SA Pacific Standard Time') Vence FROM dbo.vw_Nm_Empresa e JOIN dbo.NmNominaElectronica n ON n.EmpresaId=e.Id LEFT JOIN dbo.NmFirmaElectronica f ON f.EmpresaId=e.Id WHERE e.Id=@EmpresaId;
 SELECT Id,Codigo,Nombre+N' · '+Departamento Nombre FROM dbo.NmMunicipio ORDER BY dbo.NmMunicipio.Nombre,Departamento;
 SELECT Etiqueta,Nombre,Naturaleza FROM dbo.NmEtiquetaDian ORDER BY Orden;
 SELECT c.Id,c.Codigo,c.Nombre,CASE c.Naturaleza WHEN N'Provision' THEN N'Devengo' ELSE c.Naturaleza END Naturaleza,k.Etiqueta FROM dbo.NmConcepto c LEFT JOIN dbo.NmConceptoElectronico k ON k.ConceptoId=c.Id WHERE c.Naturaleza IN(N'Devengo',N'Deduccion',N'Provision') AND c.Activo=1 ORDER BY CASE WHEN k.Etiqueta IS NULL THEN 0 ELSE 1 END,CASE c.Naturaleza WHEN N'Deduccion' THEN 1 ELSE 0 END,c.Codigo;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarNominaElectronica @UsuarioId int,@EmpresaId int,@Version binary(8),@Prefijo nvarchar(10),@Siguiente int,@Ambiente nvarchar(1),@MunicipioId int,@ExigeAprobada nvarchar(1),@Asunto nvarchar(150),@Mensaje nvarchar(2000),@MetodoPago nvarchar(3)=N'ZZZ'
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 SET @Prefijo=UPPER(LTRIM(RTRIM(@Prefijo)));DECLARE @Antes nvarchar(max)=(SELECT * FROM dbo.NmNominaElectronica WHERE EmpresaId=@EmpresaId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF ISNULL(@Prefijo,N'')=N'' OR @Prefijo LIKE N'%[^A-Z0-9]%' THROW 51003,N'El prefijo lleva solo letras y números.',1;
 IF ISNULL(@Siguiente,0)<1 OR EXISTS(SELECT 1 FROM dbo.NmDocumentoElectronico WHERE EmpresaId=@EmpresaId AND Prefijo=@Prefijo AND Consecutivo>=@Siguiente) THROW 51003,N'El siguiente número debe ser mayor que el último utilizado con ese prefijo.',1;
 IF ISNULL(@Ambiente,N'') NOT IN(N'1',N'2') OR ISNULL(@ExigeAprobada,N'') NOT IN(N'S',N'N') OR ISNULL(@MetodoPago,N'') NOT IN(N'ZZZ',N'42') OR NOT EXISTS(SELECT 1 FROM dbo.NmMunicipio WHERE Id=@MunicipioId) OR ISNULL(LTRIM(RTRIM(@Asunto)),N'')=N'' OR ISNULL(LTRIM(RTRIM(@Mensaje)),N'')=N'' THROW 51003,N'Completa ambiente, municipio, asunto y mensaje.',1;
 UPDATE dbo.NmNominaElectronica SET Prefijo=@Prefijo,Siguiente=@Siguiente,Ambiente=@Ambiente,MunicipioId=@MunicipioId,ExigeAprobada=@ExigeAprobada,MetodoPago=@MetodoPago,Asunto=REPLACE(REPLACE(LTRIM(RTRIM(@Asunto)),NCHAR(13),N''),NCHAR(10),N' '),Mensaje=LTRIM(RTRIM(@Mensaje)) WHERE EmpresaId=@EmpresaId AND Version=@Version;
 IF @@ROWCOUNT=0 THROW 51002,N'La configuración cambió. Vuelve a abrirla antes de guardar.',1;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmNominaElectronica',@EmpresaId,N'Editar',@Antes,(SELECT * FROM dbo.NmNominaElectronica WHERE EmpresaId=@EmpresaId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 COMMIT;SELECT @EmpresaId Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Recibe [{"Id":1,"Etiqueta":"Basico"}] con todos los conceptos de la pantalla; solo registra los que cambian.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarConceptosElectronicos @UsuarioId int,@Conceptos nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Editar';
 IF ISJSON(@Conceptos)<>1 THROW 51003,N'La clasificación enviada no es válida.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 SELECT x.Id,NULLIF(x.Etiqueta,N'') Etiqueta,k.Etiqueta Antes INTO #NeCambios FROM OPENJSON(@Conceptos) WITH(Id int,Etiqueta nvarchar(40))x LEFT JOIN dbo.NmConceptoElectronico k ON k.ConceptoId=x.Id WHERE ISNULL(NULLIF(x.Etiqueta,N''),N'-')<>ISNULL(k.Etiqueta,N'-');
 IF EXISTS(SELECT 1 FROM #NeCambios x LEFT JOIN dbo.NmConcepto c ON c.Id=x.Id LEFT JOIN dbo.NmEtiquetaDian t ON t.Etiqueta=x.Etiqueta WHERE c.Id IS NULL OR x.Etiqueta IS NOT NULL AND(t.Etiqueta IS NULL OR t.Naturaleza<>CASE c.Naturaleza WHEN N'Provision' THEN N'Devengo' ELSE c.Naturaleza END)) THROW 51003,N'Un concepto tiene una clasificación que no corresponde a su naturaleza.',1;
 DELETE k FROM dbo.NmConceptoElectronico k JOIN #NeCambios x ON x.Id=k.ConceptoId;
 INSERT dbo.NmConceptoElectronico(ConceptoId,Etiqueta,UsuarioId) SELECT Id,Etiqueta,@UsuarioId FROM #NeCambios WHERE Etiqueta IS NOT NULL;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmConceptoElectronico',Id,N'Editar',Antes,Etiqueta FROM #NeCambios;
 DECLARE @n int=(SELECT COUNT(*) FROM #NeCambios);COMMIT;SELECT @n Cambios;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- PIN y certificado llegan cifrados; en NULL conservan los guardados.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarFirmaElectronica @UsuarioId int,@EmpresaId int,@SoftwareId nvarchar(36),@Pin nvarchar(max)=NULL,@Certificado varbinary(max)=NULL,@Titular nvarchar(300)=NULL,@Vence datetimeoffset=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Existe bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.NmFirmaElectronica WHERE EmpresaId=@EmpresaId) THEN 1 ELSE 0 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmEmpresa WHERE Id=@EmpresaId) THROW 51004,N'La empresa no existe.',1;
 IF TRY_CONVERT(uniqueidentifier,@SoftwareId) IS NULL THROW 51003,N'Escribe el identificador del software tal como aparece en el portal de la DIAN.',1;
 IF @Existe=0 AND(@Pin IS NULL OR @Certificado IS NULL) THROW 51003,N'La primera vez se necesitan el PIN del software y el certificado digital.',1;
 IF @Certificado IS NOT NULL AND(@Titular IS NULL OR @Vence IS NULL OR @Vence<=SYSDATETIMEOFFSET()) THROW 51003,N'El certificado digital está vencido.',1;
 IF @Existe=1 UPDATE dbo.NmFirmaElectronica SET SoftwareId=LOWER(@SoftwareId),Pin=ISNULL(@Pin,Pin),Certificado=ISNULL(@Certificado,Certificado),Titular=CASE WHEN @Certificado IS NULL THEN Titular ELSE @Titular END,Vence=CASE WHEN @Certificado IS NULL THEN Vence ELSE @Vence END,UsuarioId=@UsuarioId,Fecha=SYSDATETIMEOFFSET() WHERE EmpresaId=@EmpresaId;
 ELSE INSERT dbo.NmFirmaElectronica(EmpresaId,SoftwareId,Pin,Certificado,Titular,Vence,UsuarioId,Fecha) VALUES(@EmpresaId,LOWER(@SoftwareId),@Pin,@Certificado,@Titular,@Vence,@UsuarioId,SYSDATETIMEOFFSET());
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmFirmaElectronica',@EmpresaId,N'Editar',(SELECT f.SoftwareId,f.Titular,f.Vence,CASE WHEN @Pin IS NULL THEN N'N' ELSE N'S' END CambioPin,CASE WHEN @Certificado IS NULL THEN N'N' ELSE N'S' END CambioCertificado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmFirmaElectronica f WHERE f.EmpresaId=@EmpresaId;
 COMMIT;SELECT @EmpresaId Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Entrega los datos cifrados de la firma solo si el mes se puede firmar.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_IniciarFirmaElectronica @UsuarioId int,@EmpresaId int,@Mes date
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Aprobar';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmFirmaElectronica WHERE EmpresaId=@EmpresaId) THROW 51003,N'Registra el software y el certificado digital en la configuración de comprobantes antes de firmar.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmFirmaElectronica WHERE EmpresaId=@EmpresaId AND Vence<=SYSDATETIMEOFFSET()) THROW 51003,N'El certificado digital está vencido. Actualízalo en la configuración de comprobantes.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmNominaElectronica WHERE EmpresaId=@EmpresaId AND ExigeAprobada=N'S') AND EXISTS(SELECT 1 FROM dbo.fn_Nm_ComprobantesMes(@EmpresaId,@Mes) WHERE Aprobado=0) THROW 51003,N'La nómina del mes está sin aprobar. Apruébala antes de firmar los XML.',1;
 SELECT SoftwareId,Pin,Certificado FROM dbo.NmFirmaElectronica WHERE EmpresaId=@EmpresaId;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarXmlFirmado @UsuarioId int,@Id int,@Version binary(8),@Cune nvarchar(96),@Xml nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.comprobantes',N'Aprobar';
 IF LEN(ISNULL(@Cune,N''))<>96 OR ISNULL(@Xml,N'') NOT LIKE N'%SignatureValue%' THROW 51003,N'El XML firmado está incompleto.',1;
 BEGIN TRY BEGIN TRAN;
 UPDATE dbo.NmDocumentoElectronico SET Cune=@Cune,XmlFirmado=@Xml,Firmado=SYSDATETIMEOFFSET() WHERE Id=@Id AND Version=@Version AND Estado IN(N'Pendiente',N'Rechazado');
 IF @@ROWCOUNT=0 THROW 51002,N'El documento cambió mientras se firmaba. Vuelve a intentarlo.',1;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmDocumentoElectronico',Id,N'Firmar',(SELECT d.Numero,d.Cune FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmDocumentoElectronico d WHERE Id=@Id;
 COMMIT;SELECT @Id Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_GuardarFirmaElectronica TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_IniciarFirmaElectronica TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarXmlFirmado TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ComprobantesMes TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_PrepararNominaElectronica TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_IniciarEnvioComprobante TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_TerminarEnvioComprobante TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarNominaElectronica TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarNominaElectronica TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarConceptosElectronicos TO NmEjecutorProcesos;
GO
