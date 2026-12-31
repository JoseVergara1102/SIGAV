using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 /// <summary>«Maneja Nómina en contratos»: con S, Talento Humano muestra la gestión de Nómina a quien ya tiene acceso a ella; con N, su vista de siempre.</summary>
 private async Task ContratosNomina()
 {
  const string ruta="/TalentoHumano/Contratos",configuracion="/Configuracion/Parametros";var original=await Db.ParametrosSistema.AsNoTracking().SingleAsync();
  var contrato=await Db.ThContratos.AsNoTracking().Where(c=>c.EmpleadoId==EmpA).Select(c=>c.Id).SingleAsync();
  // Rol temporal: el rol Usuario no se toca.
  var rol=new Sigav.Models.Rol{nombre=Prefix+" contratos",estado=true};var usuario=await Db.Usuarios.SingleAsync(u=>u.idCliente==UsrB);var rolAnterior=usuario.idRol;
  async Task<string> Consultar(HttpClient c,string url){var r=await c.GetAsync(url);var h=await Html(r);if(r.StatusCode!=HttpStatusCode.OK)throw new Exception(url+" "+r.StatusCode+" "+h[..Math.Min(1500,h.Length)]);return h;}
  async Task Guardar(string maneja,Action<Dictionary<string,string>>? cambio=null)
  {
   var html=await (await Admin.GetAsync(configuracion)).Content.ReadAsStringAsync();var p=await Db.ParametrosSistema.AsNoTracking().SingleAsync();
   var campos=FormularioParametros(p,"S");campos["ManejaNominaContratos"]=maneja;campos["Version"]=Input(html,"Version");cambio?.Invoke(campos);await Post(Admin,configuracion,campos);
  }
  Task<string> Valor()=>Db.ParametrosSistema.AsNoTracking().Select(p=>p.ManejaNominaContratos).SingleAsync();
  try
  {
   Db.Roles.Add(rol);await Db.SaveChangesAsync();
   var modulos=await Db.Modulos.Where(m=>m.Codigo=="th"||m.Codigo=="th.contratos").ToListAsync();Db.Permisos.AddRange(modulos.Select(m=>new PermisoRol{RolId=rol.idRol,ModuloId=m.Id,Consultar=true}));
   usuario.idRol=rol.idRol;await Db.SaveChangesAsync();await Redirigir(await Login(B,UserB),"Sesión de Talento Humano sin acceso a Nómina");
   var pagina=await Consultar(Admin,configuracion);Check(pagina.Contains("Maneja Nómina en contratos")&&pagina.Contains("Semanas en que se promedian las horas"),"Los parámetros nuevos aparecen en Parámetros generales");

   await Guardar("N");var html=await Consultar(Admin,ruta);
   Check(await Valor()=="N"&&html.Contains("<h1>Contratos laborales</h1>")&&!html.Contains("/Nomina/Contratos/Liquidar"),"Con N, Talento Humano conserva su vista de contratos");
   await Guardar("X");Check(await Valor()=="N","Maneja Nómina en contratos solo admite S o N");

   await Guardar("S");html=await Consultar(Admin,ruta+"?q="+DocA);
   Check(await Valor()=="S"&&!html.Contains("<h1>Contratos laborales</h1>")&&html.Contains("nomina.css")&&html.Contains("nomina.js"),"Con S, Talento Humano muestra la vista de contratos de Nómina");
   foreach(var accion in new[]{"Resumen","Simular","Conceptos","Actualizar","Liquidar","Editar"})
   {
    var url="/Nomina/Contratos/"+accion+"/"+contrato;Check(html.Contains(url+"\""),"La fila ofrece "+accion);await Consultar(Admin,url);Check(true,"Abre "+accion+" desde Talento Humano");
   }
   var nomina=await Consultar(Admin,"/Nomina/Contratos?q="+DocA);string Filas(string h){var i=h.IndexOf("<tbody>");return System.Text.RegularExpressions.Regex.Replace(h[i..h.IndexOf("</tbody>",i)],"name=\"(__RequestVerificationToken|[Vv]olver)\"[^>]*>","");}
   Check(Filas(html)==Filas(nomina),"Las filas y sus acciones son idénticas a las de Nómina › Contratos");
   Check((await Consultar(Admin,ruta+"?empleadoId="+EmpA)).Contains("/Nomina/Contratos/Resumen/"+contrato)&&!(await Consultar(Admin,ruta+"?q="+DocA+"&estado=inactivo")).Contains("/Nomina/Contratos/Resumen/"+contrato),"Los filtros por colaborador y estado funcionan");
   Check((await Consultar(Admin,ruta+"?pagina=2")).Contains("Página 2")&&(await Consultar(Admin,ruta)).Contains("/TalentoHumano/Contratos?pagina=2"),"La paginación se queda en Talento Humano");
   html=await Consultar(B,ruta);Check(html.Contains("<h1>Contratos laborales</h1>")&&!html.Contains("/Nomina/Contratos/")&&Denied(await B.GetAsync("/Nomina/Contratos/Liquidar/"+contrato)),"Con S, quien no tiene acceso a Nómina conserva la vista de Talento Humano y no puede liquidar");

   // Los demás parámetros cambian las pantallas que los usan.
   await Guardar("N",c=>{c["DiasContratosPorVencer"]="45";c["DiasContratosInicio"]="20";c["DiasAvisoLicencias"]="75";c["DiasVencimientosActivos"]="25";c["SemanasCicloTurnos"]="2";c["AusenciasBajanMeta"]="N";c["SabadoHabilVacaciones"]="N";});
   Check((await Consultar(Admin,"/TalentoHumano/Panel")).Contains("Contratos por vencer en 45 días"),"El panel usa los días de contratos por vencer");
   Check((await Consultar(Admin,"/Home/Dashboard")).Contains("los próximos 20 días"),"El inicio usa sus propios días de contratos");
   Check((await Consultar(Admin,"/ActivoFijo/Licencias")).Contains("Vencen en 75 días"),"Las licencias usan los días de aviso");
   Check((await Consultar(Admin,"/ActivoFijo/Sistemas")).Contains("Próximos 25 días"),"El panel de Sistemas usa los días de vencimientos");
   html=await Consultar(Admin,"/TalentoHumano/Turnos/Tipos");Check(html.Contains("ciclos de 2 semanas")&&html.Contains("84 horas"),"El cuadro promedia las horas en las semanas del parámetro");
   await Guardar("N",c=>c["SemanasCicloTurnos"]="4");Check(await Db.ParametrosSistema.AsNoTracking().Select(p=>p.SemanasCicloTurnos).SingleAsync()==2,"No se admiten más de tres semanas, el máximo del artículo 165");
  }
  finally
  {
   Db.ChangeTracker.Clear();
   await Db.ParametrosSistema.ExecuteUpdateAsync(s=>s.SetProperty(p=>p.ManejaNominaContratos,original.ManejaNominaContratos).SetProperty(p=>p.DiasContratosPorVencer,original.DiasContratosPorVencer).SetProperty(p=>p.DiasContratosInicio,original.DiasContratosInicio).SetProperty(p=>p.DiasAvisoLicencias,original.DiasAvisoLicencias).SetProperty(p=>p.DiasVencimientosActivos,original.DiasVencimientosActivos).SetProperty(p=>p.SemanasCicloTurnos,original.SemanasCicloTurnos).SetProperty(p=>p.AusenciasBajanMeta,original.AusenciasBajanMeta).SetProperty(p=>p.SabadoHabilVacaciones,original.SabadoHabilVacaciones));
   await Db.Usuarios.Where(u=>u.idCliente==UsrB).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,rolAnterior));
   if(rol.idRol>0){await Db.Permisos.Where(p=>p.RolId==rol.idRol).ExecuteDeleteAsync();await Db.Roles.Where(r=>r.idRol==rol.idRol).ExecuteDeleteAsync();}
  }
 }
}
