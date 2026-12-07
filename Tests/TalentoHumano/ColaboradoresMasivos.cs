using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 public async Task ColaboradoresMasivos()
 {
  var respuesta=await Admin.GetAsync("/TalentoHumano/Empleados/Plantilla");Check(respuesta.StatusCode==HttpStatusCode.OK,"Plantilla Excel de colaboradores descargable");var plantilla=await respuesta.Content.ReadAsByteArrayAsync();
  using(var zip=new ZipArchive(new MemoryStream(plantilla)))
  {
   var libro=ArchivoThService.XmlSeguro(zip.GetEntry("xl/workbook.xml")!).ToString();
   Check(libro.Contains("Datos")&&libro.Contains("Catalogos")&&libro.Contains("Instrucciones"),"Plantilla incluye datos, códigos vigentes e instrucciones");
  }
  var codigoCargo=await Db.ThCargos.Where(c=>c.Id==CargoId).Select(c=>c.Codigo).SingleAsync();
  var codigoSede=await Db.Sedes.Where(s=>s.Id==SedeId).Select(s=>s.Codigo).SingleAsync();
  var codigoDependencia=await Db.Dependencias.Where(d=>d.Id==DependenciaId).Select(d=>d.Codigo).SingleAsync();
  string Documento(int n)=>"00"+Tag+"M"+n.ToString("000");
  string[] Fila(int n)=>["CC",Documento(n),"Masivo"+Tag,"Persona "+n.ToString("000"),"",Hoy.AddYears(-1).ToString("yyyy-MM-dd"),"","","","SI"];
  byte[] Libro(List<string[]> filas,bool formula=false)
  {
   using var ms=new MemoryStream();ms.Write(plantilla);ms.Position=0;
   using(var zip=new ZipArchive(ms,ZipArchiveMode.Update,true))
   {
    var entry=zip.GetEntry("xl/worksheets/sheet1.xml")!;var xml=ArchivoThService.XmlSeguro(entry);XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    var data=xml.Root!.Element(ns+"sheetData")!;data.Elements(ns+"row").Where(r=>(int?)r.Attribute("r")>=9).Remove();
    for(var i=0;i<filas.Count;i++)
    {
     var row=new XElement(ns+"row",new XAttribute("r",i+9));
     for(var j=0;j<filas[i].Length;j++){var cell=new XElement(ns+"c",new XAttribute("r",((char)('A'+j)).ToString()+(i+9)),new XAttribute("t","inlineStr"),new XElement(ns+"is",new XElement(ns+"t",filas[i][j])));if(formula&&j==2)cell.Add(new XElement(ns+"f","1+1"));row.Add(cell);}data.Add(row);
    }
    entry.Delete();using var stream=zip.CreateEntry("xl/worksheets/sheet1.xml").Open();xml.Save(stream);
   }
   return ms.ToArray();
  }
  async Task<(Guid Id,string Html)> Cargar(List<string[]> filas)
  {
   var r=await Upload(Admin,"/TalentoHumano/Empleados/Importar",new(),Libro(filas),"colaboradores.xlsx","archivo");Check(r.StatusCode==HttpStatusCode.Redirect,"Carga de colaboradores llega a revisión sin insertar fichas");
   var id=Guid.Parse(Regex.Match(r.Headers.Location!.ToString(),@"[a-f0-9-]{36}").Value);Importaciones.Add(id);return(id,await Html(await Admin.GetAsync(r.Headers.Location)));
  }
  var formulaRespuesta=await Upload(Admin,"/TalentoHumano/Empleados/Importar",new(),Libro([Fila(1)],true),"formula.xlsx","archivo");
  Check(formulaRespuesta.StatusCode==HttpStatusCode.OK&&(await Html(formulaRespuesta)).Contains("no admite fórmulas"),"Importación de colaboradores rechaza fórmulas");
  var duplicados=await Cargar([Fila(1),Fila(1)]);
  Check(duplicados.Html.Contains("Identificación repetida"),"Identificaciones repetidas dentro de la plantilla identificadas por fila");
  await Post(Admin,"/TalentoHumano/Empleados/ConfirmarImportacion",new(){["id"]=duplicados.Id.ToString()});
  Check(!await Db.ThEmpleados.AnyAsync(e=>e.Nombres=="Masivo"+Tag),"Lote con errores no crea fichas parcialmente");
  var existente=Fila(2);existente[1]=DocA;var prevExistente=await Cargar([existente]);
  Check(prevExistente.Html.Contains("Ya existe un colaborador"),"La carga masiva no sobrescribe colaboradores existentes");
  var invalida=Fila(3);invalida[6]="correo invalido";var prevInvalida=await Cargar([invalida]);
  Check(prevInvalida.Html.Contains("Email"),"Vista previa valida el correo de la plantilla actual");
  var documentoCuenta=Documento(0);
  var tipo=await Db.TiposIdentificacion.Where(t=>t.codigo=="CC").Select(t=>t.idTipoIdentificacion).SingleAsync();var rol=await Db.Roles.Where(r=>r.nombre=="Usuario").Select(r=>r.idRol).SingleAsync();
  await Post(Admin,"/Configuracion/Usuarios/Registrar",new(){["usuario"]=Prefix+"bulk",["nombre"]="Cuenta carga "+Tag,["numeroIdentificacion"]=Documento(0),["idTipoIdentificacion"]=tipo.ToString(),["idRol"]=rol.ToString(),["pass"]="123",["estado"]="true"});
  var usuario=await Db.Usuarios.Where(u=>u.usuario==Prefix+"bulk").Select(u=>u.idCliente).SingleAsync();
  var filas=Enumerable.Range(0,25).Select(Fila).ToList();var valido=await Cargar(filas);
  Check(!await Db.ThEmpleados.AnyAsync(e=>e.Nombres=="Masivo"+Tag),"La vista previa válida aún no inserta colaboradores");
  Check(valido.Html.Contains("Todas las filas están listas"),"Plantilla válida lista para confirmar");
  Check((await B.GetAsync("/TalentoHumano/Empleados/PreviaImportacion/"+valido.Id)).StatusCode!=HttpStatusCode.OK,"Portal sin permiso no puede consultar importaciones administrativas");
  await Post(Admin,"/TalentoHumano/Empleados/ConfirmarImportacion",new(){["id"]=valido.Id.ToString()});
  Check(await Db.ThEmpleados.CountAsync(e=>e.Nombres=="Masivo"+Tag)==25,"Carga masiva registra las 25 fichas en un solo lote");
  Check(await Db.ThEmpleados.AnyAsync(e=>e.NumeroIdentificacion==documentoCuenta&&e.UsuarioId==null&&e.CargoId==null&&e.DependenciaId!=null),"Importación conserva ceros y deja cargo y cuenta pendientes de gestión");
  await Post(Admin,"/TalentoHumano/Empleados/ConfirmarImportacion",new(){["id"]=valido.Id.ToString()});
  Check(await Db.ThEmpleados.CountAsync(e=>e.Nombres=="Masivo"+Tag)==25,"Repetir confirmación no duplica colaboradores");
  using var pagina1=JsonDocument.Parse(await Admin.GetStringAsync("/TalentoHumano/ColaboradoresBusqueda/Buscar?modulo=th.contratos&q=Masivo"+Tag));
  using var pagina2=JsonDocument.Parse(await Admin.GetStringAsync("/TalentoHumano/ColaboradoresBusqueda/Buscar?modulo=th.contratos&q=Masivo"+Tag+"&pagina=2"));
  Check(pagina1.RootElement.GetProperty("items").GetArrayLength()==15&&pagina1.RootElement.GetProperty("total").GetInt32()==25&&pagina2.RootElement.GetProperty("items").GetArrayLength()==10,"Buscador devuelve páginas de 15 colaboradores y conserva los 25 resultados");
  await Db.ThEmpleados.Where(e=>e.NumeroIdentificacion==documentoCuenta).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.UsuarioId,usuario));
  using var cuenta=JsonDocument.Parse(await Admin.GetStringAsync("/TalentoHumano/ColaboradoresBusqueda/Buscar?modulo=th.induccion&conCuenta=true&q=Masivo"+Tag));
  Check(cuenta.RootElement.GetProperty("total").GetInt32()==1,"Búsqueda de inducción filtra cuentas vinculadas activas");
  using var vacia=JsonDocument.Parse(await Admin.GetStringAsync("/TalentoHumano/ColaboradoresBusqueda/Buscar?modulo=th.contratos&q="));
  Check(vacia.RootElement.GetProperty("items").GetArrayLength()==15,"El buscador muestra 15 colaboradores iniciales sin texto de búsqueda");
  Check(Denied(await B.GetAsync("/TalentoHumano/ColaboradoresBusqueda/Buscar?modulo=th.contratos&q=Masivo"+Tag)),"Búsqueda de colaboradores protege permisos del módulo");
 }
}

