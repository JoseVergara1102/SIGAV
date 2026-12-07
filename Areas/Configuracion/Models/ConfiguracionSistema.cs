using System.ComponentModel.DataAnnotations;
using Sigav.Areas.Tickets.Models;
using Sigav.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Configuracion.Models;
public record MesaServicioVista(List<TkArea> Areas,List<TkCategoria> Categorias,List<TkPrioridad> Prioridades,List<TkSla> Slas,List<TkAgente> Agentes,List<Usuario> Usuarios,bool Edita,bool Crea);
public class OrganizacionEntrada
{
    public int Id {get;set;}
    [Required,StringLength(20)] public string Codigo {get;set;}="";
    [Required,StringLength(120)] public string Nombre {get;set;}="";
    public int? SedeId {get;set;}
    public bool Activa {get;set;}=true;
    public byte[] Version {get;set;}=[];
}
public record OrganizacionLista(bool Sedes,List<OrganizacionEntrada> Filas,List<Sede> ListaSedes);
