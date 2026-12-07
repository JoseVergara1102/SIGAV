using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
using System.Text.Json;
namespace Sigav.Services.ActivoFijo;

public class PlanCoordinadorService(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af)
{
 public static int AnioInicial=>Math.Min(2099,ActivoFijoService.Hoy.Year+(ActivoFijoService.Hoy.Month>=10?1:0));
 private async Task Exigir(AccionPermiso permiso=AccionPermiso.Consultar)
 {if(!await nav.PuedeAsync("af.sistemas.plan",permiso)||!await nav.PuedeAsync("af.sistemas.gestion",permiso==AccionPermiso.Crear?AccionPermiso.Crear:permiso==AccionPermiso.Editar?AccionPermiso.Editar:AccionPermiso.Consultar))throw new ReglaThException("Tu perfil requiere acceso al plan del coordinador y a Gestión de la Información.");}
 public static void ValidarAnio(int anio){if(anio is <2000 or >2099)throw new ReglaThException("Selecciona un año entre 2000 y 2099.");}
 public async Task<PlanCoordinadorVista> Consultar(int anio,int? mes,EstadoGi? estado,ProcesoGi? eje,bool vencidos,int pagina=1,bool completo=false)
 {
  await Exigir();ValidarAnio(anio);if(mes is <1 or >12||estado.HasValue&&!Enum.IsDefined(estado.Value)||eje.HasValue&&!Enum.IsDefined(eje.Value))throw new ReglaThException("Revisa los filtros del plan.");
  var anual=db.Set<AfActividadPlanSistemas>().AsNoTracking().Where(a=>a.Anio==anio);
  var m=new PlanCoordinadorVista{Anio=anio,Mes=mes,Estado=estado,Eje=eje,Vencidos=vencidos,TotalAnual=await anual.CountAsync(),Finalizadas=await anual.CountAsync(a=>a.Gestion.Estado==EstadoGi.Finalizado),Anuladas=await anual.CountAsync(a=>a.Gestion.Estado==EstadoGi.Anulado),Pendientes=await anual.CountAsync(a=>a.Gestion.Estado!=EstadoGi.Finalizado&&a.Gestion.Estado!=EstadoGi.Anulado&&a.Gestion.Limite<ActivoFijoService.Hoy),Lineas=PlanTrabajoSistemas.Lineas()};
  var q=anual.Where(a=>(mes==null||a.Gestion.Limite.Month==mes)&&(estado==null||a.Gestion.Estado==estado)&&(eje==null||a.Gestion.Proceso==eje)&&(!vencidos||a.Gestion.Limite<ActivoFijoService.Hoy&&a.Gestion.Estado!=EstadoGi.Finalizado&&a.Gestion.Estado!=EstadoGi.Anulado));
  m.TotalFiltrado=await q.CountAsync();m.Pagina=Math.Clamp(pagina,1,m.Paginas);
  var ordenada=q.Include(a=>a.Gestion).OrderBy(a=>a.Gestion.Limite).ThenBy(a=>a.Id);
  m.Actividades=await (completo?ordenada:ordenada.Skip((m.Pagina-1)*15).Take(15)).ToListAsync();return m;
 }
 private static Dictionary<string,string> Datos(ProcesoGi eje,string indicador,string meta,string recursos,string alcance)
 {
  var valores=new Dictionary<string,string>();
  foreach(var c in ProcedimientosGi.Obtener(eje).Campos)
   valores[c.Clave]=c.Cierre||c.Clave=="rrhh"?"":c.Tipo=="operacion"?"Administración de plataforma":c.Clave=="meta"?indicador+". "+meta:c.Clave is "recursos" or "inversion"?recursos:c.Clave=="modalidad"?"Reinducción y entrenamiento":c.Clave=="instructor"?"Coordinador de Sistemas / responsable institucional por confirmar":$"Programación propuesta: {alcance} Completar el alcance específico y sus referencias antes de ejecutar.";
  return ProcedimientosGi.Validar(eje,valores,false);
 }
 private AfGestionInformacion Gestion(int anio,string titulo,ProcesoGi eje,string descripcion,string responsable,DateOnly inicio,DateOnly limite,Dictionary<string,string> datos)
 {
  return new(){Proceso=eje,Titulo=titulo,Descripcion=descripcion,Responsable=responsable,Unidad="Sistemas",Solicitante="Coordinación de Sistemas / validación con Gerencia",Fecha=inicio,Limite=limite,DatosJson=JsonSerializer.Serialize(datos),UsuarioId=nav.UsuarioId,Registrado=ActivoFijoService.Ahora,Actualizado=ActivoFijoService.Ahora,Seguimientos=[new(){Accion="Plan del coordinador",Nota=$"Actividad propuesta del plan {anio}. No constituye ejecución ni aprobación de presupuesto.",DatosJson=JsonSerializer.Serialize(datos),UsuarioId=nav.UsuarioId,Fecha=ActivoFijoService.Ahora}]};
 }
 public async Task<int> Activar(int anio,string responsable)
 {
  await Exigir(AccionPermiso.Crear);ValidarAnio(anio);if(string.IsNullOrWhiteSpace(responsable)||responsable.Trim().Length>150)throw new ReglaThException("Indica el responsable del plan, hasta 150 caracteres.");responsable=responsable.Trim();
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var existentes=(await db.Set<AfActividadPlanSistemas>().Where(a=>a.Anio==anio).Select(a=>a.Codigo).ToListAsync()).ToHashSet();var creadas=0;
  foreach(var (l,mes) in PlanTrabajoSistemas.Programacion())
  {
   var codigo=l.Codigo+"-"+mes.ToString("D2");if(existentes.Contains(codigo))continue;
   var inicio=new DateOnly(anio,l.Frecuencia is "Mensual" or "Trimestral"?l.Frecuencia=="Trimestral"?mes-2:mes:l.MesInicio,1);
   var limite=new DateOnly(anio,mes,DateTime.DaysInMonth(anio,mes));var recursos="Validar dedicación del equipo, herramientas y presupuesto con Gerencia según el alcance.";
   var descripcion=l.Objetivo+"\nApoyo y delegación: "+l.Apoyo+"\nEvidencia esperada: "+l.Entregable;
   db.Set<AfActividadPlanSistemas>().Add(new(){Anio=anio,Codigo=codigo,Indicador=l.Indicador,Meta=l.Meta,Entregable=l.Entregable,Apoyo=l.Apoyo,Recursos=recursos,Modulo=l.Modulo,Gestion=Gestion(anio,l.Titulo,eje:l.Eje,descripcion:descripcion,responsable:responsable,inicio:inicio,limite:limite,datos:Datos(l.Eje,l.Indicador,l.Meta,recursos,l.Objetivo))});creadas++;
  }
  await db.SaveChangesAsync();await tx.CommitAsync();return creadas;
 }
 public async Task<AfActividadPlanSistemas> Obtener(int id)
 {await Exigir();return await db.Set<AfActividadPlanSistemas>().Include(a=>a.Gestion).SingleOrDefaultAsync(a=>a.Id==id)??throw new ReglaThException("Actividad del plan no encontrada.");}
 public async Task<int> Guardar(ActividadPlanEntrada x)
 {
  await Exigir(x.Id==0?AccionPermiso.Crear:AccionPermiso.Editar);ValidarAnio(x.Anio);ActivoFijoService.Validar(x);
  if(x.Inicio.Year!=x.Anio||x.Limite.Year!=x.Anio||x.Limite<x.Inicio)throw new ReglaThException("El inicio y el límite deben pertenecer al año del plan, en orden cronológico.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  AfActividadPlanSistemas a;
  if(x.Id==0)a=new(){Anio=x.Anio,Codigo="PERSONAL-"+Guid.NewGuid().ToString("N")[..12],Gestion=Gestion(x.Anio,x.Titulo,x.Eje,x.Descripcion,x.Responsable,x.Inicio,x.Limite,Datos(x.Eje,x.Indicador,x.Meta,x.Recursos,x.Descripcion))};
  else{
   a=await Obtener(x.Id);if(a.Anio!=x.Anio||a.Gestion.Proceso!=x.Eje)throw new ReglaThException("El año y procedimiento de una actividad creada se conservan.");
   if(a.Gestion.Estado is EstadoGi.Finalizado or EstadoGi.Anulado)throw new ReglaThException("La actividad cerrada conserva su programación y evidencias.");
   af.Version(a,x.Version);af.Version(a.Gestion,x.VersionGestion);
   a.Gestion.Titulo=x.Titulo.Trim();a.Gestion.Descripcion=x.Descripcion.Trim();a.Gestion.Responsable=x.Responsable.Trim();a.Gestion.Fecha=x.Inicio;a.Gestion.Limite=x.Limite;
   var datos=a.Gestion.Datos;if(x.Eje==ProcesoGi.Planeacion){datos["meta"]=x.Indicador+". "+x.Meta;datos["recursos"]=x.Recursos;}
   a.Gestion.DatosJson=JsonSerializer.Serialize(ProcedimientosGi.Validar(x.Eje,datos,false));
   a.Gestion.Seguimientos.Add(new(){Accion="Ajuste del plan",Nota="Metas, alcance, responsable o cronograma actualizados. "+x.Meta,DatosJson=a.Gestion.DatosJson,UsuarioId=nav.UsuarioId,Fecha=ActivoFijoService.Ahora});a.Gestion.Actualizado=ActivoFijoService.Ahora;
  }
  a.Gestion.Unidad=x.Unidad.Trim();a.Indicador=x.Indicador.Trim();a.Meta=x.Meta.Trim();a.Entregable=x.Entregable.Trim();a.Apoyo=x.Apoyo.Trim();a.Recursos=x.Recursos.Trim();
  if(x.Id==0)db.Set<AfActividadPlanSistemas>().Add(a);await db.SaveChangesAsync();await tx.CommitAsync();return a.Id;
 }
 public static ActividadPlanEntrada Entrada(AfActividadPlanSistemas a)=>new(){Id=a.Id,Anio=a.Anio,Version=Convert.ToBase64String(a.Version),VersionGestion=Convert.ToBase64String(a.Gestion.Version),Eje=a.Gestion.Proceso,Titulo=a.Gestion.Titulo,Descripcion=a.Gestion.Descripcion,Responsable=a.Gestion.Responsable,Unidad=a.Gestion.Unidad,Inicio=a.Gestion.Fecha,Limite=a.Gestion.Limite,Indicador=a.Indicador,Meta=a.Meta,Entregable=a.Entregable,Apoyo=a.Apoyo,Recursos=a.Recursos};
}
