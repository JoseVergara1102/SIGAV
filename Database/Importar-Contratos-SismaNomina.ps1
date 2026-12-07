$ErrorActionPreference = 'Stop'
$config = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\appsettings.Development.json') -Raw | ConvertFrom-Json
$connectionString = $config.ConnectionStrings.SigavSeguridadContext -replace 'Encrypt=Optional', 'Encrypt=False'
$connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
$sql = @'
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @TiposInvalidos int=(SELECT COUNT_BIG(*) FROM sisma_nomina..empleado e JOIN sisma_nomina..contratos c ON c.id_empleado=e.id WHERE c.deshabilitar IN(1,0) AND c.id_tipo_de_contrato NOT IN(1,2,3));
 DECLARE @FechasInicioFaltantes int=(SELECT COUNT_BIG(*) FROM sisma_nomina..empleado e JOIN sisma_nomina..contratos c ON c.id_empleado=e.id WHERE c.deshabilitar IN(1,0) AND c.fecha_inicio_contrato IS NULL);
 DECLARE @FechasFinFijoFaltantes int=(SELECT COUNT_BIG(*) FROM sisma_nomina..empleado e JOIN sisma_nomina..contratos c ON c.id_empleado=e.id WHERE c.deshabilitar IN(1,0) AND c.id_tipo_de_contrato=1 AND c.fecha_vencimiento_contrato IS NULL);
 IF @TiposInvalidos>0 THROW 51001,N'Hay tipos de contrato de SISMA sin equivalencia configurada.',1;
 IF @FechasInicioFaltantes>0 OR @FechasFinFijoFaltantes>0 THROW 51002,N'Hay contratos sin fecha de inicio o contratos fijos sin fecha de vencimiento.',1;
 IF EXISTS(SELECT e.identificacion FROM sisma_nomina..empleado e JOIN sisma_nomina..contratos c ON c.id_empleado=e.id WHERE c.deshabilitar IN(1,0) GROUP BY e.identificacion HAVING COUNT(DISTINCT e.id)>1)
  THROW 51003,N'Hay identificaciones repetidas entre personas de SISMA; se detuvo la importación.',1;

 ;WITH UltimoContrato AS(
  SELECT e.id AS FuenteEmpleadoId,e.tipo_identificacion,e.identificacion,c.id_tipo_de_contrato,c.fecha_inicio_contrato,c.fecha_vencimiento_contrato,c.deshabilitar,
   ROW_NUMBER() OVER(PARTITION BY e.id ORDER BY c.fecha_inicio_contrato DESC,c.id DESC) AS rn
  FROM sisma_nomina..empleado e JOIN sisma_nomina..contratos c ON c.id_empleado=e.id
  WHERE c.deshabilitar IN(1,0)
 )
 SELECT u.FuenteEmpleadoId,u.identificacion,t.Id AS EmpleadoId,
  CASE u.id_tipo_de_contrato WHEN 1 THEN N'Fijo' WHEN 2 THEN N'Indefinido' WHEN 3 THEN N'ObraLabor' END AS Tipo,
  CONVERT(date,u.fecha_inicio_contrato) AS Inicio,
  CASE WHEN u.id_tipo_de_contrato=1 THEN CONVERT(date,u.fecha_vencimiento_contrato) ELSE NULL END AS Fin,
  CASE WHEN u.deshabilitar=1 THEN N'Finalizado' ELSE N'Activo' END AS Estado
 INTO #ContratosFuente
 FROM UltimoContrato u
 JOIN dbo.TiposIdentificacion ti ON ti.codigo=N'CC' AND ti.estado=1
 JOIN dbo.ThEmpleado t ON t.TipoIdentificacionId=ti.idTipoIdentificacion AND t.NumeroIdentificacion COLLATE DATABASE_DEFAULT=u.identificacion COLLATE DATABASE_DEFAULT
 WHERE u.rn=1;

 DECLARE @PersonasFuente int=(SELECT COUNT(DISTINCT e.id) FROM sisma_nomina..empleado e JOIN sisma_nomina..contratos c ON c.id_empleado=e.id WHERE c.deshabilitar IN(1,0));
 DECLARE @PersonasAsociadas int=(SELECT COUNT(*) FROM #ContratosFuente);
 IF @PersonasAsociadas<>@PersonasFuente THROW 51004,N'No se encontró ficha SIGAV para cada identificación de SISMA. No se insertó ningún contrato.',1;
 IF EXISTS(SELECT 1 FROM #ContratosFuente WHERE Inicio<'19000101' OR Inicio>'21001231') THROW 51005,N'Hay fechas de inicio fuera del rango admitido.',1;
 IF EXISTS(SELECT 1 FROM #ContratosFuente WHERE Tipo=N'Fijo' AND Fin<Inicio) THROW 51006,N'Hay un contrato fijo cuya fecha final precede al inicio.',1;
 IF EXISTS(SELECT 1 FROM #ContratosFuente s JOIN dbo.ThContrato c ON c.Numero=s.identificacion COLLATE DATABASE_DEFAULT AND c.EmpleadoId<>s.EmpleadoId)
  THROW 51007,N'El código de contrato de un colaborador ya pertenece a otra ficha.',1;

 DECLARE @Insertados TABLE(EmpleadoId int,Numero nvarchar(50),Tipo nvarchar(30),Inicio date,Fin date NULL,Estado nvarchar(30));
 INSERT dbo.ThContrato(EmpleadoId,Numero,Tipo,Inicio,Fin,Objeto,Estado)
 OUTPUT inserted.EmpleadoId,inserted.Numero,inserted.Tipo,inserted.Inicio,inserted.Fin,inserted.Estado INTO @Insertados
 SELECT f.EmpleadoId,f.identificacion,f.Tipo,f.Inicio,f.Fin,NULL,f.Estado
 FROM #ContratosFuente f
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ThContrato existing WHERE existing.EmpleadoId=f.EmpleadoId);
 DECLARE @InsertadosTotal int=@@ROWCOUNT;
 DECLARE @OmitidosExistentes int=@PersonasAsociadas-@InsertadosTotal;
 DECLARE @Actor nvarchar(50)=COALESCE((SELECT TOP(1) u.usuario FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol WHERE u.estado=1 AND r.estado=1 AND r.nombre=N'Administrador' ORDER BY u.idCliente),N'Sistema');
 DECLARE @Ahora datetimeoffset=TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00');
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues,Ip)
 SELECT @Ahora,@Actor,N'ThContrato',N'Added',i.Numero,NULL,
  (SELECT i.EmpleadoId,i.Numero,i.Tipo,i.Inicio,i.Fin,i.Estado,N'SISMA Nómina' AS Origen FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),NULL
 FROM @Insertados i;
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Antes,Despues,Ip)
 VALUES(@Ahora,@Actor,N'ThContrato',N'Importacion',N'SISMA-NOMINA',NULL,
  (SELECT @PersonasFuente AS PersonasFuente,@PersonasAsociadas AS FichasAsociadas,@InsertadosTotal AS ContratosInsertados,@OmitidosExistentes AS ContratosOmitidos,N'Para cada colaborador se utilizó el contrato con fecha de inicio más reciente.' AS Regla FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),NULL);
 COMMIT TRANSACTION;
 SELECT @PersonasFuente AS PersonasFuente,@PersonasAsociadas AS FichasAsociadas,@InsertadosTotal AS ContratosInsertados,@OmitidosExistentes AS ContratosOmitidos;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
'@
try {
 $connection.Open()
 $command = $connection.CreateCommand()
 $command.CommandTimeout = 120
 $command.CommandText = $sql
 $reader = $command.ExecuteReader()
 if (-not $reader.Read()) { throw 'La importación no devolvió el resumen esperado.' }
 Write-Output ("Personas fuente: {0}; fichas asociadas: {1}; contratos insertados: {2}; omitidos por ya existir: {3}." -f $reader['PersonasFuente'],$reader['FichasAsociadas'],$reader['ContratosInsertados'],$reader['ContratosOmitidos'])
 $reader.Close()
} finally {
 $connection.Dispose()
}
