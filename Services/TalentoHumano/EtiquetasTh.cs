using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public static class EtiquetasTh
{
 public static string Texto(this Enum valor)=>valor switch{TipoContrato.PrestacionServicios=>"Prestación de servicios",TipoContrato.ObraLabor=>"Obra o labor",TipoEvaluacion.Desempeno=>"Desempeño",TipoEvaluacion.ClimaLaboral=>"Clima laboral",TipoVencimiento.Poliza=>"Póliza",TipoVencimiento.CursoNormativo=>"Curso normativo",EtapaCandidato.Revision=>"Revisión",_=>valor.ToString()};
}
public static class ReglasCandidatos
{
 public static EtapaCandidato[] Siguientes(EtapaCandidato etapa)=>etapa switch{
  EtapaCandidato.Postulado=>[EtapaCandidato.Revision,EtapaCandidato.Descartado],
  EtapaCandidato.Revision=>[EtapaCandidato.Entrevista,EtapaCandidato.Descartado],
  EtapaCandidato.Entrevista=>[EtapaCandidato.Seleccionado,EtapaCandidato.Descartado],
  EtapaCandidato.Seleccionado=>[EtapaCandidato.Contratado,EtapaCandidato.Descartado],_=>[]};
}
