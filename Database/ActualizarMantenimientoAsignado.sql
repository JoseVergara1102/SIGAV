SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.AfMantenimiento',N'UsuarioTecnicoId') IS NULL ALTER TABLE dbo.AfMantenimiento ADD UsuarioTecnicoId int NULL;
IF COL_LENGTH(N'dbo.AfMantenimiento',N'RecepcionTecnico') IS NULL ALTER TABLE dbo.AfMantenimiento ADD RecepcionTecnico datetimeoffset NULL;
IF COL_LENGTH(N'dbo.AfMantenimiento',N'Realizado') IS NULL ALTER TABLE dbo.AfMantenimiento ADD Realizado bit NULL;
IF COL_LENGTH(N'dbo.AfMantenimiento',N'ResultadoPorId') IS NULL ALTER TABLE dbo.AfMantenimiento ADD ResultadoPorId int NULL;
IF COL_LENGTH(N'dbo.AfMantenimiento',N'MotivoNoRealizado') IS NULL ALTER TABLE dbo.AfMantenimiento ADD MotivoNoRealizado nvarchar(2000) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_AfMantenimiento_UsuarioTecnico')
 ALTER TABLE dbo.AfMantenimiento ADD CONSTRAINT FK_AfMantenimiento_UsuarioTecnico FOREIGN KEY(UsuarioTecnicoId) REFERENCES dbo.Usuarios(idCliente);
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_AfMantenimiento_ResultadoPor')
 ALTER TABLE dbo.AfMantenimiento ADD CONSTRAINT FK_AfMantenimiento_ResultadoPor FOREIGN KEY(ResultadoPorId) REFERENCES dbo.Usuarios(idCliente);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AfMantenimiento') AND name=N'IX_AfMantenimiento_UsuarioTecnicoId_Estado')
 CREATE INDEX IX_AfMantenimiento_UsuarioTecnicoId_Estado ON dbo.AfMantenimiento(UsuarioTecnicoId,Estado);
-- Las órdenes anteriores conservan su responsable por texto; no se vinculan cuentas por coincidencia de nombre.