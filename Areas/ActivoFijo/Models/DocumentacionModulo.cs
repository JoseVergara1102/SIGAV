namespace Sigav.Areas.ActivoFijo.Models;
public record TemaDocumentacion(string Id,string Titulo,string Modulo,string Controlador,string Descripcion,string[] Pasos,string Resultado,string Nota)
{ public GuiaProceso Detalle=>Sigav.Services.ActivoFijo.DocumentacionSistemas.Profundizar(Id); }
public record GuiaProceso(string Preparacion,string Datos,string Ejemplo,string Verificacion,string Errores);
public class DocumentacionModulo
{
 public string? Q{get;set;}public List<TemaDocumentacion> Temas{get;set;}=[];public int Total{get;set;}
}