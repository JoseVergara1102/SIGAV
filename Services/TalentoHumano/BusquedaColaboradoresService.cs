using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class BusquedaColaboradoresService(SigavSeguridadContext db,NavegacionService nav)
{
 private static readonly HashSet<string> Modulos=["th.empleados","th.contratos","th.documentos","th.capacitaciones","th.vencimientos","th.turnos","th.ausentismo","th.novedades","th.vacaciones","th.prestamos","th.certificados","th.elecciones","th.evaluaciones","th.induccion","af.sistemas.inventario","af.sistemas.movimientos","af.sistemas.conteos"];
 public async Task<bool> Autorizado(string modulo)=>(modulo is "th.comunicaciones" or "th.integral" or "th.habilitacion" or "th.candidatos"||ProcesosTalentoIntegral.Todos.Any(p=>p.Modulo==modulo)||FormatosInstitucionalesTh.Todos.Any(f=>f.Modulo==modulo)||Modulos.Contains(modulo)||Modulos.Contains(modulo.Replace("af.mantenimiento.","af.sistemas.").Replace("af.biomedica.","af.sistemas.")))&&await nav.PuedeAsync(modulo);
 public IQueryable<ThEmpleado> Consulta(bool activos,bool cuenta)=>db.ThEmpleados.AsNoTracking().Where(e=>(!activos||e.Activo)&&(!cuenta||(e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado)));
 public static IQueryable<ColaboradorOpcion> Opciones(IQueryable<ThEmpleado> consulta,bool usuario)=>consulta.Select(e=>new ColaboradorOpcion(usuario?e.UsuarioId!.Value:e.Id,e.Nombres+" "+e.Apellidos,e.TipoIdentificacion.codigo+" "+e.NumeroIdentificacion,e.Cargo==null?"Cargo pendiente":e.Cargo.Nombre,e.Dependencia==null?null:e.Dependencia.Sede.Nombre+" · "+e.Dependencia.Nombre,e.Activo));
}
