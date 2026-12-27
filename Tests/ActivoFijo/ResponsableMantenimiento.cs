using Microsoft.EntityFrameworkCore;
using Sigav.Services.ActivoFijo;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
public partial class EscenarioAf
{
 public async Task ResponsableMantenimiento()
 {
  await Preparar();await Equipos();
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);
  var empleado=new ThEmpleado{UsuarioId=Usr,TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=Prefix+"A",Nombres=Prefix,Apellidos="Técnico",FechaIngreso=ActivoFijoService.Hoy,Activo=true,FechaRegistro=ActivoFijoService.Ahora};
  Db.ThEmpleados.Add(empleado);await Db.SaveChangesAsync();
  try{
   var proveedor=new AfProveedor{Nombre=Prefix+" Proveedor",Activo=true};Db.AfProveedores.Add(proveedor);await Db.SaveChangesAsync();
   var form=await Get("/ActivoFijo/Mantenimientos/Registrar?equipoId="+E1);
   Check(form.Contains("Interno")&&form.Contains("Externo")&&form.Contains(empleado.Nombres)&&form.Contains(proveedor.Nombre),"Formulario ofrece personal de Sistemas y proveedores");
   Dictionary<string,string> Orden(string modo)=>new(){["EquipoId"]=E1.ToString(),["Tipo"]="Preventivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" "+modo,["modalidad"]=modo,["tecnicoColaboradorId"]=empleado.Id.ToString(),["ProveedorId"]=proveedor.Id.ToString()};
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",Orden("Interno")),"Programa mantenimiento interno");
   var interna=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" Interno");
   Check(interna.Tecnico==empleado.NombreCompleto&&interna.ProveedorId==null,"Interno guarda colaborador e ignora proveedor");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",Orden("Externo")),"Programa mantenimiento externo");
   var externa=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" Externo");
   Check(externa.Tecnico==proveedor.Nombre&&externa.ProveedorId==proveedor.Id,"Externo guarda proveedor seleccionado");
   var invalida=Orden("Interno");invalida["tecnicoColaboradorId"]="2147483647";invalida["Descripcion"]=Prefix+" Inválida";
   Check((await Post("/ActivoFijo/Mantenimientos/Registrar",invalida)).StatusCode==System.Net.HttpStatusCode.OK&&!await Db.AfMantenimientos.AnyAsync(o=>o.Descripcion==Prefix+" Inválida"),"Rechaza colaborador inexistente");
   empleado.Activo=false;await Db.SaveChangesAsync();invalida["tecnicoColaboradorId"]=empleado.Id.ToString();
   Check((await Post("/ActivoFijo/Mantenimientos/Registrar",invalida)).StatusCode==System.Net.HttpStatusCode.OK&&!await Db.AfMantenimientos.AnyAsync(o=>o.Descripcion==Prefix+" Inválida"),"Rechaza colaborador inactivo");
   var equipos=await Get("/ActivoFijo/Equipos/Registrar");
   Check(equipos.Contains("192.168.1.2")&&equipos.Contains("192.168.1.199")&&!equipos.Contains("192.168.1.200")&&equipos.Contains("data-technical-search=\"Ip\""),"IP incluye rango solicitado y buscador");
  }finally{Db.ChangeTracker.Clear();await Db.ThEmpleados.Where(e=>e.Id==empleado.Id).ExecuteDeleteAsync();}
 }
}