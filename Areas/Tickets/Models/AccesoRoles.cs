using System.ComponentModel.DataAnnotations;
using Sigav.Models;
namespace Sigav.Areas.Tickets.Models;

public static class PerfilesTicket
{
    public const string Ninguno="Sin acceso",Solicitante="Solicitante",Consulta="Consulta de área",Agente="Agente",Administrador="Administrador de área";
    public static readonly string[] Todos=[Ninguno,Solicitante,Consulta,Agente,Administrador];
    public static bool ConsultaArea(string perfil)=>perfil is Consulta or Agente or Administrador;
    public static bool Atiende(string perfil)=>perfil is Agente or Administrador;
}
public class TkPoliticaRol:IRegistroTicket
{
    public int RolId {get;set;}
    public Rol Rol {get;set;}=null!;
    public bool AdministradorGlobal {get;set;}
    public bool RevisarMigracion {get;set;}
    public bool Configurado {get;set;}
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkRolArea:IRegistroTicket
{
    public int Id {get;set;}
    public int RolId {get;set;}
    public Rol Rol {get;set;}=null!;
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    [Required,StringLength(30)] public string Perfil {get;set;}=PerfilesTicket.Ninguno;
    public bool PuedeCrear {get;set;}
    public bool PuedeAsignar {get;set;}
    public bool PuedeTransferir {get;set;}
    public bool VerInternos {get;set;}
    public bool VerIndicadores {get;set;}
    public bool Exportar {get;set;}
    public bool Cancelar {get;set;}
}
public class AccesoRolEntrada
{
    public int RolId {get;set;}
    public byte[] Version {get;set;}=[];
    public bool AdministradorGlobal {get;set;}
    public List<AccesoAreaEntrada> Areas {get;set;}=[];
}
public class AccesoAreaEntrada
{
    public int AreaId {get;set;}
    public string Perfil {get;set;}=PerfilesTicket.Ninguno;
    public bool PuedeCrear {get;set;}
    public bool PuedeAsignar {get;set;}
    public bool PuedeTransferir {get;set;}
    public bool VerInternos {get;set;}
    public bool VerIndicadores {get;set;}
    public bool Exportar {get;set;}
    public bool Cancelar {get;set;}
}
public record AccesoRolVista(AccesoRolEntrada Entrada,List<Rol> Roles,List<TkArea> Areas,bool Edita,bool RevisarMigracion,int UsuariosAfectados,List<string> AlcancesAnteriores);
public record AgenteTicketOpcion(int UsuarioId,string Nombre,int AreaId,int Abiertos);
