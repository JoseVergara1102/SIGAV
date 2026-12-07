using Microsoft.EntityFrameworkCore;
using System.Net;
public partial class EscenarioTh
{
 public async Task Firmas()
 {
  var rolOriginal=await Db.Usuarios.Where(u=>u.idCliente==UsrA).Select(u=>u.idRol).SingleAsync();
  var rolTh=await Db.Roles.Where(r=>r.nombre=="Talento Humano").Select(r=>r.idRol).SingleAsync();
  var cargo=await Db.ThCargos.Where(c=>c.Id==CargoId).Select(c=>c.Nombre).SingleAsync();
  var nombre=await Db.Usuarios.Where(u=>u.idCliente==UsrA).Select(u=>u.nombre).SingleAsync();
  try
  {
   await Db.Usuarios.Where(u=>u.idCliente==UsrA).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,rolTh).SetProperty(u=>u.FirmaImagen,Png).SetProperty(u=>u.FirmaTipo,"image/png"));
   using var emisor=Cliente();await Login(emisor,UserA);
   var campos=new Dictionary<string,string>{["EmpleadoId"]=EmpB.ToString(),["Tipo"]="Certificado laboral",["Titulo"]="Firma automática "+Tag,["Contenido"]="Constancia de prueba "+Tag,["Firmante"]="Nombre manipulado",["CargoFirmante"]="Cargo manipulado",["CargoFirmanteId"]=int.MaxValue.ToString()};
   await Post(emisor,"/TalentoHumano/Certificados/Registrar",campos);
   var c=await Db.ThCertificados.AsNoTracking().SingleAsync(c=>c.EmpleadoId==EmpB&&c.Titulo=="Firma automática "+Tag);
   Check(c.Firmante==nombre&&c.CargoFirmante==cargo&&c.EmitidoPorId==UsrA&&c.FirmaImagen!.SequenceEqual(Png),"Emisión toma nombre, cargo vinculado y firma del usuario emisor");
   var html=await emisor.GetStringAsync("/TalentoHumano/Certificados/Imprimir/"+c.Id);
   Check(WebUtility.HtmlDecode(html).Contains("data:image/png;base64,"+Convert.ToBase64String(Png)),"Imagen de firma incorporada al certificado");
   await Db.Usuarios.Where(u=>u.idCliente==UsrA).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.FirmaImagen,(byte[]?)null).SetProperty(u=>u.FirmaTipo,(string?)null));
   var copia=await Db.ThCertificados.AsNoTracking().SingleAsync(d=>d.Id==c.Id);Check(copia.FirmaImagen!.SequenceEqual(Png),"El certificado conserva la firma usada aunque la cuenta cambie");
   await Db.ThEmpleados.Where(e=>e.Id==EmpA).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.UsuarioId,(int?)null));
   var seleccion=await emisor.GetStringAsync("/TalentoHumano/Certificados/Registrar?empleadoId="+EmpB);
   Check(seleccion.Contains("select")&&seleccion.Contains("name=\"CargoFirmanteId\""),"Sin ficha de colaborador se muestran cargos del sistema");
   campos["Titulo"]="Cargo inválido "+Tag;await Post(emisor,"/TalentoHumano/Certificados/Registrar",campos);
   Check(!await Db.ThCertificados.AnyAsync(d=>d.Titulo=="Cargo inválido "+Tag),"No se puede usar un cargo inexistente para firmar");
   campos["CargoFirmanteId"]=CargoId.ToString();campos["Titulo"]="Cargo elegido "+Tag;await Post(emisor,"/TalentoHumano/Certificados/Registrar",campos);
   Check(await Db.ThCertificados.AnyAsync(d=>d.Titulo=="Cargo elegido "+Tag&&d.Firmante==nombre&&d.CargoFirmante==cargo),"Sin ficha vinculada se permite un cargo activo del catálogo");
   using var respuesta=await emisor.GetAsync("/TalentoHumano/Certificados/Imprimir/"+c.Id+"?pdf=1");
   var bytes=await respuesta.Content.ReadAsByteArrayAsync();
   Check(respuesta.StatusCode==HttpStatusCode.OK&&respuesta.Content.Headers.ContentType?.MediaType=="application/pdf"&&System.Text.Encoding.ASCII.GetString(bytes,0,5)=="%PDF-","PDF institucional generado con firma y sin encabezados del navegador");
   Directory.CreateDirectory(Path.Combine(Root,"artifacts","firmas"));await File.WriteAllBytesAsync(Path.Combine(Root,"artifacts","firmas","certificado-prueba.pdf"),bytes);
  }
  finally
  {
   Db.ChangeTracker.Clear();
   await Db.ThEmpleados.Where(e=>e.Id==EmpA).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.UsuarioId,(int?)UsrA));
   await Db.Usuarios.Where(u=>u.idCliente==UsrA).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,rolOriginal).SetProperty(u=>u.FirmaImagen,(byte[]?)null).SetProperty(u=>u.FirmaTipo,(string?)null));
  }
 }
}
