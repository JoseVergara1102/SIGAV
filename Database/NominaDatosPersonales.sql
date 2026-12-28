-- Profesión, nivel de estudio y datos personales de los colaboradores. Instalación aditiva y repetible.
SET XACT_ABORT ON;
-- En una base nueva la tabla de colaboradores se crea después, ya con estas columnas.
IF OBJECT_ID(N'dbo.NmEmpleado',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NmEmpleado',N'ProfesionId') IS NULL
 ALTER TABLE dbo.NmEmpleado ADD
  ProfesionId int NULL CONSTRAINT FK_NmEmpleado_NmCatalogo_ProfesionId REFERENCES dbo.NmCatalogo(Id),
  NivelEstudioId int NULL CONSTRAINT FK_NmEmpleado_NmCatalogo_NivelEstudioId REFERENCES dbo.NmCatalogo(Id),
  GeneroId int NULL CONSTRAINT FK_NmEmpleado_NmCatalogo_GeneroId REFERENCES dbo.NmCatalogo(Id),
  EstadoCivilId int NULL CONSTRAINT FK_NmEmpleado_NmCatalogo_EstadoCivilId REFERENCES dbo.NmCatalogo(Id),
  TipoSangreId int NULL CONSTRAINT FK_NmEmpleado_NmCatalogo_TipoSangreId REFERENCES dbo.NmCatalogo(Id),
  NumeroHijos int NULL,PersonasACargo int NULL;
GO
-- Los códigos son los del origen (Sp_Empleado y Spreportede_empleados); los nombres se administran en Catálogos.
IF OBJECT_ID(N'dbo.NmCatalogo',N'U') IS NOT NULL
 INSERT dbo.NmCatalogo(Tipo,Codigo,Nombre,Activo)
 SELECT s.Tipo,s.Codigo,s.Nombre,1 FROM(VALUES
 (N'niveles-estudio',N'0',N'Ninguno'),(N'niveles-estudio',N'1',N'Primaria'),(N'niveles-estudio',N'2',N'Bachiller'),(N'niveles-estudio',N'6',N'Técnico'),(N'niveles-estudio',N'3',N'Tecnológico'),
 (N'niveles-estudio',N'10',N'Profesional universitario'),(N'niveles-estudio',N'5',N'Especialización'),(N'niveles-estudio',N'7',N'Maestría'),(N'niveles-estudio',N'8',N'Doctorado'),(N'niveles-estudio',N'9',N'Estudiante'),
 (N'generos',N'0',N'Masculino'),(N'generos',N'1',N'Femenino'),
 (N'estados-civiles',N'1',N'Soltero(a)'),(N'estados-civiles',N'2',N'Unión libre'),(N'estados-civiles',N'3',N'Casado(a)'),(N'estados-civiles',N'4',N'Divorciado(a)'),(N'estados-civiles',N'5',N'Viudo(a)'),(N'estados-civiles',N'6',N'Otro'),
 (N'tipos-sangre',N'1',N'A+'),(N'tipos-sangre',N'2',N'A-'),(N'tipos-sangre',N'3',N'B+'),(N'tipos-sangre',N'4',N'B-'),(N'tipos-sangre',N'5',N'AB+'),(N'tipos-sangre',N'6',N'AB-'),(N'tipos-sangre',N'7',N'O+'),(N'tipos-sangre',N'8',N'O-'))s(Tipo,Codigo,Nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo c WHERE c.Tipo=s.Tipo AND c.Codigo=s.Codigo);
GO
-- Lee Sisma_Nomina (solo SELECT). Contratos activos y sin liquidar; completa vacíos y nunca reemplaza lo registrado en SIGAV.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ImportarDatosPersonalesOrigen @UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.empleados',N'Editar';
 IF DB_ID(N'Sisma_Nomina') IS NULL THROW 51003,N'La base Sisma_Nomina no está disponible en este servidor.',1;
 -- El origen repite profesiones con códigos distintos: se cruzan por nombre.
 SELECT e.Id,
  (SELECT MIN(c.Id) FROM dbo.NmCatalogo c WHERE c.Tipo=N'profesiones' AND c.Nombre=LTRIM(RTRIM(p.descripcion)) COLLATE DATABASE_DEFAULT) ProfesionId,
  (SELECT c.Id FROM dbo.NmCatalogo c WHERE c.Tipo=N'niveles-estudio' AND c.Codigo=n.codigo COLLATE DATABASE_DEFAULT) NivelEstudioId,
  (SELECT c.Id FROM dbo.NmCatalogo c WHERE c.Tipo=N'generos' AND c.Codigo=CONVERT(nvarchar(10),o.genero)) GeneroId,
  (SELECT c.Id FROM dbo.NmCatalogo c WHERE c.Tipo=N'estados-civiles' AND c.Codigo=CONVERT(nvarchar(10),o.estado_civil)) EstadoCivilId,
  (SELECT c.Id FROM dbo.NmCatalogo c WHERE c.Tipo=N'tipos-sangre' AND c.Codigo=CONVERT(nvarchar(10),o.tipo_de_sangre)) TipoSangreId,
  CONVERT(int,o.numero_hijos) NumeroHijos,CONVERT(int,o.personas_a_cargo) PersonasACargo
 INTO #Origen
 FROM Sisma_Nomina.dbo.empleado o
 JOIN dbo.NmEmpleado e ON e.Identificacion=LTRIM(RTRIM(o.identificacion)) COLLATE DATABASE_DEFAULT AND NOT EXISTS(SELECT 1 FROM dbo.NmEmpleado x WHERE x.Identificacion=e.Identificacion AND x.Id<>e.Id)
 LEFT JOIN Sisma_Nomina.dbo.profesiones p ON p.id=o.id_profesion LEFT JOIN Sisma_Nomina.dbo.nivel_estudio n ON n.id=o.id_nivel_estudio
 WHERE EXISTS(SELECT 1 FROM Sisma_Nomina.dbo.contratos c WHERE c.id_empleado=o.id AND c.deshabilitar=0 AND c.fecha_liquidacion IS NULL);
 IF EXISTS(SELECT 1 FROM #Origen GROUP BY Id HAVING COUNT(*)>1) THROW 51003,N'El origen repite la identificación de un colaborador activo.',1;
 BEGIN TRY
 BEGIN TRAN;
 EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Cambios TABLE(Id int PRIMARY KEY,Antes nvarchar(max));
 INSERT @Cambios SELECT e.Id,(SELECT e.ProfesionId,e.NivelEstudioId,e.GeneroId,e.EstadoCivilId,e.TipoSangreId,e.NumeroHijos,e.PersonasACargo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)
 FROM dbo.NmEmpleado e WITH(UPDLOCK,HOLDLOCK) JOIN #Origen o ON o.Id=e.Id
 WHERE (e.ProfesionId IS NULL AND o.ProfesionId IS NOT NULL) OR (e.NivelEstudioId IS NULL AND o.NivelEstudioId IS NOT NULL) OR (e.GeneroId IS NULL AND o.GeneroId IS NOT NULL) OR (e.EstadoCivilId IS NULL AND o.EstadoCivilId IS NOT NULL)
  OR (e.TipoSangreId IS NULL AND o.TipoSangreId IS NOT NULL) OR (e.NumeroHijos IS NULL AND o.NumeroHijos IS NOT NULL) OR (e.PersonasACargo IS NULL AND o.PersonasACargo IS NOT NULL);
 UPDATE e SET ProfesionId=COALESCE(e.ProfesionId,o.ProfesionId),NivelEstudioId=COALESCE(e.NivelEstudioId,o.NivelEstudioId),GeneroId=COALESCE(e.GeneroId,o.GeneroId),EstadoCivilId=COALESCE(e.EstadoCivilId,o.EstadoCivilId),
  TipoSangreId=COALESCE(e.TipoSangreId,o.TipoSangreId),NumeroHijos=COALESCE(e.NumeroHijos,o.NumeroHijos),PersonasACargo=COALESCE(e.PersonasACargo,o.PersonasACargo)
 FROM dbo.NmEmpleado e JOIN #Origen o ON o.Id=e.Id JOIN @Cambios c ON c.Id=e.Id;
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion) SELECT SYSDATETIMEOFFSET(),N'admin',N'NmEmpleado',Id,N'ImportarDatosPersonales' FROM @Cambios;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmEmpleado',c.Id,N'ImportarDatosPersonales',c.Antes,(SELECT e.ProfesionId,e.NivelEstudioId,e.GeneroId,e.EstadoCivilId,e.TipoSangreId,e.NumeroHijos,e.PersonasACargo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),N'Profesión, estudios y datos personales tomados de Sisma_Nomina.'
 FROM @Cambios c JOIN dbo.NmEmpleado e ON e.Id=c.Id;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
 END CATCH;
 SELECT COUNT(*) Revisados,(SELECT COUNT(*) FROM @Cambios) Actualizados,
  COUNT(CASE WHEN e.ProfesionId IS NULL THEN 1 END) SinProfesion,COUNT(CASE WHEN e.NivelEstudioId IS NULL THEN 1 END) SinNivel,COUNT(CASE WHEN e.EstadoCivilId IS NULL THEN 1 END) SinEstadoCivil,COUNT(CASE WHEN e.TipoSangreId IS NULL THEN 1 END) SinSangre,
  COUNT(CASE WHEN o.ProfesionId<>e.ProfesionId OR o.NivelEstudioId<>e.NivelEstudioId OR o.GeneroId<>e.GeneroId OR o.EstadoCivilId<>e.EstadoCivilId OR o.TipoSangreId<>e.TipoSangreId OR o.NumeroHijos<>e.NumeroHijos OR o.PersonasACargo<>e.PersonasACargo THEN 1 END) Diferentes
 FROM #Origen o JOIN dbo.NmEmpleado e ON e.Id=o.Id;
END;
