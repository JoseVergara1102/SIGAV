-- Contabilización de nómina: lo que entrega Nómina y lo que ya está en el libro, con los mismos filtros. Solo consulta; no cambia datos.
-- Resultados: 0 filas, 1 total, 2 sumas, 3 rango aplicado, 4 meses, 5 quincenas, 6 centros.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Nomina @UsuarioId int,@Vista nvarchar(20),@Desde int=NULL,@Hasta int=NULL,@Parte nvarchar(20)=NULL,@Estado nvarchar(20)=NULL,@Quincena nvarchar(40)=NULL,@CuentaId int=NULL,@TerceroId int=NULL,@CentroId int=NULL,@Q nvarchar(100)=NULL,@Grupo nvarchar(20)=NULL,@HechoId int=NULL,@DocumentoId int=NULL,@Pagina int=1,@Exportar bit=0 AS
BEGIN
 SET NOCOUNT ON;DECLARE @A nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,N'con.nomina',@A;
 IF @Vista IS NULL OR @Vista NOT IN(N'Recepcion',N'Movimientos',N'Resumen',N'Costos',N'Saldos',N'Revision') THROW 51303,N'La consulta de nómina no es válida.',1;
 IF @Pagina IS NULL OR @Pagina NOT BETWEEN 1 AND 1000000 THROW 51303,N'La página no es válida.',1;
 IF @Parte IS NOT NULL AND @Parte NOT IN(N'Liquidacion',N'Provision',N'Aportes',N'Prestacion',N'Pago') THROW 51303,N'Selecciona una parte de la nómina válida.',1;
 IF @Estado IS NOT NULL AND @Estado NOT IN(N'Por recibir',N'Pendiente',N'Error',N'Contabilizado',N'Reversado',N'Omitido',N'Sin aprobar',N'Por reversar') THROW 51303,N'El estado de consulta no es válido.',1;
 SET @Grupo=ISNULL(@Grupo,CASE @Vista WHEN N'Costos' THEN N'Centro' ELSE N'Cuenta' END);
 IF @Grupo NOT IN(N'Cuenta',N'Concepto',N'Centro',N'Tercero',N'Quincena',N'Mes') THROW 51303,N'Selecciona una agrupación válida.',1;
 DECLARE @Nit nvarchar(200)=dbo.fn_Cn_Parametro(N'EmpresaNit'),@N int=CASE WHEN @Exportar=1 THEN 200000 ELSE 100 END,@S int;SET @S=CASE WHEN @Exportar=1 THEN 0 ELSE (@Pagina-1)*@N END;
 SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');DECLARE @P nvarchar(402)=REPLACE(REPLACE(REPLACE(@Q,N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%';DECLARE @B nvarchar(404)=N'%'+@P;

 -- Un registro por documento de Nómina. Lo reversado en Nómina que nunca llegó al libro no se muestra.
 SELECT v.Hecho,v.Numero,v.Clave,v.Fecha,YEAR(v.Fecha)*100+MONTH(v.Fecha) Mes,p.Codigo Quincena,CONVERT(nvarchar(300),v.Detalle) Referencia,v.Valor,h.Id HechoId,d.Id DocumentoId,d.Codigo Comprobante,h.Mensaje,
  CASE v.Hecho WHEN N'Liquidacion' THEN 1 WHEN N'Provision' THEN 2 WHEN N'Aportes' THEN 3 WHEN N'Prestacion' THEN 4 ELSE 5 END Orden,CASE v.Hecho WHEN N'Liquidacion' THEN N'Nómina' WHEN N'Provision' THEN N'Provisiones' WHEN N'Aportes' THEN N'Parafiscales' WHEN N'Prestacion' THEN N'Prestaciones' ELSE N'Pagos' END Parte,
  CONVERT(nvarchar(20),CASE WHEN d.Estado=N'Contabilizado' AND v.Estado=N'Reversado' THEN N'Por reversar' WHEN d.Estado IN(N'Contabilizado',N'Reversado') THEN d.Estado WHEN v.Estado=N'NoListo' THEN N'Sin aprobar' WHEN h.Id IS NULL THEN N'Por recibir' WHEN h.Estado IN(N'Error',N'Omitido') THEN h.Estado ELSE N'Pendiente' END) Estado,
  (SELECT SUM(m.Valor) FROM dbo.CnMovimiento m WHERE m.DocumentoId=d.Id AND m.Valor>0 AND d.Estado=N'Contabilizado') Libro
 INTO #Todo FROM SigavSeguridad.dbo.vw_Nm_HechoContable v LEFT JOIN dbo.CnHecho h ON h.Origen=N'Nomina' AND h.Hecho=v.Hecho AND h.Clave=v.Clave LEFT JOIN dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId AND d.Estado IN(N'Contabilizado',N'Reversado')
 LEFT JOIN SigavSeguridad.dbo.NmAsientoInterno a ON v.Hecho IN(N'Liquidacion',N'Provision',N'Aportes') AND a.Id=v.Numero LEFT JOIN SigavSeguridad.dbo.NmLiquidacion q ON q.Id=a.LiquidacionId LEFT JOIN SigavSeguridad.dbo.NmPeriodo p ON p.Id=q.PeriodoId
 WHERE v.EsPrueba=0 AND v.Nit=@Nit AND NOT(v.Estado=N'Reversado' AND ISNULL(d.Estado,N'')<>N'Contabilizado');

 IF @HechoId IS NOT NULL OR @DocumentoId IS NOT NULL SELECT @Desde=MIN(Mes),@Hasta=MAX(Mes) FROM #Todo WHERE (@HechoId IS NULL OR HechoId=@HechoId) AND (@DocumentoId IS NULL OR DocumentoId=@DocumentoId);
 SET @Hasta=COALESCE(@Hasta,(SELECT MAX(Mes) FROM #Todo),YEAR(GETDATE())*100+MONTH(GETDATE()));SET @Desde=COALESCE(@Desde,@Hasta/100*100+1);
 IF @Desde>@Hasta OR @Desde/100 NOT BETWEEN 2000 AND 2099 OR @Hasta/100 NOT BETWEEN 2000 AND 2099 OR @Desde%100 NOT BETWEEN 1 AND 12 OR @Hasta%100 NOT BETWEEN 1 AND 12 THROW 51303,N'Selecciona un rango de meses válido.',1;
 SELECT * INTO #H FROM #Todo WHERE Mes BETWEEN @Desde AND @Hasta AND (@Parte IS NULL OR Hecho=@Parte) AND (@Estado IS NULL OR Estado=@Estado) AND (@Quincena IS NULL OR Quincena=@Quincena) AND (@HechoId IS NULL OR HechoId=@HechoId) AND (@DocumentoId IS NULL OR DocumentoId=@DocumentoId);

 -- Líneas: las del libro si está contabilizado; si no, las que preparó Nómina con la misma regla de centros que se usará al contabilizar.
 CREATE TABLE #L(Hecho nvarchar(20),Parte nvarchar(20),Orden int,Mes int,Quincena nvarchar(40),Fecha date,HechoId int,DocumentoId int,Comprobante nvarchar(60),Estado nvarchar(20),Linea bigint,CuentaId int,Cuenta nvarchar(30),CuentaNombre nvarchar(250),Clase char(1),Identificacion nvarchar(50),Tercero nvarchar(250),CentroId int,Centro nvarchar(20),CentroNombre nvarchar(150),Concepto nvarchar(300),Debito decimal(19,4),Credito decimal(19,4),Base decimal(19,4),PideBase bit);
 IF @Vista IN(N'Movimientos',N'Resumen',N'Costos',N'Revision')
 BEGIN
  SELECT DISTINCT x.CentroCostoId Clave,dbo.fn_Cn_CentroOrigen(N'Nomina',CONVERT(nvarchar(60),x.CentroCostoId),k.Codigo) Codigo,k.Codigo+N' '+k.Nombre Origen INTO #C
  FROM(SELECT DISTINCT l.CentroCostoId FROM SigavSeguridad.dbo.vw_Nm_HechoContableLinea l JOIN #H h ON h.Hecho=l.Hecho AND h.Numero=l.Numero)x LEFT JOIN SigavSeguridad.dbo.NmCatalogo k ON k.Id=x.CentroCostoId AND k.Tipo=N'centros-costo';
  INSERT #L SELECT h.Hecho,h.Parte,h.Orden,h.Mes,h.Quincena,h.Fecha,h.HechoId,h.DocumentoId,h.Comprobante,h.Estado,m.Linea,c.Id,c.Codigo,c.Nombre,c.Clase,t.Identificacion,RTRIM(t.Nombre),k.Id,k.Codigo,RTRIM(k.Nombre),m.Detalle,CASE WHEN m.Valor>0 THEN m.Valor ELSE 0 END,CASE WHEN m.Valor<0 THEN -m.Valor ELSE 0 END,m.Base,c.ExigeBase
  FROM #H h JOIN dbo.CnMovimiento m ON m.DocumentoId=h.DocumentoId JOIN dbo.CnCuenta c ON c.Id=m.CuentaId JOIN dbo.CnTercero t ON t.Id=m.TerceroId LEFT JOIN dbo.CnCentro k ON k.Id=m.CentroId WHERE h.Estado IN(N'Contabilizado',N'Por reversar');
  INSERT #L SELECT h.Hecho,h.Parte,h.Orden,h.Mes,h.Quincena,h.Fecha,h.HechoId,NULL,NULL,h.Estado,l.Orden,c.Id,l.Cuenta,ISNULL(c.Nombre,N'La cuenta no existe en Contabilidad'),LEFT(l.Cuenta,1),l.Identificacion,RTRIM(COALESCE(t.Nombre,z.Nombre,N'')),k.Id,k.Codigo,RTRIM(k.Nombre),l.Descripcion,l.Debito,l.Credito,l.Base,ISNULL(c.ExigeBase,0)
  FROM #H h JOIN SigavSeguridad.dbo.vw_Nm_HechoContableLinea l ON l.Hecho=h.Hecho AND l.Numero=h.Numero LEFT JOIN dbo.CnCuenta c ON c.Codigo=l.Cuenta LEFT JOIN dbo.CnTercero t ON t.Identificacion=l.Identificacion LEFT JOIN SigavSeguridad.dbo.vw_Nm_TerceroContable z ON t.Id IS NULL AND z.Identificacion=l.Identificacion
  LEFT JOIN #C o ON o.Clave=l.CentroCostoId LEFT JOIN dbo.CnCentro k ON k.Codigo=o.Codigo AND (c.ExigeCentro=1 OR LEFT(l.Cuenta,1) IN('4','5','6','7')) WHERE h.Estado IN(N'Por recibir',N'Pendiente',N'Error',N'Sin aprobar') AND l.Debito+l.Credito<>0;
 END;
 DECLARE @Ctas TABLE(Id int PRIMARY KEY);IF @CuentaId IS NOT NULL INSERT @Ctas SELECT CuentaId FROM dbo.vw_Cn_Ruta WHERE AncestroId=@CuentaId;DECLARE @Ide nvarchar(50)=(SELECT Identificacion FROM dbo.CnTercero WHERE Id=@TerceroId);
 IF @Vista IN(N'Movimientos',N'Resumen',N'Costos') DELETE #L WHERE (@CuentaId IS NOT NULL AND (CuentaId IS NULL OR CuentaId NOT IN(SELECT Id FROM @Ctas))) OR (@TerceroId IS NOT NULL AND Identificacion<>ISNULL(@Ide,N'')) OR (@CentroId IS NOT NULL AND ISNULL(CentroId,0)<>@CentroId)
  OR (@Q IS NOT NULL AND NOT(Cuenta LIKE @P OR CuentaNombre LIKE @B OR ISNULL(Concepto,N'') LIKE @B OR Tercero LIKE @B OR Identificacion LIKE @P OR ISNULL(Comprobante,N'')=@Q));

 IF @Vista=N'Recepcion'
 BEGIN
  DELETE #H WHERE @Q IS NOT NULL AND NOT(Referencia LIKE @B OR ISNULL(Comprobante,N'')=@Q);
  SELECT HechoId _HechoId,DocumentoId _DocumentoId,Hecho _Hecho,Mes _Mes,ISNULL(Quincena,N'') [Quincena],Parte [Parte],Referencia [Referencia],Fecha [Fecha],Valor [Valor en Nómina],Libro [Valor en el libro],Valor-Libro [Diferencia],ISNULL(Comprobante,N'') [Comprobante],Estado [Estado],CASE WHEN Estado IN(N'Error',N'Omitido',N'Reversado') THEN ISNULL(Mensaje,N'') ELSE N'' END [Observación] FROM #H ORDER BY Fecha DESC,Quincena DESC,Orden,Numero;
  SELECT COUNT(*) Total FROM #H;
  SELECT ISNULL(SUM(Valor),0) [Recibido de Nómina],ISNULL(SUM(Libro),0) [En el libro],ISNULL(SUM(CASE WHEN Estado IN(N'Por recibir',N'Pendiente',N'Error',N'Sin aprobar') THEN Valor END),0) [Por contabilizar],ISNULL(SUM(ABS(Valor-Libro)),0) [Diferencia] FROM #H;
 END;
 IF @Vista=N'Movimientos'
 BEGIN
  SELECT HechoId _HechoId,DocumentoId _DocumentoId,CuentaId _CuentaId,Fecha [Fecha],ISNULL(Quincena,N'') [Quincena],Parte [Parte],ISNULL(Comprobante,N'') [Comprobante],Cuenta [Cuenta],CuentaNombre [Nombre de la cuenta],Identificacion [Identificación],Tercero [Tercero],ISNULL(Centro+N' '+CentroNombre,N'') [Centro],ISNULL(Concepto,N'') [Concepto],Base [Base],Debito [Débito],Credito [Crédito],Estado [Estado] FROM #L ORDER BY Fecha,Orden,HechoId,Linea OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM #L;SELECT ISNULL(SUM(Debito),0) [Débito],ISNULL(SUM(Credito),0) [Crédito],ISNULL(SUM(Debito-Credito),0) [Diferencia] FROM #L;
 END;
 IF @Vista IN(N'Resumen',N'Costos')
 BEGIN
  -- El costo son las cuentas de gasto y costo (clases 5, 6 y 7): lo que asume la empresa.
  SELECT l.*,CASE @Grupo WHEN N'Cuenta' THEN l.Cuenta WHEN N'Concepto' THEN ISNULL(l.Concepto,N'') WHEN N'Centro' THEN ISNULL(l.Centro,N'') WHEN N'Tercero' THEN l.Identificacion WHEN N'Mes' THEN STUFF(CONVERT(nvarchar(6),l.Mes),5,0,N'-') ELSE ISNULL(l.Quincena,N'') END Clave,
   CASE @Grupo WHEN N'Cuenta' THEN l.CuentaNombre WHEN N'Centro' THEN ISNULL(l.CentroNombre,N'Sin centro de costo') WHEN N'Tercero' THEN l.Tercero WHEN N'Quincena' THEN CASE WHEN l.Quincena IS NULL THEN N'Prestaciones y pagos' ELSE N'' END ELSE N'' END Nombre,CASE @Grupo WHEN N'Cuenta' THEN l.CuentaId WHEN N'Centro' THEN l.CentroId END Ref INTO #G FROM #L l WHERE @Vista=N'Resumen' OR l.Clase IN('5','6','7');
  IF @Vista=N'Resumen'
  BEGIN
   SELECT MAX(Ref) _Ref,Clave [Código],MAX(Nombre) [Nombre],COUNT(*) [Líneas],SUM(Debito) [Débitos],SUM(Credito) [Créditos],SUM(Debito-Credito) [Neto] INTO #R FROM #G GROUP BY Clave;
   SELECT * FROM #R ORDER BY [Código] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #R;SELECT ISNULL(SUM([Débitos]),0) [Débitos],ISNULL(SUM([Créditos]),0) [Créditos],ISNULL(SUM([Neto]),0) [Neto] FROM #R;
  END
  ELSE
  BEGIN
   DECLARE @T decimal(19,4)=(SELECT SUM(Debito-Credito) FROM #G);
   SELECT MAX(Ref) _Ref,Clave [Código],MAX(Nombre) [Nombre],SUM(CASE WHEN Hecho=N'Liquidacion' THEN Debito-Credito ELSE 0 END) [Nómina],SUM(CASE WHEN Hecho=N'Provision' THEN Debito-Credito ELSE 0 END) [Provisiones],SUM(CASE WHEN Hecho=N'Aportes' THEN Debito-Credito ELSE 0 END) [Parafiscales],SUM(CASE WHEN Hecho IN(N'Prestacion',N'Pago') THEN Debito-Credito ELSE 0 END) [Prestaciones],SUM(Debito-Credito) [Costo total],CONVERT(decimal(9,2),SUM(Debito-Credito)*100/NULLIF(@T,0)) [Participación %] INTO #K FROM #G GROUP BY Clave;
   IF @Grupo IN(N'Mes',N'Quincena') SELECT * FROM #K ORDER BY [Código] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;ELSE SELECT * FROM #K ORDER BY [Costo total] DESC,[Código] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
   SELECT COUNT(*) Total FROM #K;SELECT ISNULL(SUM([Nómina]),0) [Nómina],ISNULL(SUM([Provisiones]),0) [Provisiones],ISNULL(SUM([Parafiscales]),0) [Parafiscales],ISNULL(SUM([Prestaciones]),0) [Prestaciones],ISNULL(SUM([Costo total]),0) [Costo total] FROM #K;
  END;
 END;
 IF @Vista=N'Saldos'
 BEGIN
  -- Cuentas de pasivo que usa Nómina, con todos los movimientos del libro: también pagos y ajustes hechos en Contabilidad.
  SELECT DISTINCT c.Id INTO #U FROM SigavSeguridad.dbo.vw_Nm_HechoContableLinea l JOIN #Todo t ON t.Hecho=l.Hecho AND t.Numero=l.Numero JOIN dbo.CnCuenta c ON c.Codigo=l.Cuenta AND c.Clase='2' WHERE @CuentaId IS NULL OR c.Id IN(SELECT Id FROM @Ctas);
  SELECT c.Id _CuentaId,CASE WHEN @Grupo=N'Tercero' THEN t.Id END _TerceroId,c.Codigo [Cuenta],c.Nombre [Nombre de la cuenta],CASE WHEN @Grupo=N'Tercero' THEN t.Identificacion ELSE N'' END [Identificación],CASE WHEN @Grupo=N'Tercero' THEN t.Nombre ELSE N'' END [Tercero],-SUM(CASE WHEN s.PeriodoId<@Desde THEN s.Valor ELSE 0 END) [Saldo anterior],SUM(CASE WHEN s.PeriodoId>=@Desde THEN s.Credito ELSE 0 END) [Causado],SUM(CASE WHEN s.PeriodoId>=@Desde THEN s.Debito ELSE 0 END) [Pagado o cruzado],-SUM(s.Valor) [Saldo por pagar]
  INTO #S FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN #U u ON u.Id=s.CuentaId JOIN dbo.CnCuenta c ON c.Id=s.CuentaId JOIN dbo.CnTercero t ON t.Id=s.TerceroId WHERE s.PeriodoId<=@Hasta AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@Q IS NULL OR c.Codigo LIKE @P OR c.Nombre LIKE @B OR (@Grupo=N'Tercero' AND (t.Nombre LIKE @B OR t.Identificacion LIKE @P)))
  GROUP BY c.Id,c.Codigo,c.Nombre,CASE WHEN @Grupo=N'Tercero' THEN t.Id END,CASE WHEN @Grupo=N'Tercero' THEN t.Identificacion ELSE N'' END,CASE WHEN @Grupo=N'Tercero' THEN t.Nombre ELSE N'' END HAVING SUM(s.Debito)+SUM(s.Credito)<>0;
  SELECT * FROM #S ORDER BY [Cuenta],[Tercero] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #S;SELECT ISNULL(SUM([Saldo anterior]),0) [Saldo anterior],ISNULL(SUM([Causado]),0) [Causado],ISNULL(SUM([Pagado o cruzado]),0) [Pagado o cruzado],ISNULL(SUM([Saldo por pagar]),0) [Saldo por pagar] FROM #S;
 END;
 IF @Vista=N'Revision'
 BEGIN
  DECLARE @R TABLE(HechoId int,DocumentoId int,Fecha date,Quincena nvarchar(40),Parte nvarchar(20),Orden int,Impide bit,Revision nvarchar(80),Detalle nvarchar(1000),Lineas int,Valor decimal(19,4));
  INSERT @R SELECT HechoId,NULL,Fecha,Quincena,Parte,Orden,1,N'Error al contabilizar',ISNULL(Mensaje,N''),NULL,Valor FROM #H WHERE Estado=N'Error';
  INSERT @R SELECT HechoId,NULL,Fecha,Quincena,Parte,Orden,1,N'Sin aprobar en Nómina',N'El documento todavía no está aprobado, cerrado o pagado en Nómina.',NULL,Valor FROM #H WHERE Estado=N'Sin aprobar';
  INSERT @R SELECT HechoId,NULL,h.Fecha,h.Quincena,h.Parte,h.Orden,1,N'Periodo contable no abierto',N'El periodo '+STUFF(CONVERT(nvarchar(6),h.Mes),5,0,N'-')+N' no está abierto en Contabilidad.',NULL,h.Valor FROM #H h WHERE h.Estado IN(N'Por recibir',N'Pendiente',N'Error') AND NOT EXISTS(SELECT 1 FROM dbo.CnPeriodo p WHERE p.Id=h.Mes AND p.Estado=N'Abierto');
  INSERT @R SELECT l.HechoId,NULL,l.Fecha,l.Quincena,l.Parte,l.Orden,1,CASE WHEN c.Id IS NULL THEN N'Cuenta inexistente' ELSE N'Cuenta que no recibe movimientos' END,N'Cuenta '+l.Cuenta+CASE WHEN c.Id IS NULL THEN N': no está en el plan de cuentas.' WHEN c.Activo=0 THEN N' '+c.Nombre+N': está inactiva.' WHEN c.Detalle=0 THEN N' '+c.Nombre+N': es una cuenta de grupo.' ELSE N' '+c.Nombre+N': está bloqueada para esa fecha.' END,COUNT(*),SUM(l.Debito+l.Credito) FROM #L l LEFT JOIN dbo.CnCuenta c ON c.Id=l.CuentaId WHERE l.DocumentoId IS NULL AND (c.Id IS NULL OR c.Activo=0 OR c.Detalle=0 OR c.BloqueadaHasta>=l.Fecha) GROUP BY l.HechoId,l.Fecha,l.Quincena,l.Parte,l.Orden,l.Cuenta,c.Id,c.Nombre,c.Activo,c.Detalle;
  INSERT @R SELECT h.HechoId,NULL,h.Fecha,h.Quincena,h.Parte,h.Orden,1,N'Centro sin equivalencia',N'El centro '+ISNULL(o.Origen,CONVERT(nvarchar(20),l.CentroCostoId))+N' de Nómina no tiene un centro contable activo.',COUNT(*),SUM(l.Debito+l.Credito) FROM #H h JOIN SigavSeguridad.dbo.vw_Nm_HechoContableLinea l ON l.Hecho=h.Hecho AND l.Numero=h.Numero JOIN #C o ON o.Clave=l.CentroCostoId WHERE o.Codigo IS NULL AND h.Estado IN(N'Por recibir',N'Pendiente',N'Error',N'Sin aprobar') GROUP BY h.HechoId,h.Fecha,h.Quincena,h.Parte,h.Orden,o.Origen,l.CentroCostoId;
  INSERT @R SELECT l.HechoId,NULL,l.Fecha,l.Quincena,l.Parte,l.Orden,1,N'Tercero inactivo',N'El tercero '+l.Identificacion+N' '+l.Tercero+N' está inactivo en Contabilidad.',COUNT(*),SUM(l.Debito+l.Credito) FROM #L l JOIN dbo.CnTercero t ON t.Identificacion=l.Identificacion AND t.Activo=0 WHERE l.DocumentoId IS NULL GROUP BY l.HechoId,l.Fecha,l.Quincena,l.Parte,l.Orden,l.Identificacion,l.Tercero;
  INSERT @R SELECT HechoId,NULL,Fecha,Quincena,Parte,Orden,1,N'Asiento descuadrado',N'Los débitos y créditos preparados en Nómina no son iguales.',COUNT(*),SUM(Debito-Credito) FROM #L WHERE DocumentoId IS NULL GROUP BY HechoId,Fecha,Quincena,Parte,Orden,Hecho HAVING SUM(Debito)<>SUM(Credito);
  INSERT @R SELECT HechoId,NULL,Fecha,Quincena,Parte,Orden,1,N'Falta la base de cálculo',N'Cuenta '+Cuenta+N' '+MAX(CuentaNombre)+N': exige base y Nómina no la envió.',COUNT(*),SUM(Debito+Credito) FROM #L WHERE DocumentoId IS NULL AND PideBase=1 AND ISNULL(Base,0)=0 GROUP BY HechoId,Fecha,Quincena,Parte,Orden,Cuenta;
  INSERT @R SELECT HechoId,DocumentoId,Fecha,Quincena,Parte,Orden,0,N'Diferencia con el libro',N'El comprobante '+Comprobante+N' no suma lo mismo que el documento de Nómina.',NULL,Valor-Libro FROM #H WHERE Estado=N'Contabilizado' AND Valor<>ISNULL(Libro,0);
  INSERT @R SELECT HechoId,DocumentoId,Fecha,Quincena,Parte,Orden,0,N'Reversada en Nómina',N'Nómina reversó este documento y el comprobante '+Comprobante+N' sigue en el libro. Busca documentos nuevos para recibir su reversión.',NULL,Valor FROM #H WHERE Estado=N'Por reversar';
  INSERT @R SELECT HechoId,DocumentoId,Fecha,Quincena,Parte,Orden,0,N'Reversada en Contabilidad',N'El comprobante '+Comprobante+N' se reversó aquí. Para contabilizar de nuevo, usa Revertir contabilización en Nómina.',NULL,Valor FROM #H WHERE Estado=N'Reversado';
  INSERT @R SELECT HechoId,NULL,Fecha,Quincena,Parte,Orden,0,N'Por recibir',N'Está listo en Nómina y todavía no se ha recibido en Contabilidad.',NULL,Valor FROM #H WHERE Estado=N'Por recibir';
  INSERT @R SELECT HechoId,NULL,Fecha,Quincena,Parte,Orden,0,N'Omitida',ISNULL(Mensaje,N'Se omitió en Contabilidad.'),NULL,Valor FROM #H WHERE Estado=N'Omitido';
  SELECT HechoId _HechoId,DocumentoId _DocumentoId,CASE WHEN Impide=1 THEN N'Impide contabilizar' ELSE N'Por revisar' END [Nivel],ISNULL(Quincena,N'') [Quincena],Parte [Parte],Fecha [Fecha],Revision [Revisión],Detalle [Detalle],Lineas [Líneas],Valor [Valor] FROM @R WHERE @Q IS NULL OR Revision LIKE @B OR Detalle LIKE @B ORDER BY Impide DESC,Fecha,Orden,Revision,Detalle OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM @R WHERE @Q IS NULL OR Revision LIKE @B OR Detalle LIKE @B;
  SELECT COUNT(*) Documentos,(SELECT COUNT(DISTINCT CONCAT(Quincena,N'|',Parte,N'|',HechoId)) FROM @R WHERE Impide=1) Impedidos FROM #H WHERE Estado IN(N'Por recibir',N'Pendiente',N'Error',N'Sin aprobar');
 END;
 SELECT @Desde Desde,@Hasta Hasta;
 SELECT Mes Id FROM #Todo UNION SELECT @Desde UNION SELECT @Hasta UNION SELECT Id FROM dbo.CnPeriodo WHERE Id/100 IN(SELECT Mes/100 FROM #Todo) ORDER BY 1 DESC;
 SELECT DISTINCT Quincena Codigo FROM #Todo WHERE Quincena IS NOT NULL ORDER BY 1 DESC;
 SELECT Id,Codigo,RTRIM(Nombre) Nombre FROM dbo.CnCentro WHERE Detalle=1 AND Activo=1 ORDER BY Codigo;
END;
GO
