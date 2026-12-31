-- Ampliación aditiva e idempotente de gestión laboral. No modifica registros existentes.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.ThVacacion',N'U') IS NULL
CREATE TABLE dbo.ThVacacion(
 Id int IDENTITY PRIMARY KEY,EmpleadoId int NOT NULL REFERENCES dbo.ThEmpleado(Id),
 CausacionInicio date NOT NULL,CausacionFin date NOT NULL,Inicio date NOT NULL,Fin date NOT NULL,Reintegro date NOT NULL,
 DiasHabiles decimal(6,2) NOT NULL,Observaciones nvarchar(1000) NULL,Estado nvarchar(30) NOT NULL,
 RegistradoPorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Fecha datetimeoffset NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT CK_ThVacacion_Fechas CHECK(CausacionFin>=CausacionInicio AND Fin>=Inicio AND Reintegro>Fin AND DiasHabiles>0),
 CONSTRAINT CK_ThVacacion_Estado CHECK(Estado IN(N'Pendiente',N'Aprobada',N'Anulada')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThVacacion') AND name=N'IX_ThVacacion_EmpleadoId_Inicio_Fin')
CREATE INDEX IX_ThVacacion_EmpleadoId_Inicio_Fin ON dbo.ThVacacion(EmpleadoId,Inicio,Fin);
IF OBJECT_ID(N'dbo.ThPrestamo',N'U') IS NULL
CREATE TABLE dbo.ThPrestamo(
 Id int IDENTITY PRIMARY KEY,EmpleadoId int NOT NULL REFERENCES dbo.ThEmpleado(Id),Tipo nvarchar(30) NOT NULL,
 Entidad nvarchar(150) NOT NULL,Referencia nvarchar(80) NOT NULL,MontoTotal decimal(16,2) NOT NULL,Cuotas int NOT NULL,ValorCuota decimal(16,2) NOT NULL,
 InicioDescuento date NOT NULL,Observaciones nvarchar(1000) NULL,Estado nvarchar(30) NOT NULL,
 RegistradoPorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Fecha datetimeoffset NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT CK_ThPrestamo_Valores CHECK(MontoTotal>0 AND ValorCuota>0 AND ValorCuota<=MontoTotal AND Cuotas BETWEEN 1 AND 600),
 CONSTRAINT CK_ThPrestamo_Tipo CHECK(Tipo IN(N'Prestamo',N'Libranza')),
 CONSTRAINT CK_ThPrestamo_Estado CHECK(Estado IN(N'Pendiente',N'Aprobada',N'Anulada')));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThPrestamo') AND name=N'IX_ThPrestamo_EmpleadoId_Entidad_Referencia')
CREATE UNIQUE INDEX IX_ThPrestamo_EmpleadoId_Entidad_Referencia ON dbo.ThPrestamo(EmpleadoId,Entidad,Referencia);
IF COL_LENGTH(N'dbo.ThPrestamo',N'Frecuencia') IS NULL
 ALTER TABLE dbo.ThPrestamo ADD ConceptoId int NULL,Frecuencia nvarchar(20) NOT NULL CONSTRAINT DF_ThPrestamo_Frecuencia DEFAULT N'CadaNomina',CONSTRAINT CK_ThPrestamo_Frecuencia CHECK(Frecuencia IN(N'CadaNomina',N'Mensual'));
IF OBJECT_ID(N'dbo.ThAbonoPrestamo',N'U') IS NULL
CREATE TABLE dbo.ThAbonoPrestamo(
 Id int IDENTITY PRIMARY KEY,PrestamoId int NOT NULL REFERENCES dbo.ThPrestamo(Id),FechaPago date NOT NULL,Valor decimal(16,2) NOT NULL,
 Referencia nvarchar(80) NOT NULL,Observacion nvarchar(500) NULL,RegistradoPorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),Anulado bit NOT NULL,Version rowversion NOT NULL,
 CONSTRAINT CK_ThAbonoPrestamo_Valor CHECK(Valor>0));
IF COL_LENGTH(N'dbo.ThAbonoPrestamo',N'DeNomina') IS NULL ALTER TABLE dbo.ThAbonoPrestamo ADD DeNomina bit NOT NULL CONSTRAINT DF_ThAbonoPrestamo_DeNomina DEFAULT 0;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThAbonoPrestamo') AND name=N'IX_ThAbonoPrestamo_PrestamoId_Referencia')
CREATE UNIQUE INDEX IX_ThAbonoPrestamo_PrestamoId_Referencia ON dbo.ThAbonoPrestamo(PrestamoId,Referencia) WHERE Anulado=0;
IF OBJECT_ID(N'dbo.ThCertificado',N'U') IS NULL
CREATE TABLE dbo.ThCertificado(
 Id int IDENTITY PRIMARY KEY,EmpleadoId int NOT NULL REFERENCES dbo.ThEmpleado(Id),Numero nvarchar(30) NOT NULL,Tipo nvarchar(100) NOT NULL,
 Titulo nvarchar(150) NOT NULL,Destinatario nvarchar(200) NULL,Contenido nvarchar(max) NOT NULL,Firmante nvarchar(150) NOT NULL,CargoFirmante nvarchar(150) NOT NULL,
 InstitucionJson nvarchar(max) NOT NULL,Fecha datetimeoffset NOT NULL,Anulado bit NOT NULL,EmitidoPorId int NOT NULL REFERENCES dbo.Usuarios(idCliente),
 SolicitudId int NULL REFERENCES dbo.ThSolicitudDocumento(Id),Version rowversion NOT NULL);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThCertificado') AND name=N'IX_ThCertificado_Numero')
CREATE UNIQUE INDEX IX_ThCertificado_Numero ON dbo.ThCertificado(Numero);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThCertificado') AND name=N'IX_ThCertificado_SolicitudId')
CREATE UNIQUE INDEX IX_ThCertificado_SolicitudId ON dbo.ThCertificado(SolicitudId) WHERE SolicitudId IS NOT NULL AND Anulado=0;

DECLARE @Motivos TABLE(Codigo nvarchar(30),Nombre nvarchar(100));
INSERT @Motivos VALUES(N'PERMISO_PERSONAL',N'Permiso personal'),(N'PERMISO_REMUNERADO',N'Permiso remunerado'),(N'PERMISO_NO_REMUNERADO',N'Permiso no remunerado'),
(N'INCAPACIDAD',N'Incapacidad'),(N'CALAMIDAD_FAMILIAR',N'Calamidad familiar'),(N'LICENCIA_LUTO',N'Licencia por luto'),(N'LICENCIA_MATERNIDAD',N'Licencia de maternidad'),
(N'LICENCIA_PATERNIDAD',N'Licencia de paternidad'),(N'CITA_MEDICA',N'Permiso para cita médica'),(N'OTRA_NOVEDAD',N'Otra novedad laboral');
INSERT dbo.ThMotivoAusencia(Codigo,Nombre,Activo)SELECT Codigo,Nombre,1 FROM @Motivos m WHERE NOT EXISTS(SELECT 1 FROM dbo.ThMotivoAusencia a WHERE a.Codigo=m.Codigo);

DECLARE @Padre int=(SELECT Id FROM dbo.NavModulos WHERE Codigo=N'th');
IF @Padre IS NULL THROW 50001,N'Instala primero la navegación de Talento Humano.',1;
DECLARE @Modulos TABLE(Codigo nvarchar(80),Nombre nvarchar(100),Controlador nvarchar(80),Icono nvarchar(40),Orden int);
INSERT @Modulos VALUES(N'th.novedades',N'Permisos, incapacidades y novedades',N'Novedades',N'contact-round',131),
(N'th.vacaciones',N'Períodos de vacaciones',N'Vacaciones',N'clock',132),
(N'th.prestamos',N'Préstamos y libranzas',N'Prestamos',N'folder',133),
(N'th.certificados',N'Certificados y cartas',N'Certificados',N'badge-check',134);
UPDATE m SET m.Nombre=n.Nombre,m.Area=N'TalentoHumano',m.Controlador=n.Controlador,m.Accion=N'Index',m.Implementado=1,m.Activo=1,m.Visible=1,m.Orden=n.Orden
FROM dbo.NavModulos m JOIN @Modulos n ON n.Codigo=m.Codigo WHERE m.Implementado=0 AND m.Controlador IS NULL;
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
SELECT Codigo,Nombre,NULL,Icono,@Padre,Orden,1,1,1,N'TalentoHumano',Controlador,N'Index' FROM @Modulos m WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos n WHERE n.Codigo=m.Codigo);
-- Las funciones nuevas se habilitan a Administración y Talento Humano; otros roles se configuran en Permisos.
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,1,0,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m JOIN @Modulos n ON m.Codigo=n.Codigo
WHERE r.nombre IN(N'Administrador',N'Talento Humano') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
IF NOT EXISTS(SELECT 1 FROM dbo.ThVersionEsquema WHERE Version=N'TH-GESTION-2026-02')
BEGIN
 INSERT dbo.ThVersionEsquema(Version,Fecha)VALUES(N'TH-GESTION-2026-02',TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'));
 INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues)VALUES(TODATETIMEOFFSET(DATEADD(HOUR,-5,SYSUTCDATETIME()),'-05:00'),N'Sistema',N'GestionLaboral',N'Instalacion',N'TH-GESTION-2026-02',N'Gestión de novedades, vacaciones, préstamos, libranzas y certificados habilitada.');
END;
IF OBJECT_ID(N'dbo.ThVacacion',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.ThVacacion',N'SabadoLaboral') IS NULL ALTER TABLE dbo.ThVacacion ADD SabadoLaboral bit NOT NULL CONSTRAINT DF_ThVacacion_SabadoLaboral DEFAULT(1);
