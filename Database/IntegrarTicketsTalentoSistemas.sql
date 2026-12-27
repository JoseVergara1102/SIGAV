SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.TkArea',N'DependenciaId') IS NULL ALTER TABLE dbo.TkArea ADD DependenciaId int NULL;
IF COL_LENGTH(N'dbo.TkCategoria',N'ServicioCodigo') IS NULL ALTER TABLE dbo.TkCategoria ADD ServicioCodigo nvarchar(50) NULL;
IF COL_LENGTH(N'dbo.ThSolicitudDocumento',N'TicketId') IS NULL ALTER TABLE dbo.ThSolicitudDocumento ADD TicketId int NULL;
ALTER TABLE dbo.ThSolicitudDocumento ALTER COLUMN Detalle nvarchar(max) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_TkArea_Dependencias_DependenciaId') EXEC(N'ALTER TABLE dbo.TkArea ADD CONSTRAINT FK_TkArea_Dependencias_DependenciaId FOREIGN KEY(DependenciaId) REFERENCES dbo.Dependencias(Id)');
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_ThSolicitudDocumento_TkTicket_TicketId') EXEC(N'ALTER TABLE dbo.ThSolicitudDocumento ADD CONSTRAINT FK_ThSolicitudDocumento_TkTicket_TicketId FOREIGN KEY(TicketId) REFERENCES dbo.TkTicket(Id)');
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThSolicitudDocumento_TicketId' AND object_id=OBJECT_ID(N'dbo.ThSolicitudDocumento')) EXEC(N'CREATE UNIQUE INDEX IX_ThSolicitudDocumento_TicketId ON dbo.ThSolicitudDocumento(TicketId) WHERE TicketId IS NOT NULL');
-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSolicitudDocumento_Insertar @Detalle nvarchar(max),@DocumentoId int,@EmpleadoId int,@Estado nvarchar(20),@Fecha datetimeoffset,@Respuesta nvarchar(500),@TicketId int,@Tipo nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThSolicitudDocumento] ([Detalle],[DocumentoId],[EmpleadoId],[Estado],[Fecha],[Respuesta],[TicketId],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Detalle,@DocumentoId,@EmpleadoId,@Estado,@Fecha,@Respuesta,@TicketId,@Tipo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSolicitudDocumento_Actualizar @Id int,@Detalle nvarchar(max),@DocumentoId int,@EmpleadoId int,@Estado nvarchar(20),@Fecha datetimeoffset,@Respuesta nvarchar(500),@TicketId int,@Tipo nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThSolicitudDocumento] SET [Detalle]=@Detalle,[DocumentoId]=@DocumentoId,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Respuesta]=@Respuesta,[TicketId]=@TicketId,[Tipo]=@Tipo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSolicitudDocumento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThSolicitudDocumento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkArea_Insertar @Activa bit,@Codigo nvarchar(30),@DependenciaId int,@Nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkArea] ([Activa],[Codigo],[DependenciaId],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@Codigo,@DependenciaId,@Nombre); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkArea_Actualizar @Id int,@Activa bit,@Codigo nvarchar(30),@DependenciaId int,@Nombre nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkArea] SET [Activa]=@Activa,[Codigo]=@Codigo,[DependenciaId]=@DependenciaId,[Nombre]=@Nombre OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkArea_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkArea] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkCategoria_Insertar @Activa bit,@AreaId int,@Ayuda nvarchar(500),@Nombre nvarchar(120),@ServicioCodigo nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkCategoria] ([Activa],[AreaId],[Ayuda],[Nombre],[ServicioCodigo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@AreaId,@Ayuda,@Nombre,@ServicioCodigo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkCategoria_Actualizar @Id int,@Activa bit,@AreaId_Original int,@Ayuda nvarchar(500),@Nombre nvarchar(120),@ServicioCodigo nvarchar(50),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkCategoria] SET [Activa]=@Activa,[Ayuda]=@Ayuda,[Nombre]=@Nombre,[ServicioCodigo]=@ServicioCodigo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkCategoria_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkCategoria] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');

EXEC(N'UPDATE a SET DependenciaId=d.Id FROM dbo.TkArea a CROSS APPLY(SELECT MIN(d.Id) Id FROM dbo.Dependencias d JOIN dbo.Sedes s ON s.Id=d.SedeId WHERE d.Activa=1 AND s.Activa=1 AND d.Nombre COLLATE Latin1_General_CI_AI=a.Nombre COLLATE Latin1_General_CI_AI HAVING COUNT(*)=1) d WHERE a.Codigo IN(N''TH'',N''SIS'') AND a.DependenciaId IS NULL AND d.Id IS NOT NULL;
DECLARE @TH int=(SELECT Id FROM dbo.TkArea WHERE Codigo=N''TH'');
IF @TH IS NULL THROW 51000,N''Falta el área de Talento Humano en la ticketera.'',1;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.certificado-laboral'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Certificado laboral'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.certificado-laboral'' WHERE AreaId=@TH AND Nombre=N''Certificado laboral''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Certificado laboral'',N''Indica para qué necesitas el certificado y a quién debe dirigirse.'',1,N''th.certificado-laboral''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.certificado-ingresos'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Certificado de ingresos y retenciones'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.certificado-ingresos'' WHERE AreaId=@TH AND Nombre=N''Certificado de ingresos y retenciones''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Certificado de ingresos y retenciones'',N''Indica el año o período que necesitas certificar.'',1,N''th.certificado-ingresos''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.nomina'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Desprendible de nómina'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.nomina'' WHERE AreaId=@TH AND Nombre=N''Desprendible de nómina''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Desprendible de nómina'',N''Indica el período de pago que necesitas. No adjuntes documentos de otras personas.'',1,N''th.nomina''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.certificado-funciones'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Certificado de funciones o tiempo de servicio'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.certificado-funciones'' WHERE AreaId=@TH AND Nombre=N''Certificado de funciones o tiempo de servicio''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Certificado de funciones o tiempo de servicio'',N''Indica las funciones o el tiempo de servicio que necesitas certificar.'',1,N''th.certificado-funciones''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.cartas'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Cartas laborales y recomendaciones'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.cartas'' WHERE AreaId=@TH AND Nombre=N''Cartas laborales y recomendaciones''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Cartas laborales y recomendaciones'',N''Describe el propósito de la carta y su destinatario.'',1,N''th.cartas''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.contratos'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Contratos y otrosíes'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.contratos'' WHERE AreaId=@TH AND Nombre=N''Contratos y otrosíes''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Contratos y otrosíes'',N''Indica el contrato o documento que necesitas consultar, revisar o firmar.'',1,N''th.contratos''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.vacaciones'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Vacaciones'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.vacaciones'' WHERE AreaId=@TH AND Nombre=N''Vacaciones''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Vacaciones'',N''Indica las fechas solicitadas. Talento Humano verificará los días y la aprobación; radicar el ticket no aprueba las vacaciones.'',1,N''th.vacaciones''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.permisos'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Permisos y licencias'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.permisos'' WHERE AreaId=@TH AND Nombre=N''Permisos y licencias''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Permisos y licencias'',N''Indica las fechas, el tipo de permiso y el motivo para su revisión.'',1,N''th.permisos''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.incapacidades'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Incapacidades y novedades'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.incapacidades'' WHERE AreaId=@TH AND Nombre=N''Incapacidades y novedades''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Incapacidades y novedades'',N''Indica las fechas y adjunta únicamente los soportes laborales requeridos, sin historia clínica.'',1,N''th.incapacidades''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.seguridad-social'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Afiliaciones y seguridad social'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.seguridad-social'' WHERE AreaId=@TH AND Nombre=N''Afiliaciones y seguridad social''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Afiliaciones y seguridad social'',N''Describe la afiliación, traslado o novedad que necesitas gestionar.'',1,N''th.seguridad-social''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.datos'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Actualización de datos y documentos'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.datos'' WHERE AreaId=@TH AND Nombre=N''Actualización de datos y documentos''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Actualización de datos y documentos'',N''Describe qué dato o documento necesitas actualizar en tu ficha.'',1,N''th.datos''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.formacion'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Capacitación e inducción'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.formacion'' WHERE AreaId=@TH AND Nombre=N''Capacitación e inducción''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Capacitación e inducción'',N''Indica el curso, la ruta de inducción o la constancia requerida.'',1,N''th.formacion''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.bienestar'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Bienestar y beneficios'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.bienestar'' WHERE AreaId=@TH AND Nombre=N''Bienestar y beneficios''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Bienestar y beneficios'',N''Indica la actividad o el beneficio y tu consulta.'',1,N''th.bienestar''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.evaluaciones'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Evaluaciones y encuestas'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.evaluaciones'' WHERE AreaId=@TH AND Nombre=N''Evaluaciones y encuestas''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Evaluaciones y encuestas'',N''Indica la evaluación o encuesta y la ayuda que necesitas.'',1,N''th.evaluaciones''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.sst'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Seguridad y salud en el trabajo'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.sst'' WHERE AreaId=@TH AND Nombre=N''Seguridad y salud en el trabajo''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Seguridad y salud en el trabajo'',N''Describe la cita ocupacional o actividad de prevención que necesitas gestionar.'',1,N''th.sst''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.retiro'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Retiro y paz y salvo'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.retiro'' WHERE AreaId=@TH AND Nombre=N''Retiro y paz y salvo''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Retiro y paz y salvo'',N''Indica la fecha de retiro y los documentos o entregas pendientes.'',1,N''th.retiro''); END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo=N''th.documentos'') BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre=N''Otros documentos y solicitudes'') UPDATE dbo.TkCategoria SET ServicioCodigo=N''th.documentos'' WHERE AreaId=@TH AND Nombre=N''Otros documentos y solicitudes''; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,N''Otros documentos y solicitudes'',N''Describe el documento o la gestión laboral que necesitas.'',1,N''th.documentos''); END;
UPDATE dbo.TkCategoria SET Activa=0 WHERE AreaId=@TH AND ServicioCodigo IS NULL AND Nombre IN(N''Certificados y solicitudes laborales'',N''Novedades y documentos'',N''Consultas de talento humano'') AND Activa=1;
-- Mantener categorías de Sistemas e identificar sus servicios sin cambiar los casos históricos.
UPDATE c SET ServicioCodigo=CASE c.Nombre WHEN N''Soporte software'' THEN N''sis.software'' WHEN N''Soporte técnico'' THEN N''sis.hardware'' WHEN N''Accesos y conectividad'' THEN N''sis.accesos'' END FROM dbo.TkCategoria c JOIN dbo.TkArea a ON a.Id=c.AreaId WHERE a.Codigo=N''SIS'' AND c.ServicioCodigo IS NULL AND c.Nombre IN(N''Soporte software'',N''Soporte técnico'',N''Accesos y conectividad'');
-- Los responsables de cada área reciben su bandeja de atención, conservando otros accesos.
DECLARE @Responsables table(RolId int,AreaId int,Perfil nvarchar(30));
INSERT @Responsables SELECT r.idRol,a.Id,CASE WHEN r.nombre=N''Auxiliar de Sistemas'' THEN N''Agente'' ELSE N''Administrador de área'' END FROM dbo.Roles r JOIN dbo.TkArea a ON (a.Codigo=N''TH'' AND r.nombre=N''Talento Humano'') OR (a.Codigo=N''SIS'' AND r.nombre IN(N''Sistemas'',N''Coordinador de Sistemas'',N''Auxiliar de Sistemas''));
INSERT dbo.TkPoliticaRol(RolId,AdministradorGlobal,RevisarMigracion,Configurado) SELECT DISTINCT r.RolId,0,0,1 FROM @Responsables r WHERE NOT EXISTS(SELECT 1 FROM dbo.TkPoliticaRol p WHERE p.RolId=r.RolId);
INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar) SELECT r.RolId,r.AreaId,r.Perfil,1,CASE WHEN r.Perfil=N''Administrador de área'' THEN 1 ELSE 0 END,0,1,1,0,0 FROM @Responsables r WHERE NOT EXISTS(SELECT 1 FROM dbo.TkRolArea x WHERE x.RolId=r.RolId AND x.AreaId=r.AreaId);
UPDATE x SET Perfil=r.Perfil,PuedeCrear=1,PuedeAsignar=CASE WHEN r.Perfil=N''Administrador de área'' THEN 1 ELSE x.PuedeAsignar END,VerInternos=1,VerIndicadores=1 FROM dbo.TkRolArea x JOIN @Responsables r ON r.RolId=x.RolId AND r.AreaId=x.AreaId WHERE x.Perfil IN(N''Sin acceso'',N''Solicitante'',N''Consulta de área'') OR (r.Perfil=N''Administrador de área'' AND x.Perfil=N''Agente'');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT DISTINCT r.RolId,m.Id,1,0,CASE WHEN m.Codigo=N''tk.bandeja'' THEN 1 ELSE 0 END,0,0,0,0,0 FROM @Responsables r CROSS JOIN dbo.NavModulos m WHERE m.Codigo IN(N''tk'',N''tk.dashboard'',N''tk.bandeja'') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.RolId AND p.ModuloId=m.Id);
UPDATE p SET Consultar=1,Editar=1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId WHERE m.Codigo=N''tk.bandeja'' AND p.RolId IN(SELECT RolId FROM @Responsables) AND (p.Consultar=0 OR p.Editar=0);
-- Vincular tickets laborales existentes de colaboradores identificados, sin duplicar solicitudes.
INSERT dbo.ThSolicitudDocumento(EmpleadoId,Tipo,Detalle,Fecha,Estado,DocumentoId,Respuesta,TicketId)
SELECT e.Id,CASE WHEN LEN(c.Nombre)>100 THEN LEFT(c.Nombre,100) ELSE c.Nombre END,t.Descripcion,t.Creado,CASE WHEN t.Estado=N''Cancelado'' THEN N''Anulada'' WHEN t.Estado IN(N''Resuelto'',N''Cerrado'') THEN N''Atendida'' ELSE N''Pendiente'' END,NULL,NULL,t.Id FROM dbo.TkTicket t JOIN dbo.TkArea a ON a.Id=t.AreaId JOIN dbo.TkCategoria c ON c.Id=t.CategoriaId JOIN dbo.ThEmpleado e ON e.UsuarioId=t.SolicitanteId AND e.Activo=1 WHERE a.Codigo=N''TH'' AND NOT EXISTS(SELECT 1 FROM dbo.ThSolicitudDocumento s WHERE s.TicketId=t.Id);
IF NOT EXISTS(SELECT 1 FROM dbo.NavAuditoria WHERE Entidad=N''IntegracionTickets'' AND Registro=N''TH-SIS-2026-01'') INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues) VALUES(SYSDATETIMEOFFSET(),N''Sistema'',N''IntegracionTickets'',N''Instalacion'',N''TH-SIS-2026-01'',N''Integración de solicitudes y responsables de Talento Humano y Sistemas.'');
');
