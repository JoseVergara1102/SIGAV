namespace Sigav.Models.Navegacion;
public record ColaboradorOpcion(int Id,string Nombre,string Identificacion,string Cargo,string? Dependencia,bool Activo);
public class BuscadorColaboradorVista
{
 public string Campo {get;set;}="EmpleadoId";
 public string Modulo {get;set;}="";
 public string Identificador {get;set;}="";
 public bool Multiple {get;set;}
 public bool SoloActivos {get;set;}=true;
 public bool ConCuenta {get;set;}
 public bool ValorUsuario {get;set;}
 public bool Obligatorio {get;set;}=true;
 public string TextoVacio {get;set;}="Ningún colaborador elegido";
 public List<ColaboradorOpcion> Elegidos {get;set;}=[];
}
