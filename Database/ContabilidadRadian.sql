-- Monitor RADIAN, primera etapa: facturas electrónicas recibidas por correo. Solo consulta interna; nada se envía a la DIAN.
-- La aplicación abre el correo y descomprime; aquí se interpreta el XML, se evita repetir y se dejan los errores a la vista.
IF OBJECT_ID(N'dbo.CnRadianBuzon',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CnRadianBuzon(Id int PRIMARY KEY CHECK(Id=1),Activo bit NOT NULL,Servidor nvarchar(200) NOT NULL,Puerto int NOT NULL CHECK(Puerto BETWEEN 1 AND 65535),Seguridad nvarchar(15) NOT NULL CHECK(Seguridad IN(N'SslOnConnect',N'StartTls')),Usuario nvarchar(200) NOT NULL,ClaveProtegida nvarchar(max) NOT NULL,Carpeta nvarchar(200) NOT NULL,LeerDesde date NOT NULL,Minutos int NOT NULL CHECK(Minutos BETWEEN 5 AND 1440),
  UidValidity bigint NULL,UltimoUid bigint NULL,Turno uniqueidentifier NULL,TurnoDesde datetimeoffset NULL,Proxima datetimeoffset NULL,UltimaLectura datetimeoffset NULL,UltimoResultado nvarchar(300) NULL,UltimoError nvarchar(500) NULL,UsuarioId int NOT NULL,Version rowversion NOT NULL);
 CREATE TABLE dbo.CnRadianRecepcion(Id int IDENTITY PRIMARY KEY,Origen nvarchar(10) NOT NULL CHECK(Origen IN(N'Correo',N'Archivo')),Cuenta nvarchar(200) NULL,Carpeta nvarchar(200) NULL,UidValidity bigint NULL,Uid bigint NULL,MessageId nvarchar(400) NULL,Remitente nvarchar(300) NULL,Asunto nvarchar(500) NULL,Fecha datetimeoffset NOT NULL,Registro datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Estado nvarchar(15) NOT NULL CHECK(Estado IN(N'Procesado',N'Repetido',N'Sin factura',N'Error')),Detalle nvarchar(1000) NULL);
 CREATE UNIQUE INDEX UX_CnRadianRecepcion_Uid ON dbo.CnRadianRecepcion(Cuenta,Carpeta,UidValidity,Uid) WHERE Uid IS NOT NULL;
 CREATE INDEX IX_CnRadianRecepcion_Fecha ON dbo.CnRadianRecepcion(Fecha DESC,Id DESC);
 CREATE TABLE dbo.CnRadianFactura(Id int IDENTITY PRIMARY KEY,Cufe varchar(100) NOT NULL UNIQUE,Clase nvarchar(15) NOT NULL CHECK(Clase IN(N'Factura',N'Nota crédito',N'Nota débito')),TipoCodigo nvarchar(10) NULL,Numero nvarchar(50) NOT NULL,NumeroClave AS CONVERT(nvarchar(50),UPPER(REPLACE(REPLACE(Numero,N'-',N''),N' ',N''))) PERSISTED,Fecha date NOT NULL,Hora nvarchar(20) NULL,Vence date NULL,FormaPago nvarchar(10) NULL,Moneda nvarchar(5) NOT NULL,
  EmisorNit nvarchar(50) NOT NULL,EmisorDv nvarchar(2) NULL,EmisorNombre nvarchar(250) NOT NULL,EmisorCorreo nvarchar(200) NULL,EmisorCiudad nvarchar(100) NULL,AdquirenteNit nvarchar(50) NULL,AdquirenteNombre nvarchar(250) NULL,
  Subtotal decimal(18,2) NOT NULL,Descuento decimal(18,2) NOT NULL,Cargo decimal(18,2) NOT NULL,Impuestos decimal(18,2) NOT NULL,Total decimal(18,2) NOT NULL,OrdenCompra nvarchar(50) NULL,FacturaAfectada nvarchar(50) NULL,CufeAfectado varchar(100) NULL,Nota nvarchar(1000) NULL,
  ValidacionCodigo nvarchar(10) NULL,ValidacionTexto nvarchar(300) NULL,ValidacionFecha date NULL,ValidacionCufe varchar(100) NULL,Recibida datetimeoffset NOT NULL,Registro datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
 CREATE INDEX IX_CnRadianFactura_Fecha ON dbo.CnRadianFactura(Fecha DESC,Id DESC);
 CREATE INDEX IX_CnRadianFactura_Emisor ON dbo.CnRadianFactura(EmisorNit,NumeroClave);
 CREATE TABLE dbo.CnRadianLinea(FacturaId int NOT NULL REFERENCES dbo.CnRadianFactura(Id),Linea int NOT NULL,Codigo nvarchar(60) NULL,Descripcion nvarchar(500) NOT NULL,Cantidad decimal(18,4) NOT NULL,Unidad nvarchar(10) NULL,Precio decimal(19,4) NOT NULL,Iva decimal(9,4) NULL,Valor decimal(18,2) NOT NULL,PRIMARY KEY(FacturaId,Linea));
 CREATE TABLE dbo.CnRadianImpuesto(FacturaId int NOT NULL REFERENCES dbo.CnRadianFactura(Id),Orden int NOT NULL,Retencion bit NOT NULL,Codigo nvarchar(10) NULL,Nombre nvarchar(60) NOT NULL,Base decimal(18,2) NOT NULL,Tasa decimal(9,4) NULL,Valor decimal(18,2) NOT NULL,PRIMARY KEY(FacturaId,Orden));
 -- El XML se guarda comprimido; el PDF, tal como llegó.
 CREATE TABLE dbo.CnRadianArchivo(Id int IDENTITY PRIMARY KEY,FacturaId int NOT NULL REFERENCES dbo.CnRadianFactura(Id),Nombre nvarchar(200) NOT NULL,Tipo nvarchar(5) NOT NULL CHECK(Tipo IN(N'pdf',N'xml')),Tamano int NOT NULL,Huella binary(32) NOT NULL,Contenido varbinary(max) NOT NULL,CONSTRAINT UX_CnRadianArchivo UNIQUE(FacturaId,Huella));
 CREATE TABLE dbo.CnRadianRecepcionFactura(RecepcionId int NOT NULL REFERENCES dbo.CnRadianRecepcion(Id),FacturaId int NOT NULL REFERENCES dbo.CnRadianFactura(Id),PRIMARY KEY(RecepcionId,FacturaId));
 CREATE INDEX IX_CnRadianRecepcionFactura ON dbo.CnRadianRecepcionFactura(FacturaId);
END;
GO
-- Facturas ficticias para conocer los eventos. Las reales nunca se marcan así y no admiten eventos en esta etapa.
IF COL_LENGTH(N'dbo.CnRadianFactura',N'Ficticia') IS NULL ALTER TABLE dbo.CnRadianFactura ADD Ficticia bit NOT NULL CONSTRAINT DF_CnRadianFactura_Ficticia DEFAULT 0;
GO
IF OBJECT_ID(N'dbo.CnRadianEvento',N'U') IS NULL
 CREATE TABLE dbo.CnRadianEvento(Id int IDENTITY PRIMARY KEY,FacturaId int NOT NULL REFERENCES dbo.CnRadianFactura(Id),Codigo char(3) NOT NULL CHECK(Codigo IN('030','031','032','033')),Motivo nvarchar(80) NULL,Nota nvarchar(500) NULL,Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Simulado bit NOT NULL DEFAULT 1 CONSTRAINT CK_CnRadianEvento_Simulado CHECK(Simulado=1),CONSTRAINT UX_CnRadianEvento UNIQUE(FacturaId,Codigo));
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_RadianEvento(@Codigo char(3)) RETURNS nvarchar(40) AS
BEGIN RETURN CASE @Codigo WHEN '030' THEN N'Acuse de recibo' WHEN '032' THEN N'Recibo del bien o servicio' WHEN '033' THEN N'Aceptación expresa' WHEN '031' THEN N'Reclamo' END;END;
GO
-- Quita la declaración inicial para convertir el documento que viaja dentro de otro.
CREATE OR ALTER FUNCTION dbo.fn_Cn_RadianXml(@Texto nvarchar(max)) RETURNS xml AS
BEGIN
 DECLARE @I int=CHARINDEX(N'<',@Texto);IF ISNULL(@I,0)=0 RETURN NULL;SET @Texto=SUBSTRING(@Texto,@I,LEN(@Texto+N'.'));
 IF LEFT(@Texto,5)=N'<?xml' SET @Texto=SUBSTRING(@Texto,CHARINDEX(N'?>',@Texto)+2,LEN(@Texto+N'.'));
 RETURN TRY_CONVERT(xml,@Texto);
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_RadianNit(@V nvarchar(100)) RETURNS nvarchar(50) AS
BEGIN SET @V=REPLACE(REPLACE(LTRIM(RTRIM(@V)),N'.',N''),N' ',N'');RETURN NULLIF(LEFT(CASE WHEN CHARINDEX(N'-',@V)>1 THEN LEFT(@V,CHARINDEX(N'-',@V)-1) ELSE @V END,50),N'');END;
GO
-- Estado calculado: cambia solo cuando se corrige el tercero, llega el PDF o se causa la factura.
CREATE OR ALTER VIEW dbo.vw_Cn_Radian AS
 SELECT f.*,t.Id TerceroId,p.Pdf,c.DocumentoId,v.Evento,x.Problema,CONVERT(nvarchar(20),CASE WHEN x.Problema IS NOT NULL THEN N'Por revisar' WHEN f.Clase<>N'Factura' THEN N'Nota recibida' WHEN c.DocumentoId IS NOT NULL THEN N'Causada' ELSE N'Recibida' END) Situacion
 FROM dbo.CnRadianFactura f LEFT JOIN dbo.CnTercero t ON t.Identificacion=f.EmisorNit
 OUTER APPLY(SELECT TOP(1) a.Id Pdf FROM dbo.CnRadianArchivo a WHERE a.FacturaId=f.Id AND a.Tipo=N'pdf' ORDER BY a.Id)p
 -- El número puede estar causado como FV100, FV-100 o FV 100. Se comparan esas formas exactas en un solo cruce; limpiar el texto de todo el libro es lento. HASH evita que se recorra el libro por cada factura.
 LEFT JOIN(SELECT g.Id,MIN(d.Id) DocumentoId FROM dbo.CnRadianFactura g JOIN dbo.CnTercero e ON e.Identificacion=g.EmisorNit CROSS APPLY(SELECT PATINDEX(N'%[^0-9]%',REVERSE(g.NumeroClave)) Pos)n
  CROSS APPLY(VALUES(g.Numero),(g.NumeroClave),(STUFF(g.NumeroClave,LEN(g.NumeroClave)-n.Pos+2,0,CASE WHEN n.Pos>1 THEN N'-' END)),(STUFF(g.NumeroClave,LEN(g.NumeroClave)-n.Pos+2,0,CASE WHEN n.Pos>1 THEN N' ' END)))v(Ref)
  INNER HASH JOIN dbo.CnMovimiento m ON m.TerceroId=e.Id AND m.DocRef=v.Ref AND m.DocRef IS NOT NULL AND m.Valor<0 JOIN dbo.CnCuenta k ON k.Id=m.CuentaId AND k.Tipo=N'PorPagar' JOIN dbo.CnDocumento d ON d.Id=m.DocumentoId AND d.Estado=N'Contabilizado' GROUP BY g.Id)c ON c.Id=f.Id
 OUTER APPLY(SELECT TOP(1) dbo.fn_Cn_RadianEvento(e.Codigo) Evento FROM dbo.CnRadianEvento e WHERE e.FacturaId=f.Id ORDER BY e.Id DESC)v
 CROSS APPLY(SELECT CONVERT(nvarchar(200),CASE WHEN ISNULL(f.AdquirenteNit,N'')<>ISNULL((SELECT Valor FROM dbo.CnParametro WHERE Clave=N'EmpresaNit'),N'') THEN N'Está a nombre de otro NIT' WHEN f.ValidacionCodigo IS NULL THEN N'El archivo no trae la validación de la DIAN' WHEN f.ValidacionCodigo<>N'02' THEN N'La DIAN no la aprobó' WHEN f.ValidacionCufe<>f.Cufe THEN N'La validación pertenece a otro documento' WHEN LEN(f.Cufe)<>96 OR f.Cufe LIKE '%[^0-9a-f]%' THEN N'El CUFE no tiene el formato esperado' END) Problema)x;
GO
-- Consultas. Monitor y Recepciones: 0 filas, 1 total, 2 resumen, 3 estado del buzón. Factura: 0 encabezado, 1 líneas, 2 impuestos, 3 archivos, 4 avisos, 5 recepciones, 6 documentos relacionados, 7 eventos simulados.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Radian @UsuarioId int,@Vista nvarchar(20),@Id int=NULL,@Desde date=NULL,@Hasta date=NULL,@Estado nvarchar(20)=NULL,@Clase nvarchar(15)=NULL,@Q nvarchar(100)=NULL,@Pagina int=1,@Exportar bit=0 AS
BEGIN
 SET NOCOUNT ON;DECLARE @A nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' WHEN @Vista=N'Buzon' THEN N'Editar' ELSE N'Consultar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.radian',@A;
 IF @Vista IS NULL OR @Vista NOT IN(N'Monitor',N'Recepciones',N'Factura',N'Archivo',N'Buzon') THROW 51303,N'La consulta del monitor RADIAN no es válida.',1;
 IF @Pagina IS NULL OR @Pagina NOT BETWEEN 1 AND 1000000 THROW 51303,N'La página no es válida.',1;
 IF @Desde>@Hasta THROW 51303,N'La fecha inicial no puede ser posterior a la final.',1;
 DECLARE @N int=CASE WHEN @Exportar=1 THEN 100000 ELSE 50 END,@S int;SET @S=CASE WHEN @Exportar=1 THEN 0 ELSE (@Pagina-1)*@N END;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');DECLARE @P nvarchar(402)=REPLACE(REPLACE(REPLACE(@Q,N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%';DECLARE @B nvarchar(404)=N'%'+@P;
 IF @Vista=N'Buzon' BEGIN SELECT Activo,Servidor,Puerto,Seguridad,Usuario,Carpeta,LeerDesde,Minutos,UltimaLectura,UltimoResultado,UltimoError,Proxima,Version,CONVERT(bit,1) TieneClave FROM dbo.CnRadianBuzon;RETURN;END;
 IF @Vista=N'Archivo' BEGIN SELECT Nombre,Tipo,CASE WHEN Tipo=N'xml' THEN DECOMPRESS(Contenido) ELSE Contenido END Contenido FROM dbo.CnRadianArchivo WHERE Id=@Id;RETURN;END;
 IF @Vista=N'Monitor'
 BEGIN
  IF @Estado IS NOT NULL AND @Estado NOT IN(N'Recibida',N'Causada',N'Por revisar',N'Nota recibida') THROW 51303,N'El estado de consulta no es válido.',1;
  IF @Clase IS NOT NULL AND @Clase NOT IN(N'Factura',N'Nota crédito',N'Nota débito') THROW 51303,N'La clase de documento no es válida.',1;
  SELECT * INTO #F FROM dbo.vw_Cn_Radian f WHERE (@Desde IS NULL OR f.Fecha>=@Desde) AND (@Hasta IS NULL OR f.Fecha<=@Hasta) AND (@Clase IS NULL OR f.Clase=@Clase) AND (@Estado IS NULL OR f.Situacion=@Estado)
   AND (@Q IS NULL OR f.EmisorNombre LIKE @B OR f.EmisorNit LIKE @P OR f.Numero LIKE @B OR f.Cufe LIKE @P OR f.OrdenCompra LIKE @P OR EXISTS(SELECT 1 FROM dbo.CnRadianLinea l WHERE l.FacturaId=f.Id AND l.Descripcion LIKE @B));
  SELECT f.Id _Id,f.Pdf _Pdf,f.Ficticia _Ficticia,f.Numero [Número],f.Clase [Clase],f.EmisorNit [NIT],f.EmisorNombre [Proveedor],f.Fecha [Fecha],f.Vence [Vence],f.Recibida [Recibida],DATEDIFF(day,CONVERT(date,SWITCHOFFSET(f.Recibida,DATEPART(tz,SYSDATETIMEOFFSET()))),CONVERT(date,SYSDATETIMEOFFSET())) [Días],f.Subtotal [Subtotal],f.Impuestos [Impuestos],f.Total [Total],f.Moneda [Moneda],f.Situacion [Estado],ISNULL(CASE WHEN f.Ficticia=1 THEN f.Evento+N' (simulado)' END,N'') [Evento],ISNULL(f.Problema,CASE WHEN f.TerceroId IS NULL THEN N'Proveedor sin crear en terceros' WHEN f.Pdf IS NULL THEN N'Sin PDF' WHEN f.Moneda<>N'COP' THEN N'Valor en '+f.Moneda ELSE N'' END) [Observación] FROM #F f ORDER BY f.Recibida DESC,f.Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM #F;
  SELECT COUNT(CASE WHEN Clase=N'Factura' THEN 1 END) Facturas,ISNULL(SUM(CASE WHEN Clase=N'Factura' AND Moneda=N'COP' THEN Total END),0) Valor,COUNT(DISTINCT EmisorNit) Proveedores,COUNT(CASE WHEN Situacion=N'Por revisar' THEN 1 END) PorRevisar,COUNT(CASE WHEN Clase<>N'Factura' THEN 1 END) Notas FROM #F;
 END;
 IF @Vista=N'Recepciones'
 BEGIN
  IF @Estado IS NOT NULL AND @Estado NOT IN(N'Procesado',N'Repetido',N'Sin factura',N'Error') THROW 51303,N'El estado de consulta no es válido.',1;
  SELECT r.* INTO #R FROM dbo.CnRadianRecepcion r WHERE (@Desde IS NULL OR r.Fecha>=@Desde) AND (@Hasta IS NULL OR r.Fecha<DATEADD(day,1,@Hasta)) AND (@Estado IS NULL OR r.Estado=@Estado) AND (@Q IS NULL OR r.Remitente LIKE @B OR r.Asunto LIKE @B OR r.Detalle LIKE @B OR EXISTS(SELECT 1 FROM dbo.CnRadianRecepcionFactura x JOIN dbo.CnRadianFactura f ON f.Id=x.FacturaId WHERE x.RecepcionId=r.Id AND (f.Numero LIKE @B OR f.EmisorNombre LIKE @B)));
  SELECT f.Id _FacturaId,r.Fecha [Recibido],r.Origen [Llegó por],r.Remitente [Remitente],r.Asunto [Asunto],CASE WHEN ISNULL(f.Cuantas,0)=0 THEN N'' WHEN f.Cuantas=1 THEN f.Numero ELSE CONCAT(f.Numero,N' y ',f.Cuantas-1,N' más') END [Factura],r.Estado [Estado],r.Detalle [Detalle] FROM #R r OUTER APPLY(SELECT MIN(f.Id) Id,MIN(f.Numero) Numero,COUNT(*) Cuantas FROM dbo.CnRadianRecepcionFactura x JOIN dbo.CnRadianFactura f ON f.Id=x.FacturaId WHERE x.RecepcionId=r.Id)f ORDER BY r.Fecha DESC,r.Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM #R;
  SELECT COUNT(*) Correos,COUNT(CASE WHEN Estado=N'Error' THEN 1 END) Errores,COUNT(CASE WHEN Estado=N'Sin factura' THEN 1 END) SinFactura FROM #R;
 END;
 IF @Vista IN(N'Monitor',N'Recepciones') BEGIN SELECT Activo,Usuario,UltimaLectura,UltimoResultado,UltimoError,Proxima,CONVERT(bit,CASE WHEN Turno IS NOT NULL AND TurnoDesde>DATEADD(minute,-10,SYSDATETIMEOFFSET()) THEN 1 ELSE 0 END) Leyendo FROM dbo.CnRadianBuzon;RETURN;END;
 SELECT f.*,d.Codigo Comprobante FROM dbo.vw_Cn_Radian f LEFT JOIN dbo.vw_Cn_Documento d ON d.Id=f.DocumentoId WHERE f.Id=@Id;
 SELECT Linea,Codigo,Descripcion,Cantidad,Unidad,Precio,Iva,Valor FROM dbo.CnRadianLinea WHERE FacturaId=@Id ORDER BY Linea;
 SELECT Retencion,Codigo,Nombre,Base,Tasa,Valor FROM dbo.CnRadianImpuesto WHERE FacturaId=@Id ORDER BY Orden;
 SELECT Id,Nombre,Tipo,Tamano FROM dbo.CnRadianArchivo WHERE FacturaId=@Id ORDER BY Tipo,Id;
 SELECT v.Grave,v.Texto FROM dbo.vw_Cn_Radian f CROSS APPLY(VALUES(CONVERT(bit,1),CONVERT(nvarchar(300),f.Problema+N'.')),(0,CASE WHEN f.TerceroId IS NULL THEN N'El proveedor no está creado en los terceros contables.' END),(0,CASE WHEN f.Pdf IS NULL THEN N'No llegó la representación en PDF.' END),(0,CASE WHEN f.Moneda<>N'COP' THEN N'La factura está en '+f.Moneda+N'.' END))v(Grave,Texto) WHERE f.Id=@Id AND v.Texto IS NOT NULL;
 SELECT r.Fecha,r.Origen,r.Remitente,r.Asunto,r.Estado FROM dbo.CnRadianRecepcionFactura x JOIN dbo.CnRadianRecepcion r ON r.Id=x.RecepcionId WHERE x.FacturaId=@Id ORDER BY r.Fecha,r.Id;
 SELECT o.Id,o.Clase,o.Numero,o.Fecha,o.Total FROM dbo.CnRadianFactura f JOIN dbo.CnRadianFactura o ON o.Id<>f.Id AND o.EmisorNit=f.EmisorNit AND (o.CufeAfectado=f.Cufe OR f.CufeAfectado=o.Cufe) WHERE f.Id=@Id ORDER BY o.Fecha,o.Id;
 SELECT e.Codigo,dbo.fn_Cn_RadianEvento(e.Codigo) Nombre,e.Motivo,e.Nota,e.Fecha,u.Nombre Usuario FROM dbo.CnRadianEvento e LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=e.UsuarioId WHERE e.FacturaId=@Id ORDER BY e.Id;
END;
GO
-- Simula los eventos en una factura ficticia. Solo escribe en CnRadianEvento: no genera archivos ni se comunica con la DIAN.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_RadianSimular @UsuarioId int,@Id int,@Accion nvarchar(20),@Motivo nvarchar(80)=NULL,@Nota nvarchar(500)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @A nvarchar(20)=CASE WHEN @Accion IN(N'Aceptar',N'Reclamar') THEN N'Aprobar' ELSE N'Editar' END,@Externa int=@@TRANCOUNT,@M nvarchar(400);EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.radian',@A;
 BEGIN TRY
  IF @Accion IS NULL OR @Accion NOT IN(N'Acuse',N'Recibo',N'Aceptar',N'Reclamar',N'Reiniciar') THROW 51303,N'El evento no es válido.',1;
  SELECT @Motivo=NULLIF(LTRIM(RTRIM(@Motivo)),N''),@Nota=NULLIF(LTRIM(RTRIM(@Nota)),N'');
  BEGIN TRAN;DECLARE @Fic bit,@Clase nvarchar(15),@Forma nvarchar(10),@Codigo char(3)=CASE @Accion WHEN N'Acuse' THEN '030' WHEN N'Recibo' THEN '032' WHEN N'Aceptar' THEN '033' WHEN N'Reclamar' THEN '031' END;
  SELECT @Fic=Ficticia,@Clase=Clase,@Forma=FormaPago FROM dbo.CnRadianFactura WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id;
  IF @Fic IS NULL THROW 51303,N'La factura no existe.',1;
  IF @Fic=0 THROW 51303,N'Los eventos solo se simulan en facturas ficticias. Esta factura es real.',1;
  IF @Accion=N'Reiniciar' DELETE dbo.CnRadianEvento WHERE FacturaId=@Id;
  ELSE
  BEGIN
   IF @Clase<>N'Factura' THROW 51303,N'Las notas no llevan estos eventos.',1;
   IF ISNULL(@Forma,N'')<>N'Crédito' THROW 51303,N'Los eventos aplican a facturas a crédito.',1;
   SELECT @M=N'Primero hay que resolver lo que está por revisar: '+Problema+N'.' FROM dbo.vw_Cn_Radian WHERE Id=@Id AND Problema IS NOT NULL;IF @M IS NOT NULL THROW 51303,@M,1;
   IF EXISTS(SELECT 1 FROM dbo.CnRadianEvento WHERE FacturaId=@Id AND Codigo=@Codigo) THROW 51303,N'Ese evento ya está registrado en la simulación.',1;
   IF EXISTS(SELECT 1 FROM dbo.CnRadianEvento WHERE FacturaId=@Id AND Codigo IN('031','033')) THROW 51303,N'La factura ya fue aceptada o reclamada en la simulación.',1;
   IF @Codigo<>'030' AND NOT EXISTS(SELECT 1 FROM dbo.CnRadianEvento WHERE FacturaId=@Id AND Codigo='030') THROW 51303,N'Falta el acuse de recibo.',1;
   IF @Codigo IN('031','033') AND NOT EXISTS(SELECT 1 FROM dbo.CnRadianEvento WHERE FacturaId=@Id AND Codigo='032') THROW 51303,N'Falta el recibo del bien o servicio.',1;
   IF @Codigo='031' AND (@Motivo IS NULL OR @Motivo NOT IN(N'Documento con inconsistencias',N'Mercancía no entregada totalmente',N'Mercancía no entregada parcialmente',N'Servicio no prestado')) THROW 51303,N'Selecciona el motivo del reclamo.',1;
   INSERT dbo.CnRadianEvento(FacturaId,Codigo,Motivo,Nota,UsuarioId) VALUES(@Id,@Codigo,CASE WHEN @Codigo='031' THEN @Motivo END,@Nota,@UsuarioId);
  END;
  EXEC dbo.usp_Cn_Auditar @UsuarioId,N'RadianSimulacion',@Id,@Accion,@Motivo,@Nota;COMMIT;SELECT @Id Id;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  IF @Externa=0 BEGIN DECLARE @E nvarchar(500)=LEFT(ERROR_MESSAGE(),500),@R int=ISNULL(@Id,0);EXEC dbo.usp_Cn_Auditar @UsuarioId,N'RadianSimulacion',@R,N'Error',@E,@Accion;END;
  THROW;
 END CATCH;
END;
GO
-- Retira todo lo ficticio, con sus eventos y su auditoría. Nunca toca una factura real.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_RadianQuitarFicticias @UsuarioId int AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.radian',N'Anular';BEGIN TRAN;
 SELECT Id INTO #F FROM dbo.CnRadianFactura WITH(UPDLOCK,HOLDLOCK) WHERE Ficticia=1;
 SELECT DISTINCT x.RecepcionId Id INTO #R FROM dbo.CnRadianRecepcionFactura x JOIN #F f ON f.Id=x.FacturaId WHERE NOT EXISTS(SELECT 1 FROM dbo.CnRadianRecepcionFactura o WHERE o.RecepcionId=x.RecepcionId AND o.FacturaId NOT IN(SELECT Id FROM #F));
 DELETE dbo.CnAuditoria WHERE Entidad=N'RadianSimulacion';DELETE dbo.CnRadianEvento WHERE FacturaId IN(SELECT Id FROM #F);
 DELETE dbo.CnRadianRecepcionFactura WHERE FacturaId IN(SELECT Id FROM #F);DELETE dbo.CnRadianRecepcion WHERE Id IN(SELECT Id FROM #R);
 DELETE dbo.CnRadianArchivo WHERE FacturaId IN(SELECT Id FROM #F);DELETE dbo.CnRadianLinea WHERE FacturaId IN(SELECT Id FROM #F);DELETE dbo.CnRadianImpuesto WHERE FacturaId IN(SELECT Id FROM #F);DELETE dbo.CnRadianFactura WHERE Id IN(SELECT Id FROM #F);
 COMMIT;SELECT COUNT(*) Retiradas FROM #F;
END;
GO
-- Guardar la cuenta, tomar el turno de lectura, avanzar y soltar. El turno evita dos lecturas a la vez.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_RadianBuzon @UsuarioId int,@Accion nvarchar(20),@Automatico bit=0,@Turno uniqueidentifier=NULL,@Version binary(8)=NULL,@Datos nvarchar(max)=N'{}' AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @Ahora datetimeoffset=SYSDATETIMEOFFSET(),@Externa int=@@TRANCOUNT,@A nvarchar(20)=CASE WHEN @Accion IN(N'Guardar',N'Probar') THEN N'Editar' ELSE N'Crear' END;
 IF @Accion IS NULL OR @Accion NOT IN(N'Guardar',N'Probar',N'Tomar',N'Avanzar',N'Soltar') THROW 51303,N'La acción del buzón no es válida.',1;
 -- La lectura programada no tiene usuario; solo puede tomar turno, avanzar y soltar.
 IF ISNULL(@Automatico,0)=0 OR @Accion IN(N'Guardar',N'Probar') EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.radian',@A;
 IF ISJSON(@Datos)<>1 THROW 51303,N'Los datos del buzón no son válidos.',1;
 BEGIN TRY
  IF @Accion=N'Probar' BEGIN IF NOT EXISTS(SELECT 1 FROM dbo.CnRadianBuzon) THROW 51303,N'Guarda primero la cuenta de correo.',1;SELECT Servidor,Puerto,Seguridad,Usuario,ClaveProtegida,Carpeta,LeerDesde,UidValidity,UltimoUid FROM dbo.CnRadianBuzon;RETURN;END;
  IF @Accion=N'Guardar'
  BEGIN
   DECLARE @Servidor nvarchar(200)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Servidor'))),N''),@Puerto int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Puerto')),@Seg nvarchar(15)=JSON_VALUE(@Datos,'$.Seguridad'),@Cuenta nvarchar(200)=NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Usuario'))),N''),@Carpeta nvarchar(200)=ISNULL(NULLIF(LTRIM(RTRIM(JSON_VALUE(@Datos,'$.Carpeta'))),N''),N'INBOX'),@Leer date=TRY_CONVERT(date,JSON_VALUE(@Datos,'$.LeerDesde')),@Min int=TRY_CONVERT(int,JSON_VALUE(@Datos,'$.Minutos')),@Activo bit=CASE WHEN JSON_VALUE(@Datos,'$.Activo')=N'true' THEN 1 ELSE 0 END,@Clave nvarchar(max);
   SELECT @Clave=NULLIF(ClaveProtegida,N'') FROM OPENJSON(@Datos) WITH(ClaveProtegida nvarchar(max));
   IF @Servidor IS NULL OR @Servidor LIKE N'%[/ @]%' THROW 51303,N'Escribe el servidor de correo, por ejemplo imap.gmail.com.',1;
   IF @Puerto IS NULL OR @Puerto NOT BETWEEN 1 AND 65535 THROW 51303,N'El puerto no es válido.',1;
   IF @Seg IS NULL OR @Seg NOT IN(N'SslOnConnect',N'StartTls') THROW 51303,N'Selecciona una conexión segura.',1;
   IF @Cuenta IS NULL THROW 51303,N'Escribe el correo que recibe las facturas.',1;
   IF @Leer IS NULL OR @Leer<'20190101' OR @Leer>CONVERT(date,@Ahora) THROW 51303,N'Indica desde qué fecha leer; no puede ser futura.',1;
   IF @Min IS NULL OR @Min NOT BETWEEN 5 AND 1440 THROW 51303,N'La lectura automática se programa entre 5 y 1.440 minutos.',1;
   BEGIN TRAN;DECLARE @Existe bit=0,@Cambia bit=0,@Otra bit=0;
   SELECT @Existe=1,@Cambia=CASE WHEN Servidor<>@Servidor OR Usuario<>@Cuenta THEN 1 ELSE 0 END,@Otra=CASE WHEN Servidor<>@Servidor OR Usuario<>@Cuenta OR Carpeta<>@Carpeta OR LeerDesde<>@Leer THEN 1 ELSE 0 END FROM dbo.CnRadianBuzon WITH(UPDLOCK,HOLDLOCK) WHERE Id=1;
   IF @Existe=1 AND NOT EXISTS(SELECT 1 FROM dbo.CnRadianBuzon WHERE Id=1 AND Version=@Version) THROW 51304,N'La configuración cambió. Recarga la página.',1;
   IF @Clave IS NULL AND (@Existe=0 OR @Cambia=1) THROW 51303,N'Escribe la contraseña de esta cuenta. Al cambiar el servidor o el correo se pide de nuevo.',1;
   IF @Existe=0 INSERT dbo.CnRadianBuzon(Id,Activo,Servidor,Puerto,Seguridad,Usuario,ClaveProtegida,Carpeta,LeerDesde,Minutos,Proxima,UsuarioId) VALUES(1,@Activo,@Servidor,@Puerto,@Seg,@Cuenta,@Clave,@Carpeta,@Leer,@Min,@Ahora,@UsuarioId);
   ELSE UPDATE dbo.CnRadianBuzon SET Activo=@Activo,Servidor=@Servidor,Puerto=@Puerto,Seguridad=@Seg,Usuario=@Cuenta,ClaveProtegida=ISNULL(@Clave,ClaveProtegida),Carpeta=@Carpeta,LeerDesde=@Leer,Minutos=@Min,Proxima=@Ahora,UsuarioId=@UsuarioId,Turno=NULL,TurnoDesde=NULL,UltimoError=NULL,UidValidity=CASE WHEN @Otra=1 THEN NULL ELSE UidValidity END,UltimoUid=CASE WHEN @Otra=1 THEN NULL ELSE UltimoUid END WHERE Id=1;
   DECLARE @Det nvarchar(max)=(SELECT @Servidor Servidor,@Puerto Puerto,@Cuenta Cuenta,@Carpeta Carpeta,@Leer LeerDesde,@Min Minutos,@Activo Activo,CONVERT(bit,CASE WHEN @Clave IS NULL THEN 0 ELSE 1 END) CambioClave FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);EXEC dbo.usp_Cn_Auditar @UsuarioId,N'RadianBuzon',1,N'Guardar',NULL,@Det;
   COMMIT;SELECT 1 Id;RETURN;
  END;
  IF @Accion=N'Tomar'
  BEGIN
   IF ISNULL(@Automatico,0)=0
   BEGIN
    IF NOT EXISTS(SELECT 1 FROM dbo.CnRadianBuzon) THROW 51303,N'Configura primero el buzón que recibe las facturas.',1;
    IF EXISTS(SELECT 1 FROM dbo.CnRadianBuzon WHERE Turno IS NOT NULL AND TurnoDesde>DATEADD(minute,-10,@Ahora)) THROW 51303,N'El buzón se está leyendo en este momento. Espera un momento y actualiza la página.',1;
   END;
   DECLARE @T uniqueidentifier=NEWID();
   UPDATE dbo.CnRadianBuzon SET Turno=@T,TurnoDesde=@Ahora WHERE Id=1 AND (Turno IS NULL OR TurnoDesde<=DATEADD(minute,-10,@Ahora)) AND (@Automatico=0 OR (Activo=1 AND ISNULL(Proxima,@Ahora)<=@Ahora));
   SELECT Turno,Servidor,Puerto,Seguridad,Usuario,ClaveProtegida,Carpeta,LeerDesde,UidValidity,UltimoUid FROM dbo.CnRadianBuzon WHERE Turno=@T;RETURN;
  END;
  IF NOT EXISTS(SELECT 1 FROM dbo.CnRadianBuzon WHERE Turno=@Turno) THROW 51304,N'La lectura perdió su turno porque la configuración cambió o tardó demasiado. Vuelve a leer el buzón.',1;
  IF @Accion=N'Avanzar' BEGIN UPDATE dbo.CnRadianBuzon SET UidValidity=TRY_CONVERT(bigint,JSON_VALUE(@Datos,'$.UidValidity')),UltimoUid=TRY_CONVERT(bigint,JSON_VALUE(@Datos,'$.Uid')),TurnoDesde=@Ahora WHERE Turno=@Turno;SELECT 1 Id;RETURN;END;
  DECLARE @Err nvarchar(500)=NULLIF(JSON_VALUE(@Datos,'$.Error'),N''),@Previo nvarchar(500);SELECT @Previo=UltimoError FROM dbo.CnRadianBuzon WHERE Id=1;
  UPDATE dbo.CnRadianBuzon SET Turno=NULL,TurnoDesde=NULL,UltimaLectura=@Ahora,UltimoResultado=CASE WHEN @Err IS NULL THEN LEFT(JSON_VALUE(@Datos,'$.Resultado'),300) ELSE UltimoResultado END,UltimoError=@Err,Proxima=CASE WHEN JSON_VALUE(@Datos,'$.Faltan')=N'true' THEN @Ahora ELSE DATEADD(minute,Minutos,@Ahora) END WHERE Turno=@Turno;
  -- El mismo error no se repite en cada lectura programada.
  IF @Err IS NOT NULL AND @Err<>ISNULL(@Previo,N'') EXEC dbo.usp_Cn_Auditar @UsuarioId,N'RadianBuzon',1,N'Error',@Err,@Datos;
  SELECT 1 Id;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  IF @Externa=0 AND @Accion=N'Guardar' BEGIN DECLARE @E nvarchar(500)=LEFT(ERROR_MESSAGE(),500),@Limpio nvarchar(max)=JSON_MODIFY(@Datos,'$.ClaveProtegida',NULL);EXEC dbo.usp_Cn_Auditar @UsuarioId,N'RadianBuzon',1,N'Error',@E,@Limpio;END;
  THROW;
 END CATCH;
END;
GO
-- Recibe los adjuntos de un correo (o de una carga manual), extrae los documentos electrónicos y los registra una sola vez por CUFE.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_RadianRecibir @UsuarioId int,@Turno uniqueidentifier=NULL,@Automatico bit=0,@Paquete nvarchar(max) AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;DECLARE @Externa int=@@TRANCOUNT;
 IF @Turno IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnRadianBuzon WHERE Turno=@Turno) THROW 51304,N'La lectura perdió su turno porque la configuración cambió o tardó demasiado. Vuelve a leer el buzón.',1;
 IF ISNULL(@Automatico,0)=0 OR @Turno IS NULL EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.radian',N'Crear';
 IF ISJSON(@Paquete)<>1 THROW 51303,N'La recepción no es válida.',1;
 DECLARE @Origen nvarchar(10),@Cuenta nvarchar(200),@Carpeta nvarchar(200),@Uv bigint,@Uid bigint,@Mid nvarchar(400),@De nvarchar(300),@Asunto nvarchar(500),@Fecha datetimeoffset,@Aviso nvarchar(500),@Rec int,@Estado nvarchar(15),@Detalle nvarchar(1000),@Nuevas int=0,@Vistas int=0,@Malas int=0;
 SELECT @Origen=Origen,@Cuenta=Cuenta,@Carpeta=Carpeta,@Uv=UidValidity,@Uid=Uid,@Mid=LEFT(MessageId,400),@De=LEFT(Remitente,300),@Asunto=LEFT(Asunto,500),@Fecha=ISNULL(Fecha,SYSDATETIMEOFFSET()),@Aviso=NULLIF(LEFT(Aviso,500),N'') FROM OPENJSON(@Paquete) WITH(Origen nvarchar(10),Cuenta nvarchar(200),Carpeta nvarchar(200),UidValidity bigint,Uid bigint,MessageId nvarchar(max),Remitente nvarchar(max),Asunto nvarchar(max),Fecha datetimeoffset,Aviso nvarchar(max));
 IF @Origen IS NULL OR @Origen NOT IN(N'Correo',N'Archivo') OR (@Origen=N'Correo' AND (@Uid IS NULL OR @Uv IS NULL OR @Cuenta IS NULL OR @Carpeta IS NULL)) THROW 51303,N'La recepción no indica su origen.',1;
 BEGIN TRY
  CREATE TABLE #A(Orden int IDENTITY PRIMARY KEY,Grupo int NOT NULL,Nombre nvarchar(200) NOT NULL,Tipo nvarchar(5) NOT NULL,Contenido varbinary(max) NOT NULL,Doc xml NULL,Raiz nvarchar(60) NULL);
  INSERT #A(Grupo,Nombre,Tipo,Contenido) SELECT ISNULL(Grupo,0),LEFT(ISNULL(Nombre,N'archivo'),200),LOWER(Tipo),Contenido FROM OPENJSON(@Paquete,'$.Archivos') WITH(Grupo int,Nombre nvarchar(max),Tipo nvarchar(5),Contenido varbinary(max)) WHERE LOWER(Tipo) IN(N'xml',N'pdf') AND DATALENGTH(Contenido)>0;
  DELETE #A WHERE Tipo=N'pdf' AND CHARINDEX(0x25504446,SUBSTRING(Contenido,1,1024))=0;
  UPDATE #A SET Doc=TRY_CONVERT(xml,Contenido) WHERE Tipo=N'xml';UPDATE #A SET Raiz=Doc.value('local-name((/*)[1])','nvarchar(60)') WHERE Doc IS NOT NULL;
  -- Un documento por archivo: suelto o dentro del contenedor que entrega el proveedor con la validación de la DIAN.
  CREATE TABLE #D(Orden int PRIMARY KEY,Grupo int NOT NULL,Archivo nvarchar(200) NOT NULL,Doc xml NULL,Resp xml NULL,Cod nvarchar(10) NULL,CodFecha nvarchar(40) NULL,Clase nvarchar(15) NULL,Cufe varchar(100) NULL,Numero nvarchar(50) NULL,FacturaId int NULL,Problema nvarchar(300) NULL);
  WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc,'urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2' AS cac)
  INSERT #D(Orden,Grupo,Archivo,Doc,Resp,Cod,CodFecha) SELECT a.Orden,a.Grupo,a.Nombre,CASE WHEN a.Raiz=N'AttachedDocument' THEN dbo.fn_Cn_RadianXml(a.Doc.value('(/*/cac:Attachment/cac:ExternalReference/cbc:Description/text())[1]','nvarchar(max)')) ELSE a.Doc END,
   CASE WHEN a.Raiz=N'AttachedDocument' THEN dbo.fn_Cn_RadianXml(a.Doc.value('(/*/cac:ParentDocumentLineReference/cac:DocumentReference/cac:Attachment/cac:ExternalReference/cbc:Description/text())[1]','nvarchar(max)')) ELSE (SELECT TOP(1) r.Doc FROM #A r WHERE r.Grupo=a.Grupo AND r.Raiz=N'ApplicationResponse' ORDER BY r.Orden) END,
   a.Doc.value('(/*/cac:ParentDocumentLineReference/cac:DocumentReference/cac:ResultOfVerification/cbc:ValidationResultCode/text())[1]','nvarchar(10)'),a.Doc.value('(/*/cac:ParentDocumentLineReference/cac:DocumentReference/cac:ResultOfVerification/cbc:ValidationDate/text())[1]','nvarchar(40)')
  FROM #A a WHERE a.Raiz IN(N'AttachedDocument',N'Invoice',N'CreditNote',N'DebitNote');
  WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc)
  UPDATE #D SET Clase=CASE Doc.value('local-name((/*)[1])','nvarchar(60)') WHEN N'Invoice' THEN N'Factura' WHEN N'CreditNote' THEN N'Nota crédito' WHEN N'DebitNote' THEN N'Nota débito' END,Cufe=LOWER(LTRIM(RTRIM(Doc.value('(/*/cbc:UUID/text())[1]','varchar(100)')))),Numero=LTRIM(RTRIM(Doc.value('(/*/cbc:ID/text())[1]','nvarchar(50)')));
  -- El contenedor de un evento (acuse, aceptación) no es una factura.
  DELETE #D WHERE Doc IS NOT NULL AND Clase IS NULL;
  UPDATE #D SET Problema=N'el contenido no se pudo leer' WHERE Doc IS NULL;UPDATE #D SET Problema=N'no trae número o CUFE' WHERE Problema IS NULL AND (NULLIF(Cufe,'') IS NULL OR NULLIF(Numero,N'') IS NULL);
  -- El mismo documento puede venir suelto y en su contenedor: se conserva el que trae validación.
  DELETE d FROM(SELECT ROW_NUMBER() OVER(PARTITION BY Cufe ORDER BY CASE WHEN Resp IS NULL AND Cod IS NULL THEN 1 ELSE 0 END,Orden) n FROM #D WHERE Problema IS NULL)d WHERE d.n>1;
  BEGIN TRAN;
  DECLARE @O int=0,@Doc xml,@Resp xml,@Clase nvarchar(15),@Cufe varchar(100),@Numero nvarchar(50),@Cod nvarchar(10),@CodF nvarchar(40),@F int,@Nit nvarchar(50),@Nombre nvarchar(250),@FF date,@Total decimal(18,2);
  WHILE 1=1
  BEGIN
   SELECT TOP(1) @O=Orden,@Doc=Doc,@Resp=Resp,@Clase=Clase,@Cufe=Cufe,@Numero=Numero,@Cod=Cod,@CodF=CodFecha FROM #D WHERE Orden>@O AND Problema IS NULL ORDER BY Orden;IF @@ROWCOUNT=0 BREAK;
   SET @F=NULL;SELECT @F=Id FROM dbo.CnRadianFactura WITH(UPDLOCK,HOLDLOCK) WHERE Cufe=@Cufe;
   IF @F IS NOT NULL SET @Vistas+=1;
   ELSE
   BEGIN
    WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc,'urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2' AS cac)
    SELECT @Nit=dbo.fn_Cn_RadianNit(@Doc.value('(/*/cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID/text())[1]','nvarchar(100)')),@Nombre=LEFT(LTRIM(RTRIM(@Doc.value('(/*/cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:RegistrationName/text(),/*/cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName/text(),/*/cac:AccountingSupplierParty/cac:Party/cac:PartyName/cbc:Name/text())[1]','nvarchar(400)'))),250),
     @FF=TRY_CONVERT(date,LEFT(@Doc.value('(/*/cbc:IssueDate/text())[1]','nvarchar(40)'),10)),@Total=TRY_CONVERT(decimal(28,8),@Doc.value('(/*/cac:LegalMonetaryTotal/cbc:PayableAmount/text(),/*/cac:RequestedMonetaryTotal/cbc:PayableAmount/text())[1]','nvarchar(40)'));
    IF @Nit IS NULL OR NULLIF(@Nombre,N'') IS NULL OR @FF IS NULL OR @Total IS NULL BEGIN UPDATE #D SET Problema=N'le falta el proveedor, la fecha o el total' WHERE Orden=@O;CONTINUE;END;
    WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc,'urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2' AS cac)
    INSERT dbo.CnRadianFactura(Cufe,Clase,TipoCodigo,Numero,Fecha,Hora,Vence,FormaPago,Moneda,EmisorNit,EmisorDv,EmisorNombre,EmisorCorreo,EmisorCiudad,AdquirenteNit,AdquirenteNombre,Subtotal,Descuento,Cargo,Impuestos,Total,OrdenCompra,FacturaAfectada,CufeAfectado,Nota,ValidacionCodigo,ValidacionTexto,ValidacionFecha,ValidacionCufe,Recibida)
    SELECT @Cufe,@Clase,@Doc.value('(/*/cbc:InvoiceTypeCode/text(),/*/cbc:CreditNoteTypeCode/text())[1]','nvarchar(10)'),@Numero,@FF,LEFT(@Doc.value('(/*/cbc:IssueTime/text())[1]','nvarchar(40)'),8),
     TRY_CONVERT(date,LEFT(@Doc.value('(/*/cbc:DueDate/text(),/*/cac:PaymentMeans/cbc:PaymentDueDate/text())[1]','nvarchar(40)'),10)),CASE @Doc.value('(/*/cac:PaymentMeans/cbc:ID/text())[1]','nvarchar(10)') WHEN N'1' THEN N'Contado' WHEN N'2' THEN N'Crédito' END,ISNULL(@Doc.value('(/*/cbc:DocumentCurrencyCode/text())[1]','nvarchar(5)'),N'COP'),
     @Nit,LEFT(@Doc.value('(/*/cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID/@schemeID)[1]','nvarchar(10)'),2),@Nombre,LEFT(@Doc.value('(/*/cac:AccountingSupplierParty/cac:Party/cac:Contact/cbc:ElectronicMail/text())[1]','nvarchar(400)'),200),LEFT(@Doc.value('(/*/cac:AccountingSupplierParty/cac:Party/cac:PhysicalLocation/cac:Address/cbc:CityName/text())[1]','nvarchar(200)'),100),
     dbo.fn_Cn_RadianNit(@Doc.value('(/*/cac:AccountingCustomerParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID/text(),/*/cac:AccountingCustomerParty/cac:Party/cac:PartyIdentification/cbc:ID/text())[1]','nvarchar(100)')),LEFT(@Doc.value('(/*/cac:AccountingCustomerParty/cac:Party/cac:PartyTaxScheme/cbc:RegistrationName/text(),/*/cac:AccountingCustomerParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName/text())[1]','nvarchar(400)'),250),
     ISNULL(TRY_CONVERT(decimal(28,8),@Doc.value('(/*/cac:LegalMonetaryTotal/cbc:LineExtensionAmount/text(),/*/cac:RequestedMonetaryTotal/cbc:LineExtensionAmount/text())[1]','nvarchar(40)')),0),ISNULL(TRY_CONVERT(decimal(28,8),@Doc.value('(/*/cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount/text(),/*/cac:RequestedMonetaryTotal/cbc:AllowanceTotalAmount/text())[1]','nvarchar(40)')),0),ISNULL(TRY_CONVERT(decimal(28,8),@Doc.value('(/*/cac:LegalMonetaryTotal/cbc:ChargeTotalAmount/text(),/*/cac:RequestedMonetaryTotal/cbc:ChargeTotalAmount/text())[1]','nvarchar(40)')),0),0,@Total,
     LEFT(@Doc.value('(/*/cac:OrderReference/cbc:ID/text())[1]','nvarchar(200)'),50),LEFT(@Doc.value('(/*/cac:BillingReference/cac:InvoiceDocumentReference/cbc:ID/text())[1]','nvarchar(200)'),50),LOWER(@Doc.value('(/*/cac:BillingReference/cac:InvoiceDocumentReference/cbc:UUID/text())[1]','varchar(100)')),LEFT(@Doc.value('(/*/cbc:Note/text())[1]','nvarchar(max)'),1000),
     ISNULL(@Resp.value('(/*/cac:DocumentResponse/cac:Response/cbc:ResponseCode/text())[1]','nvarchar(10)'),@Cod),LEFT(@Resp.value('(/*/cac:DocumentResponse/cac:Response/cbc:Description/text())[1]','nvarchar(max)'),300),TRY_CONVERT(date,LEFT(ISNULL(@Resp.value('(/*/cbc:IssueDate/text())[1]','nvarchar(40)'),@CodF),10)),LOWER(@Resp.value('(/*/cac:DocumentResponse/cac:DocumentReference/cbc:UUID/text())[1]','varchar(100)')),@Fecha;
    SET @F=SCOPE_IDENTITY();SET @Nuevas+=1;
    WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc,'urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2' AS cac)
    INSERT dbo.CnRadianLinea(FacturaId,Linea,Codigo,Descripcion,Cantidad,Unidad,Precio,Iva,Valor) SELECT @F,ROW_NUMBER() OVER(ORDER BY n.x),LEFT(n.x.value('(cac:Item/cac:SellersItemIdentification/cbc:ID/text(),cac:Item/cac:StandardItemIdentification/cbc:ID/text())[1]','nvarchar(200)'),60),LEFT(ISNULL(n.x.value('(cac:Item/cbc:Description/text())[1]','nvarchar(max)'),N'Sin descripción'),500),
     ISNULL(TRY_CONVERT(decimal(28,8),q.x.value('(text())[1]','nvarchar(40)')),0),LEFT(q.x.value('(@unitCode)[1]','nvarchar(20)'),10),ISNULL(TRY_CONVERT(decimal(28,8),n.x.value('(cac:Price/cbc:PriceAmount/text())[1]','nvarchar(40)')),0),TRY_CONVERT(decimal(9,4),n.x.value('(cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory[cac:TaxScheme/cbc:ID="01"]/cbc:Percent/text())[1]','nvarchar(40)')),ISNULL(TRY_CONVERT(decimal(28,8),n.x.value('(cbc:LineExtensionAmount/text())[1]','nvarchar(40)')),0)
    FROM @Doc.nodes('(/*/cac:InvoiceLine,/*/cac:CreditNoteLine,/*/cac:DebitNoteLine)') n(x) OUTER APPLY n.x.nodes('(cbc:InvoicedQuantity,cbc:CreditedQuantity,cbc:DebitedQuantity)[1]') q(x);
    WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc,'urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2' AS cac)
    INSERT dbo.CnRadianImpuesto(FacturaId,Orden,Retencion,Codigo,Nombre,Base,Tasa,Valor) SELECT @F,ROW_NUMBER() OVER(ORDER BY z.R,z.Cod,z.Tasa),z.R,z.Cod,ISNULL(z.Nom,N'Impuesto'),z.Base,z.Tasa,z.Valor FROM(SELECT i.R,i.Cod,MAX(i.Nom) Nom,SUM(i.Base) Base,i.Tasa,SUM(i.Valor) Valor FROM(
     SELECT CONVERT(bit,CASE WHEN n.x.value('local-name(..)','nvarchar(40)')=N'WithholdingTaxTotal' THEN 1 ELSE 0 END) R,n.x.value('(cac:TaxCategory/cac:TaxScheme/cbc:ID/text())[1]','nvarchar(10)') Cod,LEFT(n.x.value('(cac:TaxCategory/cac:TaxScheme/cbc:Name/text())[1]','nvarchar(200)'),60) Nom,ISNULL(TRY_CONVERT(decimal(28,8),n.x.value('(cbc:TaxableAmount/text())[1]','nvarchar(40)')),0) Base,TRY_CONVERT(decimal(9,4),n.x.value('(cac:TaxCategory/cbc:Percent/text())[1]','nvarchar(40)')) Tasa,ISNULL(TRY_CONVERT(decimal(28,8),n.x.value('(cbc:TaxAmount/text())[1]','nvarchar(40)')),0) Valor
     FROM @Doc.nodes('(/*/cac:TaxTotal/cac:TaxSubtotal,/*/cac:WithholdingTaxTotal/cac:TaxSubtotal)') n(x))i GROUP BY i.R,i.Cod,i.Tasa)z;
    UPDATE dbo.CnRadianFactura SET Impuestos=ISNULL((SELECT SUM(Valor) FROM dbo.CnRadianImpuesto WHERE FacturaId=@F AND Retencion=0),0) WHERE Id=@F;
   END;
   UPDATE #D SET FacturaId=@F WHERE Orden=@O;
  END;
  -- Archivos. Un PDF se relaciona si el correo o su ZIP trae un solo documento, o si su nombre contiene el número.
  DECLARE @Docs int=(SELECT COUNT(*) FROM #D WHERE FacturaId IS NOT NULL);
  INSERT dbo.CnRadianArchivo(FacturaId,Nombre,Tipo,Tamano,Huella,Contenido) SELECT x.FacturaId,x.Nombre,x.Tipo,DATALENGTH(x.Contenido),x.Huella,CASE WHEN x.Tipo=N'xml' THEN COMPRESS(x.Contenido) ELSE x.Contenido END FROM(
   SELECT d.FacturaId,a.Nombre,a.Tipo,a.Contenido,h.Huella,ROW_NUMBER() OVER(PARTITION BY d.FacturaId,h.Huella ORDER BY a.Orden) n FROM #D d JOIN #A a ON a.Orden=d.Orden OR (a.Tipo=N'pdf' AND (@Docs=1 OR (a.Grupo=d.Grupo AND (SELECT COUNT(*) FROM #D o WHERE o.Grupo=d.Grupo)=1) OR REPLACE(REPLACE(a.Nombre,N'-',N''),N' ',N'') LIKE N'%'+REPLACE(REPLACE(REPLACE(REPLACE(d.Numero,N'-',N''),N' ',N''),N'[',N''),N'_',N'')+N'[^0-9]%'))
   CROSS APPLY(SELECT CONVERT(binary(32),HASHBYTES('SHA2_256',a.Contenido)) Huella)h WHERE d.FacturaId IS NOT NULL)x WHERE x.n=1 AND NOT EXISTS(SELECT 1 FROM dbo.CnRadianArchivo e WHERE e.FacturaId=x.FacturaId AND e.Huella=x.Huella);
  -- Una validación que llega después completa la factura ya registrada.
  WITH XMLNAMESPACES('urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2' AS cbc,'urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2' AS cac)
  UPDATE f SET ValidacionCodigo=ISNULL(d.Resp.value('(/*/cac:DocumentResponse/cac:Response/cbc:ResponseCode/text())[1]','nvarchar(10)'),d.Cod),ValidacionTexto=LEFT(d.Resp.value('(/*/cac:DocumentResponse/cac:Response/cbc:Description/text())[1]','nvarchar(max)'),300),ValidacionFecha=TRY_CONVERT(date,LEFT(ISNULL(d.Resp.value('(/*/cbc:IssueDate/text())[1]','nvarchar(40)'),d.CodFecha),10)),ValidacionCufe=LOWER(d.Resp.value('(/*/cac:DocumentResponse/cac:DocumentReference/cbc:UUID/text())[1]','varchar(100)')) FROM dbo.CnRadianFactura f JOIN #D d ON d.FacturaId=f.Id WHERE f.ValidacionCodigo IS NULL AND (d.Resp IS NOT NULL OR d.Cod IS NOT NULL);
  SELECT @Malas=COUNT(*) FROM #D WHERE Problema IS NOT NULL;
  SELECT @Detalle=LEFT(CONCAT_WS(N' ',@Aviso,(SELECT STRING_AGG(CONVERT(nvarchar(max),Archivo+N': '+Problema+N'.'),N' ') FROM #D WHERE Problema IS NOT NULL),(SELECT STRING_AGG(CONVERT(nvarchar(max),Nombre+N': no es un XML válido.'),N' ') FROM #A WHERE Tipo=N'xml' AND Doc IS NULL),CASE WHEN @Vistas>0 THEN CONCAT(@Vistas,N' documento(s) ya estaban registrados.') END,CASE WHEN NOT EXISTS(SELECT 1 FROM #D) AND @Aviso IS NULL THEN CASE WHEN EXISTS(SELECT 1 FROM #A WHERE Raiz=N'ApplicationResponse') THEN N'Es una respuesta o un evento de la DIAN, no una factura.' ELSE N'El adjunto no contiene el XML de una factura electrónica.' END END),1000);
  SET @Estado=CASE WHEN @Malas>0 OR @Aviso IS NOT NULL OR (@Nuevas+@Vistas=0 AND EXISTS(SELECT 1 FROM #A WHERE Tipo=N'xml' AND Doc IS NULL)) THEN N'Error' WHEN @Nuevas>0 THEN N'Procesado' WHEN @Vistas>0 THEN N'Repetido' ELSE N'Sin factura' END;
  IF @Uid IS NOT NULL SELECT @Rec=Id FROM dbo.CnRadianRecepcion WITH(UPDLOCK,HOLDLOCK) WHERE Cuenta=@Cuenta AND Carpeta=@Carpeta AND UidValidity=@Uv AND Uid=@Uid;
  IF @Rec IS NULL BEGIN INSERT dbo.CnRadianRecepcion(Origen,Cuenta,Carpeta,UidValidity,Uid,MessageId,Remitente,Asunto,Fecha,UsuarioId,Estado,Detalle) VALUES(@Origen,@Cuenta,@Carpeta,@Uv,@Uid,@Mid,@De,@Asunto,@Fecha,@UsuarioId,@Estado,NULLIF(@Detalle,N''));SET @Rec=SCOPE_IDENTITY();END
  -- Al releer un correo ya procesado se conserva su primer resultado.
  ELSE IF NOT(@Estado=N'Repetido') UPDATE dbo.CnRadianRecepcion SET Estado=@Estado,Detalle=NULLIF(@Detalle,N'') WHERE Id=@Rec;
  INSERT dbo.CnRadianRecepcionFactura(RecepcionId,FacturaId) SELECT DISTINCT @Rec,d.FacturaId FROM #D d WHERE d.FacturaId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnRadianRecepcionFactura x WHERE x.RecepcionId=@Rec AND x.FacturaId=d.FacturaId);
  COMMIT;SELECT @Rec Id,@Estado Estado,@Detalle Detalle,@Nuevas Nuevas,@Vistas Repetidas,(SELECT MIN(FacturaId) FROM #D) FacturaId;
 END TRY
 BEGIN CATCH
  DECLARE @E nvarchar(500)=LEFT(ERROR_MESSAGE(),500),@Tec nvarchar(max)=CONCAT(ERROR_PROCEDURE(),N', línea ',ERROR_LINE(),N', código ',ERROR_NUMBER(),N'. Correo UID ',@Uid,N' · ',@Asunto),@Num int=ERROR_NUMBER();IF XACT_STATE()<>0 ROLLBACK;
  IF @Externa>0 OR @Num IN(1205,1222,-2) THROW;
  -- Un correo dañado queda señalado y no detiene la lectura de los demás.
  SET @Rec=NULL;IF @Uid IS NOT NULL SELECT @Rec=Id FROM dbo.CnRadianRecepcion WHERE Cuenta=@Cuenta AND Carpeta=@Carpeta AND UidValidity=@Uv AND Uid=@Uid;
  IF @Rec IS NULL BEGIN INSERT dbo.CnRadianRecepcion(Origen,Cuenta,Carpeta,UidValidity,Uid,MessageId,Remitente,Asunto,Fecha,UsuarioId,Estado,Detalle) VALUES(@Origen,@Cuenta,@Carpeta,@Uv,@Uid,@Mid,@De,@Asunto,@Fecha,@UsuarioId,N'Error',N'No se pudo registrar: '+@E);SET @Rec=SCOPE_IDENTITY();END ELSE UPDATE dbo.CnRadianRecepcion SET Estado=N'Error',Detalle=N'No se pudo registrar: '+@E WHERE Id=@Rec;
  EXEC dbo.usp_Cn_Auditar @UsuarioId,N'RadianRecepcion',@Rec,N'Error',@E,@Tec;
  SELECT @Rec Id,N'Error' Estado,N'No se pudo registrar: '+@E Detalle,0 Nuevas,0 Repetidas,CONVERT(int,NULL) FacturaId;
 END CATCH;
END;
GO
