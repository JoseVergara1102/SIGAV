using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task PlanCoordinador()
 {
  await Preparar();
  var anio=2096;while(await Db.Set<AfActividadPlanSistemas>().AnyAsync(a=>a.Anio==anio)){anio--;if(anio<2080)throw new Exception("No se encontró un año libre para la prueba.");}
  var catalogo=PlanTrabajoSistemas.Lineas();Check(catalogo.Count==32&&catalogo.Select(l=>l.Codigo).Distinct().Count()==32,"Plan contiene 32 líneas con objetivos, metas y productos");
  Check(catalogo.Select(l=>l.Eje).Distinct().Count()==8,"Plan cubre los ocho procedimientos de Gestión de la Información");
  Check(PlanTrabajoSistemas.Programacion().Count()==218,"Programación contiene 218 actividades anuales");
  var manual=await Get("/ActivoFijo/Documentacion");Check(manual.Contains("Abrir plan de trabajo del coordinador")&&manual.Contains("/ActivoFijo/PlanCoordinador"),"Documentación ofrece acceso al nuevo submódulo");
  var propuesta=await Get("/ActivoFijo/PlanCoordinador?anio="+anio);Check(propuesta.Contains("Rutina de coordinación")&&propuesta.Contains("Cronograma de trabajo")&&propuesta.Contains("Prueba trimestral"),"Plan visible antes de generar con rutina, cronograma y metas");
  var mesImpreso=await Get($"/ActivoFijo/PlanCoordinador/Imprimir?anio={anio}&mes=12");Check(mesImpreso.Contains("diciembre de "+anio)&&!mesImpreso.Contains("01/01/"+anio)&&mesImpreso.Contains("Evaluación anual"),"Documento mensual completo antes de crear actividades");
  var denegada=await B.GetAsync("/ActivoFijo/PlanCoordinador?anio="+anio);Check(denegada.StatusCode==HttpStatusCode.Forbidden||denegada.StatusCode==HttpStatusCode.Redirect&&denegada.Headers.Location!.ToString().Contains("AccesoDenegado"),"Acceso al plan está reservado por permiso");
  await Redirect(await Post("/ActivoFijo/PlanCoordinador/Activar",new(){["anio"]=anio.ToString(),["responsable"]=Prefix+" Coordinador"}),"Activa plan anual y crea actividades");
  var filas=await Db.Set<AfActividadPlanSistemas>().AsNoTracking().Include(a=>a.Gestion).Where(a=>a.Anio==anio).OrderBy(a=>a.Gestion.Limite).ThenBy(a=>a.Id).ToListAsync();Check(filas.Count==218&&filas.All(a=>a.Gestion.Estado==EstadoGi.Programado&&a.Gestion.Evidencias.Count==0&&a.Gestion.Cierre==null),"Activación no inventa ejecución, evidencias ni cierre");
  Check(filas.All(a=>a.Gestion.Fecha.Year==anio&&a.Gestion.Limite.Year==anio&&a.Gestion.Fecha<=a.Gestion.Limite),"Todas las actividades tienen fechas válidas del año");
  var primera=filas.First();await Redirect(await Post("/ActivoFijo/GestionInformacion/Seguimiento",new(){["id"]=primera.GestionId.ToString(),["version"]=V(primera.Gestion.Version),["nota"]="Validar alcance con Gerencia antes de ejecutar"}),"Actividad del plan utiliza seguimiento existente");
  await Redirect(await Post("/ActivoFijo/PlanCoordinador/Activar",new(){["anio"]=anio.ToString(),["responsable"]="Otro nombre"}),"Repetir activación conserva actividades existentes");
  Check(await Db.Set<AfActividadPlanSistemas>().CountAsync(a=>a.Anio==anio)==218&&await Db.AfSeguimientosGi.AnyAsync(s=>s.GestionId==primera.GestionId&&s.Nota.Contains("Validar alcance")),"Reactivación es idempotente y conserva avances");
  var pagina=await Get($"/ActivoFijo/PlanCoordinador?anio={anio}&eje=HardwareSoftware");Check(pagina.Contains("eje=HardwareSoftware")&&pagina.Contains("Siguiente")&&pagina.Contains("anio="+anio),"Paginación conserva el procedimiento y año consultados");
  var impreso=await Get("/ActivoFijo/PlanCoordinador/Imprimir?anio="+anio);Check(filas.All(a=>impreso.Contains(a.Gestion.Titulo))&&impreso.Contains("Programación registrada y seguimiento")&&impreso.Contains("Meta de trabajo"),"Impresión incluye compromisos y cronograma anual completo");
  var editar=await Get("/ActivoFijo/PlanCoordinador/Editar/"+primera.Id);Check(editar.Contains("Indicador y forma de medir")&&editar.Contains("Responsable de coordinación"),"Actividad permite ajustar meta, responsable, recursos y fechas");
  Db.ChangeTracker.Clear();var actual=await Db.Set<AfActividadPlanSistemas>().AsNoTracking().Include(a=>a.Gestion).SingleAsync(a=>a.Id==primera.Id);
  var form=new Dictionary<string,string>{["Id"]=actual.Id.ToString(),["Anio"]=anio.ToString(),["Version"]=V(actual.Version),["VersionGestion"]=V(actual.Gestion.Version),["Eje"]=actual.Gestion.Proceso.ToString(),["Titulo"]=Prefix+" Actividad adaptada",["Descripcion"]="Alcance validado para la clínica",["Responsable"]=Prefix+" Coordinador",["Unidad"]="Sistemas",["Inicio"]=actual.Gestion.Fecha.ToString("yyyy-MM-dd"),["Limite"]=actual.Gestion.Limite.ToString("yyyy-MM-dd"),["Indicador"]="Equipos verificados / equipos del alcance",["Meta"]="Revisar el alcance acordado",["Entregable"]="Informe y evidencias",["Apoyo"]="Auxiliar de Sistemas",["Recursos"]="Tiempo y herramientas autorizadas"};
  await Redirect(await Post("/ActivoFijo/PlanCoordinador/Editar",form),"Adapta actividad del plan a la clínica");
  Check(await Db.Set<AfActividadPlanSistemas>().AnyAsync(a=>a.Id==actual.Id&&a.Meta=="Revisar el alcance acordado"&&a.Gestion.Titulo==Prefix+" Actividad adaptada"),"Cambios de meta y programación quedan vinculados");
  form["Titulo"]=Prefix+" CAMBIO_OBSOLETO";await Post("/ActivoFijo/PlanCoordinador/Editar",form);Check(!await Db.AfGestionesInformacion.AnyAsync(g=>g.Titulo==Prefix+" CAMBIO_OBSOLETO"),"Versión antigua no sobrescribe actividad actualizada");
  foreach(var ruta in new[]{"/ActivoFijo/PlanCoordinador?anio=1999","/ActivoFijo/PlanCoordinador?anio=2100","/ActivoFijo/PlanCoordinador?anio="+anio+"&mes=13"})Check((await A.GetAsync(ruta)).StatusCode!=HttpStatusCode.OK,"Plan rechaza año o filtro inválido");
  Check((await Get("/ActivoFijo/GestionInformacion/Detalle/"+primera.GestionId)).Contains("Validar alcance con Gerencia"),"Detalle conserva el historial del plan");
 }
}
