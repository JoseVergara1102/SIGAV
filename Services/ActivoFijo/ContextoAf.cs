using Sigav.Areas.ActivoFijo.Models;
using Sigav.Security;
namespace Sigav.Services.ActivoFijo;
public class ContextoAf(IHttpContextAccessor http)
{
 public EspecialidadAf Especialidad=>Resolver(http.HttpContext)??EspecialidadAf.Sistemas;
 public bool EsSistemas=>Especialidad==EspecialidadAf.Sistemas;
 public bool EsBiomedica=>Especialidad==EspecialidadAf.Biomedica;
 public string Nombre=>Especialidad==EspecialidadAf.Biomedica?"Biomédica":Especialidad.ToString();
 public string Codigo=>"af."+(Especialidad==EspecialidadAf.Biomedica?"biomedica":Especialidad.ToString().ToLowerInvariant());
 public string Prefijo=>Especialidad==EspecialidadAf.Biomedica?"BIO":Especialidad==EspecialidadAf.Mantenimiento?"MNT":"SIS";
 public static EspecialidadAf? Resolver(HttpContext? c)
 {
  if(c==null||!string.Equals(c.GetRouteValue("area")?.ToString(),"ActivoFijo",StringComparison.OrdinalIgnoreCase))return null;
  var codigo=c.GetEndpoint()?.Metadata.GetOrderedMetadata<ModuloAttribute>().LastOrDefault()?.Codigo;
  if(c.GetRouteValue("controller")?.ToString()=="EquiposBusqueda")codigo=c.Request.Query["modulo"].ToString();
  if(codigo?.StartsWith("af.biomedica",StringComparison.Ordinal)==true)return EspecialidadAf.Biomedica;
  if(codigo?.StartsWith("af.mantenimiento",StringComparison.Ordinal)==true)return EspecialidadAf.Mantenimiento;
  if(codigo?.StartsWith("af.sistemas",StringComparison.Ordinal)==true)return EspecialidadAf.Sistemas;
  return null;
 }
 public static string Permiso(string codigo,HttpContext? c)
 {
  var ambito=Resolver(c);return codigo.StartsWith("af.sistemas.",StringComparison.Ordinal)&&ambito is EspecialidadAf.Mantenimiento or EspecialidadAf.Biomedica
   ?codigo.Replace("af.sistemas.",ambito==EspecialidadAf.Biomedica?"af.biomedica.":"af.mantenimiento."):codigo;
 }
 public static readonly string[] Compartidos=["Salidas","Administracion","Equipos","Movimientos","Mantenimientos","Incidencias","Inventarios","Documentos","Bajas","Etiquetas","Importaciones","Catalogos","Reportes","Controles","Eventos","Repuestos","Contratos","Capacitaciones"];
 public string Controlador(string nombre)=>EsSistemas||!Compartidos.Contains(nombre)?nombre:nombre+Especialidad.ToString();
 public static string? ControladorBase(string nombre)=>Compartidos.FirstOrDefault(n=>nombre==n+"Mantenimiento"||nombre==n+"Biomedica")??(nombre is "Mantenimiento" or "Biomedica"?"Sistemas":null);
}
