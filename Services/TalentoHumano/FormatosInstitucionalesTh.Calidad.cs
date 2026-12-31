using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace Sigav.Services.TalentoHumano;

/// <summary>Hoja tomada de un archivo original de la carpeta CALIDAD: medidas, estilos, campos y páginas con marcas {{…}}.</summary>
public sealed record PlantillaFormato(string Id,decimal Ancho,bool Apaisada,decimal Escala,string Css,Dictionary<string,string> Iniciales,PlantillaFormato.CampoPlantilla[] Campos,string[] Paginas)
{
 public sealed record CampoPlantilla([property:JsonPropertyName("c")]string Clave,[property:JsonPropertyName("n")]string Nombre,[property:JsonPropertyName("t")]string Tipo,[property:JsonPropertyName("r")]string? Rellena,[property:JsonPropertyName("h")]int Hoy,[property:JsonPropertyName("o")]int Obligatorio,[property:JsonPropertyName("f")]int Fijo,[property:JsonPropertyName("x")]int Fuera);
 private static readonly JsonSerializerOptions Lectura=new(){PropertyNameCaseInsensitive=true};
 private static readonly ConcurrentDictionary<string,PlantillaFormato> Leidas=new();
 public static PlantillaFormato Leer(string id)=>Leidas.GetOrAdd(id,i=>{using var s=typeof(PlantillaFormato).Assembly.GetManifestResourceStream("FormatosCalidad."+i+".json")??throw new InvalidOperationException("Falta la plantilla "+i+".");return JsonSerializer.Deserialize<PlantillaFormato>(s,Lectura)!;});
}
/// <summary>Formatos de Calidad y de seguridad y salud en el trabajo. Conservan los rótulos y los códigos impresos en los archivos recibidos, aunque algunos se repitan.</summary>
public static partial class FormatosInstitucionalesTh
{
 public const string Cal="cal.formatos";
 private static FormatoInstitucionalTh DeCalidad(string id,string codigo,string nombre,string grupo,string resumen,string observacion="",string[]? pantallas=null,(string,string)? pantalla=null,bool reservado=false)
 {
  var p=PlantillaFormato.Leer(id);
  var campos=p.Campos.Select(c=>new CampoIntegralTh(c.Clave,c.Nombre,"",c.Tipo,c.Obligatorio==1){Rellena=c.Rellena??"",Hoy=c.Hoy==1,Fuera=c.Fuera==1}).ToArray();
  return new(id,codigo,nombre,grupo,Cal,false,campos,observacion){Hoja="Plantilla",Papel=p.Apaisada?"letter landscape":"letter",Margen="20pt",Escala=p.Escala,EscalaPantalla=Math.Clamp(Math.Round(1000m/p.Ancho,2),.8m,1.35m),
   Resumen=resumen.Split(' ',StringSplitOptions.RemoveEmptyEntries),Iniciales=new(p.Iniciales),Submodulos=pantallas??[],Pantalla=pantalla,Reservado=reservado};
 }
 private static FormatoInstitucionalTh[] Calidad()=>[
  DeCalidad("acciones-acpm","GC-F-02A","Acción correctiva, preventiva y no conformidades (ACPM)","Mejora","numero unidad-genera","",["cal.mejoramiento","cal.hallazgos"],("Mejoramiento","Index")),
  DeCalidad("plan-acciones","GC-FOR-11","Plan de acciones correctivas, preventivas y de mejoras","Mejora","","El archivo recibido se llama GC-FOR-12, pero imprime GC-FOR-11 y el título «LISTADO DE DOCUMENTOS».",["cal.mejoramiento"]),
  DeCalidad("acciones-correctivas","SST-FOR-39","No conformidades, acciones correctivas, preventivas y de mejora","Mejora","","",["cal.mejoramiento","cal.hallazgos"]),
  DeCalidad("plan-auditoria","Sin código","Plan de auditoría","Auditoría","principal","El archivo recibido trae el código vacío.",["cal.auditorias"]),
  DeCalidad("gestion-cambio","SST-FOR-22","Control y gestión del cambio","Mejora","proceso","",["cal.cambios"]),
  DeCalidad("plan-trabajo-anual","SST-FOR-05","Plan de trabajo anual","Planeación","anio","",["cal.agenda"]),
  DeCalidad("cronograma-inspecciones","SST-FOR-12","Cronograma de inspecciones planeadas","Planeación","","",["cal.agenda"]),
  DeCalidad("ronda-mantenimiento","SST-FOR-38 · Ronda","Ronda de inspección a cronogramas de mantenimiento","Planeación","","El código SST-FOR-38 también lo imprime el plan de intervención de riesgos prioritarios."),
  DeCalidad("participacion-peligros","SST-FOR-XXX","Participación de los trabajadores en la identificación de peligros","Peligros y riesgos","trabajador area","El archivo recibido no trae código definitivo.",["cal.riesgos"]),
  DeCalidad("riesgos-prioritarios","SST-FOR-38","Plan de intervención de riesgos prioritarios","Peligros y riesgos","","El archivo recibido se llama SST-FOR-22, pero imprime SST-FOR-38.",["cal.riesgos"]),
  DeCalidad("actos-condiciones","SST-FOR-35","Reporte de actos y condiciones inseguras","Peligros y riesgos","que lugar","",["cal.riesgos"]),
  DeCalidad("recuento-eventos","SST-F-24","Recuento de eventos","Peligros y riesgos","","",["cal.seguridad"]),
  DeCalidad("medicion-luminica","Sin código · Mediciones","Mediciones ambientales de iluminación","Peligros y riesgos","fecha","El archivo recibido no trae código ni versión. La fecha y el responsable se registran, pero la hoja original no los imprime."),
  DeCalidad("inspeccion-bioseguridad","SST-FOR-11","Inspección de bioseguridad","Inspecciones","unidad evaluador","",["cal.seguridad"]),
  DeCalidad("inspeccion-epp","SST-F-07","Inspección de uso de elementos de protección personal","Inspecciones","inspector"),
  DeCalidad("entrega-epp","SST-FOR-33","Suministro y entrega de elementos de protección personal","Inspecciones","entrega"),
  DeCalidad("inspeccion-extintores","SST-F-08","Inspección de extintores","Inspecciones","numero responsable"),
  DeCalidad("inspeccion-botiquin","SST-FOR-09","Inspección de botiquín y camilla","Inspecciones","responsable"),
  DeCalidad("inspeccion-camilla","SST-FOR-MANT-06","Inspección de camilla","Inspecciones","ubicacion","El original repite la hoja dos veces en la misma página; aquí cada inspección es un registro."),
  DeCalidad("inspeccion-lugares","SST-FOR-10","Inspección de lugares de trabajo","Inspecciones","fecha-area"),
  DeCalidad("analisis-trabajo-seguro","SST-FOR-29","Análisis de trabajo seguro (ATS)","Tareas de alto riesgo","actividad lugar"),
  DeCalidad("permiso-alturas","SST-FOR-MAN-01","Permiso de trabajo en alturas","Tareas de alto riesgo","empresa","Pide datos de salud de los trabajadores: el registro es reservado.",reservado:true),
  DeCalidad("preoperacional-alturas","SST-FOR-28","Preoperacional de trabajo en alturas","Tareas de alto riesgo","lugar responsable","La fecha, el lugar y el responsable se registran, pero la hoja original no los imprime."),
  DeCalidad("inspeccion-arnes","SST-FOR-MAN-02","Inspección de equipos anticaídas","Tareas de alto riesgo","encargado","El índice de seguridad se calcula al guardar: ítems conformes sobre ítems evaluados; los que no aplican no cuentan."),
  DeCalidad("hoja-vida-epp","SST-FOR-40","Hoja de vida e inspección de equipos contra caídas","Tareas de alto riesgo","equipo serial"),
  DeCalidad("preoperacional-taladro","SST-FOR-MAN-03","Preoperacional de taladro","Tareas de alto riesgo","equipo"),
  DeCalidad("inspeccion-circulocortante","SST-FOR-MAN-04","Inspección y autorización de trabajo con herramienta circulocortante","Tareas de alto riesgo","tipo"),
  DeCalidad("inspeccion-herramienta-electrica","SST-FOR-MAN-05","Inspección y autorización de trabajo con herramienta eléctrica","Tareas de alto riesgo","tipo")];
 /// <summary>Índice de seguridad de la hoja: 100 dividido por los ítems evaluados y multiplicado por los conformes.</summary>
 private static void CalcularIndice(FormatoInstitucionalTh f,Dictionary<string,string> d)
 {
  var v=f.Campos.Where(c=>c.Tipo=="select:SI|NC|NA").Select(c=>d.GetValueOrDefault(c.Clave)).ToArray();int si=v.Count(x=>x=="SI"),no=v.Count(x=>x=="NC"),n=si+no;
  d["evaluados"]=n.ToString();d["conformes"]=si.ToString();d["no-conformes"]=no.ToString();d["cumplimiento"]=n==0?"":decimal.Round(100m*si/n,1,MidpointRounding.AwayFromZero).ToString("0.#",System.Globalization.CultureInfo.GetCultureInfo("es-CO"))+" %";
 }
}
