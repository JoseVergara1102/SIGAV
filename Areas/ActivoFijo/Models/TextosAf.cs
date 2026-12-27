namespace Sigav.Areas.ActivoFijo.Models;
/// <summary>Nombres visibles de los estados y tipos técnicos.</summary>
public static class TextosAf
{
 public static string Control(TipoControlAf t)=>t switch{TipoControlAf.Calibracion=>"Calibración",TipoControlAf.Verificacion=>"Verificación",TipoControlAf.Calificacion=>"Calificación",TipoControlAf.SeguridadElectrica=>"Seguridad eléctrica",TipoControlAf.Inspeccion=>"Inspección",_=>t.ToString()};
 public static string Resultado(ResultadoControlAf r)=>r==ResultadoControlAf.NoConforme?"No conforme":r.ToString();
 public static string Evento(TipoEventoAf t)=>t switch{TipoEventoAf.EventoAdverso=>"Evento adverso",TipoEventoAf.RetiroSeguridad=>"Retiro de seguridad",_=>t.ToString()};
 public static string EstadoEvento(EstadoEventoAf e)=>e==EstadoEventoAf.EnInvestigacion?"En investigación":e.ToString();
 public static string Orden(EstadoMantenimientoAf e)=>e==EstadoMantenimientoAf.EnCurso?"En curso":e.ToString();
 public static string Equipo(EstadoEquipo e)=>e switch{EstadoEquipo.EnMantenimiento=>"En mantenimiento",EstadoEquipo.FueraServicio=>"Fuera de servicio",_=>e.ToString()};
}
