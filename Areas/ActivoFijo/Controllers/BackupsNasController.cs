using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;

[Modulo("af.sistemas.backups")]
public class BackupsNasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService reportero,ILogger<BackupsNasController> logger):AfController(db,nav,af,reportero,logger)
{
 private async Task OpcionesOrigen(int? actual=null,bool historial=false)=>ViewBag.Origenes=await Db.AfOrigenesBackup.AsNoTracking().Where(o=>historial||o.Activo||o.Id==actual).OrderBy(o=>o.Nombre).ToListAsync();
 private static SqlParameter VersionSql(string? entrada,bool obligatoria)
 {
  byte[]? bytes=null;
  if(obligatoria){try{bytes=Convert.FromBase64String(entrada??"");}catch(FormatException){throw new ReglaThException("Recarga el formulario antes de guardar.");}if(bytes.Length!=8)throw new ReglaThException("Recarga el formulario antes de guardar.");}
  return new SqlParameter("versionControl",SqlDbType.Binary,8){Value=(object?)bytes??DBNull.Value};
 }
 [HttpGet] public Task<IActionResult> Index(DateOnly? fecha,bool historial=false,string? q=null,DateOnly? desde=null,DateOnly? hasta=null,int? origenId=null,string? estado=null,int pagina=1)=>Listado(fecha,historial,q,desde,hasta,origenId,estado,pagina,null);
 private async Task<IActionResult> Listado(DateOnly? fecha,bool historial=false,string? q=null,DateOnly? desde=null,DateOnly? hasta=null,int? origenId=null,string? estado=null,int pagina=1,List<ControlCopiaDia>? capturadas=null)
 {
  var dia=fecha??ActivoFijoService.Hoy;pagina=Math.Clamp(pagina,1,100000);q=string.IsNullOrWhiteSpace(q)?null:q.Trim();
  var consulta=Db.AfBackupsNas.AsNoTracking().Where(b=>(historial||b.FechaCopia==dia)&&(origenId==null||b.OrigenId==origenId)&&(q==null||b.Origen.Contains(q)||b.Nas.Contains(q)||b.Ruta.Contains(q))&&(!historial||desde==null||b.FechaCopia>=desde)&&(!historial||hasta==null||b.FechaCopia<=hasta));
  consulta=estado switch{"sin-copia"=>consulta.Where(b=>b.ExisteCopia==false||b.Realizada==false),"sin-verificar"=>consulta.Where(b=>!b.EstadoVerificado),"sin-probar"=>consulta.Where(b=>!b.PruebaRealizada),"por-subir"=>consulta.Where(PresentacionBackup.PorSubir),"nas"=>consulta.Where(b=>b.EnNas),"nube"=>consulta.Where(b=>b.EnNube),"eliminada-nas"=>consulta.Where(b=>b.EliminadaNas),_=>consulta};
  var total=await consulta.CountAsync();pagina=Math.Min(pagina,Math.Max(1,(total+14)/15));
  ViewBag.Fecha=dia;ViewBag.Historial=historial;ViewBag.Q=q;ViewBag.Desde=desde;ViewBag.Hasta=hasta;ViewBag.OrigenId=origenId;ViewBag.Estado=estado;ViewBag.Total=total;ViewBag.Pagina=pagina;
  var delDia=Db.AfBackupsNas.AsNoTracking().Where(b=>b.FechaCopia==dia);
  ViewBag.Registrados=await delDia.CountAsync();ViewBag.Realizados=await delDia.CountAsync(b=>b.Realizada==true);ViewBag.EnNas=await delDia.CountAsync(b=>b.EnNas);ViewBag.PorSubir=await Db.AfBackupsNas.CountAsync(PresentacionBackup.PorSubir);ViewBag.SinCopia=await delDia.CountAsync(b=>b.ExisteCopia==false||b.Realizada==false);
  var pendientes=Db.AfOrigenesBackup.AsNoTracking().Where(PresentacionBackup.DebioCorrer(dia)).Where(o=>!Db.AfBackupsNas.Any(b=>b.OrigenId==o.Id&&b.FechaCopia==dia));
  ViewBag.TotalPendientes=await pendientes.CountAsync();ViewBag.Pendientes=await pendientes.OrderBy(o=>o.HoraProgramada).ThenBy(o=>o.Nombre).Take(15).ToListAsync();
  ViewBag.Capturadas=capturadas??[];await OpcionesOrigen(historial:true);
  if(!historial)await Semana(dia);
  return View("Index",await consulta.OrderByDescending(b=>b.FechaCopia).ThenBy(b=>b.Origen).ThenBy(b=>b.Id).Skip((pagina-1)*15).Take(15).ToListAsync());
 }
 private async Task Semana(DateOnly dia)
 {
  var inicio=dia.AddDays(-6);
  var controles=await Db.AfBackupsNas.AsNoTracking().Where(b=>b.FechaCopia>=inicio&&b.FechaCopia<=dia).OrderBy(b=>b.Id).ToListAsync();
  ViewBag.Semana=controles.Where(b=>b.OrigenId!=null).GroupBy(b=>(b.OrigenId!.Value,b.FechaCopia)).ToDictionary(g=>g.Key,g=>g.Last());
 }
 private async Task GuardarControl(AfBackupNas x,string? versionEntrada)
 {
  var version=VersionSql(versionEntrada,x.Id>0);var datos=JsonSerializer.Serialize(x);
  await Db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_AfBackupNas_RegistrarControl @Id={x.Id},@Version={version},@UsuarioId={Nav.UsuarioId},@Datos={datos}");
 }
 /// <summary>Guarda de una vez el resultado de las copias programadas del día: todas o ninguna.</summary>
 [HttpPost,Permiso(AccionPermiso.Crear)] public async Task<IActionResult> RegistrarDia(DateOnly fecha,List<ControlCopiaDia> filas)
 {
  var marcadas=filas.Where(f=>!string.IsNullOrEmpty(f.Resultado)).ToList();
  if(ModelState.IsValid)
  {
   var nombre="";
   try
   {
    if(marcadas.Count==0)throw new ReglaThException("Indica el resultado de al menos una copia.");
    var ids=marcadas.Select(f=>f.OrigenId).ToList();var origenes=await Db.AfOrigenesBackup.AsNoTracking().Where(o=>ids.Contains(o.Id)).ToDictionaryAsync(o=>o.Id);
    await using var tx=await Db.Database.BeginTransactionAsync();
    foreach(var f in marcadas)
    {
     if(!origenes.TryGetValue(f.OrigenId,out var o))throw new ReglaThException("Una de las copias ya no está configurada. Recarga la página.");
     nombre=o.Nombre+": ";
     if(f.Resultado is not (ControlCopiaDia.EnNas or ControlCopiaDia.PorSubir or ControlCopiaDia.Fallida))throw new ReglaThException("Selecciona un resultado de la lista.");
     var generada=f.Resultado!=ControlCopiaDia.Fallida;var enNas=f.Resultado==ControlCopiaDia.EnNas;var revisada=generada&&f.Revisada;
     await GuardarControl(new AfBackupNas{OrigenId=o.Id,FechaCopia=fecha,Realizada=generada,ExisteCopia=generada,EnNas=enNas,FechaSubidaNas=enNas?f.FechaSubidaNas:null,TamanoGb=generada?f.TamanoGb??0:0,
      Nas=f.Nas??"",Ruta=f.Ruta??"",Observaciones=f.Observaciones,EstadoVerificado=revisada,Verificada=revisada?ActivoFijoService.Hoy:null,ResultadoVerificacion=revisada?"Archivo revisado sin novedad.":null},null);
    }
    await tx.CommitAsync();
    TempData["Mensaje"]=marcadas.Count==1?"Control de 1 copia guardado.":$"Control de {marcadas.Count} copias guardado.";return RedirectToAction(nameof(Index),new{fecha=fecha.ToString("yyyy-MM-dd")});
   }catch(SqlException ex)when(ex.Number==50001){Error(new ReglaThException(nombre+ex.Message));}catch(ReglaThException ex){Error(new ReglaThException(nombre+ex.Message));}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  }
  return await Listado(fecha,capturadas:filas);
 }
 /// <summary>Paso final del procedimiento: la copia ya generada quedó en el NAS.</summary>
 [HttpPost,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> MarcarSubida(int id,string? versionEntrada,bool historial=false)
 {
  var x=await Db.AfBackupsNas.AsNoTracking().Where(PresentacionBackup.PorSubir).SingleOrDefaultAsync(b=>b.Id==id);
  if(x==null)TempData["Error"]="Esa copia ya no está pendiente de subir al NAS.";
  else try
  {
   x.EnNas=true;x.FechaSubidaNas=ActivoFijoService.Hoy;await GuardarControl(x,versionEntrada);TempData["Mensaje"]="Copia de "+x.Origen+" del "+x.FechaCopia.ToString("dd/MM/yyyy")+" marcada en el NAS.";
  }catch(SqlException ex)when(ex.Number==50001){TempData["Error"]=ex.Message;}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return historial||x==null?RedirectToAction(nameof(Index),new{historial=true,estado="por-subir"}):RedirectToAction(nameof(Index),new{fecha=x.FechaCopia.ToString("yyyy-MM-dd")});
 }
 [HttpGet,Permiso(AccionPermiso.Crear)] public async Task<IActionResult> Registrar(int? origenId,DateOnly? fecha)
 {
  var x=new AfBackupNas{FechaCopia=fecha??ActivoFijoService.Hoy};
  if(origenId.HasValue){var o=await Db.AfOrigenesBackup.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==origenId&&o.Activo);if(o==null)return NotFound();x.OrigenId=o.Id;x.Nas=o.Nas??"";x.Ruta=o.RutaNas??"";x.RutaNube=o.RutaNube;x.RutaEquipo=o.RutaEquipo;x.RutaServidorLocal=o.RutaServidorLocal;}
  await OpcionesOrigen();return View("Registrar",x);
 }
 [HttpGet,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(int id)
 {
  var x=await Db.AfBackupsNas.AsNoTracking().SingleOrDefaultAsync(b=>b.Id==id);if(x==null)return NotFound();await OpcionesOrigen(x.OrigenId);return View("Registrar",x);
 }
 [HttpPost,Permiso(AccionPermiso.Crear)] public Task<IActionResult> Registrar([Bind("OrigenId,FechaCopia,Realizada,ExisteCopia,EstadoVerificado,PruebaRealizada,EnNas,FechaSubidaNas,EnNube,EliminadaNas,EliminadaEquipo,EliminadaServidorLocal,Nas,Ruta,RutaNube,RutaEquipo,RutaServidorLocal,Verificada,FechaPrueba,ResultadoVerificacion,ResultadoPrueba,Observaciones,Tipo,TamanoGb,ConservarHasta")]AfBackupNas x)=>Guardar(x,null);
 [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Editar([Bind("Id,OrigenId,FechaCopia,Realizada,ExisteCopia,EstadoVerificado,PruebaRealizada,EnNas,FechaSubidaNas,EnNube,EliminadaNas,EliminadaEquipo,EliminadaServidorLocal,Nas,Ruta,RutaNube,RutaEquipo,RutaServidorLocal,Verificada,FechaPrueba,ResultadoVerificacion,ResultadoPrueba,Observaciones,Tipo,TamanoGb,ConservarHasta")]AfBackupNas x,string versionEntrada)=>Guardar(x,versionEntrada);
 private async Task<IActionResult> Guardar(AfBackupNas x,string? versionEntrada)
 {
  if(ModelState.IsValid)try
  {
   await GuardarControl(x,versionEntrada);
   TempData["Mensaje"]="Control diario guardado. Los cambios quedaron registrados en el historial.";return RedirectToAction(nameof(Index),new{fecha=x.FechaCopia.ToString("yyyy-MM-dd")});
  }catch(SqlException ex)when(ex.Number==50001){Error(new ReglaThException(ex.Message));}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  x.Version=Convert.TryFromBase64String(versionEntrada??"",new byte[8],out var len)&&len==8?Convert.FromBase64String(versionEntrada!):[];await OpcionesOrigen(x.OrigenId);return View("Registrar",x);
 }
 [HttpGet] public async Task<IActionResult> Detalle(int id,int pagina=1)
 {
  var x=await Db.AfBackupsNas.AsNoTracking().Include(b=>b.Usuario).SingleOrDefaultAsync(b=>b.Id==id);if(x==null)return NotFound();
  var registro=id.ToString();var historial=Db.Auditoria.AsNoTracking().Where(a=>a.Entidad=="AfBackupNas"&&a.Registro==registro);var total=await historial.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
  ViewBag.Historial=await historial.OrderByDescending(a=>a.Id).Skip((pagina-1)*15).Take(15).ToListAsync();ViewBag.Pagina=pagina;ViewBag.Total=total;return View(x);
 }
 [HttpGet,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Origenes(int? id,string? q,int pagina=1)
 {
  var x=id.HasValue?await Db.AfOrigenesBackup.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id):new AfOrigenBackup();if(x==null)return NotFound();return await VistaOrigenes(x,q,pagina);
 }
 private async Task<IActionResult> VistaOrigenes(AfOrigenBackup x,string? q,int pagina)
 {
  var consulta=Db.AfOrigenesBackup.AsNoTracking().Where(o=>q==null||o.Nombre.Contains(q));var total=await consulta.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
  ViewBag.Entrada=x;ViewBag.Q=q;ViewBag.Pagina=pagina;ViewBag.Total=total;
  return View("Origenes",await consulta.OrderBy(o=>o.Nombre).ThenBy(o=>o.Id).Skip((pagina-1)*15).Take(15).ToListAsync());
 }
 [HttpPost,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> GuardarOrigen([Bind("Id,Nombre,Descripcion,Nas,RutaNas,RutaNube,RutaEquipo,RutaServidorLocal,HoraProgramada,Activo")]AfOrigenBackup x,string? versionEntrada,int[]? dias=null)
 {
  if(dias is {Length:>0})x.DiasSemana=dias.Aggregate(0,(suma,d)=>suma|d);
  if(ModelState.IsValid)try
  {
   var version=VersionSql(versionEntrada,x.Id>0);var datos=JsonSerializer.Serialize(x);
   await Db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_AfOrigenBackup_Guardar @Id={x.Id},@Version={version},@UsuarioId={Nav.UsuarioId},@Datos={datos}");
   TempData["Mensaje"]="Copia programada guardada.";return RedirectToAction(nameof(Origenes));
  }catch(SqlException ex)when(ex.Number==50001){Error(new ReglaThException(ex.Message));}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  x.Version=Convert.TryFromBase64String(versionEntrada??"",new byte[8],out var len)&&len==8?Convert.FromBase64String(versionEntrada!):[];return await VistaOrigenes(x,null,1);
 }
}
