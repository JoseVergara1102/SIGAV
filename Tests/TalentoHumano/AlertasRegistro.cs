using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services;
public partial class EscenarioTh
{
 private async Task AlertasRegistro()
 {
  var fin=Hoy.AddDays(-1);
  // Los contratos nacen en Nómina; Talento Humano los consulta desde el maestro compartido.
  async Task<ThContrato> Contrato(int empleado,string numero)
  {
   var inicio=Hoy.AddYears(-1);
   await Db.Database.ExecuteSqlInterpolatedAsync($@"INSERT sigavnomina.dbo.NmContrato(Numero,EmpresaId,EmpleadoId,TipoContratoId,CargoId,CentroCostoId,Inicio,Fin,Salario,TipoSalario,Periodicidad,HorasMes,Activo)
    SELECT {numero},(SELECT MIN(Id) FROM sigavnomina.dbo.NmEmpresa),{empleado},(SELECT MIN(Id) FROM sigavnomina.dbo.NmCatalogo WHERE Tipo=N'tipos-contrato' AND Codigo=N'FIJO' AND Activo=1),(SELECT MIN(Id) FROM sigavnomina.dbo.NmCatalogo WHERE Tipo=N'cargos' AND Activo=1),(SELECT MIN(Id) FROM sigavnomina.dbo.NmCatalogo WHERE Tipo=N'centros-costo' AND Activo=1),{inicio},{fin},2000000,N'Ordinario',N'Quincenal',220,1");
   return await Db.ThContratos.AsNoTracking().SingleAsync(c=>c.EmpleadoId==empleado&&c.Numero==numero);
  }
  Db.ChangeTracker.Clear();var contratoA=await Contrato(EmpA,Prefix+"C1");var contratoB=await Contrato(EmpB,Prefix+"C2");
  var poliza=new ThVencimiento{EmpleadoId=EmpA,Tipo=TipoVencimiento.Poliza,Nombre="Póliza "+Tag,FechaVencimiento=fin,DiasAnticipacion=30};
  var curso=new ThVencimiento{EmpleadoId=EmpB,Tipo=TipoVencimiento.CursoNormativo,Nombre="Curso "+Tag,FechaVencimiento=fin,DiasAnticipacion=30};
  Db.AddRange(poliza,curso);await Db.SaveChangesAsync();
  async Task<string> Centro(HttpClient client)=>await Html(await client.GetAsync("/TalentoHumano/Alertas"));
  int Contador(string html){var bloque=Regex.Match(html,"data-code=\"th.contratos\"[^>]*>([\\s\\S]*?)</li>").Groups[1].Value;var numero=Regex.Match(bloque,"class=\"nav-count\"[^>]*>([0-9]+)");return numero.Success?int.Parse(numero.Groups[1].Value):0;}
  var inicial=await Centro(A);var total=Contador(inicial);
  Check(inicial.Contains($"/TalentoHumano/Contratos/Detalle/{contratoA.Id}")&&inicial.Contains($"/TalentoHumano/Contratos/Detalle/{contratoB.Id}"),"Cada contrato tiene enlace a su propio registro");
  Check(inicial.Contains($"/TalentoHumano/Vencimientos/Detalle/{poliza.Id}")&&inicial.Contains($"/TalentoHumano/Vencimientos/DetalleCurso/{curso.Id}"),"Póliza y curso enlazan al registro correcto");
  var avisoA=new AlertaTh("Contrato",contratoA.Numero,"",fin,"",EmpA){Modulo="th.contratos",RegistroId=contratoA.Id};
  var avisoB=new AlertaTh("Contrato",contratoB.Numero,"",fin,"",EmpB){Modulo="th.contratos",RegistroId=contratoB.Id};
  var claveA=NotificacionesService.ClaveTalentoHumano(avisoA);var claveB=NotificacionesService.ClaveTalentoHumano(avisoB);
  Check(claveA!=claveB,"Contratos con la misma fecha conservan avisos independientes");
  var ajena=await B.GetAsync($"/TalentoHumano/Contratos/Detalle/{contratoA.Id}");Check(Denied(ajena),"Una cuenta del portal no abre el registro administrativo");
  Check(await Db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={UsrB} AND Clave={claveA}").SingleAsync()==0,"Un acceso denegado no marca el aviso");
  var detalle=await A.GetAsync($"/TalentoHumano/Contratos/Detalle/{contratoA.Id}");var html=await Html(detalle);var contenido=Regex.Match(html,"<main[^>]*id=\"mainContent\"[^>]*>([\\s\\S]*?)</main>").Groups[1].Value;Check(detalle.StatusCode==HttpStatusCode.OK&&contenido.Contains(contratoA.Numero)&&!contenido.Contains(contratoB.Numero),"El detalle abre solo el contrato seleccionado");
  Check(Contador(html)==total-1,"El contador lateral baja inmediatamente al entrar al registro");
  var vistos=await Centro(A);Check(!vistos.Contains($"data-alert-key=\"{claveA}\""),"El centro oculta el aviso vencido que ya fue visto");
  Check(Regex.IsMatch(vistos,$"data-alert-key=\"{claveB}\" data-alert-read=\"false\""),"Leer un contrato no descarta otro con el mismo vencimiento");
  Check(Contador(await Centro(Admin))==total,"La lectura de una cuenta no reduce el contador de otra");
  await A.GetAsync($"/TalentoHumano/Contratos/Detalle/{contratoA.Id}");Check(Contador(await Centro(A))==total-1,"Volver al detalle no descuenta dos veces");
  Db.ChangeTracker.Clear();var actual=await Db.ThContratos.AsNoTracking().SingleAsync(c=>c.Id==contratoA.Id);Check(actual.Estado==EstadoContrato.Activo&&actual.Fin==fin,"La lectura no finaliza ni modifica el contrato");
  Check((await A.GetAsync($"/TalentoHumano/Vencimientos/Detalle/{poliza.Id}")).StatusCode==HttpStatusCode.OK&&(await A.GetAsync($"/TalentoHumano/Vencimientos/DetalleCurso/{curso.Id}")).StatusCode==HttpStatusCode.OK,"Póliza y curso se consultan directamente sin exigir edición");
  var nuevoFin=fin.AddDays(-1);var editar=await Db.ThContratos.SingleAsync(c=>c.Id==contratoA.Id);editar.Fin=nuevoFin;await Db.SaveChangesAsync();var cambio=await Centro(A);Check(Contador(cambio)==total,"Un cambio de vencimiento vuelve a generar un aviso pendiente");
  foreach(var fecha in new[]{Hoy,Hoy.AddDays(1)})
  {
   var vigente=await Db.ThContratos.SingleAsync(c=>c.Id==contratoA.Id);vigente.Fin=fecha;await Db.SaveChangesAsync();
   var claveVigente=NotificacionesService.ClaveTalentoHumano(avisoA with{Fecha=fecha});
   await A.GetAsync($"/TalentoHumano/Contratos/Detalle/{contratoA.Id}");var centro=await Centro(A);
   Check(Regex.IsMatch(centro,$"data-alert-key=\"{claveVigente}\" data-alert-read=\"true\""),fecha==Hoy?"El aviso de hoy sigue visible aunque esté visto":"El aviso próximo sigue visible aunque esté visto");
  }
  await B.GetAsync("/TalentoHumano/Portal/MiFicha");Check(await Db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={UsrB} AND Clave={claveB}").SingleAsync()==1,"La ficha personal marca el aviso propio desde el portal");
  Console.WriteLine("RESULTADO: enlaces directos, lectura personal, contador e independencia de avisos aprobados.");
 }
}
