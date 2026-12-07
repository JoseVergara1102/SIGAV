namespace Sigav.Areas.ActivoFijo.Models;

public class SeguimientoTecnicoAf
{
 public int? UsuarioId{get;set;}
 public string Nombre{get;set;}="";
 public int Pendientes{get;set;}
 public int SinRecibir{get;set;}
 public int EnCurso{get;set;}
 public int Vencidas{get;set;}
}
