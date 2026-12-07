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
public class ImportacionColaboradoresService(SigavSeguridadContext db,TalentoHumanoService th,ExcelThService excel)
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
 public async Task<ImportacionColaboradoresVista> PrevisualizarNomina()
 {
  var filas=new List<FilaColaborador>();var connection=db.Database.GetDbConnection();var abrir=connection.State!=System.Data.ConnectionState.Open;
  try
  {
   if(abrir)await db.Database.OpenConnectionAsync();
   await using var command=connection.CreateCommand();command.CommandTimeout=60;
   command.CommandText="""
    WITH ContratosElegidos AS (
      SELECT e.id,e.tipo_identificacion,e.identificacion,e.primer_nombre,e.segundo_nombre,e.primer_apellido,e.segundo_apellido,e.fecha_nacimiento,e.email,e.telefono,e.celular,e.direccion_de_residencia,c.fecha_inicio_contrato,c.deshabilitar,
        ROW_NUMBER() OVER(PARTITION BY e.id ORDER BY c.fecha_inicio_contrato DESC,c.id DESC) AS fila
      FROM sisma_nomina..empleado e
      INNER JOIN sisma_nomina..contratos c ON c.id_empleado=e.id
      WHERE c.deshabilitar IN(1,0)
    )
    SELECT tipo_identificacion,identificacion,primer_nombre,segundo_nombre,primer_apellido,segundo_apellido,fecha_nacimiento,fecha_inicio_contrato,email,COALESCE(NULLIF(LTRIM(RTRIM(telefono)),''),NULLIF(LTRIM(RTRIM(celular)),'')),direccion_de_residencia,deshabilitar
    FROM ContratosElegidos WHERE fila=1 ORDER BY primer_apellido,primer_nombre,identificacion;
    """;
   await using var reader=await command.ExecuteReaderAsync();var row=0;
   while(await reader.ReadAsync())
   {
    row++;string V(int i)=>reader.IsDBNull(i)?"":Convert.ToString(reader.GetValue(i),CultureInfo.InvariantCulture)??"";
    string nombre=string.Join(" ",new[]{V(2),V(3)}.Where(x=>x.Length>0));string apellido=string.Join(" ",new[]{V(4),V(5)}.Where(x=>x.Length>0));
    var campos=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){["TIPOIDENTIFICACION"]=V(0)=="3"?"CC":"",["NUMEROIDENTIFICACION"]=V(1).Trim(),["NOMBRES"]=nombre,["APELLIDOS"]=apellido,["FECHANACIMIENTO"]=reader.IsDBNull(6)?"":Convert.ToDateTime(reader.GetValue(6),CultureInfo.InvariantCulture).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),["FECHAINGRESO"]=reader.IsDBNull(7)?"":Convert.ToDateTime(reader.GetValue(7),CultureInfo.InvariantCulture).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),["CODIGOCARGO"]="",["CODIGOSEDE"]="",["CODIGODEPENDENCIA"]="",["EMAIL"]=V(8),["TELEFONO"]=V(9),["DIRECCION"]=V(10),["ACTIVO"]=V(11)=="0"?"SI":"NO",["VINCULARCUENTA"]="NO"};
    filas.Add(new(){Fila=row,Campos=campos});
   }
  }
  catch(Exception ex) when(ex is not OperationCanceledException){throw new ReglaThException("No se pudo consultar SISMA Nómina. Verifica que la base sisma_nomina esté disponible y que el usuario de base tenga permiso de lectura.");}
  finally{if(abrir)await db.Database.CloseConnectionAsync();}
  if(filas.Count is <1 or >1000)throw new ReglaThException($"La consulta de nómina devolvió {filas.Count} personas. La importación admite de 1 a 1000 por lote.");
  await Validar(filas);
  var json=JsonSerializer.Serialize(filas);var hash=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(json)));
  if(await db.ThImportaciones.AnyAsync(i=>i.Confirmada&&i.Sha256==hash))throw new ReglaThException("Esta consulta de nómina ya fue importada sin cambios.");
  var lote=new ThImportacion{Tipo="Colaboradores",UsuarioId=th.UsuarioId,Sha256=hash,NombreArchivo="SISMA Nómina · "+RelojTh.Hoy.ToString("yyyy-MM-dd"),Fecha=RelojTh.Ahora,Filas=filas.Count,DatosJson=json};
  db.ThImportaciones.Add(lote);await db.SaveChangesAsync();return new(){Lote=lote,Filas=filas};
 }
 public async Task<ImportacionColaboradoresVista> Obtener(Guid id)
 {
  var lote=await db.ThImportaciones.AsNoTracking().SingleOrDefaultAsync(i=>i.Id==id&&i.Tipo=="Colaboradores"&&i.UsuarioId==th.UsuarioId)??throw new ReglaThException("No se encontró tu importación de colaboradores.");
  return new(){Lote=lote,Filas=JsonSerializer.Deserialize<List<FilaColaborador>>(lote.DatosJson)??[]};
 }
 public async Task Confirmar(Guid id)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var lote=await db.ThImportaciones.SingleOrDefaultAsync(i=>i.Id==id&&i.Tipo=="Colaboradores"&&i.UsuarioId==th.UsuarioId)??throw new ReglaThException("No se encontró tu importación de colaboradores.");
  if(lote.Confirmada||lote.Fecha<RelojTh.Ahora.AddMinutes(-15))throw new ReglaThException("La vista previa expiró o el lote ya fue importado. Carga nuevamente el archivo.");
  if(await db.ThImportaciones.AnyAsync(i=>i.Confirmada&&i.Sha256==lote.Sha256))throw new ReglaThException("Este archivo ya fue importado.");
  var filas=JsonSerializer.Deserialize<List<FilaColaborador>>(lote.DatosJson)??[];
  if(filas.Count is <1 or >1000||filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Corrige todos los errores y vuelve a cargar el archivo.");
  await Validar(filas);if(filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Los datos cambiaron desde la vista previa. Vuelve a cargar el archivo para revisar los conflictos.");
  db.ThEmpleados.AddRange(filas.Select(f=>f.Datos));lote.Confirmada=true;await db.SaveChangesAsync();await tx.CommitAsync();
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
