using System.Data;
using System.Text.Json;

static class PrestamosPruebas
{
 static void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);}
 static DateOnly Dia(int dias)=>DateOnly.FromDateTime(DateTime.Today.AddDays(dias));
 public static IEnumerable<(string Nombre,Func<Escenario,Task> Ejecutar)> Casos()
 {
  yield return ("Préstamo entregado descuenta y su retorno recupera el costo original",async s=>{await s.Entrada(10,100);var p=await s.Operacion("PrestamoEntregado",4);await s.Procesar(p);Check(await s.Cantidad()==6&&await s.Valor()==600,"Préstamo no descontado");await s.Entrada(6,300);await s.Procesar(await s.Operacion("DevPrestamoEntregado",4,referencia:p));Check(await s.Cantidad()==16&&await s.Valor()==2800,"El retorno no conservó el costo prestado");});
  yield return ("Préstamo recibido ingresa con costo y su devolución descuenta",async s=>{var p=await s.Operacion("PrestamoRecibido",5,200);await s.Procesar(p);Check(await s.Cantidad()==5&&await s.Valor()==1000,"Préstamo no ingresado");await s.Procesar(await s.Operacion("DevPrestamoRecibido",2,referencia:p));Check(await s.Cantidad()==3&&await s.Valor()==600,"Devolución de préstamo incorrecta");});
  yield return ("Préstamo recibido exige costo unitario",async s=>await s.Error(async()=>{await s.Operacion("PrestamoRecibido",5);}));
  yield return ("Préstamo exige un tercero",async s=>{await s.Entrada(5,100);await s.Error(async()=>{await s.Operacion("PrestamoEntregado",1,proveedor:0);});});
  yield return ("No se presta más de lo disponible",async s=>{await s.Entrada(2,100);await s.Error(()=>s.ProcesarId(s.Operacion("PrestamoEntregado",3)));});
  yield return ("El retorno admite otro lote del mismo artículo",async s=>{await s.Procesar(await s.Documento("Entrada",10,100,articulo:s.ArticuloLote,lote:"L1",vence:Dia(200)));var p=await s.Operacion("PrestamoEntregado",4,articulo:s.ArticuloLote,lote:"L1",vence:Dia(200));await s.Procesar(p);await s.Procesar(await s.Operacion("DevPrestamoEntregado",4,articulo:s.ArticuloLote,lote:"L2",vence:Dia(300),referencia:p));Check(await s.Lote("L1")==6&&await s.Lote("L2")==4,"Lotes del retorno incorrectos");});
  yield return ("No se devuelve más de lo prestado entre varios retornos",async s=>{await s.Entrada(10,100);var p=await s.Operacion("PrestamoEntregado",4);await s.Procesar(p);await s.Procesar(await s.Operacion("DevPrestamoEntregado",3,referencia:p));await s.Error(()=>s.ProcesarId(s.Operacion("DevPrestamoEntregado",2,referencia:p)));});
  yield return ("Un retorno no se cruza con otro tipo de préstamo",async s=>{var p=await s.Operacion("PrestamoRecibido",5,200);await s.Procesar(p);await s.Error(async()=>{await s.Operacion("DevPrestamoEntregado",1,referencia:p);});});
  yield return ("Préstamos pendientes muestran el saldo hasta completarse",async s=>
  {
   await s.Entrada(10,100);var p=await s.Operacion("PrestamoEntregado",4);async Task<DataRow?> Fila()=>(await s.Call("usp_Iv_Consultar",new(){["Vista"]="Prestamos",["BodegaId"]=s.Bodega})).Tables[0].Rows.Cast<DataRow>().SingleOrDefault();
   Check(await Fila()==null,"Un borrador no es un préstamo pendiente");await s.Procesar(p);await s.Procesar(await s.Operacion("DevPrestamoEntregado",1,referencia:p));var r=await Fila();Check(r!=null&&(decimal)r["Pendiente"]==3&&(decimal)r["Valor"]==300,"Saldo pendiente incorrecto");
   await s.Procesar(await s.Operacion("DevPrestamoEntregado",3,referencia:p));Check(await Fila()==null,"El préstamo completo sigue pendiente");
  });
  // Un rechazo revierte la transacción del escenario: cada rechazo esperado va al final de su prueba.
  yield return ("Un préstamo con retornos no se revierte antes que ellos",async s=>{await s.Entrada(10,100);var p=await s.Operacion("PrestamoEntregado",4);await s.Procesar(p);await s.Procesar(await s.Operacion("DevPrestamoEntregado",4,referencia:p));await s.Error(()=>s.Procesar(p,"Revertir"));});
  yield return ("Revertir retorno y préstamo en orden restaura el saldo",async s=>{await s.Entrada(10,100);var p=await s.Operacion("PrestamoEntregado",4);await s.Procesar(p);var d=await s.Operacion("DevPrestamoEntregado",4,referencia:p);await s.Procesar(d);await s.Procesar(d,"Revertir");await s.Procesar(p,"Revertir");Check(await s.Cantidad()==10&&await s.Valor()==1000,"Reversión de préstamo incompleta");});
  yield return ("Rectificar un lote conserva cantidad y valor",async s=>
  {
   await s.Procesar(await s.Documento("Entrada",10,100,articulo:s.ArticuloLote,lote:"MAL",vence:Dia(200)));var r=await s.Operacion("RectificacionLote",4,articulo:s.ArticuloLote,lote:"MAL",vence:Dia(200),loteDestino:"bien",venceDestino:Dia(260));await s.Procesar(r);
   Check(await s.Lote("MAL")==6&&await s.Lote("BIEN")==4&&await s.Numero($"SELECT SUM(Valor) FROM dbo.IvSaldo WHERE ArticuloId={s.ArticuloLote}")==1000,"La rectificación alteró cantidad o valor");
   await s.Procesar(r,"Revertir");Check(await s.Lote("MAL")==10&&await s.Lote("BIEN")==0,"La reversión no restauró el lote");
  });
  yield return ("Rectificar solo el vencimiento conserva el lote",async s=>{await s.Procesar(await s.Documento("Entrada",3,100,articulo:s.ArticuloLote,lote:"V1",vence:Dia(20)));await s.Procesar(await s.Operacion("RectificacionLote",3,articulo:s.ArticuloLote,lote:"V1",vence:Dia(20),loteDestino:"V1",venceDestino:Dia(400)));Check(await s.Numero($"SELECT COUNT(*) FROM dbo.IvSaldo WHERE ArticuloId={s.ArticuloLote} AND Cantidad=3 AND Vence='{Dia(400):yyyyMMdd}'")==1,"Vencimiento no corregido");});
  yield return ("Rectificación sin cambios se rechaza",async s=>await s.Error(async()=>{await s.Operacion("RectificacionLote",1,articulo:s.ArticuloLote,lote:"A",vence:Dia(20),loteDestino:"A",venceDestino:Dia(20));}));
  yield return ("Rectificación sin lote correcto se rechaza",async s=>await s.Error(async()=>{await s.Operacion("RectificacionLote",1,articulo:s.ArticuloLote,lote:"A",vence:Dia(20),venceDestino:Dia(30));}));
  yield return ("Rectificación de un artículo sin lotes se rechaza",async s=>await s.Error(async()=>{await s.Operacion("RectificacionLote",1,loteDestino:"B");}));
  yield return ("Un lote vencido no se rehabilita por rectificación",async s=>{await s.Sql($"INSERT dbo.IvSaldo(BodegaId,ArticuloId,Lote,Vence,Cantidad,Valor) VALUES({s.Bodega},{s.ArticuloLote},N'VENCIDO',DATEADD(day,-1,CONVERT(date,GETDATE())),5,500)");await s.Error(()=>s.ProcesarId(s.Operacion("RectificacionLote",5,articulo:s.ArticuloLote,lote:"VENCIDO",vence:Dia(-1),loteDestino:"NUEVO",venceDestino:Dia(100))));});
  yield return ("Los préstamos no cuentan como compra ni consumo",async s=>{await s.Entrada(10,100);await s.Procesar(await s.Operacion("PrestamoEntregado",4));var r=(await s.Call("usp_Iv_Analitica",new(){["Vista"]="Indicadores",["BodegaId"]=s.Bodega})).Tables[0].Rows[0];Check((decimal)r["Consumo"]==0&&(decimal)r["Compras"]==1000&&(decimal)r["Final"]==600,"El préstamo alteró los indicadores");});
 }
}
sealed partial class Escenario
{
 public Task<decimal> Lote(string lote)=>Numero($"SELECT ISNULL(SUM(Cantidad),0) FROM dbo.IvSaldo WHERE ArticuloId={ArticuloLote} AND Lote=N'{lote}'");
 public async Task<int> Operacion(string tipo,decimal cantidad,decimal costo=0,int? articulo=null,string? lote=null,DateOnly? vence=null,int? referencia=null,string? loteDestino=null,DateOnly? venceDestino=null,int? proveedor=null)
 {
  var tercero=proveedor==0||tipo=="RectificacionLote"?null:(int?)Proveedor;int? linea=referencia==null?null:await DocLinea(referencia.Value);
  var datos=JsonSerializer.Serialize(new{Tipo=tipo,BodegaId=Bodega,ProveedorId=tercero,ReferenciaId=referencia,Fecha=DateOnly.FromDateTime(DateTime.Today),Referencia="Soporte sintético",Observacion="Prueba transaccional"});
  var items=JsonSerializer.Serialize(new[]{new{ArticuloId=articulo??Articulo,Lote=lote,Vence=vence,Cantidad=cantidad,Costo=costo,ReferenciaDetalleId=linea,LoteDestino=loteDestino,VenceDestino=venceDestino}});
  return (int)(await Call("usp_Iv_GuardarDocumento",new(){["Datos"]=datos,["Items"]=items,["Solicitud"]=Guid.NewGuid()})).Tables[0].Rows[0]["Id"];
 }
}
