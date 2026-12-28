using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
/// <summary>Grupo o área que puede tener equipos a cargo sin ser colaborador: no suma en Talento Humano, Nómina ni usuarios. Se administra en Catálogos.</summary>
public class AfGrupoResponsable:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public int Id{get;set;} [Required,StringLength(80)]public string Nombre{get;set;}="";public bool Activo{get;set;}=true;
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Nombre;
}
public record ResponsableEquipoVista(string Etiqueta,int? ResponsableId,string? ResponsableGenerico);
