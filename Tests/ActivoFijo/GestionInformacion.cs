using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task GestionInformacion()
 {
  await Preparar();var hoy=ActivoFijoService.Hoy;var ruta="/ActivoFijo/GestionInformacion";var inicioMes=new DateOnly(hoy.Year,hoy.Month,1);var finMes=inicioMes.AddMonths(1);
  var copiasIniciales=await Db.AfGestionesInformacion.AsNoTracking().Where(g=>g.Proceso==ProcesoGi.Respaldos&&g.Estado==EstadoGi.Finalizado&&g.Ejecutada>=inicioMes&&g.Ejecutada<finMes).Select(g=>g.DatosJson).ToListAsync();var fallidasIniciales=copiasIniciales.Count(j=>System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(j)!.GetValueOrDefault("resultadoCopia")=="Fallida");
  var sinPermiso=await B.GetAsync(ruta);Check(sinPermiso.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"Gestión de Información rechaza acceso sin permiso");
  foreach(var p in ProcedimientosGi.Todos)
  {
   var pagina=await Get(ruta+"/Procedimiento?proceso="+p.Id);Check(pagina.Contains(p.Nombre)&&pagina.Contains("Ruta del procedimiento"),"Caracterización digital: "+p.Codigo);
   pagina=await Get(ruta+"/Registrar?proceso="+p.Id);Check(pagina.Contains("Datos["+p.Campos[0].Clave+"]"),"Formulario específico: "+p.Codigo);
   var calendario=await Get(ruta+$"/Agenda?anio={hoy.Year}&mes={hoy.Month}&proceso={p.Id}");Check(calendario.Contains("+ Programar")&&calendario.Contains("Calendario de procedimientos"),"Calendario permite programar: "+p.Codigo);
   var fechaElegida=await Get(ruta+$"/Registrar?proceso={p.Id}&fecha={hoy:yyyy-MM-dd}");Check(Input(fechaElegida,"Limite")==hoy.ToString("yyyy-MM-dd"),"Fecha del calendario llega al formulario: "+p.Codigo);
   var datos=new Dictionary<string,string>{["Proceso"]=p.Id.ToString(),["Titulo"]=Prefix+" "+p.Id,["Responsable"]="Coordinador de Sistemas",["Unidad"]="Gestión de la Información",["Solicitante"]="Unidad solicitante",["Descripcion"]="Prueba integral de procedimiento digital",["Fecha"]=hoy.AddDays(-2).ToString("yyyy-MM-dd"),["Limite"]=hoy.AddDays(-1).ToString("yyyy-MM-dd")};
   foreach(var c in p.Campos)datos["Datos["+c.Clave+"]"]=c.Tipo=="date"?hoy.ToString("yyyy-MM-dd"):c.Tipo=="copia"?"Exitosa":c.Tipo=="operacion"?"Alta":c.Cierre?"":"Referencia de prueba";
   if(p.Id==ProcesoGi.Plataformas){datos["Datos[rrhh]"]="";var respuesta=await Post(ruta+"/Registrar",datos,origen:ruta);Check(respuesta.StatusCode==HttpStatusCode.OK&&!await Db.AfGestionesInformacion.AnyAsync(g=>g.Titulo==Prefix+" "+p.Id),"Alta de usuario exige notificación de RR. HH.");datos["Datos[rrhh]"]="Correo RRHH-PRUEBA";}
   await Redirect(await Post(ruta+"/Registrar",datos,origen:ruta),"Programación de "+p.Codigo);
   var g=await Db.AfGestionesInformacion.AsNoTracking().SingleAsync(g=>g.Titulo==Prefix+" "+p.Id);
   await Post(ruta+"/Finalizar",new(){["id"]=g.Id.ToString(),["version"]=V(g.Version),["resultado"]="Intento sin iniciar"},origen:ruta);
   Check(await Db.AfGestionesInformacion.AnyAsync(x=>x.Id==g.Id&&x.Estado==EstadoGi.Programado),"Cierre exige actividad en ejecución: "+p.Codigo);
   await Post(ruta+"/Iniciar",new(){["id"]=g.Id.ToString(),["version"]=V(g.Version)},origen:ruta);
   g=await Db.AfGestionesInformacion.AsNoTracking().SingleAsync(x=>x.Id==g.Id);
   await Post(ruta+"/Finalizar",new(){["id"]=g.Id.ToString(),["version"]=V(g.Version),["resultado"]="Intento incompleto"},origen:ruta);
   Check(await Db.AfGestionesInformacion.AnyAsync(x=>x.Id==g.Id&&x.Estado==EstadoGi.EnCurso),"Cierre exige formulario y evidencia: "+p.Codigo);
   var edicion=await Get(ruta+"/Editar/"+g.Id);Check(edicion.Contains("Actualizar actividad"),"Edición operativa: "+p.Codigo);
   datos["Id"]=g.Id.ToString();datos["Version"]=V(g.Version);foreach(var c in p.Campos.Where(c=>c.Cierre))datos["Datos["+c.Clave+"]"]=c.Tipo=="date"?hoy.ToString("yyyy-MM-dd"):c.Tipo=="copia"?"Fallida":"Verificación documentada y soporte de prueba";
   await Redirect(await Post(ruta+"/Editar",datos,origen:ruta),"Resultado del procedimiento guardado: "+p.Codigo);
   g=await Db.AfGestionesInformacion.AsNoTracking().SingleAsync(x=>x.Id==g.Id);
   var versionAnterior=V(g.Version);
   await Post(ruta+"/Seguimiento",new(){["id"]=g.Id.ToString(),["version"]=versionAnterior,["nota"]="Seguimiento de verificación"},origen:ruta);
   await Post(ruta+"/Seguimiento",new(){["id"]=g.Id.ToString(),["version"]=versionAnterior,["nota"]="Nota obsoleta"},origen:ruta);
   Check(!await Db.AfSeguimientosGi.AnyAsync(s=>s.GestionId==g.Id&&s.Nota=="Nota obsoleta"),"Concurrencia protege el seguimiento: "+p.Codigo);
   g=await Db.AfGestionesInformacion.AsNoTracking().SingleAsync(x=>x.Id==g.Id);
   var html=await Get(ruta+"/Detalle/"+g.Id);using var multipart=new MultipartFormDataContent();multipart.Add(new StringContent(Input(html,"__RequestVerificationToken")),"__RequestVerificationToken");multipart.Add(new StringContent(g.Id.ToString()),"id");multipart.Add(new StringContent(V(g.Version)),"version");multipart.Add(new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\nEvidencia interna de prueba\n%%EOF")),"archivo","evidencia.pdf");
   await Redirect(await A.PostAsync(ruta+"/Adjuntar",multipart),"Evidencia privada: "+p.Codigo);
   var evidencia=await Db.AfEvidenciasGi.AsNoTracking().SingleAsync(a=>a.GestionId==g.Id);var descarga=await A.GetAsync(ruta+"/Descargar/"+evidencia.Id);Check(descarga.IsSuccessStatusCode&&(await descarga.Content.ReadAsByteArrayAsync()).Length>0,"Descarga autorizada de evidencia: "+p.Codigo);
   g=await Db.AfGestionesInformacion.AsNoTracking().SingleAsync(x=>x.Id==g.Id);
   await Post(ruta+"/Finalizar",new(){["id"]=g.Id.ToString(),["version"]=V(g.Version),["resultado"]="Intervención finalizada, evidencias verificadas"},origen:ruta);
   g=await Db.AfGestionesInformacion.AsNoTracking().SingleAsync(x=>x.Id==g.Id);Check(g.Estado==EstadoGi.Finalizado&&g.Ejecutada==hoy&&g.CerradoPorId==Usr,"Cierre con fecha real y autor: "+p.Codigo);
   datos["Version"]=V(g.Version);datos["Titulo"]="Modificación indebida";await Post(ruta+"/Editar",datos,origen:ruta);Check(await Db.AfGestionesInformacion.AnyAsync(x=>x.Id==g.Id&&x.Titulo.StartsWith(Prefix)),"Registro cerrado queda protegido: "+p.Codigo);
   html=await Get(ruta+"/Detalle/"+g.Id);Check(html.Contains("Historial y trazabilidad")&&html.Contains("Consultar formulario conservado"),"Consulta de historial y versiones: "+p.Codigo);
   html=await Get(ruta+"/Acta/"+g.Id);Check(html.Contains("SHA-256")&&html.Contains("Intervención finalizada"),"Acta con resultado y evidencia: "+p.Codigo);
  }
  var informe=await Get(ruta+$"/Informe?anio={hoy.Year}&mes={hoy.Month}");Check(informe.Contains("Respaldos documentados por fecha real")&&informe.Contains("Cronograma de mantenimiento"),"Informe mensual integra procedimientos, respaldos y mantenimiento");
  Check(informe.Contains($"{fallidasIniciales+1} fallidos"),"Respaldo fallido documentado se reporta como fallo al cerrar");
  var planAnual=await Get(ruta+"/PlanAnual?anio="+hoy.Year);Check(planAnual.Contains("Plan de trabajo anual")&&planAnual.Contains(Prefix),"Plan anual imprimible incluye actividades reales");
  var exportado=await A.GetAsync(ruta+$"/Exportar?anio={hoy.Year}&mes={hoy.Month}");Check(exportado.IsSuccessStatusCode&&exportado.Content.Headers.ContentType?.MediaType=="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","Informe exportable a Excel");
  var lista=await Get(ruta+"/Registros?anio="+hoy.Year);Check(lista.Contains(Prefix),"Plan anual consulta actividades persistidas");
  Check((await A.GetAsync(ruta+"/Registros?mes=13")).StatusCode==HttpStatusCode.BadRequest,"Filtros invalidos rechazados");
  var modulo=await Db.Modulos.SingleAsync(m=>m.Codigo=="af.sistemas.gestion");var rol=await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync();Db.Permisos.Add(new PermisoRol{RolId=rol,ModuloId=modulo.Id,Consultar=true});await Db.SaveChangesAsync();
  var registro=await Db.AfGestionesInformacion.AsNoTracking().FirstAsync(g=>g.Titulo.StartsWith(Prefix));var lectura=await B.GetAsync(ruta+"/Detalle/"+registro.Id);Check(lectura.IsSuccessStatusCode,"Rol de consulta accede al registro");var intento=await Post(ruta+"/Iniciar",new(){["id"]=registro.Id.ToString(),["version"]=V(registro.Version)},B,ruta+"/Detalle/"+registro.Id);Check(intento.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect&&intento.Headers.Location!.ToString().Contains("AccesoDenegado"),"Rol de consulta no puede ejecutar cambios");
  await Db.Permisos.Where(p=>p.RolId==rol&&p.ModuloId==modulo.Id).ExecuteDeleteAsync();
 }
}
