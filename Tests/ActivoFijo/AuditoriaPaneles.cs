using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigav.Areas.Tickets.Models;
using Sigav.Services;
using Sigav.Services.Tickets;
public partial class EscenarioAf
{
 public async Task AuditoriaPaneles()
 {
  await Preparar();var rol=await Db.Roles.SingleAsync(r=>r.nombre==Prefix);
  foreach(var codigo in new[]{"tk.bandeja","tk.indicadores","tk.dashboard"}){var modulo=await Db.Modulos.SingleAsync(m=>m.Codigo==codigo);Db.Permisos.Add(new(){RolId=rol.idRol,ModuloId=modulo.Id,Consultar=true,Exportar=codigo=="tk.indicadores"});}
  var area=new TkArea{Codigo=Prefix,Nombre=Prefix+" Auditoría"};Db.TkAreas.Add(area);await Db.SaveChangesAsync();var cat=new TkCategoria{AreaId=area.Id,Nombre=Prefix+" Categoría"};Db.TkCategorias.Add(cat);Db.TkRolesAreas.Add(new(){RolId=rol.idRol,AreaId=area.Id,Perfil=PerfilesTicket.Agente,VerIndicadores=true,Exportar=true});await Db.SaveChangesAsync();var prioridad=await Db.TkPrioridades.Where(p=>p.Activa).Select(p=>p.Id).FirstAsync();var ahora=DateTimeOffset.UtcNow;var hoy=DateOnly.FromDateTime(ahora.ToOffset(TimeSpan.FromHours(-5)).DateTime);var desde=hoy.AddDays(-20);
  TkTicket Caso(int n,double dias,string estado){var f=ahora.AddDays(-dias);return new(){Titulo=Prefix+" Auditoría "+n,Descripcion="Registro temporal para comprobar cálculos",AreaId=area.Id,CategoriaId=cat.Id,PrioridadId=prioridad,SolicitanteId=Usr,Creado=f,Actualizado=f,VenceRespuesta=f.AddHours(1),VenceResolucion=f.AddHours(48),Estado=estado};}
  var a=Caso(1,5,"Cerrado");a.PrimeraRespuesta=a.Creado.AddMinutes(30);a.Resuelto=a.Creado.AddHours(24);a.Cerrado=a.Creado.AddHours(25);a.Calificacion=5;a.Reaperturas=1;a.AsignadoId=UsrB;
  var b=Caso(2,10,"En atención");b.Reaperturas=2;
  var c=Caso(3,6,"Cancelado");c.PrimeraRespuesta=c.Creado.AddMinutes(30);c.Resuelto=c.Creado.AddHours(24);c.Calificacion=1;
  var d=Caso(4,0,"Nuevo");d.Creado=ahora.AddMinutes(-10);d.VenceRespuesta=ahora.AddHours(1);d.VenceResolucion=ahora.AddHours(24);
  var e=Caso(5,8,"Resuelto");e.PrimeraRespuesta=e.Creado.AddHours(2);e.Resuelto=e.Creado.AddHours(72);e.Calificacion=2;e.AsignadoId=UsrB;
  var f=Caso(6,3,"Cerrado");var antiguo=Caso(7,250,"Nuevo");var cerradoAntiguo=Caso(8,260,"Resuelto");cerradoAntiguo.PrimeraRespuesta=cerradoAntiguo.Creado.AddMinutes(30);cerradoAntiguo.Resuelto=ahora.AddDays(-2);
  Db.TkTickets.AddRange(a,b,c,d,e,f,antiguo,cerradoAntiguo);await Db.SaveChangesAsync();
  var diaBorde=desde.AddDays(-3);var borde=new DateTimeOffset(diaBorde.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-5));var dentro=Caso(9,30,"Cancelado");dentro.Creado=borde;dentro.VenceRespuesta=borde.AddHours(1);dentro.VenceResolucion=borde.AddHours(48);var fuera=Caso(10,30,"Cancelado");fuera.Creado=borde.AddSeconds(-1);fuera.VenceRespuesta=borde.AddHours(1);fuera.VenceResolucion=borde.AddHours(48);Db.TkTickets.AddRange(dentro,fuera);await Db.SaveChangesAsync();
  try{
   var http=new HttpContextAccessor{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,UsrB.ToString())],"Prueba"))}};
   var servicio=new TicketsService(Db,new NavegacionService(Db,http),App.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>());
   var m=await servicio.Auditoria(desde.ToDateTime(TimeOnly.MinValue),hoy.ToDateTime(TimeOnly.MinValue),area.Id);var x=m.Total;
   Check(x.Total==6&&x.Abiertos==2&&x.Resueltos==3&&x.Cancelados==1,"Auditoría separa cohortes, estados y cancelados");
   Check(x.RespuestaEvaluables==4&&x.RespuestaCumplida==1&&x.SlaRespuesta==25,"SLA de respuesta incluye vencidos sin respuesta en su denominador");
   Check(x.ResolucionEvaluables==4&&x.ResolucionCumplida==1&&x.SlaResolucion==25,"SLA de resolución incluye abiertos vencidos sin premiar cancelados");
   Check(x.MuestrasRespuesta==2&&Math.Abs(x.MinutosRespuesta!.Value-75)<.001&&x.MuestrasResolucion==2&&Math.Abs(x.MinutosResolucion!.Value-2880)<.001,"Promedios excluyen cancelados y cierres incompletos");
   Check(x.Satisfaccion==3.5&&x.Valorados==2&&x.Insatisfechos==1,"Satisfacción muestra su muestra real y excluye cancelados");
   Check(x.Reabiertos==2&&x.Reaperturas==3&&x.DatosInconsistentes==1,"Auditoría distingue casos reabiertos, ciclos y alertas de datos");
   Check(m.AbiertosActuales==3&&m.VencidosActuales==2&&m.ResolucionesPeriodo==3,"Pendiente histórico y soluciones del período usan bases distintas a la cohorte");
   Check(m.Tendencia.Sum(s=>s.Radicados)==6&&m.Tendencia.Sum(s=>s.Resueltos)==3,"Gráfica concilia radicaciones y resoluciones con fecha vigente");
   var zona=await servicio.Auditoria(diaBorde.ToDateTime(TimeOnly.MinValue),diaBorde.ToDateTime(TimeOnly.MinValue),area.Id);Check(zona.Total.Total==1&&zona.Total.Cancelados==1,"Períodos diarios respetan la medianoche de Colombia y el límite exclusivo");
   var ponderado=MetricasTicket.Sumar([new(){MuestrasRespuesta=2,MinutosRespuesta=30},new(){MuestrasRespuesta=1,MinutosRespuesta=120}]);Check(ponderado.MinutosRespuesta==60,"Promedio global pondera por muestras y no promedia porcentajes de áreas");
   var detalle=await servicio.CasosAuditoria(desde.ToDateTime(TimeOnly.MinValue),hoy.ToDateTime(TimeOnly.MinValue),area.Id,"sinrespuesta",1);Check(detalle.Total==2&&detalle.Filas.All(t=>t.Id==b.Id||t.Id==f.Id),"Desglose de casos concilia con el indicador de respuesta vencida");
   var ruta=$"/Tickets/Indicadores?desde={desde:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}&areaId={area.Id}";var respuesta=await B.GetAsync(ruta);var html=WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());Check(respuesta.IsSuccessStatusCode&&html.Contains("25,0 %")&&html.Contains("Calidad del servicio"),"Indicadores completos renderizan con cifras verificadas");
   // Estadísticas: cada distribución debe sumar lo mismo que el total de casos del período.
   var est=await servicio.Estadisticas(desde.ToDateTime(TimeOnly.MinValue),hoy.ToDateTime(TimeOnly.MinValue),area.Id);
   Check(new[]{est.Estados,est.Agentes,est.Dependencias,est.Solicitantes,est.Tipos,est.Categorias,est.Prioridades}.All(l=>l.Sum(z=>z.Total)==6)&&est.PorDia.Sum()==6&&est.PorHora.Sum()==6,"Cada estadística concilia con el total del período");
   var agente=est.Agentes.Single(z=>z.Nombre!="Sin asignar");Check(agente.Total==2&&agente.Resueltos==2&&agente.Evaluables==2&&agente.Cumplidos==1&&agente.Sla==50&&Math.Abs(agente.MinutosResolucion!.Value-2880)<.001&&agente.Satisfaccion==3.5,"Agente muestra solución a tiempo, tiempo promedio y satisfacción correctos");
   var horaA=a.Creado.ToOffset(TimeSpan.FromHours(-5));Check(est.PorHora[horaA.Hour]>=1&&est.PorDia[((int)horaA.DayOfWeek+6)%7]>=1,"Día y hora se cuentan en horario de Colombia");
   Check(est.AnteriorHasta==desde.AddDays(-1)&&est.AnteriorHasta.DayNumber-est.AnteriorDesde.DayNumber==hoy.DayNumber-desde.DayNumber&&est.Anterior.Total==2&&est.Anterior.Cancelados==2,"Período anterior tiene igual duración y no se cruza con el actual");
   Check(html.Contains("Comparación con el período anterior")&&html.Contains("Atención por agente")&&html.Contains("Hora en que se radican")&&html.Contains("Descargar Excel"),"Pantalla presenta comparación, estadísticas y descargas");
   var vacio=await B.GetAsync($"/Tickets/Indicadores?desde=2001-01-01&hasta=2001-01-02&areaId={area.Id}");Check(vacio.IsSuccessStatusCode,"Un período sin casos se muestra sin errores");
   var informe=await B.GetAsync(ruta.Replace("Indicadores?","Indicadores/Imprimir?"));var informeHtml=WebUtility.HtmlDecode(await informe.Content.ReadAsStringAsync());Check(informe.IsSuccessStatusCode&&informeHtml.Contains("Se radicaron 6 casos")&&informeHtml.Contains("Solución a tiempo: 25,0 %"),"Informe imprimible resume las mismas cifras");
   var libro=await B.GetAsync(ruta.Replace("Indicadores?","Indicadores/Excel?"));using(var zip=new System.IO.Compression.ZipArchive(await libro.Content.ReadAsStreamAsync())){using var hoja=new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());var xml=await hoja.ReadToEndAsync();Check(xml.Contains("Período consultado")&&xml.Contains("<v>6</v>")&&xml.Contains("<v>25.0</v>"),"Excel conserva las cifras como números");}
   if(Environment.GetEnvironmentVariable("SIGAV_UI_DIR") is {Length:>0} carpetaUi){await File.WriteAllTextAsync(Path.Combine(carpetaUi,"indicadores.html"),await respuesta.Content.ReadAsStringAsync());await File.WriteAllTextAsync(Path.Combine(carpetaUi,"informe.html"),await informe.Content.ReadAsStringAsync());}
   var exportado=await B.GetAsync(ruta.Replace("Indicadores?","Indicadores/Exportar?"));Check(exportado.IsSuccessStatusCode&&(await exportado.Content.ReadAsStringAsync()).Contains("Respuesta evaluables"),"CSV contiene denominadores y corte de auditoría");
   var csvDetalle=await B.GetAsync($"/Tickets/Indicadores/ExportarCasos?desde={desde:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}&areaId={area.Id}&filtro=datos");Check(csvDetalle.IsSuccessStatusCode&&(await csvDetalle.Content.ReadAsStringAsync()).Contains(f.Codigo),"Exportación de metadatos identifica los casos de calidad de datos");
   var otraArea=await Db.TkAreas.Where(z=>z.Id!=area.Id).Select(z=>z.Id).FirstAsync();Check((await B.GetAsync($"/Tickets/Indicadores/Casos?areaId={otraArea}")).StatusCode==HttpStatusCode.Forbidden,"Desglose no permite ampliar el ámbito de área");
   await Db.TkRolesAreas.Where(z=>z.RolId==rol.idRol&&z.AreaId==area.Id).ExecuteUpdateAsync(s=>s.SetProperty(z=>z.Exportar,false));Check((await B.GetAsync($"/Tickets/Indicadores/ExportarCasos?areaId={area.Id}")).StatusCode==HttpStatusCode.Forbidden&&(await B.GetAsync($"/Tickets/Indicadores/Excel?areaId={area.Id}")).StatusCode==HttpStatusCode.Forbidden&&(await B.GetAsync($"/Tickets/Indicadores/Imprimir?areaId={area.Id}")).StatusCode==HttpStatusCode.Forbidden,"Exportación de detalle respeta revocación por área");
   foreach(var path in new[]{"/ActivoFijo/Sistemas","/ActivoFijo/GestionInformacion"}){var pagina=await Get(path);Check(pagina.Contains("operational-priorities"),"Panel con prioridades operativas: "+path);}
  }finally{
   await Db.TkTickets.Where(t=>t.AreaId==area.Id).ExecuteDeleteAsync();await Db.TkRolesAreas.Where(r=>r.AreaId==area.Id).ExecuteDeleteAsync();await Db.TkCategorias.Where(c=>c.AreaId==area.Id).ExecuteDeleteAsync();await Db.TkAreas.Where(a=>a.Id==area.Id).ExecuteDeleteAsync();await Db.Permisos.Where(p=>p.RolId==rol.idRol).ExecuteDeleteAsync();
  }
 }
}
