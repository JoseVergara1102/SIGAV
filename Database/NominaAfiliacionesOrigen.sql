-- Afiliaciones y vinculación de los contratos activos de Sisma_Nomina (solo SELECT en el origen).
-- Completa vacíos y nunca reemplaza lo registrado en SIGAV; las diferencias se informan.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ImportarAfiliacionesOrigen @UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.empleados',N'Editar';
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.catalogos',N'Editar';
 IF DB_ID(N'Sisma_Nomina') IS NULL OR DB_ID(N'SismaContabilidad') IS NULL THROW 51003,N'Las bases Sisma_Nomina y SismaContabilidad deben estar disponibles en este servidor.',1;

 SELECT x.Tipo,LTRIM(RTRIM(x.Nombre)) COLLATE DATABASE_DEFAULT Nombre,NULLIF(LTRIM(RTRIM(x.Externo)),'') COLLATE DATABASE_DEFAULT Externo,
  -- Un tercero que no tiene NIT de empresa no puede ser la entidad: se omite.
  CASE WHEN LEN(RTRIM(t.numero_identificacion))=9 AND LEFT(t.numero_identificacion,1) IN('8','9') AND t.digito_verificacion IS NOT NULL THEN CONCAT(RTRIM(t.numero_identificacion),'-',t.digito_verificacion) END COLLATE DATABASE_DEFAULT Nit
 INTO #Entidades FROM(
  SELECT N'eps' Tipo,descripcion Nombre,codigo_externo Externo,id_tercero FROM Sisma_Nomina.dbo.eps UNION ALL
  SELECT N'pensiones',descripcion,codigo_externo,id_tercero FROM Sisma_Nomina.dbo.fondos_de_pension UNION ALL
  SELECT N'cesantias',descripcion,codigo_externo,id_tercero FROM Sisma_Nomina.dbo.fondos_de_cesantias UNION ALL
  SELECT N'cajas',descripcion,codigo_externo,id_tercero FROM Sisma_Nomina.dbo.cajas_de_compensacion UNION ALL
  SELECT N'arl',descripcion,codigo_externo,id_tercero FROM Sisma_Nomina.dbo.arl) x LEFT JOIN SismaContabilidad.dbo.Terceros t ON t.id=x.id_tercero;

 SELECT o.id OrigenId,c.Id ContratoId,e.Id EmpleadoId,
  (SELECT MIN(Id) FROM dbo.NmCatalogo WHERE Tipo=N'eps' AND Nombre=LTRIM(RTRIM(ep.descripcion)) COLLATE DATABASE_DEFAULT) EpsId,
  (SELECT MIN(Id) FROM dbo.NmCatalogo WHERE Tipo=N'pensiones' AND Nombre=LTRIM(RTRIM(fp.descripcion)) COLLATE DATABASE_DEFAULT) PensionId,
  (SELECT MIN(Id) FROM dbo.NmCatalogo WHERE Tipo=N'cesantias' AND Nombre=LTRIM(RTRIM(fc.descripcion)) COLLATE DATABASE_DEFAULT) CesantiasId,
  (SELECT MIN(Id) FROM dbo.NmCatalogo WHERE Tipo=N'cajas' AND Nombre=LTRIM(RTRIM(cc.descripcion)) COLLATE DATABASE_DEFAULT) CajaId,
  (SELECT MIN(Id) FROM dbo.NmCatalogo WHERE Tipo=N'arl' AND Nombre=LTRIM(RTRIM(ar.descripcion)) COLLATE DATABASE_DEFAULT) ArlId,
  (SELECT MIN(Id) FROM dbo.NmCatalogo WHERE Tipo=N'unidades' AND Nombre=LTRIM(RTRIM(uf.descripcion)) COLLATE DATABASE_DEFAULT) UnidadId,
  m.Id MunicipioId
 INTO #Contratos
 FROM Sisma_Nomina.dbo.contratos o JOIN Sisma_Nomina.dbo.empleado p ON p.id=o.id_empleado
 JOIN Sisma_Nomina.dbo.eps ep ON ep.id=o.id_eps JOIN Sisma_Nomina.dbo.unidades_funcionales uf ON uf.id=o.id_unidades_funcionales
 JOIN Sisma_Nomina.dbo.fondos_de_pension fp ON fp.id=o.id_fondos_de_pension JOIN Sisma_Nomina.dbo.fondos_de_cesantias fc ON fc.id=o.id_fondos_de_cesantias
 JOIN Sisma_Nomina.dbo.cajas_de_compensacion cc ON cc.id=o.id_cajas_de_compensacion JOIN Sisma_Nomina.dbo.arl ar ON ar.id=o.id_arl
 JOIN Sisma_Nomina.dbo.DivPolitica dp ON dp.id=o.id_DivPolitica LEFT JOIN dbo.NmMunicipio m ON m.Codigo=SUBSTRING(dp.codigo,3,5) COLLATE DATABASE_DEFAULT
 LEFT JOIN dbo.NmEmpleado e ON e.Identificacion=LTRIM(RTRIM(p.identificacion)) COLLATE DATABASE_DEFAULT AND NOT EXISTS(SELECT 1 FROM dbo.NmEmpleado x WHERE x.Identificacion=e.Identificacion AND x.Id<>e.Id)
 LEFT JOIN dbo.NmContrato c ON c.EmpleadoId=e.Id AND c.Activo=1 AND c.Inicio=CONVERT(date,o.fecha_inicio_contrato)
 WHERE o.deshabilitar=0 AND o.fecha_liquidacion IS NULL;
 IF EXISTS(SELECT 1 FROM #Contratos WHERE ContratoId IS NOT NULL GROUP BY ContratoId HAVING COUNT(*)>1) THROW 51003,N'El origen repite un contrato activo.',1;

 DECLARE @Traza TABLE(Entidad nvarchar(80),Id int,Antes nvarchar(max),PRIMARY KEY(Entidad,Id));
 BEGIN TRY
 BEGIN TRAN;
 EXEC dbo.usp_Nm_Bloqueo;
 INSERT @Traza SELECT N'NmCatalogo',k.Id,(SELECT k.CodigoExterno,k.Nit FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)
 FROM dbo.NmCatalogo k WITH(UPDLOCK,HOLDLOCK) JOIN #Entidades n ON n.Tipo=k.Tipo AND n.Nombre=k.Nombre WHERE (k.CodigoExterno IS NULL AND n.Externo IS NOT NULL) OR (k.Nit IS NULL AND n.Nit IS NOT NULL);
 UPDATE k SET CodigoExterno=COALESCE(k.CodigoExterno,n.Externo),Nit=COALESCE(k.Nit,n.Nit) FROM dbo.NmCatalogo k JOIN #Entidades n ON n.Tipo=k.Tipo AND n.Nombre=k.Nombre JOIN @Traza t ON t.Entidad=N'NmCatalogo' AND t.Id=k.Id;

 INSERT @Traza SELECT N'NmContrato',c.Id,(SELECT c.EpsId,c.PensionId,c.CesantiasId,c.CajaId,c.ArlId,c.UnidadId,c.MunicipioId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)
 FROM dbo.NmContrato c WITH(UPDLOCK,HOLDLOCK) JOIN #Contratos o ON o.ContratoId=c.Id
 WHERE (c.EpsId IS NULL AND o.EpsId IS NOT NULL) OR (c.PensionId IS NULL AND o.PensionId IS NOT NULL) OR (c.CesantiasId IS NULL AND o.CesantiasId IS NOT NULL) OR (c.CajaId IS NULL AND o.CajaId IS NOT NULL) OR (c.ArlId IS NULL AND o.ArlId IS NOT NULL) OR (c.UnidadId IS NULL AND o.UnidadId IS NOT NULL) OR (c.MunicipioId IS NULL AND o.MunicipioId IS NOT NULL);
 UPDATE c SET EpsId=COALESCE(c.EpsId,o.EpsId),PensionId=COALESCE(c.PensionId,o.PensionId),CesantiasId=COALESCE(c.CesantiasId,o.CesantiasId),CajaId=COALESCE(c.CajaId,o.CajaId),ArlId=COALESCE(c.ArlId,o.ArlId),UnidadId=COALESCE(c.UnidadId,o.UnidadId),MunicipioId=COALESCE(c.MunicipioId,o.MunicipioId)
 FROM dbo.NmContrato c JOIN #Contratos o ON o.ContratoId=c.Id JOIN @Traza t ON t.Entidad=N'NmContrato' AND t.Id=c.Id;

 -- El cargo del contrato activo completa la ficha que comparte Talento Humano.
 INSERT @Traza SELECT N'NmEmpleado',e.Id,(SELECT e.CargoId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)
 FROM dbo.NmEmpleado e WITH(UPDLOCK,HOLDLOCK) JOIN #Contratos o ON o.EmpleadoId=e.Id AND o.ContratoId IS NOT NULL WHERE e.CargoId IS NULL;
 UPDATE e SET CargoId=c.CargoId FROM dbo.NmEmpleado e JOIN #Contratos o ON o.EmpleadoId=e.Id JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN @Traza t ON t.Entidad=N'NmEmpleado' AND t.Id=e.Id;

 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion) SELECT SYSDATETIMEOFFSET(),N'admin',Entidad,Id,N'ImportarAfiliaciones' FROM @Traza;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,t.Entidad,t.Id,N'ImportarAfiliaciones',t.Antes,
  CASE t.Entidad WHEN N'NmCatalogo' THEN (SELECT k.CodigoExterno,k.Nit FROM dbo.NmCatalogo k WHERE k.Id=t.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)
  WHEN N'NmContrato' THEN (SELECT c.EpsId,c.PensionId,c.CesantiasId,c.CajaId,c.ArlId,c.UnidadId,c.MunicipioId FROM dbo.NmContrato c WHERE c.Id=t.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)
  ELSE (SELECT e.CargoId FROM dbo.NmEmpleado e WHERE e.Id=t.Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES) END,N'Datos tomados de los contratos activos de Sisma_Nomina.' FROM @Traza t;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
 END CATCH;
 SELECT COUNT(*) Contratos,COUNT(CASE WHEN o.ContratoId IS NULL THEN 1 END) SinContratoSigav,
  (SELECT COUNT(*) FROM @Traza WHERE Entidad=N'NmContrato') ContratosActualizados,(SELECT COUNT(*) FROM @Traza WHERE Entidad=N'NmEmpleado') Cargos,(SELECT COUNT(*) FROM @Traza WHERE Entidad=N'NmCatalogo') Entidades,
  COUNT(CASE WHEN c.EpsId<>o.EpsId OR c.PensionId<>o.PensionId OR c.CesantiasId<>o.CesantiasId OR c.CajaId<>o.CajaId OR c.ArlId<>o.ArlId OR c.UnidadId<>o.UnidadId OR c.MunicipioId<>o.MunicipioId THEN 1 END) Diferentes,
  COUNT(CASE WHEN e.CargoId<>c.CargoId THEN 1 END) CargosDiferentes
 FROM #Contratos o LEFT JOIN dbo.NmContrato c ON c.Id=o.ContratoId LEFT JOIN dbo.NmEmpleado e ON e.Id=o.EmpleadoId;
END;
