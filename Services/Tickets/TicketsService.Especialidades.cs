using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
 private Task<string?> ServicioCategoria(TkTicket t)=>db.TkCategorias.Where(c=>c.Id==t.CategoriaId).Select(c=>c.ServicioCodigo).SingleOrDefaultAsync();
 // Controles, eventos y tipo de orden de un caso con activo vinculado. Solo muestra registros posteriores a la radicación.
 private async Task CompletarGestionTecnica(GestionIntegradaTicket m,TkTicket t,int equipoId,string prefijo,string sufijo,bool atiende)
 {
  var servicio=await ServicioCategoria(t);m.SufijoActivo=sufijo;m.Biomedica=sufijo=="Biomedica";m.OrdenPreventiva=servicio?.EndsWith(".preventivo",StringComparison.Ordinal)==true;
  if(await nav.PuedeAsync(prefijo+".controles"))
  {
   foreach(var c in await db.AfControles.AsNoTracking().Where(c=>c.EquipoId==equipoId&&!c.Anulado&&c.Registrado>=t.Creado).OrderByDescending(c=>c.Id).Take(5).ToListAsync())
    m.Referencias.Add(new($"{TextosAf.Control(c.Tipo)} · {c.Fecha:dd/MM/yyyy}",TextosAf.Resultado(c.Resultado),"ActivoFijo","Controles"+sufijo,"Index",equipoId){Parametro="equipoId"});
   m.RegistrarControl=atiende&&await nav.PuedeAsync(prefijo+".controles",AccionPermiso.Crear);
  }
  if(m.Biomedica&&await nav.PuedeAsync(prefijo+".tecnovigilancia"))
  {
   foreach(var e in await db.AfEventos.AsNoTracking().Where(e=>e.EquipoId==equipoId&&(e.Estado!=EstadoEventoAf.Cerrado||e.Cierre>=t.Creado)).OrderByDescending(e=>e.Id).Take(5).ToListAsync())
    m.Referencias.Add(new($"{e.Codigo} · {TextosAf.Evento(e.Tipo)}",TextosAf.EstadoEvento(e.Estado),"ActivoFijo","EventosBiomedica","Detalle",e.Id));
   m.RegistrarEvento=atiende&&await nav.PuedeAsync(prefijo+".tecnovigilancia",AccionPermiso.Crear);
  }
 }
 private async Task OpcionesActivoNuevo(GestionIntegradaTicket m,EspecialidadAf especialidad,string sufijo)
 {
  m.RegistrarActivo=true;m.SufijoActivo=sufijo;m.Biomedica=especialidad==EspecialidadAf.Biomedica;
  m.CategoriasActivo=(await db.AfCategorias.AsNoTracking().Where(c=>c.Especialidad==especialidad&&c.Activa).OrderBy(c=>c.Nombre).Select(c=>new{c.Id,c.Nombre}).ToListAsync()).Select(c=>(c.Id,c.Nombre)).ToList();
  m.UbicacionesActivo=(await db.AfUbicaciones.AsNoTracking().Where(u=>u.Especialidad==especialidad&&u.Activa&&u.Dependencia.Activa&&u.Dependencia.Sede.Activa).OrderBy(u=>u.Nombre).Select(u=>new{u.Id,Nombre=u.Nombre+" · "+u.Dependencia.Sede.Nombre}).ToListAsync()).Select(u=>(u.Id,u.Nombre)).ToList();
 }
 /// <summary>Registra en el inventario del área el equipo o la instalación del caso y lo vincula. La ficha se completa después desde Activo Fijo.</summary>
 public async Task RegistrarActivoGestion(int id,ActivoTicketEntrada x,byte[] version)
 {
  Texto(x.Nombre,150,"el nombre del activo");
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();var(t,prefijo,especialidad)=await ExigirActivo(id);Version(t,version);
  if(especialidad==EspecialidadAf.Sistemas||!await nav.PuedeAsync(prefijo+".inventario",AccionPermiso.Crear))throw new TicketException(403,"Registrar el activo requiere permiso de creación en el inventario del área.");
  if(await db.Set<AfVinculoTicket>().AnyAsync(v=>v.TicketId==id))throw new TicketException(400,"El ticket ya tiene un activo vinculado.");
  if(!await db.AfCategorias.AnyAsync(c=>c.Id==x.CategoriaId&&c.Especialidad==especialidad&&c.Activa))throw new TicketException(400,"Selecciona una categoría activa del área.");
  if(!await db.AfUbicaciones.AnyAsync(u=>u.Id==x.UbicacionId&&u.Especialidad==especialidad&&u.Activa&&u.Dependencia.Activa))throw new TicketException(400,"Selecciona una ubicación activa del área.");
  static string? N(string? v)=>string.IsNullOrWhiteSpace(v)?null:v.Trim();
  var serie=N(x.Serie)?.ToUpperInvariant();if(serie!=null&&await db.AfEquipos.AnyAsync(e=>e.Serie==serie))throw new TicketException(400,"La serie ya está registrada en otro activo. Búscalo y vincúlalo al caso.");
  var ahora=DateTimeOffset.UtcNow;
  var equipo=new AfEquipo{Especialidad=especialidad,Codigo=SincronizacionGestion.Codigo(especialidad)+"-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),Nombre=x.Nombre.Trim(),CategoriaId=x.CategoriaId,UbicacionId=x.UbicacionId,Marca=N(x.Marca)??"Sin registrar",Modelo=N(x.Modelo)??"Sin registrar",Serie=serie,Estado=EstadoEquipo.Disponible,FechaRegistro=ahora,Actualizado=ahora,Observaciones="Registrado al atender el ticket "+t.Codigo+". Pendiente de completar la ficha."};
  db.AfEquipos.Add(equipo);db.AfMovimientos.Add(new(){Equipo=equipo,Tipo=TipoMovimientoAf.Alta,Motivo="Alta de activo en inventario desde el ticket "+t.Codigo,Antes="{}",Despues="{}",UsuarioId=UsuarioId,Fecha=ahora});
  db.Set<AfVinculoTicket>().Add(new(){TicketId=id,Equipo=equipo,UsuarioId=UsuarioId,Fecha=ahora});
  Evento(t,$"Activo {equipo.Codigo} · {equipo.Nombre} registrado en el inventario del área y vinculado al caso.");await Guardar();if(tx!=null)await tx.CommitAsync();
 }
}
