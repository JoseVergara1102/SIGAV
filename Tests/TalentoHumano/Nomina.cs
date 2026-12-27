using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 public async Task Nomina()
 {
  Check(OrigenNominaService.CodigoIdentificacion("13")=="CC"&&OrigenNominaService.CodigoIdentificacion("12")=="TI","El catálogo de ORIGEN reconoce CC y TI sin depender de IDs internos");
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.codigo=="CC"&&t.estado);
  var existente=new ThEmpleado{TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=DocA,Nombres=Prefix,Apellidos="Existente",FechaIngreso=Hoy,FechaRegistro=RelojTh.Ahora,Activo=true};Db.ThEmpleados.Add(existente);await Db.SaveChangesAsync();EmpA=existente.Id;
  var actor=await Db.Usuarios.AsNoTracking().FirstAsync(u=>u.estado&&u.Rol.nombre=="Administrador");
  using var scope=App.Services.CreateScope();var accessor=scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();var anterior=accessor.HttpContext;
  accessor.HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,actor.idCliente.ToString())],"PruebaNomina"))};
  try{
   var servicio=scope.ServiceProvider.GetRequiredService<ImportacionColaboradoresService>();
   FilaColaborador Fila(int n,string documento)=>new(){Fila=n,Campos=new(){["ORIGEN"]="NOMINA_EXTERNA",["ESTADOCONTRATO"]="0",["TIPOIDENTIFICACION"]="CC",["NUMEROIDENTIFICACION"]=documento,["NOMBRES"]=Prefix,["APELLIDOS"]="Nuevo",["FECHAINGRESO"]=Hoy.ToString("yyyy-MM-dd"),["ACTIVO"]="SI"}};
   var filas=new List<FilaColaborador>{Fila(1,DocA),Fila(2,DocB),Fila(3,Prefix+"Pendiente")};filas[2].Errores.Add("Tipo de identificación pendiente.");
   var lote=new ThImportacion{Tipo="Colaboradores",UsuarioId=actor.idCliente,Sha256=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N"),NombreArchivo="ORIGEN Nómina prueba",Fecha=RelojTh.Ahora,Filas=3,DatosJson=JsonSerializer.Serialize(filas)};
   Db.ThImportaciones.Add(lote);await Db.SaveChangesAsync();Importaciones.Add(lote.Id);
   var vista=new ImportacionColaboradoresVista{Lote=lote,Filas=filas};Check(vista.EsNomina&&vista.PuedeConfirmar,"Una fila pendiente no bloquea la selección de filas válidas de nómina");
   try{await servicio.Confirmar(lote.Id,[3]);throw new Exception("Se permitió una fila con errores.");}catch(ReglaThException){Check(!await Db.ThEmpleados.AnyAsync(e=>e.NumeroIdentificacion==DocB),"Seleccionar una fila inválida no crea colaboradores");}
   var scopedDb=scope.ServiceProvider.GetRequiredService<Sigav.Data.SigavSeguridadContext>();
   await using(var externa=await scopedDb.Database.BeginTransactionAsync()){
    await servicio.Confirmar(lote.Id,[1,2]);Check(await scopedDb.ThEmpleados.AnyAsync(e=>e.NumeroIdentificacion==DocB),"La carga participa en una transacción externa");await externa.RollbackAsync();
   }
   scopedDb.ChangeTracker.Clear();Check(!await Db.ThEmpleados.AnyAsync(e=>e.NumeroIdentificacion==DocB),"Revertir la transacción externa revierte también la incorporación");
   await servicio.Confirmar(lote.Id,[1,2]);
   Check(await Db.ThEmpleados.CountAsync(e=>e.NumeroIdentificacion==DocB)==1,"Incorpora solo la fila seleccionada que aún no existe");
   Check(await Db.ThEmpleados.AnyAsync(e=>e.Id==EmpA&&e.Apellidos=="Existente"),"La confirmación conserva la ficha ya existente y evita duplicados");
   Check(!await Db.ThEmpleados.AnyAsync(e=>e.NumeroIdentificacion==Prefix+"Pendiente"),"No incorpora filas pendientes ni no seleccionadas");
   try{await servicio.Confirmar(lote.Id,[2]);throw new Exception("Se confirmó dos veces.");}catch(ReglaThException){Check(await Db.ThEmpleados.CountAsync(e=>e.NumeroIdentificacion==DocB)==1,"Repetir confirmación no crea otra ficha");}
   var excel=Fila(4,Prefix+"Excel");excel.Campos.Remove("ORIGEN");excel.Errores.Add("Error de plantilla");Check(!new ImportacionColaboradoresVista{Lote=new ThImportacion{Fecha=RelojTh.Ahora},Filas=[excel]}.PuedeConfirmar,"La plantilla Excel mantiene su validación completa del lote");
  }finally{accessor.HttpContext=anterior;}
  Console.WriteLine("RESULTADO: identificación, selección de nómina, concurrencia de fichas existentes y confirmación sin duplicados aprobados.");
 }
}
