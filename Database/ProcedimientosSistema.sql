-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalCompromisos_Insertar @Completado bit,@CompletadoEn datetimeoffset,@Descripcion nvarchar(250),@RegistroId int,@Responsable nvarchar(120),@Resultado nvarchar(2000),@Vencimiento datetime2
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[CalCompromisos] ([Completado],[CompletadoEn],[Descripcion],[RegistroId],[Responsable],[Resultado],[Vencimiento]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Completado,@CompletadoEn,@Descripcion,@RegistroId,@Responsable,@Resultado,@Vencimiento); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalCompromisos_Actualizar @Id int,@Completado bit,@CompletadoEn datetimeoffset,@Descripcion nvarchar(250),@RegistroId int,@Responsable nvarchar(120),@Resultado nvarchar(2000),@Vencimiento datetime2,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[CalCompromisos] SET [Completado]=@Completado,[CompletadoEn]=@CompletadoEn,[Descripcion]=@Descripcion,[RegistroId]=@RegistroId,[Responsable]=@Responsable,[Resultado]=@Resultado,[Vencimiento]=@Vencimiento OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalCompromisos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalCompromisos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalConfiguracion_Insertar @Id int,@DiasAlerta int,@DiasPqrsf int,@ExigirCompromisosCerrados bit,@MaxArchivoMb int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[CalConfiguracion] ([Id],[DiasAlerta],[DiasPqrsf],[ExigirCompromisosCerrados],[MaxArchivoMb]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@DiasAlerta,@DiasPqrsf,@ExigirCompromisosCerrados,@MaxArchivoMb); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalConfiguracion_Actualizar @Id int,@DiasAlerta int,@DiasPqrsf int,@ExigirCompromisosCerrados bit,@MaxArchivoMb int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[CalConfiguracion] SET [DiasAlerta]=@DiasAlerta,[DiasPqrsf]=@DiasPqrsf,[ExigirCompromisosCerrados]=@ExigirCompromisosCerrados,[MaxArchivoMb]=@MaxArchivoMb OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalConfiguracion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalConfiguracion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalEvidencias_Insertar @Bytes bigint,@Clave nvarchar(80),@Fecha datetimeoffset,@Nombre nvarchar(180),@RegistroId int,@Sha256 nvarchar(64),@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[CalEvidencias] ([Bytes],[Clave],[Fecha],[Nombre],[RegistroId],[Sha256],[Usuario]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Bytes,@Clave,@Fecha,@Nombre,@RegistroId,@Sha256,@Usuario); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalEvidencias_Actualizar @Id int,@Bytes bigint,@Clave nvarchar(80),@Fecha datetimeoffset,@Nombre nvarchar(180),@RegistroId int,@Sha256 nvarchar(64),@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[CalEvidencias] SET [Bytes]=@Bytes,[Clave]=@Clave,[Fecha]=@Fecha,[Nombre]=@Nombre,[RegistroId]=@RegistroId,[Sha256]=@Sha256,[Usuario]=@Usuario WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalEvidencias_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalEvidencias] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRegistros_Insertar @Actualizado datetimeoffset,@Analisis nvarchar(4000),@Codigo nvarchar(40),@Control nvarchar(2000),@Creado datetimeoffset,@CreadoPor nvarchar(100),@DatosJson nvarchar(max),@Denominador decimal(18,4),@Descripcion nvarchar(4000),@Enlace nvarchar(500),@Estado nvarchar(20),@Fecha datetime2,@Impacto int,@Meta decimal(7,4),@MetaMinima bit,@Numerador decimal(18,4),@Prioridad nvarchar(20),@Probabilidad int,@Proceso nvarchar(120),@Responsable nvarchar(120),@Revision nvarchar(30),@Tipo nvarchar(30),@Titulo nvarchar(180),@Vencimiento datetime2
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[CalRegistros] ([Actualizado],[Analisis],[Codigo],[Control],[Creado],[CreadoPor],[DatosJson],[Denominador],[Descripcion],[Enlace],[Estado],[Fecha],[Impacto],[Meta],[MetaMinima],[Numerador],[Prioridad],[Probabilidad],[Proceso],[Responsable],[Revision],[Tipo],[Titulo],[Vencimiento]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@Analisis,@Codigo,@Control,@Creado,@CreadoPor,@DatosJson,@Denominador,@Descripcion,@Enlace,@Estado,@Fecha,@Impacto,@Meta,@MetaMinima,@Numerador,@Prioridad,@Probabilidad,@Proceso,@Responsable,@Revision,@Tipo,@Titulo,@Vencimiento); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRegistros_Actualizar @Id int,@Actualizado datetimeoffset,@Analisis nvarchar(4000),@Codigo nvarchar(40),@Control nvarchar(2000),@Creado datetimeoffset,@CreadoPor nvarchar(100),@DatosJson nvarchar(max),@Denominador decimal(18,4),@Descripcion nvarchar(4000),@Enlace nvarchar(500),@Estado nvarchar(20),@Fecha datetime2,@Impacto int,@Meta decimal(7,4),@MetaMinima bit,@Numerador decimal(18,4),@Prioridad nvarchar(20),@Probabilidad int,@Proceso nvarchar(120),@Responsable nvarchar(120),@Revision nvarchar(30),@Tipo nvarchar(30),@Titulo nvarchar(180),@Vencimiento datetime2,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[CalRegistros] SET [Actualizado]=@Actualizado,[Analisis]=@Analisis,[Codigo]=@Codigo,[Control]=@Control,[Creado]=@Creado,[CreadoPor]=@CreadoPor,[DatosJson]=@DatosJson,[Denominador]=@Denominador,[Descripcion]=@Descripcion,[Enlace]=@Enlace,[Estado]=@Estado,[Fecha]=@Fecha,[Impacto]=@Impacto,[Meta]=@Meta,[MetaMinima]=@MetaMinima,[Numerador]=@Numerador,[Prioridad]=@Prioridad,[Probabilidad]=@Probabilidad,[Proceso]=@Proceso,[Responsable]=@Responsable,[Revision]=@Revision,[Tipo]=@Tipo,[Titulo]=@Titulo,[Vencimiento]=@Vencimiento OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRegistros_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalRegistros] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRevisiones_Insertar @DatosJson nvarchar(max),@Fecha datetimeoffset,@RegistroId int,@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[CalRevisiones] ([DatosJson],[Fecha],[RegistroId],[Usuario]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@DatosJson,@Fecha,@RegistroId,@Usuario); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRevisiones_Actualizar @Id int,@DatosJson nvarchar(max),@Fecha datetimeoffset,@RegistroId int,@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[CalRevisiones] SET [DatosJson]=@DatosJson,[Fecha]=@Fecha,[RegistroId]=@RegistroId,[Usuario]=@Usuario WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRevisiones_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalRevisiones] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalSeguimientos_Insertar @Estado nvarchar(20),@Fecha datetimeoffset,@Nota nvarchar(4000),@RegistroId int,@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[CalSeguimientos] ([Estado],[Fecha],[Nota],[RegistroId],[Usuario]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Estado,@Fecha,@Nota,@RegistroId,@Usuario); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalSeguimientos_Actualizar @Id int,@Estado nvarchar(20),@Fecha datetimeoffset,@Nota nvarchar(4000),@RegistroId int,@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[CalSeguimientos] SET [Estado]=@Estado,[Fecha]=@Fecha,[Nota]=@Nota,[RegistroId]=@RegistroId,[Usuario]=@Usuario WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalSeguimientos_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalSeguimientos] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalVinculos_Insertar @Fecha datetimeoffset,@Fuente nvarchar(30),@Justificacion nvarchar(500),@MotivoRetiro nvarchar(500),@OrigenId int,@RegistroId int,@Retirado bit,@RetiradoEn datetimeoffset,@RetiradoPor nvarchar(100),@Sincronizar bit,@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[CalVinculos] ([Fecha],[Fuente],[Justificacion],[MotivoRetiro],[OrigenId],[RegistroId],[Retirado],[RetiradoEn],[RetiradoPor],[Sincronizar],[Usuario]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Fecha,@Fuente,@Justificacion,@MotivoRetiro,@OrigenId,@RegistroId,@Retirado,@RetiradoEn,@RetiradoPor,@Sincronizar,@Usuario); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalVinculos_Actualizar @Id int,@Fecha datetimeoffset,@Fuente nvarchar(30),@Justificacion nvarchar(500),@MotivoRetiro nvarchar(500),@OrigenId int,@RegistroId int,@Retirado bit,@RetiradoEn datetimeoffset,@RetiradoPor nvarchar(100),@Sincronizar bit,@Usuario nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[CalVinculos] SET [Fecha]=@Fecha,[Fuente]=@Fuente,[Justificacion]=@Justificacion,[MotivoRetiro]=@MotivoRetiro,[OrigenId]=@OrigenId,[RegistroId]=@RegistroId,[Retirado]=@Retirado,[RetiradoEn]=@RetiradoEn,[RetiradoPor]=@RetiradoPor,[Sincronizar]=@Sincronizar,[Usuario]=@Usuario OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalVinculos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalVinculos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CorreoTalentoConfiguracion_Insertar @Id int,@Activo bit,@ClaveProtegida nvarchar(max),@NombreRemitente nvarchar(120),@Puerto int,@Remitente nvarchar(150),@Seguridad nvarchar(30),@Servidor nvarchar(200),@Usuario nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[CorreoTalentoConfiguracion] ([Id],[Activo],[ClaveProtegida],[NombreRemitente],[Puerto],[Remitente],[Seguridad],[Servidor],[Usuario]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@Activo,@ClaveProtegida,@NombreRemitente,@Puerto,@Remitente,@Seguridad,@Servidor,@Usuario); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CorreoTalentoConfiguracion_Actualizar @Id int,@Activo bit,@ClaveProtegida nvarchar(max),@NombreRemitente nvarchar(120),@Puerto int,@Remitente nvarchar(150),@Seguridad nvarchar(30),@Servidor nvarchar(200),@Usuario nvarchar(200),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[CorreoTalentoConfiguracion] SET [Activo]=@Activo,[ClaveProtegida]=@ClaveProtegida,[NombreRemitente]=@NombreRemitente,[Puerto]=@Puerto,[Remitente]=@Remitente,[Seguridad]=@Seguridad,[Servidor]=@Servidor,[Usuario]=@Usuario OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CorreoTalentoConfiguracion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CorreoTalentoConfiguracion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Dependencias_Insertar @Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120),@SedeId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[Dependencias] ([Activa],[Codigo],[Nombre],[SedeId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@Codigo,@Nombre,@SedeId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Dependencias_Actualizar @Id int,@Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120),@SedeId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[Dependencias] SET [Activa]=@Activa,[Codigo]=@Codigo,[Nombre]=@Nombre,[SedeId]=@SedeId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Dependencias_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[Dependencias] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAuditoria_Insertar @Antes nvarchar(max),@Despues nvarchar(max),@Entidad nvarchar(80),@Fecha datetimeoffset,@Ip nvarchar(64),@Operacion nvarchar(30),@Registro nvarchar(100),@Usuario nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] bigint);
 INSERT dbo.[NavAuditoria] ([Antes],[Despues],[Entidad],[Fecha],[Ip],[Operacion],[Registro],[Usuario]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Antes,@Despues,@Entidad,@Fecha,@Ip,@Operacion,@Registro,@Usuario); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAuditoria_Actualizar @Id bigint,@Antes nvarchar(max),@Despues nvarchar(max),@Entidad nvarchar(80),@Fecha datetimeoffset,@Ip nvarchar(64),@Operacion nvarchar(30),@Registro nvarchar(100),@Usuario nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[NavAuditoria] SET [Antes]=@Antes,[Despues]=@Despues,[Entidad]=@Entidad,[Fecha]=@Fecha,[Ip]=@Ip,[Operacion]=@Operacion,[Registro]=@Registro,[Usuario]=@Usuario WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAuditoria_Eliminar @Id bigint
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavAuditoria] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAvisos_Insertar @Activo bit,@Contenido nvarchar(600),@Fecha datetimeoffset,@Titulo nvarchar(120)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[NavAvisos] ([Activo],[Contenido],[Fecha],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@Contenido,@Fecha,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAvisos_Actualizar @Id int,@Activo bit,@Contenido nvarchar(600),@Fecha datetimeoffset,@Titulo nvarchar(120),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[NavAvisos] SET [Activo]=@Activo,[Contenido]=@Contenido,[Fecha]=@Fecha,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAvisos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavAvisos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavFavoritos_Insertar @UsuarioId int,@ModuloId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[NavFavoritos] ([UsuarioId],[ModuloId]) VALUES (@UsuarioId,@ModuloId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavFavoritos_Actualizar @UsuarioId int,@ModuloId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[NavFavoritos] SET [UsuarioId]=[UsuarioId] WHERE [UsuarioId]=@UsuarioId AND [ModuloId]=@ModuloId; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavFavoritos_Eliminar @UsuarioId int,@ModuloId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavFavoritos] WHERE [UsuarioId]=@UsuarioId AND [ModuloId]=@ModuloId; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavInstitucion_Insertar @CodigoPrestador nvarchar(30),@ColorPrimario nvarchar(max),@ColorSidebar nvarchar(max),@Direccion nvarchar(200),@Email nvarchar(150),@Lema nvarchar(160),@Logo nvarchar(200),@Nit nvarchar(30),@Nombre nvarchar(120),@Sigla nvarchar(30),@Telefono nvarchar(40),@Web nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[NavInstitucion] ([CodigoPrestador],[ColorPrimario],[ColorSidebar],[Direccion],[Email],[Lema],[Logo],[Nit],[Nombre],[Sigla],[Telefono],[Web]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@CodigoPrestador,@ColorPrimario,@ColorSidebar,@Direccion,@Email,@Lema,@Logo,@Nit,@Nombre,@Sigla,@Telefono,@Web); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavInstitucion_Actualizar @Id int,@CodigoPrestador nvarchar(30),@ColorPrimario nvarchar(max),@ColorSidebar nvarchar(max),@Direccion nvarchar(200),@Email nvarchar(150),@Lema nvarchar(160),@Logo nvarchar(200),@Nit nvarchar(30),@Nombre nvarchar(120),@Sigla nvarchar(30),@Telefono nvarchar(40),@Version_Original binary(8),@Web nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[NavInstitucion] SET [CodigoPrestador]=@CodigoPrestador,[ColorPrimario]=@ColorPrimario,[ColorSidebar]=@ColorSidebar,[Direccion]=@Direccion,[Email]=@Email,[Lema]=@Lema,[Logo]=@Logo,[Nit]=@Nit,[Nombre]=@Nombre,[Sigla]=@Sigla,[Telefono]=@Telefono,[Web]=@Web OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavInstitucion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavInstitucion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavModulos_Insertar @Accion nvarchar(80),@Activo bit,@Area nvarchar(80),@Codigo nvarchar(80),@Controlador nvarchar(80),@Descripcion nvarchar(250),@Icono nvarchar(40),@Implementado bit,@Nombre nvarchar(100),@Orden int,@PadreId int,@Visible bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[NavModulos] ([Accion],[Activo],[Area],[Codigo],[Controlador],[Descripcion],[Icono],[Implementado],[Nombre],[Orden],[PadreId],[Visible]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Accion,@Activo,@Area,@Codigo,@Controlador,@Descripcion,@Icono,@Implementado,@Nombre,@Orden,@PadreId,@Visible); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavModulos_Actualizar @Id int,@Accion nvarchar(80),@Activo bit,@Area nvarchar(80),@Codigo nvarchar(80),@Controlador nvarchar(80),@Descripcion nvarchar(250),@Icono nvarchar(40),@Implementado bit,@Nombre nvarchar(100),@Orden int,@PadreId int,@Version_Original binary(8),@Visible bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[NavModulos] SET [Accion]=@Accion,[Activo]=@Activo,[Area]=@Area,[Codigo]=@Codigo,[Controlador]=@Controlador,[Descripcion]=@Descripcion,[Icono]=@Icono,[Implementado]=@Implementado,[Nombre]=@Nombre,[Orden]=@Orden,[PadreId]=@PadreId,[Visible]=@Visible OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavModulos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavModulos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavPermisos_Insertar @Anular bit,@Aprobar bit,@Consultar bit,@Crear bit,@Editar bit,@Eliminar bit,@Exportar bit,@Imprimir bit,@ModuloId int,@RolId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[NavPermisos] ([Anular],[Aprobar],[Consultar],[Crear],[Editar],[Eliminar],[Exportar],[Imprimir],[ModuloId],[RolId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Anular,@Aprobar,@Consultar,@Crear,@Editar,@Eliminar,@Exportar,@Imprimir,@ModuloId,@RolId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavPermisos_Actualizar @Id int,@Anular bit,@Aprobar bit,@Consultar bit,@Crear bit,@Editar bit,@Eliminar bit,@Exportar bit,@Imprimir bit,@ModuloId int,@RolId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[NavPermisos] SET [Anular]=@Anular,[Aprobar]=@Aprobar,[Consultar]=@Consultar,[Crear]=@Crear,[Editar]=@Editar,[Eliminar]=@Eliminar,[Exportar]=@Exportar,[Imprimir]=@Imprimir,[ModuloId]=@ModuloId,[RolId]=@RolId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavPermisos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavPermisos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Roles_Insertar @estado bit,@nombre nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([idRol] int);
 INSERT dbo.[Roles] ([estado],[nombre]) OUTPUT INSERTED.[idRol] INTO @SigavResultadoGenerado VALUES (@estado,@nombre); SELECT [idRol] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Roles_Actualizar @idRol int,@estado bit,@nombre nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[Roles] SET [estado]=@estado,[nombre]=@nombre WHERE [idRol]=@idRol; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Roles_Eliminar @idRol int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[Roles] WHERE [idRol]=@idRol; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sedes_Insertar @Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[Sedes] ([Activa],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@Codigo,@Nombre); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sedes_Actualizar @Id int,@Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[Sedes] SET [Activa]=@Activa,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sedes_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[Sedes] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SistemaParametros_Insertar @Id int,@AdministradorElimina nvarchar(1),@AusenciasBajanMeta nvarchar(1),@CorreoSoporte nvarchar(150),@DiasAvisoLicencias int,@DiasContratosInicio int,@DiasContratosPorVencer int,@DiasVencimientosActivos int,@GenerarUsuariosColaboradores bit,@GenerarUsuariosMasivo bit,@HorizontePreventivosDias int,@LongitudMinimaClave int,@ManejaNominaContratos nvarchar(1),@MaxAdjuntosTicket int,@MaxArchivoMb int,@MensajePortal nvarchar(1000),@NombreMesa nvarchar(100),@ReaperturaDias int,@RecibirTickets bit,@ResultadosBusqueda int,@SabadoHabilVacaciones nvarchar(1),@SemanasCicloTurnos int,@SesionMinutos int,@UmbralSelectorBusqueda int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[SistemaParametros] ([Id],[AdministradorElimina],[AusenciasBajanMeta],[CorreoSoporte],[DiasAvisoLicencias],[DiasContratosInicio],[DiasContratosPorVencer],[DiasVencimientosActivos],[GenerarUsuariosColaboradores],[GenerarUsuariosMasivo],[HorizontePreventivosDias],[LongitudMinimaClave],[ManejaNominaContratos],[MaxAdjuntosTicket],[MaxArchivoMb],[MensajePortal],[NombreMesa],[ReaperturaDias],[RecibirTickets],[ResultadosBusqueda],[SabadoHabilVacaciones],[SemanasCicloTurnos],[SesionMinutos],[UmbralSelectorBusqueda]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@AdministradorElimina,@AusenciasBajanMeta,@CorreoSoporte,@DiasAvisoLicencias,@DiasContratosInicio,@DiasContratosPorVencer,@DiasVencimientosActivos,@GenerarUsuariosColaboradores,@GenerarUsuariosMasivo,@HorizontePreventivosDias,@LongitudMinimaClave,@ManejaNominaContratos,@MaxAdjuntosTicket,@MaxArchivoMb,@MensajePortal,@NombreMesa,@ReaperturaDias,@RecibirTickets,@ResultadosBusqueda,@SabadoHabilVacaciones,@SemanasCicloTurnos,@SesionMinutos,@UmbralSelectorBusqueda); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SistemaParametros_Actualizar @Id int,@AdministradorElimina nvarchar(1),@AusenciasBajanMeta nvarchar(1),@CorreoSoporte nvarchar(150),@DiasAvisoLicencias int,@DiasContratosInicio int,@DiasContratosPorVencer int,@DiasVencimientosActivos int,@GenerarUsuariosColaboradores bit,@GenerarUsuariosMasivo bit,@HorizontePreventivosDias int,@LongitudMinimaClave int,@ManejaNominaContratos nvarchar(1),@MaxAdjuntosTicket int,@MaxArchivoMb int,@MensajePortal nvarchar(1000),@NombreMesa nvarchar(100),@ReaperturaDias int,@RecibirTickets bit,@ResultadosBusqueda int,@SabadoHabilVacaciones nvarchar(1),@SemanasCicloTurnos int,@SesionMinutos int,@UmbralSelectorBusqueda int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[SistemaParametros] SET [AdministradorElimina]=@AdministradorElimina,[AusenciasBajanMeta]=@AusenciasBajanMeta,[CorreoSoporte]=@CorreoSoporte,[DiasAvisoLicencias]=@DiasAvisoLicencias,[DiasContratosInicio]=@DiasContratosInicio,[DiasContratosPorVencer]=@DiasContratosPorVencer,[DiasVencimientosActivos]=@DiasVencimientosActivos,[GenerarUsuariosColaboradores]=@GenerarUsuariosColaboradores,[GenerarUsuariosMasivo]=@GenerarUsuariosMasivo,[HorizontePreventivosDias]=@HorizontePreventivosDias,[LongitudMinimaClave]=@LongitudMinimaClave,[ManejaNominaContratos]=@ManejaNominaContratos,[MaxAdjuntosTicket]=@MaxAdjuntosTicket,[MaxArchivoMb]=@MaxArchivoMb,[MensajePortal]=@MensajePortal,[NombreMesa]=@NombreMesa,[ReaperturaDias]=@ReaperturaDias,[RecibirTickets]=@RecibirTickets,[ResultadosBusqueda]=@ResultadosBusqueda,[SabadoHabilVacaciones]=@SabadoHabilVacaciones,[SemanasCicloTurnos]=@SemanasCicloTurnos,[SesionMinutos]=@SesionMinutos,[UmbralSelectorBusqueda]=@UmbralSelectorBusqueda OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SistemaParametros_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[SistemaParametros] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAbonoPrestamo_Insertar @Anulado bit,@DeNomina bit,@FechaPago date,@Observacion nvarchar(500),@PrestamoId int,@Referencia nvarchar(80),@RegistradoPorId int,@Valor decimal(16,2)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThAbonoPrestamo] ([Anulado],[DeNomina],[FechaPago],[Observacion],[PrestamoId],[Referencia],[RegistradoPorId],[Valor]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Anulado,@DeNomina,@FechaPago,@Observacion,@PrestamoId,@Referencia,@RegistradoPorId,@Valor); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAbonoPrestamo_Actualizar @Id int,@Anulado bit,@DeNomina bit,@FechaPago date,@Observacion nvarchar(500),@PrestamoId int,@Referencia nvarchar(80),@RegistradoPorId int,@Valor decimal(16,2),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThAbonoPrestamo] SET [Anulado]=@Anulado,[DeNomina]=@DeNomina,[FechaPago]=@FechaPago,[Observacion]=@Observacion,[PrestamoId]=@PrestamoId,[Referencia]=@Referencia,[RegistradoPorId]=@RegistradoPorId,[Valor]=@Valor OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAbonoPrestamo_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAbonoPrestamo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionEvaluacion_Insertar @Completada datetimeoffset,@EmpleadoId int,@EvaluacionId int,@EvaluadorId int,@Observacion nvarchar(1000)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThAsignacionEvaluacion] ([Completada],[EmpleadoId],[EvaluacionId],[EvaluadorId],[Observacion]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Completada,@EmpleadoId,@EvaluacionId,@EvaluadorId,@Observacion); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionEvaluacion_Actualizar @Id int,@Completada datetimeoffset,@EmpleadoId int,@EvaluacionId int,@EvaluadorId int,@Observacion nvarchar(1000),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThAsignacionEvaluacion] SET [Completada]=@Completada,[EmpleadoId]=@EmpleadoId,[EvaluacionId]=@EvaluacionId,[EvaluadorId]=@EvaluadorId,[Observacion]=@Observacion OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionEvaluacion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAsignacionEvaluacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionInduccion_Insertar @Completada datetimeoffset,@EmpleadoId int,@Fecha datetimeoffset,@Limite date,@RutaId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThAsignacionInduccion] ([Completada],[EmpleadoId],[Fecha],[Limite],[RutaId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Completada,@EmpleadoId,@Fecha,@Limite,@RutaId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionInduccion_Actualizar @Id int,@Completada datetimeoffset,@EmpleadoId int,@Fecha datetimeoffset,@Limite date,@RutaId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThAsignacionInduccion] SET [Completada]=@Completada,[EmpleadoId]=@EmpleadoId,[Fecha]=@Fecha,[Limite]=@Limite,[RutaId]=@RutaId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionInduccion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAsignacionInduccion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAusencia_Insertar @EmpleadoId int,@Estado nvarchar(30),@Fin datetimeoffset,@Horas decimal(12,2),@ImportacionId uniqueidentifier,@Inicio datetimeoffset,@MotivoId int,@Observacion nvarchar(500),@RegistradoPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThAusencia] ([EmpleadoId],[Estado],[Fin],[Horas],[ImportacionId],[Inicio],[MotivoId],[Observacion],[RegistradoPorId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@EmpleadoId,@Estado,@Fin,@Horas,@ImportacionId,@Inicio,@MotivoId,@Observacion,@RegistradoPorId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAusencia_Actualizar @Id int,@EmpleadoId int,@Estado nvarchar(30),@Fin datetimeoffset,@Horas decimal(12,2),@ImportacionId uniqueidentifier,@Inicio datetimeoffset,@MotivoId int,@Observacion nvarchar(500),@RegistradoPorId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThAusencia] SET [EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fin]=@Fin,[Horas]=@Horas,[ImportacionId]=@ImportacionId,[Inicio]=@Inicio,[MotivoId]=@MotivoId,[Observacion]=@Observacion,[RegistradoPorId]=@RegistradoPorId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAusencia_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAusencia] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCambioSalario_Insertar @Anterior decimal(18,2),@EmpleadoId int,@Fecha datetimeoffset,@Motivo nvarchar(500),@Nuevo decimal(18,2),@Origen nvarchar(30),@UsuarioId int,@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThCambioSalario] ([Anterior],[EmpleadoId],[Fecha],[Motivo],[Nuevo],[Origen],[UsuarioId],[VigenteDesde]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Anterior,@EmpleadoId,@Fecha,@Motivo,@Nuevo,@Origen,@UsuarioId,@VigenteDesde); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCambioSalario_Actualizar @Id int,@Anterior decimal(18,2),@EmpleadoId int,@Fecha datetimeoffset,@Motivo nvarchar(500),@Nuevo decimal(18,2),@Origen nvarchar(30),@UsuarioId int,@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThCambioSalario] SET [Anterior]=@Anterior,[EmpleadoId]=@EmpleadoId,[Fecha]=@Fecha,[Motivo]=@Motivo,[Nuevo]=@Nuevo,[Origen]=@Origen,[UsuarioId]=@UsuarioId,[VigenteDesde]=@VigenteDesde WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCambioSalario_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCambioSalario] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCandidato_Insertar @Email nvarchar(150),@Etapa nvarchar(30),@Fecha datetimeoffset,@Nombre nvarchar(150),@Telefono nvarchar(30),@VacanteId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThCandidato] ([Email],[Etapa],[Fecha],[Nombre],[Telefono],[VacanteId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Email,@Etapa,@Fecha,@Nombre,@Telefono,@VacanteId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCandidato_Actualizar @Id int,@Email nvarchar(150),@Etapa nvarchar(30),@Fecha datetimeoffset,@Nombre nvarchar(150),@Telefono nvarchar(30),@VacanteId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThCandidato] SET [Email]=@Email,[Etapa]=@Etapa,[Fecha]=@Fecha,[Nombre]=@Nombre,[Telefono]=@Telefono,[VacanteId]=@VacanteId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCandidato_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCandidato] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificado_Insertar @Anulado bit,@CargoFirmante nvarchar(150),@Contenido nvarchar(max),@Destinatario nvarchar(200),@EmitidoPorId int,@EmpleadoId int,@Fecha datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Firmante nvarchar(150),@InstitucionJson nvarchar(max),@Numero nvarchar(30),@SolicitudId int,@Tipo nvarchar(100),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThCertificado] ([Anulado],[CargoFirmante],[Contenido],[Destinatario],[EmitidoPorId],[EmpleadoId],[Fecha],[FirmaImagen],[FirmaTipo],[Firmante],[InstitucionJson],[Numero],[SolicitudId],[Tipo],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Anulado,@CargoFirmante,@Contenido,@Destinatario,@EmitidoPorId,@EmpleadoId,@Fecha,@FirmaImagen,@FirmaTipo,@Firmante,@InstitucionJson,@Numero,@SolicitudId,@Tipo,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificado_Actualizar @Id int,@Anulado bit,@CargoFirmante nvarchar(150),@Contenido nvarchar(max),@Destinatario nvarchar(200),@EmitidoPorId int,@EmpleadoId int,@Fecha datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Firmante nvarchar(150),@InstitucionJson nvarchar(max),@Numero nvarchar(30),@SolicitudId int,@Tipo nvarchar(100),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThCertificado] SET [Anulado]=@Anulado,[CargoFirmante]=@CargoFirmante,[Contenido]=@Contenido,[Destinatario]=@Destinatario,[EmitidoPorId]=@EmitidoPorId,[EmpleadoId]=@EmpleadoId,[Fecha]=@Fecha,[FirmaImagen]=@FirmaImagen,[FirmaTipo]=@FirmaTipo,[Firmante]=@Firmante,[InstitucionJson]=@InstitucionJson,[Numero]=@Numero,[SolicitudId]=@SolicitudId,[Tipo]=@Tipo,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificado_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCertificado] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificadoEnvio_Insertar @Id uniqueidentifier,@CertificadoId int,@Destinatario nvarchar(150),@Enviado datetimeoffset,@Estado nvarchar(30),@Fecha datetimeoffset,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[ThCertificadoEnvio] ([Id],[CertificadoId],[Destinatario],[Enviado],[Estado],[Fecha],[UsuarioId]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@CertificadoId,@Destinatario,@Enviado,@Estado,@Fecha,@UsuarioId); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificadoEnvio_Actualizar @Id uniqueidentifier,@CertificadoId int,@Destinatario nvarchar(150),@Enviado datetimeoffset,@Estado nvarchar(30),@Fecha datetimeoffset,@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThCertificadoEnvio] SET [CertificadoId]=@CertificadoId,[Destinatario]=@Destinatario,[Enviado]=@Enviado,[Estado]=@Estado,[Fecha]=@Fecha,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificadoEnvio_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCertificadoEnvio] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacion_Insertar @Id uniqueidentifier,@AprobadaPorId int,@Asunto nvarchar(200),@ClaveArchivo nvarchar(80),@Creada datetimeoffset,@CreadaPorId int,@Cuerpo nvarchar(max),@Estado nvarchar(30),@Finalizada datetimeoffset,@Iniciada datetimeoffset,@Longitud bigint,@NombreAdjunto nvarchar(180),@Programada datetimeoffset,@Sha256 nvarchar(64),@Tipo nvarchar(30),@TipoAdjunto nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[ThComunicacion] ([Id],[AprobadaPorId],[Asunto],[ClaveArchivo],[Creada],[CreadaPorId],[Cuerpo],[Estado],[Finalizada],[Iniciada],[Longitud],[NombreAdjunto],[Programada],[Sha256],[Tipo],[TipoAdjunto]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@AprobadaPorId,@Asunto,@ClaveArchivo,@Creada,@CreadaPorId,@Cuerpo,@Estado,@Finalizada,@Iniciada,@Longitud,@NombreAdjunto,@Programada,@Sha256,@Tipo,@TipoAdjunto); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacion_Actualizar @Id uniqueidentifier,@AprobadaPorId int,@Asunto nvarchar(200),@ClaveArchivo nvarchar(80),@Creada datetimeoffset,@CreadaPorId int,@Cuerpo nvarchar(max),@Estado nvarchar(30),@Finalizada datetimeoffset,@Iniciada datetimeoffset,@Longitud bigint,@NombreAdjunto nvarchar(180),@Programada datetimeoffset,@Sha256 nvarchar(64),@Tipo nvarchar(30),@TipoAdjunto nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThComunicacion] SET [AprobadaPorId]=@AprobadaPorId,[Asunto]=@Asunto,[ClaveArchivo]=@ClaveArchivo,[Creada]=@Creada,[CreadaPorId]=@CreadaPorId,[Cuerpo]=@Cuerpo,[Estado]=@Estado,[Finalizada]=@Finalizada,[Iniciada]=@Iniciada,[Longitud]=@Longitud,[NombreAdjunto]=@NombreAdjunto,[Programada]=@Programada,[Sha256]=@Sha256,[Tipo]=@Tipo,[TipoAdjunto]=@TipoAdjunto OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacion_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThComunicacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacionDestino_Insertar @ComunicacionId uniqueidentifier,@Destinatario nvarchar(150),@EmpleadoId int,@Enviado datetimeoffset,@Estado nvarchar(30),@Resultado nvarchar(500)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThComunicacionDestino] ([ComunicacionId],[Destinatario],[EmpleadoId],[Enviado],[Estado],[Resultado]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@ComunicacionId,@Destinatario,@EmpleadoId,@Enviado,@Estado,@Resultado); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacionDestino_Actualizar @Id int,@ComunicacionId uniqueidentifier,@Destinatario nvarchar(150),@EmpleadoId int,@Enviado datetimeoffset,@Estado nvarchar(30),@Resultado nvarchar(500),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThComunicacionDestino] SET [ComunicacionId]=@ComunicacionId,[Destinatario]=@Destinatario,[EmpleadoId]=@EmpleadoId,[Enviado]=@Enviado,[Estado]=@Estado,[Resultado]=@Resultado OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThComunicacionDestino_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThComunicacionDestino] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThDocumento_Insertar @CandidatoId int,@Categoria nvarchar(40),@ClaveArchivo nvarchar(80),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Longitud bigint,@NombreOriginal nvarchar(180),@Revision nvarchar(500),@Sha256 nvarchar(64),@SubidoPorId int,@TipoContenido nvarchar(100),@Titulo nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThDocumento] ([CandidatoId],[Categoria],[ClaveArchivo],[EmpleadoId],[Estado],[Fecha],[Longitud],[NombreOriginal],[Revision],[Sha256],[SubidoPorId],[TipoContenido],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@CandidatoId,@Categoria,@ClaveArchivo,@EmpleadoId,@Estado,@Fecha,@Longitud,@NombreOriginal,@Revision,@Sha256,@SubidoPorId,@TipoContenido,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThDocumento_Actualizar @Id int,@CandidatoId int,@Categoria nvarchar(40),@ClaveArchivo nvarchar(80),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Longitud bigint,@NombreOriginal nvarchar(180),@Revision nvarchar(500),@Sha256 nvarchar(64),@SubidoPorId int,@TipoContenido nvarchar(100),@Titulo nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThDocumento] SET [CandidatoId]=@CandidatoId,[Categoria]=@Categoria,[ClaveArchivo]=@ClaveArchivo,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Longitud]=@Longitud,[NombreOriginal]=@NombreOriginal,[Revision]=@Revision,[Sha256]=@Sha256,[SubidoPorId]=@SubidoPorId,[TipoContenido]=@TipoContenido,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThDocumento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThDocumento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEleccion_Insertar @Descripcion nvarchar(1000),@Estado nvarchar(30),@Fin date,@Inicio date,@PermitirAutovoto bit,@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThEleccion] ([Descripcion],[Estado],[Fin],[Inicio],[PermitirAutovoto],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Descripcion,@Estado,@Fin,@Inicio,@PermitirAutovoto,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEleccion_Actualizar @Id int,@Descripcion nvarchar(1000),@Estado nvarchar(30),@Fin date,@Inicio date,@PermitirAutovoto bit,@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThEleccion] SET [Descripcion]=@Descripcion,[Estado]=@Estado,[Fin]=@Fin,[Inicio]=@Inicio,[PermitirAutovoto]=@PermitirAutovoto,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEleccion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEleccion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvaluacion_Insertar @Descripcion nvarchar(1500),@Estado nvarchar(30),@Fin date,@Inicio date,@Tipo nvarchar(30),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThEvaluacion] ([Descripcion],[Estado],[Fin],[Inicio],[Tipo],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Descripcion,@Estado,@Fin,@Inicio,@Tipo,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvaluacion_Actualizar @Id int,@Descripcion nvarchar(1500),@Estado nvarchar(30),@Fin date,@Inicio date,@Tipo nvarchar(30),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThEvaluacion] SET [Descripcion]=@Descripcion,[Estado]=@Estado,[Fin]=@Fin,[Inicio]=@Inicio,[Tipo]=@Tipo,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvaluacion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEvaluacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvidenciaIntegral_Insertar @ClaveArchivo nvarchar(80),@Fecha datetimeoffset,@GestionId int,@Longitud bigint,@NombreOriginal nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThEvidenciaIntegral] ([ClaveArchivo],[Fecha],[GestionId],[Longitud],[NombreOriginal],[Sha256],[TipoContenido],[UsuarioId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@ClaveArchivo,@Fecha,@GestionId,@Longitud,@NombreOriginal,@Sha256,@TipoContenido,@UsuarioId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvidenciaIntegral_Actualizar @Id int,@ClaveArchivo nvarchar(80),@Fecha datetimeoffset,@GestionId int,@Longitud bigint,@NombreOriginal nvarchar(180),@Sha256 nvarchar(64),@TipoContenido nvarchar(100),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThEvidenciaIntegral] SET [ClaveArchivo]=@ClaveArchivo,[Fecha]=@Fecha,[GestionId]=@GestionId,[Longitud]=@Longitud,[NombreOriginal]=@NombreOriginal,[Sha256]=@Sha256,[TipoContenido]=@TipoContenido,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvidenciaIntegral_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEvidenciaIntegral] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Insertar @Actualizado datetimeoffset,@AprobadoPorId int,@DatosJson nvarchar(max),@Descripcion nvarchar(3000),@EmpleadoId int,@Estado nvarchar(30),@Fecha date,@Limite date,@Proceso nvarchar(40),@Registrado datetimeoffset,@RegistradoPorId int,@Responsable nvarchar(150),@Titulo nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThGestionIntegral] ([Actualizado],[AprobadoPorId],[DatosJson],[Descripcion],[EmpleadoId],[Estado],[Fecha],[Limite],[Proceso],[Registrado],[RegistradoPorId],[Responsable],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@AprobadoPorId,@DatosJson,@Descripcion,@EmpleadoId,@Estado,@Fecha,@Limite,@Proceso,@Registrado,@RegistradoPorId,@Responsable,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Actualizar @Id int,@Actualizado datetimeoffset,@AprobadoPorId int,@DatosJson nvarchar(max),@Descripcion nvarchar(3000),@EmpleadoId int,@Estado nvarchar(30),@Fecha date,@Limite date,@Proceso nvarchar(40),@Registrado datetimeoffset,@RegistradoPorId int,@Responsable nvarchar(150),@Titulo nvarchar(200),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThGestionIntegral] SET [Actualizado]=@Actualizado,[AprobadoPorId]=@AprobadoPorId,[DatosJson]=@DatosJson,[Descripcion]=@Descripcion,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Limite]=@Limite,[Proceso]=@Proceso,[Registrado]=@Registrado,[RegistradoPorId]=@RegistradoPorId,[Responsable]=@Responsable,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGestionIntegral_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThGestionIntegral] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGrupoTurno_Insertar @Nombre nvarchar(40),@Orden int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThGrupoTurno] ([Nombre],[Orden]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Nombre,@Orden); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGrupoTurno_Actualizar @Id int,@Nombre nvarchar(40),@Orden int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThGrupoTurno] SET [Nombre]=@Nombre,[Orden]=@Orden OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThGrupoTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThGrupoTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThImportacion_Insertar @Id uniqueidentifier,@Confirmada bit,@DatosJson nvarchar(max),@Fecha datetimeoffset,@Filas int,@NombreArchivo nvarchar(180),@Sha256 nvarchar(64),@Tipo nvarchar(30),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[ThImportacion] ([Id],[Confirmada],[DatosJson],[Fecha],[Filas],[NombreArchivo],[Sha256],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Id,@Confirmada,@DatosJson,@Fecha,@Filas,@NombreArchivo,@Sha256,@Tipo,@UsuarioId); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThImportacion_Actualizar @Id uniqueidentifier,@Confirmada bit,@DatosJson nvarchar(max),@Fecha datetimeoffset,@Filas int,@NombreArchivo nvarchar(180),@Sha256 nvarchar(64),@Tipo nvarchar(30),@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThImportacion] SET [Confirmada]=@Confirmada,[DatosJson]=@DatosJson,[Fecha]=@Fecha,[Filas]=@Filas,[NombreArchivo]=@NombreArchivo,[Sha256]=@Sha256,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThImportacion_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThImportacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMotivoAusencia_Insertar @Activo bit,@Codigo nvarchar(30),@Nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThMotivoAusencia] ([Activo],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@Codigo,@Nombre); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMotivoAusencia_Actualizar @Id int,@Activo bit,@Codigo nvarchar(30),@Nombre nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThMotivoAusencia] SET [Activo]=@Activo,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMotivoAusencia_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThMotivoAusencia] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMovimientoCandidato_Insertar @CandidatoId int,@Comentario nvarchar(1000),@EtapaAnterior nvarchar(30),@EtapaNueva nvarchar(30),@Fecha datetimeoffset,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThMovimientoCandidato] ([CandidatoId],[Comentario],[EtapaAnterior],[EtapaNueva],[Fecha],[UsuarioId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@CandidatoId,@Comentario,@EtapaAnterior,@EtapaNueva,@Fecha,@UsuarioId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMovimientoCandidato_Actualizar @Id int,@CandidatoId int,@Comentario nvarchar(1000),@EtapaAnterior nvarchar(30),@EtapaNueva nvarchar(30),@Fecha datetimeoffset,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThMovimientoCandidato] SET [CandidatoId]=@CandidatoId,[Comentario]=@Comentario,[EtapaAnterior]=@EtapaAnterior,[EtapaNueva]=@EtapaNueva,[Fecha]=@Fecha,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMovimientoCandidato_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThMovimientoCandidato] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThParametros_Insertar @DiasContratos int,@DiasCumpleanos int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThParametros] ([DiasContratos],[DiasCumpleanos]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@DiasContratos,@DiasCumpleanos); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThParametros_Actualizar @Id int,@DiasContratos int,@DiasCumpleanos int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThParametros] SET [DiasContratos]=@DiasContratos,[DiasCumpleanos]=@DiasCumpleanos WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThParametros_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThParametros] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPasoInduccion_Insertar @Contenido nvarchar(max),@Orden int,@Pregunta nvarchar(250),@RecursoUrl nvarchar(500),@RespuestaHash nvarchar(64),@RutaId int,@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThPasoInduccion] ([Contenido],[Orden],[Pregunta],[RecursoUrl],[RespuestaHash],[RutaId],[Titulo]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Contenido,@Orden,@Pregunta,@RecursoUrl,@RespuestaHash,@RutaId,@Titulo); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPasoInduccion_Actualizar @Id int,@Contenido nvarchar(max),@Orden int,@Pregunta nvarchar(250),@RecursoUrl nvarchar(500),@RespuestaHash nvarchar(64),@RutaId int,@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThPasoInduccion] SET [Contenido]=@Contenido,[Orden]=@Orden,[Pregunta]=@Pregunta,[RecursoUrl]=@RecursoUrl,[RespuestaHash]=@RespuestaHash,[RutaId]=@RutaId,[Titulo]=@Titulo WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPasoInduccion_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPasoInduccion] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPerfilColaborador_Insertar @Actualizado datetimeoffset,@Afp nvarchar(100),@Arl nvarchar(100),@CajaCompensacion nvarchar(100),@CentroCostos nvarchar(100),@ContactoEmergencia nvarchar(150),@EmpleadoId int,@Eps nvarchar(100),@Especialidad nvarchar(150),@FotoId int,@JefeId int,@ParentescoEmergencia nvarchar(50),@Profesion nvarchar(150),@TelefonoEmergencia nvarchar(30),@TipoVinculacion nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThPerfilColaborador] ([Actualizado],[Afp],[Arl],[CajaCompensacion],[CentroCostos],[ContactoEmergencia],[EmpleadoId],[Eps],[Especialidad],[FotoId],[JefeId],[ParentescoEmergencia],[Profesion],[TelefonoEmergencia],[TipoVinculacion]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@Afp,@Arl,@CajaCompensacion,@CentroCostos,@ContactoEmergencia,@EmpleadoId,@Eps,@Especialidad,@FotoId,@JefeId,@ParentescoEmergencia,@Profesion,@TelefonoEmergencia,@TipoVinculacion); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPerfilColaborador_Actualizar @Id int,@Actualizado datetimeoffset,@Afp nvarchar(100),@Arl nvarchar(100),@CajaCompensacion nvarchar(100),@CentroCostos nvarchar(100),@ContactoEmergencia nvarchar(150),@EmpleadoId int,@Eps nvarchar(100),@Especialidad nvarchar(150),@FotoId int,@JefeId int,@ParentescoEmergencia nvarchar(50),@Profesion nvarchar(150),@TelefonoEmergencia nvarchar(30),@TipoVinculacion nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThPerfilColaborador] SET [Actualizado]=@Actualizado,[Afp]=@Afp,[Arl]=@Arl,[CajaCompensacion]=@CajaCompensacion,[CentroCostos]=@CentroCostos,[ContactoEmergencia]=@ContactoEmergencia,[EmpleadoId]=@EmpleadoId,[Eps]=@Eps,[Especialidad]=@Especialidad,[FotoId]=@FotoId,[JefeId]=@JefeId,[ParentescoEmergencia]=@ParentescoEmergencia,[Profesion]=@Profesion,[TelefonoEmergencia]=@TelefonoEmergencia,[TipoVinculacion]=@TipoVinculacion OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPerfilColaborador_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPerfilColaborador] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPostulacion_Insertar @EleccionId int,@EmpleadoId int,@Presentacion nvarchar(500)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThPostulacion] ([EleccionId],[EmpleadoId],[Presentacion]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@EleccionId,@EmpleadoId,@Presentacion); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPostulacion_Actualizar @Id int,@EleccionId_Original int,@EmpleadoId int,@Presentacion nvarchar(500)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThPostulacion] SET [EmpleadoId]=@EmpleadoId,[Presentacion]=@Presentacion WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPostulacion_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPostulacion] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPregunta_Insertar @EvaluacionId int,@Orden int,@Texto nvarchar(250)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThPregunta] ([EvaluacionId],[Orden],[Texto]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@EvaluacionId,@Orden,@Texto); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPregunta_Actualizar @Id int,@EvaluacionId int,@Orden int,@Texto nvarchar(250)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThPregunta] SET [EvaluacionId]=@EvaluacionId,[Orden]=@Orden,[Texto]=@Texto WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPregunta_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPregunta] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPrestamo_Insertar @ConceptoId int,@Cuotas int,@EmpleadoId int,@Entidad nvarchar(150),@Estado nvarchar(30),@Fecha datetimeoffset,@Frecuencia nvarchar(30),@InicioDescuento date,@MontoTotal decimal(16,2),@Observaciones nvarchar(1000),@Referencia nvarchar(80),@RegistradoPorId int,@Tipo nvarchar(30),@ValorCuota decimal(16,2)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThPrestamo] ([ConceptoId],[Cuotas],[EmpleadoId],[Entidad],[Estado],[Fecha],[Frecuencia],[InicioDescuento],[MontoTotal],[Observaciones],[Referencia],[RegistradoPorId],[Tipo],[ValorCuota]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@ConceptoId,@Cuotas,@EmpleadoId,@Entidad,@Estado,@Fecha,@Frecuencia,@InicioDescuento,@MontoTotal,@Observaciones,@Referencia,@RegistradoPorId,@Tipo,@ValorCuota); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPrestamo_Actualizar @Id int,@ConceptoId int,@Cuotas int,@EmpleadoId int,@Entidad nvarchar(150),@Estado nvarchar(30),@Fecha datetimeoffset,@Frecuencia nvarchar(30),@InicioDescuento date,@MontoTotal decimal(16,2),@Observaciones nvarchar(1000),@Referencia nvarchar(80),@RegistradoPorId int,@Tipo nvarchar(30),@ValorCuota decimal(16,2),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThPrestamo] SET [ConceptoId]=@ConceptoId,[Cuotas]=@Cuotas,[EmpleadoId]=@EmpleadoId,[Entidad]=@Entidad,[Estado]=@Estado,[Fecha]=@Fecha,[Frecuencia]=@Frecuencia,[InicioDescuento]=@InicioDescuento,[MontoTotal]=@MontoTotal,[Observaciones]=@Observaciones,[Referencia]=@Referencia,[RegistradoPorId]=@RegistradoPorId,[Tipo]=@Tipo,[ValorCuota]=@ValorCuota OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPrestamo_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPrestamo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThProgresoInduccion_Insertar @AsignacionId int,@Fecha datetimeoffset,@PasoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThProgresoInduccion] ([AsignacionId],[Fecha],[PasoId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@AsignacionId,@Fecha,@PasoId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThProgresoInduccion_Actualizar @Id int,@AsignacionId int,@Fecha datetimeoffset,@PasoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThProgresoInduccion] SET [AsignacionId]=@AsignacionId,[Fecha]=@Fecha,[PasoId]=@PasoId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThProgresoInduccion_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThProgresoInduccion] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThReglaTurno_Insertar @DescansoEntreTurnos int,@HorasDia decimal(5,2),@HorasSemana decimal(5,2),@NocheFin time,@NocheInicio time
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThReglaTurno] ([DescansoEntreTurnos],[HorasDia],[HorasSemana],[NocheFin],[NocheInicio]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@DescansoEntreTurnos,@HorasDia,@HorasSemana,@NocheFin,@NocheInicio); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThReglaTurno_Actualizar @Id int,@DescansoEntreTurnos int,@HorasDia decimal(5,2),@HorasSemana decimal(5,2),@NocheFin time,@NocheInicio time,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThReglaTurno] SET [DescansoEntreTurnos]=@DescansoEntreTurnos,[HorasDia]=@HorasDia,[HorasSemana]=@HorasSemana,[NocheFin]=@NocheFin,[NocheInicio]=@NocheInicio OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThReglaTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThReglaTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRequisitoPersonal_Insertar @Activo bit,@CargoId int,@Categoria nvarchar(60),@Codigo nvarchar(40),@DependenciaId int,@Descripcion nvarchar(1000),@DiasAlerta int,@Fuente nvarchar(500),@Nombre nvarchar(150),@Profesion nvarchar(150),@RequiereVencimiento bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThRequisitoPersonal] ([Activo],[CargoId],[Categoria],[Codigo],[DependenciaId],[Descripcion],[DiasAlerta],[Fuente],[Nombre],[Profesion],[RequiereVencimiento]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@CargoId,@Categoria,@Codigo,@DependenciaId,@Descripcion,@DiasAlerta,@Fuente,@Nombre,@Profesion,@RequiereVencimiento); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRequisitoPersonal_Actualizar @Id int,@Activo bit,@CargoId int,@Categoria nvarchar(60),@Codigo nvarchar(40),@DependenciaId int,@Descripcion nvarchar(1000),@DiasAlerta int,@Fuente nvarchar(500),@Nombre nvarchar(150),@Profesion nvarchar(150),@RequiereVencimiento bit,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThRequisitoPersonal] SET [Activo]=@Activo,[CargoId]=@CargoId,[Categoria]=@Categoria,[Codigo]=@Codigo,[DependenciaId]=@DependenciaId,[Descripcion]=@Descripcion,[DiasAlerta]=@DiasAlerta,[Fuente]=@Fuente,[Nombre]=@Nombre,[Profesion]=@Profesion,[RequiereVencimiento]=@RequiereVencimiento OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRequisitoPersonal_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThRequisitoPersonal] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRespuestaEvaluacion_Insertar @AsignacionId int,@PreguntaId int,@Puntaje int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThRespuestaEvaluacion] ([AsignacionId],[PreguntaId],[Puntaje]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@AsignacionId,@PreguntaId,@Puntaje); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRespuestaEvaluacion_Actualizar @Id int,@AsignacionId int,@PreguntaId int,@Puntaje int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThRespuestaEvaluacion] SET [AsignacionId]=@AsignacionId,[PreguntaId]=@PreguntaId,[Puntaje]=@Puntaje WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRespuestaEvaluacion_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThRespuestaEvaluacion] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRutaInduccion_Insertar @Activa bit,@Descripcion nvarchar(1500),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThRutaInduccion] ([Activa],[Descripcion],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@Descripcion,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRutaInduccion_Actualizar @Id int,@Activa bit,@Descripcion nvarchar(1500),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThRutaInduccion] SET [Activa]=@Activa,[Descripcion]=@Descripcion,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRutaInduccion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThRutaInduccion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSalario_Insertar @Actualizado datetimeoffset,@ActualizadoPorId int,@ContratoNominaId int,@EmpleadoId int,@Origen nvarchar(30),@SalarioBase decimal(18,2),@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThSalario] ([Actualizado],[ActualizadoPorId],[ContratoNominaId],[EmpleadoId],[Origen],[SalarioBase],[VigenteDesde]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@ActualizadoPorId,@ContratoNominaId,@EmpleadoId,@Origen,@SalarioBase,@VigenteDesde); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSalario_Actualizar @Id int,@Actualizado datetimeoffset,@ActualizadoPorId int,@ContratoNominaId int,@EmpleadoId int,@Origen nvarchar(30),@SalarioBase decimal(18,2),@Version_Original binary(8),@VigenteDesde date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThSalario] SET [Actualizado]=@Actualizado,[ActualizadoPorId]=@ActualizadoPorId,[ContratoNominaId]=@ContratoNominaId,[EmpleadoId]=@EmpleadoId,[Origen]=@Origen,[SalarioBase]=@SalarioBase,[VigenteDesde]=@VigenteDesde OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSalario_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThSalario] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSeguimientoIntegral_Insertar @Estado nvarchar(30),@Fecha datetimeoffset,@GestionId int,@Nota nvarchar(2000),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThSeguimientoIntegral] ([Estado],[Fecha],[GestionId],[Nota],[UsuarioId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Estado,@Fecha,@GestionId,@Nota,@UsuarioId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSeguimientoIntegral_Actualizar @Id int,@Estado nvarchar(30),@Fecha datetimeoffset,@GestionId int,@Nota nvarchar(2000),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThSeguimientoIntegral] SET [Estado]=@Estado,[Fecha]=@Fecha,[GestionId]=@GestionId,[Nota]=@Nota,[UsuarioId]=@UsuarioId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSeguimientoIntegral_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThSeguimientoIntegral] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThServicioTurno_Insertar @CentroCostoId int,@GrupoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThServicioTurno] ([CentroCostoId],[GrupoId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@CentroCostoId,@GrupoId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThServicioTurno_Actualizar @Id int,@CentroCostoId int,@GrupoId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThServicioTurno] SET [CentroCostoId]=@CentroCostoId,[GrupoId]=@GrupoId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThServicioTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThServicioTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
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
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTipoTurno_Insertar @Activo bit,@Codigo nvarchar(4),@Color nvarchar(7),@DescansoMinutos int,@GrupoId int,@HoraFin time,@HoraInicio time,@Nombre nvarchar(40),@Orden int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThTipoTurno] ([Activo],[Codigo],[Color],[DescansoMinutos],[GrupoId],[HoraFin],[HoraInicio],[Nombre],[Orden]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@Codigo,@Color,@DescansoMinutos,@GrupoId,@HoraFin,@HoraInicio,@Nombre,@Orden); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTipoTurno_Actualizar @Id int,@Activo bit,@Codigo nvarchar(4),@Color nvarchar(7),@DescansoMinutos int,@GrupoId int,@HoraFin time,@HoraInicio time,@Nombre nvarchar(40),@Orden int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThTipoTurno] SET [Activo]=@Activo,[Codigo]=@Codigo,[Color]=@Color,[DescansoMinutos]=@DescansoMinutos,[GrupoId]=@GrupoId,[HoraFin]=@HoraFin,[HoraInicio]=@HoraInicio,[Nombre]=@Nombre,[Orden]=@Orden OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTipoTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTipoTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTrayectoriaColaborador_Insertar @Detalle nvarchar(1500),@EmpleadoId int,@Fin date,@Inicio date,@Institucion nvarchar(200),@Registrado datetimeoffset,@RegistradoPorId int,@Tipo nvarchar(30),@Titulo nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThTrayectoriaColaborador] ([Detalle],[EmpleadoId],[Fin],[Inicio],[Institucion],[Registrado],[RegistradoPorId],[Tipo],[Titulo]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Detalle,@EmpleadoId,@Fin,@Inicio,@Institucion,@Registrado,@RegistradoPorId,@Tipo,@Titulo); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTrayectoriaColaborador_Actualizar @Id int,@Detalle nvarchar(1500),@EmpleadoId int,@Fin date,@Inicio date,@Institucion nvarchar(200),@Registrado datetimeoffset,@RegistradoPorId int,@Tipo nvarchar(30),@Titulo nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThTrayectoriaColaborador] SET [Detalle]=@Detalle,[EmpleadoId]=@EmpleadoId,[Fin]=@Fin,[Inicio]=@Inicio,[Institucion]=@Institucion,[Registrado]=@Registrado,[RegistradoPorId]=@RegistradoPorId,[Tipo]=@Tipo,[Titulo]=@Titulo WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTrayectoriaColaborador_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTrayectoriaColaborador] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Insertar @Anulado bit,@DescansoMinutos int,@EmpleadoId int,@Fin datetimeoffset,@Inicio datetimeoffset,@Nota nvarchar(300),@Tipo nvarchar(40),@TipoTurnoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThTurno] ([Anulado],[DescansoMinutos],[EmpleadoId],[Fin],[Inicio],[Nota],[Tipo],[TipoTurnoId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Anulado,@DescansoMinutos,@EmpleadoId,@Fin,@Inicio,@Nota,@Tipo,@TipoTurnoId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Actualizar @Id int,@Anulado bit,@DescansoMinutos int,@EmpleadoId int,@Fin datetimeoffset,@Inicio datetimeoffset,@Nota nvarchar(300),@Tipo nvarchar(40),@TipoTurnoId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThTurno] SET [Anulado]=@Anulado,[DescansoMinutos]=@DescansoMinutos,[EmpleadoId]=@EmpleadoId,[Fin]=@Fin,[Inicio]=@Inicio,[Nota]=@Nota,[Tipo]=@Tipo,[TipoTurnoId]=@TipoTurnoId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacacion_Insertar @CausacionFin date,@CausacionInicio date,@DiasHabiles decimal(6,2),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Fin date,@Inicio date,@Observaciones nvarchar(1000),@RegistradoPorId int,@Reintegro date,@SabadoLaboral bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThVacacion] ([CausacionFin],[CausacionInicio],[DiasHabiles],[EmpleadoId],[Estado],[Fecha],[Fin],[Inicio],[Observaciones],[RegistradoPorId],[Reintegro],[SabadoLaboral]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@CausacionFin,@CausacionInicio,@DiasHabiles,@EmpleadoId,@Estado,@Fecha,@Fin,@Inicio,@Observaciones,@RegistradoPorId,@Reintegro,@SabadoLaboral); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacacion_Actualizar @Id int,@CausacionFin date,@CausacionInicio date,@DiasHabiles decimal(6,2),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Fin date,@Inicio date,@Observaciones nvarchar(1000),@RegistradoPorId int,@Reintegro date,@SabadoLaboral bit,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThVacacion] SET [CausacionFin]=@CausacionFin,[CausacionInicio]=@CausacionInicio,[DiasHabiles]=@DiasHabiles,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Fin]=@Fin,[Inicio]=@Inicio,[Observaciones]=@Observaciones,[RegistradoPorId]=@RegistradoPorId,[Reintegro]=@Reintegro,[SabadoLaboral]=@SabadoLaboral OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacacion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVacacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacante_Insertar @Abierta bit,@Apertura date,@CargoId int,@Cierre date,@Descripcion nvarchar(3000),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThVacante] ([Abierta],[Apertura],[CargoId],[Cierre],[Descripcion],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Abierta,@Apertura,@CargoId,@Cierre,@Descripcion,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacante_Actualizar @Id int,@Abierta bit,@Apertura date,@CargoId int,@Cierre date,@Descripcion nvarchar(3000),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThVacante] SET [Abierta]=@Abierta,[Apertura]=@Apertura,[CargoId]=@CargoId,[Cierre]=@Cierre,[Descripcion]=@Descripcion,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacante_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVacante] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVencimiento_Insertar @Activo bit,@DiasAnticipacion int,@EmpleadoId int,@FechaVencimiento date,@Nombre nvarchar(150),@Observacion nvarchar(1000),@Tipo nvarchar(30)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[ThVencimiento] ([Activo],[DiasAnticipacion],[EmpleadoId],[FechaVencimiento],[Nombre],[Observacion],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@DiasAnticipacion,@EmpleadoId,@FechaVencimiento,@Nombre,@Observacion,@Tipo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVencimiento_Actualizar @Id int,@Activo bit,@DiasAnticipacion int,@EmpleadoId int,@FechaVencimiento date,@Nombre nvarchar(150),@Observacion nvarchar(1000),@Tipo nvarchar(30),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[ThVencimiento] SET [Activo]=@Activo,[DiasAnticipacion]=@DiasAnticipacion,[EmpleadoId]=@EmpleadoId,[FechaVencimiento]=@FechaVencimiento,[Nombre]=@Nombre,[Observacion]=@Observacion,[Tipo]=@Tipo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVencimiento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVencimiento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVerificacionPersonal_Insertar @Conforme bit,@DocumentoId int,@EmpleadoId int,@Referencia nvarchar(500),@Registrado datetimeoffset,@RequisitoId int,@Vencimiento date,@Verificada date,@VerificadoPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThVerificacionPersonal] ([Conforme],[DocumentoId],[EmpleadoId],[Referencia],[Registrado],[RequisitoId],[Vencimiento],[Verificada],[VerificadoPorId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@Conforme,@DocumentoId,@EmpleadoId,@Referencia,@Registrado,@RequisitoId,@Vencimiento,@Verificada,@VerificadoPorId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVerificacionPersonal_Actualizar @Id int,@Conforme bit,@DocumentoId int,@EmpleadoId int,@Referencia nvarchar(500),@Registrado datetimeoffset,@RequisitoId int,@Vencimiento date,@Verificada date,@VerificadoPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThVerificacionPersonal] SET [Conforme]=@Conforme,[DocumentoId]=@DocumentoId,[EmpleadoId]=@EmpleadoId,[Referencia]=@Referencia,[Registrado]=@Registrado,[RequisitoId]=@RequisitoId,[Vencimiento]=@Vencimiento,[Verificada]=@Verificada,[VerificadoPorId]=@VerificadoPorId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVerificacionPersonal_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVerificacionPersonal] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVoto_Insertar @CandidatoId int,@EleccionId int,@Fecha datetimeoffset,@VotanteId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[ThVoto] ([CandidatoId],[EleccionId],[Fecha],[VotanteId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@CandidatoId,@EleccionId,@Fecha,@VotanteId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVoto_Actualizar @Id int,@CandidatoId int,@EleccionId int,@Fecha datetimeoffset,@VotanteId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThVoto] SET [CandidatoId]=@CandidatoId,[EleccionId]=@EleccionId,[Fecha]=@Fecha,[VotanteId]=@VotanteId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVoto_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVoto] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TiposIdentificacion_Insertar @codigo nvarchar(10),@estado bit,@nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([idTipoIdentificacion] int);
 INSERT dbo.[TiposIdentificacion] ([codigo],[estado],[nombre]) OUTPUT INSERTED.[idTipoIdentificacion] INTO @SigavResultadoGenerado VALUES (@codigo,@estado,@nombre); SELECT [idTipoIdentificacion] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TiposIdentificacion_Actualizar @idTipoIdentificacion int,@codigo nvarchar(10),@estado bit,@nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TiposIdentificacion] SET [codigo]=@codigo,[estado]=@estado,[nombre]=@nombre WHERE [idTipoIdentificacion]=@idTipoIdentificacion; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TiposIdentificacion_Eliminar @idTipoIdentificacion int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TiposIdentificacion] WHERE [idTipoIdentificacion]=@idTipoIdentificacion; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAdjunto_Insertar @AutorId int,@Bytes bigint,@Clave nvarchar(50),@Fecha datetimeoffset,@Interno bit,@Nombre nvarchar(180),@Sha256 nvarchar(64),@TicketId int,@Tipo nvarchar(40)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[TkAdjunto] ([AutorId],[Bytes],[Clave],[Fecha],[Interno],[Nombre],[Sha256],[TicketId],[Tipo]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@AutorId,@Bytes,@Clave,@Fecha,@Interno,@Nombre,@Sha256,@TicketId,@Tipo); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAdjunto_Actualizar @Id int,@AutorId int,@Bytes bigint,@Clave nvarchar(50),@Fecha datetimeoffset,@Interno bit,@Nombre nvarchar(180),@Sha256 nvarchar(64),@TicketId int,@Tipo nvarchar(40)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkAdjunto] SET [AutorId]=@AutorId,[Bytes]=@Bytes,[Clave]=@Clave,[Fecha]=@Fecha,[Interno]=@Interno,[Nombre]=@Nombre,[Sha256]=@Sha256,[TicketId]=@TicketId,[Tipo]=@Tipo WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAdjunto_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkAdjunto] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAgente_Insertar @Activo bit,@AreaId int,@Coordina bit,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkAgente] ([Activo],[AreaId],[Coordina],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@AreaId,@Coordina,@UsuarioId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAgente_Actualizar @Id int,@Activo bit,@AreaId int,@Coordina bit,@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkAgente] SET [Activo]=@Activo,[AreaId]=@AreaId,[Coordina]=@Coordina,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAgente_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkAgente] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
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
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkConocimiento_Insertar @Actualizado datetimeoffset,@AreaId int,@AutorId int,@CategoriaId int,@Contenido nvarchar(max),@Creado datetimeoffset,@EditorId int,@Estado nvarchar(20),@Titulo nvarchar(180)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkConocimiento] ([Actualizado],[AreaId],[AutorId],[CategoriaId],[Contenido],[Creado],[EditorId],[Estado],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@AreaId,@AutorId,@CategoriaId,@Contenido,@Creado,@EditorId,@Estado,@Titulo); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkConocimiento_Actualizar @Id int,@Actualizado datetimeoffset,@AreaId int,@AutorId int,@CategoriaId int,@Contenido nvarchar(max),@Creado datetimeoffset,@EditorId int,@Estado nvarchar(20),@Titulo nvarchar(180),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkConocimiento] SET [Actualizado]=@Actualizado,[AreaId]=@AreaId,[AutorId]=@AutorId,[CategoriaId]=@CategoriaId,[Contenido]=@Contenido,[Creado]=@Creado,[EditorId]=@EditorId,[Estado]=@Estado,[Titulo]=@Titulo OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkConocimiento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkConocimiento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkEvento_Insertar @AutorId int,@Detalle nvarchar(500),@EstadoAnterior nvarchar(30),@EstadoNuevo nvarchar(30),@Fecha datetimeoffset,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[TkEvento] ([AutorId],[Detalle],[EstadoAnterior],[EstadoNuevo],[Fecha],[TicketId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@AutorId,@Detalle,@EstadoAnterior,@EstadoNuevo,@Fecha,@TicketId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkEvento_Actualizar @Id int,@AutorId int,@Detalle nvarchar(500),@EstadoAnterior nvarchar(30),@EstadoNuevo nvarchar(30),@Fecha datetimeoffset,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkEvento] SET [AutorId]=@AutorId,[Detalle]=@Detalle,[EstadoAnterior]=@EstadoAnterior,[EstadoNuevo]=@EstadoNuevo,[Fecha]=@Fecha,[TicketId]=@TicketId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkEvento_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkEvento] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkGestionLaboral_Insertar @AusenciaId int,@Fecha datetimeoffset,@TicketId int,@UsuarioId int,@VacacionId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkGestionLaboral] ([AusenciaId],[Fecha],[TicketId],[UsuarioId],[VacacionId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@AusenciaId,@Fecha,@TicketId,@UsuarioId,@VacacionId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkGestionLaboral_Actualizar @Id int,@AusenciaId int,@Fecha datetimeoffset,@TicketId int,@UsuarioId int,@VacacionId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkGestionLaboral] SET [AusenciaId]=@AusenciaId,[Fecha]=@Fecha,[TicketId]=@TicketId,[UsuarioId]=@UsuarioId,[VacacionId]=@VacacionId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkGestionLaboral_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkGestionLaboral] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMatrizPrioridad_Insertar @Activa bit,@AreaId int,@Impacto int,@PrioridadId int,@Urgencia int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkMatrizPrioridad] ([Activa],[AreaId],[Impacto],[PrioridadId],[Urgencia]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@AreaId,@Impacto,@PrioridadId,@Urgencia); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMatrizPrioridad_Actualizar @Id int,@Activa bit,@AreaId int,@Impacto int,@PrioridadId int,@Urgencia int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkMatrizPrioridad] SET [Activa]=@Activa,[AreaId]=@AreaId,[Impacto]=@Impacto,[PrioridadId]=@PrioridadId,[Urgencia]=@Urgencia OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMatrizPrioridad_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkMatrizPrioridad] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMensaje_Insertar @AutorId int,@Cuerpo nvarchar(max),@Fecha datetimeoffset,@Interno bit,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[TkMensaje] ([AutorId],[Cuerpo],[Fecha],[Interno],[TicketId]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@AutorId,@Cuerpo,@Fecha,@Interno,@TicketId); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMensaje_Actualizar @Id int,@AutorId int,@Cuerpo nvarchar(max),@Fecha datetimeoffset,@Interno bit,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkMensaje] SET [AutorId]=@AutorId,[Cuerpo]=@Cuerpo,[Fecha]=@Fecha,[Interno]=@Interno,[TicketId]=@TicketId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMensaje_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkMensaje] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPoliticaRol_Insertar @RolId int,@AdministradorGlobal bit,@Configurado bit,@RevisarMigracion bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 INSERT dbo.[TkPoliticaRol] ([RolId],[AdministradorGlobal],[Configurado],[RevisarMigracion]) OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@RolId,@AdministradorGlobal,@Configurado,@RevisarMigracion); SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPoliticaRol_Actualizar @RolId int,@AdministradorGlobal bit,@Configurado bit,@RevisarMigracion bit,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkPoliticaRol] SET [AdministradorGlobal]=@AdministradorGlobal,[Configurado]=@Configurado,[RevisarMigracion]=@RevisarMigracion OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [RolId]=@RolId AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPoliticaRol_Eliminar @RolId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkPoliticaRol] WHERE [RolId]=@RolId AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPrioridad_Insertar @Activa bit,@Nivel int,@Nombre nvarchar(30)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkPrioridad] ([Activa],[Nivel],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@Nivel,@Nombre); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPrioridad_Actualizar @Id int,@Activa bit,@Nivel int,@Nombre nvarchar(30),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkPrioridad] SET [Activa]=@Activa,[Nivel]=@Nivel,[Nombre]=@Nombre OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPrioridad_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkPrioridad] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkReglaServicio_Insertar @Activa bit,@AreaId int,@CategoriaId int,@PrioridadId int,@ResolucionMinutos int,@RespuestaMinutos int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkReglaServicio] ([Activa],[AreaId],[CategoriaId],[PrioridadId],[ResolucionMinutos],[RespuestaMinutos]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@AreaId,@CategoriaId,@PrioridadId,@ResolucionMinutos,@RespuestaMinutos); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkReglaServicio_Actualizar @Id int,@Activa bit,@AreaId int,@CategoriaId int,@PrioridadId int,@ResolucionMinutos int,@RespuestaMinutos int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkReglaServicio] SET [Activa]=@Activa,[AreaId]=@AreaId,[CategoriaId]=@CategoriaId,[PrioridadId]=@PrioridadId,[ResolucionMinutos]=@ResolucionMinutos,[RespuestaMinutos]=@RespuestaMinutos OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkReglaServicio_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkReglaServicio] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRelacionTicket_Insertar @Activa bit,@AutorId int,@Fecha datetimeoffset,@Motivo nvarchar(500),@MotivoRetiro nvarchar(500),@Obligatoria bit,@PrincipalId int,@RelacionadoId int,@Retirada datetimeoffset,@RetiradaPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkRelacionTicket] ([Activa],[AutorId],[Fecha],[Motivo],[MotivoRetiro],[Obligatoria],[PrincipalId],[RelacionadoId],[Retirada],[RetiradaPorId]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activa,@AutorId,@Fecha,@Motivo,@MotivoRetiro,@Obligatoria,@PrincipalId,@RelacionadoId,@Retirada,@RetiradaPorId); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRelacionTicket_Actualizar @Id int,@Activa bit,@AutorId int,@Fecha datetimeoffset,@Motivo nvarchar(500),@MotivoRetiro nvarchar(500),@Obligatoria bit,@PrincipalId int,@RelacionadoId int,@Retirada datetimeoffset,@RetiradaPorId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkRelacionTicket] SET [Activa]=@Activa,[AutorId]=@AutorId,[Fecha]=@Fecha,[Motivo]=@Motivo,[MotivoRetiro]=@MotivoRetiro,[Obligatoria]=@Obligatoria,[PrincipalId]=@PrincipalId,[RelacionadoId]=@RelacionadoId,[Retirada]=@Retirada,[RetiradaPorId]=@RetiradaPorId OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRelacionTicket_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkRelacionTicket] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRolArea_Insertar @AreaId int,@Cancelar bit,@Exportar bit,@Perfil nvarchar(30),@PuedeAsignar bit,@PuedeCrear bit,@PuedeTransferir bit,@RolId int,@VerIndicadores bit,@VerInternos bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int);
 INSERT dbo.[TkRolArea] ([AreaId],[Cancelar],[Exportar],[Perfil],[PuedeAsignar],[PuedeCrear],[PuedeTransferir],[RolId],[VerIndicadores],[VerInternos]) OUTPUT INSERTED.[Id] INTO @SigavResultadoGenerado VALUES (@AreaId,@Cancelar,@Exportar,@Perfil,@PuedeAsignar,@PuedeCrear,@PuedeTransferir,@RolId,@VerIndicadores,@VerInternos); SELECT [Id] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRolArea_Actualizar @Id int,@AreaId int,@Cancelar bit,@Exportar bit,@Perfil nvarchar(30),@PuedeAsignar bit,@PuedeCrear bit,@PuedeTransferir bit,@RolId int,@VerIndicadores bit,@VerInternos bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkRolArea] SET [AreaId]=@AreaId,[Cancelar]=@Cancelar,[Exportar]=@Exportar,[Perfil]=@Perfil,[PuedeAsignar]=@PuedeAsignar,[PuedeCrear]=@PuedeCrear,[PuedeTransferir]=@PuedeTransferir,[RolId]=@RolId,[VerIndicadores]=@VerIndicadores,[VerInternos]=@VerInternos WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRolArea_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkRolArea] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkSla_Insertar @AreaId int,@PrioridadId int,@ResolucionHoras int,@RespuestaHoras int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkSla] ([AreaId],[PrioridadId],[ResolucionHoras],[RespuestaHoras]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@AreaId,@PrioridadId,@ResolucionHoras,@RespuestaHoras); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkSla_Actualizar @Id int,@AreaId int,@PrioridadId int,@ResolucionHoras int,@RespuestaHoras int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkSla] SET [AreaId]=@AreaId,[PrioridadId]=@PrioridadId,[ResolucionHoras]=@ResolucionHoras,[RespuestaHoras]=@RespuestaHoras OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkSla_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkSla] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTicket_Insertar @Actualizado datetimeoffset,@AreaId int,@AsignadoId int,@Calificacion int,@CategoriaId int,@Cerrado datetimeoffset,@ComentarioCalificacion nvarchar(1000),@Creado datetimeoffset,@DependenciaId int,@Descripcion nvarchar(max),@Estado nvarchar(30),@Impacto int,@PrimeraRespuesta datetimeoffset,@PrioridadId int,@Reaperturas int,@Recibido datetimeoffset,@RecibidoPorId int,@ReferenciaActivo nvarchar(80),@ResolucionObjetivoMinutos int,@RespuestaObjetivoMinutos int,@Resuelto datetimeoffset,@RiesgoAsistencial bit,@SedeId int,@SolicitanteId int,@TipoSolicitudId int,@Titulo nvarchar(180),@Urgencia int,@VenceResolucion datetimeoffset,@VenceRespuesta datetimeoffset
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkTicket] ([Actualizado],[AreaId],[AsignadoId],[Calificacion],[CategoriaId],[Cerrado],[ComentarioCalificacion],[Creado],[DependenciaId],[Descripcion],[Estado],[Impacto],[PrimeraRespuesta],[PrioridadId],[Reaperturas],[Recibido],[RecibidoPorId],[ReferenciaActivo],[ResolucionObjetivoMinutos],[RespuestaObjetivoMinutos],[Resuelto],[RiesgoAsistencial],[SedeId],[SolicitanteId],[TipoSolicitudId],[Titulo],[Urgencia],[VenceResolucion],[VenceRespuesta]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Actualizado,@AreaId,@AsignadoId,@Calificacion,@CategoriaId,@Cerrado,@ComentarioCalificacion,@Creado,@DependenciaId,@Descripcion,@Estado,@Impacto,@PrimeraRespuesta,@PrioridadId,@Reaperturas,@Recibido,@RecibidoPorId,@ReferenciaActivo,@ResolucionObjetivoMinutos,@RespuestaObjetivoMinutos,@Resuelto,@RiesgoAsistencial,@SedeId,@SolicitanteId,@TipoSolicitudId,@Titulo,@Urgencia,@VenceResolucion,@VenceRespuesta); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTicket_Actualizar @Id int,@Actualizado datetimeoffset,@AreaId int,@AsignadoId int,@Calificacion int,@CategoriaId int,@Cerrado datetimeoffset,@ComentarioCalificacion nvarchar(1000),@Creado datetimeoffset,@DependenciaId int,@Descripcion nvarchar(max),@Estado nvarchar(30),@Impacto int,@PrimeraRespuesta datetimeoffset,@PrioridadId int,@Reaperturas int,@Recibido datetimeoffset,@RecibidoPorId int,@ReferenciaActivo nvarchar(80),@ResolucionObjetivoMinutos int,@RespuestaObjetivoMinutos int,@Resuelto datetimeoffset,@RiesgoAsistencial bit,@SedeId int,@SolicitanteId int,@TipoSolicitudId int,@Titulo nvarchar(180),@Urgencia int,@VenceResolucion datetimeoffset,@VenceRespuesta datetimeoffset,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkTicket] SET [Actualizado]=@Actualizado,[AreaId]=@AreaId,[AsignadoId]=@AsignadoId,[Calificacion]=@Calificacion,[CategoriaId]=@CategoriaId,[Cerrado]=@Cerrado,[ComentarioCalificacion]=@ComentarioCalificacion,[Creado]=@Creado,[DependenciaId]=@DependenciaId,[Descripcion]=@Descripcion,[Estado]=@Estado,[Impacto]=@Impacto,[PrimeraRespuesta]=@PrimeraRespuesta,[PrioridadId]=@PrioridadId,[Reaperturas]=@Reaperturas,[Recibido]=@Recibido,[RecibidoPorId]=@RecibidoPorId,[ReferenciaActivo]=@ReferenciaActivo,[ResolucionObjetivoMinutos]=@ResolucionObjetivoMinutos,[RespuestaObjetivoMinutos]=@RespuestaObjetivoMinutos,[Resuelto]=@Resuelto,[RiesgoAsistencial]=@RiesgoAsistencial,[SedeId]=@SedeId,[SolicitanteId]=@SolicitanteId,[TipoSolicitudId]=@TipoSolicitudId,[Titulo]=@Titulo,[Urgencia]=@Urgencia,[VenceResolucion]=@VenceResolucion,[VenceRespuesta]=@VenceRespuesta OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTicket_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkTicket] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTipoSolicitud_Insertar @Activo bit,@Codigo nvarchar(40),@Nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Id] int,[Version] binary(8));
 INSERT dbo.[TkTipoSolicitud] ([Activo],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] INTO @SigavResultadoGenerado VALUES (@Activo,@Codigo,@Nombre); SELECT [Id],[Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTipoSolicitud_Actualizar @Id int,@Activo bit,@Codigo nvarchar(40),@Nombre nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8));
 UPDATE dbo.[TkTipoSolicitud] SET [Activo]=@Activo,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT [Version] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTipoSolicitud_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkTipoSolicitud] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Usuarios_Insertar @DebeCambiarClave bit,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@estado bit,@fechaRegistro datetimeoffset,@idRol int,@idTipoIdentificacion int,@nombre nvarchar(100),@numeroIdentificacion nvarchar(30),@pass nvarchar(100),@usuario nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @SigavResultadoGenerado TABLE ([idCliente] int);
 INSERT dbo.[Usuarios] ([DebeCambiarClave],[FirmaImagen],[FirmaTipo],[estado],[fechaRegistro],[idRol],[idTipoIdentificacion],[nombre],[numeroIdentificacion],[pass],[usuario]) OUTPUT INSERTED.[idCliente] INTO @SigavResultadoGenerado VALUES (@DebeCambiarClave,@FirmaImagen,@FirmaTipo,@estado,@fechaRegistro,@idRol,@idTipoIdentificacion,@nombre,@numeroIdentificacion,@pass,@usuario); SELECT [idCliente] FROM @SigavResultadoGenerado;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Usuarios_Actualizar @idCliente int,@DebeCambiarClave bit,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@estado bit,@fechaRegistro datetimeoffset,@idRol int,@idTipoIdentificacion int,@nombre nvarchar(100),@numeroIdentificacion nvarchar(30),@pass nvarchar(100),@usuario nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[Usuarios] SET [DebeCambiarClave]=@DebeCambiarClave,[FirmaImagen]=@FirmaImagen,[FirmaTipo]=@FirmaTipo,[estado]=@estado,[fechaRegistro]=@fechaRegistro,[idRol]=@idRol,[idTipoIdentificacion]=@idTipoIdentificacion,[nombre]=@nombre,[numeroIdentificacion]=@numeroIdentificacion,[pass]=@pass,[usuario]=@usuario WHERE [idCliente]=@idCliente; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Usuarios_Eliminar @idCliente int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[Usuarios] WHERE [idCliente]=@idCliente; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_UsuarioSedes_Insertar @UsuarioId int,@SedeId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[UsuarioSedes] ([UsuarioId],[SedeId]) VALUES (@UsuarioId,@SedeId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_UsuarioSedes_Actualizar @UsuarioId int,@SedeId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[UsuarioSedes] SET [UsuarioId]=[UsuarioId] WHERE [UsuarioId]=@UsuarioId AND [SedeId]=@SedeId; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_UsuarioSedes_Eliminar @UsuarioId int,@SedeId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[UsuarioSedes] WHERE [UsuarioId]=@UsuarioId AND [SedeId]=@SedeId; SELECT @@ROWCOUNT AS Filas;
END;');
