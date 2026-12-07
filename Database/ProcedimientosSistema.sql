-- Persistencia de todos los módulos, seguridad y configuración.
SET XACT_ABORT ON;
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalCompromisos_Insertar @Completado bit,@CompletadoEn datetimeoffset,@Descripcion nvarchar(250),@RegistroId int,@Responsable nvarchar(120),@Resultado nvarchar(2000),@Vencimiento datetime2
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[CalCompromisos] ([Completado],[CompletadoEn],[Descripcion],[RegistroId],[Responsable],[Resultado],[Vencimiento]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Completado,@CompletadoEn,@Descripcion,@RegistroId,@Responsable,@Resultado,@Vencimiento);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalCompromisos_Actualizar @Id int,@Completado bit,@CompletadoEn datetimeoffset,@Descripcion nvarchar(250),@RegistroId int,@Responsable nvarchar(120),@Resultado nvarchar(2000),@Vencimiento datetime2,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[CalCompromisos] SET [Completado]=@Completado,[CompletadoEn]=@CompletadoEn,[Descripcion]=@Descripcion,[RegistroId]=@RegistroId,[Responsable]=@Responsable,[Resultado]=@Resultado,[Vencimiento]=@Vencimiento OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalCompromisos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalCompromisos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalConfiguracion_Insertar @Id int,@DiasAlerta int,@DiasPqrsf int,@ExigirCompromisosCerrados bit,@MaxArchivoMb int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[CalConfiguracion] ([Id],[DiasAlerta],[DiasPqrsf],[ExigirCompromisosCerrados],[MaxArchivoMb]) OUTPUT INSERTED.[Version] VALUES (@Id,@DiasAlerta,@DiasPqrsf,@ExigirCompromisosCerrados,@MaxArchivoMb);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalConfiguracion_Actualizar @Id int,@DiasAlerta int,@DiasPqrsf int,@ExigirCompromisosCerrados bit,@MaxArchivoMb int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[CalConfiguracion] SET [DiasAlerta]=@DiasAlerta,[DiasPqrsf]=@DiasPqrsf,[ExigirCompromisosCerrados]=@ExigirCompromisosCerrados,[MaxArchivoMb]=@MaxArchivoMb OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalConfiguracion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalConfiguracion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalEvidencias_Insertar @Bytes bigint,@Clave nvarchar(80),@Fecha datetimeoffset,@Nombre nvarchar(180),@RegistroId int,@Sha256 nvarchar(64),@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[CalEvidencias] ([Bytes],[Clave],[Fecha],[Nombre],[RegistroId],[Sha256],[Usuario]) OUTPUT INSERTED.[Id] VALUES (@Bytes,@Clave,@Fecha,@Nombre,@RegistroId,@Sha256,@Usuario);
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
 INSERT dbo.[CalRegistros] ([Actualizado],[Analisis],[Codigo],[Control],[Creado],[CreadoPor],[DatosJson],[Denominador],[Descripcion],[Enlace],[Estado],[Fecha],[Impacto],[Meta],[MetaMinima],[Numerador],[Prioridad],[Probabilidad],[Proceso],[Responsable],[Revision],[Tipo],[Titulo],[Vencimiento]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Actualizado,@Analisis,@Codigo,@Control,@Creado,@CreadoPor,@DatosJson,@Denominador,@Descripcion,@Enlace,@Estado,@Fecha,@Impacto,@Meta,@MetaMinima,@Numerador,@Prioridad,@Probabilidad,@Proceso,@Responsable,@Revision,@Tipo,@Titulo,@Vencimiento);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRegistros_Actualizar @Id int,@Actualizado datetimeoffset,@Analisis nvarchar(4000),@Codigo nvarchar(40),@Control nvarchar(2000),@Creado datetimeoffset,@CreadoPor nvarchar(100),@DatosJson nvarchar(max),@Denominador decimal(18,4),@Descripcion nvarchar(4000),@Enlace nvarchar(500),@Estado nvarchar(20),@Fecha datetime2,@Impacto int,@Meta decimal(7,4),@MetaMinima bit,@Numerador decimal(18,4),@Prioridad nvarchar(20),@Probabilidad int,@Proceso nvarchar(120),@Responsable nvarchar(120),@Revision nvarchar(30),@Tipo nvarchar(30),@Titulo nvarchar(180),@Vencimiento datetime2,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[CalRegistros] SET [Actualizado]=@Actualizado,[Analisis]=@Analisis,[Codigo]=@Codigo,[Control]=@Control,[Creado]=@Creado,[CreadoPor]=@CreadoPor,[DatosJson]=@DatosJson,[Denominador]=@Denominador,[Descripcion]=@Descripcion,[Enlace]=@Enlace,[Estado]=@Estado,[Fecha]=@Fecha,[Impacto]=@Impacto,[Meta]=@Meta,[MetaMinima]=@MetaMinima,[Numerador]=@Numerador,[Prioridad]=@Prioridad,[Probabilidad]=@Probabilidad,[Proceso]=@Proceso,[Responsable]=@Responsable,[Revision]=@Revision,[Tipo]=@Tipo,[Titulo]=@Titulo,[Vencimiento]=@Vencimiento OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRegistros_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[CalRegistros] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_CalRevisiones_Insertar @DatosJson nvarchar(max),@Fecha datetimeoffset,@RegistroId int,@Usuario nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[CalRevisiones] ([DatosJson],[Fecha],[RegistroId],[Usuario]) OUTPUT INSERTED.[Id] VALUES (@DatosJson,@Fecha,@RegistroId,@Usuario);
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
 INSERT dbo.[CalSeguimientos] ([Estado],[Fecha],[Nota],[RegistroId],[Usuario]) OUTPUT INSERTED.[Id] VALUES (@Estado,@Fecha,@Nota,@RegistroId,@Usuario);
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
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Dependencias_Insertar @Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120),@SedeId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[Dependencias] ([Activa],[Codigo],[Nombre],[SedeId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Codigo,@Nombre,@SedeId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Dependencias_Actualizar @Id int,@Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120),@SedeId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[Dependencias] SET [Activa]=@Activa,[Codigo]=@Codigo,[Nombre]=@Nombre,[SedeId]=@SedeId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Dependencias_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[Dependencias] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAuditoria_Insertar @Antes nvarchar(max),@Despues nvarchar(max),@Entidad nvarchar(80),@Fecha datetimeoffset,@Ip nvarchar(64),@Operacion nvarchar(30),@Registro nvarchar(100),@Usuario nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[NavAuditoria] ([Antes],[Despues],[Entidad],[Fecha],[Ip],[Operacion],[Registro],[Usuario]) OUTPUT INSERTED.[Id] VALUES (@Antes,@Despues,@Entidad,@Fecha,@Ip,@Operacion,@Registro,@Usuario);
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
 INSERT dbo.[NavAvisos] ([Activo],[Contenido],[Fecha],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Contenido,@Fecha,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavAvisos_Actualizar @Id int,@Activo bit,@Contenido nvarchar(600),@Fecha datetimeoffset,@Titulo nvarchar(120),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[NavAvisos] SET [Activo]=@Activo,[Contenido]=@Contenido,[Fecha]=@Fecha,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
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
 INSERT dbo.[NavInstitucion] ([CodigoPrestador],[ColorPrimario],[ColorSidebar],[Direccion],[Email],[Lema],[Logo],[Nit],[Nombre],[Sigla],[Telefono],[Web]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@CodigoPrestador,@ColorPrimario,@ColorSidebar,@Direccion,@Email,@Lema,@Logo,@Nit,@Nombre,@Sigla,@Telefono,@Web);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavInstitucion_Actualizar @Id int,@CodigoPrestador nvarchar(30),@ColorPrimario nvarchar(max),@ColorSidebar nvarchar(max),@Direccion nvarchar(200),@Email nvarchar(150),@Lema nvarchar(160),@Logo nvarchar(200),@Nit nvarchar(30),@Nombre nvarchar(120),@Sigla nvarchar(30),@Telefono nvarchar(40),@Version_Original binary(8),@Web nvarchar(200)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[NavInstitucion] SET [CodigoPrestador]=@CodigoPrestador,[ColorPrimario]=@ColorPrimario,[ColorSidebar]=@ColorSidebar,[Direccion]=@Direccion,[Email]=@Email,[Lema]=@Lema,[Logo]=@Logo,[Nit]=@Nit,[Nombre]=@Nombre,[Sigla]=@Sigla,[Telefono]=@Telefono,[Web]=@Web OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavInstitucion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavInstitucion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavModulos_Insertar @Accion nvarchar(80),@Activo bit,@Area nvarchar(80),@Codigo nvarchar(80),@Controlador nvarchar(80),@Descripcion nvarchar(250),@Icono nvarchar(40),@Implementado bit,@Nombre nvarchar(100),@Orden int,@PadreId int,@Visible bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[NavModulos] ([Accion],[Activo],[Area],[Codigo],[Controlador],[Descripcion],[Icono],[Implementado],[Nombre],[Orden],[PadreId],[Visible]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Accion,@Activo,@Area,@Codigo,@Controlador,@Descripcion,@Icono,@Implementado,@Nombre,@Orden,@PadreId,@Visible);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavModulos_Actualizar @Id int,@Accion nvarchar(80),@Activo bit,@Area nvarchar(80),@Codigo nvarchar(80),@Controlador nvarchar(80),@Descripcion nvarchar(250),@Icono nvarchar(40),@Implementado bit,@Nombre nvarchar(100),@Orden int,@PadreId int,@Version_Original binary(8),@Visible bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[NavModulos] SET [Accion]=@Accion,[Activo]=@Activo,[Area]=@Area,[Codigo]=@Codigo,[Controlador]=@Controlador,[Descripcion]=@Descripcion,[Icono]=@Icono,[Implementado]=@Implementado,[Nombre]=@Nombre,[Orden]=@Orden,[PadreId]=@PadreId,[Visible]=@Visible OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavModulos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavModulos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavPermisos_Insertar @Anular bit,@Aprobar bit,@Consultar bit,@Crear bit,@Editar bit,@Eliminar bit,@Exportar bit,@Imprimir bit,@ModuloId int,@RolId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[NavPermisos] ([Anular],[Aprobar],[Consultar],[Crear],[Editar],[Eliminar],[Exportar],[Imprimir],[ModuloId],[RolId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Anular,@Aprobar,@Consultar,@Crear,@Editar,@Eliminar,@Exportar,@Imprimir,@ModuloId,@RolId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavPermisos_Actualizar @Id int,@Anular bit,@Aprobar bit,@Consultar bit,@Crear bit,@Editar bit,@Eliminar bit,@Exportar bit,@Imprimir bit,@ModuloId int,@RolId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[NavPermisos] SET [Anular]=@Anular,[Aprobar]=@Aprobar,[Consultar]=@Consultar,[Crear]=@Crear,[Editar]=@Editar,[Eliminar]=@Eliminar,[Exportar]=@Exportar,[Imprimir]=@Imprimir,[ModuloId]=@ModuloId,[RolId]=@RolId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavPermisos_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[NavPermisos] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Roles_Insertar @estado bit,@nombre nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[Roles] ([estado],[nombre]) OUTPUT INSERTED.[idRol] VALUES (@estado,@nombre);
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
 INSERT dbo.[Sedes] ([Activa],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Codigo,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sedes_Actualizar @Id int,@Activa bit,@Codigo nvarchar(20),@Nombre nvarchar(120),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[Sedes] SET [Activa]=@Activa,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Sedes_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[Sedes] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SistemaParametros_Insertar @Id int,@CorreoSoporte nvarchar(150),@GenerarUsuariosColaboradores bit,@GenerarUsuariosMasivo bit,@HorizontePreventivosDias int,@LongitudMinimaClave int,@MaxAdjuntosTicket int,@MaxArchivoMb int,@MensajePortal nvarchar(1000),@NombreMesa nvarchar(100),@ReaperturaDias int,@RecibirTickets bit,@ResultadosBusqueda int,@SesionMinutos int,@UmbralSelectorBusqueda int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[SistemaParametros] ([Id],[CorreoSoporte],[GenerarUsuariosColaboradores],[GenerarUsuariosMasivo],[HorizontePreventivosDias],[LongitudMinimaClave],[MaxAdjuntosTicket],[MaxArchivoMb],[MensajePortal],[NombreMesa],[ReaperturaDias],[RecibirTickets],[ResultadosBusqueda],[SesionMinutos],[UmbralSelectorBusqueda]) OUTPUT INSERTED.[Version] VALUES (@Id,@CorreoSoporte,@GenerarUsuariosColaboradores,@GenerarUsuariosMasivo,@HorizontePreventivosDias,@LongitudMinimaClave,@MaxAdjuntosTicket,@MaxArchivoMb,@MensajePortal,@NombreMesa,@ReaperturaDias,@RecibirTickets,@ResultadosBusqueda,@SesionMinutos,@UmbralSelectorBusqueda);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SistemaParametros_Actualizar @Id int,@CorreoSoporte nvarchar(150),@GenerarUsuariosColaboradores bit,@GenerarUsuariosMasivo bit,@HorizontePreventivosDias int,@LongitudMinimaClave int,@MaxAdjuntosTicket int,@MaxArchivoMb int,@MensajePortal nvarchar(1000),@NombreMesa nvarchar(100),@ReaperturaDias int,@RecibirTickets bit,@ResultadosBusqueda int,@SesionMinutos int,@UmbralSelectorBusqueda int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[SistemaParametros] SET [CorreoSoporte]=@CorreoSoporte,[GenerarUsuariosColaboradores]=@GenerarUsuariosColaboradores,[GenerarUsuariosMasivo]=@GenerarUsuariosMasivo,[HorizontePreventivosDias]=@HorizontePreventivosDias,[LongitudMinimaClave]=@LongitudMinimaClave,[MaxAdjuntosTicket]=@MaxAdjuntosTicket,[MaxArchivoMb]=@MaxArchivoMb,[MensajePortal]=@MensajePortal,[NombreMesa]=@NombreMesa,[ReaperturaDias]=@ReaperturaDias,[RecibirTickets]=@RecibirTickets,[ResultadosBusqueda]=@ResultadosBusqueda,[SesionMinutos]=@SesionMinutos,[UmbralSelectorBusqueda]=@UmbralSelectorBusqueda OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SistemaParametros_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[SistemaParametros] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAbonoPrestamo_Insertar @Anulado bit,@FechaPago date,@Observacion nvarchar(500),@PrestamoId int,@Referencia nvarchar(80),@RegistradoPorId int,@Valor decimal(16,2)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThAbonoPrestamo] ([Anulado],[FechaPago],[Observacion],[PrestamoId],[Referencia],[RegistradoPorId],[Valor]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Anulado,@FechaPago,@Observacion,@PrestamoId,@Referencia,@RegistradoPorId,@Valor);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAbonoPrestamo_Actualizar @Id int,@Anulado bit,@FechaPago date,@Observacion nvarchar(500),@PrestamoId int,@Referencia nvarchar(80),@RegistradoPorId int,@Valor decimal(16,2),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThAbonoPrestamo] SET [Anulado]=@Anulado,[FechaPago]=@FechaPago,[Observacion]=@Observacion,[PrestamoId]=@PrestamoId,[Referencia]=@Referencia,[RegistradoPorId]=@RegistradoPorId,[Valor]=@Valor OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAbonoPrestamo_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAbonoPrestamo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionEvaluacion_Insertar @Completada datetimeoffset,@EmpleadoId int,@EvaluacionId int,@EvaluadorId int,@Observacion nvarchar(1000)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThAsignacionEvaluacion] ([Completada],[EmpleadoId],[EvaluacionId],[EvaluadorId],[Observacion]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Completada,@EmpleadoId,@EvaluacionId,@EvaluadorId,@Observacion);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionEvaluacion_Actualizar @Id int,@Completada datetimeoffset,@EmpleadoId int,@EvaluacionId int,@EvaluadorId int,@Observacion nvarchar(1000),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThAsignacionEvaluacion] SET [Completada]=@Completada,[EmpleadoId]=@EmpleadoId,[EvaluacionId]=@EvaluacionId,[EvaluadorId]=@EvaluadorId,[Observacion]=@Observacion OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionEvaluacion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAsignacionEvaluacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionInduccion_Insertar @Completada datetimeoffset,@EmpleadoId int,@Fecha datetimeoffset,@Limite date,@RutaId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThAsignacionInduccion] ([Completada],[EmpleadoId],[Fecha],[Limite],[RutaId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Completada,@EmpleadoId,@Fecha,@Limite,@RutaId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionInduccion_Actualizar @Id int,@Completada datetimeoffset,@EmpleadoId int,@Fecha datetimeoffset,@Limite date,@RutaId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThAsignacionInduccion] SET [Completada]=@Completada,[EmpleadoId]=@EmpleadoId,[Fecha]=@Fecha,[Limite]=@Limite,[RutaId]=@RutaId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAsignacionInduccion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAsignacionInduccion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAusencia_Insertar @EmpleadoId int,@Estado nvarchar(30),@Fin datetimeoffset,@Horas decimal(12,2),@ImportacionId uniqueidentifier,@Inicio datetimeoffset,@MotivoId int,@Observacion nvarchar(500),@RegistradoPorId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThAusencia] ([EmpleadoId],[Estado],[Fin],[Horas],[ImportacionId],[Inicio],[MotivoId],[Observacion],[RegistradoPorId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@EmpleadoId,@Estado,@Fin,@Horas,@ImportacionId,@Inicio,@MotivoId,@Observacion,@RegistradoPorId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAusencia_Actualizar @Id int,@EmpleadoId int,@Estado nvarchar(30),@Fin datetimeoffset,@Horas decimal(12,2),@ImportacionId uniqueidentifier,@Inicio datetimeoffset,@MotivoId int,@Observacion nvarchar(500),@RegistradoPorId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThAusencia] SET [EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fin]=@Fin,[Horas]=@Horas,[ImportacionId]=@ImportacionId,[Inicio]=@Inicio,[MotivoId]=@MotivoId,[Observacion]=@Observacion,[RegistradoPorId]=@RegistradoPorId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThAusencia_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThAusencia] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCandidato_Insertar @Email nvarchar(150),@Etapa nvarchar(30),@Fecha datetimeoffset,@Nombre nvarchar(150),@Telefono nvarchar(30),@VacanteId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThCandidato] ([Email],[Etapa],[Fecha],[Nombre],[Telefono],[VacanteId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Email,@Etapa,@Fecha,@Nombre,@Telefono,@VacanteId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCandidato_Actualizar @Id int,@Email nvarchar(150),@Etapa nvarchar(30),@Fecha datetimeoffset,@Nombre nvarchar(150),@Telefono nvarchar(30),@VacanteId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThCandidato] SET [Email]=@Email,[Etapa]=@Etapa,[Fecha]=@Fecha,[Nombre]=@Nombre,[Telefono]=@Telefono,[VacanteId]=@VacanteId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCandidato_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCandidato] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCargo_Insertar @Activo bit,@Codigo nvarchar(20),@Nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThCargo] ([Activo],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Codigo,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCargo_Actualizar @Id int,@Activo bit,@Codigo nvarchar(20),@Nombre nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThCargo] SET [Activo]=@Activo,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCargo_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCargo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificado_Insertar @Anulado bit,@CargoFirmante nvarchar(150),@Contenido nvarchar(max),@Destinatario nvarchar(200),@EmitidoPorId int,@EmpleadoId int,@Fecha datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Firmante nvarchar(150),@InstitucionJson nvarchar(max),@Numero nvarchar(30),@SolicitudId int,@Tipo nvarchar(100),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThCertificado] ([Anulado],[CargoFirmante],[Contenido],[Destinatario],[EmitidoPorId],[EmpleadoId],[Fecha],[FirmaImagen],[FirmaTipo],[Firmante],[InstitucionJson],[Numero],[SolicitudId],[Tipo],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Anulado,@CargoFirmante,@Contenido,@Destinatario,@EmitidoPorId,@EmpleadoId,@Fecha,@FirmaImagen,@FirmaTipo,@Firmante,@InstitucionJson,@Numero,@SolicitudId,@Tipo,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificado_Actualizar @Id int,@Anulado bit,@CargoFirmante nvarchar(150),@Contenido nvarchar(max),@Destinatario nvarchar(200),@EmitidoPorId int,@EmpleadoId int,@Fecha datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Firmante nvarchar(150),@InstitucionJson nvarchar(max),@Numero nvarchar(30),@SolicitudId int,@Tipo nvarchar(100),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThCertificado] SET [Anulado]=@Anulado,[CargoFirmante]=@CargoFirmante,[Contenido]=@Contenido,[Destinatario]=@Destinatario,[EmitidoPorId]=@EmitidoPorId,[EmpleadoId]=@EmpleadoId,[Fecha]=@Fecha,[FirmaImagen]=@FirmaImagen,[FirmaTipo]=@FirmaTipo,[Firmante]=@Firmante,[InstitucionJson]=@InstitucionJson,[Numero]=@Numero,[SolicitudId]=@SolicitudId,[Tipo]=@Tipo,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThCertificado_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThCertificado] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThContrato_Insertar @EmpleadoId int,@Estado nvarchar(30),@Fin date,@Inicio date,@Numero nvarchar(50),@Objeto nvarchar(1000),@Tipo nvarchar(30)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThContrato] ([EmpleadoId],[Estado],[Fin],[Inicio],[Numero],[Objeto],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@EmpleadoId,@Estado,@Fin,@Inicio,@Numero,@Objeto,@Tipo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThContrato_Actualizar @Id int,@EmpleadoId int,@Estado nvarchar(30),@Fin date,@Inicio date,@Numero nvarchar(50),@Objeto nvarchar(1000),@Tipo nvarchar(30),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThContrato] SET [EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fin]=@Fin,[Inicio]=@Inicio,[Numero]=@Numero,[Objeto]=@Objeto,[Tipo]=@Tipo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThContrato_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThContrato] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThDocumento_Insertar @CandidatoId int,@Categoria nvarchar(40),@ClaveArchivo nvarchar(80),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Longitud bigint,@NombreOriginal nvarchar(180),@Revision nvarchar(500),@Sha256 nvarchar(64),@SubidoPorId int,@TipoContenido nvarchar(100),@Titulo nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThDocumento] ([CandidatoId],[Categoria],[ClaveArchivo],[EmpleadoId],[Estado],[Fecha],[Longitud],[NombreOriginal],[Revision],[Sha256],[SubidoPorId],[TipoContenido],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@CandidatoId,@Categoria,@ClaveArchivo,@EmpleadoId,@Estado,@Fecha,@Longitud,@NombreOriginal,@Revision,@Sha256,@SubidoPorId,@TipoContenido,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThDocumento_Actualizar @Id int,@CandidatoId int,@Categoria nvarchar(40),@ClaveArchivo nvarchar(80),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Longitud bigint,@NombreOriginal nvarchar(180),@Revision nvarchar(500),@Sha256 nvarchar(64),@SubidoPorId int,@TipoContenido nvarchar(100),@Titulo nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThDocumento] SET [CandidatoId]=@CandidatoId,[Categoria]=@Categoria,[ClaveArchivo]=@ClaveArchivo,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Longitud]=@Longitud,[NombreOriginal]=@NombreOriginal,[Revision]=@Revision,[Sha256]=@Sha256,[SubidoPorId]=@SubidoPorId,[TipoContenido]=@TipoContenido,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThDocumento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThDocumento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEleccion_Insertar @Descripcion nvarchar(1000),@Estado nvarchar(30),@Fin date,@Inicio date,@PermitirAutovoto bit,@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThEleccion] ([Descripcion],[Estado],[Fin],[Inicio],[PermitirAutovoto],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Descripcion,@Estado,@Fin,@Inicio,@PermitirAutovoto,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEleccion_Actualizar @Id int,@Descripcion nvarchar(1000),@Estado nvarchar(30),@Fin date,@Inicio date,@PermitirAutovoto bit,@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThEleccion] SET [Descripcion]=@Descripcion,[Estado]=@Estado,[Fin]=@Fin,[Inicio]=@Inicio,[PermitirAutovoto]=@PermitirAutovoto,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEleccion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEleccion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEmpleado_Insertar @Activo bit,@Apellidos nvarchar(80),@CargoId int,@DependenciaId int,@Direccion nvarchar(200),@Email nvarchar(150),@FechaIngreso date,@FechaNacimiento date,@FechaRegistro datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Nombres nvarchar(80),@NumeroIdentificacion nvarchar(30),@Telefono nvarchar(30),@TipoIdentificacionId int,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThEmpleado] ([Activo],[Apellidos],[CargoId],[DependenciaId],[Direccion],[Email],[FechaIngreso],[FechaNacimiento],[FechaRegistro],[FirmaImagen],[FirmaTipo],[Nombres],[NumeroIdentificacion],[Telefono],[TipoIdentificacionId],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Apellidos,@CargoId,@DependenciaId,@Direccion,@Email,@FechaIngreso,@FechaNacimiento,@FechaRegistro,@FirmaImagen,@FirmaTipo,@Nombres,@NumeroIdentificacion,@Telefono,@TipoIdentificacionId,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEmpleado_Actualizar @Id int,@Activo bit,@Apellidos nvarchar(80),@CargoId int,@DependenciaId int,@Direccion nvarchar(200),@Email nvarchar(150),@FechaIngreso date,@FechaNacimiento date,@FechaRegistro datetimeoffset,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@Nombres nvarchar(80),@NumeroIdentificacion nvarchar(30),@Telefono nvarchar(30),@TipoIdentificacionId int,@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThEmpleado] SET [Activo]=@Activo,[Apellidos]=@Apellidos,[CargoId]=@CargoId,[DependenciaId]=@DependenciaId,[Direccion]=@Direccion,[Email]=@Email,[FechaIngreso]=@FechaIngreso,[FechaNacimiento]=@FechaNacimiento,[FechaRegistro]=@FechaRegistro,[FirmaImagen]=@FirmaImagen,[FirmaTipo]=@FirmaTipo,[Nombres]=@Nombres,[NumeroIdentificacion]=@NumeroIdentificacion,[Telefono]=@Telefono,[TipoIdentificacionId]=@TipoIdentificacionId,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEmpleado_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEmpleado] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvaluacion_Insertar @Descripcion nvarchar(1500),@Estado nvarchar(30),@Fin date,@Inicio date,@Tipo nvarchar(30),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThEvaluacion] ([Descripcion],[Estado],[Fin],[Inicio],[Tipo],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Descripcion,@Estado,@Fin,@Inicio,@Tipo,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvaluacion_Actualizar @Id int,@Descripcion nvarchar(1500),@Estado nvarchar(30),@Fin date,@Inicio date,@Tipo nvarchar(30),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThEvaluacion] SET [Descripcion]=@Descripcion,[Estado]=@Estado,[Fin]=@Fin,[Inicio]=@Inicio,[Tipo]=@Tipo,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThEvaluacion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThEvaluacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThImportacion_Insertar @Id uniqueidentifier,@Confirmada bit,@DatosJson nvarchar(max),@Fecha datetimeoffset,@Filas int,@NombreArchivo nvarchar(180),@Sha256 nvarchar(64),@Tipo nvarchar(30),@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThImportacion] ([Id],[Confirmada],[DatosJson],[Fecha],[Filas],[NombreArchivo],[Sha256],[Tipo],[UsuarioId]) OUTPUT INSERTED.[Version] VALUES (@Id,@Confirmada,@DatosJson,@Fecha,@Filas,@NombreArchivo,@Sha256,@Tipo,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThImportacion_Actualizar @Id uniqueidentifier,@Confirmada bit,@DatosJson nvarchar(max),@Fecha datetimeoffset,@Filas int,@NombreArchivo nvarchar(180),@Sha256 nvarchar(64),@Tipo nvarchar(30),@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThImportacion] SET [Confirmada]=@Confirmada,[DatosJson]=@DatosJson,[Fecha]=@Fecha,[Filas]=@Filas,[NombreArchivo]=@NombreArchivo,[Sha256]=@Sha256,[Tipo]=@Tipo,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThImportacion_Eliminar @Id uniqueidentifier,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThImportacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMotivoAusencia_Insertar @Activo bit,@Codigo nvarchar(30),@Nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThMotivoAusencia] ([Activo],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@Codigo,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMotivoAusencia_Actualizar @Id int,@Activo bit,@Codigo nvarchar(30),@Nombre nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThMotivoAusencia] SET [Activo]=@Activo,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMotivoAusencia_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThMotivoAusencia] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThMovimientoCandidato_Insertar @CandidatoId int,@Comentario nvarchar(1000),@EtapaAnterior nvarchar(30),@EtapaNueva nvarchar(30),@Fecha datetimeoffset,@UsuarioId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThMovimientoCandidato] ([CandidatoId],[Comentario],[EtapaAnterior],[EtapaNueva],[Fecha],[UsuarioId]) OUTPUT INSERTED.[Id] VALUES (@CandidatoId,@Comentario,@EtapaAnterior,@EtapaNueva,@Fecha,@UsuarioId);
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
 INSERT dbo.[ThParametros] ([DiasContratos],[DiasCumpleanos]) OUTPUT INSERTED.[Id] VALUES (@DiasContratos,@DiasCumpleanos);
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
 INSERT dbo.[ThPasoInduccion] ([Contenido],[Orden],[Pregunta],[RecursoUrl],[RespuestaHash],[RutaId],[Titulo]) OUTPUT INSERTED.[Id] VALUES (@Contenido,@Orden,@Pregunta,@RecursoUrl,@RespuestaHash,@RutaId,@Titulo);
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
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPostulacion_Insertar @EleccionId int,@EmpleadoId int,@Presentacion nvarchar(500)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThPostulacion] ([EleccionId],[EmpleadoId],[Presentacion]) OUTPUT INSERTED.[Id] VALUES (@EleccionId,@EmpleadoId,@Presentacion);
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
 INSERT dbo.[ThPregunta] ([EvaluacionId],[Orden],[Texto]) OUTPUT INSERTED.[Id] VALUES (@EvaluacionId,@Orden,@Texto);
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
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPrestamo_Insertar @Cuotas int,@EmpleadoId int,@Entidad nvarchar(150),@Estado nvarchar(30),@Fecha datetimeoffset,@InicioDescuento date,@MontoTotal decimal(16,2),@Observaciones nvarchar(1000),@Referencia nvarchar(80),@RegistradoPorId int,@Tipo nvarchar(30),@ValorCuota decimal(16,2)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThPrestamo] ([Cuotas],[EmpleadoId],[Entidad],[Estado],[Fecha],[InicioDescuento],[MontoTotal],[Observaciones],[Referencia],[RegistradoPorId],[Tipo],[ValorCuota]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Cuotas,@EmpleadoId,@Entidad,@Estado,@Fecha,@InicioDescuento,@MontoTotal,@Observaciones,@Referencia,@RegistradoPorId,@Tipo,@ValorCuota);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPrestamo_Actualizar @Id int,@Cuotas int,@EmpleadoId int,@Entidad nvarchar(150),@Estado nvarchar(30),@Fecha datetimeoffset,@InicioDescuento date,@MontoTotal decimal(16,2),@Observaciones nvarchar(1000),@Referencia nvarchar(80),@RegistradoPorId int,@Tipo nvarchar(30),@ValorCuota decimal(16,2),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThPrestamo] SET [Cuotas]=@Cuotas,[EmpleadoId]=@EmpleadoId,[Entidad]=@Entidad,[Estado]=@Estado,[Fecha]=@Fecha,[InicioDescuento]=@InicioDescuento,[MontoTotal]=@MontoTotal,[Observaciones]=@Observaciones,[Referencia]=@Referencia,[RegistradoPorId]=@RegistradoPorId,[Tipo]=@Tipo,[ValorCuota]=@ValorCuota OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThPrestamo_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThPrestamo] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThProgresoInduccion_Insertar @AsignacionId int,@Fecha datetimeoffset,@PasoId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThProgresoInduccion] ([AsignacionId],[Fecha],[PasoId]) OUTPUT INSERTED.[Id] VALUES (@AsignacionId,@Fecha,@PasoId);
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
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRespuestaEvaluacion_Insertar @AsignacionId int,@PreguntaId int,@Puntaje int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThRespuestaEvaluacion] ([AsignacionId],[PreguntaId],[Puntaje]) OUTPUT INSERTED.[Id] VALUES (@AsignacionId,@PreguntaId,@Puntaje);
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
 INSERT dbo.[ThRutaInduccion] ([Activa],[Descripcion],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Descripcion,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRutaInduccion_Actualizar @Id int,@Activa bit,@Descripcion nvarchar(1500),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThRutaInduccion] SET [Activa]=@Activa,[Descripcion]=@Descripcion,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThRutaInduccion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThRutaInduccion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSolicitudDocumento_Insertar @Detalle nvarchar(500),@DocumentoId int,@EmpleadoId int,@Estado nvarchar(20),@Fecha datetimeoffset,@Respuesta nvarchar(500),@Tipo nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThSolicitudDocumento] ([Detalle],[DocumentoId],[EmpleadoId],[Estado],[Fecha],[Respuesta],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Detalle,@DocumentoId,@EmpleadoId,@Estado,@Fecha,@Respuesta,@Tipo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSolicitudDocumento_Actualizar @Id int,@Detalle nvarchar(500),@DocumentoId int,@EmpleadoId int,@Estado nvarchar(20),@Fecha datetimeoffset,@Respuesta nvarchar(500),@Tipo nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThSolicitudDocumento] SET [Detalle]=@Detalle,[DocumentoId]=@DocumentoId,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Respuesta]=@Respuesta,[Tipo]=@Tipo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThSolicitudDocumento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThSolicitudDocumento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Insertar @Anulado bit,@DescansoMinutos int,@EmpleadoId int,@Fin datetimeoffset,@Inicio datetimeoffset,@Nota nvarchar(300),@Tipo nvarchar(40)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThTurno] ([Anulado],[DescansoMinutos],[EmpleadoId],[Fin],[Inicio],[Nota],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Anulado,@DescansoMinutos,@EmpleadoId,@Fin,@Inicio,@Nota,@Tipo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Actualizar @Id int,@Anulado bit,@DescansoMinutos int,@EmpleadoId int,@Fin datetimeoffset,@Inicio datetimeoffset,@Nota nvarchar(300),@Tipo nvarchar(40),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThTurno] SET [Anulado]=@Anulado,[DescansoMinutos]=@DescansoMinutos,[EmpleadoId]=@EmpleadoId,[Fin]=@Fin,[Inicio]=@Inicio,[Nota]=@Nota,[Tipo]=@Tipo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThTurno_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThTurno] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacacion_Insertar @CausacionFin date,@CausacionInicio date,@DiasHabiles decimal(6,2),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Fin date,@Inicio date,@Observaciones nvarchar(1000),@RegistradoPorId int,@Reintegro date
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThVacacion] ([CausacionFin],[CausacionInicio],[DiasHabiles],[EmpleadoId],[Estado],[Fecha],[Fin],[Inicio],[Observaciones],[RegistradoPorId],[Reintegro]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@CausacionFin,@CausacionInicio,@DiasHabiles,@EmpleadoId,@Estado,@Fecha,@Fin,@Inicio,@Observaciones,@RegistradoPorId,@Reintegro);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacacion_Actualizar @Id int,@CausacionFin date,@CausacionInicio date,@DiasHabiles decimal(6,2),@EmpleadoId int,@Estado nvarchar(30),@Fecha datetimeoffset,@Fin date,@Inicio date,@Observaciones nvarchar(1000),@RegistradoPorId int,@Reintegro date,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThVacacion] SET [CausacionFin]=@CausacionFin,[CausacionInicio]=@CausacionInicio,[DiasHabiles]=@DiasHabiles,[EmpleadoId]=@EmpleadoId,[Estado]=@Estado,[Fecha]=@Fecha,[Fin]=@Fin,[Inicio]=@Inicio,[Observaciones]=@Observaciones,[RegistradoPorId]=@RegistradoPorId,[Reintegro]=@Reintegro OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacacion_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVacacion] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacante_Insertar @Abierta bit,@Apertura date,@CargoId int,@Cierre date,@Descripcion nvarchar(3000),@Titulo nvarchar(150)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThVacante] ([Abierta],[Apertura],[CargoId],[Cierre],[Descripcion],[Titulo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Abierta,@Apertura,@CargoId,@Cierre,@Descripcion,@Titulo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacante_Actualizar @Id int,@Abierta bit,@Apertura date,@CargoId int,@Cierre date,@Descripcion nvarchar(3000),@Titulo nvarchar(150),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThVacante] SET [Abierta]=@Abierta,[Apertura]=@Apertura,[CargoId]=@CargoId,[Cierre]=@Cierre,[Descripcion]=@Descripcion,[Titulo]=@Titulo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVacante_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVacante] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVencimiento_Insertar @Activo bit,@DiasAnticipacion int,@EmpleadoId int,@FechaVencimiento date,@Nombre nvarchar(150),@Observacion nvarchar(1000),@Tipo nvarchar(30)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThVencimiento] ([Activo],[DiasAnticipacion],[EmpleadoId],[FechaVencimiento],[Nombre],[Observacion],[Tipo]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@DiasAnticipacion,@EmpleadoId,@FechaVencimiento,@Nombre,@Observacion,@Tipo);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVencimiento_Actualizar @Id int,@Activo bit,@DiasAnticipacion int,@EmpleadoId int,@FechaVencimiento date,@Nombre nvarchar(150),@Observacion nvarchar(1000),@Tipo nvarchar(30),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[ThVencimiento] SET [Activo]=@Activo,[DiasAnticipacion]=@DiasAnticipacion,[EmpleadoId]=@EmpleadoId,[FechaVencimiento]=@FechaVencimiento,[Nombre]=@Nombre,[Observacion]=@Observacion,[Tipo]=@Tipo OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVencimiento_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[ThVencimiento] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ThVoto_Insertar @CandidatoId int,@EleccionId int,@Fecha datetimeoffset,@VotanteId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[ThVoto] ([CandidatoId],[EleccionId],[Fecha],[VotanteId]) OUTPUT INSERTED.[Id] VALUES (@CandidatoId,@EleccionId,@Fecha,@VotanteId);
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
 INSERT dbo.[TiposIdentificacion] ([codigo],[estado],[nombre]) OUTPUT INSERTED.[idTipoIdentificacion] VALUES (@codigo,@estado,@nombre);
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
 INSERT dbo.[TkAdjunto] ([AutorId],[Bytes],[Clave],[Fecha],[Interno],[Nombre],[Sha256],[TicketId],[Tipo]) OUTPUT INSERTED.[Id] VALUES (@AutorId,@Bytes,@Clave,@Fecha,@Interno,@Nombre,@Sha256,@TicketId,@Tipo);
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
 INSERT dbo.[TkAgente] ([Activo],[AreaId],[Coordina],[UsuarioId]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activo,@AreaId,@Coordina,@UsuarioId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAgente_Actualizar @Id int,@Activo bit,@AreaId int,@Coordina bit,@UsuarioId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkAgente] SET [Activo]=@Activo,[AreaId]=@AreaId,[Coordina]=@Coordina,[UsuarioId]=@UsuarioId OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkAgente_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkAgente] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkArea_Insertar @Activa bit,@Codigo nvarchar(30),@Nombre nvarchar(100)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkArea] ([Activa],[Codigo],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Codigo,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkArea_Actualizar @Id int,@Activa bit,@Codigo nvarchar(30),@Nombre nvarchar(100),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkArea] SET [Activa]=@Activa,[Codigo]=@Codigo,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkArea_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkArea] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkCategoria_Insertar @Activa bit,@AreaId int,@Ayuda nvarchar(500),@Nombre nvarchar(120)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkCategoria] ([Activa],[AreaId],[Ayuda],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@AreaId,@Ayuda,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkCategoria_Actualizar @Id int,@Activa bit,@AreaId_Original int,@Ayuda nvarchar(500),@Nombre nvarchar(120),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkCategoria] SET [Activa]=@Activa,[Ayuda]=@Ayuda,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkCategoria_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkCategoria] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkEvento_Insertar @AutorId int,@Detalle nvarchar(500),@Fecha datetimeoffset,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkEvento] ([AutorId],[Detalle],[Fecha],[TicketId]) OUTPUT INSERTED.[Id] VALUES (@AutorId,@Detalle,@Fecha,@TicketId);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkEvento_Actualizar @Id int,@AutorId int,@Detalle nvarchar(500),@Fecha datetimeoffset,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkEvento] SET [AutorId]=@AutorId,[Detalle]=@Detalle,[Fecha]=@Fecha,[TicketId]=@TicketId WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkEvento_Eliminar @Id int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkEvento] WHERE [Id]=@Id; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkMensaje_Insertar @AutorId int,@Cuerpo nvarchar(max),@Fecha datetimeoffset,@Interno bit,@TicketId int
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkMensaje] ([AutorId],[Cuerpo],[Fecha],[Interno],[TicketId]) OUTPUT INSERTED.[Id] VALUES (@AutorId,@Cuerpo,@Fecha,@Interno,@TicketId);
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
 INSERT dbo.[TkPoliticaRol] ([RolId],[AdministradorGlobal],[Configurado],[RevisarMigracion]) OUTPUT INSERTED.[Version] VALUES (@RolId,@AdministradorGlobal,@Configurado,@RevisarMigracion);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPoliticaRol_Actualizar @RolId int,@AdministradorGlobal bit,@Configurado bit,@RevisarMigracion bit,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkPoliticaRol] SET [AdministradorGlobal]=@AdministradorGlobal,[Configurado]=@Configurado,[RevisarMigracion]=@RevisarMigracion OUTPUT INSERTED.[Version] WHERE [RolId]=@RolId AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPoliticaRol_Eliminar @RolId int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkPoliticaRol] WHERE [RolId]=@RolId AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPrioridad_Insertar @Activa bit,@Nivel int,@Nombre nvarchar(30)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkPrioridad] ([Activa],[Nivel],[Nombre]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Activa,@Nivel,@Nombre);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPrioridad_Actualizar @Id int,@Activa bit,@Nivel int,@Nombre nvarchar(30),@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkPrioridad] SET [Activa]=@Activa,[Nivel]=@Nivel,[Nombre]=@Nombre OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkPrioridad_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkPrioridad] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkRolArea_Insertar @AreaId int,@Cancelar bit,@Exportar bit,@Perfil nvarchar(30),@PuedeAsignar bit,@PuedeCrear bit,@PuedeTransferir bit,@RolId int,@VerIndicadores bit,@VerInternos bit
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkRolArea] ([AreaId],[Cancelar],[Exportar],[Perfil],[PuedeAsignar],[PuedeCrear],[PuedeTransferir],[RolId],[VerIndicadores],[VerInternos]) OUTPUT INSERTED.[Id] VALUES (@AreaId,@Cancelar,@Exportar,@Perfil,@PuedeAsignar,@PuedeCrear,@PuedeTransferir,@RolId,@VerIndicadores,@VerInternos);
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
 INSERT dbo.[TkSla] ([AreaId],[PrioridadId],[ResolucionHoras],[RespuestaHoras]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@AreaId,@PrioridadId,@ResolucionHoras,@RespuestaHoras);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkSla_Actualizar @Id int,@AreaId int,@PrioridadId int,@ResolucionHoras int,@RespuestaHoras int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkSla] SET [AreaId]=@AreaId,[PrioridadId]=@PrioridadId,[ResolucionHoras]=@ResolucionHoras,[RespuestaHoras]=@RespuestaHoras OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkSla_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkSla] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTicket_Insertar @Actualizado datetimeoffset,@AreaId int,@AsignadoId int,@Calificacion int,@CategoriaId int,@Cerrado datetimeoffset,@ComentarioCalificacion nvarchar(1000),@Creado datetimeoffset,@DependenciaId int,@Descripcion nvarchar(max),@Estado nvarchar(30),@PrimeraRespuesta datetimeoffset,@PrioridadId int,@Reaperturas int,@ReferenciaActivo nvarchar(80),@Resuelto datetimeoffset,@SedeId int,@SolicitanteId int,@Titulo nvarchar(180),@VenceResolucion datetimeoffset,@VenceRespuesta datetimeoffset
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[TkTicket] ([Actualizado],[AreaId],[AsignadoId],[Calificacion],[CategoriaId],[Cerrado],[ComentarioCalificacion],[Creado],[DependenciaId],[Descripcion],[Estado],[PrimeraRespuesta],[PrioridadId],[Reaperturas],[ReferenciaActivo],[Resuelto],[SedeId],[SolicitanteId],[Titulo],[VenceResolucion],[VenceRespuesta]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@Actualizado,@AreaId,@AsignadoId,@Calificacion,@CategoriaId,@Cerrado,@ComentarioCalificacion,@Creado,@DependenciaId,@Descripcion,@Estado,@PrimeraRespuesta,@PrioridadId,@Reaperturas,@ReferenciaActivo,@Resuelto,@SedeId,@SolicitanteId,@Titulo,@VenceResolucion,@VenceRespuesta);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTicket_Actualizar @Id int,@Actualizado datetimeoffset,@AreaId int,@AsignadoId int,@Calificacion int,@CategoriaId int,@Cerrado datetimeoffset,@ComentarioCalificacion nvarchar(1000),@Creado datetimeoffset,@DependenciaId int,@Descripcion nvarchar(max),@Estado nvarchar(30),@PrimeraRespuesta datetimeoffset,@PrioridadId int,@Reaperturas int,@ReferenciaActivo nvarchar(80),@Resuelto datetimeoffset,@SedeId int,@SolicitanteId int,@Titulo nvarchar(180),@VenceResolucion datetimeoffset,@VenceRespuesta datetimeoffset,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[TkTicket] SET [Actualizado]=@Actualizado,[AreaId]=@AreaId,[AsignadoId]=@AsignadoId,[Calificacion]=@Calificacion,[CategoriaId]=@CategoriaId,[Cerrado]=@Cerrado,[ComentarioCalificacion]=@ComentarioCalificacion,[Creado]=@Creado,[DependenciaId]=@DependenciaId,[Descripcion]=@Descripcion,[Estado]=@Estado,[PrimeraRespuesta]=@PrimeraRespuesta,[PrioridadId]=@PrioridadId,[Reaperturas]=@Reaperturas,[ReferenciaActivo]=@ReferenciaActivo,[Resuelto]=@Resuelto,[SedeId]=@SedeId,[SolicitanteId]=@SolicitanteId,[Titulo]=@Titulo,[VenceResolucion]=@VenceResolucion,[VenceRespuesta]=@VenceRespuesta OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_TkTicket_Eliminar @Id int,@Version_Original binary(8)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DELETE dbo.[TkTicket] WHERE [Id]=@Id AND [Version]=@Version_Original; SELECT @@ROWCOUNT AS Filas;
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Usuarios_Insertar @DebeCambiarClave bit,@FirmaImagen varbinary(max),@FirmaTipo nvarchar(30),@estado bit,@fechaRegistro datetimeoffset,@idRol int,@idTipoIdentificacion int,@nombre nvarchar(100),@numeroIdentificacion nvarchar(30),@pass nvarchar(100),@usuario nvarchar(50)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[Usuarios] ([DebeCambiarClave],[FirmaImagen],[FirmaTipo],[estado],[fechaRegistro],[idRol],[idTipoIdentificacion],[nombre],[numeroIdentificacion],[pass],[usuario]) OUTPUT INSERTED.[idCliente] VALUES (@DebeCambiarClave,@FirmaImagen,@FirmaTipo,@estado,@fechaRegistro,@idRol,@idTipoIdentificacion,@nombre,@numeroIdentificacion,@pass,@usuario);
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
