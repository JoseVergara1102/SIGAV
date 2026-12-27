using System.Net;
public partial class EscenarioAf
{
 public async Task ExperienciaSistemas()
 {
  await Preparar();
  foreach(var modulo in new[]{"Sistemas","Equipos","Mantenimientos","Incidencias","Licencias","Documentos","Reportes","BackupsNas","GestionInformacion","Documentacion"})
  {
   var html=await Get("/ActivoFijo/"+modulo);
   Check(html.Contains("Herramientas de Sistemas")&&html.Contains("Ayuda de este proceso"),"Navegación contextual en "+modulo);
   if(modulo is "Incidencias" or "Licencias" or "Documentos")Check(html.Contains("af-process-stats"),"Indicadores del conjunto consultado en "+modulo);
   if(modulo=="Mantenimientos")Check(html.Contains("af-maintenance-toolbar")&&html.Contains("id=\"alcanceOrdenes\"")&&html.Contains("id=\"estadoOrdenes\""),"Mantenimiento unifica alcance, estado y acciones");
   if(modulo=="Reportes")Check(html.Contains("data-report-form")&&html.Contains("data-report-filter")&&html.Contains("data-report-context"),"Reportes preparados para filtros dinámicos");
  }
  var filtro=await Get("/ActivoFijo/Incidencias?estado=EnAtencion");
  var opciones=System.Text.RegularExpressions.Regex.Matches(filtro,@"<option\b[^>]*>").Select(m=>m.Value);
  Check(opciones.Any(o=>o.Contains("value=\"EnAtencion\"")&&o.Contains("selected")),"Filtro de incidencias conserva selección");
  await Equipos();
  var ficha=await Get("/ActivoFijo/Equipos/Detalle/"+E1);
  Check(ficha.Contains("cmms-dossier-nav")&&ficha.Contains("id=\"fichaEquipo\"")&&ficha.Contains("id=\"movimientosEquipo\""),"Pestañas conservan secciones e historial");
  var acceso=await B.GetAsync("/ActivoFijo/Documentos");Check(acceso.StatusCode!=HttpStatusCode.OK,"Interacciones no cambian permisos del módulo");
 }
}