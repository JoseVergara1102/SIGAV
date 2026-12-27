using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
public partial class EscenarioTh
{
 public async Task Agilidad()
 {
  await Redirigir(await Login(Admin,"admin"),"Sesión para validar trámites enlazados");
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);
  var alta=new Dictionary<string,string>{["TipoIdentificacionId"]=tipo.idTipoIdentificacion.ToString(),["NumeroIdentificacion"]=DocA,["Nombres"]=Prefix,["Apellidos"]="Agilidad",["FechaIngreso"]=Date(Hoy),["Activo"]="true",["continuar"]="contrato"};
  var formulario=await Html(await Admin.GetAsync("/TalentoHumano/Empleados/Registrar"));
  Check(!Regex.Match(formulario,"<input[^>]*id=\"NumeroIdentificacion\"[^>]*>").Value.Contains("readonly=\"readonly\""),"Identificación editable al crear una ficha");
  var respuesta=await Post(Admin,"/TalentoHumano/Empleados/Registrar",alta);
  await Redirigir(respuesta,"Guarda una sola ficha y continúa al contrato");
  EmpA=await Db.ThEmpleados.Where(e=>e.NumeroIdentificacion==DocA).Select(e=>e.Id).SingleAsync();
  Check(respuesta.Headers.Location!.ToString().Contains("empleadoId="+EmpA),"El siguiente paso recibe el ID real del colaborador");
  foreach(var ruta in new[]{"Vacaciones/Registrar","Prestamos/Registrar","Turnos/Registrar","Novedades/Registrar","Ausentismo/Registrar","Vencimientos/RegistrarCurso","Documentos/Cargar"})
  {
   var r=await Admin.GetAsync("/TalentoHumano/"+ruta+"?empleadoId="+EmpA);var html=await Html(r);
   Check(r.StatusCode==HttpStatusCode.OK&&Input(html,"EmpleadoId")==EmpA.ToString(),"Colaborador precargado sin repetir búsqueda: "+ruta);
  }
  var contrato=await Admin.GetAsync("/TalentoHumano/Contratos/Registrar?empleadoId="+EmpA);var destinoContrato=contrato.Headers.Location?.ToString()??"";
  Check(contrato.StatusCode==HttpStatusCode.Redirect&&destinoContrato.Contains("/Nomina/Contratos/Registrar")&&destinoContrato.Contains("empleadoId="+EmpA),"El contrato continúa en Nómina con el mismo colaborador");
  Check((await Html(await Admin.GetAsync("/TalentoHumano/Ficha/Index/"+EmpA))).Contains("Continúa sin volver a buscar"),"La ficha reúne los siguientes trámites");
  var datos=new Dictionary<string,string>{["EmpleadoId"]=EmpA.ToString(),["Titulo"]="Soporte original",["Categoria"]="General"};
  await Redirigir(await Upload(Admin,"/TalentoHumano/Documentos/Cargar",datos,Pdf,"soporte.pdf"),"Primera carga al expediente");
  var documento=await Db.ThDocumentos.AsNoTracking().SingleAsync(d=>d.EmpleadoId==EmpA);
  datos["Titulo"]="Intento de copia";
  await Redirigir(await Upload(Admin,"/TalentoHumano/Documentos/Cargar",datos,Pdf,"copia.pdf"),"Archivo repetido reutiliza el documento existente");
  Check(await Db.ThDocumentos.CountAsync(d=>d.EmpleadoId==EmpA)==1&&await Db.ThDocumentos.AnyAsync(d=>d.Id==documento.Id&&d.Titulo=="Soporte original"&&d.Estado==EstadoDocumento.Pendiente),"No duplica archivos ni altera su revisión");
  Check(Directory.GetFiles(PrivateRoot).Length==1,"El intento duplicado no deja archivos huérfanos");
  datos["Categoria"]="HojaDeVida";
  await Redirigir(await Upload(Admin,"/TalentoHumano/Documentos/Cargar",datos,Pdf,"otra-categoria.pdf"),"Permite el mismo soporte con un propósito documental diferente");
  Check(await Db.ThDocumentos.CountAsync(d=>d.EmpleadoId==EmpA)==2,"La deduplicación respeta la categoría del documento");
  await Db.ThEmpleados.Where(e=>e.Id==EmpA).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.Activo,false));
  var inactivo=await Admin.GetAsync("/TalentoHumano/Vacaciones/Registrar?empleadoId="+EmpA);
  Check(inactivo.StatusCode!=HttpStatusCode.OK||!(await Html(inactivo)).Contains("value=\""+EmpA+"\""),"No precarga trámites sobre colaboradores inactivos");
  Console.WriteLine("RESULTADO: contexto de colaborador, continuidad y archivos sin duplicación aprobados.");
 }
}
