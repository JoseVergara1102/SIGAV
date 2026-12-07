using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Areas.ActivoFijo.Models;
namespace Sigav.Services.ActivoFijo;
public class HojaVidaService(SigavSeguridadContext Db,NavegacionService Nav,ActivoFijoService Af,ArchivoActivoService archivos)
{
 public async Task<EquipoDetalle> Consultar(int id,int? anio)
 {
  var e=await Af.Equipo(id,false);var d=new EquipoDetalle{Equipo=e,Componentes=await Db.AfComponentes.AsNoTracking().Where(c=>c.EquipoId==id).OrderByDescending(c=>c.Id).ToListAsync()};
  if(await Nav.PuedeAsync("af.sistemas.salidas"))d.Salidas=await Db.AfSalidas.AsNoTracking().Include(s=>s.Proveedor).Where(s=>s.EquipoId==id).OrderByDescending(s=>s.Id).ToListAsync();
  if(await Nav.PuedeAsync("af.sistemas.movimientos"))d.Movimientos=await Db.AfMovimientos.AsNoTracking().Include(m=>m.Usuario).Where(m=>m.EquipoId==id).OrderByDescending(m=>m.Fecha).ThenByDescending(m=>m.Id).ToListAsync();
  if(await Nav.PuedeAsync("af.sistemas.mantenimientos")){d.CostoMantenimientoAcumulado=await Db.AfMantenimientos.Where(o=>o.EquipoId==id&&o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre<=ActivoFijoService.Hoy).SumAsync(o=>(decimal?)o.Costo)??0;d.OrdenesFinalizadas=await Db.AfMantenimientos.CountAsync(o=>o.EquipoId==id&&o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre<=ActivoFijoService.Hoy);d.Mantenimientos=await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Comprobaciones).Where(o=>o.EquipoId==id).OrderByDescending(o=>o.Programada).ToListAsync();d.Planes=await Db.AfPlanes.AsNoTracking().Where(p=>p.EquipoId==id).ToListAsync();}
  if(await Nav.PuedeAsync("af.sistemas.incidencias"))d.Incidencias=await Db.AfIncidencias.AsNoTracking().Where(i=>i.EquipoId==id).OrderByDescending(i=>i.Id).ToListAsync();
  if(await Nav.PuedeAsync("af.sistemas.licencias"))d.Software=await Db.AfInstalaciones.AsNoTracking().Include(i=>i.Licencia).Where(i=>i.EquipoId==id).ToListAsync();
  if(await Nav.PuedeAsync("af.sistemas.documentos")){d.Adjuntos=await Db.AfAdjuntos.AsNoTracking().Where(a=>a.EquipoId==id).OrderByDescending(a=>a.Id).ToListAsync();d.FotoDataUrl=await archivos.Foto(d.Adjuntos.FirstOrDefault(a=>!a.Anulado&&a.Categoria==CategoriaAdjuntoAf.Fotografia));}
  if(await Nav.PuedeAsync("af.sistemas.bajas"))d.Bajas=await Db.AfBajas.AsNoTracking().Where(b=>b.EquipoId==id).ToListAsync();if(await Nav.PuedeAsync("af.sistemas.controles"))d.Controles=await Db.AfControles.AsNoTracking().Where(c=>c.EquipoId==id).OrderByDescending(c=>c.Fecha).ToListAsync();if(await Nav.PuedeAsync("af.sistemas.tecnovigilancia"))d.Eventos=await Db.AfEventos.AsNoTracking().Where(c=>c.EquipoId==id).OrderByDescending(c=>c.Id).ToListAsync();if(await Nav.PuedeAsync("af.sistemas.capacitaciones"))d.Capacitaciones=await Db.AfCapacitacionesTecnicas.AsNoTracking().Where(c=>c.EquipoId==id).OrderByDescending(c=>c.Fecha).ToListAsync();if(await Nav.PuedeAsync("af.sistemas.contratos"))d.Contratos=await Db.AfCoberturas.AsNoTracking().Include(c=>c.Contrato).Where(c=>c.EquipoId==id).ToListAsync();if(await Nav.PuedeAsync("af.sistemas.mantenimientos"))d.Revisiones=await Db.Set<AfRevisionOrden>().AsNoTracking().Where(v=>v.Orden.EquipoId==id).ToListAsync();
if(await Nav.PuedeAsync("af.sistemas.movimientos"))d.Aceptaciones=await Db.Set<AfAceptacionMovimiento>().AsNoTracking().Where(a=>a.Movimiento.EquipoId==id).OrderByDescending(a=>a.Id).ToListAsync();
if(await Nav.PuedeAsync("af.sistemas.verificacion"))d.VerificacionesSoftware=await Db.Set<AfVerificacionSoftware>().AsNoTracking().Where(s=>s.EquipoId==id).OrderByDescending(s=>s.Fecha).ToListAsync();
CorteHojaVidaAf.Aplicar(d,anio);return d;
 }
}
