using System.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Contabilidad.Models;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Contabilidad;

namespace Sigav.Areas.Contabilidad.Controllers;

[Area("Contabilidad")]
[RequestFormLimits(ValueLengthLimit=8_000_000,ValueCountLimit=5000)]
public abstract class ContabilidadController(ContabilidadService service,ILogger logger):Controller
{
 protected ContabilidadService S=>service;
 protected async Task<bool> Intentar(Func<Task> accion)
 {
  try{await accion();return true;}
  catch(ReglaContabilidadException ex){ModelState.AddModelError("",ex.Message);}
  catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"No se pudo completar una operación de Contabilidad.");ModelState.AddModelError("","No fue posible completar la operación. Consulta el registro antes de volver a intentarlo.");}
  return false;
 }
 protected void Mensaje(string t)=>TempData["Mensaje"]=t;
 protected void ErrorAccion()=>TempData["Error"]=string.Join(" ",ModelState.Values.SelectMany(v=>v.Errors).Select(e=>e.ErrorMessage));
 protected async Task<ListaCn> Lista(string vista,string titulo,string seccion,string descripcion,string? tipo=null,string? q=null,string? estado=null,int pagina=1,DateOnly? desde=null,DateOnly? hasta=null,int? terceroId=null,bool opciones=false)
 {
  if(q?.Length>150)q=q[..150];pagina=Math.Max(1,pagina);
  return new(){Titulo=titulo,Seccion=seccion,Descripcion=descripcion,Tipo=tipo,Q=q,Estado=estado,Pagina=pagina,Desde=desde,Hasta=hasta,TerceroId=terceroId,TerceroTexto=await Texto("BuscarTercero",terceroId),Datos=await S.Consultar(vista,tipo,q:q,estado:estado,pagina:pagina,desde:desde,hasta:hasta,terceroId:terceroId),Opciones=opciones?await S.Consultar("Opciones"):null};
 }
 protected async Task<string?> Texto(string vista,int? id){if(id is not >0)return null;var t=(await S.Consultar(vista,id:id)).Tables[0];return t.Rows.Count==0?null:t.Rows[0].S("Codigo")+" · "+t.Rows[0].S("Nombre");}
 protected Dictionary<string,string?> Datos()=>Request.Form.Where(k=>k.Key is not("__RequestVerificationToken" or "Id" or "Version" or "tipo")).ToDictionary(k=>k.Key,k=>k.Value.Count>0?k.Value[0]:null);
 protected static IEnumerable<OpcionCn> Op(DataTable t,Func<DataRow,bool>? f=null)=>t.Rows.Cast<DataRow>().Where(f??(_=>true)).Select(r=>new OpcionCn(r.S("Id"),r.S("Codigo")+" · "+r.S("Nombre")));
 protected static IEnumerable<OpcionCn> Op((string,string)[] v)=>v.Select(x=>new OpcionCn(x.Item1,x.Item2));
 protected static string Valor(DataRow r,string c)=>!r.Table.Columns.Contains(c)||r[c]==DBNull.Value?"":r[c] switch{decimal d=>d.ToString("0.########",CultureInfo.InvariantCulture),DateTime f=>f.ToString("yyyy-MM-dd"),bool b=>b?"true":"false",var x=>Convert.ToString(x,CultureInfo.InvariantCulture)??""};
 // Completa los campos con el registro guardado o, si hubo un error, con lo que se envió.
 protected async Task<IActionResult> Formulario(FormularioCn f,DataRow? fila)
 {
  foreach(var c in f.Campos)
  {
   if(Request.HasFormContentType)c.Valor=Request.Form[c.Nombre].FirstOrDefault();else if(fila!=null)c.Valor=Valor(fila,c.Nombre);
   if(c.Tipo is "cuenta" or "tercero"&&int.TryParse(c.Valor,out var id))c.Texto=await Texto(c.Tipo=="cuenta"?"BuscarCuenta":"BuscarTercero",id);
  }
  if(fila!=null&&f.Version==null)f.Version=fila.Version();
  return View("~/Areas/Contabilidad/Views/Shared/Formulario.cshtml",f);
 }
 protected FileContentResult Csv(DataTable t,string nombre)
 {
  static string E(string v)=>(v.Length>0&&"=+-@\t".Contains(v[0])&&!decimal.TryParse(v,NumberStyles.Any,Cn.Es,out _)?"'"+v:v).Replace("\"","\"\"");
  var cols=t.Columns.Cast<DataColumn>().Where(c=>c.ColumnName[0]!='_').ToList();var sb=new StringBuilder().AppendLine(string.Join(";",cols.Select(c=>$"\"{E(c.ColumnName)}\"")));
  foreach(DataRow r in t.Rows)sb.AppendLine(string.Join(";",cols.Select(c=>$"\"{E(r[c] is decimal d?d.ToString("0.00##",Cn.Es):Cn.Celda(r,c))}\"")));
  return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),"text/csv; charset=utf-8",nombre+"-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".csv");
 }
}

[Modulo("con.panel")]
public class PanelController(ContabilidadService s,ILogger<PanelController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index()=>View(await S.Consultar("Panel"));
 [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Buscar(string clase,string? q,string? tipo,bool todas=false)
 {
  var vista=clase switch{"cuenta"=>"BuscarCuenta","tercero"=>"BuscarTercero","auxiliar"=>"BuscarAuxiliar",_=>null};if(vista==null||!ModelState.IsValid||q?.Length>150)return BadRequest();
  var t=(await S.Consultar(vista,tipo,q:q,estado:todas?"todas":null)).Tables[0];return Json(t.Rows.Cast<DataRow>().Select(r=>t.Columns.Cast<DataColumn>().ToDictionary(c=>c.ColumnName,c=>r[c]==DBNull.Value?null:r[c])),new JsonSerializerOptions());
 }
}

[Modulo("con.cuentas")]
public class CuentasController(ContabilidadService s,ILogger<CuentasController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,int pagina=1)=>View(await Lista("Cuentas","Plan de cuentas","MAESTROS","Estructura de cuentas, uso y datos que exige cada una al registrar.",tipo,q,estado,pagina));
 [HttpGet]public async Task<IActionResult> Exportar(string? q=null,string? tipo=null,string? estado=null)=>Csv((await S.Consultar("Cuentas",tipo,q:q,estado:estado,exportar:true)).Tables[0],"plan-de-cuentas");
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Editor(0,null);
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var t=(await S.Consultar("Cuentas",id:id)).Tables[0];return t.Rows.Count==0?NotFound():await Editor(id,t.Rows[0]);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(string? version)=>Guardar(0,null);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(int id,string? version)=>Guardar(id,version);
 private async Task<IActionResult> Guardar(int id,string? version){if(await Intentar(async()=>await S.Maestro("Cuenta",id,version,Datos()))){Mensaje("Cuenta guardada.");return RedirectToAction(nameof(Index),new{q=Request.Form["Codigo"].ToString()});}return await Editor(id,null,version);}
 private Task<IActionResult> Editor(int id,DataRow? r,string? version=null)=>Formulario(new(){Id=id,Version=version,Titulo=id>0?"Editar cuenta":"Nueva cuenta",Seccion="PLAN DE CUENTAS",Descripcion="La cuenta superior se determina por el código. Las cuentas por cobrar y por pagar exigen documento; las de resultados, centro de costo; impuestos y retenciones, base y tasa.",Volver=Url.Action("Index")!,Campos=[
  new("Codigo","Código"){Requerido=true,Max=20,SoloLectura=id>0},new("Nombre","Nombre"){Requerido=true,Ancho=true},
  new("Detalle","Recibe movimientos","si"),new("TipoCuenta","Uso","lista"){Opciones=Op(Cn.TiposCuenta),Requerido=true},new("Naturaleza","Naturaleza","lista"){Opciones=[new("","Según la clase"),new("D","Débito"),new("C","Crédito")]},
  new("Tasa","Tasa % sugerida","numero"),new("BloqueadaHasta","Bloqueada hasta","fecha"){Ayuda="No admite registros con fecha igual o anterior."},new("ExigeCentro","Exige centro de costo","si"){Valor="false"},new("ExigeAuxiliar","Exige auxiliar","si"){Valor="false"},new("Activo","Activa","si")]},r);
}

[Modulo("con.terceros")]
public class TercerosController(ContabilidadService s,ILogger<TercerosController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,int pagina=1)=>View(await Lista("Terceros","Terceros","MAESTROS","Clientes, proveedores y demás personas o entidades con registros contables.",tipo,q,estado,pagina));
 [HttpGet]public async Task<IActionResult> Exportar(string? q=null,string? tipo=null,string? estado=null)=>Csv((await S.Consultar("Terceros",tipo,q:q,estado:estado,exportar:true)).Tables[0],"terceros");
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Editor(0,null);
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var t=(await S.Consultar("Terceros",id:id)).Tables[0];return t.Rows.Count==0?NotFound():await Editor(id,t.Rows[0]);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(string? version)=>Guardar(0,null);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(int id,string? version)=>Guardar(id,version);
 private async Task<IActionResult> Guardar(int id,string? version){if(await Intentar(async()=>await S.Maestro("Tercero",id,version,Datos()))){Mensaje("Tercero guardado.");return RedirectToAction(nameof(Index),new{q=Request.Form["Identificacion"].ToString()});}return await Editor(id,null,version);}
 private Task<IActionResult> Editor(int id,DataRow? r,string? version=null)=>Formulario(new(){Id=id,Version=version,Titulo=id>0?"Editar tercero":"Nuevo tercero",Seccion="TERCEROS",Descripcion="El dígito de verificación del NIT se calcula al guardar.",Volver=Url.Action("Index")!,Campos=[
  new("TipoIdentificacion","Tipo de identificación","lista"){Requerido=true,Opciones=[new("NIT","NIT"),new("CC","Cédula de ciudadanía"),new("CE","Cédula de extranjería"),new("TI","Tarjeta de identidad"),new("RC","Registro civil"),new("PA","Pasaporte"),new("OTRO","Otro")]},new("Identificacion","Identificación"){Requerido=true,Max=50},new("Nombre","Nombre o razón social"){Requerido=true,Ancho=true},
  new("Correo","Correo"){Max=150},new("Telefono","Teléfono"){Max=60},new("Direccion","Dirección"),new("Ciudad","Ciudad"){Max=100},new("DiasCredito","Días de crédito","numero"){Valor="30"},
  new("EsCliente","Es cliente","si"){Valor="false"},new("EsProveedor","Es proveedor","si"){Valor="false"},new("GranContribuyente","Gran contribuyente","si"){Valor="false"},new("Autorretenedor","Autorretenedor de renta","si"){Valor="false",Ayuda="No se le practica retención en la fuente."},new("Activo","Activo","si")]},r);
}

[Modulo("con.catalogos")]
public class CatalogosController(ContabilidadService s,ILogger<CatalogosController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string tipo="TipoDocumento",string? q=null,string? estado=null,int pagina=1)=>!Cn.Catalogos.TryGetValue(tipo,out var titulo)?NotFound():View(await Lista("Catalogo",titulo,"MAESTROS","Datos de referencia para registrar y presentar la contabilidad.",tipo,q,estado,pagina));
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(string tipo="TipoDocumento")=>!Cn.Catalogos.ContainsKey(tipo)||tipo=="Parametro"?NotFound():await Editor(tipo,0,null);
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id,string tipo){if(!Cn.Catalogos.ContainsKey(tipo)||tipo=="Parametro")return NotFound();var t=(await S.Consultar("Catalogo",tipo,id)).Tables[0];return t.Rows.Count==0?NotFound():await Editor(tipo,id,t.Rows[0]);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(string tipo,string? version)=>Guardar(tipo,0,null);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(int id,string tipo,string? version)=>Guardar(tipo,id,version);
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Parametro(string clave,string? valor){if(await Intentar(async()=>await S.Maestro("Parametro",0,null,new{Clave=clave,Valor=valor})))Mensaje("Parámetro actualizado.");else ErrorAccion();return RedirectToAction(nameof(Index),new{tipo="Parametro"});}
 private async Task<IActionResult> Guardar(string tipo,int id,string? version){if(!Cn.Catalogos.ContainsKey(tipo)||tipo=="Parametro")return BadRequest();if(await Intentar(async()=>await S.Maestro(tipo,id,version,Datos()))){Mensaje("Registro guardado.");return RedirectToAction(nameof(Index),new{tipo});}return await Editor(tipo,id,null,version);}
 private async Task<IActionResult> Editor(string tipo,int id,DataRow? r,string? version=null)
 {
  var o=await S.Consultar("Opciones");List<CampoCn> c=[new("Codigo","Código"){Requerido=true,Max=20},new("Nombre","Nombre"){Requerido=true,Max=150,Ancho=true}];
  switch(tipo)
  {
   case "Centro":var grupos=(await S.Consultar("Catalogo","Centro",exportar:true)).Tables[0].Rows.Cast<DataRow>().Where(x=>x.S("Configuración")=="Grupo"&&x.I("_Id")!=id).Select(x=>new OpcionCn(x.S("_Id"),x.S("Código")+" · "+x.S("Nombre")));c.AddRange([new("Detalle","Recibe movimientos","si"),new("PadreId","Grupo superior","lista"){Opciones=grupos.Prepend(new("","Sin grupo"))}]);break;
   case "TipoDocumento":c.AddRange([new("Clase","Clase","lista"){Requerido=true,Opciones=Op(Cn.Clases)},new("ReversionId","Se reversa con","lista"){Opciones=Op(o.Tables[1]).Prepend(new("","El mismo tipo"))},new("Manual","Admite registro manual","si")]);break;
   case "CuentaBancaria":c.AddRange([new("TipoBanco","Tipo","lista"){Requerido=true,Opciones=[new("Banco","Banco"),new("Caja","Caja general"),new("CajaMenor","Caja menor")]},new("Numero","Número de cuenta"){Max=50},new("CuentaId","Cuenta contable","cuenta"){Requerido=true},new("ConciliaDesde","Concilia desde","lista"){Opciones=o.Tables[4].Rows.Cast<DataRow>().Select(x=>new OpcionCn(x.S("Id"),Cn.Mes(x.I("Id")))),Ayuda="Lo anterior se da por conciliado."}]);break;
   case "Concepto":c.AddRange([new("CuentaId","Cuenta de gasto, costo o activo","cuenta"){Requerido=true},new("CuentaPagarId","Cuenta por pagar","cuenta"){Filtro="PorPagar",Ayuda="Vacía: usa la predeterminada."},new("IvaTasa","IVA %","numero"),new("CuentaIvaId","Cuenta de IVA descontable","cuenta"){Ayuda="Vacía: el IVA se suma al costo o gasto."},
     new("RetencionTasa","Retención en la fuente %","numero"),new("RetencionBase","Base mínima de retención","numero"),new("CuentaRetencionId","Cuenta de retención","cuenta"){Filtro="Retencion"},new("IcaTasa","Retención de ICA %","numero"){Ayuda="En porcentaje: 7 por mil se escribe 0,7."},new("IcaBase","Base mínima de ICA","numero"),new("CuentaIcaId","Cuenta de ICA","cuenta"){Filtro="Retencion"}]);break;
  }
  c.Add(new("Activo","Activo","si"));
  return await Formulario(new(){Id=id,Version=version,Tipo=tipo,Titulo=(id>0?"Editar: ":"Nuevo registro: ")+Cn.Catalogos[tipo].ToLower(Cn.Es),Seccion="CATÁLOGOS",Volver=Url.Action("Index",new{tipo})!,Campos=c},r);
 }
}

[Modulo("con.comprobantes")]
public class ComprobantesController(ContabilidadService s,ILogger<ComprobantesController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null,int? terceroId=null,int pagina=1){if(string.IsNullOrEmpty(q)&&desde==null&&hasta==null&&estado==null&&terceroId==null&&!Request.Query.ContainsKey("q")){var p=(await S.Consultar("Panel")).Tables[0].Rows[0].I("Periodo");if(p>0)desde=new DateOnly(p/100,p%100,1);}return View(await Lista("Documentos","Comprobantes","OPERACIÓN","Busca por número (01-1234), tercero o descripción. Los borradores no afectan los saldos.",tipo,q,estado,pagina,desde,hasta,terceroId,true));}
 [HttpGet]public async Task<IActionResult> Exportar(string? q=null,string? tipo=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null,int? terceroId=null)=>Csv((await S.Consultar("Documentos",tipo,q:q,estado:estado,desde:desde,hasta:hasta,terceroId:terceroId,exportar:true)).Tables[0],"comprobantes");
 [HttpGet]public async Task<IActionResult> Detalle(int id,bool imprimir=false){var ds=await S.Consultar("Documento",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();ViewData["Imprimir"]=imprimir;return View(ds);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Editor(new());
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {
  var ds=await S.Consultar("Documento",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();var r=ds.Tables[0].Rows[0];if(r.S("Estado")!="Borrador")return RedirectToAction(nameof(Detalle),new{id});
  var lineas=ds.Tables[1].Rows.Cast<DataRow>().Select(x=>new Dictionary<string,string>{["CuentaId"]=Valor(x,"CuentaId"),["CuentaTexto"]=x.S("Cuenta")+" · "+x.S("CuentaNombre"),["TerceroId"]=Valor(x,"TerceroId"),["TerceroTexto"]=x.S("Tercero")+" · "+x.S("TerceroNombre"),["CentroId"]=Valor(x,"CentroId"),["AuxiliarId"]=Valor(x,"AuxiliarId"),["AuxiliarTexto"]=x.S("Auxiliar"),["Debito"]=Valor(x,"Debito"),["Credito"]=Valor(x,"Credito"),["Detalle"]=x.S("Detalle"),["DocRef"]=x.S("DocRef"),["FechaRef"]=Valor(x,"FechaRef"),["Vence"]=Valor(x,"Vence"),["Base"]=Valor(x,"Base"),["Tasa"]=Valor(x,"Tasa"),["MedioPago"]=x.S("MedioPago"),["RefPago"]=x.S("RefPago")});
  return await Editor(new(){Id=id,Version=r.Version(),TipoId=r.I("TipoId"),Fecha=DateOnly.FromDateTime(Convert.ToDateTime(r["Fecha"])),TerceroId=r.I("TerceroId"),Detalle=r.S("Detalle"),Lineas=JsonSerializer.Serialize(lineas)});
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(ComprobanteCn x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(ComprobanteCn x)=>Guardar(x);
 private async Task<IActionResult> Guardar(ComprobanteCn x){if(ModelState.IsValid&&await Intentar(async()=>x.Id=await S.Documento(x.Id,x.Version,x.Solicitud,new{x.TipoId,Fecha=x.Fecha.ToString("yyyy-MM-dd"),x.TerceroId,x.Detalle},x.Lineas??"[]"))){Mensaje("Borrador guardado. Revísalo y contabilízalo cuando esté completo.");return RedirectToAction(nameof(Detalle),new{id=x.Id});}return await Editor(x);}
 private async Task<IActionResult> Editor(ComprobanteCn x){x.Opciones=await S.Consultar("Opciones");x.TerceroTexto=await Texto("BuscarTercero",x.TerceroId);return View("Editor",x);}
 private async Task<IActionResult> Procesar(int id,string? version,string accion,string ok,DateOnly? fecha=null,string? motivo=null){var n=id;if(await Intentar(async()=>n=await S.Procesar(id,version,accion,fecha,motivo)))Mensaje(ok);else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id=n});}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Contabilizar(int id,string? version)=>Procesar(id,version,"Contabilizar","Comprobante contabilizado.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Descartar(int id,string? version,string? motivo)=>Procesar(id,version,"Descartar","Borrador descartado.",null,motivo);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Reversar(int id,string? version,DateOnly? fecha,string? motivo)=>Procesar(id,version,"Reversar","Reversión contabilizada. El comprobante original se conserva.",fecha,motivo);
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Copiar(int id,string? version)=>Procesar(id,version,"Copiar","Copia creada como borrador con fecha de hoy.");
}

[Modulo("con.tesoreria")]
public class TesoreriaController(ContabilidadService s,ILogger<TesoreriaController> l):ContabilidadController(s,l)
{
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Index(string clase="Recaudo",int terceroId=0)=>Editor(new(){Clase=clase=="Pago"?"Pago":"Recaudo",TerceroId=terceroId});
 [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Abiertos(int terceroId,string clase,string? q){if(!ModelState.IsValid||terceroId<=0||q?.Length>150||clase is not "Pago" and not "Recaudo")return BadRequest();var t=(await S.Consultar("Abiertos",clase=="Pago"?"PorPagar":"PorCobrar",terceroId:terceroId,q:q)).Tables[0];return Json(t.Rows.Cast<DataRow>().Select(r=>new{CuentaId=r.I("CuentaId"),Cuenta=r.S("Cuenta"),DocRef=r.S("DocRef"),Fecha=r.Fecha("Fecha"),Vence=r.Fecha("Vence"),Saldo=r.D("Saldo")}),new JsonSerializerOptions());}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Index(TesoreriaCn x)
 {int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.Tesoreria(x.Solicitud,new{x.Clase,Fecha=x.Fecha.ToString("yyyy-MM-dd"),x.TerceroId,x.CuentaBancariaId,x.MedioPago,x.RefPago,Detalle=string.IsNullOrWhiteSpace(x.Detalle)?(x.Clase=="Pago"?"Pago a proveedor":"Recaudo de cartera"):x.Detalle,Anticipo=string.IsNullOrWhiteSpace(x.Anticipo)?"0":x.Anticipo},x.Cruces,x.Otros))){Mensaje("Borrador preparado. Revisa las cuentas y contabilízalo.");return RedirectToAction("Detalle","Comprobantes",new{id});}return await Editor(x);}
 private async Task<IActionResult> Editor(TesoreriaCn x){x.Opciones=await S.Consultar("Opciones");x.TerceroTexto=await Texto("BuscarTercero",x.TerceroId);return View("Index",x);}
}

[Modulo("con.causacion")]
public class CausacionController(ContabilidadService s,ILogger<CausacionController> l):ContabilidadController(s,l)
{
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Index()=>Editor(new());
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Index(CausacionCn x)
 {int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.Causar(x.Solicitud,new{Fecha=x.Fecha.ToString("yyyy-MM-dd"),x.TerceroId,x.Factura,FechaFactura=x.FechaFactura?.ToString("yyyy-MM-dd"),Vence=x.Vence?.ToString("yyyy-MM-dd"),x.Detalle},x.Items))){Mensaje("Causación preparada con impuestos y retenciones. Revísala y contabilízala.");return RedirectToAction("Detalle","Comprobantes",new{id});}return await Editor(x);}
 private async Task<IActionResult> Editor(CausacionCn x){x.Opciones=await S.Consultar("Opciones");x.TerceroTexto=await Texto("BuscarTercero",x.TerceroId);return View("Index",x);}
}

[Modulo("con.periodos")]
public class PeriodosController(ContabilidadService s,ILogger<PeriodosController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(int? anio=null)=>View(await S.Consultar("Periodos",id:anio));
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Preparar(int anio)=>Hacer("PrepararAnio",anio,null,null,"Año preparado con sus doce periodos.",anio);
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Cerrar(int periodo,string? version,string? motivo)=>Hacer("Cerrar",periodo,version,motivo,"Periodo cerrado.",periodo/100);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Reabrir(int periodo,string? version,string? motivo)=>Hacer("Reabrir",periodo,version,motivo,"Periodo reabierto.",periodo/100);
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> CerrarAnio(int anio,string? motivo)=>Hacer("CerrarAnio",anio,null,motivo,"Cierre anual contabilizado.",anio);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> ReabrirAnio(int anio,string? motivo)=>Hacer("ReabrirAnio",anio,null,motivo,"Cierre anual reversado.",anio);
 private async Task<IActionResult> Hacer(string accion,int periodo,string? version,string? motivo,string ok,int anio){if(await Intentar(async()=>await S.Periodo(accion,periodo,version,motivo)))Mensaje(ok);else ErrorAccion();return RedirectToAction(nameof(Index),new{anio});}
}

[Modulo("con.diferidos")]
public class DiferidosController(ContabilidadService s,ILogger<DiferidosController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,int pagina=1)=>View(await Lista("Diferidos","Diferidos","OPERACIÓN","Gastos pagados e ingresos recibidos por anticipado, con su plan de amortización.",null,q,estado,pagina,opciones:true));
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Consultar("Diferido",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(ds);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Editor();
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(string? version){var id=0;if(await Intentar(async()=>id=await S.Diferido("Registrar",0,null,Datos()))){Mensaje("Diferido registrado con su plan de cuotas.");return RedirectToAction(nameof(Detalle),new{id});}return await Editor();}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Amortizar(int periodo){var id=0;if(await Intentar(async()=>id=await S.Diferido("Amortizar",0,null,new{Periodo=periodo}))){Mensaje("Amortización preparada como borrador.");return RedirectToAction("Detalle","Comprobantes",new{id});}ErrorAccion();return RedirectToAction(nameof(Index));}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Anular(int id,string? version,string? motivo){if(await Intentar(async()=>await S.Diferido("Anular",id,version,new{Motivo=motivo})))Mensaje("Diferido anulado. Lo ya amortizado se conserva.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
 private async Task<IActionResult> Editor(){var o=await S.Consultar("Opciones");return await Formulario(new(){Titulo="Nuevo diferido",Seccion="DIFERIDOS",Descripcion="El valor debe estar ya registrado en la cuenta del diferido. Aquí se define cómo se lleva a resultados.",Volver=Url.Action("Index")!,Campos=[new("Nombre","Descripción"){Requerido=true,Max=200,Ancho=true},new("TerceroId","Tercero","tercero"){Requerido=true},new("CuentaDiferidoId","Cuenta del diferido","cuenta"){Requerido=true,Filtro="Diferido"},new("CuentaResultadoId","Cuenta de resultados","cuenta"){Requerido=true},new("CentroId","Centro de costo","lista"){Opciones=Op(o.Tables[0]).Prepend(new("","Sin centro"))},new("DocRef","Documento"){Max=50},new("Valor","Valor","numero"){Requerido=true},new("Cuotas","Cuotas mensuales","numero"){Requerido=true},new("Inicio","Primer mes","lista"){Requerido=true,Opciones=o.Tables[4].Rows.Cast<DataRow>().Where(x=>x.S("Estado")=="Abierto").Select(x=>new OpcionCn(x.S("Id"),Cn.Mes(x.I("Id"))))}]},null);}
}

[Modulo("con.bancos")]
public class BancosController(ContabilidadService s,ILogger<BancosController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,int pagina=1)=>View(await Lista("Conciliaciones","Conciliación bancaria","TESORERÍA","Compara el extracto con los libros y explica cada diferencia.",null,q,null,pagina,opciones:true));
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Consultar("Conciliacion",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(ds);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Crear(int cuentaBancariaId,int periodo,string? saldoExtracto){var id=0;if(await Intentar(async()=>id=(await S.Conciliar("Crear",0,null,JsonSerializer.Serialize(new{CuentaBancariaId=cuentaBancariaId,Periodo=periodo,SaldoExtracto=saldoExtracto}))).Tables[0].Rows[0].I("Id"))){Mensaje("Conciliación creada. Pega el extracto para empezar.");return RedirectToAction(nameof(Detalle),new{id});}ErrorAccion();return RedirectToAction(nameof(Index));}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Extracto(int id,string? version,string? datos)=>Hacer("Extracto",id,version,datos,"movimiento(s) de extracto cargados.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Automatico(int id,string? version)=>Hacer("Automatico",id,version,null,"cruce(s) automáticos.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Cruzar(int id,string? version,string? datos)=>Hacer("Cruzar",id,version,datos,"partida(s) cruzadas.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Liberar(int id,string? version,string? grupo,bool todo)=>Hacer("Liberar",id,version,JsonSerializer.Serialize(new{Grupo=grupo,Todo=todo?"true":"false"}),"partida(s) liberadas.");
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Cerrar(int id,string? version)=>Hacer("Cerrar",id,version,null,"");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Reabrir(int id,string? version,string? motivo)=>Hacer("Reabrir",id,version,JsonSerializer.Serialize(new{Motivo=motivo}),"");
 private async Task<IActionResult> Hacer(string accion,int id,string? version,string? datos,string ok){DataSet? r=null;if(await Intentar(async()=>r=await S.Conciliar(accion,id,version,string.IsNullOrWhiteSpace(datos)?"{}":datos)))Mensaje(ok==""?(accion=="Cerrar"?"Conciliación cerrada sin diferencias.":"Conciliación reabierta."):r!.Tables[0].Rows[0].I("Afectados")+" "+ok);else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
}

public abstract class InformesController(ContabilidadService s,ILogger l):ContabilidadController(s,l)
{
 protected async Task<InformeCn> Consulta(string reporte,string titulo,string seccion,string descripcion,FiltroCn f,bool exportar=false)
 {
  var periodos=(await S.Consultar("Opciones")).Tables[4].Rows.Cast<DataRow>().Select(r=>r.I("Id")).ToList();
  var ultimo=f.Hasta??(await S.Consultar("Panel")).Tables[0].Rows[0].I("Periodo");if(ultimo==0)ultimo=DateTime.Today.Year*100+DateTime.Today.Month;
  if(!Cn.PeriodoValido(ultimo)){ModelState.AddModelError("Hasta","Selecciona un periodo válido entre 2000 y 2099.");ultimo=periodos.FirstOrDefault(Cn.PeriodoValido,DateTime.Today.Year*100+DateTime.Today.Month);}
  var desde=f.Desde??(reporte is "Resultados" or "Patrimonio" or "Centros" or "Retenciones" or "Exogena" or "Certificado"?ultimo/100*100+1:ultimo);if(reporte is "Situacion" or "Cartera" or "CarteraDetalle"&&f.Desde==null)desde=ultimo;
  if(!Cn.PeriodoValido(desde)){ModelState.AddModelError("Desde","Selecciona un periodo inicial válido.");desde=ultimo;}
  var x=new InformeCn{Reporte=reporte,Titulo=titulo,Seccion=seccion,Descripcion=descripcion,PDesde=desde,PHasta=ultimo,CuentaId=f.CuentaId,TerceroId=f.TerceroId,CentroId=f.CentroId,Nivel=Math.Clamp(f.Nivel??(reporte is "Situacion" or "Resultados"?3:4),1,30),Tipo=f.Tipo,Q=f.Q,Pagina=Math.Max(1,f.Pagina),Tamano=100,Periodos=periodos,Imprimir=f.Imprimir,Opciones=await S.Consultar("Opciones"),CuentaTexto=await Texto("BuscarCuenta",f.CuentaId),TerceroTexto=await Texto("BuscarTercero",f.TerceroId)};
  // El auxiliar necesita una cuenta o un tercero: al abrirlo se piden, sin mostrar un error.
  if(reporte=="Auxiliar"&&f.CuentaId is null&&f.TerceroId is null&&!exportar){x.Datos.Tables.Add(new DataTable());return x;}
  if(!await Intentar(async()=>x.Datos=await S.Reporte(reporte,desde,ultimo,f.CuentaId,f.TerceroId,f.CentroId,x.Nivel,f.Tipo,f.Q,x.Pagina,exportar||f.Imprimir)))x.Datos=new();
  return x;
 }
 protected async Task<IActionResult> Mostrar(string reporte,string titulo,string seccion,string descripcion,FiltroCn f)=>View("~/Areas/Contabilidad/Views/Shared/Informe.cshtml",await Consulta(reporte,titulo,seccion,descripcion,f));
 protected async Task<IActionResult> Archivo(string reporte,FiltroCn f){var x=await Consulta(reporte,"","","",f,true);if(!ModelState.IsValid){ErrorAccion();return RedirectToAction("Index");}return Csv(x.Filas,reporte.ToLowerInvariant()+"-"+x.PDesde+"-"+x.PHasta);}
}
public class FiltroCn{public int? Desde{get;set;}public int? Hasta{get;set;}public int? CuentaId{get;set;}public int? TerceroId{get;set;}public int? CentroId{get;set;}public int? Nivel{get;set;}public string? Tipo{get;set;}public string? Q{get;set;}public int Pagina{get;set;}=1;public bool Imprimir{get;set;}}

[Modulo("con.reportes")]
public class ReportesController(ContabilidadService s,ILogger<ReportesController> l):InformesController(s,l)
{
 public static readonly Dictionary<string,(string Titulo,string Descripcion)> Informes=new(){["Balance"]=("Balance de prueba","Saldo anterior, movimientos y saldo final por cuenta, con detalle opcional por tercero."),["Auxiliar"]=("Libro auxiliar","Cada movimiento de una cuenta o un tercero, con su saldo acumulado."),["Diario"]=("Libro diario","Todos los movimientos de un mes en orden cronológico."),["Mayor"]=("Libro mayor","Débitos y créditos mensuales por cuenta mayor."),["Situacion"]=("Situación financiera","Activo, pasivo y patrimonio frente al mismo mes del año anterior."),["Resultados"]=("Estado de resultados","Ingresos, costos y gastos frente al mismo periodo del año anterior."),["Centros"]=("Resultados por centro de costo","Ingresos, costos, gastos y resultado de cada centro."),["Patrimonio"]=("Cambios en el patrimonio","Saldo inicial, aumentos, disminuciones y saldo final.")};
 [HttpGet]public IActionResult Index()=>View();
 [HttpGet]public async Task<IActionResult> Ver(string id,FiltroCn f)=>!Informes.TryGetValue(id,out var r)?NotFound():await Mostrar(id,r.Titulo,"INFORMES",r.Descripcion,f);
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string id,FiltroCn f)=>!Informes.ContainsKey(id)?NotFound():await Archivo(id,f);
}
[Modulo("con.cartera")]
public class CarteraController(ContabilidadService s,ILogger<CarteraController> l):InformesController(s,l)
{
 [HttpGet]public Task<IActionResult> Index(FiltroCn f){f.Tipo=f.Tipo=="PorPagar"?"PorPagar":"PorCobrar";return Mostrar(f.TerceroId>0?"CarteraDetalle":"Cartera",f.TerceroId>0?"Estado de cuenta":f.Tipo=="PorPagar"?"Cuentas por pagar":"Cuentas por cobrar","CARTERA",f.TerceroId>0?"Documentos con saldo del tercero al corte.":"Saldo por edades de vencimiento al corte seleccionado.",f);}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public Task<IActionResult> Exportar(FiltroCn f,bool detalle=false)=>Archivo(detalle||f.TerceroId>0?"CarteraDetalle":"Cartera",f);
}
[Modulo("con.impuestos")]
public class ImpuestosController(ContabilidadService s,ILogger<ImpuestosController> l):InformesController(s,l)
{
 [HttpGet]public Task<IActionResult> Index(FiltroCn f)=>Mostrar("Retenciones","Retenciones practicadas","IMPUESTOS","Base y valor retenido por concepto y tercero. Las reversiones descuentan la base.",f);
 [HttpGet]public async Task<IActionResult> Certificado(FiltroCn f){f.Imprimir=true;var x=await Consulta("Certificado","Certificado de retenciones","IMPUESTOS","",f);if(!ModelState.IsValid){ErrorAccion();return RedirectToAction(nameof(Index));}return View(x);}
 [HttpGet]public async Task<IActionResult> Exogena(string? q=null,string? tipo=null,int pagina=1)=>View(await Lista("Exogena","Información exógena","IMPUESTOS","Asocia cuentas a los conceptos de cada formato y genera el consolidado por tercero para revisión.",tipo,q,null,pagina));
 [HttpGet]public Task<IActionResult> Consolidado(FiltroCn f)=>Mostrar("Exogena","Consolidado de exógena","IMPUESTOS","Valores por formato, concepto y tercero según las cuentas asociadas. No reemplaza la validación contra la resolución vigente.",f);
 [HttpGet,Permiso(AccionPermiso.Exportar)]public Task<IActionResult> Exportar(string id,FiltroCn f)=>Archivo(id=="Exogena"?"Exogena":"Retenciones",f);
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Asociar(int id){var t=(await S.Consultar("Exogena",id:id)).Tables[0];return t.Rows.Count==0?NotFound():await Editor(id,t.Rows[0]);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Asociar(int id,string? version){if(await Intentar(async()=>await S.Maestro("Exogena",id,version,Datos()))){Mensaje("Cuenta asociada.");return RedirectToAction(nameof(Exogena),new{tipo=Request.Form["Formato"].ToString()});}return await Editor(id,null,version);}
 private Task<IActionResult> Editor(int id,DataRow? r,string? version=null)=>Formulario(new(){Id=id,Version=version,Titulo="Asociar cuenta a exógena",Seccion="EXÓGENA",Descripcion="Puedes usar una cuenta de grupo para incluir todas sus subcuentas.",Volver=Url.Action("Exogena")!,Campos=[new("Formato","Formato"){Requerido=true,Max=10,SoloLectura=true},new("Concepto","Concepto"){Requerido=true,Max=10,SoloLectura=true},new("Nombre","Descripción"){Requerido=true,Ancho=true},new("CuentaId","Cuenta","cuenta"){Requerido=true,Filtro="Todas"},new("Columna","Columna del formato"){Requerido=true,Max=60},new("Medida","Valor que se toma","lista"){Opciones=[new("Neto","Movimiento neto del año"),new("Debito","Débitos"),new("Credito","Créditos"),new("Saldo","Saldo final")]},new("Activo","Activo","si")]},r);
}

[Modulo("con.integracion")]
public partial class IntegracionController(ContabilidadService s,ILogger<IntegracionController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,int pagina=1)=>View(await Lista("Hechos","Integración contable","INTEGRACIÓN","Hechos económicos que entregan los demás módulos. Cada uno se contabiliza una sola vez.",tipo,q,estado,pagina));
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Consultar("Hecho",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();if(ds.Tables[0].Rows[0].S("Estado") is "Pendiente" or "Error"){var sim=await S.ProcesarHechos("Simular",id,null,null);foreach(DataTable t in sim.Tables){var c=t.Copy();c.TableName="s"+ds.Tables.Count;ds.Tables.Add(c);}}return View(ds);}
 [HttpGet]public async Task<IActionResult> Reglas()=>View(await Lista("Reglas","Reglas de contabilización","INTEGRACIÓN","Documento y cuentas que usa cada hecho. Sin cuenta configurada, el hecho queda en error y no se inventa un asiento."));
 [HttpGet]public async Task<IActionResult> Regla(int id){var ds=await S.Consultar("Regla",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();ViewData["Opciones"]=await S.Consultar("Opciones");return View(ds);}
 [HttpGet]public async Task<IActionResult> Carga()=>View(await S.Consultar("Cargas"));
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Regla(int id,string? version){if(await Intentar(async()=>await S.Maestro("Regla",id,version,Datos())))Mensaje("Regla actualizada.");else ErrorAccion();return RedirectToAction(nameof(Regla),new{id});}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Cuenta(int id,int reglaId,string? version){if(await Intentar(async()=>await S.Maestro("ReglaCuenta",id,version,Datos())))Mensaje("Cuenta de la regla guardada.");else ErrorAccion();return RedirectToAction(nameof(Regla),new{id=reglaId});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Traer(string origen){DataSet? r=null;if(await Intentar(async()=>r=await S.TraerHechos(origen)))Mensaje(r!.Tables[0].Rows[0].I("Afectados")+" hecho(s) nuevos recibidos.");else ErrorAccion();return RedirectToAction(nameof(Index));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Recibir(string? paquete){DataSet? r=null;if(await Intentar(async()=>r=await S.RecibirHechos(paquete??"")))Mensaje(r!.Tables[0].Rows[0].I("Afectados")+" hecho(s) recibidos.");else ErrorAccion();return RedirectToAction(nameof(Index));}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Contabilizar(int id=0,string? origen=null){DataSet? r=null;if(await Intentar(async()=>r=await S.ProcesarHechos("Contabilizar",id,origen,null))){var x=r!.Tables[0].Rows[0];if(x.I("Errores")>0)TempData["Error"]=$"{x.I("Errores")} hecho(s) quedaron con error. Revisa su observación.";if(x.I("Afectados")>0||x.I("Errores")==0)Mensaje(x.I("Afectados")+" hecho(s) procesados.");}else ErrorAccion();return id>0?RedirectToAction(nameof(Detalle),new{id}):RedirectToAction(nameof(Index));}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Omitir(int id,string? motivo){if(await Intentar(async()=>await S.ProcesarHechos("Omitir",id,null,motivo)))Mensaje("Hecho omitido.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
}

[Modulo("con.auditoria")]
public class AuditoriaController(ContabilidadService s,ILogger<AuditoriaController> l):ContabilidadController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)=>View(await Lista("Auditoria","Auditoría contable","CONTROL","Quién hizo cada operación, cuándo y por qué.",null,q,null,pagina,desde,hasta));
}
[Modulo("con.guia")]
public class GuiaController(ContabilidadService s,ILogger<GuiaController> l):ContabilidadController(s,l){[HttpGet]public IActionResult Index()=>View();}
