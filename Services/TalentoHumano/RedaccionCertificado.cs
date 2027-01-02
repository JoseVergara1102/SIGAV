using System.Globalization;
using System.Text.RegularExpressions;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
/// <summary>Texto de los certificados con la redacción de las cartas de Talento Humano. Lo que falta queda marcado y no se deja emitir.</summary>
public static partial class RedaccionCertificado
{
 private static readonly CultureInfo Co=CultureInfo.GetCultureInfo("es-CO");
 public static string Fecha(DateOnly f)=>f.ToString("d 'de' MMMM 'de' yyyy",Co);
 private static string Falta(string dato)=>$"[Completa aquí {dato}]";
 private static string Documento(ThEmpleado e)
 {
  var tipo=e.TipoIdentificacion.codigo switch{"CC"=>"cédula de ciudadanía","CE"=>"cédula de extranjería","TI"=>"tarjeta de identidad",_=>e.TipoIdentificacion.codigo};
  return tipo+" n.º\u00a0"+(long.TryParse(e.NumeroIdentificacion,NumberStyles.None,CultureInfo.InvariantCulture,out var n)?n.ToString("#,0",CultureInfo.InvariantCulture).Replace(',','.'):e.NumeroIdentificacion);
 }
 private static string Vinculo(ThEmpleado e,ThContrato? c,bool vigente)
 {
  var servicios=c?.Tipo==TipoContrato.PrestacionServicios;
  var inicio=c?.Inicio??e.FechaIngreso;
  var desde=inicio.HasValue?Fecha(inicio.Value):Falta("la fecha de ingreso");
  var laboral=c!=null&&!servicios?" laboralmente":"";
  var texto=(vigente?$"se encuentra vinculado(a){laboral} a nuestra institución desde el {desde}":$"estuvo vinculado(a){laboral} a nuestra institución desde el {desde} hasta el {(c?.Fin is DateOnly fin?Fecha(fin):Falta("la fecha de retiro"))}");
  var contrato=c?.Tipo switch{TipoContrato.Indefinido=>"contrato de TRABAJO A TÉRMINO INDEFINIDO",TipoContrato.Fijo=>"contrato de TRABAJO A TÉRMINO FIJO",TipoContrato.ObraLabor=>"contrato de TRABAJO POR OBRA O LABOR",TipoContrato.PrestacionServicios=>"contrato de PRESTACIÓN DE SERVICIOS",TipoContrato.Aprendizaje=>"contrato de APRENDIZAJE",_=>null};
  if(contrato!=null)texto+=", mediante "+contrato;
  return texto+$", desempeñando el cargo de {e.Cargo?.Nombre.Trim().ToUpper(Co)??Falta("el cargo")}.";
 }
 public static string Borrador(string tipo,ThEmpleado e,ThContrato? c,ThVacacion? v,string? ciudad,DateOnly hoy,bool conSalario=false,decimal? salario=null)
 {
  var vigente=e.Activo&&c?.Estado!=EstadoContrato.Finalizado;
  var persona=$"{e.NombreCompleto.Trim().ToUpper(Co)}, identificado(a) con {Documento(e)}";
  var vinculo=Vinculo(e,c,vigente);
  var texto=tipo switch
  {
   "Carta de recomendación"=>$"Por medio de la presente recomendamos a {persona}, quien {vinculo}\n\n{Falta("la recomendación, previa verificación del desempeño.")}",
   _=>$"Que {persona}, {vinculo}"
  };
  if(conSalario)texto+="\n\n"+Salario(c,vigente,salario);
  texto+=tipo switch
  {
   "Certificado de vacaciones"=>v==null?"\n\n"+Falta("el período de vacaciones: no hay uno aprobado en el sistema."):$"\n\nQue le fueron aprobadas vacaciones del {Fecha(v.Inicio)} al {Fecha(v.Fin)}, por {v.DiasHabiles.ToString("0.##",Co)} días hábiles, con reintegro el {Fecha(v.Reintegro)}.",
   "Paz y salvo"=>"\n\nQue a la fecha se encuentra a PAZ Y SALVO con la institución por los siguientes conceptos: "+Falta("los conceptos verificados con cada dependencia."),
   "Certificado de ingresos"=>"\n\n"+Falta("los demás ingresos verificados; si no hay más, borra este renglón."),
   "Certificado de funciones"=>"\n\nQue en el ejercicio de su cargo cumple las siguientes funciones: "+Falta("las funciones del cargo."),
   "Certificado de capacitación"=>"\n\nQue participó en la siguiente capacitación: "+Falta("el tema, la fecha y la intensidad horaria."),
   "Constancia de prácticas"=>"\n\nQue realizó sus prácticas en las siguientes condiciones: "+Falta("el área, las fechas y las horas."),
   "Otro certificado o carta"=>"\n\n"+Falta("la información que la institución va a certificar, previa verificación."),
   _=>""
  };
  return texto+$"\n\nLa presente se expide{(ciudad==null?"":" en "+ciudad)} el {Fecha(hoy)}, a solicitud de la persona interesada.";
 }
 private static string Salario(ThContrato? c,bool vigente,decimal? valor)
 {
  var nombre=c?.Tipo==TipoContrato.PrestacionServicios?"honorarios mensuales":"salario básico mensual";var plural=nombre[0]=='h';
  var cifra=valor is >=1 and <1_000_000_000?$"$ {decimal.Round(valor.Value,0,MidpointRounding.AwayFromZero).ToString("#,0",CultureInfo.InvariantCulture).Replace(',','.')} ({EnLetras((long)decimal.Round(valor.Value,0,MidpointRounding.AwayFromZero))} M/CTE)":Falta("el valor: no está registrado en Talento Humano");
  return vigente?$"Que devenga {(plural?"":"un ")}{nombre} de {cifra}.":plural?$"Que sus últimos {nombre} fueron de {cifra}.":$"Que su último {nombre} fue de {cifra}.";
 }
 private static readonly string[] Unidades=["","UN","DOS","TRES","CUATRO","CINCO","SEIS","SIETE","OCHO","NUEVE","DIEZ","ONCE","DOCE","TRECE","CATORCE","QUINCE","DIECISÉIS","DIECISIETE","DIECIOCHO","DIECINUEVE","VEINTE","VEINTIÚN","VEINTIDÓS","VEINTITRÉS","VEINTICUATRO","VEINTICINCO","VEINTISÉIS","VEINTISIETE","VEINTIOCHO","VEINTINUEVE"];
 private static readonly string[] Decenas=["","","","TREINTA","CUARENTA","CINCUENTA","SESENTA","SETENTA","OCHENTA","NOVENTA"];
 private static readonly string[] Centenas=["","CIENTO","DOSCIENTOS","TRESCIENTOS","CUATROCIENTOS","QUINIENTOS","SEISCIENTOS","SETECIENTOS","OCHOCIENTOS","NOVECIENTOS"];
 private static string Grupo(int n)
 {
  if(n==100)return "CIEN";
  var resto=n%100;var baja=resto<30?Unidades[resto]:Decenas[resto/10]+(resto%10>0?" Y "+Unidades[resto%10]:"");
  return (Centenas[n/100]+" "+baja).Trim();
 }
 /// <summary>Valor en pesos, de 1 a 999.999.999.</summary>
 public static string EnLetras(long n)
 {
  var millones=(int)(n/1_000_000);var miles=(int)(n/1000%1000);var resto=(int)(n%1000);var partes=new List<string>();
  if(millones>0)partes.Add(millones==1?"UN MILLÓN":Grupo(millones)+" MILLONES");
  if(miles>0)partes.Add(miles==1?"MIL":Grupo(miles)+" MIL");
  if(resto>0)partes.Add(Grupo(resto));
  return string.Join(" ",partes)+(miles==0&&resto==0?" DE PESOS":n==1?" PESO":" PESOS");
 }
 /// <summary>Lo que conviene revisar antes de firmar.</summary>
 public static string? Aviso(ThEmpleado e,ThContrato? c,DateOnly hoy)=>
  c==null?"Esta persona no tiene un contrato registrado: el borrador usa su fecha de ingreso y no menciona el tipo de contrato. Verifícalo antes de emitir.":
  c.Estado==EstadoContrato.Activo&&c.Fin<hoy?$"El contrato {c.Numero} terminó el {Fecha(c.Fin.Value)} y sigue activo. Confirma si fue prorrogado antes de emitir.":
  e.Activo&&c.Estado==EstadoContrato.Finalizado?"El último contrato está finalizado, pero la persona sigue activa. Verifica el vínculo antes de emitir.":null;
 // Nombres, cargos, tipo de contrato y cifras van en negrita, como en las cartas de la institución.
 [GeneratedRegex(@"((?<!\p{L})\p{Lu}{2,}(?: \p{Lu}+)* \p{Lu}{2,}(?!\p{L})|(?<!\p{L})\p{Lu}{5,}(?!\p{L})|(?<!\d)\d{1,3}(?:\.\d{3})+(?!\d)|(?<!\d)\d{6,}(?!\d))")]
 private static partial Regex Destacado();
 public static IEnumerable<(string Texto,bool Negrita)> Partes(string parrafo)=>Destacado().Split(parrafo).Select((t,i)=>(t,i%2==1));
 public static bool Certifica(string contenido)=>contenido.TrimStart().StartsWith("Que ",StringComparison.Ordinal);
}
