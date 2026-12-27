using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 private string RevisorIntegral=>"thiRevisor_"+Tag;
 public async Task Integral()
 {
  var tipo=await Db.TiposIdentificacion.Where(t=>t.estado).Select(t=>t.idTipoIdentificacion).FirstAsync();
  var role=new Rol{nombre="THI_"+Tag,estado=true};Db.Add(role);await Db.SaveChangesAsync();
  var codigos=new[]{"inicio","inicio.panel","inicio.guia","th","th.dashboard","th.empleados","th.contratos","th.documentos","th.turnos","th.vacaciones","th.induccion","th.evaluaciones","th.integral","th.habilitacion","th.formacion","th.asistencia","th.nomina","th.retiros","th.bienestar","th.dimensionamiento","th.organigrama","th.alertas","th.vencimientos","th.capacitaciones"};
  var modulos=await Db.Modulos.Where(m=>codigos.Contains(m.Codigo)).ToListAsync();foreach(var m in modulos)Db.Add(new PermisoRol{RolId=role.idRol,ModuloId=m.Id,Consultar=true,Crear=true,Editar=true,Aprobar=true,Anular=true,Exportar=true,Imprimir=true});
  var userRole=await Db.Roles.SingleAsync(r=>r.nombre=="Usuario");
  var a=new Usuario{usuario=UserA,nombre=Prefix+" Gestor",numeroIdentificacion=DocA,idTipoIdentificacion=tipo,idRol=role.idRol,pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true};
  var b=new Usuario{usuario=UserB,nombre=Prefix+" Colaborador",numeroIdentificacion=DocB,idTipoIdentificacion=tipo,idRol=userRole.idRol,pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true};
  var revisor=new Usuario{usuario=RevisorIntegral,nombre=Prefix+" Revisor",numeroIdentificacion="R"+Tag,idTipoIdentificacion=tipo,idRol=role.idRol,pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true};
  Db.AddRange(a,b,revisor);await Db.SaveChangesAsync();UsrA=a.idCliente;UsrB=b.idCliente;
  var ea=new ThEmpleado{UsuarioId=UsrA,TipoIdentificacionId=tipo,NumeroIdentificacion=DocA,Nombres=Prefix+" PersonaA",Apellidos="Integración",FechaIngreso=Hoy.AddYears(-2),FechaRegistro=RelojTh.Ahora};
  var eb=new ThEmpleado{UsuarioId=UsrB,TipoIdentificacionId=tipo,NumeroIdentificacion=DocB,Nombres=Prefix+" PersonaB",Apellidos="Integración",FechaIngreso=Hoy.AddYears(-2),FechaRegistro=RelojTh.Ahora};
  Db.AddRange(ea,eb);await Db.SaveChangesAsync();EmpA=ea.Id;EmpB=eb.Id;
  await Redirigir(await Login(A,UserA),"Inicio de sesión del gestor de pruebas");await Redirigir(await Login(B,UserB),"Inicio de sesión del colaborador");await Redirigir(await Login(Admin,RevisorIntegral),"Inicio de sesión del revisor");
  foreach(var route in new[]{"/TalentoHumano/Panel","/TalentoHumano/Ficha/Index/"+EmpA,"/TalentoHumano/Ficha/Perfil/"+EmpA,"/TalentoHumano/Ficha/Organigrama","/TalentoHumano/Habilitacion","/TalentoHumano/Habilitacion/Requisitos","/TalentoHumano/Habilitacion/Nuevo","/TalentoHumano/GestionIntegral","/TalentoHumano/GestionIntegral/Formacion","/TalentoHumano/GestionIntegral/Nueva?proceso=nomina","/Guia?grupo=TalentoHumano"})
  {var response=await A.GetAsync(route);if(response.StatusCode!=HttpStatusCode.OK)Console.WriteLine((await Html(response))[..Math.Min(1200,(await Html(response)).Length)]);Check(response.StatusCode==HttpStatusCode.OK,"Vista funcional: "+route);}
  await Redirigir(await Post(A,"/TalentoHumano/Ficha/Perfil",new(){["EmpleadoId"]=EmpA.ToString(),["Profesion"]="Profesión "+Tag,["Especialidad"]="Especialidad de prueba",["ContactoEmergencia"]="CONTACTO_PRIVADO_"+Tag,["Eps"]="EPS prueba"}),"Perfil ampliado guardado por interfaz");
  await Redirigir(await Post(A,"/TalentoHumano/Ficha/Perfil",new(){["EmpleadoId"]=EmpB.ToString(),["JefeId"]=EmpA.ToString()}),"Jefatura del organigrama registrada");
  var perfilA=await Db.Set<ThPerfilColaborador>().AsNoTracking().SingleAsync(p=>p.EmpleadoId==EmpA);
  var ciclo=await Html(await Post(A,"/TalentoHumano/Ficha/Perfil",new(){["EmpleadoId"]=EmpA.ToString(),["JefeId"]=EmpB.ToString(),["version"]=Convert.ToBase64String(perfilA.Version)}));
  Check(ciclo.Contains("ciclo")&&!await Db.Set<ThPerfilColaborador>().AnyAsync(p=>p.EmpleadoId==EmpA&&p.JefeId==EmpB),"Se rechazan ciclos de jefatura sin modificar la ficha");
  Db.ChangeTracker.Clear();var cargoNuevo=new ThCargo{Codigo=Prefix,Nombre="Cargo "+Tag,Activo=true};Db.Add(cargoNuevo);await Db.SaveChangesAsync();var cambio=await Db.ThEmpleados.SingleAsync(e=>e.Id==EmpA);cambio.CargoId=cargoNuevo.Id;await Db.SaveChangesAsync();Check(await Db.Set<ThTrayectoriaColaborador>().AnyAsync(t=>t.EmpleadoId==EmpA&&t.Tipo==TipoTrayectoriaTh.MovimientoInterno),"El cambio de cargo conserva un evento en la trayectoria");
  var propio=await Html(await B.GetAsync("/TalentoHumano/Portal/MiFicha?id="+EmpA));Check(propio.Contains(DocB)&&!propio.Contains(DocA)&&!propio.Contains("CONTACTO_PRIVADO_"+Tag),"Manipular ID del portal no revela la ficha de otra persona");
  Check(Denied(await B.GetAsync("/TalentoHumano/Ficha/Index/"+EmpA)),"El portal no accede a la ficha administrativa");
  var inicio=await B.GetAsync("/");Check(inicio.StatusCode==HttpStatusCode.Redirect&&inicio.Headers.Location!.ToString().Contains("/Cuenta/Login"),"La raíz conduce al inicio de sesión");
  Check((await B.GetAsync("/TalentoHumano/Portal")).StatusCode==HttpStatusCode.OK,"El rol Usuario entra a su portal");
  var guia=await Html(await B.GetAsync("/Guia"));Check(guia.Contains("Portal del colaborador")&&!guia.Contains("Procesos disciplinarios")&&!guia.Contains("Crear requisito"),"La guía del usuario solo muestra herramientas autorizadas");
  await Redirigir(await Post(A,"/TalentoHumano/Habilitacion/Nuevo",new(){["Codigo"]=Prefix,["Nombre"]="Requisito "+Tag,["Categoria"]="Documental",["Fuente"]="Política de prueba",["RequiereVencimiento"]="true",["DiasAlerta"]="30",["Activo"]="true"}),"Requisito parametrizado sin modificar código");
  var req=await Db.Set<ThRequisitoPersonal>().AsNoTracking().SingleAsync(r=>r.Codigo==Prefix);
  Check((await Html(await A.GetAsync("/TalentoHumano/Habilitacion?q="+DocA))).Contains("Faltante"),"La matriz identifica un requisito sin verificación");
  await Redirigir(await Post(A,"/TalentoHumano/Habilitacion/Verificar",new(){["EmpleadoId"]=EmpA.ToString(),["RequisitoId"]=req.Id.ToString(),["Verificada"]=Date(Hoy),["Vencimiento"]=Date(Hoy.AddDays(20)),["Referencia"]="Comprobación manual de prueba",["Conforme"]="true"}),"Verificación con autor, referencia y vigencia");
  Check((await Html(await A.GetAsync("/TalentoHumano/Habilitacion?q="+DocA))).Contains("Por vencer"),"La matriz calcula la alerta de vencimiento");
  var matrizExcel=await A.GetAsync("/TalentoHumano/Habilitacion/Exportar?q="+DocA);Check(matrizExcel.IsSuccessStatusCode&&(await matrizExcel.Content.ReadAsByteArrayAsync()).AsSpan().StartsWith("PK"u8),"Matriz exportable a Excel");
  var finVac=Hoy.AddDays(10);await Redirigir(await Post(B,"/TalentoHumano/Portal/SolicitarVacaciones",new(){["EmpleadoId"]=EmpA.ToString(),["Estado"]="Aprobada",["CausacionInicio"]=Date(Hoy.AddYears(-1)),["CausacionFin"]=Date(Hoy),["Inicio"]=Date(finVac),["Fin"]=Date(finVac.AddDays(2)),["Reintegro"]=Date(finVac.AddDays(3)),["DiasHabiles"]="2",["Observaciones"]=Prefix}),"Solicitud personal de vacaciones recibida");
  Check(await Db.ThVacaciones.AnyAsync(v=>v.EmpleadoId==EmpB&&v.Estado==EstadoNovedad.Pendiente&&v.Observaciones==Prefix)&&!await Db.ThVacaciones.AnyAsync(v=>v.EmpleadoId==EmpA&&v.Observaciones==Prefix),"El servidor fuerza titular y estado pendiente de vacaciones");
  Db.ChangeTracker.Clear();var vacacion=await Db.ThVacaciones.SingleAsync(v=>v.EmpleadoId==EmpB&&v.Observaciones==Prefix);vacacion.Estado=EstadoNovedad.Aprobada;await Db.SaveChangesAsync();var turnoDuranteVacaciones=await Html(await Post(A,"/TalentoHumano/Turnos/Registrar",new(){["EmpleadoId"]=EmpB.ToString(),["Inicio"]=Moment(finVac.ToDateTime(new TimeOnly(7,0))),["Fin"]=Moment(finVac.ToDateTime(new TimeOnly(15,0))),["DescansoMinutos"]="0",["Tipo"]="Bloqueado "+Tag}));Check(turnoDuranteVacaciones.Contains("vacaciones aprobadas")&&!await Db.ThTurnos.AnyAsync(t=>t.EmpleadoId==EmpB&&t.Tipo=="Bloqueado "+Tag),"No se programan turnos durante vacaciones aprobadas");
  async Task<int> Curso(int empleado,string sufijo)
  {
   await Redirigir(await Post(A,"/TalentoHumano/GestionIntegral/Nueva",new(){["Proceso"]="formacion",["EmpleadoId"]=empleado.ToString(),["Titulo"]=Prefix+" Curso "+sufijo,["Descripcion"]="Actividad de capacitación de prueba",["Responsable"]="Responsable de prueba",["Fecha"]=Date(Hoy),["Limite"]=Date(Hoy.AddDays(5)),["Datos[competencia]"]="Competencia de prueba",["Datos[modalidad]"]="Presencial",["Datos[poblacion]"]="Colaborador asignado",["Datos[presupuesto]"]="0",["Datos[evaluacion]"]="Asistencia y comprobación de conocimiento"}),"Actividad de formación registrada");return await Db.Set<ThGestionIntegral>().Where(g=>g.Titulo==Prefix+" Curso "+sufijo).Select(g=>g.Id).SingleAsync();
  }
  var curso=await Curso(EmpB,"B");var otroCurso=await Curso(EmpA,"A");
  async Task<ThGestionIntegral> Actual(int id){Db.ChangeTracker.Clear();return await Db.Set<ThGestionIntegral>().AsNoTracking().SingleAsync(g=>g.Id==id);}
  foreach(var id in new[]{curso,otroCurso})
  {
   var g=await Actual(id);await Redirigir(await Post(A,"/TalentoHumano/GestionIntegral/Seguimiento",new(){["id"]=id.ToString(),["version"]=Convert.ToBase64String(g.Version),["estado"]="EnCurso",["nota"]="Inicio de la actividad de prueba"}),"Transición a ejecución");
   g=await Actual(id);await Redirigir(await Upload(A,"/TalentoHumano/GestionIntegral/Cargar",new(){["id"]=id.ToString(),["version"]=Convert.ToBase64String(g.Version)},Pdf,"evidencia.pdf","archivo"),"Evidencia privada del proceso cargada");
   g=await Actual(id);await Redirigir(await Post(A,"/TalentoHumano/GestionIntegral/Seguimiento",new(){["id"]=id.ToString(),["version"]=Convert.ToBase64String(g.Version),["estado"]="EnRevision",["nota"]="Se remite para revisión de evidencia"}),"Expediente enviado a revisión");
   g=await Actual(id);await Post(A,"/TalentoHumano/GestionIntegral/Aprobar",new(){["id"]=id.ToString(),["version"]=Convert.ToBase64String(g.Version),["nota"]="Intento de autoaprobación de prueba"});Check((await Actual(id)).Estado==EstadoGestionTh.EnRevision,"La autoaprobación es rechazada");
   g=await Actual(id);await Redirigir(await Post(Admin,"/TalentoHumano/GestionIntegral/Aprobar",new(){["id"]=id.ToString(),["version"]=Convert.ToBase64String(g.Version),["nota"]="Aprobación por revisor independiente"}),"Aprobación independiente registrada");
   g=await Actual(id);var aprobador=g.AprobadoPorId;await Post(A,"/TalentoHumano/GestionIntegral/Seguimiento",new(){["id"]=id.ToString(),["version"]=Convert.ToBase64String(g.Version),["estado"]="Aprobado",["nota"]="Seguimiento posterior a la aprobación"});Check((await Actual(id)).AprobadoPorId==aprobador,"Un seguimiento conserva la identidad del aprobador original");
  }
  var fPropio=await Db.Set<ThEvidenciaIntegral>().SingleAsync(f=>f.GestionId==curso);var fAjeno=await Db.Set<ThEvidenciaIntegral>().SingleAsync(f=>f.GestionId==otroCurso);
  Check((await B.GetAsync("/TalentoHumano/Portal/Material/"+fPropio.Id)).StatusCode==HttpStatusCode.OK&&Denied(await B.GetAsync("/TalentoHumano/Portal/Material/"+fAjeno.Id)),"Descarga de material limitada al colaborador destinatario");
  Check(!(await Html(await B.GetAsync("/TalentoHumano/Portal"))).Contains(Prefix+" Curso A"),"El portal no lista cursos de otra ficha");
  var reservado=new ThGestionIntegral{Proceso="sst",EmpleadoId=EmpB,Titulo=Prefix+" SST",Descripcion="CONTENIDO_OCUPACIONAL_"+Tag,Responsable="Prueba",Fecha=Hoy,Limite=Hoy,Registrado=RelojTh.Ahora,Actualizado=RelojTh.Ahora,RegistradoPorId=UsrA};Db.Add(reservado);await Db.SaveChangesAsync();
  var respuesta=await A.GetAsync("/TalentoHumano/GestionIntegral/Detalle/"+reservado.Id);Check(respuesta.StatusCode!=HttpStatusCode.OK&&!(await Html(respuesta)).Contains("CONTENIDO_OCUPACIONAL_"+Tag),"Talento Humano general no consulta SST sin permiso específico");
  Check(!await Db.Auditoria.AnyAsync(a=>(a.Antes!=null&&a.Antes.Contains("CONTENIDO_OCUPACIONAL_"+Tag))||(a.Despues!=null&&a.Despues.Contains("CONTENIDO_OCUPACIONAL_"+Tag))||(a.Despues!=null&&a.Despues.Contains("CONTACTO_PRIVADO_"+Tag))),"El log general no copia contenidos reservados ni contactos ampliados");
  var exportacion=await A.GetAsync("/TalentoHumano/GestionIntegral/Exportar?proceso=formacion");Check(exportacion.IsSuccessStatusCode&&(await exportacion.Content.ReadAsByteArrayAsync()).AsSpan().StartsWith("PK"u8),"Consolidado del proceso exportable a Excel");
  Console.WriteLine("RESULTADO: ficha, matriz, portal, permisos, archivos, aprobación y privacidad integral aprobados.");
  await AlertasRegistro();
  var visual=Path.Combine(Root,"artifacts","validacion-th-integral");Directory.CreateDirectory(visual);await File.WriteAllTextAsync(Path.Combine(visual,"sesion.json"),System.Text.Json.JsonSerializer.Serialize(new{baseUrl="http://127.0.0.1:5196",gestor=UserA,portal=UserB,ficha=EmpA,documento=DocA,caso=curso,fin="/__pruebas/fin/"+Tag}));
 }
}
