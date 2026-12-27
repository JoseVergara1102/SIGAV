using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    private async Task<int[]> AreasConocimiento(bool editar=false)
    {
        var bandeja=await nav.PuedeAsync("tk.bandeja");var mis=await nav.PuedeAsync("tk.mis");
        if(await Global())return await db.TkAreas.AsNoTracking().Select(a=>a.Id).ToArrayAsync();
        var accesos=await Accesos();var lista=new List<int>();
        foreach(var a in accesos)
            if(editar?await Coordina(new TkTicket{AreaId=a.AreaId}):mis&&a.Perfil!=PerfilesTicket.Ninguno||bandeja&&PerfilesTicket.ConsultaArea(a.Perfil))lista.Add(a.AreaId);
        return lista.ToArray();
    }
    private async Task<IQueryable<TkConocimiento>> ConsultaConocimiento()
    {
        if(!await nav.PuedeAsync("tk.mis")&&!await nav.PuedeAsync("tk.bandeja"))throw new TicketException(403,"No tienes acceso a la mesa de servicios.");
        var lectura=await AreasConocimiento();var edicion=await AreasConocimiento(true);
        return db.TkConocimientos.AsNoTracking().Where(c=>lectura.Contains(c.AreaId)&&(c.Estado=="Publicado"||edicion.Contains(c.AreaId)));
    }
    public async Task<ConocimientoLista> Conocimiento(string? buscar,int? areaId,int pagina=1)
    {
        var q=await ConsultaConocimiento();if(areaId!=null)q=q.Where(c=>c.AreaId==areaId);
        if(!string.IsNullOrWhiteSpace(buscar)){buscar=buscar.Trim();q=q.Where(c=>c.Titulo.Contains(buscar)||c.Contenido.Contains(buscar));}
        var total=await q.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+23)/24));var areas=await AreasConocimiento();
        return new(await q.Include(c=>c.Area).Include(c=>c.Categoria).OrderByDescending(c=>c.Actualizado).ThenByDescending(c=>c.Id).Skip((pagina-1)*24).Take(24).ToListAsync(),await db.TkAreas.AsNoTracking().Where(a=>areas.Contains(a.Id)&&a.Activa).OrderBy(a=>a.Nombre).ToListAsync(),buscar,areaId,(await AreasConocimiento(true)).Length>0,total,pagina);
    }
    public async Task<TkConocimiento> LeerConocimiento(int id)=>await (await ConsultaConocimiento()).Include(c=>c.Area).Include(c=>c.Categoria).SingleOrDefaultAsync(c=>c.Id==id)??throw new TicketException(404,"Artículo no encontrado.");
    public async Task<TicketOpciones> OpcionesConocimiento()=>await Opciones(await AreasConocimiento(true));
    public async Task<int> GuardarConocimiento(TkConocimiento entrada)
    {
        Texto(entrada.Titulo,180,"el título");Texto(entrada.Contenido,16000,"el contenido");
        if(entrada.Estado is not "Borrador" and not "Publicado" and not "Archivado")throw new TicketException(400,"Estado del artículo no válido.");
        if(!await Coordina(new TkTicket{AreaId=entrada.AreaId}))throw new TicketException(403,"La edición de soluciones requiere coordinación del área.");
        if(!await db.TkAreas.AnyAsync(a=>a.Id==entrada.AreaId&&a.Activa))throw new TicketException(400,"Selecciona un área activa.");
        if(entrada.CategoriaId!=null&&!await db.TkCategorias.AnyAsync(c=>c.Id==entrada.CategoriaId&&c.AreaId==entrada.AreaId&&c.Activa))throw new TicketException(400,"Selecciona un servicio activo del área.");
        var articulo=entrada.Id==0?new TkConocimiento{AutorId=UsuarioId,AreaId=entrada.AreaId}:await db.TkConocimientos.SingleOrDefaultAsync(c=>c.Id==entrada.Id)??throw new TicketException(404,"Artículo no encontrado.");
        if(articulo.AreaId!=entrada.AreaId)throw new TicketException(400,"El artículo conserva su área de origen.");
        if(entrada.Id==0)db.TkConocimientos.Add(articulo);
        else
        {
            if(entrada.Version is not{Length:8}||!entrada.Version.SequenceEqual(articulo.Version))throw new TicketException(409,"El artículo cambió. Recarga antes de editar.");
            db.Entry(articulo).Property(c=>c.Version).OriginalValue=entrada.Version;
        }
        articulo.Titulo=entrada.Titulo.Trim();articulo.Contenido=entrada.Contenido.Trim();articulo.CategoriaId=entrada.CategoriaId;articulo.Estado=entrada.Estado;articulo.EditorId=UsuarioId;articulo.Actualizado=DateTimeOffset.UtcNow;
        await Guardar();return articulo.Id;
    }
}
