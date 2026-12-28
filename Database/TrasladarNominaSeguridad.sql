-- Traslado único de Nómina: copia las tablas Nm* de SigavNomina a SigavSeguridad con su estructura, datos e identificadores.
-- Solo lee SigavNomina. Se ejecuta dentro de la transacción de «--trasladar-nomina»; si las tablas ya están, no hace nada.
SET NOCOUNT ON;SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS OR CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) LIKE N'%SRVCCVC%'
 THROW 51140,N'El traslado de Nómina solo se ejecuta en la base SigavSeguridad del proyecto.',1;
IF OBJECT_ID(N'dbo.NmEmpleado',N'U') IS NOT NULL RETURN;
IF EXISTS(SELECT 1 FROM sys.tables WHERE name LIKE N'Nm%') THROW 51140,N'SigavSeguridad tiene tablas de Nómina incompletas. Revísalas antes de trasladar.',1;
IF DB_ID(N'SigavNomina') IS NULL THROW 51140,N'No está disponible la base SigavNomina para trasladar sus datos.',1;
IF EXISTS(SELECT 1 FROM SigavNomina.sys.foreign_keys f JOIN SigavNomina.sys.tables p ON p.object_id=f.parent_object_id JOIN SigavNomina.sys.tables r ON r.object_id=f.referenced_object_id
 WHERE p.name LIKE N'Nm%' AND r.name NOT LIKE N'Nm%')
 THROW 51140,N'Nómina depende de tablas ajenas al módulo. No se trasladó nada.',1;
DECLARE @N nchar(1)=NCHAR(10),@Sql nvarchar(max),@Tabla sysname,@Id int,@Columnas nvarchar(max),@Identidad bit,@Ultimo bigint,@Filas bigint,@Mensaje nvarchar(400),@Destino nvarchar(300);
CREATE TABLE #Tablas(Id int PRIMARY KEY,Nombre sysname NOT NULL,Columnas nvarchar(max) NOT NULL,Identidad bit NOT NULL,Ultimo bigint NULL);
INSERT #Tablas SELECT t.object_id,t.name,
 (SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),N',') WITHIN GROUP(ORDER BY c.column_id) FROM SigavNomina.sys.columns c WHERE c.object_id=t.object_id AND c.is_computed=0 AND c.system_type_id<>189),
 CASE WHEN i.object_id IS NULL THEN 0 ELSE 1 END,CONVERT(bigint,i.last_value)
FROM SigavNomina.sys.tables t LEFT JOIN SigavNomina.sys.identity_columns i ON i.object_id=t.object_id WHERE t.name LIKE N'Nm%' AND t.schema_id=SCHEMA_ID(N'dbo');
IF EXISTS(SELECT 1 FROM SigavNomina.sys.computed_columns c JOIN #Tablas t ON t.Id=c.object_id) THROW 51140,N'Hay columnas calculadas no previstas en el traslado.',1;

-- 1. Tablas, claves, restricciones y datos.
DECLARE tablas CURSOR LOCAL STATIC FOR SELECT Id,Nombre,Columnas,Identidad,Ultimo FROM #Tablas ORDER BY Nombre;
OPEN tablas;FETCH NEXT FROM tablas INTO @Id,@Tabla,@Columnas,@Identidad,@Ultimo;
WHILE @@FETCH_STATUS=0
BEGIN
 SELECT @Sql=N'CREATE TABLE dbo.'+QUOTENAME(@Tabla)+N'('+STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)+N' '+
  CASE WHEN ty.name=N'timestamp' THEN N'rowversion' WHEN ty.name IN(N'nvarchar',N'nchar') THEN ty.name+N'('+CASE WHEN c.max_length=-1 THEN N'max' ELSE CONVERT(nvarchar(10),c.max_length/2) END+N')'
   WHEN ty.name IN(N'varchar',N'char',N'varbinary',N'binary') THEN ty.name+N'('+CASE WHEN c.max_length=-1 THEN N'max' ELSE CONVERT(nvarchar(10),c.max_length) END+N')'
   WHEN ty.name IN(N'decimal',N'numeric') THEN ty.name+N'('+CONVERT(nvarchar(10),c.precision)+N','+CONVERT(nvarchar(10),c.scale)+N')'
   WHEN ty.name IN(N'datetimeoffset',N'datetime2',N'time') THEN ty.name+N'('+CONVERT(nvarchar(10),c.scale)+N')' ELSE ty.name END+
  CASE WHEN i.object_id IS NULL THEN N'' ELSE N' IDENTITY('+CONVERT(nvarchar(20),i.seed_value)+N','+CONVERT(nvarchar(20),i.increment_value)+N')' END+
  CASE WHEN c.is_nullable=1 THEN N' NULL' ELSE N' NOT NULL' END+
  CASE WHEN d.object_id IS NULL THEN N'' ELSE CASE WHEN d.is_system_named=1 THEN N'' ELSE N' CONSTRAINT '+QUOTENAME(d.name) END+N' DEFAULT '+d.definition END),N',') WITHIN GROUP(ORDER BY c.column_id)+N');'
 FROM SigavNomina.sys.columns c JOIN SigavNomina.sys.types ty ON ty.user_type_id=c.user_type_id
 LEFT JOIN SigavNomina.sys.identity_columns i ON i.object_id=c.object_id AND i.column_id=c.column_id
 LEFT JOIN SigavNomina.sys.default_constraints d ON d.object_id=c.default_object_id WHERE c.object_id=@Id;
 EXEC sys.sp_executesql @Sql;

 SET @Sql=N'INSERT dbo.'+QUOTENAME(@Tabla)+N'('+@Columnas+N') SELECT '+@Columnas+N' FROM SigavNomina.dbo.'+QUOTENAME(@Tabla)+N' WITH(TABLOCK,HOLDLOCK);';
 IF @Identidad=1 SET @Sql=N'SET IDENTITY_INSERT dbo.'+QUOTENAME(@Tabla)+N' ON;'+@Sql+N'SET IDENTITY_INSERT dbo.'+QUOTENAME(@Tabla)+N' OFF;';
 EXEC sys.sp_executesql @Sql;
 -- Los identificadores ya usados no se reutilizan: la auditoría los conserva.
 IF @Identidad=1 AND @Ultimo IS NOT NULL
 BEGIN
  SET @Sql=N'SELECT @F=COUNT_BIG(*) FROM dbo.'+QUOTENAME(@Tabla)+N';';EXEC sys.sp_executesql @Sql,N'@F bigint OUTPUT',@Filas OUTPUT;
  IF @Filas=0 SET @Ultimo+=1;
  SET @Destino=N'dbo.'+QUOTENAME(@Tabla);DBCC CHECKIDENT(@Destino,RESEED,@Ultimo) WITH NO_INFOMSGS;
 END;
 FETCH NEXT FROM tablas INTO @Id,@Tabla,@Columnas,@Identidad,@Ultimo;
END;
CLOSE tablas;

-- 2. Claves primarias y únicas, índices, comprobaciones y relaciones; validan los datos ya copiados.
SET @Sql=N'';
SELECT @Sql+=CASE WHEN i.is_primary_key=1 OR i.is_unique_constraint=1
  THEN N'ALTER TABLE dbo.'+QUOTENAME(t.Nombre)+N' ADD '+CASE WHEN k.is_system_named=1 THEN N'' ELSE N'CONSTRAINT '+QUOTENAME(i.name)+N' ' END+CASE WHEN i.is_primary_key=1 THEN N'PRIMARY KEY ' ELSE N'UNIQUE ' END+i.type_desc
  ELSE N'CREATE '+CASE WHEN i.is_unique=1 THEN N'UNIQUE ' ELSE N'' END+i.type_desc+N' INDEX '+QUOTENAME(i.name)+N' ON dbo.'+QUOTENAME(t.Nombre) END+
 N'('+(SELECT STRING_AGG(QUOTENAME(c.name)+CASE WHEN x.is_descending_key=1 THEN N' DESC' ELSE N'' END,N',') WITHIN GROUP(ORDER BY x.key_ordinal) FROM SigavNomina.sys.index_columns x JOIN SigavNomina.sys.columns c ON c.object_id=x.object_id AND c.column_id=x.column_id WHERE x.object_id=i.object_id AND x.index_id=i.index_id AND x.is_included_column=0)+N')'+
 ISNULL(N' INCLUDE('+(SELECT STRING_AGG(QUOTENAME(c.name),N',') WITHIN GROUP(ORDER BY x.index_column_id) FROM SigavNomina.sys.index_columns x JOIN SigavNomina.sys.columns c ON c.object_id=x.object_id AND c.column_id=x.column_id WHERE x.object_id=i.object_id AND x.index_id=i.index_id AND x.is_included_column=1)+N')',N'')+
 CASE WHEN i.has_filter=1 THEN N' WHERE '+i.filter_definition ELSE N'' END+N';'+@N
FROM SigavNomina.sys.indexes i JOIN #Tablas t ON t.Id=i.object_id LEFT JOIN SigavNomina.sys.key_constraints k ON k.parent_object_id=i.object_id AND k.unique_index_id=i.index_id
WHERE i.type IN(1,2) AND i.is_hypothetical=0;
EXEC sys.sp_executesql @Sql;
SET @Sql=N'';
SELECT @Sql+=N'ALTER TABLE dbo.'+QUOTENAME(t.Nombre)+N' WITH CHECK ADD '+CASE WHEN k.is_system_named=1 THEN N'' ELSE N'CONSTRAINT '+QUOTENAME(k.name)+N' ' END+N'CHECK '+k.definition+N';'+@N
FROM SigavNomina.sys.check_constraints k JOIN #Tablas t ON t.Id=k.parent_object_id;
SELECT @Sql+=N'ALTER TABLE dbo.'+QUOTENAME(t.Nombre)+N' WITH CHECK ADD '+CASE WHEN f.is_system_named=1 THEN N'' ELSE N'CONSTRAINT '+QUOTENAME(f.name)+N' ' END+N'FOREIGN KEY('+
 (SELECT STRING_AGG(QUOTENAME(c.name),N',') WITHIN GROUP(ORDER BY x.constraint_column_id) FROM SigavNomina.sys.foreign_key_columns x JOIN SigavNomina.sys.columns c ON c.object_id=x.parent_object_id AND c.column_id=x.parent_column_id WHERE x.constraint_object_id=f.object_id)+N') REFERENCES dbo.'+QUOTENAME(r.Nombre)+N'('+
 (SELECT STRING_AGG(QUOTENAME(c.name),N',') WITHIN GROUP(ORDER BY x.constraint_column_id) FROM SigavNomina.sys.foreign_key_columns x JOIN SigavNomina.sys.columns c ON c.object_id=x.referenced_object_id AND c.column_id=x.referenced_column_id WHERE x.constraint_object_id=f.object_id)+N') ON DELETE '+
 REPLACE(f.delete_referential_action_desc,N'_',N' ')+N' ON UPDATE '+REPLACE(f.update_referential_action_desc,N'_',N' ')+N';'+@N
FROM SigavNomina.sys.foreign_keys f JOIN #Tablas t ON t.Id=f.parent_object_id JOIN #Tablas r ON r.Id=f.referenced_object_id;
EXEC sys.sp_executesql @Sql;

-- 3. Comparación completa de origen y destino. La versión de concurrencia es propia de cada base y no se compara.
OPEN tablas;FETCH NEXT FROM tablas INTO @Id,@Tabla,@Columnas,@Identidad,@Ultimo;
WHILE @@FETCH_STATUS=0
BEGIN
 SET @Sql=N'IF (SELECT COUNT_BIG(*) FROM dbo.'+QUOTENAME(@Tabla)+N')<>(SELECT COUNT_BIG(*) FROM SigavNomina.dbo.'+QUOTENAME(@Tabla)+N')
  OR EXISTS(SELECT '+@Columnas+N' FROM SigavNomina.dbo.'+QUOTENAME(@Tabla)+N' EXCEPT SELECT '+@Columnas+N' FROM dbo.'+QUOTENAME(@Tabla)+N')
  OR EXISTS(SELECT '+@Columnas+N' FROM dbo.'+QUOTENAME(@Tabla)+N' EXCEPT SELECT '+@Columnas+N' FROM SigavNomina.dbo.'+QUOTENAME(@Tabla)+N') SET @D=1 ELSE SET @D=0;';
 DECLARE @Diferente bit;EXEC sys.sp_executesql @Sql,N'@D bit OUTPUT',@Diferente OUTPUT;
 IF @Diferente=1 BEGIN SET @Mensaje=N'La copia de '+@Tabla+N' no coincide con el origen. No se trasladó nada.';THROW 51140,@Mensaje,1;END;
 FETCH NEXT FROM tablas INTO @Id,@Tabla,@Columnas,@Identidad,@Ultimo;
END;
CLOSE tablas;DEALLOCATE tablas;

-- 4. Las liquidaciones y datos legales guardan la versión del registro que usaron: se llevan a la versión nueva si estaban vigentes.
EXEC(N'UPDATE l SET PeriodoVersion=n.Version FROM dbo.NmLiquidacion l JOIN SigavNomina.dbo.NmPeriodo a ON a.Id=l.PeriodoId AND a.Version=l.PeriodoVersion JOIN dbo.NmPeriodo n ON n.Id=a.Id;
UPDATE d SET BaseVersion=n.Version FROM dbo.NmDatoLegalPeriodo d JOIN SigavNomina.dbo.NmBasePeriodo a ON a.PeriodoId=d.PeriodoId AND a.ContratoId=d.ContratoId AND a.Version=d.BaseVersion JOIN dbo.NmBasePeriodo n ON n.Id=a.Id;');
