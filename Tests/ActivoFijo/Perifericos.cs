using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task Perifericos()
 {
  await Preparar();await Equipos();
  Check(!await Db.AfEquipos.AnyAsync(e=>new[]{E1,E2}.Contains(e.Id)&&(e.ManejaTeclado||e.ManejaMouse)),"Los periféricos no se asignan automáticamente a equipos sin marcar");
  var entrada=Equipo(Prefix+" Periféricos","P"+Tag);entrada["MonitorMarca"]="Marca monitor";entrada["MonitorModelo"]="Modelo monitor";entrada["MonitorSerie"]="MON-"+Tag;entrada["MonitorTamano"]="24";entrada["MonitorResolucion"]="1920 x 1080";entrada["MonitorConexion"]="HDMI";entrada["MonitorObservaciones"]="Buen estado";entrada["LicenciaWindows"]="true";entrada["AntivirusInstalado"]="true";entrada["ManejaTeclado"]="true";entrada["ManejaMouse"]="false";
  await Redirect(await Post("/ActivoFijo/Equipos/Registrar",entrada),"Registra equipo con teclado sin mouse");
  var nuevo=await Db.AfEquipos.AsNoTracking().SingleAsync(e=>e.Nombre==Prefix+" Periféricos");Check(nuevo.ManejaTeclado&&!nuevo.ManejaMouse,"Ambas opciones se persisten por separado mediante SP");
  Check(nuevo.LicenciaWindows==true&&ActivoFijoService.Entrada(nuevo).LicenciaWindows==true,"Licencia Windows se guarda y recupera para editar");Check(nuevo.AntivirusInstalado==true&&ActivoFijoService.Entrada(nuevo).AntivirusInstalado==true,"Antivirus se guarda mediante SP y se recupera para editar");Check(nuevo.MonitorMarca=="Marca monitor"&&nuevo.MonitorSerie=="MON-"+Tag&&nuevo.MonitorModelo=="Modelo monitor"&&nuevo.MonitorTamano=="24"&&nuevo.MonitorResolucion=="1920 x 1080"&&nuevo.MonitorConexion=="HDMI"&&nuevo.MonitorObservaciones=="Buen estado","Datos del monitor se guardan mediante SP");Check(ActivoFijoService.Entrada(nuevo).MonitorSerie==nuevo.MonitorSerie,"Monitor se recupera para editar");var actual=await Eq(E1);var editar=Equipo(actual.Nombre,actual.Serie!);editar["Id"]=actual.Id.ToString();editar["Version"]=V(actual.Version);editar["ManejaTeclado"]="true";editar["ManejaMouse"]="true";
  await Redirect(await Post("/ActivoFijo/Equipos/Editar",editar),"Actualiza periféricos de un equipo existente");
  var lista=await Get("/ActivoFijo/Equipos?q="+Prefix);Check(lista.Contains("Teclados: <strong>2</strong>")&&lista.Contains("Mouse: <strong>1</strong>"),"Inventario muestra cantidades de teclados y mouse");
  var extras=Enumerable.Range(0,17).Select(i=>new AfEquipo{Codigo="PER-"+Tag+"-"+i.ToString("D2"),Nombre=Prefix+" Extra "+i,Marca="Prueba",Modelo="Prueba",CategoriaId=Categoria,UbicacionId=U1,ManejaTeclado=true,ManejaMouse=true,Activo=i!=16,Estado=i==15?EstadoEquipo.Baja:EstadoEquipo.Disponible,FechaRegistro=ActivoFijoService.Ahora,Actualizado=ActivoFijoService.Ahora}).ToList();Db.AfEquipos.AddRange(extras);await Db.SaveChangesAsync();
  foreach(var pagina in new[]{1,2}){lista=await Get("/ActivoFijo/Equipos?q="+Prefix+"&pagina="+pagina);Check(lista.Contains("Teclados: <strong>17</strong>")&&lista.Contains("Mouse: <strong>16</strong>"),"Totales completos en página "+pagina+", excluyendo desactivados y bajas");}
  var filtro=await Get("/ActivoFijo/Equipos?q="+Prefix+"&ubicacionId="+U2);Check(filtro.Contains("Teclados: <strong>1</strong>")&&filtro.Contains("Mouse: <strong>1</strong>"),"Cantidades respetan el filtro de ubicación");
  entrada["Id"]=nuevo.Id.ToString();entrada["Version"]=V(nuevo.Version);entrada["LicenciaWindows"]="false";entrada["AntivirusInstalado"]="false";entrada["ManejaTeclado"]="false";entrada["ManejaMouse"]="true";
  await Redirect(await Post("/ActivoFijo/Equipos/Editar",entrada),"Permite desmarcar teclado y marcar mouse");
  Db.ChangeTracker.Clear();var cambiado=await Db.AfEquipos.AsNoTracking().SingleAsync(e=>e.Id==nuevo.Id);Check(cambiado.LicenciaWindows==false,"Permite registrar ausencia de licencia Windows");Check(cambiado.AntivirusInstalado==false,"Permite registrar que no tiene antivirus");Check(!cambiado.ManejaTeclado&&cambiado.ManejaMouse,"La edición conserva exactamente las selecciones del usuario");
  Check(await Db.AfMovimientos.AnyAsync(m=>m.EquipoId==nuevo.Id&&m.Tipo==TipoMovimientoAf.Actualizacion&&m.Antes.Contains("\"ManejaTeclado\":true")&&m.Despues.Contains("\"ManejaTeclado\":false")),"Cambios de periféricos quedan en el historial del equipo");
  var hoja=await Get("/ActivoFijo/Equipos/Hoja/"+nuevo.Id);Check(hoja.Contains("Maneja teclado")&&hoja.Contains("Maneja mouse"),"Hoja de vida incluye los dos periféricos");
  Check(hoja.Contains("Monitor asociado")&&hoja.Contains("MON-"+Tag),"Hoja de vida muestra el monitor y su serial");var panel=await Panel(Usr);
  Check(panel.Categorias.Sum(x=>x.Total)==panel.Total&&panel.Ubicaciones.Sum(x=>x.Total)==panel.Total,"Dashboard distribuye todo el inventario");
  var genericos=await Db.AfEquipos.CountAsync(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&e.Especialidad==EspecialidadAf.Sistemas&&e.ResponsableId==null&&e.ResponsableGenerico!=null);
  Check(panel.Responsables.Sum(x=>x.Total)+panel.SinResponsable+genericos==panel.Total,"Responsables concilian con el total");
  Check(panel.ConAntivirus+panel.SinAntivirus+panel.AntivirusSinVerificar==panel.EquiposAntivirus,"Antivirus concilia sus tres estados");
  var dashboard=await Get("/ActivoFijo/Sistemas");Check(dashboard.Contains("Monitores y periféricos asociados")&&dashboard.Contains("Antivirus en computadores")&&dashboard.Contains("Equipos por responsable"),"Panel presenta los indicadores");
  foreach(var tipo in new[]{"Ubicaciones","Responsables","Antivirus","Monitores"}){
   var informe=await Get("/ActivoFijo/Reportes/Imprimir?tipo="+tipo+"&ubicacionId="+U1+"&categoriaId="+Categoria);
   Check(informe.Contains(tipo=="Antivirus"?"Antivirus instalado":tipo=="Monitores"?"Serial monitor":"TOTAL DE EQUIPOS"),"Reporte "+tipo);
   var archivo=await A.GetAsync("/ActivoFijo/Reportes/Exportar?tipo="+tipo+"&ubicacionId="+U1+"&categoriaId="+Categoria);var datos=await archivo.Content.ReadAsByteArrayAsync();Check(archivo.IsSuccessStatusCode&&datos.Length>2&&datos[0]=='P'&&datos[1]=='K',"Excel "+tipo);
  }
  var hoyCostos=ActivoFijoService.Hoy;
  AfMantenimiento OrdenCosto(EstadoMantenimientoAf estado,decimal costo,DateOnly? cierre,bool eliminado=false)=>new(){EquipoId=nuevo.Id,Descripcion=Prefix+" Costo",Tecnico="Prueba costos",Programada=hoyCostos,Estado=estado,Costo=costo,Cierre=cierre,Eliminado=eliminado,RegistradoPorId=Usr};
  Db.AddRange(OrdenCosto(EstadoMantenimientoAf.Finalizado,125.50m,hoyCostos),OrdenCosto(EstadoMantenimientoAf.Cancelado,997777m,hoyCostos),OrdenCosto(EstadoMantenimientoAf.Finalizado,998888m,hoyCostos.AddDays(1)),OrdenCosto(EstadoMantenimientoAf.Finalizado,999999m,hoyCostos,true));await Db.SaveChangesAsync();
  var costosHtml=await Get("/ActivoFijo/Reportes/Costos?ubicacionId="+U1+"&categoriaId="+Categoria);Check(costosHtml.Contains("Costos documentados de activos"),"Vista de costos disponible");
  var costosReporte=await Get("/ActivoFijo/Reportes/Imprimir?tipo=Costos&ubicacionId="+U1+"&categoriaId="+Categoria);
  Check((costosReporte.Contains("125.50")||costosReporte.Contains("125,50"))&&!costosReporte.Contains("997777")&&!costosReporte.Contains("998888")&&!costosReporte.Contains("999999"),"Costos excluyen cancelados, cierres futuros y órdenes eliminadas");
  var costosVacio=await Get("/ActivoFijo/Reportes/Imprimir?tipo=Costos&categoriaId="+Categoria+"&responsableId=2147483647");Check(!costosVacio.Contains("125.50")&&!costosVacio.Contains("125,50"),"Costos respetan filtro de responsable");
  var costosExcel=await A.GetAsync("/ActivoFijo/Reportes/Exportar?tipo=Costos&ubicacionId="+U1);var costoBytes=await costosExcel.Content.ReadAsByteArrayAsync();Check(costosExcel.IsSuccessStatusCode&&costoBytes.Length>2&&costoBytes[0]=='P'&&costoBytes[1]=='K',"Exporta costos a Excel");
  var fichaCosto=await Get("/ActivoFijo/Equipos/Detalle/"+nuevo.Id);Check(fichaCosto.Contains("Resumen de costos documentados"),"Ficha integral muestra el costo parcial");
  var accesoCosto=await B.GetAsync("/ActivoFijo/Reportes/Costos");Check(accesoCosto.StatusCode==System.Net.HttpStatusCode.Forbidden||accesoCosto.StatusCode==System.Net.HttpStatusCode.Redirect,"Análisis de costos protegido por permisos");
  var fotoSoporte=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jqQAAAABJRU5ErkJggg==");
  using(var cargaFoto=new System.Net.Http.MultipartFormDataContent()){
   cargaFoto.Add(new StringContent(Input(await Get("/ActivoFijo/Documentos"),"__RequestVerificationToken")),"__RequestVerificationToken");cargaFoto.Add(new StringContent(nuevo.Id.ToString()),"equipoId");cargaFoto.Add(new StringContent("Otro"),"categoria");cargaFoto.Add(new ByteArrayContent(fotoSoporte),"archivo","estado.png");
   await Redirect(await A.PostAsync("/ActivoFijo/Documentos/Cargar",cargaFoto),"Adjunta imagen del estado del equipo");
  }
  var fotoAdjunta=await Db.AfAdjuntos.AsNoTracking().SingleAsync(a=>a.EquipoId==nuevo.Id);
  var listadoFoto=await Get("/ActivoFijo/Equipos?q="+Uri.EscapeDataString(nuevo.Nombre));
  Check(listadoFoto.Contains("Archivos y fotografías")&&listadoFoto.Contains("1 imágenes / fotos")&&listadoFoto.Contains("Ver anexos (1)")&&listadoFoto.Contains("loading=\"lazy\""),"Inventario muestra imagen, miniatura y total de anexos");
  var verFoto=await A.GetAsync("/ActivoFijo/Documentos/Visualizar/"+fotoAdjunta.Id);Check(verFoto.IsSuccessStatusCode&&verFoto.Content.Headers.ContentType?.MediaType=="image/png"&&(await verFoto.Content.ReadAsByteArrayAsync()).SequenceEqual(fotoSoporte),"Vista previa entrega imagen privada");
  Check((await B.GetAsync("/ActivoFijo/Documentos/Visualizar/"+fotoAdjunta.Id)).StatusCode!=System.Net.HttpStatusCode.OK,"Vista previa protege documentos por permisos");
  await Redirect(await Post("/ActivoFijo/Documentos/Anular",new(){["id"]=fotoAdjunta.Id.ToString(),["version"]=V(fotoAdjunta.Version)}),"Anula imagen de prueba");
  var sinAnexos=await Get("/ActivoFijo/Equipos?q="+Uri.EscapeDataString(nuevo.Nombre));Check(sinAnexos.Contains("Sin anexos")&&!sinAnexos.Contains("Ver anexos (1)"),"Inventario excluye archivos anulados");
  Check((await A.GetAsync("/ActivoFijo/Documentos/Visualizar/"+fotoAdjunta.Id)).StatusCode==System.Net.HttpStatusCode.NotFound,"No visualiza imágenes anuladas");
  var formulario=await Get("/ActivoFijo/Equipos/Editar/"+nuevo.Id);
  Check(formulario.Contains("data-technical-search=\"SistemaOperativo\"")&&formulario.Contains("data-technical-search=\"TipoAlmacenamiento\"")&&formulario.Contains("data-technical-search=\"Procesador\""),"Formulario incluye tres buscadores técnicos");
  var inputs=System.Text.RegularExpressions.Regex.Matches(formulario,@"<input\b[^>]*>").Select(m=>m.Value).ToList();
  Check(inputs.Any(t=>t.Contains("name=\"ManejaMouse\"")&&t.Contains("checked=\"checked\""))&&!inputs.Any(t=>t.Contains("name=\"ManejaTeclado\"")&&t.Contains("checked=\"checked\"")),"Formulario de edición recupera las opciones guardadas");
  var reporte=await Get("/ActivoFijo/Reportes/Imprimir?tipo=Inventario&ubicacionId="+U1);Check(reporte.Contains("Maneja teclado")&&reporte.Contains("Maneja mouse")&&reporte.Contains("15 teclados y 16 mouse"),"Reporte de inventario incluye selecciones y cantidades vigentes");
  Check(reporte.Contains("Antivirus instalado"),"Inventario informa el estado del antivirus");
  var resumen=await Get("/ActivoFijo/Reportes/Imprimir?tipo=Cantidades&ubicacionId="+U1);
  Check(resumen.Contains("TOTAL DE EQUIPOS")&&resumen.Contains("Teclados asociados")&&resumen.Contains("Mouse asociados")&&resumen.Contains(">15<")&&resumen.Contains(">16<")&&resumen.Contains(">17<"),"Resumen cuenta 17 equipos vigentes, 15 teclados y 16 mouse en la ubicación");
  var resumenExcel=await A.GetAsync("/ActivoFijo/Reportes/Exportar?tipo=Cantidades&ubicacionId="+U1);
  var resumenBytes=await resumenExcel.Content.ReadAsByteArrayAsync();Check(resumenExcel.IsSuccessStatusCode&&resumenBytes.Length>2&&resumenBytes[0]=='P'&&resumenBytes[1]=='K',"Resumen de cantidades exporta Excel");
  entrada["Version"]=V(cambiado.Version);entrada["MonitorSerie"]="MON-EDIT-"+Tag;
  await Redirect(await Post("/ActivoFijo/Equipos/Editar",entrada),"Edita serial del monitor");
  Check((await Eq(nuevo.Id)).MonitorSerie=="MON-EDIT-"+Tag,"Conserva cambios del monitor");
  entrada["Version"]=V((await Eq(nuevo.Id)).Version);
  foreach(var campo in new[]{"MonitorMarca","MonitorModelo","MonitorSerie","MonitorTamano","MonitorResolucion","MonitorConexion","MonitorObservaciones"})entrada[campo]="";
  await Redirect(await Post("/ActivoFijo/Equipos/Editar",entrada),"Permite retirar datos del monitor");
  Check((await Eq(nuevo.Id)).MonitorSerie==null,"Equipo puede quedar sin monitor asociado");
  var excel=await A.GetAsync("/ActivoFijo/Reportes/Exportar?tipo=Inventario&ubicacionId="+U1);var bytes=await excel.Content.ReadAsByteArrayAsync();Check(excel.IsSuccessStatusCode&&bytes.Length>2&&bytes[0]=='P'&&bytes[1]=='K',"Exportación Excel admite las nuevas columnas");
 }
}
