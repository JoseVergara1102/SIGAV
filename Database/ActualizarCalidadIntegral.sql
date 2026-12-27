SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.CalVinculos',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalVinculos(
 Id int IDENTITY PRIMARY KEY,RegistroId int NOT NULL,Fuente nvarchar(30) NOT NULL,OrigenId int NOT NULL,
 Justificacion nvarchar(500) NOT NULL,Usuario nvarchar(100) NOT NULL,Fecha datetimeoffset NOT NULL,
 Retirado bit NOT NULL,MotivoRetiro nvarchar(500) NULL,RetiradoPor nvarchar(100) NULL,RetiradoEn datetimeoffset NULL,Version rowversion NOT NULL,
 CONSTRAINT FK_CalVinculos_Registro FOREIGN KEY(RegistroId) REFERENCES dbo.CalRegistros(Id),
 CONSTRAINT CK_CalVinculos_Fuente CHECK(Fuente IN(N'ticket',N'equipo',N'mantenimiento',N'backup',N'colaborador',N'contrato',N'formacion',N'calidad')),
 CONSTRAINT CK_CalVinculos_Origen CHECK(OrigenId>0),
 CONSTRAINT CK_CalVinculos_Retiro CHECK((Retirado=0 AND MotivoRetiro IS NULL AND RetiradoPor IS NULL AND RetiradoEn IS NULL) OR (Retirado=1 AND LEN(MotivoRetiro)>0 AND RetiradoPor IS NOT NULL AND RetiradoEn IS NOT NULL)));
 CREATE UNIQUE INDEX IX_CalVinculos_RegistroId_Fuente_OrigenId ON dbo.CalVinculos(RegistroId,Fuente,OrigenId) WHERE Retirado=0;
END;
DECLARE @nav TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Orden int,Icono nvarchar(40));
INSERT @nav VALUES(N'cal.integracion',N'Control integrado',N'Integracion',181,N'chart-no-axes-combined'),(N'cal.agenda',N'Agenda de compromisos',N'Agenda',182,N'clock'),(N'cal.documentacion',N'Documentación y manual',N'Documentacion',195,N'folder');
INSERT dbo.NavModulos(Codigo,Nombre,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
SELECT n.Codigo,n.Nombre,n.Icono,(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'cal'),n.Orden,1,1,1,N'Calidad',n.Controlador,N'Index' FROM @nav n
WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,0,0,0,0,0,0,CASE WHEN n.Codigo=N'cal.documentacion' THEN 1 ELSE 0 END FROM dbo.Roles r CROSS JOIN @nav n JOIN dbo.NavModulos m ON m.Codigo=n.Codigo
WHERE (r.nombre=N'Administrador' OR n.Codigo=N'cal.documentacion' AND EXISTS(SELECT 1 FROM dbo.NavPermisos p JOIN dbo.NavModulos b ON b.Id=p.ModuloId WHERE p.RolId=r.idRol AND p.Consultar=1 AND b.Codigo LIKE N'cal.%'))
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);

IF COL_LENGTH(N'dbo.CalVinculos',N'Sincronizar') IS NULL
 ALTER TABLE dbo.CalVinculos ADD Sincronizar bit NOT NULL CONSTRAINT DF_CalVinculos_Sincronizar DEFAULT(0);
