using Sigav.Models.Navegacion;

namespace Sigav.Models;

public class SeleccionModuloModelo
{
 public string NombreUsuario{get;set;}="";
 public string Rol{get;set;}="";
 public Institucion Institucion{get;set;}=new();
 public IReadOnlyList<ModuloIngreso> Modulos{get;set;}=[];
 public string? UltimoModulo{get;set;}
 public IReadOnlyList<AccesoFavorito> Favoritos{get;set;}=[];
 public IReadOnlyList<AvisoInstitucional> Avisos{get;set;}=[];
 public string? Error{get;set;}
}

public record AccesoFavorito(string Etiqueta,Modulo Modulo);
