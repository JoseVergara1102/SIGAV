SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.NavNotificacionesLeidas',N'U') IS NULL
 CREATE TABLE dbo.NavNotificacionesLeidas(
 UsuarioId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Clave char(64) NOT NULL,Fecha datetimeoffset NOT NULL,
 CONSTRAINT PK_NavNotificacionesLeidas PRIMARY KEY(UsuarioId,Clave));
UPDATE dbo.NavAvisos SET Activo=0 WHERE Titulo=N'Una plataforma para todos los procesos';
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_NavNotificacion_MarcarLeida @UsuarioId int,@Clave char(64)
AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.NavNotificacionesLeidas WITH(UPDLOCK,HOLDLOCK) WHERE UsuarioId=@UsuarioId AND Clave=@Clave)
 INSERT dbo.NavNotificacionesLeidas(UsuarioId,Clave,Fecha) VALUES(@UsuarioId,@Clave,SYSDATETIMEOFFSET());
 COMMIT;
END;');