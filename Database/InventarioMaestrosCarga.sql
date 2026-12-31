-- Carga manual de maestros desde un paquete local. No consulta bases externas.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavInventario' THROW 51200,N'La carga pertenece exclusivamente a SigavInventario.',1;
ALTER TABLE dbo.IvCatalogo ALTER COLUMN Codigo nvarchar(80) NOT NULL;
ALTER TABLE dbo.IvArticulo ALTER COLUMN CodigoAtc nvarchar(80) NULL;
IF COL_LENGTH(N'dbo.IvArticulo',N'CodigoReferencia') IS NULL ALTER TABLE dbo.IvArticulo ADD CodigoReferencia nvarchar(80) NULL;
IF COL_LENGTH(N'dbo.IvArticulo',N'FechaRegistroSanitario') IS NULL ALTER TABLE dbo.IvArticulo ADD FechaRegistroSanitario date NULL;
IF COL_LENGTH(N'dbo.IvArticulo',N'TipoArticulo') IS NULL ALTER TABLE dbo.IvArticulo ADD TipoArticulo nvarchar(60) NULL,Clasificacion nvarchar(120) NULL,FormaFarmaceutica nvarchar(250) NULL,Regulado bit NULL,Antibiotico bit NULL,RegistroVerificado bit NULL;
IF COL_LENGTH(N'dbo.IvProveedor',N'TipoIdentificacion') IS NULL ALTER TABLE dbo.IvProveedor ADD TipoIdentificacion nvarchar(10) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.IvCatalogo') AND name=N'CK_IvCatalogo_Clase' AND definition LIKE N'%MotivoNota%')
BEGIN
 DECLARE @Quitar nvarchar(max)=N'';
 SELECT @Quitar=@Quitar+N'ALTER TABLE dbo.IvCatalogo DROP CONSTRAINT '+QUOTENAME(name)+N';' FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.IvCatalogo') AND definition LIKE N'%Tipo%';
 IF @Quitar<>N'' EXEC sys.sp_executesql @Quitar;
 ALTER TABLE dbo.IvCatalogo ADD CONSTRAINT CK_IvCatalogo_Clase CHECK(Tipo IN(N'Unidad',N'Categoria',N'Fabricante',N'Clasificacion',N'TipoArticulo',N'Embalaje',N'PrincipioActivo',N'MotivoNota'));
END;
IF OBJECT_ID(N'dbo.IvImportacionMaestro') IS NULL
 CREATE TABLE dbo.IvImportacionMaestro(Id uniqueidentifier PRIMARY KEY,Origen nvarchar(40) NOT NULL,Huella char(64) NOT NULL,Fecha datetimeoffset NOT NULL,UsuarioId int NOT NULL,Resumen nvarchar(max) NOT NULL);
IF OBJECT_ID(N'dbo.IvReferenciaMaestro') IS NULL
 CREATE TABLE dbo.IvReferenciaMaestro(Id bigint IDENTITY PRIMARY KEY,Origen nvarchar(40) NOT NULL,Entidad nvarchar(30) NOT NULL,Clave nvarchar(100) NOT NULL,RegistroId int NOT NULL,LoteId uniqueidentifier NOT NULL REFERENCES dbo.IvImportacionMaestro(Id),Fecha datetimeoffset NOT NULL,Datos nvarchar(max) NOT NULL,UNIQUE(Origen,Entidad,Clave),CHECK(ISJSON(Datos)=1));
IF OBJECT_ID(N'dbo.IvIncidenciaMaestro') IS NULL
 CREATE TABLE dbo.IvIncidenciaMaestro(Id bigint IDENTITY PRIMARY KEY,LoteId uniqueidentifier NOT NULL REFERENCES dbo.IvImportacionMaestro(Id),Entidad nvarchar(30) NOT NULL,Clave nvarchar(100) NOT NULL,Motivo nvarchar(500) NOT NULL,Datos nvarchar(max) NOT NULL);
IF OBJECT_ID(N'dbo.IvReferenciaPrecio') IS NULL
 CREATE TABLE dbo.IvReferenciaPrecio(Id int IDENTITY PRIMARY KEY,ArticuloId int NOT NULL REFERENCES dbo.IvArticulo(Id),ProveedorId int NOT NULL REFERENCES dbo.IvProveedor(Id),FabricanteId int NULL REFERENCES dbo.IvCatalogo(Id),Precio decimal(18,6) NOT NULL,Moneda char(3) NOT NULL DEFAULT 'COP',Capturado datetimeoffset NOT NULL,Version rowversion,CHECK(Precio>=0));
GO
CREATE OR ALTER PROCEDURE dbo.usp_Iv_ImportarMaestros @UsuarioId int,@Paquete nvarchar(max),@Huella char(64),@Aplicar bit=0,@Lote uniqueidentifier=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.usp_Iv_Acceso @UsuarioId,N'inv.catalogos',N'Crear';
 IF ISJSON(@Paquete)<>1 OR JSON_VALUE(@Paquete,'$.Formato')<>N'1' OR JSON_VALUE(@Paquete,'$.Origen')<>N'CATALOGO_OPERATIVO' THROW 51203,N'El paquete de maestros no tiene un formato admitido.',1;
 IF LEN(@Huella)<>64 OR @Huella LIKE '%[^A-Fa-f0-9]%' THROW 51203,N'La huella del paquete no es válida.',1;
 DECLARE @Origen nvarchar(40)=N'CATALOGO_OPERATIVO',@Ahora datetimeoffset=SYSDATETIMEOFFSET();
 SET @Lote=ISNULL(@Lote,NEWID());
 DECLARE @Resumen TABLE(Entidad nvarchar(30) PRIMARY KEY,Leidos int,Incorporados int DEFAULT 0,Conservados int DEFAULT 0,Pendientes int DEFAULT 0);
 BEGIN TRY
 DECLARE @TransaccionInicial int=@@TRANCOUNT;
 IF @TransaccionInicial=0 BEGIN TRAN ELSE SAVE TRAN CargaMaestros;
 EXEC dbo.usp_Iv_Bloqueo;
 IF EXISTS(SELECT 1 FROM dbo.IvImportacionMaestro WHERE Id=@Lote)
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.IvImportacionMaestro WHERE Id=@Lote AND Huella=@Huella) THROW 51203,N'El identificador de carga pertenece a otro paquete.',1;
  IF @TransaccionInicial=0 COMMIT;
  SELECT Id Lote,Resumen,CAST(1 AS bit) Aplicado FROM dbo.IvImportacionMaestro WHERE Id=@Lote;RETURN;
 END;
 INSERT dbo.IvImportacionMaestro(Id,Origen,Huella,Fecha,UsuarioId,Resumen) VALUES(@Lote,@Origen,@Huella,@Ahora,@UsuarioId,N'[]');
 INSERT @Resumen(Entidad,Leidos) SELECT Clase,COUNT(*) FROM OPENJSON(@Paquete,'$.Catalogos') WITH(Clase nvarchar(30)) GROUP BY Clase;
 INSERT @Resumen(Entidad,Leidos) VALUES(N'Articulo',(SELECT COUNT(*) FROM OPENJSON(@Paquete,'$.Articulos'))),(N'Bodega',(SELECT COUNT(*) FROM OPENJSON(@Paquete,'$.Bodegas'))),(N'Proveedor',(SELECT COUNT(*) FROM OPENJSON(@Paquete,'$.Proveedores'))),(N'NivelBodega',(SELECT COUNT(*) FROM OPENJSON(@Paquete,'$.Niveles'))),(N'PrecioProveedor',(SELECT COUNT(*) FROM OPENJSON(@Paquete,'$.Precios')));
 DECLARE @Entidad nvarchar(30),@Clave nvarchar(100),@Fila nvarchar(max),@Datos nvarchar(max),@Id int,@Codigo nvarchar(4000),@Nombre nvarchar(4000),@Activo bit,@Motivo nvarchar(500),@Nuevo bit,@Unidad int,@Categoria int,@Fabricante int,@Articulo int,@Bodega int,@Proveedor int;
 DECLARE registros CURSOR LOCAL FAST_FORWARD FOR
 SELECT Entidad,Clave,Fila FROM(
 SELECT 1 Orden,JSON_VALUE(value,'$.Clase') Entidad,JSON_VALUE(value,'$.Clave') Clave,value Fila FROM OPENJSON(@Paquete,'$.Catalogos')
 UNION ALL SELECT 2,N'Articulo',JSON_VALUE(value,'$.Clave'),value FROM OPENJSON(@Paquete,'$.Articulos')
 UNION ALL SELECT 3,N'Bodega',JSON_VALUE(value,'$.Clave'),value FROM OPENJSON(@Paquete,'$.Bodegas')
 UNION ALL SELECT 4,N'Proveedor',JSON_VALUE(value,'$.Clave'),value FROM OPENJSON(@Paquete,'$.Proveedores')
 UNION ALL SELECT 5,N'NivelBodega',JSON_VALUE(value,'$.Clave'),value FROM OPENJSON(@Paquete,'$.Niveles')
 UNION ALL SELECT 6,N'PrecioProveedor',JSON_VALUE(value,'$.Clave'),value FROM OPENJSON(@Paquete,'$.Precios'))c ORDER BY Orden,Clave;
 OPEN registros;FETCH NEXT FROM registros INTO @Entidad,@Clave,@Fila;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SET @Id=NULL;SET @Motivo=NULL;SET @Nuevo=0;SET @Unidad=NULL;SET @Categoria=NULL;SET @Fabricante=NULL;SET @Articulo=NULL;SET @Bodega=NULL;SET @Proveedor=NULL;
  SET @Codigo=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Fila,'$.Codigo'))),N'');SET @Nombre=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Fila,'$.Nombre'))),N'');SET @Activo=ISNULL(TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.Activo')),1);SET @Datos=COALESCE(JSON_QUERY(@Fila,'$.Datos'),@Fila);
  SELECT @Id=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=@Entidad AND Clave=@Clave;
  IF @Id IS NOT NULL UPDATE @Resumen SET Conservados=Conservados+1 WHERE Entidad=@Entidad;
  ELSE
  BEGIN
   IF NULLIF(@Clave,N'') IS NULL SET @Motivo=N'La referencia del registro está vacía.';
   IF @Motivo IS NULL AND @Entidad IN(N'Unidad',N'Categoria',N'Fabricante',N'Clasificacion',N'TipoArticulo',N'Embalaje',N'PrincipioActivo')
   BEGIN
    IF @Codigo IS NULL OR LEN(@Codigo)>80 OR @Nombre IS NULL OR LEN(@Nombre)>120 SET @Motivo=N'El código o nombre del catálogo no cumple las longitudes del destino.';
    IF @Motivo IS NULL
    BEGIN
     SELECT @Id=Id FROM dbo.IvCatalogo WHERE Tipo=@Entidad AND Codigo=@Codigo AND Nombre COLLATE Latin1_General_CI_AI=@Nombre COLLATE Latin1_General_CI_AI;
     IF @Id IS NULL AND EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Tipo=@Entidad AND Codigo=@Codigo) SET @Codigo=CONCAT(N'REF-',LEFT(@Entidad,8),N'-',@Clave);
     IF @Id IS NULL AND EXISTS(SELECT 1 FROM dbo.IvCatalogo WHERE Tipo=@Entidad AND Codigo=@Codigo) SET @Motivo=N'Hay un código de catálogo ocupado por otro registro.';
     IF @Id IS NULL AND @Motivo IS NULL BEGIN INSERT dbo.IvCatalogo(Tipo,Codigo,Nombre,Activo) VALUES(@Entidad,@Codigo,@Nombre,@Activo);SET @Id=SCOPE_IDENTITY();SET @Nuevo=1;END;
    END;
   END;
   IF @Motivo IS NULL AND @Entidad=N'Articulo'
   BEGIN
    SELECT @Unidad=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Unidad' AND Clave=JSON_VALUE(@Fila,'$.UnidadClave');
    SELECT @Categoria=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Categoria' AND Clave=JSON_VALUE(@Fila,'$.CategoriaClave');
    SELECT @Fabricante=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Fabricante' AND Clave=JSON_VALUE(@Fila,'$.FabricanteClave');
    IF @Unidad IS NULL OR @Categoria IS NULL SET @Motivo=N'No se pudo asociar la unidad o categoría del artículo.';
    IF @Codigo IS NULL OR LEN(@Codigo)>40 OR @Nombre IS NULL OR LEN(@Nombre)>180 SET @Motivo=N'El código o nombre del artículo no es válido para el destino.';
    DECLARE @ManejaLote bit=TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.Lote')),@Vence bit=TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.Vencimiento'));
    IF @ManejaLote IS NULL OR @Vence IS NULL OR (@Vence=1 AND @ManejaLote=0) SET @Motivo=N'Los indicadores de lote y vencimiento son incoherentes.';
    IF @Motivo IS NULL
    BEGIN
     -- Un código de referencia puede representar fabricantes o unidades diferentes.
     -- Solo se conserva una coincidencia que también identifica inequívocamente la ficha.
     SELECT @Id=Id FROM dbo.IvArticulo WHERE Codigo=@Codigo AND Nombre COLLATE Latin1_General_CI_AI=@Nombre COLLATE Latin1_General_CI_AI AND UnidadId=@Unidad AND CategoriaId=@Categoria AND Lote=@ManejaLote AND Vencimiento=@Vence AND ISNULL(Fabricante,N'') COLLATE Latin1_General_CI_AI=ISNULL((SELECT Nombre FROM dbo.IvCatalogo WHERE Id=@Fabricante),N'') COLLATE Latin1_General_CI_AI;
     IF @Id IS NULL AND EXISTS(SELECT 1 FROM dbo.IvArticulo WHERE Codigo=@Codigo) SET @Codigo=CONCAT(LEFT(@Codigo,25),N'-R',@Clave);
     IF @Id IS NULL AND EXISTS(SELECT 1 FROM dbo.IvArticulo WHERE Codigo=@Codigo) SET @Motivo=N'El código interno del artículo está ocupado por otra ficha.';
     IF @Id IS NULL AND @Motivo IS NULL
     BEGIN
      INSERT dbo.IvArticulo(Codigo,CodigoReferencia,Nombre,UnidadId,CategoriaId,Lote,Vencimiento,Minimo,Maximo,Activo,CodigoBarras,Cum,Invima,Fabricante,Presentacion,Concentracion,PrincipioActivo,CodigoAtc,Refrigerado,VigenciaRegistro,TipoArticulo,Clasificacion,FormaFarmaceutica,Regulado,Antibiotico,RegistroVerificado)
      VALUES(@Codigo,JSON_VALUE(@Fila,'$.CodigoReferencia'),@Nombre,@Unidad,@Categoria,@ManejaLote,@Vence,0,0,@Activo,NULLIF(JSON_VALUE(@Fila,'$.CodigoBarras'),N''),NULLIF(JSON_VALUE(@Fila,'$.Cum'),N''),NULLIF(JSON_VALUE(@Fila,'$.Invima'),N''),(SELECT Nombre FROM dbo.IvCatalogo WHERE Id=@Fabricante),NULLIF(JSON_VALUE(@Fila,'$.Presentacion'),N''),NULLIF(JSON_VALUE(@Fila,'$.Concentracion'),N''),NULLIF(JSON_VALUE(@Fila,'$.PrincipioActivo'),N''),NULLIF(JSON_VALUE(@Fila,'$.CodigoAtc'),N''),ISNULL(TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.Refrigerado')),0),TRY_CONVERT(date,JSON_VALUE(@Fila,'$.VigenciaRegistro')),JSON_VALUE(@Fila,'$.TipoArticulo'),JSON_VALUE(@Fila,'$.Clasificacion'),JSON_VALUE(@Fila,'$.FormaFarmaceutica'),TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.Regulado')),TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.Antibiotico')),TRY_CONVERT(bit,JSON_VALUE(@Fila,'$.RegistroVerificado')));
      SET @Id=SCOPE_IDENTITY();SET @Nuevo=1;
      UPDATE dbo.IvArticulo SET FechaRegistroSanitario=TRY_CONVERT(date,JSON_VALUE(@Fila,'$.FechaRegistroSanitario')) WHERE Id=@Id;
     END;
    END;
   END;
   IF @Motivo IS NULL AND @Entidad=N'Bodega'
   BEGIN
    IF @Codigo IS NULL OR LEN(@Codigo)>30 OR @Nombre IS NULL OR LEN(@Nombre)>120 SET @Motivo=N'El código o nombre de la bodega no cumple las longitudes del destino.';
    IF @Motivo IS NULL
    BEGIN
     SELECT @Id=Id FROM dbo.IvBodega WHERE Codigo=@Codigo AND Nombre COLLATE Latin1_General_CI_AI=@Nombre COLLATE Latin1_General_CI_AI;
     IF @Id IS NULL AND EXISTS(SELECT 1 FROM dbo.IvBodega WHERE Codigo=@Codigo) SET @Motivo=N'El código de bodega está ocupado por un registro diferente.';
     IF @Id IS NULL AND @Motivo IS NULL BEGIN INSERT dbo.IvBodega(Codigo,Nombre,Activo) VALUES(@Codigo,@Nombre,@Activo);SET @Id=SCOPE_IDENTITY();SET @Nuevo=1;END;
    END;
   END;
   IF @Motivo IS NULL AND @Entidad=N'Proveedor'
   BEGIN
    DECLARE @Identificacion nvarchar(4000)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Fila,'$.Identificacion'))),N'');
    IF @Identificacion IS NULL OR LEN(@Identificacion)>30 OR @Nombre IS NULL OR LEN(@Nombre)>180 SET @Motivo=N'La identificación o nombre del proveedor no es válido.';
    IF @Motivo IS NULL
    BEGIN
     SELECT @Id=Id FROM dbo.IvProveedor WHERE Identificacion=@Identificacion AND Nombre COLLATE Latin1_General_CI_AI=@Nombre COLLATE Latin1_General_CI_AI;
     IF @Id IS NULL AND EXISTS(SELECT 1 FROM dbo.IvProveedor WHERE Identificacion=@Identificacion) SET @Motivo=N'La identificación del proveedor ya existe con otra razón social.';
     IF @Id IS NULL AND @Motivo IS NULL BEGIN INSERT dbo.IvProveedor(Identificacion,Nombre,Correo,Telefono,Direccion,Activo,TipoIdentificacion) VALUES(@Identificacion,@Nombre,NULLIF(JSON_VALUE(@Fila,'$.Correo'),N''),NULLIF(JSON_VALUE(@Fila,'$.Telefono'),N''),NULLIF(JSON_VALUE(@Fila,'$.Direccion'),N''),@Activo,JSON_VALUE(@Fila,'$.TipoIdentificacion'));SET @Id=SCOPE_IDENTITY();SET @Nuevo=1;END;
    END;
   END;
   IF @Motivo IS NULL AND @Entidad IN(N'NivelBodega',N'PrecioProveedor')
   BEGIN
    SELECT @Articulo=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Articulo' AND Clave=JSON_VALUE(@Fila,'$.ArticuloClave');
    IF @Articulo IS NULL SET @Motivo=N'La referencia de artículo no tiene una ficha cargada.';
    IF @Entidad=N'NivelBodega'
    BEGIN
     SELECT @Bodega=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Bodega' AND Clave=JSON_VALUE(@Fila,'$.BodegaClave');
     DECLARE @Minimo decimal(18,4)=TRY_CONVERT(decimal(18,4),JSON_VALUE(@Fila,'$.Minimo')),@Maximo decimal(18,4)=TRY_CONVERT(decimal(18,4),JSON_VALUE(@Fila,'$.Maximo'));
     IF @Bodega IS NULL OR @Minimo IS NULL OR @Maximo IS NULL OR @Minimo<0 OR (@Maximo<>0 AND @Maximo<@Minimo) SET @Motivo=N'La regla tiene una bodega o niveles de existencia inválidos.';
     IF @Motivo IS NULL
     BEGIN
      SELECT @Id=Id FROM dbo.IvNivelBodega WHERE ArticuloId=@Articulo AND BodegaId=@Bodega;
      IF @Id IS NULL BEGIN INSERT dbo.IvNivelBodega(BodegaId,ArticuloId,Minimo,Maximo,Activo) SELECT @Bodega,@Articulo,@Minimo,@Maximo,CASE WHEN a.Activo=1 AND b.Activo=1 THEN 1 ELSE 0 END FROM dbo.IvArticulo a CROSS JOIN dbo.IvBodega b WHERE a.Id=@Articulo AND b.Id=@Bodega;SET @Id=SCOPE_IDENTITY();SET @Nuevo=1;END;
     END;
    END;
    IF @Entidad=N'PrecioProveedor'
    BEGIN
     SELECT @Proveedor=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Proveedor' AND Clave=JSON_VALUE(@Fila,'$.ProveedorClave');
     SELECT @Fabricante=RegistroId FROM dbo.IvReferenciaMaestro WHERE Origen=@Origen AND Entidad=N'Fabricante' AND Clave=JSON_VALUE(@Fila,'$.FabricanteClave');
     DECLARE @Precio decimal(18,6)=TRY_CONVERT(decimal(18,6),JSON_VALUE(@Fila,'$.Precio'));
     IF @Proveedor IS NULL OR @Precio IS NULL OR @Precio<0 SET @Motivo=N'El proveedor o precio de referencia no es válido.';
     IF @Motivo IS NULL BEGIN INSERT dbo.IvReferenciaPrecio(ArticuloId,ProveedorId,FabricanteId,Precio,Capturado) VALUES(@Articulo,@Proveedor,@Fabricante,@Precio,@Ahora);SET @Id=SCOPE_IDENTITY();SET @Nuevo=1;END;
    END;
   END;
   IF @Id IS NULL AND @Motivo IS NULL SET @Motivo=N'El tipo de registro no corresponde a un maestro permitido.';
   IF @Motivo IS NOT NULL
   BEGIN
    INSERT dbo.IvIncidenciaMaestro(LoteId,Entidad,Clave,Motivo,Datos) VALUES(@Lote,@Entidad,ISNULL(@Clave,N''),@Motivo,@Datos);
    UPDATE @Resumen SET Pendientes=Pendientes+1 WHERE Entidad=@Entidad;
   END
   ELSE
   BEGIN
    INSERT dbo.IvReferenciaMaestro(Origen,Entidad,Clave,RegistroId,LoteId,Fecha,Datos) VALUES(@Origen,@Entidad,@Clave,@Id,@Lote,@Ahora,@Datos);
    UPDATE @Resumen SET Incorporados=Incorporados+CASE WHEN @Nuevo=1 THEN 1 ELSE 0 END,Conservados=Conservados+CASE WHEN @Nuevo=0 THEN 1 ELSE 0 END WHERE Entidad=@Entidad;
    IF @Nuevo=1 INSERT dbo.IvAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Detalle) VALUES(@UsuarioId,@Entidad,@Id,N'Importar',(SELECT @Lote Lote,@Clave Referencia FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
   END;
  END;
  FETCH NEXT FROM registros INTO @Entidad,@Clave,@Fila;
 END;
 CLOSE registros;DEALLOCATE registros;
 DECLARE @Resultado nvarchar(max)=(SELECT * FROM @Resumen ORDER BY Entidad FOR JSON PATH);
 UPDATE dbo.IvImportacionMaestro SET Resumen=@Resultado WHERE Id=@Lote;
 IF @Aplicar=1 BEGIN IF @TransaccionInicial=0 COMMIT; END
 ELSE IF @TransaccionInicial=0 ROLLBACK ELSE ROLLBACK TRAN CargaMaestros;
 SELECT @Lote Lote,@Resultado Resumen,@Aplicar Aplicado;
 END TRY BEGIN CATCH
  IF XACT_STATE()<>0 AND @TransaccionInicial=0 ROLLBACK;
  ELSE IF XACT_STATE()=1 ROLLBACK TRAN CargaMaestros;
  IF XACT_STATE()<>-1 EXEC dbo.usp_Iv_RegistrarError @UsuarioId;
  THROW;
 END CATCH;
END;
GO
