using System.Globalization;
namespace Sigav.Services.TalentoHumano;

/// <summary>Formato institucional. <c>Submodulos</c> son las pantallas, además de la propia, donde también se ofrece.</summary>
public record FormatoInstitucionalTh(string Id,string Codigo,string Nombre,string Grupo,string Modulo,bool Individual,CampoIntegralTh[] Campos,string Observacion="")
{
 public string[] Submodulos{get;init;}=[];
 /// <summary>Imagen que el formato necesita para diligenciarse, dentro de wwwroot.</summary>
 public string? Imagen{get;init;}
 public bool Reservado{get;init;}=Modulo is "th.sst" or "th.disciplinarios";
 /// <summary>Datos con los que se abre el formato nuevo.</summary>
 public Dictionary<string,string> Iniciales{get;init;}=[];
 /// <summary>Pantalla de Sistemas que maneja el mismo dato.</summary>
 public (string Controlador,string Accion)? Pantalla{get;init;}
 public string Version=>"Digital 2";
 /// <summary>Vista que reproduce la hoja original; se usa igual para diligenciar y para imprimir.</summary>
 public string? Hoja{get;init;}
 public string Papel{get;init;}="letter";public string Margen{get;init;}="0";
 /// <summary>Reducción con la que se imprime el original y con la que se ve al diligenciar.</summary>
 public decimal Escala{get;init;}=1;public decimal EscalaPantalla{get;init;}=1.35m;
 /// <summary>Campos que dan título al registro.</summary>
 public string[] Resumen{get;init;}=[];
 /// <summary>Datos del inventario que se copian al elegir un equipo: «dato:campo».</summary>
 public string RellenaEquipo{get;init;}="";
 /// <summary>Cuadrícula que se puede llenar con los equipos del inventario.</summary>
 public string FilasEquipo{get;init;}="";
 /// <summary>Dato del equipo que va en cada columna de esa cuadrícula, separados por coma; vacío si la columna no se llena.</summary>
 public string ColumnasEquipo{get;init;}="";
 /// <summary>Campos con los que firma quien genera el formato. En una devolución de equipos Sistemas recibe; en lo demás entrega, elabora o verifica.</summary>
 public (string Nombre,string Rol,string Telefono,string Documento)? Firma(IReadOnlyDictionary<string,string> datos)
 {
  if(Campos.FirstOrDefault(c=>c.Yo)?.Clave is not {} k)return null;
  if(Id=="acta-equipos"&&datos.GetValueOrDefault("movimiento")=="DEVOLUCIÓN")k="recibe";
  return (k,k+"-cargo",k+"-telefono",k+"-documento");
 }
 public bool DeSistemas=>Modulo.StartsWith("af.",StringComparison.Ordinal);
 public bool DeCalidad=>Modulo.StartsWith("cal.",StringComparison.Ordinal);
 /// <summary>Se diligencia eligiendo de las listas, las personas y los equipos de la base.</summary>
 public bool ConDatos=>DeSistemas||DeCalidad;
 /// <summary>Órdenes de compra: tienen su propia entrada en el menú de cada área.</summary>
 public bool DeCompras=>Modulo.EndsWith(".compras",StringComparison.Ordinal);
 /// <summary>Acción que muestra el catálogo del área.</summary>
 public string Catalogo=>NombreArea switch{"Sistemas"=>"Sistemas","Biomédica"=>"Biomedica","Calidad"=>"Calidad",_=>"Index"};
 public string NombreArea=>Modulo.StartsWith("af.biomedica.",StringComparison.Ordinal)?"Biomédica":Modulo.StartsWith("af.mantenimiento.",StringComparison.Ordinal)?"Mantenimiento":DeSistemas?"Sistemas":DeCalidad?"Calidad":"Talento Humano";
 /// <summary>Pantalla a la que se vuelve: los registros de la orden o el catálogo de formatos.</summary>
 public string? Volver(Microsoft.AspNetCore.Mvc.IUrlHelper url)=>DeCompras?Microsoft.AspNetCore.Mvc.UrlHelperExtensions.Action(url,"Index","GestionIntegral",new{area="TalentoHumano",proceso=Proceso.Codigo}):Microsoft.AspNetCore.Mvc.UrlHelperExtensions.Action(url,Catalogo,"Formatos",new{area="TalentoHumano"});
 public string Area=>DeSistemas?"ActivoFijo":DeCalidad?"Calidad":"TalentoHumano";
 public (string Controlador,string Accion)? Operativo=>Pantalla??Modulo switch{
  "th.candidatos"=>("Candidatos","Index"),"th.empleados"=>("Empleados","Index"),"th.induccion"=>("Induccion","Index"),"th.evaluaciones"=>("Evaluaciones","Index"),
  "th.vacaciones"=>("Vacaciones","Index"),"th.novedades"=>("Novedades","Index"),"th.turnos"=>("Turnos","Index"),"th.contratos"=>("Contratos","Index"),
  "th.prestamos"=>("Prestamos","Index"),"th.ausentismo"=>("Ausentismo","Index"),"th.cargos"=>("Catalogos","Cargos"),
  "th.formacion"=>("GestionIntegral","Formacion"),"th.nomina"=>("GestionIntegral","Nomina"),"th.sst"=>("GestionIntegral","Sst"),"th.retiros"=>("GestionIntegral","Retiros"),
  "th.disciplinarios"=>("GestionIntegral","Disciplinarios"),"th.integral"=>("GestionIntegral","Index"),_=>null};
 public bool En(string modulo)=>Modulo==modulo||Submodulos.Contains(modulo);
 public ProcesoIntegralTh Proceso=>new("fmt-"+Id,Nombre,Modulo,"Diligenciar y conservar el formato con sus soportes y la revisión de otro responsable.",
  ["Completar los datos y relacionar el colaborador o aspirante.","Adjuntar el documento firmado y las evidencias.","Enviar a revisión y registrar la decisión de otro responsable.","Conservar el expediente y su historial."],Campos,Reservado,Individual);
}
public static partial class FormatosInstitucionalesTh
{
 // T: párrafo. L: una línea. D: fecha. H: fecha y hora. N: número. S: lista. C: casilla. G: cuadrícula de filas y columnas.
 private static CampoIntegralTh T(string id,string nombre,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,Obligatorio:requerido);
 private static CampoIntegralTh L(string id,string nombre,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,"linea",requerido);
 private static CampoIntegralTh D(string id,string nombre,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,"date",requerido);
 private static CampoIntegralTh H(string id,string nombre,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,"datetime-local",requerido);
 private static CampoIntegralTh N(string id,string nombre,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,"number",requerido);
 private static CampoIntegralTh S(string id,string nombre,string opciones,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,"select:"+opciones,requerido);
 private static CampoIntegralTh C(string id,string nombre,string ayuda="")=>new(id,nombre,ayuda,"checkbox",false);
 private static CampoIntegralTh G(string id,string nombre,string columnas,string ayuda="",bool requerido=true)=>new(id,nombre,ayuda,"tabla:"+columnas,requerido);
 // P: persona registrada. O: opción de una lista de la base. U: opción sugerida que admite otra.
 private static CampoIntegralTh P(string id,string nombre,string rellena="",bool requerido=true)=>new(id,nombre,"","persona",requerido){Rellena=rellena};
 private static CampoIntegralTh O(string id,string nombre,string lista,bool requerido=true)=>new(id,nombre,"","lista:"+lista,requerido);
 private static CampoIntegralTh U(string id,string nombre,string lista,bool requerido=true)=>new(id,nombre,"","sugerida:"+lista,requerido);
 private static CampoIntegralTh[] Seccion(string titulo,params CampoIntegralTh[] campos)=>campos.Select(c=>c with{Seccion=titulo}).ToArray();
 private static CampoIntegralTh[] Lista(string prefijo,string opciones,params string[] nombres)=>nombres.Select((n,i)=>S(prefijo+"-"+i,n,opciones)).ToArray();
 private static CampoIntegralTh[] Preguntas(string prefijo,params string[] nombres)=>nombres.Select((n,i)=>T(prefijo+"-"+i,n,requerido:false)).ToArray();
 private static CampoIntegralTh[] Casillas(string prefijo,params string[] nombres)=>nombres.Select((n,i)=>C(prefijo+"-"+i,n)).ToArray();

 public static FormatoInstitucionalTh Obtener(string id)=>Todos.SingleOrDefault(f=>f.Id==id)??throw new ReglaThException("Formato no encontrado.");
 private static bool Fecha(Dictionary<string,string> d,string clave,out DateTime fecha)=>DateTime.TryParse(d.GetValueOrDefault(clave),CultureInfo.InvariantCulture,out fecha);
 /// <summary>Los formatos con hoja no piden título, alcance ni plazo: salen de lo diligenciado.</summary>
 public static void Completar(Sigav.Areas.TalentoHumano.Models.GestionIntegralEntrada x)
 {
  if(x.Proceso?.StartsWith("fmt-")!=true||Obtener(x.Proceso[4..]) is not {Hoja:not null} f)return;
  x.Datos??=[];if(f.DeCompras)CalcularOrden(f,x.Datos);if(f.Id=="comparativo-biomedica")CalcularComparativo(x.Datos);if(f.Id=="desempeno-biomedica")CalcularDesempeno(f,x.Datos);if(f.Id=="inspeccion-arnes")CalcularIndice(f,x.Datos);
  var titulo=string.Join(" · ",f.Resumen.Select(k=>x.Datos.GetValueOrDefault(k)?.Trim()).Where(v=>!string.IsNullOrEmpty(v)).Prepend(f.Nombre));x.Titulo=titulo.Length>200?titulo[..200]:titulo;
  if(DateOnly.TryParseExact(x.Datos.GetValueOrDefault("fecha"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var fecha)&&fecha.Year is >=1900 and <=2100)x.Fecha=fecha;
  if(x.Limite<x.Fecha)x.Limite=x.Fecha;
 }
 /// <summary>Total por artículo sin IVA; el IVA de cada artículo se suma aparte y baja en la misma proporción del descuento.</summary>
 private static void CalcularOrden(FormatoInstitucionalTh orden,Dictionary<string,string> d)
 {
  static decimal V(string? s)=>string.IsNullOrWhiteSpace(s)?0:decimal.TryParse(s,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n)&&n<=999999999999m?n:throw new ReglaThException("Revisa las cantidades, los valores y los porcentajes de la orden: solo números.");
  static string T(decimal n)=>decimal.Round(n,2,MidpointRounding.AwayFromZero).ToString("0.##",CultureInfo.InvariantCulture);
  decimal sub=0,iva=0;var filas=new List<string>();
  foreach(var f in orden.Campos.Single(c=>c.Clave=="items").Filas(d.GetValueOrDefault("items")?.Replace("\r","")).Where(f=>f.Any(c=>c.Length>0)))
  {
   if(f.Length>6)throw new ReglaThException("Artículos: hay filas con más columnas de las del formato.");
   var c=f.Concat(Enumerable.Repeat("",6-f.Length)).ToArray();if(c[0].Length==0)throw new ReglaThException("Escribe la descripción de cada artículo.");
   if(V(c[4])>100)throw new ReglaThException("El IVA es un porcentaje de 0 a 100.");
   var total=V(c[2])*V(c[3]);sub+=total;iva+=total*V(c[4])/100;c[5]=T(total);filas.Add(string.Join(" | ",c));
  }
  var desc=V(d.GetValueOrDefault("descuento"));if(desc>sub)throw new ReglaThException("El descuento supera el subtotal de la orden.");
  if(sub>0)iva*=(sub-desc)/sub;
  d["items"]=string.Join('\n',filas);d["subtotal"]=T(sub);d["iva"]=T(iva);
  var neto=sub-desc+V(d.GetValueOrDefault("iva-utilidad"))+iva-V(d.GetValueOrDefault("retefuente"));if(neto<0)throw new ReglaThException("La retención supera el valor de la orden.");d["neto"]=T(neto);
 }
 /// <summary>Lee registros guardados antes de separar el tipo y el número de documento.</summary>
 public static Dictionary<string,string> Compatibles(FormatoInstitucionalTh f,IReadOnlyDictionary<string,string> datos,DateOnly fecha)
 {
  var d=new Dictionary<string,string>(datos);
  if(f.Campos.Any(c=>c.Clave=="tipo-documento")&&!d.ContainsKey("tipo-documento")&&System.Text.RegularExpressions.Regex.Match(d.GetValueOrDefault("documento")??"",@"^\s*([A-Za-z]{2,3})[\s.:]*([\d.\-]+)\s*$") is {Success:true} m){d["tipo-documento"]=m.Groups[1].Value.ToUpperInvariant();d["documento"]=m.Groups[2].Value;}
  if(f.Id=="acta-usuario"){if(!d.ContainsKey("fecha"))d["fecha"]=fecha.ToString("yyyy-MM-dd");if(!d.ContainsKey("ciudad"))d["ciudad"]=f.Iniciales["ciudad"];}
  return d;
 }
 public static void Validar(string codigo,Dictionary<string,string> datos)
 {
  if(!codigo.StartsWith("fmt-"))return;
  var f=Obtener(codigo[4..]);
  foreach(var (desde,hasta) in new[]{("inicio","fin"),("causado-inicio","causado-fin"),("solicitud","entrega-fecha"),("incidente","respuesta")})
   if(Fecha(datos,desde,out var a)&&Fecha(datos,hasta,out var b)&&b<a)throw new ReglaThException("La fecha final no puede ser anterior al inicio.");
  if(f.Campos.Any(c=>c.Clave=="inicio"&&c.Tipo=="datetime-local")&&Fecha(datos,"inicio",out var x)&&Fecha(datos,"fin",out var y)&&x==y)throw new ReglaThException("La hora final debe ser posterior a la inicial.");
  switch(f.Id)
  {
   case "vacaciones" when Fecha(datos,"regreso",out var regreso)&&Fecha(datos,"fin",out var fin)&&regreso<=fin:throw new ReglaThException("El regreso debe ser posterior al último día de disfrute.");
   case "permisos" or "ausencia-temporal" when datos["decision"]=="Aprobado"&&datos["remuneracion"]=="":throw new ReglaThException("Indica si el permiso aprobado es remunerado o no remunerado.");
   case "inventario" when datos["muebles"]==""&&datos["tecnologia"]==""&&datos["epp"]=="":throw new ReglaThException("Registra al menos un elemento entregado.");
   case "solicitud-prestamo" when decimal.Parse(datos["valor"],CultureInfo.InvariantCulture)<=0||decimal.Parse(datos["cuotas"],CultureInfo.InvariantCulture)<1:throw new ReglaThException("El valor solicitado y el número de cuotas deben ser mayores que cero.");
   case "acta-descargos" when Fecha(datos,"citacion",out var citacion)&&Fecha(datos,"diligencia",out var diligencia)&&diligencia<citacion:throw new ReglaThException("La diligencia no puede ser anterior a la entrega de la citación.");
  }
 }
 /// <summary>Suma lo que el formato en papel pide sumar a mano. Es un apoyo: la conclusión la registra el evaluador.</summary>
 public static string? Resultado(string proceso,IReadOnlyDictionary<string,string> datos)
 {
  var es=CultureInfo.GetCultureInfo("es-CO");
  decimal[]? Puntos(string prefijo){var campos=Obtener(proceso[4..]).Campos.Where(c=>c.Clave.StartsWith(prefijo)).ToArray();var v=campos.Select(c=>datos.GetValueOrDefault(c.Clave)??"").ToArray();return v.All(s=>s.Length>0&&char.IsDigit(s[0]))?v.Select(s=>(decimal)(s[0]-'0')).ToArray():null;}
  switch(proceso)
  {
   case "fmt-evaluacion-induccion" when Puntos("item-") is {} p:
    var total=p.Sum();return $"{total:0} puntos: "+(total<=46?"nivel bajo (28 a 46)":total<=84?"nivel medio (47 a 84)":"nivel excelente (85 en adelante)");
   case "fmt-entrevista" when Puntos("laboral-") is {} l&&Puntos("personal-") is {} q:
    var r=(l.Sum()+q.Sum())/4;return $"{(l.Sum()+q.Sum()).ToString("0",es)} puntos; dividido entre 4: {r.ToString("0.##",es)}. Escala del formato: recomendado 8 a 10, opcionado 6 y 7, descartado 5 o menos.";
   case "fmt-competencia" when Puntos("funcional-") is {} a&&Puntos("organizacional-") is {} b&&Puntos("seguridad-") is {} c:
    var t=Math.Round(a.Average()*.4m+b.Average()*.5m+c.Average()*.1m,2,MidpointRounding.AwayFromZero);
    return $"{t.ToString("0.00",es)} sobre 4,00: "+(t>=3.53m?"sobresaliente":t>=2.53m?"satisfactorio":t>=1.53m?"necesita mejorar":"no satisfactorio")+$". Funcionales {a.Average().ToString("0.00",es)} (40 %), organizacionales {b.Average().ToString("0.00",es)} (50 %), seguridad {c.Average().ToString("0.00",es)} (10 %).";
  }
  return null;
 }
}
