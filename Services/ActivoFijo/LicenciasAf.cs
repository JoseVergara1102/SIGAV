using Sigav.Areas.ActivoFijo.Models;
namespace Sigav.Services.ActivoFijo;
public static class LicenciasAf
{
 /// <summary>El plan de trabajo gestiona las renovaciones de los próximos 90 días.</summary>
 public const int DiasAviso=90;
 public static (string Texto,string Clase) Estado(AfLicencia l)
 {
  var hoy=ActivoFijoService.Hoy;
  if(!l.Activa)return ("Inactiva","text-bg-secondary");
  if(l.Inicio>hoy)return ("Empieza el "+l.Inicio.ToString("dd/MM/yyyy"),"text-bg-secondary");
  if(l.Vence is not {} vence)return ("Vigente","text-bg-success");
  var dias=vence.DayNumber-hoy.DayNumber;
  return dias<0?("Vencida","text-bg-danger"):dias==0?("Vence hoy","text-bg-warning"):dias<=DiasAviso?(dias==1?"Vence mañana":"Vence en "+dias+" días","text-bg-warning"):("Vigente","text-bg-success");
 }
 public static string Tipo(TipoLicenciaAf t)=>t switch{TipoLicenciaAf.Suscripcion=>"Suscripción",TipoLicenciaAf.Libre=>"Software libre",_=>"Perpetua"};
}
