SET XACT_ABORT ON;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th');
IF @Padre IS NULL THROW 51000,N'Inicializa Talento Humano antes de habilitar las comunicaciones.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'th.comunicaciones')
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
 VALUES(N'th.comunicaciones',N'Comunicaciones por correo',N'Nómina, vacaciones, contratos, bienvenida, formación, evaluaciones, SST, bienestar, comunicados, encuestas, datos y retiro.',N'mail',@Padre,155,1,1,1,N'TalentoHumano',N'Comunicaciones',N'Index');
DECLARE @Modulo int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th.comunicaciones');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,@Modulo,1,1,1,0,1,1,0,0 FROM dbo.Roles r WHERE r.nombre=N'Administrador'
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=@Modulo);
UPDATE dbo.NavModulos SET Descripcion=N'Cuenta institucional para comunicaciones, documentos, certificados y cartas de Talento Humano.' WHERE Codigo=N'cfg.correo-th';
