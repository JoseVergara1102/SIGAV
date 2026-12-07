SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.AfGestionInformacion',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AfGestionInformacion(
  Id int IDENTITY PRIMARY KEY,Proceso nvarchar(30) NOT NULL,Estado nvarchar(30) NOT NULL,
  Titulo nvarchar(200) NOT NULL,Responsable nvarchar(150) NOT NULL,Unidad nvarchar(150) NOT NULL,Solicitante nvarchar(150) NOT NULL,Descripcion nvarchar(3000) NOT NULL,
  Fecha date NOT NULL,Limite date NOT NULL,ProximaFecha date NULL,EquipoId int NULL,DatosJson nvarchar(max) NOT NULL,Resultado nvarchar(4000) NULL,
  Registrado datetimeoffset NOT NULL,Actualizado datetimeoffset NOT NULL,Cierre datetimeoffset NULL,Ejecutada date NULL,
  UsuarioId int NOT NULL,CerradoPorId int NULL,Version rowversion NOT NULL,
  CONSTRAINT FK_AfGi_Equipo FOREIGN KEY(EquipoId) REFERENCES dbo.AfEquipo(Id),
  CONSTRAINT FK_AfGi_Usuario FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(idCliente),
  CONSTRAINT FK_AfGi_Cierre FOREIGN KEY(CerradoPorId) REFERENCES dbo.Usuarios(idCliente),
  CONSTRAINT CK_AfGestionInformacion_Fechas CHECK(Limite>=Fecha AND (ProximaFecha IS NULL OR ProximaFecha>Limite)),
  CONSTRAINT CK_AfGi_Proceso CHECK(Proceso IN(N'Planeacion',N'Respaldos',N'Formacion',N'HardwareSoftware',N'Plataformas',N'Innovacion',N'Seguridad',N'Mejora')),
  CONSTRAINT CK_AfGi_Estado CHECK(Estado IN(N'Programado',N'EnCurso',N'Finalizado',N'Anulado')),
  CONSTRAINT CK_AfGi_Json CHECK(ISJSON(DatosJson)=1)
 );
 CREATE INDEX IX_AfGestionInformacion_Proceso_Estado_Limite ON dbo.AfGestionInformacion(Proceso,Estado,Limite);
 CREATE INDEX IX_AfGestionInformacion_EquipoId ON dbo.AfGestionInformacion(EquipoId);
 CREATE INDEX IX_AfGestionInformacion_UsuarioId ON dbo.AfGestionInformacion(UsuarioId);
 CREATE INDEX IX_AfGestionInformacion_CerradoPorId ON dbo.AfGestionInformacion(CerradoPorId);
END;
IF OBJECT_ID(N'dbo.AfSeguimientoGi',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AfSeguimientoGi(Id int IDENTITY PRIMARY KEY,GestionId int NOT NULL,Accion nvarchar(60) NOT NULL,Nota nvarchar(4000) NOT NULL,DatosJson nvarchar(max) NOT NULL,Fecha datetimeoffset NOT NULL,UsuarioId int NOT NULL,
  CONSTRAINT FK_AfSegGi_Gestion FOREIGN KEY(GestionId) REFERENCES dbo.AfGestionInformacion(Id),
  CONSTRAINT FK_AfSegGi_Usuario FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(idCliente),CONSTRAINT CK_AfSegGi_Json CHECK(ISJSON(DatosJson)=1));
 CREATE INDEX IX_AfSeguimientoGi_GestionId ON dbo.AfSeguimientoGi(GestionId);
 CREATE INDEX IX_AfSeguimientoGi_UsuarioId ON dbo.AfSeguimientoGi(UsuarioId);
END;
IF OBJECT_ID(N'dbo.AfEvidenciaGi',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AfEvidenciaGi(Id int IDENTITY PRIMARY KEY,GestionId int NOT NULL,Nombre nvarchar(180) NOT NULL,Clave nvarchar(80) NOT NULL,TipoContenido nvarchar(100) NOT NULL,Sha256 nvarchar(64) NOT NULL,Longitud bigint NOT NULL,Fecha datetimeoffset NOT NULL,UsuarioId int NOT NULL,
  CONSTRAINT FK_AfEviGi_Gestion FOREIGN KEY(GestionId) REFERENCES dbo.AfGestionInformacion(Id),
  CONSTRAINT FK_AfEviGi_Usuario FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(idCliente));
 CREATE INDEX IX_AfEvidenciaGi_GestionId ON dbo.AfEvidenciaGi(GestionId);
 CREATE INDEX IX_AfEvidenciaGi_UsuarioId ON dbo.AfEvidenciaGi(UsuarioId);
END;
DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'af.sistemas');
IF @Padre IS NULL THROW 50001,N'Inicializa primero Activo Fijo / Sistemas.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'af.sistemas.gestion')
 INSERT dbo.NavModulos(Codigo,Nombre,PadreId,Icono,Orden,Area,Controlador,Accion,Implementado,Activo,Visible)
 VALUES(N'af.sistemas.gestion',N'Gestión de la Información',@Padre,N'list-tree',5,N'ActivoFijo',N'GestionInformacion',N'Index',1,1,1);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,1,1,0,1,1,1,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
 WHERE r.nombre IN(N'Administrador',N'Sistemas') AND m.Codigo=N'af.sistemas.gestion'
 AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
