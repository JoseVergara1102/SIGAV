using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
public partial class EscenarioAf
{
 private const string Mto="/ActivoFijo/Mantenimientos";
 public bool Servir{get;set;}private int EmpleadoServir;
 // Con --servir deja varios equipos programados para revisar las pantallas en el navegador.
 private async Task MuestraCalendario()
 {
  var ids=new List<int>();for(var i=1;i<=16;i++){var nombre=$"{Prefix} Equipo {i:D2}";await Post("/ActivoFijo/Equipos/Registrar",Equipo(nombre,"S"+Tag+"M"+i));ids.Add(await Db.AfEquipos.Where(e=>e.Nombre==nombre).Select(e=>e.Id).SingleAsync());}
  var token=Input(await A.GetStringAsync("/ActivoFijo/Sistemas"),"__RequestVerificationToken");
  var datos=ids.Take(12).Select(i=>new KeyValuePair<string,string>("EquipoIds",i.ToString())).Concat([new("Fecha",ActivoFijoService.Hoy.ToString("yyyy-MM-dd")),new("PorDia","5"),new("Responsables","u"+Usr),new("Descripcion","Mantenimiento preventivo de muestra"),new("FrecuenciaMeses","6"),new("confirmar","true"),new("__RequestVerificationToken",token)]);
  await Redirect(await A.PostAsync(Mto+"/Masiva",new FormUrlEncodedContent(datos)),"Muestra para el navegador");
  var primera=await Db.AfMantenimientos.Where(o=>ids.Contains(o.EquipoId)).OrderBy(o=>o.Id).Select(o=>o.Id).FirstAsync();await Db.AfMantenimientos.Where(o=>o.Id==primera).ExecuteUpdateAsync(u=>u.SetProperty(o=>o.Programada,ActivoFijoService.Hoy.AddDays(-3)));
 }
 public async Task CalendarioMantenimientos()
 {
  await Preparar();await Equipos();var hoy=ActivoFijoService.Hoy;string F(DateOnly d)=>d.ToString("yyyy-MM-dd");
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);
  var empleado=new ThEmpleado{UsuarioId=Usr,TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=Prefix+"A",Nombres=Prefix,Apellidos="Técnico",FechaIngreso=hoy,Activo=true,FechaRegistro=ActivoFijoService.Ahora};Db.ThEmpleados.Add(empleado);await Db.SaveChangesAsync();
  try
  {
   var proveedor=await ProveedorPrueba("Calendario");var propio="u"+Usr;
   // Reparto de varios equipos
   var masiva=await Get(Mto+"/Masiva");Check(masiva.Contains("eq-"+E1)&&masiva.Contains("eq-"+E2)&&masiva.Contains("r-"+propio)&&masiva.Contains("r-p"+proveedor),"La programación de varios equipos ofrece equipos, cuentas y proveedores");
   var viernes=hoy.AddDays(30);while(viernes.DayOfWeek!=DayOfWeek.Friday||FestivosColombia.DomingoOFestivo(viernes)||!FestivosColombia.DomingoOFestivo(viernes.AddDays(3)))viernes=viernes.AddDays(1);
   KeyValuePair<string,string>[] Lote(DateOnly desde,bool confirmar,bool sabado=false,string? responsable=null,int porDia=1)=>[new("EquipoIds",E1.ToString()),new("EquipoIds",E2.ToString()),new("Fecha",F(desde)),new("PorDia",porDia.ToString()),new("IncluirSabados",sabado?"true":"false"),new("Responsables",responsable??propio),new("Responsables","p"+proveedor),new("Descripcion",Prefix+" lote"),new("Actividades","Limpieza interna\nPrueba de arranque"),new("CrearPlan","true"),new("NombrePlan",Prefix+" semestral"),new("FrecuenciaMeses","6"),new("confirmar",confirmar?"true":"false")];
   async Task<HttpResponseMessage> Enviar(HttpClient c,KeyValuePair<string,string>[] datos){var token=Input(await c.GetStringAsync(c==A?"/ActivoFijo/Sistemas":"/Cuenta/Perfil"),"__RequestVerificationToken");return await c.PostAsync(Mto+"/Masiva",new FormUrlEncodedContent(datos.Append(new("__RequestVerificationToken",token))));}
   var previa=WebUtility.HtmlDecode(await (await Enviar(A,Lote(viernes,false))).Content.ReadAsStringAsync());
   Check(previa.Contains("id=\"previa\"")&&!await Db.AfMantenimientos.AnyAsync(o=>o.EquipoId==E1||o.EquipoId==E2),"La vista previa no guarda nada");
   Check((await Enviar(A,Lote(hoy.AddDays(-1),true))).StatusCode==HttpStatusCode.OK&&(await Enviar(A,Lote(viernes,true,responsable:"u2147483000"))).StatusCode==HttpStatusCode.OK&&(await Enviar(A,Lote(viernes,true,porDia:0))).StatusCode==HttpStatusCode.OK&&!await Db.AfMantenimientos.AnyAsync(o=>o.EquipoId==E1||o.EquipoId==E2),"Rechaza fecha pasada, responsable no autorizado y cupo inválido");
   await Redirect(await Enviar(A,Lote(viernes,true)),"Programa varios equipos");
   var lote=await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Plan).Include(o=>o.Comprobaciones).Where(o=>o.EquipoId==E1||o.EquipoId==E2).OrderBy(o=>o.Programada).ToListAsync();
   Check(lote.Count==2&&lote.All(o=>o.Tipo==TipoMantenimientoAf.Preventivo&&o.Comprobaciones.Count==2&&o.Plan!.FrecuenciaMeses==6&&o.Plan.ProximaFecha==o.Programada),"Crea órdenes, comprobaciones y planes periódicos");
   Check(lote[0].Programada>=viernes&&lote[1].Programada>viernes.AddDays(3)&&lote.All(o=>!FestivosColombia.DomingoOFestivo(o.Programada)&&o.Programada.DayOfWeek!=DayOfWeek.Saturday),"Salta sábado, domingo y lunes festivo");
   Check(lote.Count(o=>o.UsuarioTecnicoId==Usr)==1&&lote.Count(o=>o.ProveedorId.ToString()==proveedor)==1,"Alterna las órdenes entre los responsables elegidos");
   var idsLote=lote.Select(o=>(int?)o.Id).ToList();Check(await Db.AfMovimientos.CountAsync(m=>idsLote.Contains(m.OrdenId)&&m.Motivo.StartsWith("Programación de MT-"))==2,"Cada orden queda en la hoja de vida");
   Check((await Enviar(A,Lote(viernes,true))).StatusCode==HttpStatusCode.OK&&await Db.AfMantenimientos.CountAsync(o=>o.EquipoId==E1||o.EquipoId==E2)==2,"Repetir el envío no duplica preventivos pendientes");
   Check((await Enviar(B,Lote(viernes,true))).StatusCode!=HttpStatusCode.OK&&!(await B.GetAsync(Mto+"/Masiva")).IsSuccessStatusCode&&await Db.AfMantenimientos.CountAsync(o=>o.EquipoId==E1||o.EquipoId==E2)==2,"Una cuenta sin permiso no programa");
   // Vistas y filtros del calendario
   var a=lote.Single(o=>o.UsuarioTecnicoId==Usr);var b=lote.Single(o=>o.ProveedorId!=null);string M(AfMantenimiento o)=>"data-mt-orden=\""+o.Id+"\"";
   foreach(var vista in new[]{"mes","semana","lista"}){var html=await Get($"{Mto}/Agenda?vista={vista}&dia={F(a.Programada)}&equipoId={a.EquipoId}");Check(html.Contains(M(a))&&!html.Contains(M(b)),"Vista "+vista+" muestra la orden del equipo filtrado");}
   var rango=$"{Mto}/Agenda?vista=mes&anio={b.Programada.Year}&mes={b.Programada.Month}&q={Prefix}";
   Check((await Get(rango+"&responsable=p"+proveedor)).Contains(M(b))&&!(await Get(rango+"&responsable=u"+Usr)).Contains(M(b))&&(await Get(rango+"&responsable=mias")).Contains(M(b))&&!(await Get(rango+"&responsable=sin")).Contains(M(b))&&!(await Get(rango+"&tipo=Correctivo")).Contains(M(b))&&!(await Get(rango+"&estado=Finalizado")).Contains(M(b)),"Filtra por responsable, tipo y estado");
   foreach(var malo in new[]{"vista=anual","responsable=x9","estado=99","tipo=Otro"})Check((await A.GetAsync(Mto+"/Agenda?"+malo)).StatusCode==HttpStatusCode.BadRequest,"Rechaza filtro inválido: "+malo);
   // Reprogramar desde el calendario
   var nueva=a.Programada.AddDays(1);var regreso=$"{Mto}/Agenda?vista=semana&dia={F(a.Programada)}";
   var r=await Post(Mto+"/Reprogramar",new(){["id"]=a.Id.ToString(),["version"]=V(a.Version),["fecha"]=F(nueva),["motivo"]="Movida en el calendario",["regresar"]=regreso});
   Check(r.Headers.Location?.ToString()==regreso&&await Db.AfMantenimientos.AnyAsync(o=>o.Id==a.Id&&o.Programada==nueva),"Reprograma y vuelve al calendario donde estaba");
   a=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==a.Id);r=await Post(Mto+"/Reprogramar",new(){["id"]=a.Id.ToString(),["version"]=V(a.Version),["fecha"]=F(nueva.AddDays(1)),["motivo"]="Otro cambio",["regresar"]="https://ejemplo.invalid/"});
   Check(r.Headers.Location!.ToString().Contains("Detalle"),"No redirige a sitios externos");
   // Listado
   var listado=await Get($"{Mto}?misOrdenes=false&q=MT-{a.Id:D6}");Check(listado.Contains($">MT-{a.Id:D6}</a>")&&!listado.Contains($">MT-{b.Id:D6}</a>"),"Busca por número de orden");
   Check(!(await Get($"{Mto}?misOrdenes=false&q={Prefix}&hasta={F(hoy)}")).Contains($">MT-{b.Id:D6}</a>"),"Filtra por rango de fechas");
   Check((await A.GetAsync($"{Mto}/Exportar?q={Prefix}")).Content.Headers.ContentType!.MediaType!.Contains("spreadsheet")&&(await Get($"{Mto}/ImprimirCronograma?q={Prefix}")).Contains($"MT-{b.Id:D6}"),"Descarga e imprime el cronograma filtrado");
   // Plan: editar y crear orden con responsable real
   var plan=await Db.AfPlanes.AsNoTracking().SingleAsync(p=>p.Id==b.PlanId);Dictionary<string,string> Plan(string version)=>new(){["id"]=plan.Id.ToString(),["version"]=version,["Nombre"]=Prefix+" trimestral",["FrecuenciaMeses"]="3",["ProximaFecha"]=F(hoy.AddDays(90)),["Actividades"]="Revisión única"};
   await Redirect(await Post(Mto+"/EditarPlan",Plan(V(plan.Version))),"Edita el plan");await Post(Mto+"/EditarPlan",Plan(V(plan.Version)));var editado=await Db.AfPlanes.AsNoTracking().SingleAsync(p=>p.Id==plan.Id);
   Check(editado.FrecuenciaMeses==3&&editado.Nombre==Prefix+" trimestral"&&editado.ProximaFecha==hoy.AddDays(90),"El plan guarda nombre, frecuencia y fecha");
   Dictionary<string,string> OrdenPlan()=>new(){["id"]=plan.Id.ToString(),["fecha"]=F(hoy.AddDays(5)),["responsable"]=propio};
   await Post(Mto+"/OrdenPlan",OrdenPlan());Check(await Db.AfMantenimientos.CountAsync(o=>o.PlanId==plan.Id)==1,"Un plan con orden pendiente no genera otra");
   await Redirect(await Post(Mto+"/Cancelar",new(){["id"]=b.Id.ToString(),["version"]=V(b.Version)}),"Cancela la orden del plan");
   Check((await Get($"{Mto}/Agenda?dia={F(hoy.AddDays(90))}&equipoId={b.EquipoId}")).Contains($"{Mto}/PlanPreventivo/{plan.Id}"),"El calendario enlaza el plan sin orden");
   await Redirect(await Post(Mto+"/OrdenPlan",OrdenPlan()),"Crea la orden del plan fuera del horizonte");
   var delPlan=await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Comprobaciones).SingleAsync(o=>o.PlanId==plan.Id&&o.Estado==EstadoMantenimientoAf.Programado);
   Check(delPlan.UsuarioTecnicoId==Usr&&delPlan.Comprobaciones.Single().Actividad=="Revisión única","La orden usa la cuenta elegida y las actividades actuales del plan");
   Check((await Get(Mto+"/PlanPreventivo/"+plan.Id)).Contains($"MT-{delPlan.Id:D6}"),"El plan muestra sus órdenes");
   var detalle=await Get(Mto+"/Detalle/"+delPlan.Id);Check(detalle.Contains("mt-pasos")&&detalle.Contains("Recibir e iniciar intervención")&&detalle.Contains("Siguiente paso"),"La orden destaca el siguiente paso");
   if(Servir){EmpleadoServir=empleado.Id;await MuestraCalendario();}
  }
  finally{if(!Servir){Db.ChangeTracker.Clear();await Db.ThEmpleados.Where(e=>e.Id==empleado.Id).ExecuteDeleteAsync();}}
 }
}
