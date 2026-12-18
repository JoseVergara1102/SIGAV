using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
public partial class EscenarioAf
{
 public async Task BajasAccesorios()
 {
  var sql=await File.ReadAllTextAsync(Path.Combine(Root,"Database","ActualizarBajasAccesorios.sql"));
  await Db.Database.ExecuteSqlRawAsync(sql);await Db.Database.ExecuteSqlRawAsync(sql);
  await Preparar();await Equipos();
  await Db.AfEquipos.Where(e=>e.Id==E1).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.ManejaTeclado,true).SetProperty(e=>e.ManejaMouse,true).SetProperty(e=>e.MonitorMarca,"Monitor prueba").SetProperty(e=>e.MonitorSerie,"MON-"+Tag));
  var c=new AfComponente{EquipoId=E1,Tipo="Parlante",Descripcion=Prefix+" Accesorio",Serie="ACC-"+Tag};Db.Add(c);await Db.SaveChangesAsync();
  var equipo=await Eq(E1);
  var licencia=new AfLicencia{Producto=Prefix,Referencia=Prefix,Cupos=1};Db.Add(licencia);await Db.SaveChangesAsync();
  var instalacion=new AfInstalacion{EquipoId=E1,LicenciaId=licencia.Id};Db.Add(instalacion);await Db.SaveChangesAsync();
  var token=Input(await Get("/ActivoFijo/Bajas/Registrar"),"__RequestVerificationToken");
  Task<System.Net.Http.HttpResponseMessage> Enviar(string ruta,Dictionary<string,string> datos){datos["__RequestVerificationToken"]=token;return A.PostAsync(ruta,new System.Net.Http.FormUrlEncodedContent(datos));}
  Dictionary<string,string> Datos(string elemento,int equipoId,int? componente=null)=>new(){["EquipoId"]=equipoId.ToString(),["Elemento"]=elemento,["ComponenteId"]=componente?.ToString()??"",["Motivo"]="Daño irreparable de prueba",["ConceptoTecnico"]="Accesorio no reparable",["Disposicion"]="Gestor RAEE",["SaneamientoDatos"]="No contiene almacenamiento",["ValorRecuperacion"]="0"};
  async Task<AfBaja> Solicitar(string elemento,int? componente=null)
  {
   var respuesta=await Enviar("/ActivoFijo/Bajas/Registrar",Datos(elemento,E1,componente));
   if(respuesta.StatusCode!=System.Net.HttpStatusCode.Redirect){var html=System.Net.WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());throw new Exception(string.Join("\n",System.Text.RegularExpressions.Regex.Matches(html,@"<(?:li|div)[^>]*(?:validation|alert)[^>]*>[\s\S]*?</(?:li|div)>|<li>[^<]+</li>").Select(m=>m.Value)));}
   await Redirect(respuesta,"Solicitud de baja: "+elemento);
   var tipo=Enum.Parse<ElementoBajaAf>(elemento);
   return await Db.AfBajas.AsNoTracking().SingleAsync(b=>b.EquipoId==E1&&b.Elemento==tipo&&b.Estado==EstadoBajaAf.Pendiente);
  }
  async Task Resolver(AfBaja b,bool aprobar=true)=>await Redirect(await Enviar("/ActivoFijo/Bajas/Resolver",new(){["id"]=b.Id.ToString(),["version"]=V(b.Version),["aprobar"]=aprobar.ToString(),["observacion"]="Decisión de prueba"}),"Decisión registrada");
  foreach(var tipo in new[]{"Teclado","Teclado","Mouse","Monitor","Componente"})
  {
   var datos=Datos(tipo,0);datos["EquipoId"]="";datos["DetalleElemento"]=Prefix+" "+tipo+" suelto, sin serie, recepción "+Guid.NewGuid().ToString("N")[..5];
   await Redirect(await Enviar("/ActivoFijo/Bajas/Registrar",datos),"Registra "+tipo+" sin crearlo ni asociarlo a un equipo");
   var suelto=await Db.AfBajas.AsNoTracking().SingleAsync(b=>b.DetalleElemento==datos["DetalleElemento"]&&b.SolicitanteId==Usr);
   Check(suelto.EquipoId==null,"Accesorio independiente sin equipo ficticio");await Resolver(suelto);
   Check(await Db.AfBajas.AsNoTracking().AnyAsync(b=>b.Id==suelto.Id&&b.Estado==EstadoBajaAf.Aprobada),"Aprueba baja independiente");
   Check((await Get("/ActivoFijo/Bajas/Acta/"+suelto.Id)).Contains(datos["DetalleElemento"]),"Acta identifica accesorio independiente");
  }
  var form=await Get("/ActivoFijo/Bajas/Registrar?equipoId="+E1);Check(form.Contains("value=\"Monitor\"")&&form.Contains("value=\"Teclado\"")&&form.Contains("value=\"Mouse\"")&&form.Contains(c.Descripcion),"Formulario incluye accesorios y componentes");
  var teclado=await Solicitar("Teclado");
  Check((await Eq(E1)).ManejaTeclado,"Solicitar no retira el accesorio");
  Check((await Enviar("/ActivoFijo/Bajas/Registrar",Datos("Teclado",E1))).StatusCode==System.Net.HttpStatusCode.OK,"Rechaza solicitudes duplicadas");
  Check((await Enviar("/ActivoFijo/Bajas/Registrar",Datos("Equipo",E1))).StatusCode==System.Net.HttpStatusCode.OK,"Resuelve accesorios pendientes antes de solicitar baja completa");
  await Resolver(teclado);Check(!(await Eq(E1)).ManejaTeclado,"Aprobar retira solo el teclado");
  var mouse=await Solicitar("Mouse");await Resolver(mouse,false);Check((await Eq(E1)).ManejaMouse,"Rechazar conserva el mouse");
  mouse=await Solicitar("Mouse");await Resolver(mouse);Check(!(await Eq(E1)).ManejaMouse,"Aprobar retira el mouse");
  var monitor=await Solicitar("Monitor");
  await Db.AfEquipos.Where(e=>e.Id==E1).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.MonitorSerie,"REEMPLAZO-"+Tag));
  await Resolver(monitor);Check((await Eq(E1)).MonitorSerie=="REEMPLAZO-"+Tag&&await Db.AfBajas.AsNoTracking().AnyAsync(b=>b.Id==monitor.Id&&b.Estado==EstadoBajaAf.Pendiente),"No aprueba un monitor reemplazado después de la solicitud");
  await Resolver(monitor,false);monitor=await Solicitar("Monitor");await Resolver(monitor);
  Check((await Eq(E1)).MonitorSerie==null,"Aprobar limpia datos del monitor asociado");
  Check((await Get("/ActivoFijo/Bajas/Acta/"+monitor.Id)).Contains("REEMPLAZO-"+Tag),"Acta conserva identificación del monitor retirado");
  Check((await Enviar("/ActivoFijo/Bajas/Registrar",Datos("Componente",E2,c.Id))).StatusCode==System.Net.HttpStatusCode.OK,"No permite retirar un accesorio de otro equipo");
  var componente=await Solicitar("Componente",c.Id);await Resolver(componente);Db.ChangeTracker.Clear();
  Check(await Db.AfComponentes.AnyAsync(x=>x.Id==c.Id&&x.Retirado),"Retira otros accesorios registrados como componentes");
  var actual=await Eq(E1);Check(actual.Estado==equipo.Estado&&actual.ResponsableId==equipo.ResponsableId&&actual.UbicacionId==equipo.UbicacionId,"Equipo conserva estado, custodia y ubicación");
  Check(await Db.AfInstalaciones.AnyAsync(i=>i.Id==instalacion.Id&&!i.Retirada),"Baja de accesorio conserva licencias");
  Check((await Enviar("/ActivoFijo/Bajas/Registrar",Datos("Mouse",E1))).StatusCode==System.Net.HttpStatusCode.OK,"No permite dar de baja un accesorio ausente");
  var reporte=await Get("/ActivoFijo/Reportes/Imprimir?tipo=Bajas");Check(reporte.Contains("Identificación del accesorio")&&reporte.Contains("ACC-"+Tag),"Reporte de bajas identifica accesorios");
  var sinPermiso=await B.GetAsync("/ActivoFijo/Bajas/Registrar");Check(sinPermiso.StatusCode==System.Net.HttpStatusCode.Forbidden||sinPermiso.StatusCode==System.Net.HttpStatusCode.Redirect,"Baja de accesorios respeta permisos");
  var completa=await Solicitar("Equipo");await Resolver(completa);
  Check((await Eq(E1)).Estado==EstadoEquipo.Baja&&!await Db.AfInstalaciones.AnyAsync(i=>i.EquipoId==E1&&!i.Retirada),"La baja completa sigue retirando el equipo y liberando licencias");
 }
}
