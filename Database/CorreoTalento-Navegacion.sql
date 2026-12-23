SET XACT_ABORT ON;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'cfg');
IF @Padre IS NULL THROW 51000,N'Inicializa Configuración antes de habilitar el correo de Talento Humano.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'cfg.correo-th')
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
 VALUES(N'cfg.correo-th',N'Correo de Talento Humano',N'Cuenta institucional para enviar certificados y cartas a los colaboradores.',N'mail',@Padre,145,1,1,1,N'Configuracion',N'CorreoTalento',N'Index');
DECLARE @Modulo int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'cfg.correo-th');
-- La administración de credenciales queda en Configuración, asignada inicialmente al Administrador.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,@Modulo,1,0,1,0,0,0,0,0 FROM dbo.Roles r WHERE r.nombre=N'Administrador'
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=@Modulo);
