-- Catálogo de conceptos de ORIGEN. El origen se consulta exclusivamente en lectura.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Instala los conceptos en SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.NmConceptoOrigen',N'U') IS NULL
 CREATE TABLE dbo.NmConceptoOrigen(
  OrigenId int NOT NULL PRIMARY KEY,
  ConceptoId int NOT NULL UNIQUE REFERENCES dbo.NmConcepto(Id),
  BaseOrigen nvarchar(128) NOT NULL,
  DatosOrigen nvarchar(max) NOT NULL CHECK(ISJSON(DatosOrigen)=1),
  CreadoEnSigav bit NOT NULL,
  Fecha datetimeoffset NOT NULL,
  UsuarioId int NOT NULL,
  Lote uniqueidentifier NOT NULL
 );
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ImportarConceptosOrigen @UsuarioId int,@Confirmar bit=0,@Datos nvarchar(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.conceptos',N'Crear';
 IF @Confirmar IS NULL THROW 51003,N'Indica si deseas confirmar la importación.',1;
 IF @Datos IS NULL SELECT @Datos=N'['+STRING_AGG(CONVERT(nvarchar(max),DatosOrigen),N',')+N']' FROM dbo.NmConceptoOrigen;
 IF ISJSON(@Datos)<>1 OR @Datos IS NULL THROW 51003,N'No hay una extracción válida de conceptos del origen de nómina.',1;
 SELECT c.id OrigenId,UPPER(LTRIM(RTRIM(c.codigo))) COLLATE DATABASE_DEFAULT Codigo,
  LTRIM(RTRIM(c.nombre)) COLLATE DATABASE_DEFAULT Nombre,
  CASE c.tipo WHEN 1 THEN N'Deduccion' WHEN 2 THEN N'Devengo' END Naturaleza,
  ISNULL(c.es_salarial,0) Salarial,
  c.DatosOrigen
 INTO #Fuente FROM OPENJSON(@Datos) j CROSS APPLY OPENJSON(j.value) WITH(id int,codigo nvarchar(max),nombre nvarchar(max),tipo int,es_salarial bit) campos
 CROSS APPLY(SELECT campos.id,campos.codigo,campos.nombre,campos.tipo,campos.es_salarial,j.value DatosOrigen)c;
 IF EXISTS(SELECT 1 FROM #Fuente WHERE NULLIF(Codigo,N'') IS NULL OR LEN(Codigo)>30 OR NULLIF(Nombre,N'') IS NULL OR LEN(Nombre)>150 OR Naturaleza IS NULL)
  THROW 51003,N'Hay conceptos de ORIGEN sin código, nombre o naturaleza admitida, o que superan la longitud permitida. No se importó ningún concepto.',1;
 IF EXISTS(SELECT Codigo FROM #Fuente GROUP BY Codigo HAVING COUNT(*)>1)
  THROW 51003,N'Hay códigos repetidos en ORIGEN. No se importó ningún concepto.',1;
 BEGIN TRY
 BEGIN TRANSACTION;EXEC dbo.usp_Nm_Bloqueo;
 IF EXISTS(SELECT 1 FROM dbo.NmConceptoOrigen s JOIN #Fuente f ON f.OrigenId=s.OrigenId JOIN dbo.NmConcepto n ON n.Id=s.ConceptoId WHERE n.Codigo<>f.Codigo)
 OR EXISTS(SELECT 1 FROM dbo.NmConceptoOrigen s JOIN dbo.NmConcepto n ON n.Id=s.ConceptoId JOIN #Fuente f ON f.Codigo=n.Codigo WHERE s.OrigenId<>f.OrigenId)
  THROW 51003,N'Cambió la correspondencia de un código ya importado. Revisa sus identificadores antes de continuar.',1;
 DECLARE @Total int=(SELECT COUNT(*) FROM #Fuente),@Existentes int=(SELECT COUNT(*) FROM #Fuente f JOIN dbo.NmConcepto n ON n.Codigo=f.Codigo),@Lote uniqueidentifier=NEWID();
 IF @Confirmar=0
 BEGIN
  SELECT @Total Origen,@Total-@Existentes PorIncorporar,@Existentes Existentes;
  COMMIT;RETURN;
 END;
 DECLARE @Nuevos TABLE(Id int PRIMARY KEY);
 INSERT dbo.NmConcepto(Codigo,Nombre,Naturaleza,Unidad,Salarial,BaseSeguridadSocial,BasePrestaciones,Descripcion,Activo)
 OUTPUT inserted.Id INTO @Nuevos
 SELECT f.Codigo,f.Nombre,f.Naturaleza,N'Valor',f.Salarial,0,0,
  CONCAT(N'Origen: ORIGEN Nómina / concepto #',f.OrigenId,N'. Indicador salarial conservado del origen. Revisar unidad y bases de seguridad social y prestaciones. Fórmulas originales conservadas como referencia; requieren adaptación y validación.'),1
 FROM #Fuente f WHERE NOT EXISTS(SELECT 1 FROM dbo.NmConcepto n WITH(UPDLOCK,HOLDLOCK) WHERE n.Codigo=f.Codigo);
 INSERT dbo.NmConceptoOrigen(OrigenId,ConceptoId,BaseOrigen,DatosOrigen,CreadoEnSigav,Fecha,UsuarioId,Lote)
 SELECT f.OrigenId,n.Id,N'nomina_externa',f.DatosOrigen,CASE WHEN nuevos.Id IS NULL THEN 0 ELSE 1 END,SYSDATETIMEOFFSET(),@UsuarioId,@Lote
 FROM #Fuente f JOIN dbo.NmConcepto n ON n.Codigo=f.Codigo LEFT JOIN @Nuevos nuevos ON nuevos.Id=n.Id
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NmConceptoOrigen s WHERE s.OrigenId=f.OrigenId);
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion)
 SELECT SYSDATETIMEOFFSET(),N'admin',N'NmConcepto',Id,N'ImportarOrigen' FROM @Nuevos;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmConcepto',n.Id,N'ImportarOrigen',
  (SELECT c.* FROM dbo.NmConcepto c WHERE c.Id=n.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
  CONCAT(N'Importación aditiva de conceptos del origen de nómina. Origen #',s.OrigenId,N'; lote ',CONVERT(nvarchar(36),@Lote),N'. Configuración original conservada sin ejecutar fórmulas.')
 FROM @Nuevos n JOIN dbo.NmConceptoOrigen s ON s.ConceptoId=n.Id;
 SELECT @Total Origen,(SELECT COUNT(*) FROM @Nuevos) Incorporados,@Existentes Conservados,
  (SELECT COUNT(*) FROM #Fuente WHERE Naturaleza=N'Devengo') Devengos,
  (SELECT COUNT(*) FROM #Fuente WHERE Naturaleza=N'Deduccion') Deducciones;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;THROW;
 END CATCH;
END;
