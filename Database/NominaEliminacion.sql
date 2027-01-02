-- Eliminación definitiva de registros de Nómina, reservada al rol Administrador. Deja copia de lo borrado en la traza.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_EliminarRegistro @UsuarioId int,@Entidad nvarchar(80),@Id int,@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Modulo nvarchar(80)=CASE @Entidad WHEN N'NmPeriodo' THEN N'nom.periodos' WHEN N'NmNovedad' THEN N'nom.novedades' WHEN N'NmContrato' THEN N'nom.contratos' WHEN N'NmEmpleado' THEN N'nom.empleados' WHEN N'NmCatalogo' THEN N'nom.catalogos' WHEN N'NmConcepto' THEN N'nom.conceptos'
  WHEN N'NmParametroAnual' THEN N'nom.parametros' WHEN N'NmReglaCalculo' THEN N'nom.reglas' WHEN N'NmBasePeriodo' THEN N'nom.bases' WHEN N'NmLiquidacion' THEN N'nom.liquidaciones' WHEN N'NmAusencia' THEN N'nom.ausencias' WHEN N'NmObligacion' THEN N'nom.obligaciones'
  WHEN N'NmMovimientoSaldo' THEN N'nom.saldos' WHEN N'NmSolicitudVacacion' THEN N'nom.vacaciones' WHEN N'NmMapaContable' THEN N'nom.contabilidad' WHEN N'NmAsientoInterno' THEN N'nom.contabilidad' WHEN N'NmPrestacion' THEN N'nom.prestaciones' WHEN N'NmPago' THEN N'nom.pagos' WHEN N'NmContratoConcepto' THEN N'nom.contratos' WHEN N'NmDecisionHoras' THEN N'nom.horas-extras' END;
 IF @Modulo IS NULL THROW 51003,N'Este registro no se puede eliminar.',1;
 -- El acceso al módulo sigue la regla general de Nómina; además, eliminar exige siempre el rol Administrador.
 EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,@Modulo;
 DECLARE @Usuario nvarchar(100);
 SELECT @Usuario=u.usuario FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol WHERE u.idCliente=@UsuarioId AND u.estado=1 AND r.estado=1 AND r.nombre COLLATE Latin1_General_100_BIN2=N'Administrador';
 IF @Usuario IS NULL THROW 51001,N'Solo el rol Administrador puede eliminar registros de Nómina.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SistemaParametros WHERE AdministradorElimina=N'S') THROW 51001,N'El parámetro general «Puede eliminar el rol Administrador» está en N. Cámbialo a S en Configuración para eliminar.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Tabla nvarchar(260)=N'dbo.'+QUOTENAME(@Entidad),@Sql nvarchar(max),@Antes nvarchar(max),@Actual binary(8),@Periodo int,@Estado nvarchar(20),@Usos nvarchar(max),@Mensaje nvarchar(2000);
 DECLARE @ConVersion bit=CASE WHEN COL_LENGTH(@Tabla,N'Version') IS NULL THEN 0 ELSE 1 END;
 SET @Sql=N'SELECT @A=(SELECT t.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)'+CASE WHEN @ConVersion=1 THEN N',@V=Version' ELSE N'' END+N' FROM '+@Tabla+N' t WITH(UPDLOCK,HOLDLOCK) WHERE Id=@I;';
 EXEC sys.sp_executesql @Sql,N'@I int,@A nvarchar(max) OUTPUT,@V binary(8) OUTPUT',@Id,@Antes OUTPUT,@Actual OUTPUT;
 IF @Antes IS NULL THROW 51004,N'El registro ya no existe.',1;
 IF @ConVersion=1 AND (@Version IS NULL OR @Version<>@Actual) THROW 51005,N'El registro cambió. Recarga la página antes de eliminarlo.',1;

 -- Un resultado aprobado o cerrado se reversa primero; uno calculado o revisado puede eliminarse directamente.
 IF @Entidad IN(N'NmPeriodo',N'NmLiquidacion')
 BEGIN
  SET @Periodo=CASE WHEN @Entidad=N'NmPeriodo' THEN @Id ELSE (SELECT PeriodoId FROM dbo.NmLiquidacion WHERE Id=@Id) END;
  DECLARE @Lq TABLE(Id int PRIMARY KEY,Estado nvarchar(20));
  INSERT @Lq SELECT Id,Estado FROM dbo.NmLiquidacion WHERE PeriodoId=@Periodo AND (@Entidad=N'NmPeriodo' OR Id=@Id);
  IF EXISTS(SELECT 1 FROM @Lq WHERE Estado IN(N'Aprobada',N'Cerrada')) THROW 51007,N'La liquidación está aprobada o cerrada. Reversa el resultado antes de eliminarlo.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN @Lq q ON q.Id=l.Id JOIN dbo.NmAccionLiquidacion ac ON ac.LiquidacionId=l.Id AND ac.Accion=N'Aprobar' WHERE l.EsPrueba=0) THROW 51007,N'Un resultado que ya fue aprobado se conserva en el historial, aunque esté reversado.',1;
  IF EXISTS(SELECT 1 FROM @Lq WHERE Estado IN(N'Calculada',N'Revisada')) EXEC dbo.usp_Nm_ExigirMesAjustable @Periodo;
  SET @Antes=JSON_MODIFY(@Antes,'$.Liquidaciones',JSON_QUERY((SELECT l.*,JSON_QUERY((SELECT e.*,JSON_QUERY((SELECT d.* FROM dbo.NmLiquidacionLinea d WHERE d.LiquidacionEmpleadoId=e.Id FOR JSON PATH)) Lineas FROM dbo.NmLiquidacionEmpleado e WHERE e.LiquidacionId=l.Id FOR JSON PATH)) Empleados,
   JSON_QUERY((SELECT a.* FROM dbo.NmAccionLiquidacion a WHERE a.LiquidacionId=l.Id FOR JSON PATH)) Acciones,JSON_QUERY((SELECT s.*,JSON_QUERY((SELECT d.* FROM dbo.NmAsientoLinea d WHERE d.AsientoId=s.Id FOR JSON PATH)) Lineas FROM dbo.NmAsientoInterno s WHERE s.LiquidacionId=l.Id FOR JSON PATH)) Asientos
   FROM dbo.NmLiquidacion l JOIN @Lq q ON q.Id=l.Id FOR JSON PATH)));
  IF @Entidad=N'NmPeriodo'
  BEGIN
   IF EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion a JOIN dbo.NmCuotaPeriodo q ON q.Id=a.CuotaId WHERE q.PeriodoId=@Id) THROW 51007,N'El periodo tiene cuotas de préstamos con abonos registrados y debe conservarse.',1;
   SET @Antes=JSON_MODIFY(@Antes,'$.Novedades',JSON_QUERY((SELECT * FROM dbo.NmNovedad WHERE PeriodoId=@Id FOR JSON PATH)));
   SET @Antes=JSON_MODIFY(@Antes,'$.ValoresManuales',JSON_QUERY((SELECT * FROM dbo.NmValorManual WHERE PeriodoId=@Id FOR JSON PATH)));
   SET @Antes=JSON_MODIFY(@Antes,'$.Bases',JSON_QUERY((SELECT * FROM dbo.NmBasePeriodo WHERE PeriodoId=@Id FOR JSON PATH)));
   SET @Antes=JSON_MODIFY(@Antes,'$.DatosLegales',JSON_QUERY((SELECT * FROM dbo.NmDatoLegalPeriodo WHERE PeriodoId=@Id FOR JSON PATH)));
   SET @Antes=JSON_MODIFY(@Antes,'$.Cuotas',JSON_QUERY((SELECT * FROM dbo.NmCuotaPeriodo WHERE PeriodoId=@Id FOR JSON PATH)));
  END;
  DELETE d FROM dbo.NmAsientoLinea d JOIN dbo.NmAsientoInterno s ON s.Id=d.AsientoId JOIN @Lq q ON q.Id=s.LiquidacionId;
  DELETE s FROM dbo.NmAsientoInterno s JOIN @Lq q ON q.Id=s.LiquidacionId;
  DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN @Lq q ON q.Id=e.LiquidacionId;
  DELETE e FROM dbo.NmLiquidacionEmpleado e JOIN @Lq q ON q.Id=e.LiquidacionId;
  DELETE a FROM dbo.NmAccionLiquidacion a JOIN @Lq q ON q.Id=a.LiquidacionId;
  IF @Entidad=N'NmPeriodo'
  BEGIN
   DELETE l FROM dbo.NmLiquidacion l JOIN @Lq q ON q.Id=l.Id;
   DELETE dbo.NmCuotaPeriodo WHERE PeriodoId=@Id;DELETE dbo.NmValorManual WHERE PeriodoId=@Id;DELETE dbo.NmNovedad WHERE PeriodoId=@Id;DELETE dbo.NmDatoLegalPeriodo WHERE PeriodoId=@Id;DELETE dbo.NmBasePeriodo WHERE PeriodoId=@Id;
  END;
 END;
 -- Sin decisión, las horas extras salen de la nómina abierta; si ya está calculada, el cambio llega al recalcular.
 IF @Entidad=N'NmDecisionHoras'
 BEGIN
  SET @Periodo=CONVERT(int,JSON_VALUE(@Antes,'$.PeriodoId'));
  IF EXISTS(SELECT 1 FROM dbo.NmPago g JOIN dbo.NmLiquidacion l ON l.Id=g.OrigenId AND g.Origen=N'Liquidacion' WHERE l.PeriodoId=@Periodo AND g.Estado<>N'Anulado') THROW 51007,N'Esta nómina ya tiene pagos preparados o realizados. Anúlalos antes de cambiar las horas extras.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE Id=@Periodo AND Estado=N'Abierto') DELETE n FROM dbo.NmNovedad n JOIN dbo.NmContrato c ON c.Id=n.ContratoId JOIN dbo.NmConcepto k ON k.Id=n.ConceptoId WHERE n.PeriodoId=@Periodo AND c.EmpleadoId=CONVERT(int,JSON_VALUE(@Antes,'$.EmpleadoId')) AND n.Referencia LIKE N'TURNOS-%' AND k.Codigo IN(N'DV08',N'DV09',N'DV10',N'DV11');
 END;
 IF @Entidad IN(N'NmNovedad',N'NmBasePeriodo')
 BEGIN
  SET @Periodo=CONVERT(int,JSON_VALUE(@Antes,'$.PeriodoId'));
  IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion WHERE PeriodoId=@Periodo AND Estado NOT IN(N'Reversada',N'Sustituida')) THROW 51007,N'El periodo ya tiene una liquidación. Reversa o elimina ese resultado primero.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo WHERE @Entidad=N'NmNovedad' AND NovedadId=@Id) THROW 51007,N'La novedad viene de una cuota programada. Cancela la cuota desde la obligación.',1;
  IF @Entidad=N'NmBasePeriodo' DELETE dbo.NmDatoLegalPeriodo WHERE PeriodoId=@Periodo AND ContratoId=CONVERT(int,JSON_VALUE(@Antes,'$.ContratoId'));
 END;
 IF @Entidad=N'NmAusencia' AND EXISTS(SELECT 1 FROM dbo.NmAusencia a JOIN dbo.NmLiquidacionEmpleado e ON e.ContratoId=a.ContratoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId AND l.Estado NOT IN(N'Reversada',N'Sustituida') JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE a.Id=@Id AND a.Estado=N'Registrada' AND p.Inicio<=a.Fin AND p.Fin>=a.Inicio)
  THROW 51007,N'La ausencia forma parte de un periodo calculado. Reversa o elimina ese resultado primero.',1;
 IF @Entidad=N'NmParametroAnual'
 BEGIN
  DECLARE @Anio int=CONVERT(int,JSON_VALUE(@Antes,'$.Anio'));
  IF EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE YEAR(Inicio)=@Anio OR YEAR(Fin)=@Anio) OR EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia WHERE YEAR(Desde)=@Anio) THROW 51007,N'La vigencia tiene periodos o ajustes salariales registrados y debe conservarse.',1;
 END;
 IF @Entidad=N'NmMovimientoSaldo' AND JSON_VALUE(@Antes,'$.Origen')<>N'Manual' THROW 51007,N'El movimiento nace de otro proceso: vacaciones, nómina o prestaciones. Anúlalo desde su origen.',1;
 DECLARE @Movimiento int;
 IF @Entidad=N'NmSolicitudVacacion'
 BEGIN
  IF JSON_VALUE(@Antes,'$.Estado')=N'Aprobada' THROW 51007,N'La solicitud está aprobada. Cancélala antes de eliminarla para devolver los días al saldo.',1;
  SET @Movimiento=CONVERT(int,JSON_VALUE(@Antes,'$.MovimientoId'));
  SET @Antes=JSON_MODIFY(@Antes,'$.Movimientos',JSON_QUERY((SELECT * FROM dbo.NmMovimientoSaldo WHERE Id=@Movimiento OR ReversaDeId=@Movimiento FOR JSON PATH)));
 END;
 IF @Entidad=N'NmObligacion'
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.NmAbonoObligacion WHERE ObligacionId=@Id) THROW 51007,N'La obligación tiene abonos registrados y debe conservarse.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmCuotaPeriodo WHERE ObligacionId=@Id AND Estado<>N'Cancelada') THROW 51007,N'Cancela las cuotas programadas antes de eliminar la obligación.',1;
  SET @Antes=JSON_MODIFY(@Antes,'$.Cuotas',JSON_QUERY((SELECT * FROM dbo.NmCuotaPeriodo WHERE ObligacionId=@Id FOR JSON PATH)));
  DELETE dbo.NmCuotaPeriodo WHERE ObligacionId=@Id;
  UPDATE p SET Estado=N'Anulada' FROM dbo.ThPrestamo p JOIN dbo.NmObligacion o ON o.PrestamoId=p.Id WHERE o.Id=@Id;
 END;
 IF @Entidad=N'NmAsientoInterno'
 BEGIN
  IF JSON_VALUE(@Antes,'$.EsPrueba')=N'false'
  BEGIN
   IF JSON_VALUE(@Antes,'$.Estado')=N'Reversado' THROW 51007,N'El asiento reversado se conserva para la trazabilidad contable.',1;
   DECLARE @Contab bit=0;IF DB_ID(N'SigavContabilidad') IS NOT NULL AND HAS_DBACCESS(N'SigavContabilidad')=1 EXEC sys.sp_executesql N'IF EXISTS(SELECT 1 FROM SigavContabilidad.dbo.CnHecho WHERE Origen=N''Nomina'' AND Hecho IN(N''Liquidacion'',N''Provision'',N''Aportes'') AND Clave=CONVERT(nvarchar(80),@I) AND DocumentoId IS NOT NULL) SET @C=1;',N'@I int,@C bit OUTPUT',@Id,@Contab OUTPUT;
   IF @Contab=1 THROW 51007,N'El asiento ya está registrado en Contabilidad. Reversa la liquidación para corregirlo.',1;
  END;
  SET @Antes=JSON_MODIFY(@Antes,'$.Lineas',JSON_QUERY((SELECT * FROM dbo.NmAsientoLinea WHERE AsientoId=@Id FOR JSON PATH)));
  DELETE dbo.NmAsientoLinea WHERE AsientoId=@Id;
 END;
 IF @Entidad IN(N'NmPrestacion',N'NmPago')
 BEGIN
  IF JSON_VALUE(@Antes,'$.Estado') IN(N'Aprobada',N'Pagado') THROW 51007,N'El documento está vigente. Anúlalo antes de eliminarlo.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmDocumentoAsiento WHERE Origen=STUFF(@Entidad,1,2,N'') AND OrigenId=@Id) THROW 51007,N'El documento tuvo efectos contables y se conserva anulado en el historial.',1;
  IF @Entidad=N'NmPrestacion'
  BEGIN
   EXEC dbo.usp_Nm_RestaurarContrato @UsuarioId,@Id,N'Eliminación de la liquidación del contrato';
   SET @Antes=JSON_MODIFY(@Antes,'$.Empleados',JSON_QUERY((SELECT e.*,JSON_QUERY((SELECT l.* FROM dbo.NmPrestacionLinea l WHERE l.PrestacionEmpleadoId=e.Id FOR JSON PATH)) Lineas FROM dbo.NmPrestacionEmpleado e WHERE e.PrestacionId=@Id FOR JSON PATH)));
   SET @Antes=JSON_MODIFY(@Antes,'$.DiasLaborados',JSON_QUERY((SELECT * FROM dbo.NmPrestacionDias WHERE PrestacionId=@Id FOR JSON PATH)));DELETE dbo.NmPrestacionDias WHERE PrestacionId=@Id;
   DELETE l FROM dbo.NmPrestacionLinea l JOIN dbo.NmPrestacionEmpleado e ON e.Id=l.PrestacionEmpleadoId WHERE e.PrestacionId=@Id;DELETE dbo.NmPrestacionEmpleado WHERE PrestacionId=@Id;
  END
  ELSE BEGIN SET @Antes=JSON_MODIFY(@Antes,'$.Personas',JSON_QUERY((SELECT * FROM dbo.NmPagoDetalle WHERE PagoId=@Id FOR JSON PATH)));DELETE dbo.NmPagoDetalle WHERE PagoId=@Id;END;
 END;
 IF @Entidad=N'NmCatalogo' AND EXISTS(SELECT 1 FROM dbo.NmAsientoLinea WHERE CentroCostoId=@Id) THROW 51007,N'El centro de costo aparece en asientos preparados y debe conservarse.',1;

 -- Cualquier otro uso impide borrar: se informa cuál es. La configuración propia del contrato y del concepto se retira con ellos.
 SELECT @Sql=STRING_AGG(CONVERT(nvarchar(max),N'SELECT N'''+x.Nombre+N''' Uso FROM dbo.'+QUOTENAME(x.Tabla)+N' WHERE '+QUOTENAME(x.Columna)+N'=@I'),N' UNION ')
 FROM(SELECT OBJECT_NAME(k.parent_object_id) Tabla,c.name Columna,CASE OBJECT_NAME(k.parent_object_id) WHEN N'NmContrato' THEN N'contratos' WHEN N'NmEmpleado' THEN N'colaboradores' WHEN N'NmPeriodo' THEN N'periodos' WHEN N'NmNovedad' THEN N'novedades' WHEN N'NmBasePeriodo' THEN N'días y bases de periodos' WHEN N'NmDatoLegalPeriodo' THEN N'revisiones legales'
   WHEN N'NmLiquidacionEmpleado' THEN N'liquidaciones' WHEN N'NmLiquidacionLinea' THEN N'liquidaciones' WHEN N'NmReglaCalculo' THEN N'reglas de cálculo' WHEN N'NmObligacion' THEN N'préstamos y obligaciones' WHEN N'NmMovimientoSaldo' THEN N'movimientos de saldo' WHEN N'NmSolicitudVacacion' THEN N'solicitudes de vacaciones' WHEN N'NmAusencia' THEN N'ausencias' WHEN N'NmContratoConcepto' THEN N'conceptos de contratos' WHEN N'NmMapaContable' THEN N'mapas contables' WHEN N'NmMapaContableCentro' THEN N'cuentas por centro' WHEN N'NmPrestacion' THEN N'prestaciones y retiros' WHEN N'NmPrestacionEmpleado' THEN N'prestaciones y retiros' WHEN N'NmPrestacionLinea' THEN N'prestaciones y retiros' WHEN N'NmPrestacionDias' THEN N'prestaciones y retiros' WHEN N'NmValorManual' THEN N'valores cambiados en Captura de novedades' WHEN N'NmPago' THEN N'pagos' WHEN N'NmPagoDetalle' THEN N'pagos' ELSE N'otros registros' END Nombre
  FROM sys.foreign_key_columns k JOIN sys.columns c ON c.object_id=k.parent_object_id AND c.column_id=k.parent_column_id
  WHERE k.referenced_object_id=OBJECT_ID(@Tabla) AND NOT(@Entidad=N'NmPeriodo' AND OBJECTPROPERTY(k.constraint_object_id,N'CnstIsDeleteCascade')=1) AND NOT(@Entidad=N'NmContrato' AND OBJECT_NAME(k.parent_object_id) IN(N'NmCondicionContrato',N'NmSalarioVigencia',N'NmContratoConcepto',N'NmContratoFechas',N'NmPeriodoVacacional')) AND NOT(@Entidad=N'NmConcepto' AND OBJECT_NAME(k.parent_object_id) IN(N'NmConceptoBase',N'NmConceptoOrigen')) AND NOT(@Entidad=N'NmMapaContable' AND OBJECT_NAME(k.parent_object_id)=N'NmMapaContableCentro'))x;
 IF @Sql IS NOT NULL
 BEGIN
  SET @Sql=N'SELECT @U=STRING_AGG(Uso,N'', '') FROM('+@Sql+N')u;';EXEC sys.sp_executesql @Sql,N'@I int,@U nvarchar(max) OUTPUT',@Id,@Usos OUTPUT;
  IF @Usos IS NOT NULL BEGIN SET @Mensaje=LEFT(N'No se puede eliminar porque está en uso en: '+@Usos+N'. Elimina primero esos registros o desactívalo.',2000);THROW 51007,@Mensaje,1;END;
 END;
 IF @Entidad=N'NmContrato'
 BEGIN
  SET @Antes=JSON_MODIFY(@Antes,'$.Condiciones',JSON_QUERY((SELECT * FROM dbo.NmCondicionContrato WHERE ContratoId=@Id FOR JSON PATH)));
  SET @Antes=JSON_MODIFY(@Antes,'$.Salarios',JSON_QUERY((SELECT * FROM dbo.NmSalarioVigencia WHERE ContratoId=@Id FOR JSON PATH)));
  SET @Antes=JSON_MODIFY(@Antes,'$.Conceptos',JSON_QUERY((SELECT * FROM dbo.NmContratoConcepto WHERE ContratoId=@Id FOR JSON PATH)));
  SET @Antes=JSON_MODIFY(@Antes,'$.Fechas',JSON_QUERY((SELECT * FROM dbo.NmContratoFechas WHERE ContratoId=@Id FOR JSON PATH)));
  SET @Antes=JSON_MODIFY(@Antes,'$.PeriodosVacacionales',JSON_QUERY((SELECT * FROM dbo.NmPeriodoVacacional WHERE ContratoId=@Id FOR JSON PATH)));
  DELETE dbo.NmPeriodoVacacional WHERE ContratoId=@Id;DELETE dbo.NmContratoFechas WHERE ContratoId=@Id;DELETE dbo.NmContratoConcepto WHERE ContratoId=@Id;DELETE dbo.NmCondicionContrato WHERE ContratoId=@Id;DELETE dbo.NmSalarioVigencia WHERE ContratoId=@Id;
 END;
 IF @Entidad=N'NmConcepto'
 BEGIN
  SET @Antes=JSON_MODIFY(@Antes,'$.Bases',JSON_QUERY((SELECT * FROM dbo.NmConceptoBase WHERE ConceptoId=@Id FOR JSON PATH)));
  SET @Antes=JSON_MODIFY(@Antes,'$.Origen',JSON_QUERY((SELECT * FROM dbo.NmConceptoOrigen WHERE ConceptoId=@Id FOR JSON PATH)));
  DELETE dbo.NmConceptoBase WHERE ConceptoId=@Id;DELETE dbo.NmConceptoOrigen WHERE ConceptoId=@Id;
 END;
 SET @Sql=N'DELETE '+@Tabla+N' WHERE Id=@I;';EXEC sys.sp_executesql @Sql,N'@I int',@Id;
 IF @Movimiento IS NOT NULL BEGIN DELETE dbo.NmMovimientoSaldo WHERE ReversaDeId=@Movimiento;DELETE dbo.NmMovimientoSaldo WHERE Id=@Movimiento;END;
 INSERT dbo.NmAuditoria(Fecha,Usuario,Entidad,RegistroId,Operacion) VALUES(SYSDATETIMEOFFSET(),@Usuario,@Entidad,@Id,N'Eliminar');
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,@Entidad,@Id,N'Eliminar',@Antes,N'Eliminación definitiva por el rol Administrador.');
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_EliminarRegistro TO NmEjecutorProcesos;
