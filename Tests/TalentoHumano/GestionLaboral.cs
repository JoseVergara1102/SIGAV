using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
public partial class EscenarioTh
{
 public async Task GestionLaboral()
 {
  foreach(var ruta in new[]{"Novedades","Novedades/Registrar","Vacaciones","Vacaciones/Registrar","Prestamos","Prestamos/Registrar","Certificados","Certificados/Registrar"})Check((await Admin.GetAsync("/TalentoHumano/"+ruta)).StatusCode==HttpStatusCode.OK,"Gestión laboral disponible: "+ruta);
  foreach(var codigo in new[]{"INCAPACIDAD","CALAMIDAD_FAMILIAR","PERMISO_REMUNERADO","PERMISO_NO_REMUNERADO"})Check(await Db.ThMotivos.AnyAsync(m=>m.Codigo==codigo&&m.Activo),"Motivo disponible: "+codigo);
  var incapacidad=await Db.ThMotivos.Where(m=>m.Codigo=="INCAPACIDAD").Select(m=>m.Id).SingleAsync();
  await Post(Admin,"/TalentoHumano/Novedades/Registrar",new(){["EmpleadoId"]=EmpA.ToString(),["MotivoId"]=incapacidad.ToString(),["Inicio"]=Moment(Hoy.AddDays(2).ToDateTime(new(7,0))),["Fin"]=Moment(Hoy.AddDays(2).ToDateTime(new(15,0))),["Horas"]="8",["Observacion"]=Prefix+"_incapacidad"});
  var novedad=await Db.ThAusencias.AsNoTracking().SingleAsync(a=>a.EmpleadoId==EmpA&&a.Observacion==Prefix+"_incapacidad");
  Check(novedad.Estado==EstadoNovedad.Pendiente,"Incapacidad queda pendiente de aprobación");
  await Post(Admin,"/TalentoHumano/Novedades/Aprobar",new(){["id"]=novedad.Id.ToString(),["version"]=Convert.ToBase64String(novedad.Version)});
  Check(await Db.ThAusencias.AnyAsync(a=>a.Id==novedad.Id&&a.Estado==EstadoNovedad.Aprobada),"Incapacidad aprobada e integrada a novedades");
  var vacaciones=new Dictionary<string,string>{["EmpleadoId"]=EmpA.ToString(),["CausacionInicio"]=Date(Hoy.AddYears(-1)),["CausacionFin"]=Date(Hoy.AddDays(-1)),["Inicio"]=Date(Hoy.AddDays(30)),["Fin"]=Date(Hoy.AddDays(34)),["Reintegro"]=Date(Hoy.AddDays(35)),["DiasHabiles"]="5",["Observaciones"]=Prefix};
  await Post(Admin,"/TalentoHumano/Vacaciones/Registrar",vacaciones);
  var v=await Db.ThVacaciones.AsNoTracking().SingleAsync(v=>v.EmpleadoId==EmpA);
  Check(v.Estado==EstadoNovedad.Pendiente,"Vacaciones registradas con período causado y reintegro");
  var overlap=await Html(await Post(Admin,"/TalentoHumano/Vacaciones/Registrar",vacaciones));
  Check(overlap.Contains("superponen")&&await Db.ThVacaciones.CountAsync(v=>v.EmpleadoId==EmpA)==1,"Vacaciones superpuestas rechazadas");
  Check((await Admin.GetAsync("/TalentoHumano/Vacaciones/Aviso/"+v.Id)).StatusCode==HttpStatusCode.NotFound,"No se imprime comunicación de vacaciones sin aprobación");
  await Post(Admin,"/TalentoHumano/Vacaciones/Aprobar",new(){["id"]=v.Id.ToString(),["version"]=Convert.ToBase64String(v.Version)});
  Check((await Admin.GetAsync("/TalentoHumano/Vacaciones/Aviso/"+v.Id)).StatusCode==HttpStatusCode.OK,"Comunicación de vacaciones aprobadas imprimible");
  Check((await A.GetAsync("/TalentoHumano/Portal/AvisoVacaciones/"+v.Id)).StatusCode==HttpStatusCode.OK&&(await B.GetAsync("/TalentoHumano/Portal/AvisoVacaciones/"+v.Id)).StatusCode==HttpStatusCode.NotFound,"Vacaciones imprimibles solo por su titular en portal");
  await Post(Admin,"/TalentoHumano/Prestamos/Registrar",new(){["EmpleadoId"]=EmpA.ToString(),["Tipo"]="Libranza",["Entidad"]="Entidad prueba "+Tag,["Referencia"]=Prefix,["MontoTotal"]="1000",["Cuotas"]="4",["ValorCuota"]="250",["InicioDescuento"]=Date(Hoy.AddDays(-1)),["Observaciones"]=Prefix});
  var p=await Db.ThPrestamos.AsNoTracking().SingleAsync(p=>p.EmpleadoId==EmpA);
  Check(p.Estado==EstadoNovedad.Pendiente&&p.MontoTotal==1000,"Libranza registrada sin aprobar automáticamente");
  await Post(Admin,"/TalentoHumano/Prestamos/Abonar",new(){["id"]=p.Id.ToString(),["FechaPago"]=Date(Hoy),["Valor"]="250",["Referencia"]=Prefix+"_1"});
  Check(!await Db.ThAbonosPrestamo.AnyAsync(a=>a.PrestamoId==p.Id),"Obligación pendiente no admite abonos");
  await Post(Admin,"/TalentoHumano/Prestamos/Aprobar",new(){["id"]=p.Id.ToString(),["version"]=Convert.ToBase64String(p.Version)});
  var abono=new Dictionary<string,string>{["id"]=p.Id.ToString(),["FechaPago"]=Date(Hoy),["Valor"]="250",["Referencia"]=Prefix+"_1"};
  await Post(Admin,"/TalentoHumano/Prestamos/Abonar",abono);
  var a=await Db.ThAbonosPrestamo.AsNoTracking().SingleAsync(a=>a.PrestamoId==p.Id);
  var ledger=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Abonos).SingleAsync(x=>x.Id==p.Id);
  Check(ledger.Pagado==250&&ledger.Saldo==750,"Abono actualiza saldo de la obligación");
  await Post(Admin,"/TalentoHumano/Prestamos/Abonar",abono);
  Check(await Db.ThAbonosPrestamo.CountAsync(a=>a.PrestamoId==p.Id)==1,"Referencia duplicada no duplica el abono");
  abono["Valor"]="800";abono["Referencia"]=Prefix+"_2";await Post(Admin,"/TalentoHumano/Prestamos/Abonar",abono);
  Check(await Db.ThAbonosPrestamo.CountAsync(a=>a.PrestamoId==p.Id)==1,"Pago mayor que el saldo rechazado");
  Check((await Admin.GetAsync("/TalentoHumano/Prestamos/Reporte/"+p.Id)).StatusCode==HttpStatusCode.OK,"Estado de libranza imprimible");
  var gestionA=await A.GetStringAsync("/TalentoHumano/Portal/MiGestion");var gestionB=await B.GetStringAsync("/TalentoHumano/Portal/MiGestion");
  Check(gestionA.Contains(Prefix)&&!gestionB.Contains(Prefix),"Portal aísla préstamos y vacaciones por colaborador");
  await Post(Admin,"/TalentoHumano/Prestamos/AnularAbono",new(){["id"]=a.Id.ToString(),["version"]=Convert.ToBase64String(a.Version)});
  ledger=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Abonos).SingleAsync(p=>p.Referencia==Prefix);
  Check(ledger.Saldo==1000,"Anular abono restablece saldo y conserva historial");
  await Post(A,"/TalentoHumano/Portal/SolicitarDocumento",new(){["tipo"]="Certificado laboral",["detalle"]=Prefix+" certificado"});
  var solicitud=await Db.ThSolicitudes.AsNoTracking().SingleAsync(s=>s.EmpleadoId==EmpA&&s.Detalle==Prefix+" certificado");
  Check((await Admin.GetAsync("/TalentoHumano/Certificados/Registrar?solicitudId="+solicitud.Id)).StatusCode==HttpStatusCode.OK,"Solicitud del portal genera borrador de certificado");
  var campos=new Dictionary<string,string>{["EmpleadoId"]=EmpA.ToString(),["Tipo"]="Certificado laboral",["Titulo"]="Certificado "+Tag,["Contenido"]="Datos laborales verificados de "+DocA+". <script>noEjecutar()</script>",["Firmante"]="Firmante prueba",["CargoFirmante"]="Talento Humano",["CargoFirmanteId"]=CargoId.ToString(),["SolicitudId"]=solicitud.Id.ToString()};
  await Post(Admin,"/TalentoHumano/Certificados/Registrar",campos);
  var c=await Db.ThCertificados.AsNoTracking().SingleAsync(c=>c.EmpleadoId==EmpA&&c.SolicitudId==solicitud.Id);
  Check(c.Numero.StartsWith("CERT-")&&c.InstitucionJson.Contains(Identity["CodigoPrestador"]),"Certificado emitido con número automático y datos institucionales conservados");
  Check(c.Firmante==await Db.Usuarios.Where(u=>u.usuario=="admin").Select(u=>u.nombre).SingleAsync()&&c.Firmante!="Firmante prueba","Nombre del firmante proviene de la sesión y no del formulario");
  Check(await Db.ThSolicitudes.AnyAsync(s=>s.Id==solicitud.Id&&s.Estado=="Atendida"),"Emitir certificado atiende la solicitud del colaborador");
  var impreso=await Html(await Admin.GetAsync("/TalentoHumano/Certificados/Imprimir/"+c.Id));
  Check(impreso.Contains(c.Numero)&&impreso.Contains(c.Firmante)&&impreso.Contains(Identity["Nombre"]),"Certificado imprimible con cabecera, contenido y firmante");
  var raw=await Admin.GetStringAsync("/TalentoHumano/Certificados/Imprimir/"+c.Id);
  Check(!raw.Contains("<script>noEjecutar()"),"Contenido del certificado se codifica como texto");
  Check((await A.GetAsync("/TalentoHumano/Portal/Certificado/"+c.Id)).StatusCode==HttpStatusCode.OK&&(await B.GetAsync("/TalentoHumano/Portal/Certificado/"+c.Id)).StatusCode==HttpStatusCode.NotFound,"Certificado accesible en portal solo por su titular");
  Check(Denied(await A.GetAsync("/TalentoHumano/Certificados"))&&Denied(await Post(A,"/TalentoHumano/Prestamos/Aprobar",new(){["id"]=p.Id.ToString(),["version"]=Convert.ToBase64String(p.Version)},"/TalentoHumano/Portal")),"El colaborador no puede emitir ni aprobar registros administrativos");
  await Post(Admin,"/TalentoHumano/Certificados/Anular",new(){["id"]=c.Id.ToString(),["version"]=Convert.ToBase64String(c.Version)});
  Check((await A.GetAsync("/TalentoHumano/Portal/Certificado/"+c.Id)).StatusCode==HttpStatusCode.NotFound&&(await Admin.GetAsync("/TalentoHumano/Certificados/Imprimir/"+c.Id)).StatusCode==HttpStatusCode.NotFound,"Certificado anulado deja de imprimirse y se conserva en historial");
 }
}
