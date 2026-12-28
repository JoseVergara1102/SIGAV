-- Revisión de los módulos propios de SIGAV. Este proceso solo consulta: no genera asientos ni cambia los orígenes.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_ValidarIntegracion @UsuarioId int,@Origen nvarchar(20)=NULL,@Q nvarchar(150)=NULL,@Estado nvarchar(30)=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1,@Exportar bit=0 AS
BEGIN
 SET NOCOUNT ON;DECLARE @Accion nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.integracion',@Accion;
 IF @Origen IS NOT NULL AND @Origen NOT IN(N'Inventario',N'Nomina',N'ActivoFijo') THROW 51303,N'Selecciona un módulo válido.',1;
 IF @Pagina NOT BETWEEN 1 AND 1000000 OR @Desde>@Hasta THROW 51303,N'Revisa la página y el rango de fechas.',1;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Estado=NULLIF(@Estado,N'');
 DECLARE @B nvarchar(602)=N'%'+REPLACE(REPLACE(REPLACE(@Q,N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%',@N int=CASE WHEN @Exportar=1 THEN 100000 ELSE 50 END;
 CREATE TABLE #v(Origen nvarchar(20),Clase nvarchar(30),OrigenId int,HechoId int NULL,DocumentoId int NULL,Referencia nvarchar(250),Fecha date NULL,Valor decimal(19,4) NULL,Estado nvarchar(30),Observacion nvarchar(1000),Especialidad nvarchar(30) NULL);
 IF @Origen IS NULL OR @Origen=N'Inventario'
 BEGIN
  INSERT #v SELECT N'Inventario',N'Documento',d.Id,h.Id,h.DocumentoId,d.Tipo+N' #'+CONVERT(nvarchar(20),d.Id)+N' · '+LEFT(d.Referencia,100),d.Fecha,ABS(ISNULL(m.Valor,0)),
   CASE WHEN r.Id IS NULL OR r.Activo=0 THEN N'Por revisar' WHEN h.Id IS NULL THEN N'Pendiente' ELSE h.Estado END,
   CASE WHEN r.Id IS NULL OR r.Activo=0 THEN N'No hay regla activa para recibir este documento.' WHEN h.Id IS NULL THEN N'El documento está aplicado en Inventario y todavía no fue recibido en Contabilidad.' ELSE ISNULL(h.Mensaje,N'El hecho y su comprobante pueden consultarse desde Integración.') END,NULL
  FROM SigavInventario.dbo.IvDocumento d LEFT JOIN dbo.CnRegla r ON r.Origen=N'Inventario' AND r.Hecho=d.Tipo LEFT JOIN dbo.CnHecho h ON h.Origen=N'Inventario' AND h.Hecho=d.Tipo AND h.Clave=CONVERT(nvarchar(80),d.Id)
  OUTER APPLY(SELECT SUM(Valor) Valor FROM SigavInventario.dbo.IvMovimiento WHERE DocumentoId=d.Id)m
  WHERE d.Estado IN(N'Aplicado',N'Revertido') AND d.Tipo IN(N'Entrada',N'Salida',N'DevolucionConsumo',N'DevolucionProveedor',N'AjusteEntrada',N'AjusteSalida',N'Reversion');
  INSERT #v SELECT N'Inventario',N'Regla',r.Id,NULL,NULL,r.Nombre,NULL,NULL,N'Por completar',N'Configura las cuentas por categoría antes de contabilizar. No se asignan cuentas automáticamente.',NULL
  FROM dbo.CnRegla r WHERE r.Origen=N'Inventario' AND r.Activo=1 AND r.ReversaHecho IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnReglaCuenta c WHERE c.ReglaId=r.Id);
  INSERT #v SELECT TOP(1) N'Inventario',N'Copia de existencias',c.Id,NULL,NULL,N'Existencias consultadas · corte '+CONVERT(nvarchar(10),c.CorteControl,23),c.CorteControl,NULL,N'Por revisar',N'La copia de existencias contiene cantidades y no incluye costos. No se convierte automáticamente en valoración ni en apertura contable. Verifica el costo y el corte antes de conciliar con el libro.',NULL FROM SigavInventario.dbo.IvCargaExistencia c ORDER BY c.Id DESC;
 END;
 IF @Origen IS NULL OR @Origen=N'Nomina'
 INSERT #v SELECT N'Nomina',N'Asiento',a.Id,h.Id,h.DocumentoId,N'Asiento #'+CONVERT(nvarchar(20),a.Id)+N' · '+p.Codigo,p.Fin,a.TotalDebito,
  CASE WHEN empresa.Nit<>dbo.fn_Cn_Parametro(N'EmpresaNit') OR (a.Estado=N'Preparado' AND l.Estado NOT IN(N'Aprobada',N'Cerrada')) THEN N'Por revisar' WHEN a.Estado=N'Reversado' AND ISNULL(h.Estado,N'')<>N'Omitido' AND h.Id IS NOT NULL AND ISNULL(rv.Estado,N'')<>N'Contabilizado' THEN N'Por revisar' WHEN a.Estado=N'Reversado' THEN N'Omitido' WHEN h.Id IS NULL THEN N'Pendiente' ELSE h.Estado END,
  CASE WHEN empresa.Nit<>dbo.fn_Cn_Parametro(N'EmpresaNit') THEN N'La empresa de la liquidación no corresponde a la empresa configurada en este libro.' WHEN a.Estado=N'Preparado' AND l.Estado NOT IN(N'Aprobada',N'Cerrada') THEN N'La liquidación todavía no está aprobada o cerrada.' WHEN a.Estado=N'Reversado' THEN N'Asiento reversado en Nómina: recibe la actualización y revisa su reversión contable. Los asientos de prueba se excluyen.' WHEN h.Id IS NULL THEN N'Asiento real preparado en Nómina; pendiente de recibir. Revisa cuentas, terceros y equivalencias de centros.' ELSE ISNULL(h.Mensaje,N'El hecho y su comprobante pueden consultarse desde Integración.') END,NULL
 FROM SigavSeguridad.dbo.NmAsientoInterno a JOIN SigavSeguridad.dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN SigavSeguridad.dbo.NmPeriodo p ON p.Id=l.PeriodoId JOIN SigavSeguridad.dbo.vw_Nm_Empresa empresa ON empresa.Id=p.EmpresaId
 LEFT JOIN dbo.CnHecho h ON h.Origen=N'Nomina' AND h.Hecho=N'Liquidacion' AND h.Clave=CONVERT(nvarchar(80),a.Id)
 LEFT JOIN dbo.CnHecho rv ON rv.Origen=N'Nomina' AND rv.Hecho=N'Reversion' AND rv.Clave=CONVERT(nvarchar(80),a.Id)
 WHERE a.EsPrueba=0 AND l.EsPrueba=0;
 IF @Origen IS NULL OR @Origen=N'ActivoFijo'
 INSERT #v SELECT N'ActivoFijo',N'Activo',e.Id,NULL,NULL,e.Codigo+N' · '+e.Nombre,COALESCE(e.PuestaServicio,e.FechaCompra),e.Costo,
  CASE WHEN e.Costo<=0 OR e.ValorResidual<0 OR e.ValorResidual>e.Costo OR e.VidaUtilMeses<=0 OR COALESCE(e.PuestaServicio,e.FechaCompra) IS NULL OR NULLIF(LTRIM(RTRIM(e.Factura)),N'') IS NULL THEN N'Por completar' ELSE N'Por revisar' END,
  CASE WHEN e.Costo<=0 THEN N'Completa el costo respaldado del activo.' WHEN e.ValorResidual<0 OR e.ValorResidual>e.Costo OR e.VidaUtilMeses<=0 THEN N'Revisa el valor residual y la vida útil.' WHEN COALESCE(e.PuestaServicio,e.FechaCompra) IS NULL THEN N'Completa la fecha de compra o puesta en servicio.' WHEN NULLIF(LTRIM(RTRIM(e.Factura)),N'') IS NULL THEN N'Completa la referencia del soporte de adquisición.' ELSE N'Datos disponibles para revisión financiera. Esta consulta no contabiliza adquisiciones ni depreciación: evita duplicar compras registradas por proveedor.' END,e.Especialidad
 FROM SigavSeguridad.dbo.AfEquipo e WHERE e.Activo=1 AND e.Estado<>N'Baja';
 DELETE #v WHERE (@Estado IS NOT NULL AND Estado<>@Estado) OR (@Desde IS NOT NULL AND (Fecha IS NULL OR Fecha<@Desde)) OR (@Hasta IS NOT NULL AND (Fecha IS NULL OR Fecha>@Hasta)) OR (@Q IS NOT NULL AND NOT(Referencia LIKE @B OR Observacion LIKE @B OR Origen LIKE @B));
 SELECT Origen _Origen,Clase _Clase,OrigenId _OrigenId,HechoId _HechoId,DocumentoId _DocumentoId,Especialidad _Especialidad,Origen [Módulo],Clase [Registro],Referencia [Referencia],Fecha [Fecha],Valor [Valor],Estado [Estado],Observacion [Observación]
 FROM #v ORDER BY Origen,Estado,Fecha DESC,Clase,OrigenId OFFSET CASE WHEN @Exportar=1 THEN 0 ELSE (@Pagina-1)*50 END ROWS FETCH NEXT @N ROWS ONLY;
 SELECT COUNT(*) Total FROM #v;
 SELECT Origen,COUNT(*) Registros,SUM(CASE WHEN Estado IN(N'Por revisar',N'Por completar',N'Error',N'Pendiente') THEN 1 ELSE 0 END) Pendientes FROM #v GROUP BY Origen ORDER BY Origen;
END;
GO
