using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    /// <summary>Servicios de otras áreas a los que se puede pedir apoyo. Los trámites personales con fechas o período los radica el propio colaborador.</summary>
    private async Task<List<TkCategoria>> ServiciosDerivables(TkTicket t)
    {
        if(EstadosTicket.Final(t.Estado)||!await Gestiona(t)||!await db.ParametrosSistema.AnyAsync(p=>p.RecibirTickets))return [];
        var opciones=await Opciones();var areas=opciones.Areas.ToDictionary(a=>a.Id);
        var lista=opciones.Categorias.Where(c=>c.AreaId!=t.AreaId&&areas.ContainsKey(c.AreaId)&&(ServiciosSolicitudTh.Buscar(c.ServicioCodigo) is null or {Periodo:false,Fechas:false})).ToList();
        foreach(var c in lista)c.Area=areas[c.AreaId];
        return lista.OrderBy(c=>c.Area.Nombre).ThenBy(c=>c.Nombre).ToList();
    }
    /// <summary>Radica un caso de apoyo en otra área y lo vincula al caso de origen en la misma operación.</summary>
    public async Task<int> Derivar(int id,int categoriaId,string titulo,string descripcion,bool obligatoria,byte[] version)
    {
        Texto(titulo,180,"el asunto del apoyo");Texto(descripcion,8000,"lo que necesitas de la otra área");
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();
        var t=await Obtener(id,true);Abierto(t);
        if(!await Gestiona(t))throw new TicketException(403,"Solo el responsable o la coordinación del caso puede solicitar apoyo a otra área.");
        var servicio=(await ServiciosDerivables(t)).SingleOrDefault(c=>c.Id==categoriaId)??throw new TicketException(400,"Selecciona un servicio activo de otra área en la que puedas radicar solicitudes.");
        Version(t,version);
        // La otra área recibe la afectación del caso, no su descripción ni sus soportes.
        var nuevo=await Crear(new TicketEntrada{AreaId=servicio.AreaId,CategoriaId=servicio.Id,PrioridadId=t.PrioridadId,Impacto=t.Impacto,Urgencia=t.Urgencia,RiesgoAsistencial=t.RiesgoAsistencial,Titulo=titulo,Descripcion=descripcion});
        db.TkRelacionesTicket.Add(new(){PrincipalId=id,RelacionadoId=nuevo,Obligatoria=obligatoria,Motivo="Apoyo solicitado durante la atención del caso.",AutorId=UsuarioId});
        Evento(t,"Se solicitó apoyo a "+servicio.Area.Nombre+(obligatoria?". Debe resolverse antes de finalizar este caso.":"."));
        await Guardar();if(tx!=null)await tx.CommitAsync();return nuevo;
    }
}
