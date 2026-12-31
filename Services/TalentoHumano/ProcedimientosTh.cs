using System.Text.Json;
namespace Sigav.Services.TalentoHumano;

/// <summary>Procedimiento institucional. El texto está en Content/ProcedimientosTH; <c>Submodulos</c> son las otras pantallas donde se ofrece.</summary>
public record ProcedimientoTh(string Id,string Codigo,string Nombre,string Modulo,string[] Submodulos,string[] Formatos,string Estado="Vigente",string Observacion=""){public bool En(string modulo)=>Modulo==modulo||Submodulos.Contains(modulo);}
public record BloqueProcedimiento(string t,string? x,List<List<string>>? f);
public record ProcedimientoVista(ProcedimientoTh Ficha,List<BloqueProcedimiento> Bloques);
public static class ProcedimientosTh
{
 public static readonly ProcedimientoTh[] Todos=[
  new("planeacion","GH-P-01","Planeación del talento humano","th.integral",["th.dimensionamiento"],["dofa","plan-trabajo","acta"]),
  new("seleccion","GH-P-02","Selección y contratación de personal","th.candidatos",["th.contratos","th.cargos"],["requisicion","hojas-vida","entrevista","referencias","seleccion","titulos","ocupacional","hoja-vida","perfil-cargo"]),
  new("induccion","GH-P-03","Inducción y reinducción de personal","th.induccion",[],["induccion","evaluacion-induccion","convenio-induccion","inventario","dotacion","usuario-sistemas"]),
  new("capacitacion","GH-P-04","Capacitación y entrenamiento de personal","th.formacion",["th.capacitaciones"],["necesidades-capacitacion","plan-capacitacion","asistencia-capacitacion","registro-capacitaciones","evaluacion-adherencia"]),
  new("nomina","GH-P-05","Liquidación de nómina, prestadores y seguridad social","th.nomina",["th.prestamos","th.turnos","th.novedades"],["nomina","control-colillas","solicitud-prestamo","cuenta-cobro"],
   Observacion:"Los porcentajes y las reglas de pago del texto son los del documento recibido. Los vigentes son los configurados en Nómina."),
  new("entrenamiento","GH-P-06","Supervisión de personal de enfermería en entrenamiento","th.formacion",[],["seguimiento-practica"]),
  new("egreso","GH-P-07","Egreso de personal","th.retiros",[],["paz-salvo-retiro","paz-salvo","entrega-cargo","ocupacional"],"Por completar","El documento recibido no trae responsables, soportes, controles ni registros de cada actividad, y nombra una valoración ocupacional de ingreso donde corresponde la de egreso. Talento Humano debe completarlo y aprobarlo."),
  new("evaluacion-desempeno","GH-P-08","Evaluación del desempeño del personal","th.evaluaciones",[],["desempeno","periodo-prueba","competencia","competencias-lista"],"Por completar","El documento recibido no trae responsables, soportes, controles ni registros de cada actividad. Talento Humano debe completarlo y aprobarlo."),
  new("disciplinarios","GH-P-09","Procesos disciplinarios","th.disciplinarios",[],["acta-descargos"],"Propuesta por aprobar","El archivo GH-P-09 recibido trae por dentro el texto de Análisis y mejora. Este texto es una propuesta basada en el artículo 7 de la Ley 2466 de 2025: debe revisarlo jurídica y ajustarse al reglamento interno de trabajo antes de aplicarlo."),
  new("analisis-mejora","GH-P-10","Análisis y mejora","th.integral",[],["acta","plan-trabajo"]),
  new("verificacion-titulos","Sin código","Verificación de títulos de personal asistencial","th.candidatos",["th.habilitacion","th.privilegios"],["titulos"]),
  new("docencia-servicio","GH-UF-01","Manual de prácticas docencia-servicio","th.formacion",[],["seguimiento-practica"],"Vigente","Cita normas anteriores a las actuales y una clasificación de residuos por colores que conviene contrastar con la Resolución 2184 de 2019 antes de la próxima actualización.")
 ];
 public static ProcedimientoTh Obtener(string id)=>Todos.SingleOrDefault(p=>p.Id==id)??throw new ReglaThException("Procedimiento no encontrado.");
 public static async Task<List<BloqueProcedimiento>> Leer(string raiz,string id)=>JsonSerializer.Deserialize<List<BloqueProcedimiento>>(await File.ReadAllTextAsync(Path.Combine(raiz,"Content","ProcedimientosTH",Obtener(id).Id+".json")))!;
}
