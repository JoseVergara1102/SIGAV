using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Sigav.Areas.Contabilidad.Models;

static class RevisionContabilidad
{
 public static async Task Ejecutar(string cs,Action<bool,string> check)
 {
  async Task Escenario(string nombre,Func<Caso,Task> prueba){await using var c=await Caso.Abrir(cs);try{await prueba(c);}catch(Exception e){check(false,nombre+": "+e.Message);}}
  async Task<DataSet> Informe(Caso c,string nombre,int? cuenta=null,int? tercero=null,int? centro=null,string? q=null,int nivel=30)=>await c.Sp("usp_Cn_Reporte",("@Reporte",nombre),("@Desde",202611),("@Hasta",202611),("@CuentaId",cuenta),("@TerceroId",tercero),("@CentroId",centro),("@Q",q),("@Nivel",nivel));
  static decimal D(DataSet s,string campo)=>(decimal)s.Tables[2].Rows[0][campo];
  await Escenario("Filtros de informes",async c=>
  {
   var otro=await c.Uno<int>("INSERT CnCentro(Codigo,Nombre,Detalle,Activo) OUTPUT INSERTED.Id VALUES('ZZ-CENTRO','Otro centro de prueba',1,1)");
   var a=await c.Guardar(c.Nota,c.Cliente,[new{Cuenta=c.Cobrar,Debito=100.25m,Centro=c.Centro,DocRef="ZZ-FILTRO-1",FechaRef="2026-11-01",Vence="2026-11-30"},new{Cuenta=c.Ingreso,Credito=100.25m,Centro=c.Centro}]);await c.Accion(a,"Contabilizar");
   var b=await c.Guardar(c.Nota,"ZZ-PRO",[new{Cuenta=c.Cobrar,Debito=250.75m,CentroId=otro,DocRef="ZZ-FILTRO-2",FechaRef="2026-11-01",Vence="2026-11-30"},new{Cuenta=c.Ingreso,Credito=250.75m,CentroId=otro}]);await c.Accion(b,"Contabilizar");
   var grupo=await c.Uno<int>("SELECT Id FROM CnCuenta WHERE Codigo='1'");
   var balance=await Informe(c,"Balance",c.CobrarId,c.ClienteId,c.CentroId);
   check(D(balance,"Saldo final")==100.25m&&D(balance,"Débitos")==100.25m,"Balance: filas y totales respetan cuenta, tercero y centro");
   var jerarquia=await Informe(c,"Balance",grupo,c.ClienteId,c.CentroId);check(D(jerarquia,"Saldo final")==100.25m,"El filtro de cuenta de grupo incluye sus subcuentas sin sumar otras cuentas al total");
   var texto=await Informe(c,"Balance",tercero:c.ClienteId,q:c.Cobrar);check(D(texto,"Saldo final")==100.25m,"La búsqueda por cuenta también filtra las comprobaciones del balance");
   var literal=await Informe(c,"Balance",tercero:c.ClienteId,q:"%");check(literal.Tables[0].Rows.Count==0&&D(literal,"Saldo final")==0,"El porcentaje se busca como texto y no como comodín del informe");
   var mayor=await Informe(c,"Mayor",grupo,c.ClienteId,c.CentroId);check(mayor.Tables[0].Rows.Count==1&&D(mayor,"Débitos")==100.25m,"El mayor conserva el filtro de tercero y centro y admite cuentas de detalle con pocos niveles");
   var resultado=await Informe(c,"Resultados",c.IngresoId,c.ClienteId,c.CentroId);check(D(resultado,"Ingresos")==100.25m&&D(resultado,"Resultado")==100.25m,"Resultados: la cuenta y el centro seleccionados determinan los totales");
   var situacion=await Informe(c,"Situacion",c.CobrarId,c.ClienteId,c.CentroId);check(D(situacion,"Activo")==100.25m&&D(situacion,"Pasivo")==0,"Situación financiera respeta el alcance de cuentas seleccionado");
   var centros=await Informe(c,"Centros",tercero:c.ClienteId,centro:c.CentroId);check(centros.Tables[0].Rows.Count==1&&Convert.ToInt32(centros.Tables[1].Rows[0]["Total"])==1&&D(centros,"Resultado")==100.25m,"Centros: filtro, paginación y resumen corresponden al mismo alcance");
   var cartera=await Informe(c,"CarteraDetalle",grupo,c.ClienteId,q:"ZZ-FILTRO-1");check(cartera.Tables[0].Rows.Count==1&&D(cartera,"Saldo")==100.25m,"El detalle de cartera incluye las subcuentas y totaliza únicamente el documento buscado");
   var sinDocumento=await Informe(c,"CarteraDetalle",grupo,c.ClienteId,q:"INEXISTENTE");check(sinDocumento.Tables[0].Rows.Count==0&&D(sinDocumento,"Saldo")==0,"Una búsqueda de cartera sin resultados muestra total cero");
   await c.Tabla($"INSERT CnExogena(Formato,Concepto,Nombre,CuentaId,Columna,Medida) VALUES('ZZ','01','Prueba',{c.CobrarId},'Valor','Saldo')");
   var exogena=await Informe(c,"Exogena",grupo,c.ClienteId,c.CentroId,q:"ZZ-CLI");check(D(exogena,"Valor")==100.25m,"El consolidado de exógena aplica tercero, centro, cuenta de grupo y texto");
  });
  await Escenario("Patrimonio",async c=>
  {
   var capital=await c.Uno<int>("INSERT CnCuenta(Codigo,Nombre,PadreId,Nivel,Detalle,Naturaleza,Tipo) OUTPUT INSERTED.Id SELECT '399990001','Capital de prueba',Id,2,1,'C','General' FROM CnCuenta WHERE Codigo='3'");
   var a=await c.Guardar(c.Nota,c.Cliente,[new{Cuenta=c.Banco,Debito=550.55m,Centro=c.Centro,MedioPago="Efectivo"},new{CuentaId=capital,Credito=550.55m,Centro=c.Centro}]);await c.Accion(a,"Contabilizar");
   var ds=await Informe(c,"Patrimonio",capital,c.ClienteId,c.CentroId);check(ds.Tables[0].Rows.Count==1&&D(ds,"Saldo final")==550.55m,"Patrimonio aplica sus filtros y conserva el control de saldo con centavos");
  });
  await Escenario("Páginas de comprobantes",async c=>
  {
   for(var n=0;n<103;n++)await c.Sp("usp_Cn_GuardarDocumento",("@Solicitud",Guid.NewGuid()),("@Datos",JsonSerializer.Serialize(new{TipoId=c.Nota,Fecha="2026-11-10",TerceroId=c.ClienteId,Detalle="ZZ-PAGINA "+n})),("@Lineas",JsonSerializer.Serialize(new[]{new{Cuenta=c.Banco,Debito=1m,MedioPago="Efectivo"}})));
   async Task<DataSet> Pag(int n)=>await c.Sp("usp_Cn_Consultar",("@Vista","Documentos"),("@Q","ZZ-PAGINA"),("@Pagina",n));
   var p1=await Pag(1);var p2=await Pag(2);var p3=await Pag(3);var ids=p1.Tables[0].Rows.Cast<DataRow>().Concat(p2.Tables[0].Rows.Cast<DataRow>()).Concat(p3.Tables[0].Rows.Cast<DataRow>()).Select(r=>(int)r["_Id"]).ToArray();
   check(p1.Tables[0].Rows.Count==50&&p2.Tables[0].Rows.Count==50&&p3.Tables[0].Rows.Count==3&&ids.Distinct().Count()==103,"La paginación de 103 comprobantes no repite ni pierde registros");
   var exportar=await c.Sp("usp_Cn_Consultar",("@Vista","Documentos"),("@Q","ZZ-PAGINA"),("@Exportar",true));check(exportar.Tables[0].Rows.Count==103,"La exportación aplica el mismo texto y reúne todas las páginas");
  });
  foreach(var (campo,valor) in new[]{("Debito","no-es-un-numero"),("Debito","1.12345"),("FechaRef","2026-02-31"),("Cuenta","199990001EXCESIVAMENTE-LARGA")})
  await Escenario("Validación de valores",async c=>
  {
   var linea=new Dictionary<string,object>{{"Cuenta",c.Banco},{"Debito","10"},{"MedioPago","Efectivo"}};linea[campo]=valor;
   var fallo=await c.Falla(()=>c.Sp("usp_Cn_GuardarDocumento",("@Solicitud",Guid.NewGuid()),("@Datos",JsonSerializer.Serialize(new{TipoId=c.Nota,Fecha="2026-11-10",TerceroId=c.ClienteId,Detalle="Prueba de validación"})),("@Lineas",JsonSerializer.Serialize(new[]{linea}))));
   check(fallo.Contains("Una línea contiene"),"Se rechaza sin convertir silenciosamente: "+campo+" / "+valor);
  });
  foreach(var periodo in new[]{202600,202614,999913,100001})await Escenario("Periodo inválido",async c=>{var invalido=await c.Falla(()=>c.Sp("usp_Cn_Reporte",("@Reporte","Balance"),("@Desde",periodo),("@Hasta",periodo)));check(invalido.Contains("rango de periodos"),"El periodo inválido "+periodo+" tiene una validación controlada");});
  check(Cn.Mes(202699)=="Periodo inválido"&&Cn.Dinero(-0.01m).StartsWith("-$")&&Cn.Dinero(100.25m).Contains("100,25"),"La presentación valida periodos y conserva signos y centavos");
  await Inventario(cs,check);await Nomina(cs,check);await Activos(cs,check);
  await Escenario("Simular una reversión",async c=>
  {
   var paquete=JsonSerializer.Serialize(new[]{new{Origen="Asistencial",Hecho="FA",Clave="ZZ-SIM-ORIGINAL",Fecha="2026-11-10",Tercero=new{Tipo="CC",Identificacion=c.Cliente,Nombre="Cliente de prueba"},Componentes=new[]{new{Componente="Servicio",Valor=100.25m,Centro=c.Centro,DocRef="ZZ-SIM-ORIGINAL",FechaRef="2026-11-10",Vence="2026-11-30"}}}});
   await c.Tabla($"DELETE CnReglaCuenta WHERE ReglaId=(SELECT Id FROM CnRegla WHERE Origen='Asistencial' AND Hecho='FA');INSERT CnReglaCuenta(ReglaId,Componente,CuentaDebitoId,CuentaCreditoId) SELECT Id,'Servicio',{c.CobrarId},{c.IngresoId} FROM CnRegla WHERE Origen='Asistencial' AND Hecho='FA'");
   await c.Sp("usp_Cn_RecibirHechos",("@Paquete",paquete));var h=await c.Uno<int>("SELECT Id FROM CnHecho WHERE Origen='Asistencial' AND Hecho='FA' AND Clave='ZZ-SIM-ORIGINAL'");await c.Sp("usp_Cn_ProcesarHechos",("@Id",h));
   var reverso=JsonSerializer.Serialize(new[]{new{Origen="Asistencial",Hecho="RVFA",Clave="ZZ-SIM-REVERSO",Fecha="2026-11-11",Reversa="ZZ-SIM-ORIGINAL",Tercero=new{Tipo="CC",Identificacion=c.Cliente,Nombre="Cliente de prueba"}}});await c.Sp("usp_Cn_RecibirHechos",("@Paquete",reverso));var hr=await c.Uno<int>("SELECT Id FROM CnHecho WHERE Origen='Asistencial' AND Hecho='RVFA' AND Clave='ZZ-SIM-REVERSO'");
   var sim=await c.Sp("usp_Cn_ProcesarHechos",("@Id",hr),("@Accion","Simular"));
   check(sim.Tables.Count==2&&sim.Tables[0].Rows.Count==2&&!c.Abierta,"La vista previa de una reversión muestra sus líneas y revierte íntegramente la simulación");
  });
 }
 static async Task Inventario(string cs,Action<bool,string> check)
 {
  await using var c=await Caso.Abrir(cs);try
  {
   var tag="ZIC"+Guid.NewGuid().ToString("N")[..9];var actor=await c.Uno<int>("SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario='admin'");
   var dep=await c.Uno<int>("SELECT TOP(1) Id FROM SigavSeguridad.dbo.Dependencias WHERE Activa=1");
   var articulo=await c.Uno<int>("SELECT TOP(1) Id FROM SigavInventario.dbo.IvArticulo WHERE Activo=1");
   var bodega=await c.Uno<int>($"INSERT SigavInventario.dbo.IvBodega(Codigo,Nombre,DependenciaId) OUTPUT INSERTED.Id VALUES('{tag}','Bodega temporal de integración',{dep})");
   var version=await c.Uno<object>($"SELECT (SELECT CONVERT(varbinary(8),Version) FROM CnCentroOrigen WHERE Origen='Inventario' AND Clave='{dep}')");
   if(version is byte[] bytes)await c.Sp("usp_Cn_CentroOrigen",("@Origen","Inventario"),("@Clave",dep.ToString()),("@CentroId",c.CentroId),("@Version",bytes));
   else await c.Sp("usp_Cn_CentroOrigen",("@Origen","Inventario"),("@Clave",dep.ToString()),("@CentroId",c.CentroId));
   var saldo=await c.Uno<int>($"INSERT SigavInventario.dbo.IvSaldo(BodegaId,ArticuloId,Lote,Vence,Cantidad,Valor) OUTPUT INSERTED.Id VALUES({bodega},{articulo},'{tag}','20301231',10,1250.55)");
   var documento=await c.Uno<int>($"INSERT SigavInventario.dbo.IvDocumento(Tipo,BodegaId,Fecha,Referencia,Observacion,Estado,UsuarioId,Solicitud) OUTPUT INSERTED.Id VALUES('Entrada',{bodega},'20261110','{tag}','Prueba reversible','Aplicado',{actor},NEWID())");
   var detalle=await c.Uno<int>($"INSERT SigavInventario.dbo.IvDocumentoDetalle(DocumentoId,ArticuloId,Lote,Vence,Cantidad,Costo) OUTPUT INSERTED.Id VALUES({documento},{articulo},'{tag}','20301231',10,125.055)");
   await c.Tabla($"INSERT SigavInventario.dbo.IvMovimiento(DocumentoId,DetalleId,SaldoId,Cantidad,Valor,SaldoCantidad,SaldoValor,UsuarioId) VALUES({documento},{detalle},{saldo},10,1250.55,10,1250.55,{actor});DELETE CnReglaCuenta WHERE ReglaId=(SELECT Id FROM CnRegla WHERE Origen='Inventario' AND Hecho='Entrada');INSERT CnReglaCuenta(ReglaId,Componente,CuentaDebitoId,CuentaCreditoId) SELECT Id,'Inventario',{c.DiferidoId},{c.PagarId} FROM CnRegla WHERE Origen='Inventario' AND Hecho='Entrada'");
   var recibir=await c.Sp("usp_Cn_TraerHechos",("@Origen","Inventario"));var h=await c.Uno<int>($"SELECT Id FROM CnHecho WHERE Origen='Inventario' AND Hecho='Entrada' AND Clave='{documento}'");
   check(await c.Uno<decimal>($"SELECT Total FROM CnHecho WHERE Id={h}")==1250.55m,"Una entrada real de Inventario llega a Contabilidad con su valor exacto");
   await c.Sp("usp_Cn_ProcesarHechos",("@Id",h));var doc=await c.Uno<int>($"SELECT DocumentoId FROM CnHecho WHERE Id={h}");
   check(await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE DocumentoId={doc}")==0m&&await c.Uno<decimal>($"SELECT Total FROM CnDocumento WHERE Id={doc}")==1250.55m,"Inventario genera una partida doble balanceada con las cuentas configuradas");
   var repetida=await c.Sp("usp_Cn_TraerHechos",("@Origen","Inventario"));check(Convert.ToInt32(repetida.Tables[0].Rows[0]["Afectados"])==0,"Volver a buscar documentos de Inventario no duplica hechos ni asientos");
   var rev=await c.Uno<int>($"UPDATE SigavInventario.dbo.IvDocumento SET Estado='Revertido' WHERE Id={documento};INSERT SigavInventario.dbo.IvDocumento(Tipo,BodegaId,ReferenciaId,Fecha,Referencia,Observacion,Estado,UsuarioId,Solicitud) OUTPUT INSERTED.Id VALUES('Reversion',{bodega},{documento},'20261111','Reversión {tag}','Prueba reversible','Aplicado',{actor},NEWID())");
   var dr=await c.Uno<int>($"INSERT SigavInventario.dbo.IvDocumentoDetalle(DocumentoId,ArticuloId,Lote,Vence,Cantidad,Costo,ReferenciaDetalleId) OUTPUT INSERTED.Id VALUES({rev},{articulo},'{tag}','20301231',10,125.055,{detalle})");
   await c.Tabla($"INSERT SigavInventario.dbo.IvMovimiento(DocumentoId,DetalleId,SaldoId,Cantidad,Valor,SaldoCantidad,SaldoValor,UsuarioId) VALUES({rev},{dr},{saldo},-10,-1250.55,0,0,{actor})");await c.Sp("usp_Cn_TraerHechos",("@Origen","Inventario"));
   var hr=await c.Uno<int>($"SELECT Id FROM CnHecho WHERE Origen='Inventario' AND Hecho='Reversion' AND Clave='{rev}'");await c.Sp("usp_Cn_ProcesarHechos",("@Id",hr));
   check(await c.Uno<string>($"SELECT Estado FROM CnDocumento WHERE Id={doc}")=="Reversado"&&await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE CuentaId={c.DiferidoId}")==0,"La reversión de Inventario revierte el comprobante y conserva el original");
   check(await c.Uno<string>($"SELECT Estado FROM CnHecho WHERE Id={h}")=="Omitido","Un hecho reversado conserva su vínculo y no vuelve a pendientes");
  }catch(Exception e){check(false,"Integración con movimientos de Inventario: "+e.Message);}
 }
 static async Task Nomina(string cs,Action<bool,string> check)
 {
  await using var c=await Caso.Abrir(cs);try
  {
   var tag="ZNC"+Guid.NewGuid().ToString("N")[..9];var actor=await c.Uno<int>("SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario='admin'");
   var empresa=await c.Uno<int>("SELECT TOP(1) Id FROM SigavSeguridad.dbo.vw_Nm_Empresa WHERE Nit=dbo.fn_Cn_Parametro('EmpresaNit')");
   var centro=await c.Uno<int>($"INSERT SigavSeguridad.dbo.NmCatalogo(Tipo,Codigo,Nombre,Activo) OUTPUT INSERTED.Id VALUES('centros-costo','{tag}','Centro de prueba',1)");
   await c.Tabla($"INSERT SigavSeguridad.dbo.NmEmpleado(TipoIdentificacion,Identificacion,Nombres,Apellidos,Activo,FechaIngreso,FechaRegistro) VALUES('CC','{tag}','Persona','De prueba',1,'20260101',SYSDATETIMEOFFSET())");
   var periodo=await c.Uno<int>($"INSERT SigavSeguridad.dbo.NmPeriodo(EmpresaId,Codigo,Nombre,Periodicidad,Inicio,Fin,Pago,Estado) OUTPUT INSERTED.Id VALUES({empresa},'{tag}','Periodo de prueba','Mensual','20261101','20261130','20261130','Abierto')");
   async Task<int> Asiento(bool prueba,int sec)
   {
    var liquidacion=await c.Uno<int>($"INSERT SigavSeguridad.dbo.NmLiquidacion(PeriodoId,Secuencia,Estado,EsPrueba,Creada,UsuarioId,Solicitud,PeriodoVersion,Entrada,Devengos,Deducciones,Aportes,Provisiones,Neto) OUTPUT INSERTED.Id SELECT {periodo},{sec},'Aprobada',{(prueba?1:0)},SYSDATETIMEOFFSET(),{actor},NEWID(),Version,'{{}}',1250.55,0,0,0,1250.55 FROM SigavSeguridad.dbo.NmPeriodo WHERE Id={periodo}");
    var a=await c.Uno<int>($"INSERT SigavSeguridad.dbo.NmAsientoInterno(LiquidacionId,Creado,UsuarioId,Estado,TotalDebito,TotalCredito,EsPrueba) OUTPUT INSERTED.Id VALUES({liquidacion},SYSDATETIMEOFFSET(),{actor},'Preparado',1250.55,1250.55,{(prueba?1:0)})");
    await c.Tabla($"INSERT SigavSeguridad.dbo.NmAsientoLinea(AsientoId,Cuenta,Identificacion,CentroCostoId,Descripcion,Debito,Credito) VALUES({a},'{c.Gasto}','{tag}',{centro},'Gasto de nómina de prueba',1250.55,0),({a},(SELECT Codigo FROM CnCuenta WHERE Id={c.PagarId}),'{tag}',{centro},'Neto por pagar',0,1250.55)");return a;
   }
   var asiento=await Asiento(false,1);var prueba=await Asiento(true,2);await c.Sp("usp_Cn_TraerHechos",("@Origen","Nomina"));
   var hecho=await c.Uno<int>($"SELECT Id FROM CnHecho WHERE Origen='Nomina' AND Hecho='Liquidacion' AND Clave='{asiento}'");
   check(await c.Uno<int>($"SELECT COUNT(*) FROM CnHecho WHERE Origen='Nomina' AND Clave='{prueba}'")==0,"Los asientos de prueba de Nómina se excluyen de Contabilidad");
   check(await c.Uno<int>($"SELECT COUNT(*) FROM CnTercero WHERE Identificacion='{tag}'")==1,"El tercero necesario del asiento real se incorpora una sola vez a Contabilidad");
   check(await c.Uno<int>($"SELECT COUNT(*) FROM CnHecho WHERE Id={hecho} AND JSON_VALUE(Datos,'$.Componentes[0].Centro') IS NULL")==1,"Un centro de origen desconocido queda visible sin inventar su equivalencia");
   await c.Sp("usp_Cn_CentroOrigen",("@Origen","Nomina"),("@Clave",centro.ToString()),("@CentroId",c.CentroId));await c.Sp("usp_Cn_TraerHechos",("@Origen","Nomina"));
   check(await c.Uno<string>($"SELECT JSON_VALUE(Datos,'$.Componentes[0].Centro') FROM CnHecho WHERE Id={hecho}")==c.Centro,"La equivalencia actualiza el centro de los hechos pendientes al volver a recibir");
   await c.Sp("usp_Cn_ProcesarHechos",("@Id",hecho));var documento=await c.Uno<int>($"SELECT DocumentoId FROM CnHecho WHERE Id={hecho}");
   check(await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE DocumentoId={documento}")==0m&&await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE DocumentoId={documento} AND CuentaId={c.GastoId} AND CentroId={c.CentroId}")==1250.55m,"El asiento real de Nómina queda balanceado y en el centro contable correcto");
   await c.Tabla($"IF NOT EXISTS(SELECT 1 FROM CnPeriodo WHERE Id=202612) INSERT CnPeriodo(Id) VALUES(202612);UPDATE CnPeriodo SET Estado='Abierto' WHERE Id=202612;DECLARE @L int=(SELECT LiquidacionId FROM SigavSeguridad.dbo.NmAsientoInterno WHERE Id={asiento});EXEC SigavSeguridad.dbo.usp_Nm_ReversarAsientoInterno @UsuarioId={actor},@LiquidacionId=@L,@Motivo=N'Prueba de sincronización'");
   await c.Sp("usp_Cn_TraerHechos",("@Origen","Nomina"));var reverso=await c.Uno<int>($"SELECT Id FROM CnHecho WHERE Origen='Nomina' AND Hecho='Reversion' AND Clave='{asiento}'");await c.Sp("usp_Cn_ProcesarHechos",("@Id",reverso));
   check(await c.Uno<string>($"SELECT Estado FROM CnDocumento WHERE Id={documento}")=="Reversado"&&await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE CuentaId={c.GastoId}")==0,"Reversar el asiento en Nómina permite recibir y contabilizar su reversión completa");
   check(await c.Uno<decimal>($"SELECT Total FROM CnHecho WHERE Id={reverso}")==1250.55m,"La reversión de Nómina conserva el valor del comprobante original");
   var otra=await c.Sp("usp_Cn_TraerHechos",("@Origen","Nomina"));check(Convert.ToInt32(otra.Tables[0].Rows[0]["Afectados"])==0,"Las reversiones de Nómina también son idempotentes");
   var pendiente=await Asiento(false,3);await c.Sp("usp_Cn_TraerHechos",("@Origen","Nomina"));var hp=await c.Uno<int>($"SELECT Id FROM CnHecho WHERE Origen='Nomina' AND Hecho='Liquidacion' AND Clave='{pendiente}'");
   var documentosAntes=await c.Uno<int>("SELECT COUNT(*) FROM CnDocumento");await c.Tabla($"DECLARE @L int=(SELECT LiquidacionId FROM SigavSeguridad.dbo.NmAsientoInterno WHERE Id={pendiente});EXEC SigavSeguridad.dbo.usp_Nm_ReversarAsientoInterno @UsuarioId={actor},@LiquidacionId=@L,@Motivo=N'Retirada antes de contabilizar'");await c.Sp("usp_Cn_ProcesarHechos",("@Id",hp));
   check(await c.Uno<string>($"SELECT Estado FROM CnHecho WHERE Id={hp}")=="Omitido"&&await c.Uno<int>("SELECT COUNT(*) FROM CnDocumento")==documentosAntes,"La contabilización vuelve a validar el origen y omite una liquidación que fue reversada después de recibirse");
  }catch(Exception e){check(false,"Integración con asientos reales de Nómina: "+e.Message);}
 }
 static async Task Activos(string cs,Action<bool,string> check)
 {
  await using var c=await Caso.Abrir(cs);try
  {
   var tag="ZAC"+Guid.NewGuid().ToString("N")[..9];var categoria=await c.Uno<int>("SELECT TOP(1) Id FROM SigavSeguridad.dbo.AfCategoria WHERE Especialidad='Sistemas'");var ubicacion=await c.Uno<int>("SELECT TOP(1) Id FROM SigavSeguridad.dbo.AfUbicacion WHERE Especialidad='Sistemas'");
   var activo=await c.Uno<int>($"DECLARE @Ids TABLE(Id int);INSERT SigavSeguridad.dbo.AfEquipo(Codigo,Nombre,CategoriaId,Marca,Modelo,Condicion,Criticidad,Propiedad,Estado,UbicacionId,RamGb,AlmacenamientoGb,Virtual,Costo,ValorResidual,VidaUtilMeses,FechaRegistro,Actualizado,Especialidad,Activo,FechaCompra,Factura) OUTPUT INSERTED.Id INTO @Ids VALUES('{tag}','Activo de prueba',{categoria},'Prueba','Prueba','Bueno','Media','Propio','Disponible',{ubicacion},0,0,0,5000.25,100,36,SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),'Sistemas',1,'20261101','FAC-PRUEBA');SELECT Id FROM @Ids");
   var antes=await c.Uno<long>("SELECT COUNT_BIG(*) FROM CnMovimiento");var ds=await c.Sp("usp_Cn_ValidarIntegracion",("@Origen","ActivoFijo"),("@Q",tag));
   check(ds.Tables[0].Rows.Count==1&&(string)ds.Tables[0].Rows[0]["Estado"]=="Por revisar","Activo Fijo aparece con su referencia y sus datos financieros para revisión");
   await c.Tabla($"UPDATE SigavSeguridad.dbo.AfEquipo SET Costo=0,ValorResidual=0 WHERE Id={activo}");ds=await c.Sp("usp_Cn_ValidarIntegracion",("@Origen","ActivoFijo"),("@Q",tag),("@Estado","Por completar"));
   check(ds.Tables[0].Rows.Count==1&&await c.Uno<long>("SELECT COUNT_BIG(*) FROM CnMovimiento")==antes,"La validación señala activos sin costo sin crear adquisiciones ni depreciación ficticias");
  }catch(Exception e){check(false,"Validación financiera de Activo Fijo: "+e.Message);}
 }
}
