-- Entrada «Formatos de Calidad y SST» en el menú de Calidad.
-- Se instala después de FormatosSistemas.sql e IndicadoresCalidad.sql. Se puede ejecutar más de una vez: no cambia permisos existentes.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.usp_Af_FormatoAcceso',N'P') IS NULL OR OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_Af_FormatoAcceso')) NOT LIKE N'%cal.formatos%' THROW 51700,N'Instala antes FormatosSistemas.sql.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'cal.tablero') THROW 51700,N'Instala antes IndicadoresCalidad.sql.',1;
BEGIN TRAN;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'cal.formatos')
BEGIN
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
 SELECT N'cal.formatos',N'Formatos de Calidad y SST',N'Formatos institucionales de calidad y de seguridad y salud en el trabajo: diligenciar, imprimir y conservar.',N'file-text',Id,7,1,1,1,N'TalentoHumano',N'Formatos',N'Calidad' FROM dbo.NavModulos WHERE Codigo=N'cal';
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,1,1,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,CASE WHEN r.nombre=N'SG-SST' THEN 0 ELSE 1 END,CASE WHEN r.nombre=N'SG-SST' THEN 0 ELSE 1 END,1,1
 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE m.Codigo=N'cal.formatos' AND r.nombre IN(N'Administrador',N'Calidad',N'SG-SST');
END;
COMMIT;
GO
