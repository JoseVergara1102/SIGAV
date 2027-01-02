using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 public async Task Salarios()
 {
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.codigo=="CC"&&t.estado);var rol=await Db.Roles.SingleAsync(r=>r.nombre=="Usuario");
  var usuario=new Usuario{usuario=UserA,nombre=Prefix,idRol=rol.idRol,idTipoIdentificacion=tipo.idTipoIdentificacion,numeroIdentificacion=DocA,pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true,fechaRegistro=RelojTh.Ahora};Db.Usuarios.Add(usuario);await Db.SaveChangesAsync();UsrA=usuario.idCliente;
  var a=new ThEmpleado{TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=DocA,Nombres=Prefix,Apellidos="Salarial A",FechaIngreso=Hoy,FechaRegistro=RelojTh.Ahora,Activo=true,UsuarioId=UsrA};
  var b=new ThEmpleado{TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=DocB,Nombres=Prefix,Apellidos="Salarial B",FechaIngreso=Hoy,FechaRegistro=RelojTh.Ahora,Activo=true};Db.ThEmpleados.AddRange(a,b);await Db.SaveChangesAsync();EmpA=a.Id;EmpB=b.Id;
  await Redirigir(await Login(Admin,"admin"),"Sesión administrativa para salarios");await Redirigir(await Login(A,UserA),"Sesión de colaborador sin permiso salarial");
  var lista=await Admin.GetAsync("/TalentoHumano/Salarios?q="+Prefix);Check(lista.StatusCode==HttpStatusCode.OK&&(await Html(lista)).Contains("Sin registrar"),"Todos los colaboradores tienen espacio salarial aunque falte el valor");
  Check(Denied(await A.GetAsync("/TalentoHumano/Salarios/Detalle/"+EmpA)),"El rol Usuario no consulta salarios administrativos");
  Dictionary<string,string> Datos(string? version=null)=>new(){["EmpleadoId"]=EmpA.ToString(),["SalarioBase"]="1850000.50",["VigenteDesde"]=Date(Hoy),["Motivo"]="Registro de prueba",["Version"]=version??""};
  await Redirigir(await Post(Admin,"/TalentoHumano/Salarios/Editar",Datos()),"Registro manual del salario");
  var actual=await Db.Set<ThSalario>().AsNoTracking().SingleAsync(s=>s.EmpleadoId==EmpA);
  Check(actual.SalarioBase==1850000.50m&&actual.Origen=="Manual"&&await Db.Set<ThCambioSalario>().CountAsync(c=>c.EmpleadoId==EmpA)==1,"El salario guarda centavos, origen e historial");
  var detalle=await Html(await Admin.GetAsync("/TalentoHumano/Salarios/Detalle/"+EmpA));Check(detalle.Contains("Historial salarial"),"Detalle salarial muestra el historial");
  Check((await Html(await Admin.GetAsync("/TalentoHumano/Ficha/Index/"+EmpA))).Contains("INFORMACIÓN SALARIAL"),"La ficha del colaborador muestra el salario al perfil autorizado");
  Check(!(await Html(await A.GetAsync("/TalentoHumano/Portal/MiFicha"))).Contains("INFORMACIÓN SALARIAL"),"El portal no expone la sección salarial administrativa");
  Check(Denied(await Post(A,"/TalentoHumano/Salarios/Editar",Datos(Convert.ToBase64String(actual.Version)))),"POST directo no permite cambiar salarios sin permiso");
  var invalido=Datos(Convert.ToBase64String(actual.Version));invalido["SalarioBase"]="-1";
  Check((await Post(Admin,"/TalentoHumano/Salarios/Editar",invalido)).StatusCode==HttpStatusCode.OK,"Un salario negativo conserva el formulario y se rechaza");
  await Redirigir(await Post(Admin,"/TalentoHumano/Salarios/Editar",Datos(Convert.ToBase64String(actual.Version))),"Actualización con versión vigente");
  Check((await Post(Admin,"/TalentoHumano/Salarios/Editar",Datos(Convert.ToBase64String(actual.Version)))).StatusCode==HttpStatusCode.OK,"Una versión anterior no sobrescribe un cambio salarial");
  var actor=await Db.Usuarios.AsNoTracking().FirstAsync(u=>u.estado&&u.Rol.nombre=="Administrador");
  using var scope=App.Services.CreateScope();var scopedDb=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var accessor=scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();var anterior=accessor.HttpContext;
  accessor.HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,actor.idCliente.ToString())],"PruebaSalarios"))};
  try{
   var servicio=scope.ServiceProvider.GetRequiredService<SalariosTalentoService>();
   await using var tx=await scopedDb.Database.BeginTransactionAsync();
   var datos=new[]{new SalarioNomina("CC",DocA,9000000,Hoy,1),new SalarioNomina("CC",DocB,2500000,Hoy,2)};
   var resultado=await servicio.AplicarNomina(datos);
   Check(resultado.ConservadosManuales>=1&&(await scopedDb.Set<ThSalario>().AsNoTracking().SingleAsync(s=>s.EmpleadoId==EmpA)).SalarioBase==1850000.50m,"La sincronización conserva el valor manual de SIGAV");
   Check(await scopedDb.Set<ThSalario>().AnyAsync(s=>s.EmpleadoId==EmpB&&s.SalarioBase==2500000&&s.Origen=="NOMINA_EXTERNA"),"Carga el sueldo básico del colaborador coincidente");
   Check((await servicio.AplicarNomina(datos)).Actualizados==0,"Repetir la sincronización no duplica cambios salariales");
   await scopedDb.Set<ThSalario>().Where(s=>s.EmpleadoId==EmpB).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Origen,"Nómina SIGAV"));scopedDb.ChangeTracker.Clear();
   await servicio.AplicarNomina([new SalarioNomina("CC",DocB,1000000,Hoy,4)]);Check((await scopedDb.Set<ThSalario>().AsNoTracking().SingleAsync(s=>s.EmpleadoId==EmpB)).SalarioBase==2500000,"La sincronización externa conserva un aumento registrado en SIGAV");
   await scopedDb.Set<ThSalario>().Where(s=>s.EmpleadoId==EmpB).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Origen,"NOMINA_EXTERNA"));scopedDb.ChangeTracker.Clear();
   await servicio.AplicarNomina([new SalarioNomina("CE",DocB,7000000,Hoy,3)]);
   Check((await scopedDb.Set<ThSalario>().AsNoTracking().SingleAsync(s=>s.EmpleadoId==EmpB)).SalarioBase==2500000,"El cruce verifica tipo y número de identificación");
   Check(!await scopedDb.Auditoria.AnyAsync(r=>(r.Entidad==nameof(ThSalario)||r.Entidad==nameof(ThCambioSalario))&&((r.Despues??"").Contains("1850000")||(r.Despues??"").Contains("2500000"))),"La auditoría general no expone valores salariales");
   await tx.RollbackAsync();scopedDb.ChangeTracker.Clear();
  }finally{accessor.HttpContext=anterior;}
  Check(!await Db.Set<ThSalario>().AnyAsync(s=>s.EmpleadoId==EmpB),"Las pruebas de nómina revierten sus cambios sin modificar salarios reales");
  Console.WriteLine("RESULTADO: salarios, permisos, historial, concurrencia y cruce con nómina aprobados.");
 }
}
