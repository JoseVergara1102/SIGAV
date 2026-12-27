using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;
public class ImportacionColaboradoresService(SigavSeguridadContext db,TalentoHumanoService th,ExcelThService excel,OrigenNominaService nomina)
{
 public static readonly string[] Columnas=["TipoIdentificacion","NumeroIdentificacion","Nombres","Apellidos","FechaNacimiento","FechaIngreso","Email","Telefono","Direccion","Activo"];
 private static readonly string[] Encabezados=Columnas.Select(RelojTh.Normalizar).ToArray();
 private static bool Fecha(string texto,out DateOnly fecha)
 {
  var ok=DateTime.TryParseExact(texto,["yyyy-MM-dd","dd/MM/yyyy","yyyy-MM-dd HH:mm"],CultureInfo.InvariantCulture,DateTimeStyles.None,out var valor);fecha=ok?DateOnly.FromDateTime(valor):default;return ok&&fecha.Year>=1900&&fecha.Year<=2100;
 }
 private static bool Booleano(string texto,bool predeterminado,out bool valor)
 {
  texto=RelojTh.Normalizar(texto);valor=texto.Length==0?predeterminado:texto is "SI" or "1" or "TRUE" or "ACTIVO";
  return texto.Length==0||texto is "SI" or "NO" or "1" or "0" or "TRUE" or "FALSE" or "ACTIVO" or "INACTIVO";
 }
 public async Task<ImportacionColaboradoresVista> Previsualizar(IFormFile archivo)
 {
  if(!Path.GetExtension(archivo.FileName).Equals(".xlsx",StringComparison.OrdinalIgnoreCase))throw new ReglaThException("Usa la plantilla .xlsx, sin macros.");
  var bytes=await ArchivoThService.LeerLimitado(archivo,5*1024*1024);var hash=Convert.ToHexString(SHA256.HashData(bytes));
  if(await db.ThImportaciones.AnyAsync(i=>i.Sha256==hash&&i.Confirmada))throw new ReglaThException("Este archivo ya fue importado.");
  var filas=excel.Leer(bytes,Encabezados).Select(r=>new FilaColaborador{Fila=r.Fila,Campos=r.Valores}).ToList();
  await Validar(filas);
  var nombre=Path.GetFileName(archivo.FileName.Replace('\\','/'));if(nombre.Length>180)nombre=nombre[..180];
  var lote=new ThImportacion{Tipo="Colaboradores",UsuarioId=th.UsuarioId,Sha256=hash,NombreArchivo=nombre,Fecha=RelojTh.Ahora,Filas=filas.Count,DatosJson=JsonSerializer.Serialize(filas)};
  db.ThImportaciones.Add(lote);await db.SaveChangesAsync();return new(){Lote=lote,Filas=filas};
 }
 private async Task Validar(List<FilaColaborador> filas)
 {
  var tipos=await db.TiposIdentificacion.AsNoTracking().Where(t=>t.estado).ToListAsync();
  var dependencia=await db.Dependencias.AsNoTracking().SingleOrDefaultAsync(d=>d.Activa&&d.Sede.Activa&&d.Nombre.Trim().ToUpper()=="TALENTO HUMANO")??throw new ReglaThException("No existe una dependencia activa llamada TALENTO HUMANO con sede activa.");
  var documentos=filas.Select(f=>f.Campos.GetValueOrDefault("NUMEROIDENTIFICACION","").Trim()).Distinct().ToList();
  var existentes=await db.ThEmpleados.AsNoTracking().Where(e=>documentos.Contains(e.NumeroIdentificacion)).Select(e=>new{e.TipoIdentificacionId,e.NumeroIdentificacion,e.UsuarioId}).ToListAsync();
  foreach(var f in filas)
  {
   f.Errores.Clear();string D(string columna)=>f.Campos.GetValueOrDefault(columna,"").Trim();
   var e=new ThEmpleado{NumeroIdentificacion=D("NUMEROIDENTIFICACION"),Nombres=D("NOMBRES"),Apellidos=D("APELLIDOS"),Email=D("EMAIL").Length==0?null:D("EMAIL"),Telefono=D("TELEFONO"),Direccion=D("DIRECCION"),DependenciaId=dependencia.Id,CargoId=null,UsuarioId=null,FechaRegistro=RelojTh.Ahora};f.Datos=e;
   var tipo=tipos.SingleOrDefault(t=>t.codigo.Equals(D("TIPOIDENTIFICACION"),StringComparison.OrdinalIgnoreCase));
   if(tipo==null)f.Errores.Add("El tipo de identificación no existe o está inactivo.");else e.TipoIdentificacionId=tipo.idTipoIdentificacion;
   if(!Fecha(D("FECHAINGRESO"),out var ingreso))f.Errores.Add("Fecha de ingreso inválida. Usa yyyy-MM-dd.");e.FechaIngreso=ingreso;
   if(D("FECHANACIMIENTO").Length>0){if(!Fecha(D("FECHANACIMIENTO"),out var nacimiento))f.Errores.Add("Fecha de nacimiento inválida. Usa yyyy-MM-dd.");else{e.FechaNacimiento=nacimiento;if(nacimiento>RelojTh.Hoy||nacimiento>ingreso)f.Errores.Add("El nacimiento no puede ser futuro ni posterior al ingreso.");}}
   if(!Booleano(D("ACTIVO"),true,out var activo))f.Errores.Add("Activo debe ser SI o NO.");e.Activo=activo;
   if(existentes.Any(p=>p.TipoIdentificacionId==e.TipoIdentificacionId&&p.NumeroIdentificacion.Equals(e.NumeroIdentificacion,StringComparison.OrdinalIgnoreCase)))f.Errores.Add("Ya existe un colaborador con esa identificación. La importación no sobrescribe fichas.");
   var validaciones=new List<ValidationResult>();Validator.TryValidateObject(e,new ValidationContext(e),validaciones,true);
   foreach(var error in validaciones)f.Errores.Add("Formato o longitud inválidos en: "+string.Join(", ",error.MemberNames.Select(n=>n switch{"TipoIdentificacionId"=>"TipoIdentificacion","CargoId"=>"CodigoCargo",_=>n}))+".");
  }
  foreach(var repetidos in filas.GroupBy(f=>f.Datos.TipoIdentificacionId+"|"+f.Datos.NumeroIdentificacion.ToUpperInvariant()).Where(g=>g.Count()>1))foreach(var f in repetidos)f.Errores.Add("Identificación repetida dentro del archivo.");
 }
 public async Task<(List<FilaColaborador> Filas,int Consultados,int Omitidos)> ConsultarNuevosNomina(bool incluirInactivos=false)
 {
  var origen=await nomina.Leer(incluirInactivos);
  var existentes=(await db.ThEmpleados.AsNoTracking().Select(e=>e.NumeroIdentificacion).ToListAsync()).Select(d=>d.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
  var filas=origen.Where(f=>!existentes.Contains(f.Campos.GetValueOrDefault("NUMEROIDENTIFICACION","").Trim())).ToList();
  if(filas.Count>1000)throw new ReglaThException("Hay más de 1000 colaboradores nuevos. Revisa el alcance antes de preparar el lote.");
  if(filas.Count>0)await Validar(filas);
  foreach(var f in filas)if(f.Campos.GetValueOrDefault("ESTADOCONTRATO") is not ("0" or "1" or "3"))f.Errores.Add("Revisa el estado del contrato en nómina antes de importar esta persona.");
  return(filas,origen.Count,origen.Count-filas.Count);
 }
 public async Task<ImportacionColaboradoresVista> PrevisualizarNomina(bool incluirInactivos=false)
 {
  var consulta=await ConsultarNuevosNomina(incluirInactivos);var filas=consulta.Filas;
  if(filas.Count==0)throw new ReglaThException($"No hay colaboradores nuevos en la selección. Se omitieron {consulta.Omitidos} personas que ya existen en SIGAV.");
  var json=JsonSerializer.Serialize(filas);var hash=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(json)));
  if(await db.ThImportaciones.AnyAsync(i=>i.Confirmada&&i.Sha256==hash))throw new ReglaThException("Esta consulta de nómina ya fue importada sin cambios.");
  var lote=new ThImportacion{Tipo="Colaboradores",UsuarioId=th.UsuarioId,Sha256=hash,NombreArchivo="Nómina externa · "+RelojTh.Hoy.ToString("yyyy-MM-dd"),Fecha=RelojTh.Ahora,Filas=filas.Count,DatosJson=json};
  db.ThImportaciones.Add(lote);await db.SaveChangesAsync();return new(){Lote=lote,Filas=filas,Consultados=consulta.Consultados,Omitidos=consulta.Omitidos};
 }
 public async Task<ImportacionColaboradoresVista> Obtener(Guid id)
 {
  var lote=await db.ThImportaciones.AsNoTracking().SingleOrDefaultAsync(i=>i.Id==id&&i.Tipo=="Colaboradores"&&i.UsuarioId==th.UsuarioId)??throw new ReglaThException("No se encontró tu importación de colaboradores.");
  return new(){Lote=lote,Filas=JsonSerializer.Deserialize<List<FilaColaborador>>(lote.DatosJson)??[]};
 }
 public async Task Confirmar(Guid id,IReadOnlyCollection<int>? seleccion=null)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  var lote=await db.ThImportaciones.SingleOrDefaultAsync(i=>i.Id==id&&i.Tipo=="Colaboradores"&&i.UsuarioId==th.UsuarioId)??throw new ReglaThException("No se encontró tu importación de colaboradores.");
  if(lote.Confirmada||lote.Fecha<RelojTh.Ahora.AddMinutes(-15))throw new ReglaThException("La vista previa expiró o el lote ya fue importado. Carga nuevamente el archivo.");
  if(await db.ThImportaciones.AnyAsync(i=>i.Confirmada&&i.Sha256==lote.Sha256))throw new ReglaThException("Este archivo ya fue importado.");
  var filas=JsonSerializer.Deserialize<List<FilaColaborador>>(lote.DatosJson)??[];
  if(filas.Count>0&&filas.All(f=>f.Campos.GetValueOrDefault("ORIGEN")=="NOMINA_EXTERNA"))
  {
   if(seleccion==null||seleccion.Count==0||seleccion.Count>1000||seleccion.Any(n=>!filas.Any(f=>f.Fila==n)))throw new ReglaThException("Selecciona las filas válidas que deseas incorporar.");
   filas=filas.Where(f=>seleccion.Contains(f.Fila)).ToList();
   if(filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("La selección incluye filas con errores. Corrígelas antes de importar.");
   var documentos=await db.ThEmpleados.AsNoTracking().Select(e=>e.NumeroIdentificacion).ToListAsync();var actuales=documentos.Select(d=>d.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
   filas=filas.Where(f=>!actuales.Contains(f.Campos.GetValueOrDefault("NUMEROIDENTIFICACION","").Trim())).ToList();
   if(filas.Count==0){lote.Confirmada=true;await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();return;}
  }
  if(filas.Count is <1 or >1000||filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Corrige todos los errores y vuelve a cargar el archivo.");
  await Validar(filas);if(filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Los datos cambiaron desde la vista previa. Vuelve a cargar el archivo para revisar los conflictos.");
  db.ThEmpleados.AddRange(filas.Select(f=>f.Datos));lote.Confirmada=true;await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task<byte[]> Plantilla()
 {
  var r=await th.Reporte("Plantilla de carga masiva de colaboradores","Completa Datos desde la fila 9. La dependencia Talento Humano se asigna automáticamente. Cargo y cuenta del portal se gestionan después. Máximo 1000 filas.");r.Columnas=Columnas.ToList();
  var libro=await excel.Crear(r,true,true);using var salida=new MemoryStream();salida.Write(libro);salida.Position=0;
  using(var zip=new ZipArchive(salida,ZipArchiveMode.Update,true))
  {
   var catalogos=new List<List<string>>();
   foreach(var t in await db.TiposIdentificacion.AsNoTracking().Where(t=>t.estado).OrderBy(t=>t.codigo).ToListAsync())catalogos.Add([t.codigo,t.nombre]);
   AgregarHoja(zip,2,"Catalogos",["Código","Tipo de identificación"],catalogos);
   List<List<string>> instrucciones=[
    ["Datos","Completa la primera hoja desde la fila 9 y conserva los encabezados. Máximo 1000 filas por archivo."],
    ["Campos obligatorios","TipoIdentificacion, NumeroIdentificacion, Nombres, Apellidos y FechaIngreso."],
    ["Identificación","Escribe el documento como texto para conservar ceros iniciales. Consulta la hoja Tipos de identificación."],
    ["Fechas","Usa yyyy-MM-dd. FechaNacimiento es opcional y no puede ser futura ni posterior al ingreso."],
    ["Dependencia","El sistema asigna automáticamente la dependencia activa Talento Humano."],
    ["Cargo y firma","No se solicitan en la plantilla. Se agregan manualmente desde la ficha del colaborador."],
    ["Cuenta del portal","No se vinculan cuentas durante la importación. La cuenta se asocia después desde la ficha del colaborador."],
    ["Activo","Escribe SI o NO. Si queda vacío, se registra como activo."],
    ["Validación","No se sobrescriben colaboradores existentes. Corrige documentos repetidos o formatos inválidos antes de confirmar."],
    ["Confirmación","La vista previa no inserta colaboradores. Al confirmar, se revisan los datos otra vez y se guarda el lote completo o ninguno."],
    ["Formato","Solo .xlsx sin macros ni fórmulas, hasta 5 MB. Pega los datos como valores."]];
   AgregarHoja(zip,3,"Instrucciones",["Tema","Instrucción"],instrucciones);
  }
  return salida.ToArray();
 }
 private static void AgregarHoja(ZipArchive zip,int numero,string nombre,List<string> columnas,List<List<string>> filas)
 {
  XNamespace s="http://schemas.openxmlformats.org/spreadsheetml/2006/main",r="http://schemas.openxmlformats.org/officeDocument/2006/relationships",p="http://schemas.openxmlformats.org/package/2006/relationships",ct="http://schemas.openxmlformats.org/package/2006/content-types";
  void Guardar(string archivo,XDocument xml){zip.GetEntry(archivo)?.Delete();using var stream=zip.CreateEntry(archivo).Open();xml.Save(stream);}
  var workbook=ArchivoThService.XmlSeguro(zip.GetEntry("xl/workbook.xml")!);workbook.Root!.Element(s+"sheets")!.Add(new XElement(s+"sheet",new XAttribute("name",nombre),new XAttribute("sheetId",numero),new XAttribute(r+"id","rIdExtra"+numero)));Guardar("xl/workbook.xml",workbook);
  var relaciones=ArchivoThService.XmlSeguro(zip.GetEntry("xl/_rels/workbook.xml.rels")!);relaciones.Root!.Add(new XElement(p+"Relationship",new XAttribute("Id","rIdExtra"+numero),new XAttribute("Type",r.NamespaceName+"/worksheet"),new XAttribute("Target","worksheets/sheet"+numero+".xml")));Guardar("xl/_rels/workbook.xml.rels",relaciones);
  var tipos=ArchivoThService.XmlSeguro(zip.GetEntry("[Content_Types].xml")!);tipos.Root!.Add(new XElement(ct+"Override",new XAttribute("PartName","/xl/worksheets/sheet"+numero+".xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));Guardar("[Content_Types].xml",tipos);
  var datos=new XElement(s+"sheetData");var todas=new[]{columnas}.Concat(filas).ToList();
  for(var i=0;i<todas.Count;i++)datos.Add(new XElement(s+"row",new XAttribute("r",i+1),todas[i].Select((texto,j)=>new XElement(s+"c",new XAttribute("r",((char)('A'+j)).ToString()+(i+1)),new XAttribute("s",i==0?2:5),new XAttribute("t","inlineStr"),new XElement(s+"is",new XElement(s+"t",texto))))));
  Guardar("xl/worksheets/sheet"+numero+".xml",new XDocument(new XElement(s+"worksheet",new XElement(s+"cols",Enumerable.Range(1,columnas.Count).Select(i=>new XElement(s+"col",new XAttribute("min",i),new XAttribute("max",i),new XAttribute("width",nombre=="Instrucciones"&&i==2?100:30),new XAttribute("customWidth",1)))),datos)));
 }
}
