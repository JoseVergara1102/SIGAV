-- SIGAV Contabilidad: estructura propia. El libro (CnMovimiento) no se edita ni se borra: se corrige con documentos de reversión.
IF DB_NAME()<>N'SigavContabilidad' THROW 51300,N'Esta estructura pertenece a SigavContabilidad.',1;
GO
IF OBJECT_ID(N'dbo.CnAuditoria',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CnAuditoria(Id bigint IDENTITY PRIMARY KEY,Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Entidad nvarchar(30) NOT NULL,RegistroId int NOT NULL,Operacion nvarchar(30) NOT NULL,Motivo nvarchar(500) NULL,Detalle nvarchar(max) NULL);
 CREATE INDEX IX_CnAuditoria_Registro ON dbo.CnAuditoria(Entidad,RegistroId);
 CREATE TABLE dbo.CnParametro(Clave nvarchar(40) PRIMARY KEY,Nombre nvarchar(150) NOT NULL,Valor nvarchar(200) NULL,Ayuda nvarchar(300) NOT NULL,Orden int NOT NULL);
 CREATE TABLE dbo.CnCuenta(Id int IDENTITY PRIMARY KEY,Codigo varchar(20) NOT NULL UNIQUE,Nombre nvarchar(250) NOT NULL,PadreId int NULL REFERENCES dbo.CnCuenta(Id),Nivel int NOT NULL,Clase AS LEFT(Codigo,1) PERSISTED,
  Detalle bit NOT NULL,Naturaleza char(1) NOT NULL CHECK(Naturaleza IN('D','C')),Tipo nvarchar(20) NOT NULL DEFAULT N'General' CHECK(Tipo IN(N'General',N'PorCobrar',N'PorPagar',N'Inventario',N'Caja',N'Banco',N'Impuesto',N'Retencion',N'Diferido',N'ActivoFijo',N'Anticipo',N'Ingreso',N'Costo',N'Gasto')),
  ExigeCentro bit NOT NULL DEFAULT 0,ExigeDocumento bit NOT NULL DEFAULT 0,ExigeBase bit NOT NULL DEFAULT 0,ExigeAuxiliar bit NOT NULL DEFAULT 0,Tasa decimal(12,6) NULL,BloqueadaHasta date NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion NOT NULL);
 CREATE INDEX IX_CnCuenta_Padre ON dbo.CnCuenta(PadreId);
 CREATE TABLE dbo.CnTercero(Id int IDENTITY PRIMARY KEY,TipoIdentificacion nvarchar(10) NOT NULL,Identificacion nvarchar(50) NOT NULL UNIQUE,DigitoVerificacion tinyint NULL,Nombre nvarchar(250) NOT NULL,Correo nvarchar(150) NULL,Telefono nvarchar(60) NULL,Direccion nvarchar(250) NULL,Ciudad nvarchar(100) NULL,
  EsCliente bit NOT NULL DEFAULT 0,EsProveedor bit NOT NULL DEFAULT 0,GranContribuyente bit NOT NULL DEFAULT 0,Autorretenedor bit NOT NULL DEFAULT 0,DiasCredito int NOT NULL DEFAULT 30 CHECK(DiasCredito BETWEEN 0 AND 720),Activo bit NOT NULL DEFAULT 1,OrigenId int NULL,Version rowversion NOT NULL);
 CREATE UNIQUE INDEX UX_CnTercero_Origen ON dbo.CnTercero(OrigenId) WHERE OrigenId IS NOT NULL;
 CREATE INDEX IX_CnTercero_Nombre ON dbo.CnTercero(Nombre);
 CREATE TABLE dbo.CnCentro(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(20) NOT NULL UNIQUE,Nombre nvarchar(150) NOT NULL,PadreId int NULL REFERENCES dbo.CnCentro(Id),Detalle bit NOT NULL DEFAULT 1,Activo bit NOT NULL DEFAULT 1,OrigenId int NULL,Version rowversion NOT NULL);
 CREATE TABLE dbo.CnTipoDocumento(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(10) NOT NULL UNIQUE,Nombre nvarchar(150) NOT NULL,Clase nvarchar(20) NOT NULL DEFAULT N'Nota' CHECK(Clase IN(N'Nota',N'Recaudo',N'Egreso',N'Causacion',N'Factura',N'Radicacion',N'Glosa',N'Inventario',N'Nomina',N'Diferido',N'Apertura',N'Cierre',N'Reversion')),
  Consecutivo int NOT NULL DEFAULT 0,ReversionId int NULL REFERENCES dbo.CnTipoDocumento(Id),Manual bit NOT NULL DEFAULT 1,Activo bit NOT NULL DEFAULT 1,OrigenId int NULL,Version rowversion NOT NULL);
 CREATE TABLE dbo.CnAuxiliar(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(100) NOT NULL,Nombre nvarchar(150) NOT NULL,Activo bit NOT NULL DEFAULT 1,OrigenId int NULL,Version rowversion NOT NULL);
 CREATE UNIQUE INDEX UX_CnAuxiliar_Origen ON dbo.CnAuxiliar(OrigenId) WHERE OrigenId IS NOT NULL;
 CREATE UNIQUE INDEX UX_CnAuxiliar_Codigo ON dbo.CnAuxiliar(Codigo) WHERE OrigenId IS NULL;
 CREATE TABLE dbo.CnCuentaBancaria(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(30) NOT NULL UNIQUE,Nombre nvarchar(150) NOT NULL,Tipo nvarchar(15) NOT NULL CHECK(Tipo IN(N'Banco',N'Caja',N'CajaMenor')),Numero nvarchar(50) NULL,CuentaId int NOT NULL UNIQUE REFERENCES dbo.CnCuenta(Id),ConciliaDesde int NOT NULL,Activo bit NOT NULL DEFAULT 1,Version rowversion NOT NULL);
 CREATE TABLE dbo.CnConcepto(Id int IDENTITY PRIMARY KEY,Codigo nvarchar(20) NOT NULL UNIQUE,Nombre nvarchar(150) NOT NULL,CuentaId int NOT NULL REFERENCES dbo.CnCuenta(Id),CuentaPagarId int NULL REFERENCES dbo.CnCuenta(Id),IvaTasa decimal(9,4) NOT NULL DEFAULT 0,CuentaIvaId int NULL REFERENCES dbo.CnCuenta(Id),
  RetencionTasa decimal(9,4) NOT NULL DEFAULT 0,RetencionBase decimal(18,2) NOT NULL DEFAULT 0,CuentaRetencionId int NULL REFERENCES dbo.CnCuenta(Id),IcaTasa decimal(9,4) NOT NULL DEFAULT 0,IcaBase decimal(18,2) NOT NULL DEFAULT 0,CuentaIcaId int NULL REFERENCES dbo.CnCuenta(Id),Activo bit NOT NULL DEFAULT 1,Version rowversion NOT NULL);
 CREATE TABLE dbo.CnPeriodo(Id int PRIMARY KEY CHECK(Id%100 BETWEEN 1 AND 12 AND Id/100 BETWEEN 2000 AND 2099),Estado nvarchar(10) NOT NULL DEFAULT N'Abierto' CHECK(Estado IN(N'Abierto',N'Cerrado')),Cerrado datetimeoffset NULL,UsuarioId int NULL,Motivo nvarchar(500) NULL,Version rowversion NOT NULL);
 -- PeriodoId admite AAAA00 (apertura) y AAAA13 (cierre anual), además de los meses.
 CREATE TABLE dbo.CnDocumento(Id int IDENTITY PRIMARY KEY,TipoId int NOT NULL REFERENCES dbo.CnTipoDocumento(Id),Numero nvarchar(20) NULL,PeriodoId int NOT NULL,Fecha date NOT NULL,TerceroId int NOT NULL REFERENCES dbo.CnTercero(Id),Detalle nvarchar(1000) NOT NULL,Estado nvarchar(15) NOT NULL DEFAULT N'Borrador' CHECK(Estado IN(N'Borrador',N'Contabilizado',N'Reversado',N'Descartado')),
  Total decimal(19,4) NOT NULL DEFAULT 0,Origen nvarchar(20) NOT NULL DEFAULT N'Manual' CHECK(Origen IN(N'Manual',N'Importado',N'Tesoreria',N'Causacion',N'Diferido',N'Conciliacion',N'Cierre',N'Inventario',N'Nomina',N'Asistencial')),ClaveHecho nvarchar(130) NULL,ReversaDeId int NULL REFERENCES dbo.CnDocumento(Id),ReversadoPorId int NULL REFERENCES dbo.CnDocumento(Id),
  Solicitud uniqueidentifier NULL,OrigenId int NULL,HuellaOrigen bigint NULL,UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),ContabilizadoPor int NULL,Contabilizado datetimeoffset NULL,Motivo nvarchar(500) NULL,Version rowversion NOT NULL,
  CONSTRAINT CK_CnDocumento_Numero CHECK(Estado IN(N'Borrador',N'Descartado') OR Numero IS NOT NULL));
 CREATE UNIQUE INDEX UX_CnDocumento_Numero ON dbo.CnDocumento(TipoId,Numero) WHERE Numero IS NOT NULL;
 CREATE UNIQUE INDEX UX_CnDocumento_Solicitud ON dbo.CnDocumento(Solicitud) WHERE Solicitud IS NOT NULL;
 CREATE UNIQUE INDEX UX_CnDocumento_Origen ON dbo.CnDocumento(OrigenId) WHERE OrigenId IS NOT NULL;
 CREATE INDEX IX_CnDocumento_Clave ON dbo.CnDocumento(ClaveHecho) WHERE ClaveHecho IS NOT NULL;
 CREATE INDEX IX_CnDocumento_Fecha ON dbo.CnDocumento(Fecha DESC,Id DESC) INCLUDE(Estado,TipoId,TerceroId,Origen);
 CREATE INDEX IX_CnDocumento_Pendiente ON dbo.CnDocumento(PeriodoId) WHERE Estado=N'Borrador';
 CREATE TABLE dbo.CnLinea(Id int IDENTITY PRIMARY KEY,DocumentoId int NOT NULL REFERENCES dbo.CnDocumento(Id),Linea int NOT NULL,CuentaId int NOT NULL REFERENCES dbo.CnCuenta(Id),TerceroId int NOT NULL REFERENCES dbo.CnTercero(Id),CentroId int NULL REFERENCES dbo.CnCentro(Id),AuxiliarId int NULL REFERENCES dbo.CnAuxiliar(Id),Valor decimal(19,4) NOT NULL,Detalle nvarchar(300) NULL,
  DocRef nvarchar(50) NULL,FechaRef date NULL,Vence date NULL,Base decimal(19,4) NULL,Tasa decimal(18,8) NULL,MedioPago nvarchar(20) NULL CHECK(MedioPago IN(N'Efectivo',N'Cheque',N'Consignacion',N'Transferencia',N'Tarjeta',N'Otro')),RefPago nvarchar(60) NULL,CONSTRAINT UX_CnLinea UNIQUE(DocumentoId,Linea));
 CREATE TABLE dbo.CnMovimiento(Id bigint IDENTITY PRIMARY KEY WITH(DATA_COMPRESSION=PAGE),DocumentoId int NOT NULL REFERENCES dbo.CnDocumento(Id),Linea int NOT NULL,Fecha date NOT NULL,PeriodoId int NOT NULL,CuentaId int NOT NULL REFERENCES dbo.CnCuenta(Id),TerceroId int NOT NULL REFERENCES dbo.CnTercero(Id),CentroId int NULL REFERENCES dbo.CnCentro(Id),AuxiliarId int NULL REFERENCES dbo.CnAuxiliar(Id),Valor decimal(19,4) NOT NULL,Detalle nvarchar(300) NULL,
  DocRef nvarchar(50) NULL,FechaRef date NULL,Vence date NULL,Base decimal(19,4) NULL,Tasa decimal(18,8) NULL,MedioPago nvarchar(20) NULL,RefPago nvarchar(60) NULL);
 CREATE INDEX IX_CnMovimiento_Documento ON dbo.CnMovimiento(DocumentoId,Linea) WITH(DATA_COMPRESSION=PAGE);
 CREATE INDEX IX_CnMovimiento_Cuenta ON dbo.CnMovimiento(CuentaId,Fecha,Id) INCLUDE(Valor,TerceroId,CentroId,PeriodoId) WITH(DATA_COMPRESSION=PAGE);
 CREATE INDEX IX_CnMovimiento_Referencia ON dbo.CnMovimiento(CuentaId,TerceroId,DocRef) INCLUDE(Valor,Fecha,FechaRef,Vence) WHERE DocRef IS NOT NULL WITH(DATA_COMPRESSION=PAGE);
 CREATE INDEX IX_CnMovimiento_Base ON dbo.CnMovimiento(CuentaId,PeriodoId) INCLUDE(TerceroId,Base,Tasa,Valor) WHERE Base IS NOT NULL WITH(DATA_COMPRESSION=PAGE);
 CREATE TABLE dbo.CnDiferido(Id int IDENTITY PRIMARY KEY,Nombre nvarchar(200) NOT NULL,TerceroId int NOT NULL REFERENCES dbo.CnTercero(Id),CuentaDiferidoId int NOT NULL REFERENCES dbo.CnCuenta(Id),CuentaResultadoId int NOT NULL REFERENCES dbo.CnCuenta(Id),CentroId int NULL REFERENCES dbo.CnCentro(Id),DocRef nvarchar(50) NULL,Valor decimal(18,2) NOT NULL CHECK(Valor>0),Cuotas int NOT NULL CHECK(Cuotas BETWEEN 1 AND 120),Inicio int NOT NULL,Estado nvarchar(15) NOT NULL DEFAULT N'Activo' CHECK(Estado IN(N'Activo',N'Anulado')),UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Version rowversion NOT NULL);
 CREATE TABLE dbo.CnDiferidoCuota(Id int IDENTITY PRIMARY KEY,DiferidoId int NOT NULL REFERENCES dbo.CnDiferido(Id),Numero int NOT NULL,PeriodoId int NOT NULL,Valor decimal(18,2) NOT NULL,DocumentoId int NULL REFERENCES dbo.CnDocumento(Id),CONSTRAINT UX_CnDiferidoCuota UNIQUE(DiferidoId,Numero));
 CREATE TABLE dbo.CnConciliacion(Id int IDENTITY PRIMARY KEY,CuentaBancariaId int NOT NULL REFERENCES dbo.CnCuentaBancaria(Id),PeriodoId int NOT NULL REFERENCES dbo.CnPeriodo(Id),SaldoExtracto decimal(18,2) NOT NULL,Estado nvarchar(10) NOT NULL DEFAULT N'Abierta' CHECK(Estado IN(N'Abierta',N'Cerrada')),Observacion nvarchar(500) NULL,UsuarioId int NOT NULL,Creado datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Cerrada datetimeoffset NULL,Version rowversion NOT NULL,CONSTRAINT UX_CnConciliacion UNIQUE(CuentaBancariaId,PeriodoId));
 CREATE TABLE dbo.CnExtracto(Id int IDENTITY PRIMARY KEY,ConciliacionId int NOT NULL REFERENCES dbo.CnConciliacion(Id),Fecha date NOT NULL,Descripcion nvarchar(250) NOT NULL,Referencia nvarchar(60) NULL,Valor decimal(18,2) NOT NULL CHECK(Valor<>0));
 CREATE TABLE dbo.CnCruce(Id int IDENTITY PRIMARY KEY,ConciliacionId int NOT NULL REFERENCES dbo.CnConciliacion(Id),Grupo uniqueidentifier NOT NULL,ExtractoId int NULL REFERENCES dbo.CnExtracto(Id),MovimientoId bigint NULL REFERENCES dbo.CnMovimiento(Id),Automatico bit NOT NULL,CONSTRAINT CK_CnCruce CHECK((ExtractoId IS NULL AND MovimientoId IS NOT NULL) OR (ExtractoId IS NOT NULL AND MovimientoId IS NULL)));
 CREATE UNIQUE INDEX UX_CnCruce_Extracto ON dbo.CnCruce(ExtractoId) WHERE ExtractoId IS NOT NULL;
 CREATE UNIQUE INDEX UX_CnCruce_Movimiento ON dbo.CnCruce(MovimientoId) WHERE MovimientoId IS NOT NULL;
 CREATE TABLE dbo.CnRegla(Id int IDENTITY PRIMARY KEY,Origen nvarchar(20) NOT NULL CHECK(Origen IN(N'Asistencial',N'Inventario',N'Nomina')),Hecho nvarchar(20) NOT NULL,Nombre nvarchar(150) NOT NULL,TipoDocumentoId int NULL REFERENCES dbo.CnTipoDocumento(Id),ReversaHecho nvarchar(20) NULL,Automatica bit NOT NULL DEFAULT 0,Activo bit NOT NULL DEFAULT 1,Version rowversion NOT NULL,CONSTRAINT UX_CnRegla UNIQUE(Origen,Hecho));
 CREATE TABLE dbo.CnReglaCuenta(Id int IDENTITY PRIMARY KEY,ReglaId int NOT NULL REFERENCES dbo.CnRegla(Id),Componente nvarchar(40) NOT NULL,Clave nvarchar(60) NOT NULL DEFAULT N'*',CuentaDebitoId int NULL REFERENCES dbo.CnCuenta(Id),CuentaCreditoId int NULL REFERENCES dbo.CnCuenta(Id),Version rowversion NOT NULL,CONSTRAINT UX_CnReglaCuenta UNIQUE(ReglaId,Componente,Clave),CONSTRAINT CK_CnReglaCuenta CHECK(CuentaDebitoId IS NOT NULL OR CuentaCreditoId IS NOT NULL));
 CREATE TABLE dbo.CnHecho(Id int IDENTITY PRIMARY KEY,Origen nvarchar(20) NOT NULL,Hecho nvarchar(20) NOT NULL,Clave nvarchar(80) NOT NULL,Fecha date NOT NULL,Total decimal(19,4) NOT NULL,Datos nvarchar(max) NOT NULL,Huella varbinary(32) NOT NULL,Estado nvarchar(15) NOT NULL DEFAULT N'Pendiente' CHECK(Estado IN(N'Pendiente',N'Contabilizado',N'Error',N'Omitido')),Mensaje nvarchar(1000) NULL,DocumentoId int NULL REFERENCES dbo.CnDocumento(Id),Intentos int NOT NULL DEFAULT 0,Recibido datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),Procesado datetimeoffset NULL,UsuarioId int NOT NULL,Version rowversion NOT NULL,CONSTRAINT UX_CnHecho UNIQUE(Origen,Hecho,Clave));
 CREATE INDEX IX_CnHecho_Estado ON dbo.CnHecho(Estado,Fecha);
 CREATE TABLE dbo.CnExogena(Id int IDENTITY PRIMARY KEY,Formato nvarchar(10) NOT NULL,Concepto nvarchar(10) NOT NULL,Nombre nvarchar(250) NOT NULL,CuentaId int NULL REFERENCES dbo.CnCuenta(Id),Columna nvarchar(60) NULL,Medida nvarchar(10) NOT NULL DEFAULT N'Neto' CHECK(Medida IN(N'Debito',N'Credito',N'Neto',N'Saldo')),Activo bit NOT NULL DEFAULT 1,Version rowversion NOT NULL);
 CREATE TABLE dbo.CnCarga(Id int IDENTITY PRIMARY KEY,Fecha datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(),UsuarioId int NOT NULL,Documentos int NOT NULL,Lineas int NOT NULL,Nuevos int NOT NULL,Cambiados int NOT NULL,HastaFecha date NULL,Diferencias int NOT NULL,Resumen nvarchar(max) NOT NULL);
 CREATE TABLE dbo.CnControlCarga(Id int IDENTITY PRIMARY KEY,CargaId int NOT NULL REFERENCES dbo.CnCarga(Id),PeriodoId int NOT NULL,Lineas int NOT NULL,DebitoOrigen decimal(19,4) NOT NULL,DebitoSigav decimal(19,4) NOT NULL,CuentasConDiferencia int NOT NULL);
END;
GO
IF OBJECT_ID(N'dbo.vw_Cn_Saldo',N'V') IS NULL EXEC(N'CREATE VIEW dbo.vw_Cn_Saldo WITH SCHEMABINDING AS
SELECT PeriodoId,CuentaId,TerceroId,CentroId,SUM(CASE WHEN Valor>0 THEN Valor ELSE 0 END) Debito,SUM(CASE WHEN Valor<0 THEN -Valor ELSE 0 END) Credito,SUM(Valor) Valor,COUNT_BIG(*) Lineas FROM dbo.CnMovimiento GROUP BY PeriodoId,CuentaId,TerceroId,CentroId;');
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.vw_Cn_Saldo') AND index_id=1) CREATE UNIQUE CLUSTERED INDEX UX_vw_Cn_Saldo ON dbo.vw_Cn_Saldo(CuentaId,PeriodoId,TerceroId,CentroId) WITH(DATA_COMPRESSION=PAGE);
GO
CREATE OR ALTER VIEW dbo.vw_Cn_Usuario AS SELECT idCliente Id,COALESCE(NULLIF(nombre,N''),usuario) Nombre FROM SigavSeguridad.dbo.Usuarios;
GO
-- Cada cuenta con todos sus niveles superiores, incluida ella misma.
CREATE OR ALTER VIEW dbo.vw_Cn_Ruta AS
WITH r AS(SELECT Id CuentaId,Id AncestroId,PadreId FROM dbo.CnCuenta UNION ALL SELECT r.CuentaId,p.Id,p.PadreId FROM r JOIN dbo.CnCuenta p ON p.Id=r.PadreId) SELECT CuentaId,AncestroId FROM r;
GO
CREATE OR ALTER VIEW dbo.vw_Cn_Documento AS
SELECT d.*,t.Codigo TipoCodigo,t.Nombre Tipo,t.Clase,CASE WHEN d.Numero IS NULL THEN N'Borrador '+CONVERT(nvarchar(12),d.Id) ELSE t.Codigo+N'-'+d.Numero END Codigo,x.Identificacion,x.Nombre Tercero FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId JOIN dbo.CnTercero x ON x.Id=d.TerceroId;
GO
CREATE OR ALTER TRIGGER dbo.tr_CnMovimiento_Inmutable ON dbo.CnMovimiento AFTER UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;IF NOT EXISTS(SELECT 1 FROM deleted) RETURN;
 -- Única salida del libro: usp_Cn_QuitarHecho, que retira comprobantes de Nómina con el periodo abierto.
 IF SESSION_CONTEXT(N'Cn.Quitar') IS NOT NULL AND NOT EXISTS(SELECT 1 FROM inserted) AND NOT EXISTS(SELECT 1 FROM deleted x JOIN dbo.CnDocumento d ON d.Id=x.DocumentoId WHERE d.Origen<>N'Nomina') RETURN;
 IF SESSION_CONTEXT(N'Cn.Carga') IS NULL OR EXISTS(SELECT 1 FROM deleted x JOIN dbo.CnDocumento d ON d.Id=x.DocumentoId WHERE d.OrigenId IS NULL AND d.Origen<>N'Importado') THROW 51303,N'El libro contable no se edita ni se borra. Corrige con un documento de reversión.',1;
END;
GO
CREATE OR ALTER TRIGGER dbo.tr_CnDocumento_Inmutable ON dbo.CnDocumento AFTER UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;IF SESSION_CONTEXT(N'Cn.Carga') IS NOT NULL RETURN;
 IF EXISTS(SELECT 1 FROM deleted a LEFT JOIN inserted b ON b.Id=a.Id WHERE a.Estado IN(N'Contabilizado',N'Reversado') AND (b.Id IS NULL OR b.TipoId<>a.TipoId OR b.Numero<>a.Numero OR b.Fecha<>a.Fecha OR b.PeriodoId<>a.PeriodoId OR b.TerceroId<>a.TerceroId OR b.Total<>a.Total OR b.Detalle<>a.Detalle OR (b.Estado NOT IN(N'Contabilizado',N'Reversado') AND NOT(b.Estado=N'Descartado' AND a.Origen=N'Nomina' AND SESSION_CONTEXT(N'Cn.Quitar') IS NOT NULL))))
  THROW 51303,N'Un documento contabilizado no se modifica ni se elimina. Usa la reversión.',1;
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_Digito(@Nit nvarchar(50)) RETURNS tinyint WITH SCHEMABINDING AS
BEGIN
 IF @Nit IS NULL OR @Nit=N'' OR LEN(@Nit)>15 OR @Nit LIKE N'%[^0-9]%' RETURN NULL;
 DECLARE @R varchar(15)=REVERSE(@Nit),@S int=0;
 SELECT @S=SUM(CONVERT(int,SUBSTRING(@R,n,1))*p) FROM(VALUES(1,3),(2,7),(3,13),(4,17),(5,19),(6,23),(7,29),(8,37),(9,41),(10,43),(11,47),(12,53),(13,59),(14,67),(15,71))x(n,p) WHERE n<=LEN(@R);
 SET @S=@S%11;RETURN CASE WHEN @S>1 THEN 11-@S ELSE @S END;
END;
GO
CREATE OR ALTER FUNCTION dbo.fn_Cn_Parametro(@Clave nvarchar(40)) RETURNS nvarchar(200) AS BEGIN RETURN(SELECT Valor FROM dbo.CnParametro WHERE Clave=@Clave);END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Acceso @UsuarioId int,@Modulo nvarchar(80),@Accion nvarchar(20)=N'Consultar' AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM SigavSeguridad.dbo.NavModulos WHERE Codigo=N'con' AND (Activo=0 OR Implementado=0)) THROW 51301,N'Contabilidad está deshabilitada.',1;
 IF NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Usuarios u JOIN SigavSeguridad.dbo.Roles r ON r.idRol=u.idRol JOIN SigavSeguridad.dbo.NavPermisos p ON p.RolId=r.idRol JOIN SigavSeguridad.dbo.NavModulos m ON m.Id=p.ModuloId
 WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND u.usuario COLLATE Latin1_General_100_BIN2=N'admin' AND r.nombre COLLATE Latin1_General_100_BIN2=N'Administrador' AND m.Codigo=@Modulo AND m.Activo=1 AND m.Implementado=1 AND p.Consultar=1
 AND CASE @Accion WHEN N'Consultar' THEN p.Consultar WHEN N'Crear' THEN p.Crear WHEN N'Editar' THEN p.Editar WHEN N'Aprobar' THEN p.Aprobar WHEN N'Anular' THEN p.Anular WHEN N'Exportar' THEN p.Exportar ELSE 0 END=1)
 THROW 51301,N'No tienes permiso para esta operación de Contabilidad.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Bloqueo AS
BEGIN
 DECLARE @R int;EXEC @R=sys.sp_getapplock @Resource=N'SIGAV.Contabilidad.Operacion',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
 IF @R<0 THROW 51302,N'Hay otra operación contable en curso. Inténtalo nuevamente.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Auditar @UsuarioId int,@Entidad nvarchar(30),@Id int,@Operacion nvarchar(30),@Motivo nvarchar(500)=NULL,@Detalle nvarchar(max)=NULL AS
BEGIN SET NOCOUNT ON;INSERT dbo.CnAuditoria(UsuarioId,Entidad,RegistroId,Operacion,Motivo,Detalle) VALUES(@UsuarioId,@Entidad,@Id,@Operacion,@Motivo,@Detalle);END;
GO
INSERT dbo.CnParametro(Clave,Nombre,Valor,Ayuda,Orden) SELECT v.* FROM(VALUES
(N'LibroOficial',N'Libro oficial en SIGAV',N'No',N'«No»: SIGAV trabaja en paralelo y el libro oficial sigue en el sistema de origen. Cambia a «Sí» solo después del corte.',1),
(N'EmpresaNit',N'Identificación de la empresa',NULL,N'Tercero que recibe el resultado en el cierre anual.',2),
(N'CuentaUtilidad',N'Cuenta de utilidad del ejercicio',NULL,N'Recibe el resultado positivo en el cierre anual.',3),
(N'CuentaPerdida',N'Cuenta de pérdida del ejercicio',NULL,N'Recibe el resultado negativo en el cierre anual.',4),
(N'CuentaAnticipoCliente',N'Anticipos recibidos',NULL,N'Se usa en recaudos sin factura.',5),
(N'CuentaAnticipoProveedor',N'Anticipos entregados',NULL,N'Se usa en pagos sin factura.',6),
(N'CuentaProveedor',N'Cuenta por pagar predeterminada',NULL,N'Se usa cuando el concepto no indica su propia cuenta por pagar.',7),
(N'TipoRecaudo',N'Documento de recaudo',N'01',N'Código del tipo de documento para recaudos.',8),
(N'TipoPago',N'Documento de pago',N'02',N'Código del tipo de documento para pagos.',9),
(N'TipoCausacion',N'Documento de causación',N'23',N'Código del tipo de documento para facturas de proveedor.',10),
(N'TipoDiferido',N'Documento de amortización',N'40',N'Código del tipo de documento para diferidos.',11),
(N'TipoCierre',N'Documento de cierre anual',N'CA',N'Código del tipo de documento para el cierre del año.',12))v(Clave,Nombre,Valor,Ayuda,Orden) WHERE NOT EXISTS(SELECT 1 FROM dbo.CnParametro p WHERE p.Clave=v.Clave);
IF NOT EXISTS(SELECT 1 FROM dbo.CnTipoDocumento WHERE Codigo=N'CA') INSERT dbo.CnTipoDocumento(Codigo,Nombre,Clase,Manual) VALUES(N'CA',N'Cierre anual',N'Cierre',0);
IF NOT EXISTS(SELECT 1 FROM dbo.CnTipoDocumento WHERE Codigo=N'SI') INSERT dbo.CnTipoDocumento(Codigo,Nombre,Clase,Manual) VALUES(N'SI',N'Apertura importada',N'Apertura',0);
GO
