-- Las equivalencias pertenecen a Contabilidad; no modifican los catálogos de los módulos de origen.
IF OBJECT_ID(N'dbo.CnCentroOrigen',N'U') IS NULL
CREATE TABLE dbo.CnCentroOrigen(Id int IDENTITY PRIMARY KEY,Origen nvarchar(20) NOT NULL CHECK(Origen IN(N'Nomina',N'Inventario')),Clave nvarchar(60) NOT NULL,CentroId int NOT NULL REFERENCES dbo.CnCentro(Id),UsuarioId int NOT NULL,Actualizado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Version rowversion NOT NULL,CONSTRAINT UX_CnCentroOrigen UNIQUE(Origen,Clave));
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_CentroOrigen(@Origen nvarchar(20),@Clave nvarchar(60),@Codigo nvarchar(30)) RETURNS nvarchar(20) AS
BEGIN
 DECLARE @Id int=(SELECT CentroId FROM dbo.CnCentroOrigen WHERE Origen=@Origen AND Clave=@Clave),@Resultado nvarchar(20);
 IF @Id IS NOT NULL SELECT @Resultado=Codigo FROM dbo.CnCentro WHERE Id=@Id AND Activo=1 AND Detalle=1;
 ELSE SELECT @Resultado=Codigo FROM dbo.CnCentro WHERE Codigo=@Codigo AND Activo=1 AND Detalle=1;
 RETURN @Resultado;
END;
GO
CREATE OR ALTER VIEW dbo.vw_Cn_CentrosOrigen AS
SELECT N'Nomina' Origen,CONVERT(nvarchar(60),Id) Clave,Codigo,Nombre FROM SigavSeguridad.dbo.NmCatalogo WHERE Tipo=N'centros-costo' AND Activo=1
UNION ALL
SELECT N'Inventario',CONVERT(nvarchar(60),d.Id),d.Codigo,d.Nombre FROM SigavSeguridad.dbo.Dependencias d WHERE d.Activa=1 AND EXISTS(SELECT 1 FROM SigavInventario.dbo.IvBodega b WHERE b.DependenciaId=d.Id AND b.Activo=1);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_CentrosOrigen @UsuarioId int,@Origen nvarchar(20)=NULL,@Q nvarchar(150)=NULL,@Pagina int=1 AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.integracion',N'Consultar';
 IF @Origen IS NOT NULL AND @Origen NOT IN(N'Nomina',N'Inventario') THROW 51303,N'Selecciona Nómina o Inventario.',1;
 IF @Pagina NOT BETWEEN 1 AND 1000000 THROW 51303,N'La página no es válida.',1;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');DECLARE @B nvarchar(602)=N'%'+REPLACE(REPLACE(REPLACE(@Q,N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%';
 SELECT o.Origen,o.Clave,o.Codigo,o.Nombre,m.Id,m.Version,m.CentroId,c.Codigo CentroCodigo,c.Nombre CentroNombre,dbo.fn_Cn_CentroOrigen(o.Origen,o.Clave,o.Codigo) Efectivo
 INTO #c FROM dbo.vw_Cn_CentrosOrigen o LEFT JOIN dbo.CnCentroOrigen m ON m.Origen=o.Origen AND m.Clave=o.Clave LEFT JOIN dbo.CnCentro c ON c.Id=m.CentroId
 WHERE (@Origen IS NULL OR o.Origen=@Origen) AND (@Q IS NULL OR o.Codigo LIKE @B OR o.Nombre LIKE @B OR c.Codigo LIKE @B OR c.Nombre LIKE @B);
 SELECT * FROM #c ORDER BY Origen,Codigo,Clave OFFSET (@Pagina-1)*50 ROWS FETCH NEXT 50 ROWS ONLY;SELECT COUNT(*) Total FROM #c;
 SELECT Id,Codigo,Nombre FROM dbo.CnCentro WHERE Activo=1 AND Detalle=1 ORDER BY Codigo;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_CentroOrigen @UsuarioId int,@Origen nvarchar(20),@Clave nvarchar(60),@CentroId int=NULL,@Version binary(8)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.integracion',N'Editar';
 IF NOT EXISTS(SELECT 1 FROM dbo.vw_Cn_CentrosOrigen WHERE Origen=@Origen AND Clave=@Clave) THROW 51303,N'El centro de origen no existe o está inactivo.',1;
 IF @CentroId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnCentro WHERE Id=@CentroId AND Activo=1 AND Detalle=1) THROW 51303,N'Selecciona un centro contable activo que reciba movimientos.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Cn_Bloqueo;
 DECLARE @Id int,@V binary(8);SELECT @Id=Id,@V=Version FROM dbo.CnCentroOrigen WHERE Origen=@Origen AND Clave=@Clave;
 IF (@Id IS NOT NULL AND (@Version IS NULL OR @Version<>@V)) OR (@Id IS NULL AND @Version IS NOT NULL) THROW 51304,N'La equivalencia cambió. Recarga antes de guardar.',1;
 IF @CentroId IS NULL DELETE dbo.CnCentroOrigen WHERE Id=@Id;
 ELSE IF @Id IS NULL BEGIN INSERT dbo.CnCentroOrigen(Origen,Clave,CentroId,UsuarioId) VALUES(@Origen,@Clave,@CentroId,@UsuarioId);SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.CnCentroOrigen SET CentroId=@CentroId,UsuarioId=@UsuarioId,Actualizado=SYSDATETIMEOFFSET() WHERE Id=@Id;
 DECLARE @Detalle nvarchar(max)=(SELECT @Origen Origen,@Clave Clave,@CentroId CentroId FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 EXEC dbo.usp_Cn_Auditar @UsuarioId,N'CentroOrigen',@Id,N'Equivalencia',NULL,@Detalle;COMMIT;SELECT 1 Afectados;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
