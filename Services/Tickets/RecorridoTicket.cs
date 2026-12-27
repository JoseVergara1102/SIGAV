using System.Linq.Expressions;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;

/// <summary>Recorrido único de todos los casos, sin importar el área que los atiende.</summary>
public static class RecorridoTicket
{
    public const string Recibir="recibir",Gestion="gestion",Espera="espera",Confirmar="confirmar",Final="final";
    public static readonly (string Codigo,string Nombre)[] Etapas=[(Recibir,"Por recibir"),(Gestion,"En gestión"),(Espera,"Esperan información"),(Confirmar,"Por confirmar cierre")];
    public static string Etapa(TkTicket t)=>t.Estado switch
    {
        EstadosTicket.Resuelto=>Confirmar,
        EstadosTicket.Cerrado or EstadosTicket.Cancelado=>Final,
        EstadosTicket.Espera=>Espera,
        EstadosTicket.Atencion=>Gestion,
        _=>t.Recibido==null?Recibir:Gestion
    };
    /// <summary>Misma clasificación que <see cref="Etapa"/>, traducible a SQL.</summary>
    public static Expression<Func<TkTicket,bool>>? Filtro(string? etapa)=>etapa switch
    {
        Recibir=>t=>(t.Estado==EstadosTicket.Nuevo||t.Estado==EstadosTicket.Asignado)&&t.Recibido==null,
        Gestion=>t=>t.Estado==EstadosTicket.Atencion||(t.Estado==EstadosTicket.Nuevo||t.Estado==EstadosTicket.Asignado)&&t.Recibido!=null,
        Espera=>t=>t.Estado==EstadosTicket.Espera,
        Confirmar=>t=>t.Estado==EstadosTicket.Resuelto,
        _=>null
    };
    public static List<PasoRecorrido> Pasos(TkTicket t)
    {
        static string Fecha(DateTimeOffset? f)=>f?.ToOffset(TimeSpan.FromHours(-5)).ToString("dd/MM/yyyy HH:mm")??"";
        if(t.Estado==EstadosTicket.Cancelado)return [new("Radicado",Fecha(t.Creado),"hecho"),new("Cancelado",Fecha(t.Actualizado),"actual")];
        var actual=Etapa(t) switch{Recibir=>1,Gestion or Espera=>2,Confirmar=>3,_=>5};
        (string Nombre,string Detalle)[] pasos=
        [
            ("Radicado",Fecha(t.Creado)),
            ("Recibido",t.Recibido!=null?Fecha(t.Recibido):actual>1?"Atendido sin recepción registrada":"Pendiente"),
            (t.Estado==EstadosTicket.Espera?"Espera información":"En gestión",actual>2?"Atendido":actual==2?"En curso":"Pendiente"),
            ("Resuelto",t.Resuelto!=null?Fecha(t.Resuelto):"Pendiente"),
            ("Cerrado",t.Cerrado!=null?Fecha(t.Cerrado):"Pendiente")
        ];
        // Un caso resuelto ya completó ese paso; lo que falta es la confirmación del cierre.
        var enCurso=actual==3?4:actual;
        return pasos.Select((p,i)=>new PasoRecorrido(p.Nombre,p.Detalle,i<enCurso?"hecho":i==enCurso?"actual":"pendiente")).ToList();
    }
    public static string Siguiente(TkTicket t,int dependencias=0,bool procesoPendiente=false)=>Etapa(t) switch
    {
        Final=>t.Estado==EstadosTicket.Cancelado?"El caso fue cancelado.":"Atención finalizada.",
        Confirmar=>"El solicitante confirma la solución y cierra el caso, o lo reabre si persiste.",
        Espera=>"El solicitante debe responder la información pedida.",
        Recibir=>t.AsignadoId==null?"El área debe tomar el caso y confirmar la recepción.":"El responsable asignado debe confirmar la recepción.",
        _ when dependencias>0=>dependencias==1?"Hay 1 caso de apoyo obligatorio pendiente en otra área.":$"Hay {dependencias} casos de apoyo obligatorios pendientes en otras áreas.",
        _ when procesoPendiente=>"Completar el proceso vinculado; al aprobarlo se actualiza este ticket.",
        _=>"El responsable registra la solución y resuelve el caso."
    };
}
