SET XACT_ABORT ON;
IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'EquipoId' AND is_nullable=0)
BEGIN
 IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_EquipoId_Elemento_ComponenteId')
  DROP INDEX IX_AfBaja_EquipoId_Elemento_ComponenteId ON dbo.AfBaja;
 IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_EquipoId')
  DROP INDEX IX_AfBaja_EquipoId ON dbo.AfBaja;
 ALTER TABLE dbo.AfBaja ALTER COLUMN EquipoId int NULL;
END;
IF COL_LENGTH(N'dbo.AfBaja',N'Especialidad') IS NULL
 ALTER TABLE dbo.AfBaja ADD Especialidad nvarchar(30) NOT NULL CONSTRAINT DF_AfBaja_Especialidad DEFAULT N'Sistemas';
IF COL_LENGTH(N'dbo.AfBaja',N'Elemento') IS NULL
 ALTER TABLE dbo.AfBaja ADD Elemento nvarchar(30) NOT NULL CONSTRAINT DF_AfBaja_Elemento DEFAULT N'Equipo';
IF COL_LENGTH(N'dbo.AfBaja',N'ComponenteId') IS NULL
 ALTER TABLE dbo.AfBaja ADD ComponenteId int NULL;
IF COL_LENGTH(N'dbo.AfBaja',N'DetalleElemento') IS NULL
 ALTER TABLE dbo.AfBaja ADD DetalleElemento nvarchar(2000) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_AfBaja_AfComponente_ComponenteId')
 ALTER TABLE dbo.AfBaja ADD CONSTRAINT FK_AfBaja_AfComponente_ComponenteId FOREIGN KEY(ComponenteId) REFERENCES dbo.AfComponente(Id);
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_EquipoId' AND is_unique=1)
 DROP INDEX IX_AfBaja_EquipoId ON dbo.AfBaja;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_EquipoId_Elemento_ComponenteId' AND filter_definition NOT LIKE N'%IS NOT NULL%')
 DROP INDEX IX_AfBaja_EquipoId_Elemento_ComponenteId ON dbo.AfBaja;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfBaja') AND name=N'IX_AfBaja_EquipoId_Elemento_ComponenteId')
 EXEC(N'CREATE UNIQUE INDEX IX_AfBaja_EquipoId_Elemento_ComponenteId ON dbo.AfBaja(EquipoId,Elemento,ComponenteId) WHERE Estado=''Pendiente'' AND EquipoId IS NOT NULL');

EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBaja_Insertar @AprobadorId int,@ComponenteId int,@ConceptoTecnico nvarchar(2000),@DetalleElemento nvarchar(2000),@Disposicion nvarchar(500),@Elemento nvarchar(30),@EquipoId int,@Especialidad nvarchar(30),@Estado nvarchar(30),@Fecha datetimeoffset,@Motivo nvarchar(1000),@Observacion nvarchar(1000),@Resolucion datetimeoffset,@SaneamientoDatos nvarchar(1000),@SolicitanteId int,@ValorRecuperacion decimal(18,2)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 INSERT dbo.[AfBaja] ([AprobadorId],[ComponenteId],[ConceptoTecnico],[DetalleElemento],[Disposicion],[Elemento],[EquipoId],[Especialidad],[Estado],[Fecha],[Motivo],[Observacion],[Resolucion],[SaneamientoDatos],[SolicitanteId],[ValorRecuperacion]) OUTPUT INSERTED.[Id],INSERTED.[Version] VALUES (@AprobadorId,@ComponenteId,@ConceptoTecnico,@DetalleElemento,@Disposicion,@Elemento,@EquipoId,@Especialidad,@Estado,@Fecha,@Motivo,@Observacion,@Resolucion,@SaneamientoDatos,@SolicitanteId,@ValorRecuperacion);
END;');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AfBaja_Actualizar @Id int,@AprobadorId int,@ComponenteId int,@ConceptoTecnico nvarchar(2000),@DetalleElemento nvarchar(2000),@Disposicion nvarchar(500),@Elemento nvarchar(30),@EquipoId int,@Especialidad nvarchar(30),@Estado nvarchar(30),@Fecha datetimeoffset,@Motivo nvarchar(1000),@Observacion nvarchar(1000),@Resolucion datetimeoffset,@SaneamientoDatos nvarchar(1000),@SolicitanteId int,@ValorRecuperacion decimal(18,2),@Version_Original binary(8)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 UPDATE dbo.[AfBaja] SET [AprobadorId]=@AprobadorId,[ComponenteId]=@ComponenteId,[ConceptoTecnico]=@ConceptoTecnico,[DetalleElemento]=@DetalleElemento,[Disposicion]=@Disposicion,[Elemento]=@Elemento,[EquipoId]=@EquipoId,[Especialidad]=@Especialidad,[Estado]=@Estado,[Fecha]=@Fecha,[Motivo]=@Motivo,[Observacion]=@Observacion,[Resolucion]=@Resolucion,[SaneamientoDatos]=@SaneamientoDatos,[SolicitanteId]=@SolicitanteId,[ValorRecuperacion]=@ValorRecuperacion OUTPUT INSERTED.[Version] WHERE [Id]=@Id AND [Version]=@Version_Original;
END;');
