using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

// Cada escenario trabaja en una transacción que siempre se revierte. Los importes esperados están calculados a mano.
var root=Path.GetFullPath(args.FirstOrDefault(Directory.Exists)??Directory.GetCurrentDirectory());
if(args.Contains("--radian")){Environment.ExitCode=await PruebasRadian.Ejecutar(root);return;}
if(args.Contains("--interfaz")){await HostInterfaz.Ejecutar(root);return;}
var cs=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.Development.json").Build().GetConnectionString("SigavContabilidadContext")!;
var destino=new SqlConnectionStringBuilder(cs);if(destino.InitialCatalog!="SigavContabilidad"||!destino.DataSource.EndsWith("DESKTOP-1PSCFFQ"))throw new Exception("Las pruebas requieren SigavContabilidad local.");
int ok=0,mal=0;void Check(bool c,string t){if(c){ok++;Console.WriteLine("OK: "+t);}else{mal++;Console.WriteLine("FALLA: "+t);}}
var antes=await Huella();
async Task Prueba(string nombre,Func<Caso,Task> f){await using var c=await Caso.Abrir(cs);try{await f(c);}catch(Exception e){Check(false,nombre+": "+e.Message);}}

await Prueba("Comprobante",async c=>
{
 var id=await c.Guardar(c.Nota,c.Empresa,[new{Cuenta=c.Banco,Debito=1000m,MedioPago="Transferencia",RefPago="T1"},new{Cuenta=c.Cobrar,Credito=900m,DocRef="ZZ-1",FechaRef="2026-11-01",Vence="2026-11-30"}]);
 var p=await c.Tabla($"SELECT Mensaje FROM dbo.fn_Cn_Problemas({id})");Check(p.Rows.Count==2,"El borrador incompleto muestra a la vez el descuadre y el abono sin saldo");
 Check(await c.Falla(()=>c.Accion(id,"Contabilizar"))=="descuadrado","Un comprobante descuadrado no se contabiliza");
});
await Prueba("Ciclo",async c=>
{
 var antes=await c.Saldo(c.Cobrar);
 var id=await c.Guardar(c.Nota,c.Cliente,[new{Cuenta=c.Cobrar,Debito=1500.50m,DocRef="zz-10",FechaRef="2026-11-02",Vence="2026-12-02"},new{Cuenta=c.Ingreso,Credito=1500.50m,Centro=c.Centro}]);
 Check(await c.Saldo(c.Cobrar)==antes,"Un borrador no afecta los saldos");
 await c.Accion(id,"Contabilizar");Check(await c.Saldo(c.Cobrar)==antes+1500.50m,"Al contabilizar el saldo sube 1.500,50");
 Check(await c.Uno<int>($"SELECT COUNT(*) FROM CnDocumento WHERE Id={id} AND Estado='Contabilizado' AND Numero IS NOT NULL")==1,"El número se asigna al contabilizar");
 var t=await c.Sp("usp_Cn_Tesoreria",("@Solicitud",Guid.NewGuid()),("@Datos",J(new{Clase="Recaudo",Fecha="2026-11-05",TerceroId=c.ClienteId,CuentaBancariaId=c.BancoId,MedioPago="Transferencia",RefPago="TR9",Detalle="Recaudo de prueba",Anticipo="0"})),("@Cruces",J(new[]{new{CuentaId=c.CobrarId,DocRef="ZZ-10",Valor=1000.50m}})),("@Otros",J(new[]{new{CuentaId=c.GastoId,CentroId=c.CentroId,Valor=20m,Detalle="Comisión"}})));
 var rec=Convert.ToInt32(t.Tables[0].Rows[0]["Id"]);Check(await c.Uno<decimal>($"SELECT Valor FROM CnLinea l JOIN CnCuenta k ON k.Id=l.CuentaId WHERE DocumentoId={rec} AND k.Tipo='Banco'")==980.50m,"Recaudo de 1.000,50 con comisión de 20 lleva 980,50 al banco");
 await c.Accion(rec,"Contabilizar");Check(await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE CuentaId={c.CobrarId} AND TerceroId={c.ClienteId} AND DocRef='ZZ-10'")==500m,"La factura queda con saldo 500");
 var cartera=await c.Sp("usp_Cn_Reporte",("@Reporte","CarteraDetalle"),("@Desde",202611),("@Hasta",202611),("@TerceroId",c.ClienteId),("@Tipo","PorCobrar"),("@Q","ZZ-10"));Check((decimal)cartera.Tables[0].Rows[0]["Saldo"]==500m,"El estado de cuenta muestra los 500");
 await c.Accion(rec,"Reversar","2026-11-06","Prueba");Check(await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE CuentaId={c.CobrarId} AND TerceroId={c.ClienteId} AND DocRef='ZZ-10'")==1500.50m,"La reversión devuelve la factura a 1.500,50");
 Check(await c.Uno<string>($"SELECT Estado FROM CnDocumento WHERE Id={rec}")=="Reversado","El original se conserva como reversado");
 Check(await c.Falla(()=>c.Accion(rec,"Reversar","2026-11-06","Otra vez"))=="Solo se reversa","No se reversa dos veces");
});
await Prueba("Abono",async c=>
{
 var id=await c.Guardar(c.Nota,c.Cliente,[new{Cuenta=c.Cobrar,Debito=100m,DocRef="ZZ-20",FechaRef="2026-11-02",Vence="2026-12-02"},new{Cuenta=c.Ingreso,Credito=100m,Centro=c.Centro}]);await c.Accion(id,"Contabilizar");
 var b=await c.Guardar(c.Nota,c.Cliente,[new{Cuenta=c.Banco,Debito=100.02m,MedioPago="Efectivo"},new{Cuenta=c.Cobrar,Credito=100.02m,DocRef="ZZ-20",FechaRef="2026-11-02",Vence="2026-12-02"}]);
 Check(await c.Falla(()=>c.Accion(b,"Contabilizar"))=="supera el saldo","Un abono no supera el saldo del documento");
});
foreach(var (sql,texto) in new[]{("UPDATE dbo.CnMovimiento SET Valor=Valor+1","El libro no admite cambios directos"),("DELETE dbo.CnMovimiento","El libro no admite borrados directos")})await Prueba("Inmutable",async c=>
{
 // El rechazo del disparador anula la transacción; por eso cada intento abre la suya.
 var id=await c.Guardar(c.Nota,c.Empresa,[new{Cuenta=c.Banco,Debito=10m,MedioPago="Efectivo"},new{Cuenta=c.Ingreso,Credito=10m,Centro=c.Centro}]);await c.Accion(id,"Contabilizar");
 Check(await c.Uno<int>($"SELECT COUNT(*) FROM CnMovimiento WHERE DocumentoId={id}")==2&&await c.Falla(()=>c.Tabla($"{sql} WHERE DocumentoId={id}"))=="no se edita",texto);
});
await Prueba("Periodo cerrado",async c=>
{
 var id=await c.Guardar(c.Nota,c.Empresa,[new{Cuenta=c.Gasto,Debito=10m,Centro=c.Centro},new{Cuenta=c.Banco,Credito=10m,MedioPago="Efectivo"}],"2026-01-15");Check(await c.Falla(()=>c.Accion(id,"Contabilizar"))=="no está abierto","Un mes cerrado no admite registros");
});
await Prueba("Importado",async c=>
{
 await c.Tabla("UPDATE CnParametro SET Valor=N'No' WHERE Clave='LibroOficial'");var id=await c.Importado("Asistencial|FA|ZZ-HIST");Check(await c.Falla(()=>c.Accion(id,"Reversar","2026-11-30","Prueba"))=="libro oficial","Lo importado no se reversa mientras el libro oficial esté en el origen");
});
await Prueba("Causación",async c=>
{
 // Base 1.000.000 + IVA 19 % (190.000) al costo; retención 4 % = 40.000; por pagar 1.150.000.
 await c.Sp("usp_Cn_Maestro",("@Tipo","Concepto"),("@Datos",J(new{Codigo="ZZC",Nombre="Servicio de prueba",CuentaId=c.GastoId.ToString(),CuentaPagarId=c.PagarId.ToString(),IvaTasa="19",RetencionTasa="4",RetencionBase="100000",CuentaRetencionId=c.RetencionId.ToString()})));
 var con=await c.Uno<int>("SELECT Id FROM CnConcepto WHERE Codigo='ZZC'");object D(string f)=>new{Fecha="2026-11-10",TerceroId=c.ProveedorId,Factura=f,FechaFactura="2026-11-08",Vence="2026-12-08"};
 async Task<int> Causar(string f,decimal b)=>Convert.ToInt32((await c.Sp("usp_Cn_Causar",("@Solicitud",Guid.NewGuid()),("@Datos",J(D(f))),("@Items",J(new[]{new{ConceptoId=con,CentroId=c.CentroId,Base=b,IvaTasa=19m}})))).Tables[0].Rows[0]["Id"]);
 var id=await Causar("zz-f1",1000000m);var l=await c.Tabla($"SELECT k.Tipo,l.Valor FROM CnLinea l JOIN CnCuenta k ON k.Id=l.CuentaId WHERE DocumentoId={id}");decimal V(string t)=>l.Rows.Cast<DataRow>().Where(r=>(string)r["Tipo"]==t).Sum(r=>(decimal)r["Valor"]);
 Check(V("PorPagar")==-1150000m&&V("Retencion")==-40000m&&l.Rows.Cast<DataRow>().Where(r=>(decimal)r["Valor"]>0).Sum(r=>(decimal)r["Valor"])==1190000m,"Factura de 1.190.000: retención 40.000 y por pagar 1.150.000");
 await c.Accion(id,"Contabilizar");var dos=await Causar("ZZ-F1",50000m);
 Check(await c.Uno<int>($"SELECT COUNT(*) FROM CnLinea l JOIN CnCuenta k ON k.Id=l.CuentaId WHERE DocumentoId={dos} AND k.Tipo='Retencion'")==0,"Bajo la base mínima no se practica retención");
 Check(await c.Falla(()=>c.Accion(dos,"Contabilizar"))=="ya está registrada","La misma factura del proveedor no se registra dos veces");
});
await Prueba("Diferido",async c=>
{
 // 1.000 en 3 cuotas: 333, 333 y 334.
 var id=Convert.ToInt32((await c.Sp("usp_Cn_Diferido",("@Accion","Registrar"),("@Datos",J(new{Nombre="Póliza de prueba",TerceroId=c.ProveedorId.ToString(),CuentaDiferidoId=c.DiferidoId.ToString(),CuentaResultadoId=c.GastoId.ToString(),CentroId=c.CentroId.ToString(),Valor="1000",Cuotas="3",Inicio="202611"})))).Tables[0].Rows[0]["Id"]);
 var q=await c.Tabla($"SELECT PeriodoId,Valor FROM CnDiferidoCuota WHERE DiferidoId={id} ORDER BY Numero");Check(string.Join(",",q.Rows.Cast<DataRow>().Select(r=>r[0]+":"+((decimal)r[1]).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)))=="202611:333.33,202612:333.33,202701:333.34","Las cuotas suman exactamente 1.000 y cruzan el año");
 var doc=Convert.ToInt32((await c.Sp("usp_Cn_Diferido",("@Accion","Amortizar"),("@Datos",J(new{Periodo="202611"})))).Tables[0].Rows[0]["Id"]);await c.Accion(doc,"Contabilizar");
 Check(await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE DocumentoId={doc} AND CuentaId={c.GastoId}")==333.33m,"La amortización del mes conserva los centavos y lleva 333,33 al gasto");
 Check(await c.Falla(()=>c.Sp("usp_Cn_Diferido",("@Accion","Amortizar"),("@Datos",J(new{Periodo="202611"}))))=="No hay cuotas","No se amortiza dos veces el mismo mes");
});
await Prueba("Conciliación",async c=>
{
 await c.Tabla($"UPDATE CnCuentaBancaria SET ConciliaDesde=202611 WHERE Id={c.BancoId}");var id=await c.Guardar(c.Nota,c.Empresa,[new{Cuenta=c.Banco,Debito=777.77m,MedioPago="Consignacion",RefPago="ZZREF1"},new{Cuenta=c.Ingreso,Credito=777.77m,Centro=c.Centro}]);await c.Accion(id,"Contabilizar");
 var libros=await c.Uno<decimal>($"SELECT CONVERT(decimal(18,2),SUM(Valor)) FROM CnMovimiento WHERE CuentaId={c.BancoCuentaId} AND PeriodoId<=202611");
 var pend=await c.Uno<decimal>($"SELECT CONVERT(decimal(18,2),SUM(Valor)) FROM CnMovimiento WHERE CuentaId={c.BancoCuentaId} AND PeriodoId=202611");
 // El extracto tiene la consignación y un cargo de 5 que no está en libros.
 var con=Convert.ToInt32((await c.Conciliar("Crear",0,new{CuentaBancariaId=c.BancoId,Periodo=202611,SaldoExtracto=(libros-pend+777.77m-5m).ToString(System.Globalization.CultureInfo.InvariantCulture)})).Rows[0]["Id"]);
 await c.Conciliar("Extracto",con,new{Items=new[]{new{Fecha="2026-11-11",Descripcion="Consignación",Referencia="ZZREF1",Valor="777.77"},new{Fecha="2026-11-12",Descripcion="Cargo",Referencia="",Valor="-5.00"}}});
 var a=await c.Conciliar("Automatico",con,new{});Check(await c.Uno<int>($"SELECT COUNT(*) FROM CnCruce x JOIN CnMovimiento m ON m.Id=x.MovimientoId WHERE m.DocumentoId={id}")==1,"El cruce automático encuentra la consignación por referencia y valor");
 Check(await c.Uno<decimal>($"SELECT Diferencia FROM dbo.fn_Cn_ResumenConciliacion({con})")==0m,"Con las partidas pendientes la conciliación cuadra en cero");
 await c.Conciliar("Cerrar",con,new{});Check(await c.Falla(()=>c.Accion(id,"Reversar","2026-11-30","Prueba"))=="conciliación bancaria","Un movimiento conciliado no se reversa sin liberar el cruce");
});
await Prueba("Integración",async c=>
{
 var regla=await c.Uno<int>("SELECT Id FROM CnRegla WHERE Origen='Asistencial' AND Hecho='FA'");string Fa(decimal v)=>J(new[]{new{Origen="Asistencial",Hecho="FA",Clave="ZZ900",Fecha="2026-11-10",Tercero=new{Tipo="NIT",Identificacion="900373115",Nombre="Entidad de prueba"},Detalle="Factura ZZ900",Componentes=new[]{new{Componente="Servicio",Clave="01",Valor=v,Centro=c.Centro,DocRef="ZZ900",FechaRef="2026-11-10",Vence="2026-12-10"}}}});
 await c.Sp("usp_Cn_RecibirHechos",("@Paquete",Fa(250000m)));var h=await c.Uno<int>("SELECT Id FROM CnHecho WHERE Clave='ZZ900'");await c.Tabla($"DELETE CnReglaCuenta WHERE ReglaId={regla}");
 Check(await c.Uno<int>("SELECT CONVERT(int,DigitoVerificacion) FROM CnTercero WHERE Identificacion='900373115'")==3,"El tercero nuevo se crea con su dígito de verificación");
 Check(h>0,"El paquete recibido queda pendiente de contabilizar");
});
await Simulacion();
await Prueba("Hechos",async c=>
{
 var regla=await c.Uno<int>("SELECT Id FROM CnRegla WHERE Origen='Asistencial' AND Hecho='FA'");await c.Tabla($"DELETE CnReglaCuenta WHERE ReglaId={regla};INSERT CnReglaCuenta(ReglaId,Componente,CuentaDebitoId,CuentaCreditoId) VALUES({regla},'Servicio',{c.CobrarId},{c.IngresoId})");
 string H(string hecho,string clave,decimal v,string? rev=null)=>J(new[]{new{Origen="Asistencial",Hecho=hecho,Clave=clave,Fecha="2026-11-10",Reversa=rev,Tercero=new{Tipo="CC",Identificacion="ZZ-CLI",Nombre="Cliente de prueba"},Detalle="Hecho "+clave,Componentes=new[]{new{Componente="Servicio",Clave="01",Valor=v,Centro=c.Centro,DocRef="ZZ901",FechaRef="2026-11-10",Vence="2026-12-10"}}}});
 async Task Pro()=>await c.Sp("usp_Cn_ProcesarHechos",("@Origen","Asistencial"));
 await c.Sp("usp_Cn_RecibirHechos",("@Paquete",H("FA","ZZ901",250000m)));await c.Sp("usp_Cn_RecibirHechos",("@Paquete",H("FA","ZZ901",250000m)));await Pro();await Pro();
 Check(await c.Uno<int>("SELECT COUNT(*) FROM CnDocumento WHERE ClaveHecho='Asistencial|FA|ZZ901'")==1,"Un hecho recibido dos veces se contabiliza una sola vez");
 Check(await c.Uno<decimal>("SELECT Total FROM CnDocumento WHERE ClaveHecho='Asistencial|FA|ZZ901'")==250000m,"El asiento conserva el valor de 250.000");
 await c.Sp("usp_Cn_RecibirHechos",("@Paquete",H("RVFA","ZZ-R1",250000m,"ZZ901")));await Pro();
 Check(await c.Uno<decimal>("SELECT SUM(m.Valor) FROM CnMovimiento m JOIN CnCuenta k ON k.Id=m.CuentaId WHERE m.DocRef='ZZ901' AND k.Tipo='PorCobrar'")==0m,"La anulación asistencial reversa la factura y deja saldo cero");
 const string clave="ZZ-HIST";await c.Importado("Asistencial|FA|"+clave);
 await c.Sp("usp_Cn_RecibirHechos",("@Paquete",H("FA",clave,1m)));await Pro();Check(await c.Uno<string>($"SELECT Estado FROM CnHecho WHERE Clave='{clave}'")=="Omitido"&&await c.Uno<int>($"SELECT COUNT(*) FROM CnDocumento WHERE ClaveHecho='Asistencial|FA|{clave}'")==1,"Un hecho que ya está en el histórico no se duplica");
 Check(await c.Falla(()=>c.Sp("usp_Cn_RecibirHechos",("@Paquete",H("FA","ZZ901",1m))))=="con otros datos","Un hecho contabilizado no acepta otros datos con la misma clave");
});
await Prueba("Inventario y Nómina",async c=>{await c.Sp("usp_Cn_TraerHechos",("@Origen","Inventario"));await c.Sp("usp_Cn_TraerHechos",("@Origen","Nomina"));Check(true,"La lectura de Inventario y Nómina responde");});
await Prueba("Cierre anual",async c=>
{
 async Task<decimal> Resultado()=>await c.Uno<decimal>("SELECT ISNULL(SUM(s.Valor),0) FROM vw_Cn_Saldo s WITH(NOEXPAND) JOIN CnCuenta k ON k.Id=s.CuentaId WHERE k.Clase IN('4','5','6','7') AND s.PeriodoId BETWEEN 202600 AND 202613");
 var previo=await Resultado();await c.Historia();var res=await Resultado();Check(res==previo+900m,"El resultado del año suma los gastos de 400 y 500 registrados");
 await c.Tabla("DELETE CnHecho WHERE Estado IN('Pendiente','Error');INSERT CnPeriodo(Id) SELECT v FROM(VALUES(202612))x(v) WHERE NOT EXISTS(SELECT 1 FROM CnPeriodo WHERE Id=v);UPDATE CnPeriodo SET Estado='Cerrado' WHERE Id/100=2026");
 await c.Sp("usp_Cn_Periodo",("@Accion","CerrarAnio"),("@Periodo",2026));
 Check(await c.Uno<decimal>("SELECT ISNULL(SUM(ABS(V)),0) FROM(SELECT SUM(s.Valor) V FROM vw_Cn_Saldo s WITH(NOEXPAND) JOIN CnCuenta k ON k.Id=s.CuentaId WHERE k.Clase IN('4','5','6','7') AND s.PeriodoId BETWEEN 202600 AND 202613 GROUP BY s.CuentaId,s.TerceroId,s.CentroId)x")==0m,"El cierre deja en cero ingresos, gastos y costos");
 Check(await c.Uno<decimal>("SELECT SUM(m.Valor) FROM CnMovimiento m JOIN CnCuenta k ON k.Id=m.CuentaId WHERE m.PeriodoId=202613 AND k.Clase='3'")==res,"El patrimonio recibe exactamente el resultado del año");
 await c.Sp("usp_Cn_Periodo",("@Accion","ReabrirAnio"),("@Periodo",2026),("@Motivo","Prueba"));Check(await c.Uno<decimal>("SELECT ISNULL(SUM(Valor),0) FROM CnMovimiento m JOIN CnCuenta k ON k.Id=m.CuentaId WHERE m.PeriodoId=202613 AND k.Clase='3'")==0m,"Reabrir el año reversa el cierre completo");
});
await Prueba("Informes",async c=>
{
 await c.Historia();
 foreach(var (r,d,h,extra) in new (string,int,int,string)[]{("Balance",202611,202611,""),("Balance",202501,202513,"tercero"),("Situacion",202611,202611,""),("Resultados",202601,202611,""),("Centros",202601,202611,""),("Patrimonio",202601,202611,""),("Mayor",202601,202611,""),("Diario",202610,202610,""),("Cartera",202611,202611,"PorCobrar"),("Cartera",202611,202611,"PorPagar"),("Retenciones",202601,202611,""),("Exogena",202501,202512,"")})
 {
  var w=System.Diagnostics.Stopwatch.StartNew();var ds=await c.Sp("usp_Cn_Reporte",("@Reporte",r),("@Desde",d),("@Hasta",h),("@Tipo",extra==""?null:extra));var s=w.Elapsed.TotalSeconds;var bien=r=="Exogena"||ds.Tables[0].Rows.Count>0;
  if(r=="Balance"){var t=ds.Tables[2].Rows[0];bien&=(decimal)t["Débitos"]==(decimal)t["Créditos"]&&(decimal)t["Saldo final"]==0&&(decimal)t["Saldo anterior"]==0;}if(r=="Situacion"){var t=ds.Tables[2].Rows[0];bien&=(decimal)t["Diferencia"]==(decimal)t["Orden sin contrapartida"]&&(decimal)t["Activo"]==await c.Uno<decimal>("SELECT SUM(s.Valor) FROM vw_Cn_Saldo s WITH(NOEXPAND) JOIN CnCuenta k ON k.Id=s.CuentaId WHERE k.Clase='1' AND s.PeriodoId<=202611");}
  if(r=="Cartera"){var tipo=extra;bien&=(decimal)ds.Tables[2].Rows[0]["Saldo"]==(tipo=="PorCobrar"?1:-1)*await c.Uno<decimal>($"SELECT SUM(s.Valor) FROM vw_Cn_Saldo s WITH(NOEXPAND) JOIN CnCuenta k ON k.Id=s.CuentaId WHERE k.Tipo='{tipo}' AND s.PeriodoId<=202611");}
  Check(bien&&s<15,$"Informe {r} {extra} coherente ({s:0.0} s)");
 }
 var ret=await c.Sp("usp_Cn_Reporte",("@Reporte","Retenciones"),("@Desde",202601),("@Hasta",202611),("@Exportar",true));var rr=ret.Tables[2].Rows[0];Check(ret.Tables[0].Rows.Cast<DataRow>().All(r=>(string)r["Identificación"]!="800197268")&&(decimal)rr["Retenido"]-(decimal)rr["Trasladado para declarar"]==-await c.Uno<decimal>("SELECT SUM(m.Valor) FROM CnMovimiento m JOIN CnCuenta k ON k.Id=m.CuentaId WHERE k.Tipo='Retencion' AND k.Clase='2' AND m.Base IS NOT NULL AND m.PeriodoId BETWEEN 202601 AND 202611"),"Las retenciones practicadas se separan de lo trasladado a la DIAN y concilian con el libro");
 var aux=await c.Sp("usp_Cn_Reporte",("@Reporte","Auxiliar"),("@Desde",202611),("@Hasta",202611),("@CuentaId",c.BancoCuentaId));Check((decimal)aux.Tables[2].Rows[0]["Saldo final"]==await c.Uno<decimal>($"SELECT SUM(Valor) FROM CnMovimiento WHERE CuentaId={c.BancoCuentaId} AND PeriodoId<=202611"),"El auxiliar termina en el saldo del libro");
 // Mismos informes contra importes calculados a mano sobre las cuentas propias de la prueba.
 async Task<DataRow> Total(string r,int d,int h,int cuenta,string? tipo=null)=>(await c.Sp("usp_Cn_Reporte",("@Reporte",r),("@Desde",d),("@Hasta",h),("@CuentaId",cuenta),("@Tipo",tipo))).Tables[2].Rows[0];
 var b=await Total("Balance",202611,202611,c.GastoId);Check((decimal)b["Saldo anterior"]==400m&&(decimal)b["Débitos"]==500m&&(decimal)b["Saldo final"]==900m,"Balance de noviembre: el gasto parte de 400, suma 500 y termina en 900");
 Check((decimal)(await Total("Resultados",202601,202611,c.GastoId))["Resultado"]==-900m&&(decimal)(await Total("Resultados",202501,202512,c.IngresoId))["Resultado"]==1000m,"Resultados separa el ingreso de 1.000 de 2025 y los gastos de 900 de 2026");
 Check((decimal)(await Total("Cartera",202611,202611,c.CobrarId,"PorCobrar"))["Más de 360"]==1000m&&(decimal)(await Total("Cartera",202611,202611,c.PagarId,"PorPagar"))["Por vencer"]==480m,"Cartera: 1.000 por cobrar con más de 360 días y 480 por pagar sin vencer");
 var rt=await Total("Retenciones",202601,202611,c.RetencionId);Check((decimal)rt["Retenido"]==20m&&(decimal)rt["Base"]==500m&&(decimal)rt["Trasladado para declarar"]==5m,"Retenciones: 20 sobre una base de 500 y 5 trasladados a la DIAN");
});
await Prueba("Nómina",async c=>
{
 // Solo consulta: los documentos reales de Nómina no se reciben ni se contabilizan aquí.
 var rec=await c.Sp("usp_Cn_Nomina",("@Vista","Recepcion"));var res=await c.Sp("usp_Cn_Nomina",("@Vista","Resumen"));var cos=await c.Sp("usp_Cn_Nomina",("@Vista","Costos"),("@Grupo","Concepto"));
 decimal S(DataSet d,string k)=>Convert.ToDecimal(d.Tables[2].Rows[0][k]);
 Check(rec.Tables[0].Rows.Cast<DataRow>().Sum(r=>Convert.ToDecimal(r["Valor en Nómina"]))==S(rec,"Recibido de Nómina"),"Nómina: la recepción suma sus documentos");
 Check(S(res,"Débitos")==S(res,"Créditos"),"Nómina: débitos y créditos iguales");Check(S(cos,"Costo total")==S(cos,"Nómina")+S(cos,"Provisiones")+S(cos,"Parafiscales")+S(cos,"Prestaciones"),"Nómina: el costo es la suma de las partes");
 var exp=await c.Sp("usp_Cn_Nomina",("@Vista","Movimientos"),("@Exportar",true));Check(exp.Tables[0].Rows.Count==Convert.ToInt32(exp.Tables[1].Rows[0]["Total"]),"Nómina: la exportación trae todas las líneas");
 Check((await c.Falla(()=>c.Sp("usp_Cn_Nomina",("@Vista","Resumen"),("@Desde",202612),("@Hasta",202601)))).Contains("rango de meses"),"Nómina: rechaza un rango invertido");
});
await RevisionContabilidad.Ejecutar(cs,Check);
Check(antes==await Huella(),"Las pruebas no dejaron cambios en la base");
Console.WriteLine($"RESULTADO: {ok} comprobaciones aprobadas, {mal} con falla.");Environment.ExitCode=mal==0?0:1;

// La simulación deshace su propia transacción, por eso usa una conexión sin transacción externa y un hecho temporal que se borra.
async Task Simulacion()
{
 await using var cn=new SqlConnection(cs);await cn.OpenAsync();async Task<object?> Q(string sql){await using var q=new SqlCommand(sql,cn){CommandTimeout=60};return await q.ExecuteScalarAsync();}
 var clave="ZZSIM-"+Guid.NewGuid().ToString("N")[..8];var datos=J(new{Origen="Asistencial",Hecho="FA",Clave=clave,Fecha="2026-11-10",Tercero=new{Tipo="NIT",Identificacion="800215019",Nombre="Empresa"},Detalle="Simulación",Componentes=new[]{new{Componente="Servicio",Clave="01",Valor=1000m,DocRef=clave}}});
 await using(var p=new SqlCommand("INSERT CnHecho(Origen,Hecho,Clave,Fecha,Datos,Huella,Total,UsuarioId) SELECT 'Asistencial','FA',@c,'20261110',@d,HASHBYTES('SHA2_256',@d),1000,idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario='admin'",cn)){p.Parameters.AddWithValue("@c",clave);p.Parameters.AddWithValue("@d",datos);await p.ExecuteNonQueryAsync();}
 try
 {
  var id=(int)(await Q($"SELECT Id FROM CnHecho WHERE Clave='{clave}'"))!;var docs=await Q("SELECT COUNT(*) FROM CnDocumento");var u=(int)(await Q("SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario='admin'"))!;
  await using var q=new SqlCommand("dbo.usp_Cn_ProcesarHechos",cn){CommandType=CommandType.StoredProcedure};q.Parameters.AddWithValue("@UsuarioId",u);q.Parameters.AddWithValue("@Id",id);q.Parameters.AddWithValue("@Accion","Simular");var ds=new DataSet();using(var a=new SqlDataAdapter(q))a.Fill(ds);
  Check(ds.Tables.Count==2&&ds.Tables[1].Rows.Count>0&&((string)ds.Tables[1].Rows[0]["Mensaje"]).Contains("Servicio")&&"Pendiente".Equals(await Q($"SELECT Estado FROM CnHecho WHERE Id={id}"))&&docs!.Equals(await Q("SELECT COUNT(*) FROM CnDocumento")),"La simulación explica qué falta y no guarda nada");
  q.Parameters.RemoveAt("@Accion");await q.ExecuteNonQueryAsync();Check((int)(await Q($"SELECT COUNT(*) FROM CnHecho WHERE Id={id} AND Estado='Error' AND Mensaje LIKE '%Servicio%' AND DocumentoId IS NULL"))! ==1&&docs!.Equals(await Q("SELECT COUNT(*) FROM CnDocumento")),"Sin cuenta configurada el hecho queda en error, dice qué componente falta y no crea asiento");
 }
 catch(Exception e){Check(false,"Simulación: "+e.Message);}
 finally{await Q($"DELETE CnHecho WHERE Clave='{clave}'");}
}
static string J(object o)=>JsonSerializer.Serialize(o);
async Task<string> Huella(){await using var cn=new SqlConnection(cs);await cn.OpenAsync();await using var q=new SqlCommand("SELECT CONCAT((SELECT COUNT(*) FROM CnDocumento),'|',(SELECT COUNT_BIG(*) FROM CnMovimiento),'|',(SELECT COUNT(*) FROM CnTercero),'|',(SELECT COUNT(*) FROM CnConcepto),'|',(SELECT COUNT(*) FROM CnHecho),'|',(SELECT COUNT(*) FROM CnAuditoria),'|',(SELECT COUNT(*) FROM CnPeriodo WHERE Estado='Abierto'),'|',(SELECT SUM(CONVERT(bigint,Consecutivo)) FROM CnTipoDocumento),'|',(SELECT COUNT(*) FROM CnReglaCuenta))",cn);return (string)(await q.ExecuteScalarAsync())!;}

sealed class Caso:IAsyncDisposable
{
 SqlConnection cn=null!;SqlTransaction tx=null!;int actor;
 public string Banco="",Cobrar="",Ingreso="",Gasto="",Centro="",Empresa="",Cliente="ZZ-CLI";public int Nota,BancoId,BancoCuentaId,CobrarId,PagarId,IngresoId,GastoId,RetencionId,DiferidoId,CentroId,ClienteId,ProveedorId;
 public bool Abierta=>tx.Connection!=null;
 // Un rechazo puede deshacer la transacción; sin ella, la orden siguiente quedaría guardada.
 private SqlTransaction? Tx=>tx==null||Abierta?tx:throw new InvalidOperationException("La transacción de prueba ya terminó; no se ejecuta nada más.");
 public static async Task<Caso> Abrir(string cs)
 {
  var c=new Caso{cn=new SqlConnection(cs)};await c.cn.OpenAsync();c.actor=await c.Uno<int>("SELECT u.idCliente FROM SigavSeguridad.dbo.Usuarios u WHERE u.usuario='admin'");c.tx=(SqlTransaction)await c.cn.BeginTransactionAsync();
  // Cuentas propias de prueba bajo grupos reales, para no depender de saldos existentes.
  async Task<int> Cta(string clase,string suf,string tipo,bool centro=false,bool doc=false,bool bas=false){var cod=clase+suf;await c.Tabla($"INSERT CnCuenta(Codigo,Nombre,PadreId,Nivel,Detalle,Naturaleza,Tipo,ExigeCentro,ExigeDocumento,ExigeBase) VALUES('{cod}','Cuenta de prueba',(SELECT Id FROM CnCuenta WHERE Codigo='{clase}'),2,1,'{("1567".Contains(clase)?'D':'C')}','{tipo}',{(centro?1:0)},{(doc?1:0)},{(bas?1:0)})");return await c.Uno<int>($"SELECT Id FROM CnCuenta WHERE Codigo='{cod}'");}
  c.CobrarId=await Cta("1","99990001","PorCobrar",doc:true);c.PagarId=await Cta("2","99990001","PorPagar",doc:true);c.IngresoId=await Cta("4","99990001","Ingreso",true);c.GastoId=await Cta("5","99990001","Gasto",true);c.RetencionId=await Cta("2","99990002","Retencion",bas:true);c.DiferidoId=await Cta("1","99990002","Diferido");
  c.Cobrar="199990001";c.Ingreso="499990001";c.Gasto="599990001";
  var b=await c.Tabla("SELECT TOP(1) b.Id,k.Id K,k.Codigo FROM CnCuentaBancaria b JOIN CnCuenta k ON k.Id=b.CuentaId WHERE b.Tipo='Banco' ORDER BY b.Id");c.BancoId=(int)b.Rows[0][0];c.BancoCuentaId=(int)b.Rows[0][1];c.Banco=(string)b.Rows[0][2];
  var k=await c.Tabla("SELECT TOP(1) Id,Codigo FROM CnCentro WHERE Detalle=1 AND Activo=1 ORDER BY Id");c.CentroId=(int)k.Rows[0][0];c.Centro=(string)k.Rows[0][1];c.Empresa=await c.Uno<string>("SELECT dbo.fn_Cn_Parametro('EmpresaNit')");
  c.Nota=await c.Uno<int>("SELECT TOP(1) Id FROM CnTipoDocumento WHERE Clase='Nota' AND Manual=1 AND Activo=1 AND ReversionId IS NOT NULL ORDER BY Id");
  await c.Tabla("INSERT CnTercero(TipoIdentificacion,Identificacion,Nombre) VALUES('CC','ZZ-CLI','Cliente de prueba'),('CC','ZZ-PRO','Proveedor de prueba')");c.ClienteId=await c.Uno<int>("SELECT Id FROM CnTercero WHERE Identificacion='ZZ-CLI'");c.ProveedorId=await c.Uno<int>("SELECT Id FROM CnTercero WHERE Identificacion='ZZ-PRO'");return c;
 }
 public async Task<DataSet> Sp(string sp,params (string,object?)[] p)
 {await using var q=new SqlCommand("dbo."+sp,cn,Tx){CommandType=CommandType.StoredProcedure,CommandTimeout=120};q.Parameters.AddWithValue("@UsuarioId",actor);foreach(var (k,v) in p)q.Parameters.AddWithValue(k,v??DBNull.Value);var ds=new DataSet();using var a=new SqlDataAdapter(q);try{await Task.Run(()=>a.Fill(ds));}catch(SqlException ex)when(ex.Number==266&&!Abierta&&p.Any(x=>x.Item1=="@Accion"&&Equals(x.Item2,"Simular"))){/* La simulación revierte deliberadamente la transacción externa del escenario. */}return ds;}
 public async Task<DataTable> Tabla(string sql){await using var q=new SqlCommand(sql,cn,Tx){CommandTimeout=120};var t=new DataTable();await using var r=await q.ExecuteReaderAsync();t.Load(r);return t;}
 public async Task<T> Uno<T>(string sql){await using var q=new SqlCommand(sql,cn,Tx){CommandTimeout=120};return (T)(await q.ExecuteScalarAsync())!;}
 public async Task<decimal> Saldo(string cuenta)=>await Uno<decimal>($"SELECT ISNULL(SUM(Valor),0) FROM CnMovimiento WHERE CuentaId=(SELECT Id FROM CnCuenta WHERE Codigo='{cuenta}')");
 public async Task<int> Guardar(int tipo,string tercero,object[] lineas,string fecha="2026-11-10"){var t=await Uno<int>($"SELECT Id FROM CnTercero WHERE Identificacion='{tercero}'");return Convert.ToInt32((await Sp("usp_Cn_GuardarDocumento",("@Solicitud",Guid.NewGuid()),("@Datos",JsonSerializer.Serialize(new{TipoId=tipo,Fecha=fecha,TerceroId=t,Detalle="Prueba"})),("@Lineas",JsonSerializer.Serialize(lineas)))).Tables[0].Rows[0]["Id"]);}
 // Movimientos de 2025 y 2026 para no depender del histórico cargado: ingreso 1.000, gastos 400 y 500, retención 20, traslado 5 y aporte 2.000.
 public async Task Historia()
 {
  await Tabla("INSERT CnPeriodo(Id) SELECT v FROM(VALUES(202503),(202610),(202611))x(v) WHERE NOT EXISTS(SELECT 1 FROM CnPeriodo WHERE Id=v);UPDATE CnPeriodo SET Estado='Abierto' WHERE Id IN(202503,202610,202611)");
  await Tabla("INSERT CnCuenta(Codigo,Nombre,PadreId,Nivel,Detalle,Naturaleza,Tipo) SELECT '399990001','Patrimonio de prueba',Id,2,1,'C','General' FROM CnCuenta WHERE Codigo='3';INSERT CnTercero(TipoIdentificacion,Identificacion,Nombre) SELECT 'NIT','800197268','DIAN' WHERE NOT EXISTS(SELECT 1 FROM CnTercero WHERE Identificacion='800197268')");
  async Task Asiento(string fecha,string tercero,params object[] lineas)=>await Accion(await Guardar(Nota,tercero,lineas,fecha),"Contabilizar");
  await Asiento("2025-03-10",Cliente,new{Cuenta=Cobrar,Debito=1000m,DocRef="ZZ-H1",FechaRef="2025-03-10",Vence="2025-04-10"},new{Cuenta=Ingreso,Credito=1000m,Centro});
  await Asiento("2026-10-05",Empresa,new{Cuenta=Gasto,Debito=400m,Centro},new{Cuenta=Banco,Credito=400m,MedioPago="Efectivo"});
  await Asiento("2026-11-10","ZZ-PRO",new{Cuenta=Gasto,Debito=500m,Centro},new{CuentaId=RetencionId,Credito=20m,Base=500m,Tasa=4m},new{CuentaId=PagarId,Credito=480m,DocRef="ZZ-H2",FechaRef="2026-11-10",Vence="2026-12-10"});
  await Asiento("2026-11-12",Empresa,new{Cuenta=Banco,Debito=2000m,MedioPago="Efectivo"},new{Cuenta="399990001",Credito=2000m});
  await Asiento("2026-11-20","800197268",new{CuentaId=RetencionId,Debito=5m,Base=125m,Tasa=4m},new{Cuenta=Banco,Credito=5m,MedioPago="Efectivo"});
 }
 // Comprobante con la forma que deja la carga histórica.
 public async Task<int> Importado(string clave)
 {
  var id=await Uno<int>($"INSERT CnDocumento(TipoId,Numero,PeriodoId,Fecha,TerceroId,Detalle,Estado,Total,Origen,ClaveHecho,OrigenId,UsuarioId,ContabilizadoPor,Contabilizado) VALUES({Nota},'ZZ-HIST',202611,'20261105',{ClienteId},'Histórico de prueba','Contabilizado',70,'Importado','{clave}',-1,{actor},{actor},SYSDATETIMEOFFSET());SELECT CONVERT(int,SCOPE_IDENTITY())");
  await Tabla($"INSERT CnMovimiento(DocumentoId,Linea,Fecha,PeriodoId,CuentaId,TerceroId,CentroId,Valor,DocRef) VALUES({id},1,'20261105',202611,{CobrarId},{ClienteId},NULL,70,'ZZ-HIST'),({id},2,'20261105',202611,{IngresoId},{ClienteId},{CentroId},-70,NULL)");return id;
 }
 public async Task Accion(int id,string accion,string? fecha=null,string? motivo=null)=>await Sp("usp_Cn_ProcesarDocumento",("@Id",id),("@Version",await Uno<byte[]>($"SELECT CONVERT(binary(8),Version) FROM CnDocumento WHERE Id={id}")),("@Accion",accion),("@Fecha",fecha),("@Motivo",motivo));
 public async Task<DataTable> Conciliar(string accion,int id,object datos)=>(await Sp("usp_Cn_Conciliar",("@Accion",accion),("@Id",id),("@Version",id==0?new byte[8]:await Uno<byte[]>($"SELECT CONVERT(binary(8),Version) FROM CnConciliacion WHERE Id={id}")),("@Datos",JsonSerializer.Serialize(datos)))).Tables[0];
 // Devuelve la frase clave encontrada en el mensaje de rechazo, o el mensaje completo.
 public async Task<string> Falla(Func<Task> f){try{await f();return "(no falló)";}catch(SqlException e){return new[]{"descuadrado","supera el saldo","no se edita","no está abierto","libro oficial","ya está registrada","No hay cuotas","conciliación bancaria","con otros datos","Solo se reversa"}.FirstOrDefault(x=>e.Message.Contains(x))??e.Message;}}
 public async ValueTask DisposeAsync(){try{if(tx.Connection!=null)await tx.RollbackAsync();}catch(InvalidOperationException){}await cn.DisposeAsync();}
}
