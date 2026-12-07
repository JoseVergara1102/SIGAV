-- Comprobaciones técnicas por orden; conserva órdenes existentes sin alterar su cierre histórico.
IF OBJECT_ID(N'dbo.AfComprobacion',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AfComprobacion(
  Id int IDENTITY NOT NULL CONSTRAINT PK_AfComprobacion PRIMARY KEY,
  OrdenId int NOT NULL,Actividad nvarchar(300) NOT NULL,Resultado nvarchar(30) NOT NULL,
  Observacion nvarchar(1000) NULL,UsuarioId int NULL,Fecha datetimeoffset NULL,Version rowversion NOT NULL,
  CONSTRAINT FK_AfComprobacion_AfMantenimiento_OrdenId FOREIGN KEY(OrdenId) REFERENCES dbo.AfMantenimiento(Id),
  CONSTRAINT FK_AfComprobacion_Usuarios_UsuarioId FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(idCliente),
  CONSTRAINT CK_AfComprobacion_Resultado CHECK(Resultado IN(N'Pendiente',N'Cumple',N'NoCumple',N'NoAplica'))
 );
 CREATE UNIQUE INDEX IX_AfComprobacion_OrdenId_Actividad ON dbo.AfComprobacion(OrdenId,Actividad);
 CREATE INDEX IX_AfComprobacion_UsuarioId ON dbo.AfComprobacion(UsuarioId);
END;
