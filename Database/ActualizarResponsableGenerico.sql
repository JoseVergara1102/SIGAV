SET XACT_ABORT ON;
-- Responsable que no es una persona (personal de turno). No crea fichas ni cuentas de colaboradores.
IF COL_LENGTH(N'dbo.AfEquipo',N'ResponsableGenerico') IS NULL ALTER TABLE dbo.AfEquipo ADD ResponsableGenerico nvarchar(80) NULL;
-- Opciones de responsable que se administran en Catálogos / Grupos responsables.
IF OBJECT_ID(N'dbo.AfGrupoResponsable',N'U') IS NULL
 CREATE TABLE dbo.AfGrupoResponsable(Id int NOT NULL IDENTITY CONSTRAINT PK_AfGrupoResponsable PRIMARY KEY,
 Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfGrupoResponsable_Especialidad DEFAULT N'Sistemas',Nombre nvarchar(80) NOT NULL,Activo bit NOT NULL,Version rowversion NOT NULL);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfGrupoResponsable') AND name=N'IX_AfGrupoResponsable_Especialidad_Nombre')
 EXEC(N'CREATE UNIQUE INDEX IX_AfGrupoResponsable_Especialidad_Nombre ON dbo.AfGrupoResponsable(Especialidad,Nombre);');
-- Solo en la primera instalación: lo que se edite o retire después se respeta.
EXEC(N'IF NOT EXISTS(SELECT 1 FROM dbo.AfGrupoResponsable)
 INSERT dbo.AfGrupoResponsable(Especialidad,Nombre,Activo)
 SELECT e.Especialidad,g.Nombre,1 FROM(VALUES(N''Sistemas''),(N''Mantenimiento''),(N''Biomedica''))e(Especialidad)
 CROSS JOIN(VALUES(N''AUXILIARES UCI''),(N''AUXILIARES ENFERMERÍA HOSPITALIZACIÓN''),(N''DOCTOR UCI''),(N''DOCTOR HOSPITALIZACIÓN''),(N''DOCTOR PEDIATRÍA''),(N''SISTEMAS''),(N''PORTERÍA''))g(Nombre);');
