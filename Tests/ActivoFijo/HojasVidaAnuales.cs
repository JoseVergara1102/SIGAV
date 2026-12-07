using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;

public partial class EscenarioAf
{
 public async Task HojasVidaAnuales()
 {
  await Preparar();await Equipos();
  var actual=ActivoFijoService.Hoy.Year;var anterior=actual-1;var siguiente=actual+1;
  AfMovimiento Movimiento(string motivo,DateTimeOffset fecha)=>new(){EquipoId=E1,UsuarioId=Usr,Tipo=TipoMovimientoAf.Actualizacion,Motivo=Prefix+motivo,Antes="{}",Despues="{}",Fecha=fecha};
  var antes=Movimiento(" LIMITE_ANTERIOR",new DateTimeOffset(actual,1,1,4,59,59,TimeSpan.Zero));
  var inicio=Movimiento(" LIMITE_ACTUAL",new DateTimeOffset(actual,1,1,5,0,0,TimeSpan.Zero));
  var futuro=Movimiento(" MOVIMIENTO_SIGUIENTE",new DateTimeOffset(siguiente,1,1,5,0,0,TimeSpan.Zero));
  Db.AfMovimientos.AddRange(antes,inicio,futuro);
  AfMantenimiento Orden(string nombre,DateOnly fecha,DateOnly? cierre,decimal costo)=>new(){EquipoId=E1,RegistradoPorId=Usr,Tecnico="Técnico",Descripcion=Prefix+nombre,Programada=fecha,Inicio=fecha,Cierre=cierre,Costo=costo,Estado=cierre.HasValue?EstadoMantenimientoAf.Finalizado:EstadoMantenimientoAf.Programado,Diagnostico="Diagnóstico "+nombre,Trabajo="Trabajo "+nombre,Pruebas="Pruebas "+nombre};
  var previa=Orden(" ORDEN_ANTERIOR",new DateOnly(anterior,1,2),new DateOnly(anterior,1,3),100);
  var cruce=Orden(" ORDEN_CRUZA_ANIO",new DateOnly(anterior,12,31),new DateOnly(actual,1,2),400);
  var proxima=Orden(" ORDEN_SIGUIENTE",new DateOnly(siguiente,1,2),null,0);
  Db.AfMantenimientos.AddRange(previa,cruce,proxima);await Db.SaveChangesAsync();
  var porDefecto=await Get("/ActivoFijo/Equipos/Detalle/"+E1);
  Check(porDefecto.Contains("Año "+actual)&&porDefecto.Contains(Prefix+" LIMITE_ACTUAL")&&!porDefecto.Contains(Prefix+" LIMITE_ANTERIOR")&&!porDefecto.Contains(Prefix+" MOVIMIENTO_SIGUIENTE"),"Hoja de vida abre por defecto el año actual con límite local de Colombia");
  Check(porDefecto.Contains("periodo="+actual)&&porDefecto.Contains("Ver hoja de vida completa"),"Selector anual y enlace de impresión conservan el período");
  var pasada=await Get($"/ActivoFijo/Equipos/Detalle/{E1}?periodo={anterior}");
  Check(pasada.Contains(Prefix+" LIMITE_ANTERIOR")&&!pasada.Contains(Prefix+" LIMITE_ACTUAL")&&!pasada.Contains(Prefix+" MOVIMIENTO_SIGUIENTE"),"Corte anterior excluye movimientos de otros años");
  Check(pasada.Contains("Diagnóstico  ORDEN_ANTERIOR")&&pasada.Contains("Diagnóstico  ORDEN_CRUZA_ANIO"),"Orden que cruza años conserva programación y cierre consultables");
  var nueva=await Get($"/ActivoFijo/Equipos/Detalle/{E1}?periodo={siguiente}");
  Check(nueva.Contains("Diagnóstico  ORDEN_SIGUIENTE")&&!nueva.Contains("Diagnóstico  ORDEN_ANTERIOR"),"Siguiente año tiene su propio corte sin mezclar intervenciones previas");
  var impresa=await Get($"/ActivoFijo/Equipos/Hoja/{E1}?periodo={anterior}");
  Check(impresa.Contains("Año "+anterior)&&impresa.Contains(Prefix+" LIMITE_ANTERIOR")&&!impresa.Contains(Prefix+" LIMITE_ACTUAL"),"Impresión respeta el corte elegido");
  var completa=await Get($"/ActivoFijo/Equipos/Detalle/{E1}?periodo=todos");
  Check(completa.Contains(Prefix+" LIMITE_ANTERIOR")&&completa.Contains(Prefix+" LIMITE_ACTUAL")&&completa.Contains(Prefix+" MOVIMIENTO_SIGUIENTE"),"Hoja completa reúne movimientos de todos los años");
  var vacia=await Get($"/ActivoFijo/Equipos/Detalle/{E1}?periodo={anterior-5}");
  Check(vacia.Contains("Sin movimientos registrados en este período.")&&vacia.Contains("Ficha técnica"),"Año sin actividad conserva ficha y explica que no tiene movimientos");
  foreach(var valor in new[]{"1899","2101","incorrecto"}){
   Check((await A.GetAsync($"/ActivoFijo/Equipos/Detalle/{E1}?periodo={valor}")).StatusCode==HttpStatusCode.BadRequest,"Período inválido rechazado: "+valor);
   Check((await A.GetAsync($"/ActivoFijo/Equipos/Hoja/{E1}?periodo={valor}")).StatusCode==HttpStatusCode.BadRequest,"Impresión rechaza período inválido: "+valor);
  }
  var denegada=await B.GetAsync($"/ActivoFijo/Equipos/Detalle/{E1}?periodo=todos");
  Check(denegada.StatusCode==HttpStatusCode.Forbidden||denegada.StatusCode==HttpStatusCode.Redirect&&denegada.Headers.Location!.ToString().Contains("AccesoDenegado"),"Hoja completa conserva el control de acceso");
  var volumen=Enumerable.Range(0,1005).Select(n=>Movimiento(" VOLUMEN_"+n,new DateTimeOffset(anterior,6,1,12,0,0,TimeSpan.FromHours(-5)))).ToList();
  Db.AfMovimientos.AddRange(volumen);await Db.SaveChangesAsync();
  var sinLimite=await Get($"/ActivoFijo/Equipos/Hoja/{E1}?periodo=todos");
  Check(sinLimite.Contains(Prefix+" VOLUMEN_0")&&sinLimite.Contains(Prefix+" VOLUMEN_1004")&&sinLimite.Contains(Prefix+" MOVIMIENTO_SIGUIENTE"),"Hoja completa incluye historial que supera los antiguos 1000 movimientos");
  Db.ChangeTracker.Clear();Check(await Db.AfMovimientos.AnyAsync(m=>m.Id==antes.Id)&&await Db.AfMovimientos.AnyAsync(m=>m.Id==futuro.Id),"Consultar cortes no altera ni elimina movimientos históricos");
  var muestra=new EquipoDetalle{Equipo=await Eq(E1),CostoMantenimientoAcumulado=0,Mantenimientos=[previa,cruce,proxima]};
  CorteHojaVidaAf.Aplicar(muestra,actual);
  Check(muestra.OrdenesFinalizadas==1&&muestra.CostoMantenimientoAcumulado==400,"Costo anual usa fecha de cierre y excluye otros ejercicios");
 }
}
