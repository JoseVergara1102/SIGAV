-- Contratos de persistencia de Activo Fijo. Editables por DBA.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfAdjunto_Insertar @Anulado bit,@Categoria nvarchar(30),@Clave nvarchar(80),@EquipoId int,@Fecha datetimeoffset,@Longitud bigint,@Nombre nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfAdjunto] ([Anulado],[Categoria],[Clave],[EquipoId],[Fecha],[Longitud],[Nombre],[Sha256],[TipoContenido],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Anulado,@Categoria,@Clave,@EquipoId,@Fecha,@Longitud,@Nombre,@Sha256,@TipoContenido,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfAdjunto_Actualizar @Id int,@Anulado bit,@Categoria nvarchar(30),@Clave nvarchar(80),@EquipoId int,@Fecha datetimeoffset,@Longitud bigint,@Nombre nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfAdjunto] SET [Anulado]=@Anulado,[Categoria]=@Categoria,[Clave]=@Clave,[EquipoId]=@EquipoId,[Fecha]=@Fecha,[Longitud]=@Longitud,[Nombre]=@Nombre,[Sha256]=@Sha256,[TipoContenido]=@TipoContenido,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfAdjunto_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfAdjunto] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBackupNas_Insertar @ConservarHasta date,@ControlDiario bit,@Disponible bit,@EliminadaEquipo bit,@EliminadaNas bit,@EliminadaServidorLocal bit,@EnNas bit,@EnNube bit,@EstadoVerificado bit,@ExisteCopia bit,@FechaCopia date,@FechaPrueba date,@Nas nvarchar(150),@Observaciones nvarchar(2000),@Origen nvarchar(200),@OrigenId int,@PruebaRealizada bit,@Realizada bit,@Registrado datetimeoffset,@ResultadoPrueba nvarchar(1000),@ResultadoVerificacion nvarchar(1000),@Ruta nvarchar(500),@RutaEquipo nvarchar(500),@RutaNube nvarchar(500),@RutaServidorLocal nvarchar(500),@TamanoGb decimal(18,2),@Tipo nvarchar(30),@UsuarioId int,@Verificada date
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfBackupNas] ([ConservarHasta],[ControlDiario],[Disponible],[EliminadaEquipo],[EliminadaNas],[EliminadaServidorLocal],[EnNas],[EnNube],[EstadoVerificado],[ExisteCopia],[FechaCopia],[FechaPrueba],[Nas],[Observaciones],[Origen],[OrigenId],[PruebaRealizada],[Realizada],[Registrado],[ResultadoPrueba],[ResultadoVerificacion],[Ruta],[RutaEquipo],[RutaNube],[RutaServidorLocal],[TamanoGb],[Tipo],[UsuarioId],[Verificada]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@ConservarHasta,@ControlDiario,@Disponible,@EliminadaEquipo,@EliminadaNas,@EliminadaServidorLocal,@EnNas,@EnNube,@EstadoVerificado,@ExisteCopia,@FechaCopia,@FechaPrueba,@Nas,@Observaciones,@Origen,@OrigenId,@PruebaRealizada,@Realizada,@Registrado,@ResultadoPrueba,@ResultadoVerificacion,@Ruta,@RutaEquipo,@RutaNube,@RutaServidorLocal,@TamanoGb,@Tipo,@UsuarioId,@Verificada);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBackupNas_Actualizar @Id int,@ConservarHasta date,@ControlDiario bit,@Disponible bit,@EliminadaEquipo bit,@EliminadaNas bit,@EliminadaServidorLocal bit,@EnNas bit,@EnNube bit,@EstadoVerificado bit,@ExisteCopia bit,@FechaCopia date,@FechaPrueba date,@Nas nvarchar(150),@Observaciones nvarchar(2000),@Origen nvarchar(200),@OrigenId int,@PruebaRealizada bit,@Realizada bit,@Registrado datetimeoffset,@ResultadoPrueba nvarchar(1000),@ResultadoVerificacion nvarchar(1000),@Ruta nvarchar(500),@RutaEquipo nvarchar(500),@RutaNube nvarchar(500),@RutaServidorLocal nvarchar(500),@TamanoGb decimal(18,2),@Tipo nvarchar(30),@UsuarioId int,@Verificada date,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfBackupNas] SET [ConservarHasta]=@ConservarHasta,[ControlDiario]=@ControlDiario,[Disponible]=@Disponible,[EliminadaEquipo]=@EliminadaEquipo,[EliminadaNas]=@EliminadaNas,[EliminadaServidorLocal]=@EliminadaServidorLocal,[EnNas]=@EnNas,[EnNube]=@EnNube,[EstadoVerificado]=@EstadoVerificado,[ExisteCopia]=@ExisteCopia,[FechaCopia]=@FechaCopia,[FechaPrueba]=@FechaPrueba,[Nas]=@Nas,[Observaciones]=@Observaciones,[Origen]=@Origen,[OrigenId]=@OrigenId,[PruebaRealizada]=@PruebaRealizada,[Realizada]=@Realizada,[Registrado]=@Registrado,[ResultadoPrueba]=@ResultadoPrueba,[ResultadoVerificacion]=@ResultadoVerificacion,[Ruta]=@Ruta,[RutaEquipo]=@RutaEquipo,[RutaNube]=@RutaNube,[RutaServidorLocal]=@RutaServidorLocal,[TamanoGb]=@TamanoGb,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId,[Verificada]=@Verificada OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBackupNas_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfBackupNas] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBaja_Insertar @AprobadorId int,@ComponenteId int,@ConceptoTecnico nvarchar(2000),@DetalleElemento nvarchar(2000),@Disposicion nvarchar(500),@Elemento nvarchar(30),@EquipoId int,@Especialidad nvarchar(30),@Estado nvarchar(30),@Fecha datetimeoffset,@Motivo nvarchar(1000),@Observacion nvarchar(1000),@Resolucion datetimeoffset,@SaneamientoDatos nvarchar(1000),@SolicitanteId int,@ValorRecuperacion decimal(18,2)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfBaja] ([AprobadorId],[ComponenteId],[ConceptoTecnico],[DetalleElemento],[Disposicion],[Elemento],[EquipoId],[Especialidad],[Estado],[Fecha],[Motivo],[Observacion],[Resolucion],[SaneamientoDatos],[SolicitanteId],[ValorRecuperacion]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@AprobadorId,@ComponenteId,@ConceptoTecnico,@DetalleElemento,@Disposicion,@Elemento,@EquipoId,@Especialidad,@Estado,@Fecha,@Motivo,@Observacion,@Resolucion,@SaneamientoDatos,@SolicitanteId,@ValorRecuperacion);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBaja_Actualizar @Id int,@AprobadorId int,@ComponenteId int,@ConceptoTecnico nvarchar(2000),@DetalleElemento nvarchar(2000),@Disposicion nvarchar(500),@Elemento nvarchar(30),@EquipoId int,@Especialidad nvarchar(30),@Estado nvarchar(30),@Fecha datetimeoffset,@Motivo nvarchar(1000),@Observacion nvarchar(1000),@Resolucion datetimeoffset,@SaneamientoDatos nvarchar(1000),@SolicitanteId int,@ValorRecuperacion decimal(18,2),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfBaja] SET [AprobadorId]=@AprobadorId,[ComponenteId]=@ComponenteId,[ConceptoTecnico]=@ConceptoTecnico,[DetalleElemento]=@DetalleElemento,[Disposicion]=@Disposicion,[Elemento]=@Elemento,[EquipoId]=@EquipoId,[Especialidad]=@Especialidad,[Estado]=@Estado,[Fecha]=@Fecha,[Motivo]=@Motivo,[Observacion]=@Observacion,[Resolucion]=@Resolucion,[SaneamientoDatos]=@SaneamientoDatos,[SolicitanteId]=@SolicitanteId,[ValorRecuperacion]=@ValorRecuperacion OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBaja_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfBaja] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCapacitacionTecnica_Insertar @Contenido nvarchar(2000),@EquipoId int,@Evidencia nvarchar(500),@Fecha date,@Instructor nvarchar(150),@Participantes nvarchar(2000),@Titulo nvarchar(200),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfCapacitacionTecnica] ([Contenido],[EquipoId],[Evidencia],[Fecha],[Instructor],[Participantes],[Titulo],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Contenido,@EquipoId,@Evidencia,@Fecha,@Instructor,@Participantes,@Titulo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCapacitacionTecnica_Actualizar @Id int,@Contenido nvarchar(2000),@EquipoId int,@Evidencia nvarchar(500),@Fecha date,@Instructor nvarchar(150),@Participantes nvarchar(2000),@Titulo nvarchar(200),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfCapacitacionTecnica] SET [Contenido]=@Contenido,[EquipoId]=@EquipoId,[Evidencia]=@Evidencia,[Fecha]=@Fecha,[Instructor]=@Instructor,[Participantes]=@Participantes,[Titulo]=@Titulo,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCapacitacionTecnica_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfCapacitacionTecnica] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCategoria_Insertar @Activa bit,@Especialidad nvarchar(30),@Nombre nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfCategoria] ([Activa],[Especialidad],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Especialidad,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCategoria_Actualizar @Id int,@Activa bit,@Especialidad nvarchar(30),@Nombre nvarchar(100),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfCategoria] SET [Activa]=@Activa,[Especialidad]=@Especialidad,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCategoria_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfCategoria] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCoberturaContrato_Insertar @Activa bit,@ContratoId int,@EquipoId int,@Fecha date
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfCoberturaContrato] ([Activa],[ContratoId],[EquipoId],[Fecha]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@ContratoId,@EquipoId,@Fecha);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCoberturaContrato_Actualizar @Id int,@Activa bit,@ContratoId int,@EquipoId int,@Fecha date,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfCoberturaContrato] SET [Activa]=@Activa,[ContratoId]=@ContratoId,[EquipoId]=@EquipoId,[Fecha]=@Fecha OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfCoberturaContrato_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfCoberturaContrato] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfComponente_Insertar @Descripcion nvarchar(150),@EquipoId int,@Fecha datetimeoffset,@Observacion nvarchar(500),@Retirado bit,@Serie nvarchar(100),@Tipo nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfComponente] ([Descripcion],[EquipoId],[Fecha],[Observacion],[Retirado],[Serie],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Descripcion,@EquipoId,@Fecha,@Observacion,@Retirado,@Serie,@Tipo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfComponente_Actualizar @Id int,@Descripcion nvarchar(150),@EquipoId int,@Fecha datetimeoffset,@Observacion nvarchar(500),@Retirado bit,@Serie nvarchar(100),@Tipo nvarchar(100),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfComponente] SET [Descripcion]=@Descripcion,[EquipoId]=@EquipoId,[Fecha]=@Fecha,[Observacion]=@Observacion,[Retirado]=@Retirado,[Serie]=@Serie,[Tipo]=@Tipo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfComponente_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfComponente] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfComprobacion_Insertar @Actividad nvarchar(300),@Fecha datetimeoffset,@Observacion nvarchar(1000),@OrdenId int,@Resultado nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfComprobacion] ([Actividad],[Fecha],[Observacion],[OrdenId],[Resultado],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Actividad,@Fecha,@Observacion,@OrdenId,@Resultado,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfComprobacion_Actualizar @Id int,@Actividad nvarchar(300),@Fecha datetimeoffset,@Observacion nvarchar(1000),@OrdenId int,@Resultado nvarchar(30),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfComprobacion] SET [Actividad]=@Actividad,[Fecha]=@Fecha,[Observacion]=@Observacion,[OrdenId]=@OrdenId,[Resultado]=@Resultado,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfComprobacion_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfComprobacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfConteo_Insertar @Condicion nvarchar(30),@CustodioEsperado nvarchar(200),@EquipoId int,@InventarioId int,@Observacion nvarchar(1000),@Resultado nvarchar(30),@UbicacionEncontradaId int,@UbicacionEsperadaId int,@UsuarioId int,@Verificado datetimeoffset
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfConteo] ([Condicion],[CustodioEsperado],[EquipoId],[InventarioId],[Observacion],[Resultado],[UbicacionEncontradaId],[UbicacionEsperadaId],[UsuarioId],[Verificado]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Condicion,@CustodioEsperado,@EquipoId,@InventarioId,@Observacion,@Resultado,@UbicacionEncontradaId,@UbicacionEsperadaId,@UsuarioId,@Verificado);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfConteo_Actualizar @Id int,@Condicion nvarchar(30),@CustodioEsperado nvarchar(200),@EquipoId int,@InventarioId int,@Observacion nvarchar(1000),@Resultado nvarchar(30),@UbicacionEncontradaId int,@UbicacionEsperadaId int,@UsuarioId int,@Verificado datetimeoffset,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfConteo] SET [Condicion]=@Condicion,[CustodioEsperado]=@CustodioEsperado,[EquipoId]=@EquipoId,[InventarioId]=@InventarioId,[Observacion]=@Observacion,[Resultado]=@Resultado,[UbicacionEncontradaId]=@UbicacionEncontradaId,[UbicacionEsperadaId]=@UbicacionEsperadaId,[UsuarioId]=@UsuarioId,[Verificado]=@Verificado OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfConteo_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfConteo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfContratoServicio_Insertar @Activo bit,@ClaveArchivo nvarchar(80),@Cobertura nvarchar(2000),@Codigo nvarchar(30),@Contacto nvarchar(150),@Especialidad nvarchar(30),@Fin date,@Inicio date,@Nombre nvarchar(150),@NombreArchivo nvarchar(180),@ProveedorId int,@Sha256 nvarchar(64),@TipoArchivo nvarchar(100),@Valor decimal(18,2)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfContratoServicio] ([Activo],[ClaveArchivo],[Cobertura],[Codigo],[Contacto],[Especialidad],[Fin],[Inicio],[Nombre],[NombreArchivo],[ProveedorId],[Sha256],[TipoArchivo],[Valor]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@ClaveArchivo,@Cobertura,@Codigo,@Contacto,@Especialidad,@Fin,@Inicio,@Nombre,@NombreArchivo,@ProveedorId,@Sha256,@TipoArchivo,@Valor);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfContratoServicio_Actualizar @Id int,@Activo bit,@ClaveArchivo nvarchar(80),@Cobertura nvarchar(2000),@Codigo nvarchar(30),@Contacto nvarchar(150),@Especialidad nvarchar(30),@Fin date,@Inicio date,@Nombre nvarchar(150),@NombreArchivo nvarchar(180),@ProveedorId int,@Sha256 nvarchar(64),@TipoArchivo nvarchar(100),@Valor decimal(18,2),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfContratoServicio] SET [Activo]=@Activo,[ClaveArchivo]=@ClaveArchivo,[Cobertura]=@Cobertura,[Codigo]=@Codigo,[Contacto]=@Contacto,[Especialidad]=@Especialidad,[Fin]=@Fin,[Inicio]=@Inicio,[Nombre]=@Nombre,[NombreArchivo]=@NombreArchivo,[ProveedorId]=@ProveedorId,[Sha256]=@Sha256,[TipoArchivo]=@TipoArchivo,[Valor]=@Valor OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfContratoServicio_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfContratoServicio] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfControlTecnico_Insertar @Anulado bit,@Certificado nvarchar(100),@EquipoId int,@Fecha date,@Hallazgos nvarchar(2000),@Laboratorio nvarchar(150),@Medicion nvarchar(1000),@MotivoAnulacion nvarchar(1000),@ProximaFecha date,@Registrado datetimeoffset,@Responsable nvarchar(150),@Resultado nvarchar(30),@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfControlTecnico] ([Anulado],[Certificado],[EquipoId],[Fecha],[Hallazgos],[Laboratorio],[Medicion],[MotivoAnulacion],[ProximaFecha],[Registrado],[Responsable],[Resultado],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Anulado,@Certificado,@EquipoId,@Fecha,@Hallazgos,@Laboratorio,@Medicion,@MotivoAnulacion,@ProximaFecha,@Registrado,@Responsable,@Resultado,@Tipo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfControlTecnico_Actualizar @Id int,@Anulado bit,@Certificado nvarchar(100),@EquipoId int,@Fecha date,@Hallazgos nvarchar(2000),@Laboratorio nvarchar(150),@Medicion nvarchar(1000),@MotivoAnulacion nvarchar(1000),@ProximaFecha date,@Registrado datetimeoffset,@Responsable nvarchar(150),@Resultado nvarchar(30),@Tipo nvarchar(30),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfControlTecnico] SET [Anulado]=@Anulado,[Certificado]=@Certificado,[EquipoId]=@EquipoId,[Fecha]=@Fecha,[Hallazgos]=@Hallazgos,[Laboratorio]=@Laboratorio,[Medicion]=@Medicion,[MotivoAnulacion]=@MotivoAnulacion,[ProximaFecha]=@ProximaFecha,[Registrado]=@Registrado,[Responsable]=@Responsable,[Resultado]=@Resultado,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfControlTecnico_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfControlTecnico] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEquipo_Insertar @Activo bit,@Actualizado datetimeoffset,@AlmacenamientoGb int,@AntivirusInstalado bit,@Capacidad nvarchar(100),@CategoriaId int,@Codigo nvarchar(30),@CodigoAnterior nvarchar(50),@Condicion nvarchar(30),@ContratoCompra nvarchar(100),@Costo decimal(18,2),@Criticidad nvarchar(30),@Dominio nvarchar(150),@Especialidad nvarchar(30),@Estado nvarchar(30),@Factura nvarchar(100),@FechaCompra date,@FechaFabricacion date,@FechaRegistro datetimeoffset,@FuenteEnergia nvarchar(100),@GarantiaHasta date,@Hostname nvarchar(100),@Ip nvarchar(45),@LicenciaWindows bit,@LocalizacionTecnica nvarchar(200),@Mac nvarchar(32),@ManejaMouse bit,@ManejaTeclado bit,@ManualReferencia nvarchar(200),@Marca nvarchar(80),@Modelo nvarchar(100),@MonitorConexion nvarchar(80),@MonitorMarca nvarchar(80),@MonitorModelo nvarchar(100),@MonitorObservaciones nvarchar(500),@MonitorResolucion nvarchar(40),@MonitorSerie nvarchar(100),@MonitorTamano nvarchar(30),@Nombre nvarchar(150),@Observaciones nvarchar(3000),@Potencia nvarchar(80),@Procesador nvarchar(150),@Propiedad nvarchar(30),@ProveedorId int,@PuestaServicio date,@RamGb int,@RangoMedicion nvarchar(100),@RegistroSanitario nvarchar(100),@RequiereCalibracion bit,@RequisitosInstalacion nvarchar(500),@ResponsableId int,@RiesgoDispositivo nvarchar(30),@Serie nvarchar(100),@SistemaOperativo nvarchar(150),@SoporteVital bit,@TipoAlmacenamiento nvarchar(40),@UbicacionId int,@UsoPrevisto nvarchar(200),@ValorResidual decimal(18,2),@VersionBios nvarchar(100),@VidaUtilMeses int,@Virtual bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfEquipo] ([Activo],[Actualizado],[AlmacenamientoGb],[AntivirusInstalado],[Capacidad],[CategoriaId],[Codigo],[CodigoAnterior],[Condicion],[ContratoCompra],[Costo],[Criticidad],[Dominio],[Especialidad],[Estado],[Factura],[FechaCompra],[FechaFabricacion],[FechaRegistro],[FuenteEnergia],[GarantiaHasta],[Hostname],[Ip],[LicenciaWindows],[LocalizacionTecnica],[Mac],[ManejaMouse],[ManejaTeclado],[ManualReferencia],[Marca],[Modelo],[MonitorConexion],[MonitorMarca],[MonitorModelo],[MonitorObservaciones],[MonitorResolucion],[MonitorSerie],[MonitorTamano],[Nombre],[Observaciones],[Potencia],[Procesador],[Propiedad],[ProveedorId],[PuestaServicio],[RamGb],[RangoMedicion],[RegistroSanitario],[RequiereCalibracion],[RequisitosInstalacion],[ResponsableId],[RiesgoDispositivo],[Serie],[SistemaOperativo],[SoporteVital],[TipoAlmacenamiento],[UbicacionId],[UsoPrevisto],[ValorResidual],[VersionBios],[VidaUtilMeses],[Virtual]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Actualizado,@AlmacenamientoGb,@AntivirusInstalado,@Capacidad,@CategoriaId,@Codigo,@CodigoAnterior,@Condicion,@ContratoCompra,@Costo,@Criticidad,@Dominio,@Especialidad,@Estado,@Factura,@FechaCompra,@FechaFabricacion,@FechaRegistro,@FuenteEnergia,@GarantiaHasta,@Hostname,@Ip,@LicenciaWindows,@LocalizacionTecnica,@Mac,@ManejaMouse,@ManejaTeclado,@ManualReferencia,@Marca,@Modelo,@MonitorConexion,@MonitorMarca,@MonitorModelo,@MonitorObservaciones,@MonitorResolucion,@MonitorSerie,@MonitorTamano,@Nombre,@Observaciones,@Potencia,@Procesador,@Propiedad,@ProveedorId,@PuestaServicio,@RamGb,@RangoMedicion,@RegistroSanitario,@RequiereCalibracion,@RequisitosInstalacion,@ResponsableId,@RiesgoDispositivo,@Serie,@SistemaOperativo,@SoporteVital,@TipoAlmacenamiento,@UbicacionId,@UsoPrevisto,@ValorResidual,@VersionBios,@VidaUtilMeses,@Virtual);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEquipo_Actualizar @Id int,@Activo bit,@Actualizado datetimeoffset,@AlmacenamientoGb int,@AntivirusInstalado bit,@Capacidad nvarchar(100),@CategoriaId int,@Codigo nvarchar(30),@CodigoAnterior nvarchar(50),@Condicion nvarchar(30),@ContratoCompra nvarchar(100),@Costo decimal(18,2),@Criticidad nvarchar(30),@Dominio nvarchar(150),@Especialidad nvarchar(30),@Estado nvarchar(30),@Factura nvarchar(100),@FechaCompra date,@FechaFabricacion date,@FechaRegistro datetimeoffset,@FuenteEnergia nvarchar(100),@GarantiaHasta date,@Hostname nvarchar(100),@Ip nvarchar(45),@LicenciaWindows bit,@LocalizacionTecnica nvarchar(200),@Mac nvarchar(32),@ManejaMouse bit,@ManejaTeclado bit,@ManualReferencia nvarchar(200),@Marca nvarchar(80),@Modelo nvarchar(100),@MonitorConexion nvarchar(80),@MonitorMarca nvarchar(80),@MonitorModelo nvarchar(100),@MonitorObservaciones nvarchar(500),@MonitorResolucion nvarchar(40),@MonitorSerie nvarchar(100),@MonitorTamano nvarchar(30),@Nombre nvarchar(150),@Observaciones nvarchar(3000),@Potencia nvarchar(80),@Procesador nvarchar(150),@Propiedad nvarchar(30),@ProveedorId int,@PuestaServicio date,@RamGb int,@RangoMedicion nvarchar(100),@RegistroSanitario nvarchar(100),@RequiereCalibracion bit,@RequisitosInstalacion nvarchar(500),@ResponsableId int,@RiesgoDispositivo nvarchar(30),@Serie nvarchar(100),@SistemaOperativo nvarchar(150),@SoporteVital bit,@TipoAlmacenamiento nvarchar(40),@UbicacionId int,@UsoPrevisto nvarchar(200),@ValorResidual decimal(18,2),@Version_Original binary(8),@VersionBios nvarchar(100),@VidaUtilMeses int,@Virtual bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfEquipo] SET [Activo]=@Activo,[Actualizado]=@Actualizado,[AlmacenamientoGb]=@AlmacenamientoGb,[AntivirusInstalado]=@AntivirusInstalado,[Capacidad]=@Capacidad,[CategoriaId]=@CategoriaId,[Codigo]=@Codigo,[CodigoAnterior]=@CodigoAnterior,[Condicion]=@Condicion,[ContratoCompra]=@ContratoCompra,[Costo]=@Costo,[Criticidad]=@Criticidad,[Dominio]=@Dominio,[Especialidad]=@Especialidad,[Estado]=@Estado,[Factura]=@Factura,[FechaCompra]=@FechaCompra,[FechaFabricacion]=@FechaFabricacion,[FechaRegistro]=@FechaRegistro,[FuenteEnergia]=@FuenteEnergia,[GarantiaHasta]=@GarantiaHasta,[Hostname]=@Hostname,[Ip]=@Ip,[LicenciaWindows]=@LicenciaWindows,[LocalizacionTecnica]=@LocalizacionTecnica,[Mac]=@Mac,[ManejaMouse]=@ManejaMouse,[ManejaTeclado]=@ManejaTeclado,[ManualReferencia]=@ManualReferencia,[Marca]=@Marca,[Modelo]=@Modelo,[MonitorConexion]=@MonitorConexion,[MonitorMarca]=@MonitorMarca,[MonitorModelo]=@MonitorModelo,[MonitorObservaciones]=@MonitorObservaciones,[MonitorResolucion]=@MonitorResolucion,[MonitorSerie]=@MonitorSerie,[MonitorTamano]=@MonitorTamano,[Nombre]=@Nombre,[Observaciones]=@Observaciones,[Potencia]=@Potencia,[Procesador]=@Procesador,[Propiedad]=@Propiedad,[ProveedorId]=@ProveedorId,[PuestaServicio]=@PuestaServicio,[RamGb]=@RamGb,[RangoMedicion]=@RangoMedicion,[RegistroSanitario]=@RegistroSanitario,[RequiereCalibracion]=@RequiereCalibracion,[RequisitosInstalacion]=@RequisitosInstalacion,[ResponsableId]=@ResponsableId,[RiesgoDispositivo]=@RiesgoDispositivo,[Serie]=@Serie,[SistemaOperativo]=@SistemaOperativo,[SoporteVital]=@SoporteVital,[TipoAlmacenamiento]=@TipoAlmacenamiento,[UbicacionId]=@UbicacionId,[UsoPrevisto]=@UsoPrevisto,[ValorResidual]=@ValorResidual,[VersionBios]=@VersionBios,[VidaUtilMeses]=@VidaUtilMeses,[Virtual]=@Virtual OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEquipo_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfEquipo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEventoSeguridad_Insertar @AccionCorrectiva nvarchar(3000),@Analisis nvarchar(3000),@Cierre datetimeoffset,@Codigo nvarchar(30),@Descripcion nvarchar(2000),@EquipoId int,@Estado nvarchar(30),@Fecha date,@FechaLimite date,@FechaReporte date,@Inmoviliza bit,@MedidasInmediatas nvarchar(2000),@ReferenciaExterna nvarchar(100),@Responsable nvarchar(150),@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfEventoSeguridad] ([AccionCorrectiva],[Analisis],[Cierre],[Codigo],[Descripcion],[EquipoId],[Estado],[Fecha],[FechaLimite],[FechaReporte],[Inmoviliza],[MedidasInmediatas],[ReferenciaExterna],[Responsable],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@AccionCorrectiva,@Analisis,@Cierre,@Codigo,@Descripcion,@EquipoId,@Estado,@Fecha,@FechaLimite,@FechaReporte,@Inmoviliza,@MedidasInmediatas,@ReferenciaExterna,@Responsable,@Tipo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEventoSeguridad_Actualizar @Id int,@AccionCorrectiva nvarchar(3000),@Analisis nvarchar(3000),@Cierre datetimeoffset,@Codigo nvarchar(30),@Descripcion nvarchar(2000),@EquipoId int,@Estado nvarchar(30),@Fecha date,@FechaLimite date,@FechaReporte date,@Inmoviliza bit,@MedidasInmediatas nvarchar(2000),@ReferenciaExterna nvarchar(100),@Responsable nvarchar(150),@Tipo nvarchar(30),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfEventoSeguridad] SET [AccionCorrectiva]=@AccionCorrectiva,[Analisis]=@Analisis,[Cierre]=@Cierre,[Codigo]=@Codigo,[Descripcion]=@Descripcion,[EquipoId]=@EquipoId,[Estado]=@Estado,[Fecha]=@Fecha,[FechaLimite]=@FechaLimite,[FechaReporte]=@FechaReporte,[Inmoviliza]=@Inmoviliza,[MedidasInmediatas]=@MedidasInmediatas,[ReferenciaExterna]=@ReferenciaExterna,[Responsable]=@Responsable,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEventoSeguridad_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfEventoSeguridad] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEvidenciaGi_Insertar @Clave nvarchar(80),@Fecha datetimeoffset,@GestionId int,@Longitud bigint,@Nombre nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfEvidenciaGi] ([Clave],[Fecha],[GestionId],[Longitud],[Nombre],[Sha256],[TipoContenido],[UsuarioId]) OUTPUT INSERTED.[Id] VALUES (@Clave,@Fecha,@GestionId,@Longitud,@Nombre,@Sha256,@TipoContenido,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEvidenciaGi_Actualizar @Id int,@Clave nvarchar(80),@Fecha datetimeoffset,@GestionId int,@Longitud bigint,@Nombre nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfEvidenciaGi] SET [Clave]=@Clave,[Fecha]=@Fecha,[GestionId]=@GestionId,[Longitud]=@Longitud,[Nombre]=@Nombre,[Sha256]=@Sha256,[TipoContenido]=@TipoContenido,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfEvidenciaGi_Eliminar @Id int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfEvidenciaGi] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfGestionInformacion_Insertar @Actualizado datetimeoffset,@CerradoPorId int,@Cierre datetimeoffset,@DatosJson nvarchar(max),@Descripcion nvarchar(3000),@Ejecutada date,@EquipoId int,@Estado nvarchar(30),@Fecha date,@Limite date,@Proceso nvarchar(30),@ProximaFecha date,@Registrado datetimeoffset,@Responsable nvarchar(150),@Resultado nvarchar(4000),@Solicitante nvarchar(150),@Titulo nvarchar(200),@Unidad nvarchar(150),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfGestionInformacion] ([Actualizado],[CerradoPorId],[Cierre],[DatosJson],[Descripcion],[Ejecutada],[EquipoId],[Estado],[Fecha],[Limite],[Proceso],[ProximaFecha],[Registrado],[Responsable],[Resultado],[Solicitante],[Titulo],[Unidad],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Actualizado,@CerradoPorId,@Cierre,@DatosJson,@Descripcion,@Ejecutada,@EquipoId,@Estado,@Fecha,@Limite,@Proceso,@ProximaFecha,@Registrado,@Responsable,@Resultado,@Solicitante,@Titulo,@Unidad,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfGestionInformacion_Actualizar @Id int,@Actualizado datetimeoffset,@CerradoPorId int,@Cierre datetimeoffset,@DatosJson nvarchar(max),@Descripcion nvarchar(3000),@Ejecutada date,@EquipoId int,@Estado nvarchar(30),@Fecha date,@Limite date,@Proceso nvarchar(30),@ProximaFecha date,@Registrado datetimeoffset,@Responsable nvarchar(150),@Resultado nvarchar(4000),@Solicitante nvarchar(150),@Titulo nvarchar(200),@Unidad nvarchar(150),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfGestionInformacion] SET [Actualizado]=@Actualizado,[CerradoPorId]=@CerradoPorId,[Cierre]=@Cierre,[DatosJson]=@DatosJson,[Descripcion]=@Descripcion,[Ejecutada]=@Ejecutada,[EquipoId]=@EquipoId,[Estado]=@Estado,[Fecha]=@Fecha,[Limite]=@Limite,[Proceso]=@Proceso,[ProximaFecha]=@ProximaFecha,[Registrado]=@Registrado,[Responsable]=@Responsable,[Resultado]=@Resultado,[Solicitante]=@Solicitante,[Titulo]=@Titulo,[Unidad]=@Unidad,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfGestionInformacion_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfGestionInformacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfImportacion_Insertar @Id uniqueidentifier,@Archivo nvarchar(180),@Confirmada bit,@DatosJson nvarchar(max),@Especialidad nvarchar(30),@Fecha datetimeoffset,@Sha256 nvarchar(64),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfImportacion] ([Id],[Archivo],[Confirmada],[DatosJson],[Especialidad],[Fecha],[Sha256],[UsuarioId]) OUTPUT INSERTED.[Version] VALUES (@Id,@Archivo,@Confirmada,@DatosJson,@Especialidad,@Fecha,@Sha256,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfImportacion_Actualizar @Id uniqueidentifier,@Archivo nvarchar(180),@Confirmada bit,@DatosJson nvarchar(max),@Especialidad nvarchar(30),@Fecha datetimeoffset,@Sha256 nvarchar(64),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfImportacion] SET [Archivo]=@Archivo,[Confirmada]=@Confirmada,[DatosJson]=@DatosJson,[Especialidad]=@Especialidad,[Fecha]=@Fecha,[Sha256]=@Sha256,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfImportacion_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfImportacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfIncidencia_Insertar @Codigo nvarchar(30),@Descripcion nvarchar(3000),@EquipoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@OrdenId int,@Prioridad nvarchar(30),@Reportante nvarchar(150),@Resuelta datetimeoffset,@Solucion nvarchar(3000),@Tecnico nvarchar(150),@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfIncidencia] ([Codigo],[Descripcion],[EquipoId],[Estado],[Fecha],[OrdenId],[Prioridad],[Reportante],[Resuelta],[Solucion],[Tecnico],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Codigo,@Descripcion,@EquipoId,@Estado,@Fecha,@OrdenId,@Prioridad,@Reportante,@Resuelta,@Solucion,@Tecnico,@Tipo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfIncidencia_Actualizar @Id int,@Codigo nvarchar(30),@Descripcion nvarchar(3000),@EquipoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@OrdenId int,@Prioridad nvarchar(30),@Reportante nvarchar(150),@Resuelta datetimeoffset,@Solucion nvarchar(3000),@Tecnico nvarchar(150),@Tipo nvarchar(30),@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfIncidencia] SET [Codigo]=@Codigo,[Descripcion]=@Descripcion,[EquipoId]=@EquipoId,[Estado]=@Estado,[Fecha]=@Fecha,[OrdenId]=@OrdenId,[Prioridad]=@Prioridad,[Reportante]=@Reportante,[Resuelta]=@Resuelta,[Solucion]=@Solucion,[Tecnico]=@Tecnico,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfIncidencia_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfIncidencia] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfInstalacion_Insertar @EquipoId int,@Fecha date,@FechaRetiro date,@LicenciaId int,@Retirada bit,@VersionInstalada nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfInstalacion] ([EquipoId],[Fecha],[FechaRetiro],[LicenciaId],[Retirada],[VersionInstalada]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@EquipoId,@Fecha,@FechaRetiro,@LicenciaId,@Retirada,@VersionInstalada);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfInstalacion_Actualizar @Id int,@EquipoId int,@Fecha date,@FechaRetiro date,@LicenciaId int,@Retirada bit,@Version_Original binary(8),@VersionInstalada nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfInstalacion] SET [EquipoId]=@EquipoId,[Fecha]=@Fecha,[FechaRetiro]=@FechaRetiro,[LicenciaId]=@LicenciaId,[Retirada]=@Retirada,[VersionInstalada]=@VersionInstalada OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfInstalacion_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfInstalacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfInventario_Insertar @Cierre datetimeoffset,@Especialidad nvarchar(30),@Estado nvarchar(30),@Fecha date,@Nombre nvarchar(150),@Observaciones nvarchar(2000),@UbicacionId int,@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfInventario] ([Cierre],[Especialidad],[Estado],[Fecha],[Nombre],[Observaciones],[UbicacionId],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Cierre,@Especialidad,@Estado,@Fecha,@Nombre,@Observaciones,@UbicacionId,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfInventario_Actualizar @Id int,@Cierre datetimeoffset,@Especialidad nvarchar(30),@Estado nvarchar(30),@Fecha date,@Nombre nvarchar(150),@Observaciones nvarchar(2000),@UbicacionId int,@UsuarioId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfInventario] SET [Cierre]=@Cierre,[Especialidad]=@Especialidad,[Estado]=@Estado,[Fecha]=@Fecha,[Nombre]=@Nombre,[Observaciones]=@Observaciones,[UbicacionId]=@UbicacionId,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfInventario_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfInventario] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfLicencia_Insertar @Activa bit,@Cupos int,@Fabricante nvarchar(100),@Inicio date,@Observaciones nvarchar(2000),@Producto nvarchar(150),@ProveedorId int,@Referencia nvarchar(100),@Tipo nvarchar(30),@Vence date,@VersionProducto nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfLicencia] ([Activa],[Cupos],[Fabricante],[Inicio],[Observaciones],[Producto],[ProveedorId],[Referencia],[Tipo],[Vence],[VersionProducto]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Cupos,@Fabricante,@Inicio,@Observaciones,@Producto,@ProveedorId,@Referencia,@Tipo,@Vence,@VersionProducto);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfLicencia_Actualizar @Id int,@Activa bit,@Cupos int,@Fabricante nvarchar(100),@Inicio date,@Observaciones nvarchar(2000),@Producto nvarchar(150),@ProveedorId int,@Referencia nvarchar(100),@Tipo nvarchar(30),@Vence date,@Version_Original binary(8),@VersionProducto nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfLicencia] SET [Activa]=@Activa,[Cupos]=@Cupos,[Fabricante]=@Fabricante,[Inicio]=@Inicio,[Observaciones]=@Observaciones,[Producto]=@Producto,[ProveedorId]=@ProveedorId,[Referencia]=@Referencia,[Tipo]=@Tipo,[Vence]=@Vence,[VersionProducto]=@VersionProducto OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfLicencia_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfLicencia] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMantenimiento_Insertar @Cierre date,@Costo decimal(18,2),@Descripcion nvarchar(2000),@Diagnostico nvarchar(2000),@Eliminado bit,@EquipoId int,@Estado nvarchar(30),@EstadoPrevio nvarchar(30),@Inicio date,@MotivoNoRealizado nvarchar(2000),@PlanId int,@Programada date,@ProveedorId int,@Pruebas nvarchar(2000),@Realizado bit,@RecepcionTecnico datetimeoffset,@RegistradoPorId int,@Repuestos nvarchar(2000),@ResultadoPorId int,@Tecnico nvarchar(150),@Tipo nvarchar(30),@Trabajo nvarchar(3000),@UsuarioTecnicoId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfMantenimiento] ([Cierre],[Costo],[Descripcion],[Diagnostico],[Eliminado],[EquipoId],[Estado],[EstadoPrevio],[Inicio],[MotivoNoRealizado],[PlanId],[Programada],[ProveedorId],[Pruebas],[Realizado],[RecepcionTecnico],[RegistradoPorId],[Repuestos],[ResultadoPorId],[Tecnico],[Tipo],[Trabajo],[UsuarioTecnicoId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Cierre,@Costo,@Descripcion,@Diagnostico,@Eliminado,@EquipoId,@Estado,@EstadoPrevio,@Inicio,@MotivoNoRealizado,@PlanId,@Programada,@ProveedorId,@Pruebas,@Realizado,@RecepcionTecnico,@RegistradoPorId,@Repuestos,@ResultadoPorId,@Tecnico,@Tipo,@Trabajo,@UsuarioTecnicoId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMantenimiento_Actualizar @Id int,@Cierre date,@Costo decimal(18,2),@Descripcion nvarchar(2000),@Diagnostico nvarchar(2000),@Eliminado bit,@EquipoId int,@Estado nvarchar(30),@EstadoPrevio nvarchar(30),@Inicio date,@MotivoNoRealizado nvarchar(2000),@PlanId int,@Programada date,@ProveedorId int,@Pruebas nvarchar(2000),@Realizado bit,@RecepcionTecnico datetimeoffset,@RegistradoPorId int,@Repuestos nvarchar(2000),@ResultadoPorId int,@Tecnico nvarchar(150),@Tipo nvarchar(30),@Trabajo nvarchar(3000),@UsuarioTecnicoId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfMantenimiento] SET [Cierre]=@Cierre,[Costo]=@Costo,[Descripcion]=@Descripcion,[Diagnostico]=@Diagnostico,[Eliminado]=@Eliminado,[EquipoId]=@EquipoId,[Estado]=@Estado,[EstadoPrevio]=@EstadoPrevio,[Inicio]=@Inicio,[MotivoNoRealizado]=@MotivoNoRealizado,[PlanId]=@PlanId,[Programada]=@Programada,[ProveedorId]=@ProveedorId,[Pruebas]=@Pruebas,[Realizado]=@Realizado,[RecepcionTecnico]=@RecepcionTecnico,[RegistradoPorId]=@RegistradoPorId,[Repuestos]=@Repuestos,[ResultadoPorId]=@ResultadoPorId,[Tecnico]=@Tecnico,[Tipo]=@Tipo,[Trabajo]=@Trabajo,[UsuarioTecnicoId]=@UsuarioTecnicoId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMantenimiento_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfMantenimiento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMovimiento_Insertar @Antes nvarchar(max),@Despues nvarchar(max),@EquipoId int,@Fecha datetimeoffset,@Motivo nvarchar(1000),@OrdenId int,@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfMovimiento] ([Antes],[Despues],[EquipoId],[Fecha],[Motivo],[OrdenId],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Id] VALUES (@Antes,@Despues,@EquipoId,@Fecha,@Motivo,@OrdenId,@Tipo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMovimiento_Actualizar @Id int,@Antes nvarchar(max),@Despues nvarchar(max),@EquipoId int,@Fecha datetimeoffset,@Motivo nvarchar(1000),@OrdenId int,@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfMovimiento] SET [Antes]=@Antes,[Despues]=@Despues,[EquipoId]=@EquipoId,[Fecha]=@Fecha,[Motivo]=@Motivo,[OrdenId]=@OrdenId,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMovimiento_Eliminar @Id int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfMovimiento] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMovimientoRepuesto_Insertar @Cantidad decimal(18,2),@CostoUnitario decimal(18,2),@Fecha datetimeoffset,@Motivo nvarchar(1000),@OrdenId int,@RepuestoId int,@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfMovimientoRepuesto] ([Cantidad],[CostoUnitario],[Fecha],[Motivo],[OrdenId],[RepuestoId],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Id] VALUES (@Cantidad,@CostoUnitario,@Fecha,@Motivo,@OrdenId,@RepuestoId,@Tipo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMovimientoRepuesto_Actualizar @Id int,@Cantidad decimal(18,2),@CostoUnitario decimal(18,2),@Fecha datetimeoffset,@Motivo nvarchar(1000),@OrdenId int,@RepuestoId int,@Tipo nvarchar(30),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfMovimientoRepuesto] SET [Cantidad]=@Cantidad,[CostoUnitario]=@CostoUnitario,[Fecha]=@Fecha,[Motivo]=@Motivo,[OrdenId]=@OrdenId,[RepuestoId]=@RepuestoId,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfMovimientoRepuesto_Eliminar @Id int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfMovimientoRepuesto] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfOrigenBackup_Insertar @Activo bit,@Descripcion nvarchar(1000),@Nas nvarchar(150),@Nombre nvarchar(200),@RutaEquipo nvarchar(500),@RutaNas nvarchar(500),@RutaNube nvarchar(500),@RutaServidorLocal nvarchar(500)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfOrigenBackup] ([Activo],[Descripcion],[Nas],[Nombre],[RutaEquipo],[RutaNas],[RutaNube],[RutaServidorLocal]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Descripcion,@Nas,@Nombre,@RutaEquipo,@RutaNas,@RutaNube,@RutaServidorLocal);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfOrigenBackup_Actualizar @Id int,@Activo bit,@Descripcion nvarchar(1000),@Nas nvarchar(150),@Nombre nvarchar(200),@RutaEquipo nvarchar(500),@RutaNas nvarchar(500),@RutaNube nvarchar(500),@RutaServidorLocal nvarchar(500),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfOrigenBackup] SET [Activo]=@Activo,[Descripcion]=@Descripcion,[Nas]=@Nas,[Nombre]=@Nombre,[RutaEquipo]=@RutaEquipo,[RutaNas]=@RutaNas,[RutaNube]=@RutaNube,[RutaServidorLocal]=@RutaServidorLocal OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfOrigenBackup_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfOrigenBackup] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfPlanMantenimiento_Insertar @Actividades nvarchar(2000),@Activo bit,@EquipoId int,@FrecuenciaMeses int,@Nombre nvarchar(200),@ProximaFecha date
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfPlanMantenimiento] ([Actividades],[Activo],[EquipoId],[FrecuenciaMeses],[Nombre],[ProximaFecha]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Actividades,@Activo,@EquipoId,@FrecuenciaMeses,@Nombre,@ProximaFecha);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfPlanMantenimiento_Actualizar @Id int,@Actividades nvarchar(2000),@Activo bit,@EquipoId int,@FrecuenciaMeses int,@Nombre nvarchar(200),@ProximaFecha date,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfPlanMantenimiento] SET [Actividades]=@Actividades,[Activo]=@Activo,[EquipoId]=@EquipoId,[FrecuenciaMeses]=@FrecuenciaMeses,[Nombre]=@Nombre,[ProximaFecha]=@ProximaFecha OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfPlanMantenimiento_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfPlanMantenimiento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfProveedor_Insertar @Activo bit,@Contacto nvarchar(100),@Direccion nvarchar(200),@Email nvarchar(150),@Especialidad nvarchar(30),@Nit nvarchar(30),@Nombre nvarchar(150),@Telefono nvarchar(40)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfProveedor] ([Activo],[Contacto],[Direccion],[Email],[Especialidad],[Nit],[Nombre],[Telefono]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Contacto,@Direccion,@Email,@Especialidad,@Nit,@Nombre,@Telefono);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfProveedor_Actualizar @Id int,@Activo bit,@Contacto nvarchar(100),@Direccion nvarchar(200),@Email nvarchar(150),@Especialidad nvarchar(30),@Nit nvarchar(30),@Nombre nvarchar(150),@Telefono nvarchar(40),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfProveedor] SET [Activo]=@Activo,[Contacto]=@Contacto,[Direccion]=@Direccion,[Email]=@Email,[Especialidad]=@Especialidad,[Nit]=@Nit,[Nombre]=@Nombre,[Telefono]=@Telefono OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfProveedor_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfProveedor] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfRepuesto_Insertar @Activo bit,@Codigo nvarchar(30),@CostoPromedio decimal(18,2),@Especialidad nvarchar(30),@Existencia decimal(18,2),@Minimo decimal(18,2),@Nombre nvarchar(150),@Unidad nvarchar(40)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfRepuesto] ([Activo],[Codigo],[CostoPromedio],[Especialidad],[Existencia],[Minimo],[Nombre],[Unidad]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Codigo,@CostoPromedio,@Especialidad,@Existencia,@Minimo,@Nombre,@Unidad);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfRepuesto_Actualizar @Id int,@Activo bit,@Codigo nvarchar(30),@CostoPromedio decimal(18,2),@Especialidad nvarchar(30),@Existencia decimal(18,2),@Minimo decimal(18,2),@Nombre nvarchar(150),@Unidad nvarchar(40),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfRepuesto] SET [Activo]=@Activo,[Codigo]=@Codigo,[CostoPromedio]=@CostoPromedio,[Especialidad]=@Especialidad,[Existencia]=@Existencia,[Minimo]=@Minimo,[Nombre]=@Nombre,[Unidad]=@Unidad OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfRepuesto_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfRepuesto] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfSalidaEquipo_Insertar @Accesorios nvarchar(1000),@Codigo nvarchar(30),@CondicionesRetorno nvarchar(3000),@CondicionesSalida nvarchar(2000),@Destino nvarchar(300),@EntregadoPor nvarchar(150),@EquipoId int,@Estado nvarchar(30),@EstadoPrevio nvarchar(30),@FechaRetorno date,@FechaSalida date,@Motivo nvarchar(2000),@OrdenId int,@ProveedorId int,@RecibidoPorClinica nvarchar(150),@RecibidoPorProveedor nvarchar(150),@RetornoPrevisto date,@UsuarioId int,@UsuarioRetornoId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfSalidaEquipo] ([Accesorios],[Codigo],[CondicionesRetorno],[CondicionesSalida],[Destino],[EntregadoPor],[EquipoId],[Estado],[EstadoPrevio],[FechaRetorno],[FechaSalida],[Motivo],[OrdenId],[ProveedorId],[RecibidoPorClinica],[RecibidoPorProveedor],[RetornoPrevisto],[UsuarioId],[UsuarioRetornoId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Accesorios,@Codigo,@CondicionesRetorno,@CondicionesSalida,@Destino,@EntregadoPor,@EquipoId,@Estado,@EstadoPrevio,@FechaRetorno,@FechaSalida,@Motivo,@OrdenId,@ProveedorId,@RecibidoPorClinica,@RecibidoPorProveedor,@RetornoPrevisto,@UsuarioId,@UsuarioRetornoId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfSalidaEquipo_Actualizar @Id int,@Accesorios nvarchar(1000),@Codigo nvarchar(30),@CondicionesRetorno nvarchar(3000),@CondicionesSalida nvarchar(2000),@Destino nvarchar(300),@EntregadoPor nvarchar(150),@EquipoId int,@Estado nvarchar(30),@EstadoPrevio nvarchar(30),@FechaRetorno date,@FechaSalida date,@Motivo nvarchar(2000),@OrdenId int,@ProveedorId int,@RecibidoPorClinica nvarchar(150),@RecibidoPorProveedor nvarchar(150),@RetornoPrevisto date,@UsuarioId int,@UsuarioRetornoId int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfSalidaEquipo] SET [Accesorios]=@Accesorios,[Codigo]=@Codigo,[CondicionesRetorno]=@CondicionesRetorno,[CondicionesSalida]=@CondicionesSalida,[Destino]=@Destino,[EntregadoPor]=@EntregadoPor,[EquipoId]=@EquipoId,[Estado]=@Estado,[EstadoPrevio]=@EstadoPrevio,[FechaRetorno]=@FechaRetorno,[FechaSalida]=@FechaSalida,[Motivo]=@Motivo,[OrdenId]=@OrdenId,[ProveedorId]=@ProveedorId,[RecibidoPorClinica]=@RecibidoPorClinica,[RecibidoPorProveedor]=@RecibidoPorProveedor,[RetornoPrevisto]=@RetornoPrevisto,[UsuarioId]=@UsuarioId,[UsuarioRetornoId]=@UsuarioRetornoId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfSalidaEquipo_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfSalidaEquipo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfSeguimientoGi_Insertar @Accion nvarchar(60),@DatosJson nvarchar(max),@Fecha datetimeoffset,@GestionId int,@Nota nvarchar(4000),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfSeguimientoGi] ([Accion],[DatosJson],[Fecha],[GestionId],[Nota],[UsuarioId]) OUTPUT INSERTED.[Id] VALUES (@Accion,@DatosJson,@Fecha,@GestionId,@Nota,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfSeguimientoGi_Actualizar @Id int,@Accion nvarchar(60),@DatosJson nvarchar(max),@Fecha datetimeoffset,@GestionId int,@Nota nvarchar(4000),@UsuarioId int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfSeguimientoGi] SET [Accion]=@Accion,[DatosJson]=@DatosJson,[Fecha]=@Fecha,[GestionId]=@GestionId,[Nota]=@Nota,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfSeguimientoGi_Eliminar @Id int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfSeguimientoGi] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfUbicacion_Insertar @Activa bit,@DependenciaId int,@Especialidad nvarchar(30),@Nombre nvarchar(120)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfUbicacion] ([Activa],[DependenciaId],[Especialidad],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@DependenciaId,@Especialidad,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfUbicacion_Actualizar @Id int,@Activa bit,@DependenciaId int,@Especialidad nvarchar(30),@Nombre nvarchar(120),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfUbicacion] SET [Activa]=@Activa,[DependenciaId]=@DependenciaId,[Especialidad]=@Especialidad,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfUbicacion_Eliminar @Id int,@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[AfUbicacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
