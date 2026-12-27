-- Consultas de pantalla. Las columnas que empiezan por "_" son de apoyo y no se muestran.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Consultar @UsuarioId int,@Vista nvarchar(30),@Tipo nvarchar(30)=NULL,@Id int=NULL,@Q nvarchar(150)=NULL,@Estado nvarchar(20)=NULL,@CuentaId int=NULL,@TerceroId int=NULL,@Desde date=NULL,@Hasta date=NULL,@Pagina int=1,@Exportar bit=0 AS
BEGIN
 SET NOCOUNT ON;SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');SET @Tipo=NULLIF(LTRIM(RTRIM(@Tipo)),N'');SET @Estado=NULLIF(LTRIM(RTRIM(@Estado)),N'');
 IF @Pagina NOT BETWEEN 1 AND 1000000 THROW 51303,N'La página solicitada está fuera del rango permitido.',1;
 IF @Desde>@Hasta OR YEAR(@Desde) NOT BETWEEN 1900 AND 2099 OR YEAR(@Hasta) NOT BETWEEN 1900 AND 2099 THROW 51303,N'Selecciona fechas válidas y en orden entre 1900 y 2099.',1;
 IF @Vista IN(N'Cuentas',N'Terceros',N'Catalogo') AND @Estado IS NOT NULL AND @Estado NOT IN(N'activo',N'inactivo') THROW 51303,N'El estado de consulta no es válido.',1;
 IF @Vista=N'Documentos' AND @Tipo IS NOT NULL AND (TRY_CONVERT(int,@Tipo) IS NULL OR TRY_CONVERT(int,@Tipo)<=0) THROW 51303,N'Selecciona un tipo de documento válido.',1;
 DECLARE @M nvarchar(80)=CASE @Vista WHEN N'Panel' THEN N'con.panel' WHEN N'Cuentas' THEN N'con.cuentas' WHEN N'Terceros' THEN N'con.terceros' WHEN N'Catalogo' THEN N'con.catalogos' WHEN N'Documentos' THEN N'con.comprobantes' WHEN N'Documento' THEN N'con.comprobantes' WHEN N'Periodos' THEN N'con.periodos' WHEN N'Diferidos' THEN N'con.diferidos' WHEN N'Diferido' THEN N'con.diferidos' WHEN N'Conciliaciones' THEN N'con.bancos' WHEN N'Conciliacion' THEN N'con.bancos' WHEN N'Hechos' THEN N'con.integracion' WHEN N'Hecho' THEN N'con.integracion' WHEN N'Reglas' THEN N'con.integracion' WHEN N'Regla' THEN N'con.integracion' WHEN N'Cargas' THEN N'con.integracion' WHEN N'Auditoria' THEN N'con.auditoria' WHEN N'Exogena' THEN N'con.impuestos' ELSE N'con' END,@A nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;
 EXEC dbo.usp_Cn_Acceso @UsuarioId,@M,@A;
 DECLARE @N int=CASE WHEN @Exportar=1 THEN 100000 ELSE 50 END,@S int,@B nvarchar(602)=N'%'+REPLACE(REPLACE(REPLACE(ISNULL(@Q,N''),N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%',@P nvarchar(602)=REPLACE(REPLACE(REPLACE(ISNULL(@Q,N''),N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]')+N'%';SET @S=CASE WHEN @Exportar=1 THEN 0 ELSE (CASE WHEN @Pagina<1 THEN 0 ELSE @Pagina-1 END)*@N END;
 IF @Vista=N'Panel'
 BEGIN
  DECLARE @Per int=(SELECT MAX(PeriodoId) FROM dbo.vw_Cn_Saldo WITH(NOEXPAND) WHERE PeriodoId%100 BETWEEN 1 AND 12);
  DECLARE @T TABLE(Tipo nvarchar(20),Clase char(1),Saldo decimal(19,4),Anio decimal(19,4));INSERT @T SELECT c.Tipo,c.Clase,SUM(s.Valor),SUM(CASE WHEN s.PeriodoId BETWEEN @Per/100*100 AND @Per THEN s.Valor ELSE 0 END) FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId WHERE s.PeriodoId<=@Per GROUP BY c.Tipo,c.Clase;
  SELECT @Per Periodo,(SELECT COUNT(*) FROM dbo.CnDocumento WHERE Estado=N'Borrador') Borradores,(SELECT COUNT(*) FROM dbo.CnHecho WHERE Estado IN(N'Pendiente',N'Error')) Hechos,(SELECT COUNT(*) FROM dbo.CnPeriodo WHERE Estado=N'Abierto') PeriodosAbiertos,ISNULL(SUM(CASE WHEN Tipo IN(N'Caja',N'Banco') THEN Saldo END),0) Disponible,ISNULL(SUM(CASE WHEN Tipo=N'PorCobrar' THEN Saldo END),0) PorCobrar,-ISNULL(SUM(CASE WHEN Tipo=N'PorPagar' THEN Saldo END),0) PorPagar,-ISNULL(SUM(CASE WHEN Clase='4' THEN Anio END),0) Ingresos,ISNULL(SUM(CASE WHEN Clase IN('5','6','7') THEN Anio END),0) Egresos,ISNULL(dbo.fn_Cn_Parametro(N'LibroOficial'),N'No') LibroOficial,(SELECT TOP(1) HastaFecha FROM dbo.CnCarga ORDER BY Id DESC) CargaHasta FROM @T;
  SELECT TOP(12) s.PeriodoId Periodo,-SUM(CASE WHEN c.Clase='4' THEN s.Valor ELSE 0 END) Ingresos,SUM(CASE WHEN c.Clase IN('5','6','7') THEN s.Valor ELSE 0 END) Egresos FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId WHERE s.PeriodoId%100 BETWEEN 1 AND 12 AND c.Clase IN('4','5','6','7') GROUP BY s.PeriodoId ORDER BY s.PeriodoId DESC;
  SELECT TOP(8) Id,Codigo,Tipo,Tercero,Fecha,Total,Estado FROM dbo.vw_Cn_Documento WHERE Origen NOT IN(N'Importado',N'Cierre') ORDER BY Id DESC;RETURN;
 END;
 IF @Vista=N'Opciones'
 BEGIN
  SELECT Id,Codigo,Nombre FROM dbo.CnCentro WHERE Activo=1 AND Detalle=1 ORDER BY Codigo;SELECT Id,Codigo,Nombre,Clase,Manual FROM dbo.CnTipoDocumento WHERE Activo=1 ORDER BY Codigo;SELECT b.Id,b.Codigo,b.Nombre,b.Tipo,b.ConciliaDesde FROM dbo.CnCuentaBancaria b WHERE b.Activo=1 ORDER BY b.Tipo,b.Nombre;
  SELECT k.Id,k.Codigo,k.Nombre,k.IvaTasa,k.RetencionTasa,k.IcaTasa,c.Codigo Cuenta,c.ExigeCentro FROM dbo.CnConcepto k JOIN dbo.CnCuenta c ON c.Id=k.CuentaId WHERE k.Activo=1 ORDER BY k.Nombre;SELECT Id,Estado FROM dbo.CnPeriodo ORDER BY Id DESC;RETURN;
 END;
 IF @Vista=N'BuscarCuenta' BEGIN SELECT TOP(20) Id,Codigo,Nombre,Tipo,Naturaleza,ExigeCentro,ExigeDocumento,ExigeBase,ExigeAuxiliar,Tasa FROM dbo.CnCuenta WHERE (@Id IS NOT NULL AND Id=@Id) OR (@Id IS NULL AND Activo=1 AND (Detalle=1 OR @Estado=N'todas') AND (Codigo LIKE @P OR Nombre LIKE @B) AND (@Tipo IS NULL OR Tipo=@Tipo)) ORDER BY CASE WHEN Codigo LIKE @P THEN 0 ELSE 1 END,Codigo;RETURN;END;
 IF @Vista=N'BuscarTercero' BEGIN SELECT TOP(20) Id,Identificacion Codigo,Nombre,DiasCredito FROM dbo.CnTercero WHERE (@Id IS NOT NULL AND Id=@Id) OR (@Id IS NULL AND Activo=1 AND (Identificacion LIKE @P OR Nombre LIKE @B)) ORDER BY CASE WHEN Identificacion LIKE @P THEN 0 ELSE 1 END,Nombre;RETURN;END;
 IF @Vista=N'BuscarAuxiliar' BEGIN SELECT TOP(20) Id,Codigo,Nombre FROM dbo.CnAuxiliar WHERE (@Id IS NOT NULL AND Id=@Id) OR (@Id IS NULL AND Activo=1 AND (Codigo LIKE @P OR Nombre LIKE @B)) ORDER BY Codigo;RETURN;END;
 IF @Vista=N'Abiertos'
 BEGIN
  SELECT TOP(500) c.Id CuentaId,c.Codigo Cuenta,c.Nombre,m.DocRef,MIN(m.FechaRef) Fecha,MIN(CASE WHEN (c.Tipo=N'PorCobrar' AND m.Valor>0) OR (c.Tipo=N'PorPagar' AND m.Valor<0) THEN m.Vence END) Vence,ABS(SUM(m.Valor)) Saldo FROM dbo.CnCuenta c JOIN dbo.CnMovimiento m ON m.CuentaId=c.Id AND m.TerceroId=@TerceroId AND m.DocRef IS NOT NULL WHERE c.Tipo=@Tipo AND @Tipo IN(N'PorCobrar',N'PorPagar') AND (@Q IS NULL OR m.DocRef LIKE @P) GROUP BY c.Id,c.Codigo,c.Nombre,c.Tipo,m.DocRef HAVING (c.Tipo=N'PorCobrar' AND SUM(m.Valor)>0) OR (c.Tipo=N'PorPagar' AND SUM(m.Valor)<0) ORDER BY Vence,m.DocRef OPTION(RECOMPILE);RETURN;
 END;
 IF @Vista=N'Cuentas'
 BEGIN
  IF @Id IS NOT NULL BEGIN SELECT *,Tipo TipoCuenta FROM dbo.CnCuenta WHERE Id=@Id;RETURN;END;
  SELECT c.Id _Id,c.Nivel _Nivel,c.Codigo [Código],c.Nombre [Cuenta],CASE WHEN c.Detalle=1 THEN N'Detalle' ELSE N'Grupo' END [Clase],c.Tipo [Uso],CASE c.Naturaleza WHEN 'D' THEN N'Débito' ELSE N'Crédito' END [Naturaleza],c.Tasa [Tasa %],CASE WHEN c.Activo=1 THEN N'Activa' ELSE N'Inactiva' END [Estado] FROM dbo.CnCuenta c WHERE (@Q IS NULL OR c.Codigo LIKE @P OR c.Nombre LIKE @B) AND (@Tipo IS NULL OR c.Tipo=@Tipo) AND (@Estado IS NULL OR c.Activo=CASE @Estado WHEN N'activo' THEN 1 ELSE 0 END) ORDER BY c.Codigo OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.CnCuenta c WHERE (@Q IS NULL OR c.Codigo LIKE @P OR c.Nombre LIKE @B) AND (@Tipo IS NULL OR c.Tipo=@Tipo) AND (@Estado IS NULL OR c.Activo=CASE @Estado WHEN N'activo' THEN 1 ELSE 0 END);RETURN;
 END;
 IF @Vista=N'Terceros'
 BEGIN
  IF @Id IS NOT NULL BEGIN SELECT * FROM dbo.CnTercero WHERE Id=@Id;RETURN;END;
  SELECT t.Id _Id,t.TipoIdentificacion [Tipo],t.Identificacion+ISNULL(N'-'+CONVERT(nvarchar(2),t.DigitoVerificacion),N'') [Identificación],t.Nombre [Nombre],t.Telefono [Teléfono],CASE WHEN t.EsCliente=1 AND t.EsProveedor=1 THEN N'Cliente y proveedor' WHEN t.EsCliente=1 THEN N'Cliente' WHEN t.EsProveedor=1 THEN N'Proveedor' ELSE N'Otro' END [Relación],CASE WHEN t.Activo=1 THEN N'Activo' ELSE N'Inactivo' END [Estado] FROM dbo.CnTercero t WHERE (@Q IS NULL OR t.Identificacion LIKE @P OR t.Nombre LIKE @B) AND (@Tipo IS NULL OR (@Tipo=N'Cliente' AND t.EsCliente=1) OR (@Tipo=N'Proveedor' AND t.EsProveedor=1)) AND (@Estado IS NULL OR t.Activo=CASE @Estado WHEN N'activo' THEN 1 ELSE 0 END) ORDER BY t.Nombre OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.CnTercero t WHERE (@Q IS NULL OR t.Identificacion LIKE @P OR t.Nombre LIKE @B) AND (@Tipo IS NULL OR (@Tipo=N'Cliente' AND t.EsCliente=1) OR (@Tipo=N'Proveedor' AND t.EsProveedor=1)) AND (@Estado IS NULL OR t.Activo=CASE @Estado WHEN N'activo' THEN 1 ELSE 0 END);RETURN;
 END;
 IF @Vista=N'Catalogo'
 BEGIN
  IF @Id IS NOT NULL
  BEGIN
   IF @Tipo=N'Centro' SELECT * FROM dbo.CnCentro WHERE Id=@Id;IF @Tipo=N'TipoDocumento' SELECT * FROM dbo.CnTipoDocumento WHERE Id=@Id;IF @Tipo=N'Auxiliar' SELECT * FROM dbo.CnAuxiliar WHERE Id=@Id;IF @Tipo=N'CuentaBancaria' SELECT *,Tipo TipoBanco FROM dbo.CnCuentaBancaria WHERE Id=@Id;IF @Tipo=N'Concepto' SELECT * FROM dbo.CnConcepto WHERE Id=@Id;RETURN;
  END;
  IF @Tipo=N'Parametro' BEGIN SELECT Clave,Nombre,Valor,Ayuda FROM dbo.CnParametro ORDER BY Orden;RETURN;END;
  DECLARE @C TABLE(Id int,Codigo nvarchar(100),Nombre nvarchar(250),Detalle nvarchar(400),Activo bit);
  IF @Tipo=N'Centro' INSERT @C SELECT c.Id,c.Codigo,c.Nombre,CASE WHEN c.Detalle=0 THEN N'Grupo' ELSE ISNULL(N'Dentro de '+p.Nombre,N'Detalle') END,c.Activo FROM dbo.CnCentro c LEFT JOIN dbo.CnCentro p ON p.Id=c.PadreId;
  IF @Tipo=N'TipoDocumento' INSERT @C SELECT t.Id,t.Codigo,t.Nombre,t.Clase+N' · consecutivo '+CONVERT(nvarchar(12),t.Consecutivo)+ISNULL(N' · se reversa con '+r.Codigo,N''),t.Activo FROM dbo.CnTipoDocumento t LEFT JOIN dbo.CnTipoDocumento r ON r.Id=t.ReversionId;
  IF @Tipo=N'Auxiliar' INSERT @C SELECT Id,Codigo,Nombre,N'',Activo FROM dbo.CnAuxiliar;
  IF @Tipo=N'CuentaBancaria' INSERT @C SELECT b.Id,b.Codigo,b.Nombre,b.Tipo+N' · cuenta contable '+c.Codigo+N' · concilia desde '+CONVERT(nvarchar(6),b.ConciliaDesde),b.Activo FROM dbo.CnCuentaBancaria b JOIN dbo.CnCuenta c ON c.Id=b.CuentaId;
  IF @Tipo=N'Concepto' INSERT @C SELECT k.Id,k.Codigo,k.Nombre,N'Cuenta '+c.Codigo+CASE WHEN k.IvaTasa>0 THEN N' · IVA '+FORMAT(k.IvaTasa,N'0.##')+N' %' ELSE N'' END+CASE WHEN k.RetencionTasa>0 THEN N' · retención '+FORMAT(k.RetencionTasa,N'0.##')+N' %' ELSE N' · sin retención configurada' END,k.Activo FROM dbo.CnConcepto k JOIN dbo.CnCuenta c ON c.Id=k.CuentaId;
  SELECT Id _Id,Codigo [Código],Nombre [Nombre],Detalle [Configuración],CASE WHEN Activo=1 THEN N'Activo' ELSE N'Inactivo' END [Estado] FROM @C WHERE (@Q IS NULL OR Codigo LIKE @P OR Nombre LIKE @B) AND (@Estado IS NULL OR Activo=CASE @Estado WHEN N'activo' THEN 1 ELSE 0 END) ORDER BY Codigo,Id OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM @C WHERE (@Q IS NULL OR Codigo LIKE @P OR Nombre LIKE @B) AND (@Estado IS NULL OR Activo=CASE @Estado WHEN N'activo' THEN 1 ELSE 0 END);RETURN;
 END;
 IF @Vista=N'Documentos'
 BEGIN
  DECLARE @Ti int=TRY_CONVERT(int,@Tipo),@Num nvarchar(20)=CASE WHEN CHARINDEX(N'-',@Q)>0 THEN SUBSTRING(@Q,CHARINDEX(N'-',@Q)+1,20) ELSE @Q END;
  SELECT d.Id INTO #d FROM dbo.CnDocumento d JOIN dbo.CnTipoDocumento t ON t.Id=d.TipoId WHERE (@Ti IS NULL OR d.TipoId=@Ti) AND (@Estado IS NULL OR d.Estado=@Estado) AND (@TerceroId IS NULL OR d.TerceroId=@TerceroId) AND (@Desde IS NULL OR d.Fecha>=@Desde) AND (@Hasta IS NULL OR d.Fecha<=@Hasta) AND (@Q IS NULL OR (d.Numero=@Num AND (CHARINDEX(N'-',@Q)=0 OR t.Codigo=LEFT(@Q,CHARINDEX(N'-',@Q)-1))) OR d.Detalle LIKE @B OR EXISTS(SELECT 1 FROM dbo.CnTercero x WHERE x.Id=d.TerceroId AND (x.Nombre LIKE @B OR x.Identificacion=@Q))) OPTION(RECOMPILE);
  SELECT d.Id _Id,d.Codigo [Comprobante],d.Tipo [Tipo],d.Fecha [Fecha],d.Tercero [Tercero],LEFT(d.Detalle,160) [Descripción],d.Total [Valor],d.Origen [Origen],d.Estado [Estado] FROM dbo.vw_Cn_Documento d JOIN #d x ON x.Id=d.Id ORDER BY d.Fecha DESC,d.Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #d;RETURN;
 END;
 IF @Vista=N'Documento'
 BEGIN
  SELECT d.*,u.Nombre Creador,c.Nombre Contador,o.Codigo OriginalCodigo,r.Codigo ReversionCodigo,CASE WHEN x.TipoIdentificacion=N'NIT' THEN x.Identificacion+ISNULL(N'-'+CONVERT(nvarchar(2),x.DigitoVerificacion),N'') ELSE x.Identificacion END Documento FROM dbo.vw_Cn_Documento d JOIN dbo.CnTercero x ON x.Id=d.TerceroId LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=d.UsuarioId LEFT JOIN dbo.vw_Cn_Usuario c ON c.Id=d.ContabilizadoPor LEFT JOIN dbo.vw_Cn_Documento o ON o.Id=d.ReversaDeId LEFT JOIN dbo.vw_Cn_Documento r ON r.Id=d.ReversadoPorId WHERE d.Id=@Id;
  SELECT TOP(5000) l.*,c.Codigo Cuenta,c.Nombre CuentaNombre,c.Tipo TipoCuenta,t.Identificacion Tercero,t.Nombre TerceroNombre,k.Codigo Centro,a.Codigo Auxiliar,CASE WHEN l.Valor>0 THEN l.Valor ELSE 0 END Debito,CASE WHEN l.Valor<0 THEN -l.Valor ELSE 0 END Credito FROM(SELECT Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago FROM dbo.CnLinea WHERE DocumentoId=@Id UNION ALL SELECT Linea,CuentaId,TerceroId,CentroId,AuxiliarId,Valor,Detalle,DocRef,FechaRef,Vence,Base,Tasa,MedioPago,RefPago FROM dbo.CnMovimiento WHERE DocumentoId=@Id)l JOIN dbo.CnCuenta c ON c.Id=l.CuentaId JOIN dbo.CnTercero t ON t.Id=l.TerceroId LEFT JOIN dbo.CnCentro k ON k.Id=l.CentroId LEFT JOIN dbo.CnAuxiliar a ON a.Id=l.AuxiliarId ORDER BY l.Linea;
  IF EXISTS(SELECT 1 FROM dbo.CnDocumento WHERE Id=@Id AND Estado=N'Borrador') SELECT Linea,Mensaje FROM dbo.fn_Cn_Problemas(@Id) ORDER BY Linea;ELSE SELECT 0 Linea,N'' Mensaje WHERE 1=0;
  SELECT a.Fecha,a.Operacion,a.Motivo,u.Nombre Usuario FROM dbo.CnAuditoria a LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=a.UsuarioId WHERE a.Entidad=N'Documento' AND a.RegistroId=@Id ORDER BY a.Id DESC;RETURN;
 END;
 IF @Vista=N'Periodos'
 BEGIN
  IF @Id IS NULL SELECT @Id=MAX(Id)/100 FROM dbo.CnPeriodo WHERE Estado=N'Abierto' OR Id<=YEAR(GETDATE())*100+12;
  SELECT p.Id,p.Estado,p.Cerrado,p.Motivo,p.Version,u.Nombre Usuario,ISNULL(s.Lineas,0) Lineas,ISNULL(s.Debito,0) Debito FROM dbo.CnPeriodo p LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=p.UsuarioId LEFT JOIN(SELECT PeriodoId,SUM(Lineas) Lineas,SUM(Debito) Debito FROM dbo.vw_Cn_Saldo WITH(NOEXPAND) GROUP BY PeriodoId)s ON s.PeriodoId=p.Id WHERE p.Id/100=@Id ORDER BY p.Id;
  SELECT DISTINCT Id/100 Anio FROM dbo.CnPeriodo ORDER BY 1 DESC;
  SELECT p.Id Periodo,c.* FROM dbo.CnPeriodo p CROSS APPLY dbo.fn_Cn_ControlesPeriodo(p.Id) c WHERE p.Id=(SELECT MIN(Id) FROM dbo.CnPeriodo WHERE Id/100=@Id AND Estado=N'Abierto') ORDER BY c.Orden;
  SELECT d.Id,d.Codigo,d.Origen,d.Total,(SELECT -SUM(CASE WHEN c.Clase='3' THEN m.Valor ELSE 0 END) FROM dbo.CnMovimiento m JOIN dbo.CnCuenta c ON c.Id=m.CuentaId WHERE m.DocumentoId=d.Id) Resultado FROM dbo.vw_Cn_Documento d WHERE d.Clase=N'Cierre' AND d.PeriodoId=@Id*100+13 AND d.Estado=N'Contabilizado' AND d.ReversaDeId IS NULL;RETURN;
 END;
 IF @Vista=N'Diferidos'
 BEGIN
  SELECT d.Id _Id,d.Nombre [Diferido],t.Nombre [Tercero],c.Codigo [Cuenta],d.Inicio [Desde],d.Cuotas [Cuotas],d.Valor [Valor],ISNULL(q.Hecho,0) [Amortizado],d.Valor-ISNULL(q.Hecho,0) [Por amortizar],d.Estado [Estado] FROM dbo.CnDiferido d JOIN dbo.CnTercero t ON t.Id=d.TerceroId JOIN dbo.CnCuenta c ON c.Id=d.CuentaDiferidoId OUTER APPLY(SELECT SUM(Valor) Hecho FROM dbo.CnDiferidoCuota q JOIN dbo.CnDocumento x ON x.Id=q.DocumentoId AND x.Estado=N'Contabilizado' WHERE q.DiferidoId=d.Id)q WHERE (@Q IS NULL OR d.Nombre LIKE @B OR t.Nombre LIKE @B) AND (@Estado IS NULL OR d.Estado=@Estado) ORDER BY d.Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM dbo.CnDiferido d JOIN dbo.CnTercero t ON t.Id=d.TerceroId WHERE (@Q IS NULL OR d.Nombre LIKE @B OR t.Nombre LIKE @B) AND (@Estado IS NULL OR d.Estado=@Estado);RETURN;
 END;
 IF @Vista=N'Diferido'
 BEGIN SELECT d.*,t.Nombre Tercero,c.Codigo+N' · '+c.Nombre CuentaDiferido,r.Codigo+N' · '+r.Nombre CuentaResultado,k.Nombre Centro FROM dbo.CnDiferido d JOIN dbo.CnTercero t ON t.Id=d.TerceroId JOIN dbo.CnCuenta c ON c.Id=d.CuentaDiferidoId JOIN dbo.CnCuenta r ON r.Id=d.CuentaResultadoId LEFT JOIN dbo.CnCentro k ON k.Id=d.CentroId WHERE d.Id=@Id;SELECT q.DocumentoId _DocumentoId,q.Numero [Cuota],q.PeriodoId [Periodo],q.Valor [Valor],ISNULL(x.Codigo,N'Pendiente') [Comprobante],ISNULL(x.Estado,N'') [Estado] FROM dbo.CnDiferidoCuota q LEFT JOIN dbo.vw_Cn_Documento x ON x.Id=q.DocumentoId WHERE q.DiferidoId=@Id ORDER BY q.Numero;RETURN;END;
 IF @Vista=N'Conciliaciones'
 BEGIN SELECT c.Id _Id,b.Nombre [Banco],c.PeriodoId [Periodo],c.SaldoExtracto [Saldo extracto],r.SaldoLibros [Saldo libros],r.Diferencia [Diferencia],c.Estado [Estado] FROM dbo.CnConciliacion c JOIN dbo.CnCuentaBancaria b ON b.Id=c.CuentaBancariaId CROSS APPLY dbo.fn_Cn_ResumenConciliacion(c.Id) r WHERE @Q IS NULL OR b.Nombre LIKE @B ORDER BY c.PeriodoId DESC,b.Nombre OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM dbo.CnConciliacion c JOIN dbo.CnCuentaBancaria b ON b.Id=c.CuentaBancariaId WHERE @Q IS NULL OR b.Nombre LIKE @B;RETURN;END;
 IF @Vista=N'Conciliacion'
 BEGIN
  SELECT c.*,b.Nombre Banco,b.Numero,k.Codigo Cuenta,r.SaldoLibros,r.PendienteLibros,r.PendienteExtracto,r.Diferencia FROM dbo.CnConciliacion c JOIN dbo.CnCuentaBancaria b ON b.Id=c.CuentaBancariaId JOIN dbo.CnCuenta k ON k.Id=b.CuentaId CROSS APPLY dbo.fn_Cn_ResumenConciliacion(c.Id) r WHERE c.Id=@Id;
  SELECT * FROM dbo.fn_Cn_Pendientes(@Id) ORDER BY Lado,Fecha,Id;
  SELECT x.Grupo,x.Automatico,CASE WHEN x.MovimientoId IS NULL THEN 'E' ELSE 'L' END Lado,ISNULL(e.Fecha,m.Fecha) Fecha,ISNULL(e.Descripcion,LEFT(ISNULL(m.Detalle,d.Detalle),250)) Descripcion,ISNULL(e.Referencia,m.RefPago) Referencia,ISNULL(e.Valor,m.Valor) Valor,d.Codigo Documento FROM dbo.CnCruce x LEFT JOIN dbo.CnExtracto e ON e.Id=x.ExtractoId LEFT JOIN dbo.CnMovimiento m ON m.Id=x.MovimientoId LEFT JOIN dbo.vw_Cn_Documento d ON d.Id=m.DocumentoId WHERE x.ConciliacionId=@Id ORDER BY x.Grupo,Lado DESC;RETURN;
 END;
 IF @Vista=N'Hechos'
 BEGIN
  SELECT h.Id _Id,h.Origen [Módulo],r.Nombre [Hecho],h.Clave [Referencia],h.Fecha [Fecha],h.Total [Valor],ISNULL(d.Codigo,N'') [Comprobante],h.Mensaje [Observación],h.Estado [Estado] FROM dbo.CnHecho h JOIN dbo.CnRegla r ON r.Origen=h.Origen AND r.Hecho=h.Hecho LEFT JOIN dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId WHERE (@Tipo IS NULL OR h.Origen=@Tipo) AND (@Estado IS NULL OR h.Estado=@Estado) AND (@Q IS NULL OR h.Clave LIKE @P OR r.Nombre LIKE @B) ORDER BY CASE h.Estado WHEN N'Error' THEN 0 WHEN N'Pendiente' THEN 1 ELSE 2 END,h.Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.CnHecho h JOIN dbo.CnRegla r ON r.Origen=h.Origen AND r.Hecho=h.Hecho WHERE (@Tipo IS NULL OR h.Origen=@Tipo) AND (@Estado IS NULL OR h.Estado=@Estado) AND (@Q IS NULL OR h.Clave LIKE @P OR r.Nombre LIKE @B);
  SELECT o.Origen,(SELECT COUNT(*) FROM dbo.CnHecho h WHERE h.Origen=o.Origen AND h.Estado=N'Pendiente') Pendientes,(SELECT COUNT(*) FROM dbo.CnHecho h WHERE h.Origen=o.Origen AND h.Estado=N'Error') Errores,(SELECT COUNT(*) FROM dbo.CnHecho h WHERE h.Origen=o.Origen AND h.Estado=N'Contabilizado') Contabilizados,(SELECT COUNT(*) FROM dbo.CnRegla r WHERE r.Origen=o.Origen AND r.Activo=1) Reglas FROM(VALUES(N'Asistencial'),(N'Inventario'),(N'Nomina'))o(Origen);
  SELECT TOP(1) c.*,u.Nombre Usuario FROM dbo.CnCarga c LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=c.UsuarioId ORDER BY c.Id DESC;RETURN;
 END;
 IF @Vista=N'Hecho' BEGIN SELECT h.*,r.Nombre,r.Id ReglaId,d.Codigo Comprobante FROM dbo.CnHecho h JOIN dbo.CnRegla r ON r.Origen=h.Origen AND r.Hecho=h.Hecho LEFT JOIN dbo.vw_Cn_Documento d ON d.Id=h.DocumentoId WHERE h.Id=@Id;RETURN;END;
 IF @Vista=N'Reglas' BEGIN SELECT r.Id _Id,r.Origen [Módulo],r.Nombre [Hecho],r.Hecho [Código],ISNULL(t.Codigo+N' · '+t.Nombre,N'Sin definir') [Documento contable],CASE WHEN r.ReversaHecho IS NOT NULL THEN N'Reversa el original' WHEN r.Origen=N'Nomina' THEN N'Cuentas enviadas por Nómina' ELSE CONVERT(nvarchar(10),(SELECT COUNT(*) FROM dbo.CnReglaCuenta c WHERE c.ReglaId=r.Id))+N' cuentas' END [Cuentas],CASE WHEN r.Automatica=1 THEN N'Automática' ELSE N'Con revisión' END [Contabilización],CASE WHEN r.Activo=1 THEN N'Activa' ELSE N'Inactiva' END [Estado] FROM dbo.CnRegla r LEFT JOIN dbo.CnTipoDocumento t ON t.Id=r.TipoDocumentoId ORDER BY r.Origen,r.Id;RETURN;END;
 IF @Vista=N'Regla' BEGIN SELECT * FROM dbo.CnRegla WHERE Id=@Id;SELECT c.*,d.Codigo+N' · '+d.Nombre Debito,k.Codigo+N' · '+k.Nombre Credito FROM dbo.CnReglaCuenta c LEFT JOIN dbo.CnCuenta d ON d.Id=c.CuentaDebitoId LEFT JOIN dbo.CnCuenta k ON k.Id=c.CuentaCreditoId WHERE c.ReglaId=@Id ORDER BY c.Componente,c.Clave;RETURN;END;
 IF @Vista=N'Cargas' BEGIN SELECT TOP(1) c.*,u.Nombre Usuario FROM dbo.CnCarga c LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=c.UsuarioId ORDER BY c.Id DESC;SELECT PeriodoId [Periodo],Lineas [Movimientos],DebitoOrigen [Débitos en origen],DebitoSigav [Débitos en SIGAV],DebitoOrigen-DebitoSigav [Diferencia],CuentasConDiferencia [Cuentas con diferencia] FROM dbo.CnControlCarga WHERE CargaId=(SELECT MAX(Id) FROM dbo.CnCarga) ORDER BY PeriodoId DESC;RETURN;END;
 IF @Vista=N'Exogena'
 BEGIN
  IF @Id IS NOT NULL BEGIN SELECT * FROM dbo.CnExogena WHERE Id=@Id;RETURN;END;
  SELECT e.Id _Id,e.Formato [Formato],e.Concepto [Concepto],e.Nombre [Descripción],ISNULL(c.Codigo+N' · '+c.Nombre,N'Sin cuenta') [Cuenta],e.Columna [Columna],e.Medida [Medida],CASE WHEN e.Activo=1 THEN N'Activo' ELSE N'Inactivo' END [Estado] FROM dbo.CnExogena e LEFT JOIN dbo.CnCuenta c ON c.Id=e.CuentaId WHERE (@Tipo IS NULL OR e.Formato=@Tipo) AND (@Q IS NULL OR e.Concepto LIKE @P OR e.Nombre LIKE @B OR e.Formato LIKE @P) ORDER BY e.Formato,e.Concepto,e.Id OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.CnExogena e WHERE (@Tipo IS NULL OR e.Formato=@Tipo) AND (@Q IS NULL OR e.Concepto LIKE @P OR e.Nombre LIKE @B OR e.Formato LIKE @P);RETURN;
 END;
 IF @Vista=N'Auditoria'
 BEGIN
  SELECT a.Fecha [Fecha],ISNULL(u.Nombre,CONVERT(nvarchar(12),a.UsuarioId)) [Usuario],a.Entidad [Registro],a.RegistroId [Número interno],a.Operacion [Operación],a.Motivo [Motivo] FROM dbo.CnAuditoria a LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=a.UsuarioId WHERE (@Tipo IS NULL OR a.Entidad=@Tipo) AND (@Desde IS NULL OR a.Fecha>=@Desde) AND (@Hasta IS NULL OR a.Fecha<DATEADD(day,1,@Hasta)) AND (@Q IS NULL OR u.Nombre LIKE @B OR a.Operacion LIKE @B OR a.Motivo LIKE @B) ORDER BY a.Id DESC OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
  SELECT COUNT(*) Total FROM dbo.CnAuditoria a LEFT JOIN dbo.vw_Cn_Usuario u ON u.Id=a.UsuarioId WHERE (@Tipo IS NULL OR a.Entidad=@Tipo) AND (@Desde IS NULL OR a.Fecha>=@Desde) AND (@Hasta IS NULL OR a.Fecha<DATEADD(day,1,@Hasta)) AND (@Q IS NULL OR u.Nombre LIKE @B OR a.Operacion LIKE @B OR a.Motivo LIKE @B);RETURN;
 END;
 THROW 51303,N'La consulta solicitada no existe.',1;
END;
GO
-- Informes. Tabla 0: filas; tabla 1: total de filas y sumas; tabla 2 (opcional): comprobación.
CREATE OR ALTER PROCEDURE dbo.usp_Cn_Reporte @UsuarioId int,@Reporte nvarchar(20),@Desde int,@Hasta int,@CuentaId int=NULL,@TerceroId int=NULL,@CentroId int=NULL,@Nivel int=4,@Tipo nvarchar(20)=NULL,@Q nvarchar(100)=NULL,@Pagina int=1,@Exportar bit=0 AS
BEGIN
 SET NOCOUNT ON;DECLARE @M nvarchar(80)=CASE WHEN @Reporte IN(N'Cartera',N'CarteraDetalle') THEN N'con.cartera' WHEN @Reporte IN(N'Retenciones',N'Certificado',N'Exogena') THEN N'con.impuestos' ELSE N'con.reportes' END,@A nvarchar(20)=CASE WHEN @Exportar=1 THEN N'Exportar' ELSE N'Consultar' END;EXEC dbo.usp_Cn_Acceso @UsuarioId,@M,@A;
 IF @Desde IS NULL OR @Hasta IS NULL OR @Desde>@Hasta OR @Desde/100 NOT BETWEEN 2000 AND 2099 OR @Hasta/100 NOT BETWEEN 2000 AND 2099 OR @Desde%100 NOT BETWEEN 1 AND 13 OR @Hasta%100 NOT BETWEEN 1 AND 13 THROW 51303,N'Selecciona un rango de periodos válido.',1;
 IF @Pagina NOT BETWEEN 1 AND 1000000 OR @Nivel NOT BETWEEN 1 AND 30 THROW 51303,N'La página o el nivel no es válido.',1;
 IF @CuentaId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnCuenta WHERE Id=@CuentaId) THROW 51303,N'La cuenta seleccionada no existe.',1;
 IF @TerceroId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnTercero WHERE Id=@TerceroId) THROW 51303,N'El tercero seleccionado no existe.',1;
 IF @CentroId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CnCentro WHERE Id=@CentroId) THROW 51303,N'El centro de costo seleccionado no existe.',1;
 DECLARE @Cuentas TABLE(Id int PRIMARY KEY);IF @CuentaId IS NOT NULL INSERT @Cuentas SELECT CuentaId FROM dbo.vw_Cn_Ruta WHERE AncestroId=@CuentaId OPTION(MAXRECURSION 30);
 SELECT @Nivel=CASE WHEN Nivel>@Nivel THEN Nivel ELSE @Nivel END FROM dbo.CnCuenta WHERE Id=@CuentaId;
 DECLARE @N int=CASE WHEN @Exportar=1 THEN 200000 ELSE 100 END,@S int;SET @S=CASE WHEN @Exportar=1 OR @Pagina<1 THEN 0 ELSE (@Pagina-1)*@N END;SET @Q=NULLIF(LTRIM(RTRIM(@Q)),N'');
 DECLARE @Texto nvarchar(400)=REPLACE(REPLACE(REPLACE(@Q,N'[',N'[[]'),N'%',N'[%]'),N'_',N'[_]'),@Busca nvarchar(404),@Prefijo nvarchar(402);SET @Busca=N'%'+@Texto+N'%';SET @Prefijo=@Texto+N'%';
 DECLARE @F2 date=EOMONTH(DATEFROMPARTS(@Hasta/100,CASE WHEN @Hasta%100>12 THEN 12 ELSE @Hasta%100 END,1)),@F1 date=DATEFROMPARTS(@Desde/100,CASE WHEN @Desde%100>12 THEN 12 ELSE @Desde%100 END,1);
 IF @Reporte IN(N'Balance',N'Situacion',N'Resultados')
 BEGIN
  DECLARE @Prev1 int=@Desde-100,@Prev2 int=@Hasta-100;
  SELECT s.CuentaId,CASE WHEN @Tipo=N'tercero' AND @Reporte=N'Balance' THEN s.TerceroId ELSE 0 END TerceroId,SUM(CASE WHEN s.PeriodoId<@Desde THEN s.Valor ELSE 0 END) Ini,SUM(CASE WHEN s.PeriodoId>=@Desde AND s.PeriodoId<=@Hasta THEN s.Debito ELSE 0 END) Deb,SUM(CASE WHEN s.PeriodoId>=@Desde AND s.PeriodoId<=@Hasta THEN s.Credito ELSE 0 END) Cre,SUM(CASE WHEN s.PeriodoId<=@Hasta THEN s.Valor ELSE 0 END) Fin,SUM(CASE WHEN s.PeriodoId<=@Prev2 THEN s.Valor ELSE 0 END) FinPrev,SUM(CASE WHEN s.PeriodoId BETWEEN @Prev1 AND @Prev2 THEN s.Valor ELSE 0 END) MovPrev
  INTO #b FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) WHERE s.PeriodoId<=@Hasta AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @Cuentas)) AND (@CentroId IS NULL OR s.CentroId=@CentroId) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@Reporte<>N'Balance' OR @Q IS NULL OR EXISTS(SELECT 1 FROM dbo.vw_Cn_Ruta rr JOIN dbo.CnCuenta cc ON cc.Id=rr.AncestroId WHERE rr.CuentaId=s.CuentaId AND (cc.Codigo LIKE @Prefijo OR cc.Nombre LIKE @Busca))) GROUP BY s.CuentaId,CASE WHEN @Tipo=N'tercero' AND @Reporte=N'Balance' THEN s.TerceroId ELSE 0 END OPTION(RECOMPILE);
  IF @Reporte=N'Balance'
  BEGIN
   SELECT c.Id _CuentaId,NULLIF(b.TerceroId,0) _TerceroId,c.Nivel _Nivel,c.Codigo [Código],c.Nombre [Cuenta],CONVERT(nvarchar(50),N'') [Identificación],CONVERT(nvarchar(250),N'') [Tercero],SUM(b.Ini) [Saldo anterior],SUM(b.Deb) [Débitos],SUM(b.Cre) [Créditos],SUM(b.Fin) [Saldo final] INTO #r FROM #b b JOIN dbo.vw_Cn_Ruta r ON r.CuentaId=b.CuentaId JOIN dbo.CnCuenta c ON c.Id=r.AncestroId WHERE (c.Nivel<=@Nivel OR @Tipo=N'tercero') AND (@Q IS NULL OR c.Codigo LIKE @Prefijo OR c.Nombre LIKE @Busca) AND (@CuentaId IS NULL OR c.Id IN(SELECT Id FROM @Cuentas)) AND (b.TerceroId=0 OR c.Id=b.CuentaId) GROUP BY c.Id,b.TerceroId,c.Nivel,c.Codigo,c.Nombre HAVING SUM(ABS(b.Ini))+SUM(b.Deb)+SUM(b.Cre)<>0;
   IF @Tipo=N'tercero' BEGIN UPDATE r SET [Identificación]=t.Identificacion,[Tercero]=t.Nombre FROM #r r JOIN dbo.CnTercero t ON t.Id=r._TerceroId;SELECT * FROM #r ORDER BY [Código],[Tercero] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;END ELSE SELECT _CuentaId,_Nivel,[Código],[Cuenta],[Saldo anterior],[Débitos],[Créditos],[Saldo final] FROM #r ORDER BY [Código] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
   SELECT (SELECT COUNT(*) FROM #r) Total;SELECT ISNULL(SUM(Ini),0) [Saldo anterior],ISNULL(SUM(Deb),0) [Débitos],ISNULL(SUM(Cre),0) [Créditos],ISNULL(SUM(Fin),0) [Saldo final] FROM #b;RETURN;
  END;
  IF @Reporte=N'Situacion'
  BEGIN
   SELECT NULLIF(c.Id,0) _CuentaId,c.Nivel _Nivel,c.Codigo [Código],c.Nombre [Cuenta],SUM(b.Fin)*CASE WHEN c.Clase='1' THEN 1 ELSE -1 END [Saldo],SUM(b.FinPrev)*CASE WHEN c.Clase='1' THEN 1 ELSE -1 END [Año anterior] INTO #p FROM #b b JOIN dbo.vw_Cn_Ruta r ON r.CuentaId=b.CuentaId JOIN dbo.CnCuenta c ON c.Id=r.AncestroId WHERE c.Clase IN('1','2','3') AND c.Nivel<=@Nivel GROUP BY c.Id,c.Nivel,c.Codigo,c.Nombre,c.Clase HAVING SUM(b.Fin)<>0 OR SUM(b.FinPrev)<>0;
   INSERT #p SELECT NULL,1,N'3*',N'Resultado del ejercicio sin cerrar',-ISNULL(SUM(b.Fin),0),-ISNULL(SUM(b.FinPrev),0) FROM #b b JOIN dbo.CnCuenta c ON c.Id=b.CuentaId WHERE c.Clase IN('4','5','6','7') HAVING ISNULL(SUM(b.Fin),0)<>0 OR ISNULL(SUM(b.FinPrev),0)<>0;
   SELECT *,[Saldo]-[Año anterior] [Variación] FROM #p ORDER BY [Código];SELECT COUNT(*) Total FROM #p;
   SELECT ISNULL(SUM(CASE WHEN c.Clase='1' THEN b.Fin END),0) [Activo],-ISNULL(SUM(CASE WHEN c.Clase='2' THEN b.Fin END),0) [Pasivo],-ISNULL(SUM(CASE WHEN c.Clase IN('3','4','5','6','7') THEN b.Fin END),0) [Patrimonio con resultado],ISNULL(SUM(CASE WHEN c.Clase IN('1','2','3','4','5','6','7') THEN b.Fin END),0) [Diferencia],-ISNULL(SUM(CASE WHEN c.Clase IN('8','9') THEN b.Fin END),0) [Orden sin contrapartida] FROM #b b JOIN dbo.CnCuenta c ON c.Id=b.CuentaId;RETURN;
  END;
  IF @Desde/100<>@Hasta/100 THROW 51303,N'El estado de resultados se consulta dentro de un mismo año.',1;
  SELECT c.Id _CuentaId,c.Nivel _Nivel,c.Codigo [Código],c.Nombre [Cuenta],SUM(b.Deb-b.Cre)*CASE WHEN c.Clase='4' THEN -1 ELSE 1 END [Valor],SUM(b.MovPrev)*CASE WHEN c.Clase='4' THEN -1 ELSE 1 END [Año anterior] INTO #e FROM #b b JOIN dbo.vw_Cn_Ruta r ON r.CuentaId=b.CuentaId JOIN dbo.CnCuenta c ON c.Id=r.AncestroId WHERE c.Clase IN('4','5','6','7') AND c.Nivel<=@Nivel GROUP BY c.Id,c.Nivel,c.Codigo,c.Nombre,c.Clase HAVING SUM(b.Deb-b.Cre)<>0 OR SUM(b.MovPrev)<>0;
  SELECT *,[Valor]-[Año anterior] [Variación] FROM #e ORDER BY [Código];SELECT COUNT(*) Total FROM #e;
  SELECT -ISNULL(SUM(CASE WHEN c.Clase='4' THEN b.Deb-b.Cre END),0) [Ingresos],ISNULL(SUM(CASE WHEN c.Clase='5' THEN b.Deb-b.Cre END),0) [Gastos],ISNULL(SUM(CASE WHEN c.Clase IN('6','7') THEN b.Deb-b.Cre END),0) [Costos],-ISNULL(SUM(b.Deb-b.Cre),0) [Resultado] FROM #b b JOIN dbo.CnCuenta c ON c.Id=b.CuentaId WHERE c.Clase IN('4','5','6','7');RETURN;
 END;
 IF @Reporte=N'Centros'
 BEGIN
  SELECT k.Id _CentroId,ISNULL(k.Codigo,N'—') [Código],ISNULL(k.Nombre,N'Sin centro de costo') [Centro de costo],-SUM(CASE WHEN c.Clase='4' THEN s.Valor ELSE 0 END) [Ingresos],SUM(CASE WHEN c.Clase IN('6','7') THEN s.Valor ELSE 0 END) [Costos],SUM(CASE WHEN c.Clase='5' THEN s.Valor ELSE 0 END) [Gastos],-SUM(s.Valor) [Resultado] INTO #centros
  FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId LEFT JOIN dbo.CnCentro k ON k.Id=s.CentroId
  WHERE c.Clase IN('4','5','6','7') AND s.PeriodoId BETWEEN @Desde AND @Hasta AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @Cuentas)) AND (@CentroId IS NULL OR s.CentroId=@CentroId) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@Q IS NULL OR k.Codigo LIKE @Prefijo OR k.Nombre LIKE @Busca) GROUP BY k.Id,k.Codigo,k.Nombre OPTION(RECOMPILE);
  SELECT * FROM #centros ORDER BY [Código],_CentroId OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #centros;
  SELECT ISNULL(SUM(Ingresos),0) Ingresos,ISNULL(SUM(Costos),0) Costos,ISNULL(SUM(Gastos),0) Gastos,ISNULL(SUM(Resultado),0) Resultado FROM #centros;RETURN;
 END;
 IF @Reporte=N'Patrimonio'
 BEGIN
  SELECT c.Id _CuentaId,c.Codigo [Código],c.Nombre [Cuenta],-SUM(CASE WHEN s.PeriodoId<@Desde THEN s.Valor ELSE 0 END) [Saldo inicial],SUM(CASE WHEN s.PeriodoId>=@Desde THEN s.Credito ELSE 0 END) [Aumentos],SUM(CASE WHEN s.PeriodoId>=@Desde THEN s.Debito ELSE 0 END) [Disminuciones],-SUM(s.Valor) [Saldo final] INTO #patrimonio
  FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId WHERE c.Clase='3' AND s.PeriodoId<=@Hasta AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @Cuentas)) AND (@CentroId IS NULL OR s.CentroId=@CentroId) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@Q IS NULL OR c.Codigo LIKE @Prefijo OR c.Nombre LIKE @Busca) GROUP BY c.Id,c.Codigo,c.Nombre HAVING SUM(s.Debito)+SUM(s.Credito)<>0 OPTION(RECOMPILE);
  SELECT * FROM #patrimonio ORDER BY [Código] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #patrimonio;
  SELECT ISNULL(SUM([Saldo inicial]),0) [Saldo inicial],ISNULL(SUM(Aumentos),0) Aumentos,ISNULL(SUM(Disminuciones),0) Disminuciones,ISNULL(SUM([Saldo final]),0) [Saldo final] FROM #patrimonio;RETURN;
 END;
 IF @Reporte IN(N'Auxiliar',N'Diario')
 BEGIN
  IF @Reporte=N'Auxiliar' AND @CuentaId IS NULL AND @TerceroId IS NULL THROW 51303,N'Selecciona una cuenta o un tercero.',1;
  IF @Reporte=N'Diario' AND @Desde<>@Hasta THROW 51303,N'El libro diario se consulta un mes a la vez.',1;
  DECLARE @K TABLE(Id int PRIMARY KEY);INSERT @K SELECT CuentaId FROM dbo.vw_Cn_Ruta WHERE @CuentaId IS NOT NULL AND AncestroId=@CuentaId OPTION(MAXRECURSION 30);
  DECLARE @Ini decimal(19,4)=0;IF @Reporte=N'Auxiliar' SELECT @Ini=ISNULL(SUM(s.Valor),0) FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) WHERE s.PeriodoId<@Desde AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @K)) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@CentroId IS NULL OR s.CentroId=@CentroId) OPTION(RECOMPILE);
  SELECT m.Id,m.Fecha,m.Valor,m.PeriodoId INTO #a FROM dbo.CnMovimiento m WHERE m.PeriodoId BETWEEN @Desde AND @Hasta AND m.Fecha BETWEEN @F1 AND @F2 AND (@CuentaId IS NULL OR m.CuentaId IN(SELECT Id FROM @K)) AND (@TerceroId IS NULL OR m.TerceroId=@TerceroId) AND (@CentroId IS NULL OR m.CentroId=@CentroId) OPTION(RECOMPILE);
  SELECT d.Id _DocumentoId,x.Fecha [Fecha],d.Codigo [Comprobante],c.Codigo [Cuenta],t.Identificacion [Identificación],t.Nombre [Tercero],k.Codigo [Centro],ISNULL(m.Detalle,LEFT(d.Detalle,200)) [Descripción],m.DocRef [Documento],CASE WHEN m.Valor>0 THEN m.Valor ELSE 0 END [Débito],CASE WHEN m.Valor<0 THEN -m.Valor ELSE 0 END [Crédito],x.Saldo [Saldo] FROM(SELECT Id,Fecha,PeriodoId,CASE WHEN @Reporte=N'Auxiliar' THEN @Ini+SUM(Valor) OVER(ORDER BY PeriodoId,Fecha,Id ROWS UNBOUNDED PRECEDING) END Saldo FROM #a ORDER BY PeriodoId,Fecha,Id OFFSET @S ROWS FETCH NEXT @N ROWS ONLY)x JOIN dbo.CnMovimiento m ON m.Id=x.Id JOIN dbo.vw_Cn_Documento d ON d.Id=m.DocumentoId JOIN dbo.CnCuenta c ON c.Id=m.CuentaId JOIN dbo.CnTercero t ON t.Id=m.TerceroId LEFT JOIN dbo.CnCentro k ON k.Id=m.CentroId ORDER BY x.PeriodoId,x.Fecha,x.Id;
  SELECT COUNT(*) Total FROM #a;SELECT @Ini [Saldo anterior],ISNULL(SUM(CASE WHEN Valor>0 THEN Valor END),0) [Débitos],-ISNULL(SUM(CASE WHEN Valor<0 THEN Valor END),0) [Créditos],@Ini+ISNULL(SUM(Valor),0) [Saldo final] FROM #a;RETURN;
 END;
 IF @Reporte=N'Mayor'
 BEGIN
  SELECT s.PeriodoId [Periodo],c.Codigo [Código],c.Nombre [Cuenta],SUM(s.Debito) [Débitos],SUM(s.Credito) [Créditos],SUM(s.Valor) [Movimiento neto] INTO #y FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) CROSS APPLY(SELECT TOP(1) cc.Id,cc.Codigo,cc.Nombre FROM dbo.vw_Cn_Ruta rr JOIN dbo.CnCuenta cc ON cc.Id=rr.AncestroId WHERE rr.CuentaId=s.CuentaId AND cc.Nivel<=@Nivel ORDER BY cc.Nivel DESC,cc.Id)c WHERE s.PeriodoId BETWEEN @Desde AND @Hasta AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @Cuentas)) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@CentroId IS NULL OR s.CentroId=@CentroId) AND (@Q IS NULL OR c.Codigo LIKE @Prefijo OR c.Nombre LIKE @Busca) GROUP BY s.PeriodoId,c.Codigo,c.Nombre;
  SELECT * FROM #y ORDER BY [Periodo],[Código] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #y;SELECT ISNULL(SUM([Débitos]),0) [Débitos],ISNULL(SUM([Créditos]),0) [Créditos] FROM #y;RETURN;
 END;
 IF @Reporte IN(N'Cartera',N'CarteraDetalle')
 BEGIN
  SET @Tipo=CASE WHEN @Tipo=N'PorPagar' THEN N'PorPagar' ELSE N'PorCobrar' END;DECLARE @Sg int=CASE @Tipo WHEN N'PorCobrar' THEN 1 ELSE -1 END;
  SELECT m.CuentaId,m.TerceroId,m.DocRef,@Sg*SUM(m.Valor) Saldo,MIN(m.FechaRef) Fecha,MIN(CASE WHEN m.Valor*@Sg>0 THEN m.Vence END) Vence INTO #o FROM dbo.CnCuenta c JOIN dbo.CnMovimiento m ON m.CuentaId=c.Id AND m.DocRef IS NOT NULL AND m.Fecha<=@F2 AND (@CentroId IS NULL OR m.CentroId=@CentroId) WHERE c.Tipo=@Tipo AND (@CuentaId IS NULL OR c.Id IN(SELECT Id FROM @Cuentas)) AND (@TerceroId IS NULL OR m.TerceroId=@TerceroId) GROUP BY m.CuentaId,m.TerceroId,m.DocRef HAVING SUM(m.Valor)<>0 OPTION(RECOMPILE);
  -- Saldo sin documento (diferencias de la apertura): se muestra aparte para que la cartera iguale a la contabilidad.
  INSERT #o SELECT g.CuentaId,g.TerceroId,NULL,g.V-ISNULL(d.V,0),NULL,NULL FROM(SELECT s.CuentaId,s.TerceroId,@Sg*SUM(s.Valor) V FROM dbo.vw_Cn_Saldo s WITH(NOEXPAND) JOIN dbo.CnCuenta c ON c.Id=s.CuentaId AND c.Tipo=@Tipo WHERE s.PeriodoId<=@Hasta AND (@CentroId IS NULL OR s.CentroId=@CentroId) AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @Cuentas)) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) GROUP BY s.CuentaId,s.TerceroId)g LEFT JOIN(SELECT CuentaId,TerceroId,SUM(Saldo) V FROM #o GROUP BY CuentaId,TerceroId)d ON d.CuentaId=g.CuentaId AND d.TerceroId=g.TerceroId WHERE g.V-ISNULL(d.V,0)<>0 OPTION(RECOMPILE);
  IF @Reporte=N'CarteraDetalle'
  BEGIN
   DELETE #o WHERE @Q IS NOT NULL AND ISNULL(DocRef,N'Sin documento') NOT LIKE @Prefijo;
   SELECT t.Nombre [Tercero],c.Codigo [Cuenta],ISNULL(o.DocRef,N'Sin documento') [Documento],o.Fecha [Fecha],o.Vence [Vence],CASE WHEN o.Vence<@F2 THEN DATEDIFF(day,o.Vence,@F2) ELSE 0 END [Días vencidos],o.Saldo [Saldo] FROM #o o JOIN dbo.CnCuenta c ON c.Id=o.CuentaId JOIN dbo.CnTercero t ON t.Id=o.TerceroId WHERE 1=1 ORDER BY o.Vence,o.DocRef,o.CuentaId,o.TerceroId OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;
   SELECT COUNT(*) Total FROM #o o WHERE 1=1;SELECT ISNULL(SUM(Saldo),0) [Saldo],ISNULL(SUM(CASE WHEN Vence<@F2 THEN Saldo END),0) [Vencido] FROM #o;RETURN;
  END;
  SELECT t.Id _TerceroId,t.Identificacion [Identificación],t.Nombre [Tercero],COUNT(*) [Documentos],SUM(CASE WHEN o.DocRef IS NOT NULL AND (o.Vence IS NULL OR o.Vence>=@F2) THEN o.Saldo ELSE 0 END) [Por vencer],SUM(CASE WHEN DATEDIFF(day,o.Vence,@F2) BETWEEN 1 AND 30 THEN o.Saldo ELSE 0 END) [1 a 30],SUM(CASE WHEN DATEDIFF(day,o.Vence,@F2) BETWEEN 31 AND 60 THEN o.Saldo ELSE 0 END) [31 a 60],SUM(CASE WHEN DATEDIFF(day,o.Vence,@F2) BETWEEN 61 AND 90 THEN o.Saldo ELSE 0 END) [61 a 90],SUM(CASE WHEN DATEDIFF(day,o.Vence,@F2) BETWEEN 91 AND 180 THEN o.Saldo ELSE 0 END) [91 a 180],SUM(CASE WHEN DATEDIFF(day,o.Vence,@F2) BETWEEN 181 AND 360 THEN o.Saldo ELSE 0 END) [181 a 360],SUM(CASE WHEN DATEDIFF(day,o.Vence,@F2)>360 THEN o.Saldo ELSE 0 END) [Más de 360],SUM(CASE WHEN o.DocRef IS NULL THEN o.Saldo ELSE 0 END) [Sin documento],SUM(o.Saldo) [Saldo] INTO #q FROM #o o JOIN dbo.CnTercero t ON t.Id=o.TerceroId WHERE @Q IS NULL OR t.Nombre LIKE @Busca OR t.Identificacion LIKE @Prefijo GROUP BY t.Id,t.Identificacion,t.Nombre;
  SELECT * FROM #q ORDER BY ABS([Saldo]) DESC,[Tercero] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #q;
  SELECT ISNULL(SUM([Por vencer]),0) [Por vencer],ISNULL(SUM([1 a 30]),0) [1 a 30],ISNULL(SUM([31 a 60]),0) [31 a 60],ISNULL(SUM([61 a 90]),0) [61 a 90],ISNULL(SUM([91 a 180]),0) [91 a 180],ISNULL(SUM([181 a 360]),0) [181 a 360],ISNULL(SUM([Más de 360]),0) [Más de 360],ISNULL(SUM([Sin documento]),0) [Sin documento],ISNULL(SUM([Saldo]),0) [Saldo] FROM #q;RETURN;
 END;
 IF @Reporte IN(N'Retenciones',N'Certificado')
 BEGIN
  IF @Reporte=N'Certificado' AND @TerceroId IS NULL THROW 51303,N'Selecciona el tercero del certificado.',1;
  -- La base lleva el signo de la retención para que las reversiones la descuenten.
  SELECT t.Id _TerceroId,c.Codigo [Cuenta],c.Nombre [Concepto],t.Identificacion [Identificación],t.Nombre [Tercero],m.Tasa [Tasa %],SUM(CASE WHEN m.Valor<0 THEN ABS(ISNULL(m.Base,0)) ELSE -ABS(ISNULL(m.Base,0)) END) [Base],-SUM(m.Valor) [Retenido] INTO #t FROM dbo.CnCuenta c JOIN dbo.CnMovimiento m ON m.CuentaId=c.Id AND m.PeriodoId BETWEEN @Desde AND @Hasta AND m.Base IS NOT NULL JOIN dbo.CnTercero t ON t.Id=m.TerceroId WHERE c.Tipo=N'Retencion' AND c.Clase='2' AND (@CentroId IS NULL OR m.CentroId=@CentroId) AND (@TerceroId IS NULL OR m.TerceroId=@TerceroId) AND (@CuentaId IS NULL OR c.Id IN(SELECT Id FROM @Cuentas)) AND (@Q IS NULL OR t.Nombre LIKE @Busca OR t.Identificacion LIKE @Prefijo) GROUP BY t.Id,c.Codigo,c.Nombre,t.Identificacion,t.Nombre,m.Tasa HAVING SUM(m.Valor)<>0 OPTION(RECOMPILE);
  -- Un tercero con neto negativo no es un retenido: recibe el traslado o pago de lo declarado (por ejemplo, la DIAN).
  DECLARE @Tr decimal(19,4)=(SELECT -ISNULL(SUM(V),0) FROM(SELECT SUM([Retenido]) V FROM #t GROUP BY _TerceroId HAVING SUM([Retenido])<0)x);
  DELETE #t WHERE _TerceroId IN(SELECT _TerceroId FROM #t GROUP BY _TerceroId HAVING SUM([Retenido])<0);
  SELECT * FROM #t ORDER BY [Cuenta],[Tercero] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #t;SELECT ISNULL(SUM([Base]),0) [Base],ISNULL(SUM([Retenido]),0) [Retenido],@Tr [Trasladado para declarar] FROM #t;RETURN;
 END;
 IF @Reporte=N'Exogena'
 BEGIN
  SELECT e.Formato [Formato],e.Concepto [Concepto],t.TipoIdentificacion [Tipo],t.Identificacion [Identificación],t.Nombre [Tercero],e.Columna [Columna],SUM(CASE e.Medida WHEN N'Debito' THEN CASE WHEN s.PeriodoId>=@Desde THEN s.Debito ELSE 0 END WHEN N'Credito' THEN CASE WHEN s.PeriodoId>=@Desde THEN s.Credito ELSE 0 END WHEN N'Saldo' THEN s.Valor*CASE c.Naturaleza WHEN 'D' THEN 1 ELSE -1 END ELSE CASE WHEN s.PeriodoId>=@Desde THEN s.Valor*CASE c.Naturaleza WHEN 'D' THEN 1 ELSE -1 END ELSE 0 END END) [Valor] INTO #x FROM dbo.CnExogena e JOIN dbo.CnCuenta c ON c.Id=e.CuentaId JOIN dbo.vw_Cn_Ruta r ON r.AncestroId=c.Id JOIN dbo.vw_Cn_Saldo s WITH(NOEXPAND) ON s.CuentaId=r.CuentaId AND s.PeriodoId<=@Hasta AND s.PeriodoId%100<13 JOIN dbo.CnTercero t ON t.Id=s.TerceroId WHERE e.Activo=1 AND (@Tipo IS NULL OR e.Formato=@Tipo) AND (@CuentaId IS NULL OR s.CuentaId IN(SELECT Id FROM @Cuentas)) AND (@TerceroId IS NULL OR s.TerceroId=@TerceroId) AND (@CentroId IS NULL OR s.CentroId=@CentroId) AND (@Q IS NULL OR t.Nombre LIKE @Busca OR t.Identificacion LIKE @Prefijo OR e.Formato LIKE @Prefijo OR e.Concepto LIKE @Prefijo) GROUP BY e.Formato,e.Concepto,t.TipoIdentificacion,t.Identificacion,t.Nombre,e.Columna;
  DELETE #x WHERE [Valor]=0;SELECT * FROM #x ORDER BY [Formato],[Concepto],[Tercero] OFFSET @S ROWS FETCH NEXT @N ROWS ONLY;SELECT COUNT(*) Total FROM #x;SELECT ISNULL(SUM([Valor]),0) [Valor] FROM #x;RETURN;
 END;
 THROW 51303,N'El informe solicitado no existe.',1;
END;
GO
