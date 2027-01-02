-- Captura de novedades, archivos de validación de la nómina y archivo para el banco. No transfiere dinero.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 51000,N'Los procesos de Nómina pertenecen a SigavSeguridad.',1;
-- Datos con los que el banco reconoce la cuenta de origen en el archivo plano (estructura PAB de Bancolombia).
IF OBJECT_ID(N'dbo.NmFormatoBanco',N'U') IS NULL
CREATE TABLE dbo.NmFormatoBanco(Id int IDENTITY PRIMARY KEY,EmpresaId int NOT NULL REFERENCES dbo.NmEmpresa(Id),CuentaBanco nvarchar(30) NOT NULL,NumeroCuenta varchar(11) NOT NULL,TipoCuenta nvarchar(20) NOT NULL,ClaseTransaccion char(3) NOT NULL,Descripcion varchar(10) NOT NULL,Referencia varchar(21) NOT NULL,FechaPrimero bit NOT NULL,Version rowversion NOT NULL,
CONSTRAINT UQ_NmFormatoBanco UNIQUE(EmpresaId,CuentaBanco),CONSTRAINT CK_NmFormatoBanco CHECK(TipoCuenta IN(N'Ahorros',N'Corriente') AND NumeroCuenta NOT LIKE '%[^0-9]%' AND LEN(NumeroCuenta)>=9 AND ClaseTransaccion LIKE '[0-9][0-9][0-9]'));
GO
-- Las cuentas Bancolombia de Contabilidad llevan su número en el nombre: se proponen con los valores que usaba el sistema anterior.
IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmFormatoBanco)
 EXEC(N'INSERT dbo.NmFormatoBanco(EmpresaId,CuentaBanco,NumeroCuenta,TipoCuenta,ClaseTransaccion,Descripcion,Referencia,FechaPrimero)
 SELECT e.Id,c.Codigo,RIGHT(c.Nombre,11),CASE WHEN c.Nombre LIKE N''%CTE%'' THEN N''Corriente'' ELSE N''Ahorros'' END,''225'',''PAGO NOMIN'',''PAGO DE NOMINA'',0 FROM SigavContabilidad.dbo.CnCuenta c CROSS JOIN(SELECT MIN(Id) Id FROM dbo.vw_Nm_Empresa WHERE Activa=1)e WHERE e.Id IS NOT NULL AND c.Activo=1 AND c.Detalle=1 AND c.Tipo IN(N''Banco'',N''Caja'') AND c.Nombre LIKE N''BANCOLOMBIA CTA%'' AND RIGHT(c.Nombre,11) NOT LIKE N''%[^0-9]%'';');
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_CapturaNovedades @UsuarioId int,@PeriodoId int=NULL,@ContratoId int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.captura';
 IF @PeriodoId IS NULL SELECT TOP(1) @PeriodoId=p.Id FROM dbo.NmPeriodo p WHERE p.Estado<>N'Borrador' ORDER BY CASE WHEN EXISTS(SELECT 1 FROM dbo.NmLiquidacion l WHERE l.PeriodoId=p.Id AND l.Estado IN(N'Calculada',N'Revisada')) THEN 0 WHEN p.Inicio<=CONVERT(date,SYSDATETIME()) THEN 1 ELSE 2 END,p.Inicio DESC,p.Id DESC;
 ELSE IF NOT EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id=@PeriodoId) THROW 51004,N'Periodo no encontrado.',1;
 SELECT TOP(60) Id,Codigo,Inicio,Fin,Estado FROM dbo.NmPeriodo WHERE Estado<>N'Borrador' OR Id=@PeriodoId ORDER BY Inicio DESC,Id DESC;
 DECLARE @Lq int,@Empresa int,@Inicio date,@Fin date,@Grupo int,@Periodicidad nvarchar(20);SELECT @Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Grupo=GrupoId,@Periodicidad=Periodicidad FROM dbo.NmPeriodo WHERE Id=@PeriodoId;
 SELECT @Lq=MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId AND Estado NOT IN(N'Reversada',N'Sustituida');
 -- Aprobado este periodo o uno posterior del mes, sus valores ya no se cambian desde aquí.
 SELECT p.Id,p.Codigo,p.Inicio,p.Fin,p.Estado,p.Version,l.Id LiquidacionId,l.Estado EstadoLiquidacion,f.Firmes FROM dbo.NmPeriodo p LEFT JOIN dbo.NmLiquidacion l ON l.Id=@Lq OUTER APPLY(SELECT STRING_AGG(q.Codigo,N', ') WITHIN GROUP(ORDER BY q.Inicio) Firmes FROM dbo.NmPeriodo q WHERE q.EmpresaId=p.EmpresaId AND q.Inicio>=p.Inicio AND EOMONTH(q.Inicio)=EOMONTH(p.Inicio) AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion x WHERE x.PeriodoId=q.Id AND x.Estado IN(N'Aprobada',N'Cerrada')))f WHERE p.Id=@PeriodoId;
 SELECT c.Id,c.Numero,e.Nombres+N' '+e.Apellidos Nombre,e.Identificacion,g.Nombre Cargo,x.Id ResultadoId,x.Devengos,x.Deducciones,x.Neto,(SELECT COUNT(*) FROM dbo.NmValorManual m WHERE m.PeriodoId=@PeriodoId AND m.ContratoId=c.Id) Manuales
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.NmCatalogo g ON g.Id=c.CargoId LEFT JOIN dbo.NmLiquidacionEmpleado x ON x.LiquidacionId=@Lq AND x.ContratoId=c.Id
 WHERE (@ContratoId IS NULL OR c.Id=@ContratoId) AND (x.Id IS NOT NULL OR (c.EmpresaId=@Empresa AND ((c.Activo=1 AND e.Activo=1) OR c.RetiroId IS NOT NULL) AND c.Periodicidad=@Periodicidad AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio))) ORDER BY e.Apellidos,e.Nombres,c.Id;
 DECLARE @Personas int=@@ROWCOUNT;IF @ContratoId IS NULL RETURN;
 IF @Personas=0 THROW 51004,N'La persona no tiene un contrato en este periodo.',1;
 SELECT c.Id ConceptoId,c.Codigo,c.Nombre,c.Naturaleza,r.Metodo,CASE WHEN d.Metodo=N'Novedad' OR d.Id IS NULL THEN n.Cantidad ELSE d.Cantidad END Cantidad,CASE WHEN d.Id IS NOT NULL THEN d.Valor+d.Pagado ELSE COALESCE(m.Valor,CASE WHEN r.Metodo=N'Novedad' THEN n.Valor END) END Valor,d.ValorCalculado,ISNULL(d.Diferido,0) Diferido,ISNULL(d.Pagado,0) Pagado,m.Valor Manual,m.Motivo,m.Fecha,u.nombre Usuario
 INTO #C FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1 AND c.Naturaleza IN(N'Devengo',N'Deduccion')
 LEFT JOIN dbo.NmLiquidacionEmpleado x ON x.LiquidacionId=@Lq AND x.ContratoId=@ContratoId LEFT JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=x.Id AND d.ConceptoId=c.Id
 LEFT JOIN dbo.NmValorManual m ON m.PeriodoId=@PeriodoId AND m.ContratoId=@ContratoId AND m.ConceptoId=c.Id LEFT JOIN dbo.Usuarios u ON u.idCliente=m.UsuarioId
 OUTER APPLY(SELECT SUM(z.Cantidad) Cantidad,SUM(z.Valor) Valor FROM dbo.NmNovedad z WHERE z.PeriodoId=@PeriodoId AND z.ContratoId=@ContratoId AND z.ConceptoId=c.Id)n
 WHERE r.EmpresaId=@Empresa AND r.Activa=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin);
 SELECT * FROM #C WHERE ISNULL(Valor,0)<>0 OR Diferido<>0 OR Manual IS NOT NULL OR ValorCalculado IS NOT NULL OR Cantidad>0 AND Metodo IN(N'Horas',N'Novedad') OR Metodo=N'Salario' ORDER BY CASE Naturaleza WHEN N'Devengo' THEN 0 ELSE 1 END,Codigo;
 SELECT ConceptoId,Codigo,Nombre,Naturaleza FROM #C WHERE NOT(ISNULL(Valor,0)<>0 OR Diferido<>0 OR Manual IS NOT NULL OR ValorCalculado IS NOT NULL OR ISNULL(Cantidad,0)>0 AND Metodo IN(N'Horas',N'Novedad') OR Metodo=N'Salario') ORDER BY CASE Naturaleza WHEN N'Devengo' THEN 0 ELSE 1 END,Nombre;
END;
GO
-- Cambia o agrega valores de una persona en un periodo y vuelve a calcular. @Valores: [{"ConceptoId":1,"Valor":1000}].
-- Con @Restaurar=1 quita todos los valores manuales de la persona en ese periodo: queda lo que da la fórmula.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarValoresManuales @UsuarioId int,@PeriodoId int,@ContratoId int,@Version binary(8),@Valores nvarchar(max)=NULL,@Motivo nvarchar(500),@Solicitud uniqueidentifier,@Restaurar bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.captura',N'Editar';SET @Motivo=NULLIF(LTRIM(RTRIM(@Motivo)),N'');
 IF @Motivo IS NULL OR @Solicitud IS NULL OR @Solicitud='00000000-0000-0000-0000-000000000000' OR (@Restaurar=0 AND ISNULL(ISJSON(@Valores),0)<>1) THROW 51003,N'Escribe el motivo del cambio.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Inicio date,@Fin date,@Estado nvarchar(20),@Actual binary(8),@Lq int,@Texto nvarchar(1000),@Antes nvarchar(max);
 SELECT @Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Estado=Estado,@Actual=Version FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId;
 IF @Actual IS NULL THROW 51004,N'Periodo no encontrado.',1;
 IF @Version IS NULL OR @Version<>@Actual THROW 51005,N'El periodo cambió mientras lo revisabas. Vuelve a abrir la captura.',1;
 IF @Estado=N'Borrador' THROW 51007,N'Abre primero la captura del periodo.',1;
 SELECT @Texto=STRING_AGG(q.Codigo,N', ') WITHIN GROUP(ORDER BY q.Inicio) FROM dbo.NmPeriodo q WHERE q.EmpresaId=@Empresa AND q.Inicio>=@Inicio AND EOMONTH(q.Inicio)=EOMONTH(@Inicio) AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion x WHERE x.PeriodoId=q.Id AND x.Estado IN(N'Aprobada',N'Cerrada'));
 IF @Texto IS NOT NULL BEGIN SET @Texto=CONCAT(N'La nómina ',@Texto,N' ya está aprobada. Reversa ese resultado antes de cambiar valores.');THROW 51007,@Texto,1;END;
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato c JOIN dbo.NmPeriodo p ON p.Id=@PeriodoId AND p.EmpresaId=c.EmpresaId AND p.Periodicidad=c.Periodicidad AND ISNULL(p.GrupoId,0)=ISNULL(c.GrupoId,0) WHERE c.Id=@ContratoId AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio)) THROW 51003,N'La persona no tiene un contrato en este periodo.',1;
 SELECT @Lq=MAX(Id) FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId AND Estado NOT IN(N'Reversada',N'Sustituida');
 SET @Antes=(SELECT ConceptoId,Valor,Motivo,UsuarioId,Fecha FROM dbo.NmValorManual WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId FOR JSON PATH);
 IF @Restaurar=1
 BEGIN
  DELETE dbo.NmValorManual WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId;
  IF @@ROWCOUNT=0 THROW 51007,N'Esta persona no tiene valores cambiados a mano en el periodo.',1;
 END
 ELSE
 BEGIN
  SELECT ConceptoId,ROUND(Valor,0) Valor INTO #CapturaValor FROM OPENJSON(@Valores) WITH(ConceptoId int,Valor decimal(18,2)) WHERE Valor IS NOT NULL;
  IF EXISTS(SELECT 1 FROM #CapturaValor WHERE Valor<0) OR EXISTS(SELECT 1 FROM #CapturaValor GROUP BY ConceptoId HAVING COUNT(*)>1) THROW 51003,N'Cada concepto lleva un solo valor, en cero o mayor.',1;
  IF EXISTS(SELECT 1 FROM #CapturaValor v WHERE NOT EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1 AND c.Naturaleza IN(N'Devengo',N'Deduccion') WHERE r.EmpresaId=@Empresa AND r.ConceptoId=v.ConceptoId AND r.Activa=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin))) THROW 51003,N'Uno de los conceptos no tiene una regla activa en este periodo.',1;
  -- Solo cuenta lo que cambió: lo igual a lo mostrado se ignora y volver al valor de la fórmula quita la marca.
  SELECT v.ConceptoId,v.Valor,ISNULL(d.ValorCalculado,d.Valor+d.Pagado) Formula,ISNULL(d.Diferido,0) Diferido,COALESCE(m.Valor,d.Valor+d.Pagado,0) Mostrado,CASE WHEN m.Id IS NULL THEN 0 ELSE 1 END EsManual INTO #CapturaCambio FROM #CapturaValor v LEFT JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=@Lq AND e.ContratoId=@ContratoId LEFT JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id AND d.ConceptoId=v.ConceptoId LEFT JOIN dbo.NmValorManual m ON m.PeriodoId=@PeriodoId AND m.ContratoId=@ContratoId AND m.ConceptoId=v.ConceptoId;
  DELETE #CapturaCambio WHERE Valor=Mostrado;
  IF NOT EXISTS(SELECT 1 FROM #CapturaCambio) THROW 51003,N'No cambiaste ningún valor.',1;
  DELETE m FROM dbo.NmValorManual m JOIN #CapturaCambio x ON x.ConceptoId=m.ConceptoId WHERE m.PeriodoId=@PeriodoId AND m.ContratoId=@ContratoId;
  INSERT dbo.NmValorManual(PeriodoId,ContratoId,ConceptoId,Valor,Motivo,UsuarioId,Fecha) SELECT @PeriodoId,@ContratoId,ConceptoId,Valor,@Motivo,@UsuarioId,SYSDATETIMEOFFSET() FROM #CapturaCambio WHERE NOT(EsManual=1 AND Formula IS NOT NULL AND Valor=Formula AND Diferido<=0);
 END;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,CASE WHEN @Restaurar=1 THEN N'QuitarManuales' ELSE N'CambiarValores' END,@Antes,(SELECT @ContratoId ContratoId,JSON_QUERY((SELECT ConceptoId,Valor FROM dbo.NmValorManual WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId FOR JSON PATH)) Valores FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),@Motivo);
 IF @Lq IS NOT NULL
 BEGIN
  SET @Texto=LEFT(CASE WHEN @Restaurar=1 THEN N'Captura de novedades, vuelve a la fórmula: ' ELSE N'Captura de novedades: ' END+@Motivo,1000);
  EXEC dbo.usp_Nm_RecalcularPeriodo @UsuarioId,@PeriodoId,@Actual,@Texto,@Solicitud;
 END;
 COMMIT;
 SELECT e.Nombres+N' '+e.Apellidos Nombre,CONVERT(bit,CASE WHEN @Lq IS NULL THEN 0 ELSE 1 END) Recalculada,a.Neto Antes,n.Neto Ahora,(SELECT COUNT(*) FROM dbo.NmValorManual WHERE PeriodoId=@PeriodoId AND ContratoId=@ContratoId) Manuales,
  (SELECT COUNT(*) FROM dbo.NmLiquidacionEmpleado x JOIN dbo.NmLiquidacionEmpleado y ON y.LiquidacionId=@Lq AND y.ContratoId=x.ContratoId WHERE x.LiquidacionId=q.Id AND x.ContratoId<>@ContratoId AND x.Neto<>y.Neto) OtrasPersonas
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId OUTER APPLY(SELECT MAX(Id) Id FROM dbo.NmLiquidacion WHERE PeriodoId=@PeriodoId AND Estado NOT IN(N'Reversada',N'Sustituida'))q LEFT JOIN dbo.NmLiquidacionEmpleado a ON a.LiquidacionId=@Lq AND a.ContratoId=c.Id LEFT JOIN dbo.NmLiquidacionEmpleado n ON n.LiquidacionId=q.Id AND n.ContratoId=c.Id WHERE c.Id=@ContratoId;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Archivo para validar la nómina, de una liquidación o de todo el mes de pago.
-- Horizontal: una fila por persona y una columna por concepto. Vertical: una fila por persona y concepto.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ArchivoNomina @UsuarioId int,@Formato nvarchar(20),@LiquidacionId int=NULL,@EmpresaId int=NULL,@Anio int=NULL,@Mes int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.liquidaciones',N'Exportar';
 IF ISNULL(@Formato,N'') NOT IN(N'Horizontal',N'Vertical') THROW 51003,N'Elige el archivo horizontal o el vertical.',1;
 IF @LiquidacionId IS NULL AND (@EmpresaId IS NULL OR @Anio IS NULL OR @Mes IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes NOT BETWEEN 1 AND 12) THROW 51003,N'Selecciona una liquidación o un mes válido.',1;
 SELECT l.Id,l.PeriodoId,l.Estado,p.Codigo,p.Inicio,p.Fin INTO #L FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=@LiquidacionId OR (@LiquidacionId IS NULL AND p.EmpresaId=@EmpresaId AND p.Pago>=DATEFROMPARTS(@Anio,@Mes,1) AND p.Pago<=EOMONTH(DATEFROMPARTS(@Anio,@Mes,1)) AND l.Estado NOT IN(N'Reversada',N'Sustituida'));
 IF NOT EXISTS(SELECT 1 FROM #L) THROW 51004,N'Todavía no hay una nómina calculada para generar el archivo.',1;
 SELECT e.Id,e.ContratoId,e.Contrato,e.Identificacion,e.Nombre,g.Nombre Cargo,k.Nombre Centro,e.Salario,e.DiasSalario Dias,e.IBC,e.Devengos,e.Deducciones,e.Neto,b.Nombre Banco,c.TipoCuenta,c.Cuenta,l.Codigo Periodo,l.Inicio,l.PeriodoId INTO #E
 FROM #L l JOIN dbo.NmLiquidacionEmpleado e ON e.LiquidacionId=l.Id JOIN dbo.NmContrato c ON c.Id=e.ContratoId LEFT JOIN dbo.NmCatalogo g ON g.Id=CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CargoId')) LEFT JOIN dbo.NmCatalogo k ON k.Id=CONVERT(int,JSON_VALUE(e.DatosContrato,'$.CentroCostoId')) LEFT JOIN dbo.NmCatalogo b ON b.Id=c.BancoId;
 SELECT e.Id,e.ContratoId,d.ConceptoId,d.Codigo,d.Nombre Concepto,d.Naturaleza,d.Metodo,CASE WHEN d.Metodo=N'Novedad' THEN n.Cantidad ELSE d.Cantidad END Cantidad,d.Base,d.Factor,d.Valor,d.ValorCalculado,d.Pagado,m.Motivo INTO #D
 FROM #E e JOIN dbo.NmLiquidacionLinea d ON d.LiquidacionEmpleadoId=e.Id AND d.Naturaleza IN(N'Devengo',N'Deduccion') OUTER APPLY(SELECT SUM(n.Cantidad) Cantidad FROM dbo.NmNovedad n WHERE n.PeriodoId=e.PeriodoId AND n.ContratoId=e.ContratoId AND n.ConceptoId=d.ConceptoId)n LEFT JOIN dbo.NmValorManual m ON m.PeriodoId=e.PeriodoId AND m.ContratoId=e.ContratoId AND m.ConceptoId=d.ConceptoId AND d.ValorCalculado IS NOT NULL
 WHERE d.Valor<>0 OR d.Pagado<>0 OR d.ValorCalculado IS NOT NULL;
 SELECT (SELECT STRING_AGG(Codigo,N', ') WITHIN GROUP(ORDER BY Inicio) FROM #L) Periodos,(SELECT MIN(Inicio) FROM #L) Inicio,(SELECT MAX(Fin) FROM #L) Fin,(SELECT STRING_AGG(Estado,N', ') FROM(SELECT DISTINCT Estado FROM #L)q) Estado,(SELECT COUNT(DISTINCT ContratoId) FROM #E) Personas,(SELECT SUM(Neto) FROM #E) Neto,(SELECT COUNT(*) FROM #D WHERE ValorCalculado IS NOT NULL) Manuales;
 IF @Formato=N'Vertical'
 BEGIN
  SELECT e.Periodo,e.Contrato,e.Identificacion [Identificación],e.Nombre Colaborador,e.Cargo,e.Centro [Centro de costo],d.Codigo [Código],d.Concepto,CASE d.Naturaleza WHEN N'Devengo' THEN N'Devengo' ELSE N'Descuento' END Tipo,d.Cantidad,d.Base,d.Valor,d.ValorCalculado [Valor según la fórmula],CASE WHEN d.ValorCalculado IS NULL THEN N'' ELSE N'Sí' END [Cambiado a mano],ISNULL(d.Motivo,N'') Motivo,NULLIF(d.Pagado,0) [Pagado en la liquidación del contrato]
  FROM #D d JOIN #E e ON e.Id=d.Id ORDER BY e.Nombre,e.Contrato,e.Inicio,CASE d.Naturaleza WHEN N'Devengo' THEN 0 ELSE 1 END,d.Codigo;RETURN;
 END;
 DECLARE @Dev nvarchar(max),@Ded nvarchar(max),@Sql nvarchar(max);
 SELECT ConceptoId,Codigo,Naturaleza,MAX(CASE WHEN Metodo=N'Horas' THEN 1 ELSE 0 END) Horas,MAX(Concepto) Nombre,COUNT(*) OVER(PARTITION BY MAX(Concepto)) Iguales INTO #K FROM #D GROUP BY ConceptoId,Codigo,Naturaleza;
 UPDATE #K SET Nombre=LEFT(Nombre,90)+CASE WHEN Iguales>1 THEN N' '+Codigo ELSE N'' END;
 SELECT @Dev=STRING_AGG(CONVERT(nvarchar(max),CASE WHEN Horas=1 THEN CONCAT(N',ISNULL(SUM(CASE WHEN ConceptoId=',ConceptoId,N' THEN Cantidad END),0) ',QUOTENAME(Nombre+N' (horas)')) ELSE N'' END+CONCAT(N',ISNULL(SUM(CASE WHEN ConceptoId=',ConceptoId,N' THEN Valor END),0) ',QUOTENAME(Nombre))),N'') WITHIN GROUP(ORDER BY Codigo) FROM #K WHERE Naturaleza=N'Devengo';
 SELECT @Ded=STRING_AGG(CONVERT(nvarchar(max),CONCAT(N',ISNULL(SUM(CASE WHEN ConceptoId=',ConceptoId,N' THEN Valor END),0) ',QUOTENAME(Nombre))),N'') WITHIN GROUP(ORDER BY Codigo) FROM #K WHERE Naturaleza=N'Deduccion';
 SET @Sql=N'SELECT p.Contrato,p.Identificacion [Identificación],p.Nombre Colaborador,p.Cargo,p.Centro [Centro de costo],p.Salario,p.Dias [Días],p.IBC [Base de cotización],v.*,p.Neto [Neto a pagar],p.Banco,p.TipoCuenta [Tipo de cuenta],p.Cuenta,ISNULL(z.Lista,N'''') [Cambiado a mano]
 FROM(SELECT ContratoId,MAX(Contrato) Contrato,MAX(Identificacion) Identificacion,MAX(Nombre) Nombre,MAX(Cargo) Cargo,MAX(Centro) Centro,MAX(Salario) Salario,SUM(Dias) Dias,SUM(IBC) IBC,SUM(Neto) Neto,MAX(Banco) Banco,MAX(TipoCuenta) TipoCuenta,MAX(Cuenta) Cuenta FROM #E GROUP BY ContratoId)p
 OUTER APPLY(SELECT '+STUFF(ISNULL(@Dev,N'')+N',ISNULL(SUM(CASE WHEN Naturaleza=N''Devengo'' THEN Valor END),0) [Total devengos]'+ISNULL(@Ded,N'')+N',ISNULL(SUM(CASE WHEN Naturaleza=N''Deduccion'' THEN Valor END),0) [Total descuentos]',1,1,N'')+N' FROM #D WHERE ContratoId=p.ContratoId)v
 OUTER APPLY(SELECT STRING_AGG(Nombre,N'', '') Lista FROM(SELECT DISTINCT k.Nombre FROM #D d JOIN #K k ON k.ConceptoId=d.ConceptoId WHERE d.ContratoId=p.ContratoId AND d.ValorCalculado IS NOT NULL)q)z ORDER BY p.Nombre,p.Contrato;';
 EXEC sys.sp_executesql @Sql;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarFormatoBanco @UsuarioId int,@PagoId int,@NumeroCuenta nvarchar(30),@TipoCuenta nvarchar(20),@ClaseTransaccion nvarchar(10),@Descripcion nvarchar(30),@Referencia nvarchar(40),@FechaPrimero bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.pagos',N'Editar';
 SELECT @NumeroCuenta=REPLACE(REPLACE(LTRIM(RTRIM(@NumeroCuenta)),N' ',N''),N'-',N''),@Descripcion=UPPER(LTRIM(RTRIM(@Descripcion))),@Referencia=UPPER(LTRIM(RTRIM(@Referencia)));
 IF ISNULL(LEN(@NumeroCuenta),0) NOT BETWEEN 9 AND 11 OR @NumeroCuenta LIKE N'%[^0-9]%' OR ISNULL(@TipoCuenta,N'') NOT IN(N'Ahorros',N'Corriente') OR ISNULL(@ClaseTransaccion,N'') NOT LIKE N'[0-9][0-9][0-9]' OR ISNULL(@Descripcion,N'')=N'' OR LEN(@Descripcion)>10 OR ISNULL(@Referencia,N'')=N'' OR LEN(@Referencia)>13+CASE WHEN @FechaPrimero=1 THEN 8 ELSE 1 END OR @Descripcion+@Referencia LIKE N'%[^A-Z0-9 ]%' COLLATE Latin1_General_BIN THROW 51003,N'Revisa los datos: cuenta de 9 a 11 números, clase de tres números, descripción de hasta 10 letras y referencia de hasta 14, sin tildes ni signos.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Cuenta nvarchar(30),@Antes nvarchar(max),@Id int;SELECT @Empresa=EmpresaId,@Cuenta=CuentaBanco FROM dbo.NmPago WHERE Id=@PagoId;IF @Empresa IS NULL THROW 51004,N'Pago no encontrado.',1;
 SELECT @Id=Id,@Antes=(SELECT f.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FROM dbo.NmFormatoBanco f WHERE EmpresaId=@Empresa AND CuentaBanco=@Cuenta;
 IF @Id IS NULL BEGIN INSERT dbo.NmFormatoBanco(EmpresaId,CuentaBanco,NumeroCuenta,TipoCuenta,ClaseTransaccion,Descripcion,Referencia,FechaPrimero) VALUES(@Empresa,@Cuenta,@NumeroCuenta,@TipoCuenta,@ClaseTransaccion,@Descripcion,@Referencia,ISNULL(@FechaPrimero,0));SET @Id=SCOPE_IDENTITY();END
 ELSE UPDATE dbo.NmFormatoBanco SET NumeroCuenta=@NumeroCuenta,TipoCuenta=@TipoCuenta,ClaseTransaccion=@ClaseTransaccion,Descripcion=@Descripcion,Referencia=@Referencia,FechaPrimero=ISNULL(@FechaPrimero,0) WHERE Id=@Id;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmFormatoBanco',@Id,N'Guardar',@Antes,(SELECT f.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),N'Datos del archivo para el banco' FROM dbo.NmFormatoBanco f WHERE Id=@Id;
 COMMIT;SELECT @PagoId Id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Archivo plano PAB de Bancolombia, con la misma estructura que generaba el sistema anterior: un registro de control y uno por persona.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ArchivoBanco @UsuarioId int,@PagoId int,@Secuencia nvarchar(5)=N'A1'
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.pagos',N'Exportar';SET @Secuencia=UPPER(ISNULL(@Secuencia,N''));
 IF @Secuencia NOT LIKE N'[A-Z][1-9]' OR LEN(@Secuencia)<>2 THROW 51003,N'La secuencia del envío es una letra y un número, como A1.',1;
 DECLARE @Estado nvarchar(20),@Fecha char(8),@Nit varchar(15),@Cuenta varchar(11),@Tipo nvarchar(20),@Clase char(3),@Desc varchar(10),@Ref varchar(21),@FechaPrimero bit,@Empresa int,@Falta nvarchar(1500);
 SELECT @Empresa=g.EmpresaId,@Estado=g.Estado,@Fecha=CONVERT(char(8),g.Fecha,112),@Nit=CONVERT(varchar(15),dbo.fn_Nm_NitBase(e.Nit)),@Cuenta=f.NumeroCuenta,@Tipo=f.TipoCuenta,@Clase=f.ClaseTransaccion,@Desc=f.Descripcion,@Ref=f.Referencia,@FechaPrimero=f.FechaPrimero FROM dbo.NmPago g JOIN dbo.vw_Nm_Empresa e ON e.Id=g.EmpresaId LEFT JOIN dbo.NmFormatoBanco f ON f.EmpresaId=g.EmpresaId AND f.CuentaBanco=g.CuentaBanco WHERE g.Id=@PagoId;
 IF @Empresa IS NULL THROW 51004,N'Pago no encontrado.',1;
 IF @Estado=N'Anulado' THROW 51007,N'El pago está anulado: no se genera su archivo.',1;
 IF @Cuenta IS NULL THROW 51003,N'Completa los datos del archivo del banco para la cuenta de origen de este pago.',1;
 IF @Nit IS NULL OR @Nit LIKE '%[^0-9]%' THROW 51003,N'Registra el NIT de la empresa antes de generar el archivo.',1;
 SELECT d.Id,d.Nombre,d.Valor,REPLACE(REPLACE(LTRIM(RTRIM(ISNULL(d.Cuenta,N''))),N' ',N''),N'-',N'') Cuenta,d.TipoCuenta,REPLACE(REPLACE(LTRIM(RTRIM(d.Identificacion)),N'.',N''),N' ',N'') Identificacion,b.Codigo Banco,
  CASE WHEN m.TipoIdentificacion=N'CC' THEN '1' WHEN m.TipoIdentificacion IN(N'CE',N'TE') THEN '2' WHEN m.TipoIdentificacion=N'NIT' THEN '3' WHEN m.TipoIdentificacion=N'TI' THEN '4' WHEN m.TipoIdentificacion IN(N'PA',N'PT',N'PPT',N'PE',N'PEP') THEN '5' END Documento,
  UPPER(TRANSLATE(LOWER(LTRIM(RTRIM(d.Nombre))) COLLATE Latin1_General_100_BIN2,N'áéíóúàèìòùüñ.,''-',N'aeiouaeiouun    ')) COLLATE DATABASE_DEFAULT Limpio
 INTO #B FROM dbo.NmPagoDetalle d JOIN dbo.NmContrato c ON c.Id=d.ContratoId JOIN dbo.NmEmpleado m ON m.Id=c.EmpleadoId OUTER APPLY(SELECT TOP(1) COALESCE(NULLIF(LTRIM(RTRIM(k.CodigoExterno)),N''),k.Codigo) Codigo FROM dbo.NmCatalogo k WHERE k.Nombre=d.Banco AND k.Tipo=(SELECT Tipo FROM dbo.NmCatalogo WHERE Id=c.BancoId))b WHERE d.PagoId=@PagoId;
 SELECT @Falta=STRING_AGG(Nombre,N', ') FROM #B WHERE Cuenta=N'' OR Cuenta LIKE N'%[^0-9]%' OR LEN(Cuenta)>17 OR Banco IS NULL OR Banco LIKE N'%[^0-9]%' OR LEN(Banco)>9 OR Documento IS NULL OR ISNULL(TipoCuenta,N'') NOT IN(N'Ahorros',N'Corriente') OR LEN(Identificacion)>12 OR Valor<>ROUND(Valor,0);
 IF @Falta IS NOT NULL BEGIN SET @Falta=LEFT(N'Completa banco, tipo y número de cuenta o tipo de documento de: '+@Falta,1300)+N'. Si se les paga por otro medio, prepara este pago solo para quienes tienen cuenta.';THROW 51003,@Falta,1;END;
 DECLARE @Total decimal(18,0),@N int;SELECT @Total=SUM(Valor),@N=COUNT(*) FROM #B;
 SELECT CONCAT('PAB',@Nit,'_',@Fecha,'_',@Secuencia,'.txt') Nombre,@N Personas,@Total Total;
 SELECT Linea FROM(
  SELECT 0 O,N'' Nombre,CONVERT(varchar(300),'1'+RIGHT(REPLICATE('0',15)+@Nit,15)+'I'+SPACE(15)+@Clase+LEFT(@Desc+SPACE(10),10)+@Fecha+CONVERT(char(2),@Secuencia)+@Fecha+RIGHT(REPLICATE('0',6)+CONVERT(varchar(6),@N),6)+REPLICATE('0',17)+RIGHT(REPLICATE('0',15)+CONVERT(varchar(15),@Total),15)+'00'+RIGHT(REPLICATE('0',11)+@Cuenta,11)+CASE @Tipo WHEN N'Corriente' THEN 'D' ELSE 'S' END) Linea
  UNION ALL SELECT 1,Nombre,CONVERT(varchar(300),'6'+LEFT(CASE WHEN Documento='5' THEN '500' ELSE '' END+CONVERT(varchar(15),Identificacion)+SPACE(15),15)+LEFT(CONVERT(varchar(100),Limpio)+SPACE(30),30)+RIGHT(REPLICATE('0',9)+CONVERT(varchar(9),Banco),9)+LEFT(CONVERT(varchar(17),Cuenta)+SPACE(17),17)+'S'+CASE TipoCuenta WHEN N'Corriente' THEN '27' ELSE '37' END+RIGHT(REPLICATE('0',15)+CONVERT(varchar(15),CONVERT(decimal(18,0),Valor)),15)+'00'+CASE WHEN @FechaPrimero=1 THEN @Fecha+LEFT(@Ref+SPACE(21),21) ELSE LEFT(@Ref+SPACE(14),14)+@Fecha+SPACE(7) END+Documento+'00000') FROM #B)x ORDER BY O,Nombre;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPago',@PagoId,N'ArchivoBanco',(SELECT @Secuencia Secuencia,@N Personas,@Total Total FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),N'Archivo para subir al banco');
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_CapturaNovedades TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarValoresManuales TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ArchivoNomina TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarFormatoBanco TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ArchivoBanco TO NmEjecutorProcesos;
GO
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,PadreId,Icono,Orden,Implementado,Activo,Visible,Area,Controlador,Accion)
SELECT N'nom.captura',N'Captura de novedades',N'Corrige o agrega valores de una persona en un periodo y vuelve a calcular.',p.Id,N'pencil',102,1,1,1,N'Nomina',N'Captura',N'Index' FROM dbo.NavModulos p WHERE p.Codigo=N'nom' AND NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=N'nom.captura');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,0,1,1 FROM dbo.Roles r JOIN dbo.NavModulos m ON m.Codigo=N'nom.captura' WHERE r.nombre=N'Administrador' AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
GO
