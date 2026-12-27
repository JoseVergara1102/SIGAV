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
  Db.AfOrigenesBackup.Add(new(){Nombre=Prefix+" Servidor para interfaz",Nas="NAS de pruebas",RutaNas="/nas/interfaz",RutaNube="nube/interfaz",RutaEquipo="equipo/interfaz",RutaServidorLocal="servidor/interfaz"});await Db.SaveChangesAsync();
 }
}
