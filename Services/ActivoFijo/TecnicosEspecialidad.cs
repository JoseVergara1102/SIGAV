using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.Tickets;
namespace Sigav.Services.ActivoFijo;
public record TecnicoEspecialidad(int UsuarioId,string Nombre);
/// <summary>Cuentas que pueden ejecutar órdenes de Mantenimiento o Biomédica. Se definen por los permisos del rol, no por su nombre.</summary>
public static class TecnicosEspecialidad
{
 /// <summary>Colaboradores de Sistemas que pueden ser responsables de una orden: cuenta activa con rol Sistemas, Coordinador o Auxiliar.</summary>
 public static IQueryable<Sigav.Areas.TalentoHumano.Models.ThEmpleado> Sistemas(SigavSeguridadContext db)=>db.ThEmpleados.Where(e=>e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado&&(e.Usuario.Rol.nombre=="Sistemas"||e.Usuario.Rol.nombre=="Coordinador de Sistemas"||e.Usuario.Rol.nombre=="Auxiliar de Sistemas"));
 public static async Task<List<TecnicoEspecialidad>> Consultar(SigavSeguridadContext db,EspecialidadAf especialidad,int actual)
 {
  var modulo=SincronizacionGestion.Prefijo(SincronizacionGestion.Codigo(especialidad))+".mantenimientos";
  // Las cuentas administradoras no se ofrecen como personal técnico, salvo que asignen la orden a su propia cuenta.
  return await db.Usuarios.AsNoTracking().Where(u=>u.estado&&u.Rol.estado&&(u.Rol.nombre!="Administrador"||u.idCliente==actual)&&db.Permisos.Any(p=>p.RolId==u.idRol&&p.Modulo.Codigo==modulo&&p.Consultar&&p.Editar))
   .OrderBy(u=>u.nombre??u.usuario).Select(u=>new TecnicoEspecialidad(u.idCliente,u.nombre??u.usuario)).ToListAsync();
 }
 /// <summary>Lista de comprobación inicial de una orden sin plan preventivo. Un plan conserva sus propias actividades.</summary>
 public static string[] Actividades(EspecialidadAf especialidad)=>especialidad switch
 {
  EspecialidadAf.Biomedica=>["Inspección física, limpieza y estado de accesorios","Verificación de cable, clavija, conexiones y alimentación","Prueba funcional, de alarmas e indicadores","Comparación de parámetros con el manual o la referencia técnica del equipo","Entrega al servicio en condiciones de uso"],
  EspecialidadAf.Mantenimiento=>["Señalización y condiciones seguras del área de trabajo","Inspección del estado físico de la instalación o equipo","Verificación de alimentación y conexiones","Prueba de funcionamiento posterior a la intervención","Orden y limpieza del área; entrega al servicio"],
  _=>["Inspección física del equipo","Verificación de conexiones y alimentación","Revisión de configuración y funcionamiento","Pruebas funcionales posteriores a la intervención"]
 };
}
