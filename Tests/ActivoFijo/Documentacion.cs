using System.Net;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task Documentacion()
 {
  await Preparar();
  var temas=DocumentacionSistemas.Temas();
  Check(temas.Count==22&&temas.Select(t=>t.Id).Distinct().Count()==temas.Count,"Manual contiene 22 temas únicos");
  Check(temas.All(t=>t.Pasos.Length>0&&!string.IsNullOrWhiteSpace(t.Resultado)&&!string.IsNullOrWhiteSpace(t.Nota)),"Cada proceso incluye pasos, resultado y limitaciones");
  Check(temas.All(t=>t.Detalle.Preparacion.Length>100&&t.Detalle.Datos.Length>100&&t.Detalle.Ejemplo.Length>100&&t.Detalle.Verificacion.Length>100&&t.Detalle.Errores.Length>100),"Todos los temas tienen explicación profunda, ejemplo y verificaciones");
  var manual=await Get("/ActivoFijo/Documentacion");
  Check(manual.Contains("Documentación de módulo")&&manual.Contains("Inventario físico")&&manual.Contains("Copias de seguridad")&&manual.Contains("Costos documentados"),"Manual funcional integrado en la navegación");
  Check(manual.Contains("data-doc-print")&&!manual.Contains("data-doc-expand")&&manual.Contains("name=\"guia-sistemas\"")&&manual.Contains("data-doc-collapse"),"Manual dispone de impresión y lectura por secciones");
  var filtrado=await Get("/ActivoFijo/Documentacion?q=MONIT%C3%93R");
  Check(filtrado.Contains("Monitor, teclado, mouse y accesorios")&&!filtrado.Contains("id=\"backups\""),"Búsqueda ignora mayúsculas y tildes");
  var profundo=await Get("/ActivoFijo/Documentacion?q=carcasa%20rota");Check(profundo.Contains("Ejemplo práctico")&&profundo.Contains("Cómo comprobar que quedó bien")&&profundo.Contains("id=\"anexos\""),"Búsqueda incluye ejemplos y detalle operativo");
  var vacio=await Get("/ActivoFijo/Documentacion?q=zztemaquenexiste123");
  Check(vacio.Contains("No hay temas para esa búsqueda"),"Búsqueda sin resultados mantiene recuperación");
  var denegado=await B.GetAsync("/ActivoFijo/Documentacion");
  Check(denegado.StatusCode==HttpStatusCode.Forbidden||denegado.StatusCode==HttpStatusCode.Redirect&&denegado.Headers.Location!.ToString().Contains("AccesoDenegado"),"Documentación respeta su permiso de consulta");
  var anonimo=Cliente();try{var respuesta=await anonimo.GetAsync("/ActivoFijo/Documentacion");Check(respuesta.StatusCode!=HttpStatusCode.OK,"Manual requiere sesión autenticada");}finally{anonimo.Dispose();}
 }
}