SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51000,N'La integración pertenece a la base de seguridad de SIGAV.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.TkArea WHERE Codigo=N'CAL') INSERT dbo.TkArea(Codigo,Nombre,Activa) VALUES(N'CAL',N'Calidad',1);
IF COL_LENGTH(N'dbo.CalVinculos',N'Sincronizar') IS NULL ALTER TABLE dbo.CalVinculos ADD Sincronizar bit NOT NULL CONSTRAINT DF_CalVinculos_Sincronizar DEFAULT(0);
-- Registro laboral que atiende un ticket de Talento Humano: ausencia o vacaciones, nunca ambos.
IF OBJECT_ID(N'dbo.TkGestionLaboral',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkGestionLaboral(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TkGestionLaboral PRIMARY KEY,
  TicketId int NOT NULL CONSTRAINT FK_TkGestionLaboral_TkTicket_TicketId REFERENCES dbo.TkTicket(Id),
  AusenciaId int NULL CONSTRAINT FK_TkGestionLaboral_ThAusencia_AusenciaId REFERENCES dbo.ThAusencia(Id),
  VacacionId int NULL CONSTRAINT FK_TkGestionLaboral_ThVacacion_VacacionId REFERENCES dbo.ThVacacion(Id),
  UsuarioId int NOT NULL,
  Fecha datetimeoffset NOT NULL,
  Version rowversion NOT NULL,
  CONSTRAINT CK_TkGestionLaboral_Registro CHECK((AusenciaId IS NOT NULL AND VacacionId IS NULL) OR (AusenciaId IS NULL AND VacacionId IS NOT NULL)));
 CREATE INDEX IX_TkGestionLaboral_TicketId ON dbo.TkGestionLaboral(TicketId);
 CREATE UNIQUE INDEX IX_TkGestionLaboral_AusenciaId ON dbo.TkGestionLaboral(AusenciaId) WHERE AusenciaId IS NOT NULL;
 CREATE UNIQUE INDEX IX_TkGestionLaboral_VacacionId ON dbo.TkGestionLaboral(VacacionId) WHERE VacacionId IS NOT NULL;
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.CalVinculos') AND name=N'UX_CalVinculos_TicketGestion')
 CREATE UNIQUE INDEX UX_CalVinculos_TicketGestion ON dbo.CalVinculos(OrigenId) WHERE Fuente=N'ticket' AND Sincronizar=1 AND Retirado=0;
DECLARE @Servicios table(Area nvarchar(30),Codigo nvarchar(50),Nombre nvarchar(120),Ayuda nvarchar(500));
-- Aprovechar el catálogo existente para conservar categorías y referencias históricas.
UPDATE c SET ServicioCodigo=m.Codigo FROM dbo.TkCategoria c JOIN dbo.TkArea a ON a.Id=c.AreaId JOIN(VALUES
 (N'MNT',N'Mantenimiento correctivo',N'mnt.correctivo'),(N'MNT',N'Infraestructura e instalaciones',N'mnt.instalaciones'),
 (N'BIO',N'Falla de equipo biomédico',N'bio.correctivo'),(N'BIO',N'Mantenimiento y verificación biomédica',N'bio.preventivo')
)m(Area,Nombre,Codigo) ON m.Area=a.Codigo AND m.Nombre=c.Nombre WHERE c.ServicioCodigo IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.TkCategoria otra WHERE otra.AreaId=c.AreaId AND otra.ServicioCodigo=m.Codigo);
INSERT @Servicios VALUES
(N'CAL',N'cal.pqrsf',N'PQRSF y experiencia del usuario',N'Describe la solicitud sin incluir identificadores de pacientes. Calidad revisará su clasificación.'),
(N'CAL',N'cal.seguridad',N'Seguridad del paciente',N'Reporta la situación y el riesgo, sin nombres ni información clínica identificable.'),
(N'CAL',N'cal.hallazgos',N'Hallazgos y no conformidades',N'Indica el proceso afectado y el incumplimiento observado.'),
(N'CAL',N'cal.mejoramiento',N'Mejoramiento y acciones correctivas',N'Describe la necesidad y las acciones propuestas; requieren revisión del responsable.'),
(N'CAL',N'cal.riesgos',N'Riesgos y continuidad',N'Indica el proceso, la afectación y las medidas de contingencia.'),
(N'CAL',N'cal.documentos',N'Documentación y protocolos',N'Indica el documento o protocolo y el ajuste requerido.'),
(N'MNT',N'mnt.correctivo',N'Reparación de infraestructura y equipos',N'Identifica la ubicación, el equipo si aplica y la falla observada.'),
(N'MNT',N'mnt.instalaciones',N'Instalaciones y servicios generales',N'Indica la sede, dependencia e instalación que requiere atención.'),
(N'MNT',N'mnt.preventivo',N'Mantenimiento preventivo',N'Indica el activo o instalación y la necesidad de programación.'),
(N'BIO',N'bio.correctivo',N'Soporte correctivo de equipo biomédico',N'Indica el equipo y la falla. Reporta expresamente cualquier riesgo asistencial.'),
(N'BIO',N'bio.preventivo',N'Mantenimiento preventivo biomédico',N'Indica el equipo y la necesidad de programación.'),
(N'BIO',N'bio.calibracion',N'Calibración y metrología',N'Indica el equipo y el control requerido; el ticket no certifica la calibración.'),
(N'BIO',N'bio.tecnovigilancia',N'Tecnovigilancia y seguridad de equipos',N'Describe el evento sin datos identificables de pacientes; requiere evaluación de Biomédica.');
UPDATE c SET ServicioCodigo=s.Codigo,Ayuda=COALESCE(c.Ayuda,s.Ayuda) FROM dbo.TkCategoria c JOIN dbo.TkArea a ON a.Id=c.AreaId JOIN @Servicios s ON s.Area=a.Codigo AND s.Nombre=c.Nombre WHERE c.ServicioCodigo IS NULL;
INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) SELECT a.Id,s.Nombre,s.Ayuda,1,s.Codigo FROM @Servicios s JOIN dbo.TkArea a ON a.Codigo=s.Area WHERE NOT EXISTS(SELECT 1 FROM dbo.TkCategoria c WHERE c.AreaId=a.Id AND (c.ServicioCodigo=s.Codigo OR c.Nombre=s.Nombre));
-- Heredar acuerdos ya configurados, sin alterar los plazos de casos existentes.
INSERT dbo.TkSla(AreaId,PrioridadId,RespuestaHoras,ResolucionHoras)
SELECT a.Id,p.Id,s.RespuestaHoras,s.ResolucionHoras FROM dbo.TkArea a CROSS JOIN dbo.TkPrioridad p CROSS APPLY(SELECT TOP(1) s.RespuestaHoras,s.ResolucionHoras FROM dbo.TkSla s JOIN dbo.TkArea origen ON origen.Id=s.AreaId WHERE s.PrioridadId=p.Id ORDER BY CASE WHEN origen.Codigo=N'SIS' THEN 0 ELSE 1 END,s.Id)s WHERE a.Codigo=N'CAL' AND NOT EXISTS(SELECT 1 FROM dbo.TkSla x WHERE x.AreaId=a.Id AND x.PrioridadId=p.Id);
UPDATE a SET DependenciaId=d.Id FROM dbo.TkArea a CROSS APPLY(SELECT MIN(d.Id) Id FROM dbo.Dependencias d JOIN dbo.Sedes s ON s.Id=d.SedeId WHERE d.Activa=1 AND s.Activa=1 AND d.Nombre COLLATE Latin1_General_CI_AI=a.Nombre COLLATE Latin1_General_CI_AI HAVING COUNT(*)=1)d WHERE a.Codigo IN(N'CAL',N'MNT',N'BIO') AND a.DependenciaId IS NULL AND d.Id IS NOT NULL;
DECLARE @Roles table(RolId int,AreaId int,Perfil nvarchar(30));
INSERT @Roles SELECT r.idRol,a.Id,CASE WHEN r.nombre=N'Auxiliar de Sistemas' THEN N'Agente' ELSE N'Administrador de área' END FROM dbo.Roles r JOIN dbo.TkArea a ON (a.Codigo=N'CAL' AND r.nombre=N'Calidad') OR(a.Codigo=N'MNT' AND r.nombre=N'Mantenimiento') OR(a.Codigo=N'BIO' AND r.nombre IN(N'Biomédica',N'Biomedica')) OR(a.Codigo=N'SIS' AND r.nombre IN(N'Sistemas',N'Coordinador de Sistemas',N'Auxiliar de Sistemas')) OR(a.Codigo=N'TH' AND r.nombre=N'Talento Humano') OR(a.Codigo=N'CAL' AND r.nombre=N'Administrador');
INSERT dbo.TkPoliticaRol(RolId,AdministradorGlobal,RevisarMigracion,Configurado) SELECT DISTINCT r.RolId,0,0,1 FROM @Roles r WHERE NOT EXISTS(SELECT 1 FROM dbo.TkPoliticaRol p WHERE p.RolId=r.RolId);
INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar) SELECT r.RolId,r.AreaId,r.Perfil,1,CASE WHEN r.Perfil=N'Administrador de área' THEN 1 ELSE 0 END,0,1,1,0,0 FROM @Roles r WHERE NOT EXISTS(SELECT 1 FROM dbo.TkRolArea x WHERE x.RolId=r.RolId AND x.AreaId=r.AreaId);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT DISTINCT r.RolId,m.Id,1,0,CASE WHEN m.Codigo=N'tk.bandeja' THEN 1 ELSE 0 END,0,0,0,0,0 FROM @Roles r CROSS JOIN dbo.NavModulos m WHERE m.Codigo IN(N'tk',N'tk.dashboard',N'tk.bandeja') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.RolId AND p.ModuloId=m.Id);
-- Las cuentas que ya pueden radicar reciben la nueva área como solicitantes, nunca como gestores de otras áreas.
INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar)
SELECT p.RolId,a.Id,N'Solicitante',1,0,0,0,0,0,0 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId AND m.Codigo=N'tk.mis' CROSS JOIN dbo.TkArea a WHERE a.Codigo=N'CAL' AND p.Consultar=1 AND p.Crear=1 AND NOT EXISTS(SELECT 1 FROM dbo.TkRolArea x WHERE x.RolId=p.RolId AND x.AreaId=a.Id);
