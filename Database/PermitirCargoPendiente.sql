SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThEmpleado',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.ThEmpleado') AND name=N'CargoId' AND is_nullable=0)
ALTER TABLE dbo.ThEmpleado ALTER COLUMN CargoId int NULL;
