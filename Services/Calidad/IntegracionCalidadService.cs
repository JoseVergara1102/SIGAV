using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.Tickets;
namespace Sigav.Services.Calidad;
public partial class IntegracionCalidadService(SigavSeguridadContext db,NavegacionService nav,TicketsService tickets,ConsultaCalidad calidad)
{
 public static readonly CalFuente[] Fuentes=[new("ticket","Ticket de servicio","tk.bandeja"),new("equipo","Equipo de Sistemas","af.sistemas.inventario"),new("mantenimiento","Orden de mantenimiento de Sistemas","af.sistemas.mantenimientos"),new("backup","Control de copia de seguridad","af.sistemas.backups"),new("colaborador","Ficha administrativa del colaborador","th.empleados"),new("contrato","Contrato del colaborador","th.contratos"),new("formacion","Capacitación de Talento Humano","th.formacion"),new("calidad","Registro de Calidad","cal")];
 public async Task<List<CalFuente>> FuentesPermitidas()
 {
  var result=new List<CalFuente>();foreach(var f in Fuentes)if(f.Codigo=="calidad"?await (await calidad.Autorizados()).AnyAsync():await nav.PuedeAsync(f.Modulo))result.Add(f);return result;
 }
 // Resuelve siempre desde el origen y sus permisos actuales. No copia expedientes ni rutas de documentos.
 public async Task<CalOrigen?> Obtener(string fuente,int id)
 {
  var f=Fuentes.SingleOrDefault(x=>x.Codigo==fuente);if(f==null||id<1||fuente!="calidad"&&!await nav.PuedeAsync(f.Modulo))return null;
  switch(fuente)
  {
   case "ticket":var t=await (await tickets.Consulta()).SingleOrDefaultAsync(x=>x.Id==id);return t==null?null:new(fuente,id,t.Codigo+" · "+t.Titulo,t.Estado,"Tickets","Casos","Detalle");
   case "equipo":var e=await db.AfEquipos.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.Especialidad==EspecialidadAf.Sistemas);return e==null?null:new(fuente,id,e.Codigo+" · "+e.Nombre,e.Estado.ToString(),"ActivoFijo","Equipos","Detalle");
   case "mantenimiento":var m=await db.AfMantenimientos.AsNoTracking().Include(x=>x.Equipo).SingleOrDefaultAsync(x=>x.Id==id&&x.Equipo.Especialidad==EspecialidadAf.Sistemas);return m==null?null:new(fuente,id,"Orden #"+id+" · "+m.Equipo.Codigo,m.Estado.ToString(),"ActivoFijo","Mantenimientos","Detalle");
   case "backup":var b=await db.AfBackupsNas.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);return b==null?null:new(fuente,id,b.FechaCopia.ToString("dd/MM/yyyy")+" · "+b.Origen,b.Realizada==true&&b.ExisteCopia==true?"Copia reportada":"Revisar control","ActivoFijo","BackupsNas","Detalle");
   case "colaborador":var c=await db.ThEmpleados.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);return c==null?null:new(fuente,id,c.NombreCompleto,c.Activo?"Activo":"Inactivo","TalentoHumano","Ficha","Index");
   case "contrato":var ct=await db.ThContratos.AsNoTracking().Include(x=>x.Empleado).SingleOrDefaultAsync(x=>x.Id==id);return ct==null?null:new(fuente,id,ct.Numero+" · "+ct.Empleado.NombreCompleto,ct.Estado.ToString(),"TalentoHumano","Contratos","Detalle");
   case "formacion":var fo=await db.Set<Sigav.Areas.TalentoHumano.Models.ThGestionIntegral>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.Proceso=="formacion");return fo==null?null:new(fuente,id,fo.Titulo,fo.Estado.ToString(),"TalentoHumano","GestionIntegral","Detalle");
   case "calidad":var q=await (await calidad.Autorizados()).SingleOrDefaultAsync(x=>x.Id==id);return q==null?null:new(fuente,id,q.Codigo+" · "+q.Titulo,q.Estado,"Calidad",char.ToUpperInvariant(q.Tipo[0])+q.Tipo[1..],"Detalle");
   default:return null;
  }
 }
 public async Task<List<CalVinculoVista>> Vinculos(int registro)
 {
  var rows=await db.CalVinculos.AsNoTracking().Where(x=>x.RegistroId==registro).OrderBy(x=>x.Retirado).ThenByDescending(x=>x.Fecha).Take(60).ToListAsync();
  var result=new List<CalVinculoVista>();foreach(var v in rows)result.Add(new(v,await Obtener(v.Fuente,v.OrigenId)));return result;
 }
}
