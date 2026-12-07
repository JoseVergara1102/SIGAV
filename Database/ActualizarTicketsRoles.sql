-- Ejecutar después de ActualizarTickets.sql, dentro de la misma transacción.
IF OBJECT_ID(N'dbo.TkPoliticaRol',N'U') IS NULL
 CREATE TABLE dbo.TkPoliticaRol(RolId int NOT NULL PRIMARY KEY REFERENCES dbo.Roles(idRol),AdministradorGlobal bit NOT NULL,RevisarMigracion bit NOT NULL,Configurado bit NOT NULL,Version rowversion NOT NULL);
IF OBJECT_ID(N'dbo.TkRolArea',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TkRolArea(Id int IDENTITY PRIMARY KEY,RolId int NOT NULL REFERENCES dbo.Roles(idRol),AreaId int NOT NULL REFERENCES dbo.TkArea(Id),Perfil nvarchar(30) NOT NULL,PuedeCrear bit NOT NULL,PuedeAsignar bit NOT NULL,PuedeTransferir bit NOT NULL,VerInternos bit NOT NULL,VerIndicadores bit NOT NULL,Exportar bit NOT NULL,Cancelar bit NOT NULL,CONSTRAINT UQ_TkRolArea UNIQUE(RolId,AreaId),CONSTRAINT CK_TkRolArea_Perfil CHECK(Perfil IN(N'Sin acceso',N'Solicitante',N'Consulta de área',N'Agente',N'Administrador de área')));
END;
IF NOT EXISTS(SELECT 1 FROM dbo.TkVersionEsquema WHERE Version=N'TK-ROLES-2026-01')
BEGIN
 INSERT dbo.TkPoliticaRol(RolId,AdministradorGlobal,RevisarMigracion,Configurado)
 SELECT r.idRol,CASE WHEN EXISTS(SELECT 1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId WHERE p.RolId=r.idRol AND m.Codigo=N'tk.global' AND p.Consultar=1) THEN 1 ELSE 0 END,
 CASE WHEN EXISTS(SELECT 1 FROM dbo.TkAgente a JOIN dbo.Usuarios u ON u.idCliente=a.UsuarioId WHERE u.idRol=r.idRol AND a.Activo=1) THEN 1 ELSE 0 END,0 FROM dbo.Roles r
 WHERE NOT EXISTS(SELECT 1 FROM dbo.TkPoliticaRol x WHERE x.RolId=r.idRol);
 INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar)
 SELECT r.idRol,a.Id,N'Solicitante',p.Crear,0,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.TkArea a
 JOIN dbo.NavModulos m ON m.Codigo=N'tk.mis' JOIN dbo.NavPermisos p ON p.ModuloId=m.Id AND p.RolId=r.idRol AND p.Consultar=1
 WHERE NOT EXISTS(SELECT 1 FROM dbo.TkRolArea x WHERE x.RolId=r.idRol AND x.AreaId=a.Id);
 -- Nunca unir áreas de funcionarios con un mismo rol: solo conservar un alcance compartido por TODOS sus usuarios activos.
 UPDATE x SET Perfil=CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.Usuarios u WHERE u.idRol=x.RolId AND u.estado=1 AND NOT EXISTS(SELECT 1 FROM dbo.TkAgente ag WHERE ag.UsuarioId=u.idCliente AND ag.AreaId=x.AreaId AND ag.Activo=1 AND ag.Coordina=1)) THEN N'Administrador de área' ELSE N'Agente' END,
 PuedeAsignar=CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.Usuarios u WHERE u.idRol=x.RolId AND u.estado=1 AND NOT EXISTS(SELECT 1 FROM dbo.TkAgente ag WHERE ag.UsuarioId=u.idCliente AND ag.AreaId=x.AreaId AND ag.Activo=1 AND ag.Coordina=1)) THEN 1 ELSE 0 END,VerInternos=1,VerIndicadores=1,Exportar=1,Cancelar=1
 FROM dbo.TkRolArea x WHERE EXISTS(SELECT 1 FROM dbo.Usuarios u WHERE u.idRol=x.RolId AND u.estado=1)
 AND NOT EXISTS(SELECT 1 FROM dbo.Usuarios u WHERE u.idRol=x.RolId AND u.estado=1 AND NOT EXISTS(SELECT 1 FROM dbo.TkAgente ag WHERE ag.UsuarioId=u.idCliente AND ag.AreaId=x.AreaId AND ag.Activo=1));
 INSERT dbo.TkVersionEsquema VALUES(N'TK-ROLES-2026-01',SYSDATETIMEOFFSET());
END;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'cfg.ticketroles')
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 SELECT N'cfg.ticketroles',N'Accesos de tickets por rol',N'Define perfiles, áreas de atención y operaciones autorizadas para cada rol.',Id,N'lock-keyhole',55,N'Configuracion',N'AccesosTickets',N'Index',1,1,1 FROM dbo.NavModulos WHERE Codigo=N'cfg.nav.servicio';
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,0,1,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE r.nombre=N'Administrador' AND m.Codigo=N'cfg.ticketroles' AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
