using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task BackupsDiarios()
 {
  await Preparar();var hoy=ActivoFijoService.Hoy;
  var origenForm=new Dictionary<string,string>{["Nombre"]=Prefix+" Servidor ORIGEN",["Descripcion"]="Base de datos y archivos ORIGEN",["Nas"]="NAS central",["RutaNas"]="/respaldos/origen",["RutaNube"]="nube/respaldos/origen",["RutaEquipo"]="equipo/temporal",["RutaServidorLocal"]="servidor-local/backup",["Activo"]="true"};
  await Redirect(await Post("/ActivoFijo/BackupsNas/GuardarOrigen",origenForm),"Sistemas configura un origen de copia");
  var origen=await Db.AfOrigenesBackup.AsNoTracking().SingleAsync(o=>o.Nombre==Prefix+" Servidor ORIGEN");
  await Post("/ActivoFijo/BackupsNas/GuardarOrigen",origenForm);Check(await Db.AfOrigenesBackup.CountAsync(o=>o.Nombre==origen.Nombre)==1,"No permite duplicar el nombre del origen");
  Check((await Get("/ActivoFijo/BackupsNas/Registrar")).Contains("Servidor ORIGEN"),"Registro diario ofrece origen configurado para seleccionar");
  Dictionary<string,string> Control(DateOnly fecha)=>new(){["OrigenId"]=origen.Id.ToString(),["FechaCopia"]=fecha.ToString("yyyy-MM-dd"),["Realizada"]="true",["ExisteCopia"]="true",["Tipo"]="Completa",["TamanoGb"]="12",["EstadoVerificado"]="true",["Verificada"]=hoy.ToString("yyyy-MM-dd"),["ResultadoVerificacion"]="Archivo íntegro y completo",["PruebaRealizada"]="true",["FechaPrueba"]=hoy.ToString("yyyy-MM-dd"),["ResultadoPrueba"]="Restauración de prueba satisfactoria",["EnNas"]="true",["EnNube"]="true"};
  var completo=Control(hoy);await Redirect(await Post("/ActivoFijo/BackupsNas/Registrar",completo),"Registro diario completo guardado por SP");
  var registro=await Db.AfBackupsNas.AsNoTracking().SingleAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy);
  Check(registro.Realizada==true&&registro.ExisteCopia==true&&registro.EstadoVerificado&&registro.PruebaRealizada&&registro.EnNas&&registro.EnNube,"Conserva por separado ejecución, existencia, verificación, prueba, NAS y nube");
  Check(registro.Nas==origen.Nas&&registro.Ruta==origen.RutaNas&&registro.RutaNube==origen.RutaNube,"Seleccionar el origen carga las ubicaciones configuradas desde el SP");
  await Post("/ActivoFijo/BackupsNas/Registrar",completo);Check(await Db.AfBackupsNas.CountAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy)==1,"Solo permite un control diario por origen y fecha");
  var noHecha=new Dictionary<string,string>{["OrigenId"]=origen.Id.ToString(),["FechaCopia"]=hoy.AddDays(-1).ToString("yyyy-MM-dd"),["Realizada"]="false",["ExisteCopia"]="false",["Observaciones"]="Servidor no disponible durante la ventana de respaldo"};
  await Redirect(await Post("/ActivoFijo/BackupsNas/Registrar",noHecha),"Permite documentar día sin copia y su motivo");
  Check(await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-1)&&b.Realizada==false&&b.ExisteCopia==false&&!b.EnNas),"Día sin copia no se marca como almacenado ni probado");
  var invalido=Control(hoy.AddDays(-2));invalido["ExisteCopia"]="false";invalido["Observaciones"]="No se generó el archivo";
  await Post("/ActivoFijo/BackupsNas/Registrar",invalido);Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-2)),"Rechaza declarar en NAS o probada una copia inexistente");
  invalido=Control(hoy.AddDays(-2));invalido["EliminadaNas"]="true";await Post("/ActivoFijo/BackupsNas/Registrar",invalido);
  Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-2)),"Rechaza copia simultáneamente montada y eliminada del NAS");
  invalido=Control(hoy.AddDays(-2));invalido["ResultadoPrueba"]="";await Post("/ActivoFijo/BackupsNas/Registrar",invalido);
  Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-2)),"Una prueba exige fecha y resultado documentado");
  invalido=Control(hoy.AddDays(-2));invalido["ResultadoVerificacion"]="";await Post("/ActivoFijo/BackupsNas/Registrar",invalido);
  Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-2)),"La verificación tiene resultado propio y no sustituye la prueba");
  await Post("/ActivoFijo/BackupsNas/Registrar",Control(hoy.AddDays(1)));Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia>hoy),"Rechaza registros de controles futuros");
  noHecha["FechaCopia"]=hoy.AddDays(-2).ToString("yyyy-MM-dd");noHecha["Observaciones"]="";await Post("/ActivoFijo/BackupsNas/Registrar",noHecha);
  Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-2)),"Una copia no realizada exige motivo");
  var edicion=new Dictionary<string,string>(completo){["Id"]=registro.Id.ToString(),["versionEntrada"]=V(registro.Version),["EnNas"]="false",["EliminadaNas"]="true",["EliminadaEquipo"]="true",["EliminadaServidorLocal"]="true",["Observaciones"]="Limpieza local; copia conservada en nube"};
  await Redirect(await Post("/ActivoFijo/BackupsNas/Editar",edicion),"Actualiza eliminación de NAS, equipo y servidor local");
  var cambiado=await Db.AfBackupsNas.AsNoTracking().SingleAsync(b=>b.Id==registro.Id);
  Check(!cambiado.EnNas&&cambiado.EnNube&&cambiado.EliminadaNas&&cambiado.EliminadaEquipo&&cambiado.EliminadaServidorLocal&&cambiado.ExisteCopia==true,"La eliminación local mantiene independiente la existencia en nube");
  await Post("/ActivoFijo/BackupsNas/Editar",edicion);Check(await Db.Auditoria.CountAsync(a=>a.Entidad=="AfBackupNas"&&a.Registro==registro.Id.ToString())==2,"Versión vencida no sobrescribe controles ni duplica el historial");
  var detalle=await Get("/ActivoFijo/BackupsNas/Detalle/"+registro.Id);Check(detalle.Contains("Historial de cambios")&&detalle.Contains("Eliminada del NAS")&&detalle.Contains("Limpieza local"),"Detalle muestra cambios, resultados y ubicaciones de la copia");
  origenForm["Id"]=origen.Id.ToString();origenForm["versionEntrada"]=V(origen.Version);origenForm["Activo"]="false";
  await Redirect(await Post("/ActivoFijo/BackupsNas/GuardarOrigen",origenForm),"Desactiva un origen sin borrar su historial");
  await Post("/ActivoFijo/BackupsNas/Registrar",Control(hoy.AddDays(-3)));Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==origen.Id&&b.FechaCopia==hoy.AddDays(-3)),"Origen inactivo no admite nuevos controles");
  edicion["versionEntrada"]=V(cambiado.Version);edicion["Observaciones"]="Corrección documentada con origen inactivo";
  await Redirect(await Post("/ActivoFijo/BackupsNas/Editar",edicion),"Permite corregir un control histórico de origen inactivo");
  var sinPermiso=await B.GetAsync("/ActivoFijo/BackupsNas/Origenes");Check(sinPermiso.StatusCode==HttpStatusCode.Forbidden||sinPermiso.Headers.Location?.ToString().Contains("AccesoDenegado")==true,"Configuración de orígenes respeta permisos del módulo");
  var extras=Enumerable.Range(0,20).Select(i=>new AfOrigenBackup{Nombre=Prefix+" Extra "+i.ToString("D2")}).ToList();Db.AfOrigenesBackup.AddRange(extras);await Db.SaveChangesAsync();
  foreach(var o in extras){var datos=JsonSerializer.Serialize(new AfBackupNas{OrigenId=o.Id,FechaCopia=hoy,Realizada=true,ExisteCopia=true});await Db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_AfBackupNas_RegistrarControl @UsuarioId={Usr},@Datos={datos}");}
  var p1=await Get("/ActivoFijo/BackupsNas?q="+Prefix);var p2=await Get("/ActivoFijo/BackupsNas?q="+Prefix+"&pagina=2");
  string[] Ids(string html)=>Regex.Matches(html,@"/BackupsNas/Detalle/(\d+)",RegexOptions.IgnoreCase).Select(m=>m.Groups[1].Value).ToArray();
  Check(Ids(p1).Length==15&&Ids(p2).Length==6&&Ids(p1).Intersect(Ids(p2)).Count()==0,"Control diario pagina en servidor de 15 sin duplicar ni perder registros");
  var origenes=await Get("/ActivoFijo/BackupsNas/Origenes?q="+Prefix);Check(Regex.Matches(origenes,@"Editar / cambiar estado").Count==15,"Configuración de orígenes también presenta páginas de 15");
  var filtrado=await Get("/ActivoFijo/BackupsNas?historial=true&q="+Prefix+"&estado=sin-copia");Check(Ids(filtrado).Length==1,"Historial filtra controles sin copia de otras fechas");
  await CopiasProgramadas(hoy);
  Db.AfOrigenesBackup.Add(new(){Nombre=Prefix+" Servidor para interfaz",Nas="NAS de pruebas",RutaNas="/nas/interfaz",RutaNube="nube/interfaz",RutaEquipo="equipo/interfaz",RutaServidorLocal="servidor/interfaz"});await Db.SaveChangesAsync();
 }
 private async Task<HttpResponseMessage> PostLista(string path,List<KeyValuePair<string,string>> datos){datos.Add(new("__RequestVerificationToken",Input(await A.GetStringAsync("/ActivoFijo/Sistemas"),"__RequestVerificationToken")));return await A.PostAsync(path,new FormUrlEncodedContent(datos));}
 /// <summary>Procedimiento real: copias programadas, control del día en un solo guardado y subida posterior al NAS.</summary>
 private async Task CopiasProgramadas(DateOnly hoy)
 {
  var ayer=hoy.AddDays(-1);var bitAyer=PresentacionBackup.Bit(ayer);
  async Task<AfOrigenBackup> Copia(string nombre,int dias,string? hora=null)
  {
   var f=new List<KeyValuePair<string,string>>{new("Nombre",Prefix+" "+nombre),new("Nas","NAS"),new("RutaNas","/copias/"+nombre),new("Activo","true"),new("HoraProgramada",hora??""),new("dias","0")};
   foreach(var d in PresentacionBackup.Dias.Where(d=>(dias&d.Bit)!=0))f.Add(new("dias",d.Bit.ToString()));
   await PostLista("/ActivoFijo/BackupsNas/GuardarOrigen",f);return (await Db.AfOrigenesBackup.AsNoTracking().SingleOrDefaultAsync(o=>o.Nombre==Prefix+" "+nombre))!;
  }
  Check(await Copia("PG sin días",0)==null,"Una copia programada exige al menos un día");
  var a=await Copia("PG A",bitAyer,"00:00");var b=await Copia("PG B",127,"02:30");var c=await Copia("PG C",127);var otroDia=await Copia("PG otro día",127&~bitAyer);
  Check(a.DiasSemana==bitAyer&&a.HoraProgramada==new TimeOnly(0,0)&&b.HoraProgramada==new TimeOnly(2,30)&&c.HoraProgramada==null,"Guarda días y hora de la copia programada");
  // Los demás orígenes de la prueba se apartan: la página del día muestra quince.
  var visibles=new[]{a.Id,b.Id,c.Id,otroDia.Id};await Db.AfOrigenesBackup.Where(o=>o.Nombre.StartsWith(Prefix)&&!visibles.Contains(o.Id)).ExecuteUpdateAsync(s=>s.SetProperty(o=>o.Activo,false));
  var ids=await Db.AfOrigenesBackup.AsNoTracking().Where(PresentacionBackup.DebioCorrer(ayer)).Select(o=>o.Id).ToListAsync();
  Check(ids.Contains(a.Id)&&ids.Contains(b.Id)&&ids.Contains(c.Id)&&!ids.Contains(otroDia.Id),"Solo pide las copias programadas para ese día de la semana");
  Check(!await Db.AfOrigenesBackup.Where(PresentacionBackup.DebioCorrer(hoy.AddDays(1))).AnyAsync(),"No pide copias de días que no han llegado");
  Dictionary<string,string> Dia(string notaC)=>new(){["fecha"]=ayer.ToString("yyyy-MM-dd"),
   ["filas[0].OrigenId"]=a.Id.ToString(),["filas[0].Resultado"]="nas",["filas[0].FechaSubidaNas"]=hoy.ToString("yyyy-MM-dd"),["filas[0].Nas"]="NAS",["filas[0].Ruta"]="/copias/a.bak",["filas[0].TamanoGb"]="12.5",["filas[0].Revisada"]="true",
   ["filas[1].OrigenId"]=b.Id.ToString(),["filas[1].Resultado"]="por-subir",["filas[1].FechaSubidaNas"]=hoy.ToString("yyyy-MM-dd"),
   ["filas[2].OrigenId"]=c.Id.ToString(),["filas[2].Resultado"]="fallida",["filas[2].Observaciones"]=notaC,
   ["filas[3].OrigenId"]=otroDia.Id.ToString(),["filas[3].Resultado"]=""};
  Task<List<AfBackupNas>> Guardadas()=>Db.AfBackupsNas.AsNoTracking().Where(x=>visibles.Contains(x.OrigenId!.Value)&&x.FechaCopia==ayer).ToListAsync();
  var rechazo=await Post("/ActivoFijo/BackupsNas/RegistrarDia",Dia(""));var html=WebUtility.HtmlDecode(await rechazo.Content.ReadAsStringAsync());
  Check(rechazo.StatusCode==HttpStatusCode.OK&&html.Contains("PG C: Indica por qué no se realizó"),"El error del control diario nombra la copia que lo causó");
  Check(html.Contains("/copias/a.bak"),"Tras un error conserva lo que se había escrito");
  Check((await Guardadas()).Count==0,"Si una copia falla la validación no se guarda ninguna");
  await Redirect(await Post("/ActivoFijo/BackupsNas/RegistrarDia",Dia("Servidor apagado")),"Guarda varias copias del día a la vez");
  var g=await Guardadas();var ga=g.Single(x=>x.OrigenId==a.Id);var gb=g.Single(x=>x.OrigenId==b.Id);var gc=g.Single(x=>x.OrigenId==c.Id);
  Check(g.Count==3&&ga.EnNas&&ga.FechaSubidaNas==hoy&&ga.TamanoGb==12.5m&&ga.EstadoVerificado,"Copia en el NAS conserva fecha de subida, tamaño y revisión");
  Check(gb.Realizada==true&&!gb.EnNas&&gb.FechaSubidaNas==null&&gc.Realizada==false&&gc.ExisteCopia==false,"Distingue la copia sin subir de la que no se generó");
  var pendientes=await Get("/ActivoFijo/BackupsNas?historial=true&estado=por-subir&q="+Prefix+" PG");Check(pendientes.Contains(Prefix+" PG B</strong>")&&!pendientes.Contains(Prefix+" PG A</strong>")&&!pendientes.Contains(Prefix+" PG C</strong>"),"Lista solo las copias que faltan por subir");
  var subir=new Dictionary<string,string>{["id"]=gb.Id.ToString(),["versionEntrada"]=V(gb.Version),["historial"]="true"};
  await Post("/ActivoFijo/BackupsNas/MarcarSubida",subir);await Post("/ActivoFijo/BackupsNas/MarcarSubida",subir);
  gb=(await Guardadas()).Single(x=>x.OrigenId==b.Id);Check(gb.EnNas&&gb.FechaSubidaNas==hoy&&gb.Ruta=="/copias/PG B"&&await Db.Auditoria.CountAsync(x=>x.Entidad=="AfBackupNas"&&x.Registro==gb.Id.ToString())==2,"Marcar subida al NAS usa la ruta configurada y se audita una sola vez");
  var panel=await Get("/ActivoFijo/BackupsNas?fecha="+ayer.ToString("yyyy-MM-dd"));Check(panel.Contains("Últimos 7 días")||WebUtility.HtmlDecode(panel).Contains("Últimos 7 días"),"El control diario resume los últimos siete días");
 }
}
