using Sigav.Areas.ActivoFijo.Models;
using System.Globalization;

namespace Sigav.Services.ActivoFijo;

public static class CorteHojaVidaAf
{
 private static readonly TimeSpan Zona=TimeSpan.FromHours(-5);
 public static bool Resolver(string? periodo,out int? anio)
 {
  anio=ActivoFijoService.Hoy.Year;
  if(string.IsNullOrWhiteSpace(periodo))return true;
  if(periodo=="todos"){anio=null;return true;}
  if(int.TryParse(periodo,NumberStyles.None,CultureInfo.InvariantCulture,out var valor)&&valor is >=1900 and <=2100){anio=valor;return true;}
  return false;
 }

 public static void Aplicar(EquipoDetalle d,int? anio)
 {
  d.Anio=anio;
  var actual=ActivoFijoService.Hoy.Year;
  var anios=new HashSet<int>{actual,Math.Min(actual+1,2100),d.Equipo.FechaRegistro.ToOffset(Zona).Year};
  void Dia(DateOnly? fecha){if(fecha.HasValue)anios.Add(fecha.Value.Year);}
  void Momento(DateTimeOffset? fecha){if(fecha.HasValue)anios.Add(fecha.Value.ToOffset(Zona).Year);}
  foreach(var x in d.Movimientos)Momento(x.Fecha);
  foreach(var x in d.Componentes)Momento(x.Fecha);
  foreach(var x in d.Mantenimientos){Dia(x.Programada);Dia(x.Inicio);Dia(x.Cierre);}
  foreach(var x in d.Planes)Dia(x.ProximaFecha);
  foreach(var x in d.Incidencias){Momento(x.Fecha);Momento(x.Resuelta);}
  foreach(var x in d.Software){Dia(x.Fecha);Dia(x.FechaRetiro);}
  foreach(var x in d.Adjuntos)Momento(x.Fecha);
  foreach(var x in d.Bajas){Momento(x.Fecha);Momento(x.Resolucion);}
  foreach(var x in d.Salidas){Dia(x.FechaSalida);Dia(x.FechaRetorno);}
  foreach(var x in d.Controles)Dia(x.Fecha);
  foreach(var x in d.Eventos){Dia(x.Fecha);Momento(x.Cierre);}
  foreach(var x in d.Capacitaciones)Dia(x.Fecha);
  foreach(var x in d.Contratos){Dia(x.Contrato.Inicio);Dia(x.Contrato.Fin);}
  foreach(var x in d.Aceptaciones){Momento(x.Creada);Momento(x.Respondida);}
  foreach(var x in d.VerificacionesSoftware)Momento(x.Fecha);
  if(anio.HasValue)anios.Add(anio.Value);
  var minimo=Math.Clamp(anios.Min(),1900,2100);var maximo=Math.Clamp(anios.Max(),minimo,2100);
  d.AniosDisponibles=Enumerable.Range(minimo,maximo-minimo+1).Reverse().ToList();
  if(anio.HasValue)
  {
   var desde=new DateOnly(anio.Value,1,1);var hasta=desde.AddYears(1);
   bool EnAnio(DateOnly? f)=>f.HasValue&&f.Value>=desde&&f.Value<hasta;
   bool EnAnioLocal(DateTimeOffset? f)=>f.HasValue&&f.Value.ToOffset(Zona).Year==anio.Value;
   d.Movimientos=d.Movimientos.Where(x=>EnAnioLocal(x.Fecha)).ToList();
   d.Componentes=d.Componentes.Where(x=>EnAnioLocal(x.Fecha)).ToList();
   var ordenesConMovimiento=d.Movimientos.Where(x=>x.OrdenId.HasValue).Select(x=>x.OrdenId!.Value).ToHashSet();
   d.Mantenimientos=d.Mantenimientos.Where(x=>EnAnio(x.Programada)||EnAnio(x.Inicio)||EnAnio(x.Cierre)||ordenesConMovimiento.Contains(x.Id)).ToList();
   d.Planes=d.Planes.Where(x=>EnAnio(x.ProximaFecha)).ToList();
   d.Incidencias=d.Incidencias.Where(x=>EnAnioLocal(x.Fecha)||EnAnioLocal(x.Resuelta)).ToList();
   d.Software=d.Software.Where(x=>x.Fecha<hasta&&(!x.FechaRetiro.HasValue||x.FechaRetiro.Value>=desde)).ToList();
   d.Adjuntos=d.Adjuntos.Where(x=>EnAnioLocal(x.Fecha)).ToList();
   d.Bajas=d.Bajas.Where(x=>EnAnioLocal(x.Fecha)||EnAnioLocal(x.Resolucion)).ToList();
   d.Salidas=d.Salidas.Where(x=>x.FechaSalida<hasta&&(!x.FechaRetorno.HasValue||x.FechaRetorno.Value>=desde)).ToList();
   d.Controles=d.Controles.Where(x=>EnAnio(x.Fecha)).ToList();
   d.Eventos=d.Eventos.Where(x=>EnAnio(x.Fecha)||EnAnioLocal(x.Cierre)).ToList();
   d.Capacitaciones=d.Capacitaciones.Where(x=>EnAnio(x.Fecha)).ToList();
   d.Contratos=d.Contratos.Where(x=>x.Contrato.Inicio<hasta&&x.Contrato.Fin>=desde).ToList();
   d.Aceptaciones=d.Aceptaciones.Where(x=>EnAnioLocal(x.Creada)||EnAnioLocal(x.Respondida)).ToList();
   d.VerificacionesSoftware=d.VerificacionesSoftware.Where(x=>EnAnioLocal(x.Fecha)).ToList();
  }
  if(d.CostoMantenimientoAcumulado.HasValue)
  {
   var cerradas=d.Mantenimientos.Where(x=>x.Estado==EstadoMantenimientoAf.Finalizado&&x.Cierre.HasValue&&x.Cierre.Value<=ActivoFijoService.Hoy&&(!anio.HasValue||x.Cierre.Value.Year==anio.Value)).ToList();
   d.CostoMantenimientoAcumulado=cerradas.Sum(x=>x.Costo);d.OrdenesFinalizadas=cerradas.Count;
  }
 }
}
