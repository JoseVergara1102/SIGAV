using System.Text.RegularExpressions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 private static void CalculoTurnos()
 {
  var regla=new ThReglaTurno();var dia=new DateOnly(2027,2,1);// lunes
  ThTurno T(DateOnly d,int desde,int horas,int descanso=0)=>new(){Inicio=RelojTh.Inicio(d).AddHours(desde),Fin=RelojTh.Inicio(d).AddHours(desde+horas),DescansoMinutos=descanso,Tipo="x"};
  HorasClasificadas Suma(ThReglaTurno r,params ThTurno[] t){var s=new HorasClasificadas();foreach(var x in CalculoHorasTurno.PorDia(t,r).Values)s.Sumar(x);return s;}
  bool Es(HorasClasificadas h,params decimal[] v)=>Enumerable.Range(0,8).All(i=>h.Horas(i)==v[i]);
  Check(Es(Suma(regla,T(dia,7,12)),12,0,0,0,0,0,0,0),"Día de 07 a 19 es todo ordinario");
  Check(Es(Suma(regla,T(dia,19,12)),1,11,0,0,0,0,0,0),"Noche de 19 a 07 tiene 11 horas nocturnas y 1 diurna");
  Check(Es(Suma(regla,T(dia.AddDays(5),19,12)),0,5,1,6,0,0,0,0),"La noche del sábado pasa a dominical desde las 00:00");
  Check(Es(Suma(regla,T(new(2027,7,12),7,12)),0,0,12,0,0,0,0,0),"El festivo nuevo de julio cuenta como festivo");
  Check(Es(Suma(regla,T(dia,8,9,60)),8,0,0,0,0,0,0,0),"El descanso no pagado se resta");
  // Ciclo del 25/01 al 14/02 de 2027; el siguiente empieza el lunes 15.
  var c0=new DateOnly(2027,1,25);ThTurno[] En(params int[] d)=>[..d.Select(i=>T(c0.AddDays(i),7,12))];
  Check(new[]{c0,dia,new(2027,2,14)}.All(d=>CalculoHorasTurno.Ciclo(d,regla)==c0)&&CalculoHorasTurno.Ciclo(new(2027,2,15),regla)==new DateOnly(2027,2,15)&&CalculoHorasTurno.Ciclo(new(2026,11,1),regla)==new DateOnly(2026,10,12),"Los ciclos son de tres semanas y empiezan en lunes");
  Check(regla.HorasCiclo==126&&Es(Suma(regla,En(0,1,2,3,4)),60,0,0,0,0,0,0,0),"Pasar de 42 horas en una semana no genera extras: se compensa en el ciclo");
  Check(Es(Suma(regla,En(0,1,2,3,4,7,8,9,10,11,14)),126,0,0,0,6,0,0,0),"Más de 126 horas en tres semanas son extra");
  Check(Es(Suma(regla,En(0,1,2,3,4,7,8,9,10,11,20)),120,0,6,0,0,0,6,0),"Las extras del domingo son extra festivas y no se duplican");
  Check(Suma(regla,[..En(0,1,2,3,4,7,8,9,10,11),T(c0.AddDays(20),19,12)]).Extras==0,"El turno que cruza de ciclo reparte sus horas entre los dos");
  var mes=RangoTurnos.Crear("mes",dia);List<string> Avisos(Func<DateOnly,decimal>? nov,params ThTurno[] t)=>CalculoHorasTurno.Alertas(t,CalculoHorasTurno.PorDia(t,regla,nov),regla,mes,nov);
  Check(Avisos(null,En(0,1,2,3,4)).Any(x=>x.Contains("faltan 66"))&&Avisos(null,En(0,1,2,3,4,7,8,9,10,11,14)).Any(x=>x.Contains("6 h extra")),"El cuadro avisa lo que falta o sobra en el ciclo, no en la semana");
  var corto=new ThReglaTurno{SemanasCiclo=1};Check(corto.HorasCiclo==42&&CalculoHorasTurno.Ciclo(new(2027,2,10),corto)==new DateOnly(2027,2,8)&&Suma(corto,En(0,1,2,3,4)).Extras==18,"Con el parámetro en una semana, las extras se cuentan desde 42 horas");
  // Vacaciones o ausencias: 7 h por día de lunes a sábado.
  decimal Vac(DateOnly d)=>d>=c0.AddDays(14)&&d.DayOfWeek!=DayOfWeek.Sunday?7:0;HorasClasificadas ConVac(params ThTurno[] t){var s=new HorasClasificadas();foreach(var x in CalculoHorasTurno.PorDia(t,regla,Vac).Values)s.Sumar(x);return s;}
  Check(CalculoHorasTurno.Meta(regla,c0,Vac)==84&&CalculoHorasTurno.Meta(regla,c0,_=>7)==0&&CalculoHorasTurno.Meta(regla,c0,null)==126,"Una semana de vacaciones baja la meta de 126 a 84 horas");
  Check(ConVac(En(0,1,2,3,7,8,9)).Extras==0&&Es(ConVac(En(0,1,2,3,7,8,9,10)),84,0,0,0,12,0,0,0),"Con una semana de vacaciones, lo que pasa de 84 horas es extra");
  Check(Avisos(Vac,En(0,1,2,3,4)).Any(x=>x.Contains("faltan 24")&&x.Contains("se restan 42")),"El aviso explica la meta reducida");
  ThAusencia Au(DateOnly d,int h,int n)=>new(){Inicio=RelojTh.Inicio(d).AddHours(h),Fin=RelojTh.Inicio(d).AddHours(h+n)};decimal Aus(DateOnly d,params ThAusencia[] a)=>CalculoHorasTurno.HorasAusente(d,a,regla);
  Check(Aus(c0,Au(c0,8,2))==2&&Aus(c0,Au(c0,0,48))==7&&Aus(c0.AddDays(1),Au(c0,0,48))==7&&Aus(c0.AddDays(2),Au(c0,0,48))==0&&Aus(c0.AddDays(6),Au(c0.AddDays(6),0,24))==0&&Aus(c0,Au(c0,6,5),Au(c0,11,5))==7,"Un permiso corto baja solo sus horas, un día completo 7 y el domingo nada");
  Check(Es(Suma(new(){HorasDia=8},T(dia,7,12)),8,0,0,0,4,0,0,0),"El límite diario opcional genera extras");
  Check(Suma(regla,T(dia.AddDays(3),7,24),T(dia.AddDays(5),7,24)).Total==48,"No se pierden ni duplican minutos");
  Check(FestivosColombia.Pascua(2027)==new DateOnly(2027,3,28)&&FestivosColombia.DelAnio(2027).Count==19&&FestivosColombia.Nombre(new(2027,5,10))!=null&&FestivosColombia.Nombre(new(2027,3,22))!=null&&FestivosColombia.DelAnio(2026).Count==18,"Festivos de 2027 completos: 19");
 }
 private async Task PrepararTurnos()
 {
  var tipoId=await Db.TiposIdentificacion.FirstAsync(t=>t.codigo=="CC"&&t.estado);var rol=await Db.Roles.SingleAsync(r=>r.nombre=="Usuario");
  var usuario=new Usuario{usuario=UserA,nombre=Prefix,idRol=rol.idRol,idTipoIdentificacion=tipoId.idTipoIdentificacion,numeroIdentificacion=DocA,pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true,fechaRegistro=RelojTh.Ahora};Db.Usuarios.Add(usuario);await Db.SaveChangesAsync();UsrA=usuario.idCliente;
  var a=new ThEmpleado{TipoIdentificacionId=tipoId.idTipoIdentificacion,NumeroIdentificacion=DocA,Nombres=Prefix,Apellidos="Turnos A",FechaIngreso=Hoy,FechaRegistro=RelojTh.Ahora,Activo=true,UsuarioId=UsrA};var b=new ThEmpleado{TipoIdentificacionId=tipoId.idTipoIdentificacion,NumeroIdentificacion=DocB,Nombres=Prefix,Apellidos="Turnos B",FechaIngreso=Hoy,FechaRegistro=RelojTh.Ahora,Activo=true};
  Db.ThEmpleados.AddRange(a,b);await Db.SaveChangesAsync();EmpA=a.Id;EmpB=b.Id;await Redirigir(await Login(Admin,"admin"),"Sesión administrativa");await Redirigir(await Login(A,UserA),"Sesión de colaborador");
 }
 public async Task Turnos()
 {
  CalculoTurnos();
  await PrepararTurnos();
  Check((await Html(await Admin.GetAsync("/TalentoHumano/Turnos?servicio=UCI"))).Contains("<span>UCI</span>"),"El filtro por servicio muestra solo ese servicio");
  const string ruta="/TalentoHumano/Turnos";var filtro=ruta+"?vista=mes&fecha=2027-03-01&q="+Prefix;var html=await Html(await Admin.GetAsync(filtro));
  Check(html.Contains("tq-grid")&&html.Contains("Jueves Santo")&&html.Contains(Prefix+" Turnos A"),"Cuadro mensual con festivos y colaboradores");
  // La empresa puede tener ocultos los turnos que usa esta prueba: se muestran mientras corre y se dejan como estaban.
  var ocultos=await Db.Set<ThTipoTurno>().Where(t=>!t.Activo&&(t.Codigo=="D"||t.Codigo=="24")).Select(t=>t.Id).ToListAsync();Task Mostrar(bool si)=>Db.Set<ThTipoTurno>().Where(t=>ocultos.Contains(t.Id)).ExecuteUpdateAsync(u=>u.SetProperty(t=>t.Activo,si));
  await Mostrar(true);await using var restituir=new AlTerminar(()=>Mostrar(false));
  var tipos=await Db.Set<ThTipoTurno>().AsNoTracking().ToDictionaryAsync(t=>t.Codigo);var token=Input(html,"__RequestVerificationToken");
  async Task<(HttpStatusCode Codigo,JsonElement Datos)> Json(HttpClient c,string accion,object datos,string? t=null){using var m=new HttpRequestMessage(HttpMethod.Post,ruta+"/"+accion){Content=JsonContent.Create(datos)};m.Headers.Add("RequestVerificationToken",t??token);var r=await c.SendAsync(m);var s=await r.Content.ReadAsStringAsync();return(r.StatusCode,s.StartsWith('{')?JsonDocument.Parse(s).RootElement:default);}
  Task<List<ThTurno>> De(int id)=>Db.ThTurnos.AsNoTracking().Where(t=>t.EmpleadoId==id&&!t.Anulado).OrderBy(t=>t.Inicio).ToListAsync();
  object Celda(int e,string d)=>new{empleadoId=e,dia=d};
  var r1=await Json(Admin,"Pintar",new{tipoId=tipos["N"].Id,celdas=new[]{Celda(EmpA,"2027-03-01"),Celda(EmpB,"2027-03-01")}});var deA=await De(EmpA);
  Check(r1.Codigo==HttpStatusCode.OK&&r1.Datos.GetProperty("creados").GetInt32()==2&&deA.Count==1&&(deA[0].Fin-deA[0].Inicio).TotalHours==12&&deA[0].Tipo=="Noche","Pintar crea noches que terminan al día siguiente");
  // Filtro: con turnos, sin turnos o todos. En febrero nadie tiene, así que sin elegir se ven todos.
  await Json(Admin,"Pintar",new{tipoId=0,celdas=new[]{Celda(EmpB,"2027-03-01")}});async Task<(bool A,bool B)> Ve(string extra,string accion=""){var h=await Html(await Admin.GetAsync(ruta+accion+"?vista=mes&fecha=2027-03-01"+extra));return(h.Contains(Prefix+" Turnos A"),h.Contains(Prefix+" Turnos B"));}
  Check(await Ve("")==(true,false)&&await Ve("&mostrar=con")==(true,false)&&await Ve("&mostrar=sin")==(false,true)&&await Ve("&mostrar=todos")==(true,true),"El cuadro muestra con turnos, sin turnos o todos");
  Check(await Ve("&q="+Prefix)==(true,true)&&await Ve("&mostrar=con&q="+Prefix)==(true,false)&&await Ve("&mostrar=raro")==(true,false),"Buscar por nombre incluye a quien no tiene turnos y conserva el filtro elegido");
  Check(await Ve("","/Reporte")==(true,false)&&await Ve("&mostrar=todos","/Reporte")==(true,true),"El reporte lista a las mismas personas que el cuadro");
  var vacio=await Html(await Admin.GetAsync(ruta+"?vista=mes&fecha=2027-02-01"));Check(vacio.Contains(Prefix+" Turnos A")&&(await Html(await Admin.GetAsync(ruta+"?vista=mes&fecha=2027-02-01&mostrar=con"))).Contains("Nadie tiene turnos en estas fechas"),"Un mes sin programar muestra a todos y avisa si se filtra");
  await Json(Admin,"Pintar",new{tipoId=tipos["D"].Id,celdas=new[]{Celda(EmpA,"2027-03-01")}});deA=await De(EmpA);Check(deA.Count==1&&deA[0].Tipo=="Día","Pintar encima reemplaza el turno");
  await Json(Admin,"Pintar",new{tipoId=tipos["24"].Id,celdas=new[]{Celda(EmpA,"2027-03-03")}});var cruce=await Json(Admin,"Pintar",new{tipoId=tipos["N"].Id,celdas=new[]{Celda(EmpA,"2027-03-04"),Celda(EmpA,"2027-03-02")}});
  Check(cruce.Datos.GetProperty("creados").GetInt32()==2,"Turnos contiguos no se consideran cruce");
  await Json(Admin,"Pintar",new{tipoId=0,celdas=Enumerable.Range(1,4).Select(i=>Celda(EmpA,$"2027-03-0{i}"))});Check((await De(EmpA)).Count==0,"Borrar retira los turnos del cuadro");
  Db.ThVacaciones.Add(new(){EmpleadoId=EmpB,CausacionInicio=Hoy.AddYears(-1),CausacionFin=Hoy,Inicio=new(2027,3,10),Fin=new(2027,3,12),Reintegro=new(2027,3,13),DiasHabiles=3,Estado=EstadoNovedad.Aprobada,RegistradoPorId=UsrA});await Db.SaveChangesAsync();
  var ciclo=await Json(Admin,"Patron",new{empleados=new[]{EmpA,EmpB},ciclo=new[]{tipos["D"].Id,tipos["N"].Id,0,0},desde="2027-03-01",hasta="2027-03-28",escalonar=1,reemplazar=true});deA=await De(EmpA);var deB=await De(EmpB);
  {var soloVac=await Html(await Admin.GetAsync(ruta+"?vista=semana&fecha=2027-03-10&mostrar=con&q="+Prefix));Check(Regex.Matches(soloVac,"<span class=\"tq-off tq-vac\" title").Count==3&&soloVac.Contains(Prefix+" Turnos B"),"El cuadro marca los días de vacaciones aprobadas");}
  Check(ciclo.Codigo==HttpStatusCode.OK&&deA.Count==14&&deA[0].Tipo=="Día"&&deB[0].Tipo=="Noche"&&deB.All(t=>CalculoHorasTurno.Dia(t) is var d&&(d<new DateOnly(2027,3,9)||d>new DateOnly(2027,3,12))),"La secuencia escalona personas y respeta vacaciones");
  var conVac=await Html(await Admin.GetAsync(ruta+"?vista=mes&fecha=2027-03-01&q="+Prefix));Check(conVac.Contains("se restan 21 por vacaciones o ausencias")&&!conVac.Contains("Personas en "),"El cuadro baja la meta por los tres días de vacaciones y ya no lista personas por turno");
  // Aprobar una ausencia normal baja la meta; el tiempo compensatorio no.
  async Task<bool> BajaMeta(string codigo){Db.ChangeTracker.Clear();var au=new ThAusencia{EmpleadoId=EmpA,MotivoId=await Db.Set<ThMotivoAusencia>().Where(x=>x.Codigo==codigo).Select(x=>x.Id).SingleAsync(),Inicio=RelojTh.Inicio(new(2027,3,11)),Fin=RelojTh.Inicio(new(2027,3,12)),Horas=24,Estado=EstadoNovedad.Aprobada,RegistradoPorId=UsrA};Db.ThAusencias.Add(au);await Db.SaveChangesAsync();
   try{return(await Html(await Admin.GetAsync(ruta+"/Colaborador/"+EmpA+"?fecha=2027-03-01"))).Contains("se restan 7 por vacaciones");}finally{Db.ThAusencias.Remove(au);await Db.SaveChangesAsync();Db.ChangeTracker.Clear();}}
  Check(await BajaMeta("INCAPACIDAD")&&!await BajaMeta("COMPENSATORIO"),"Una incapacidad baja la meta y el tiempo compensatorio no");
  Check(ciclo.Datos.GetProperty("totalOmitidos").GetInt32()>0,"Los días omitidos se informan");
  var copia=await Json(Admin,"Copiar",new{empleados=new[]{EmpA},vista="semana",fecha="2027-03-30"});Check(copia.Codigo==HttpStatusCode.OK&&(await De(EmpA)).Count(t=>t.Inicio>=RelojTh.Inicio(new(2027,3,29)))==deA.Count(t=>t.Inicio>=RelojTh.Inicio(new(2027,3,22))),"Copiar repite la semana anterior");
  var total=(await De(EmpA)).Count;await Json(Admin,"Copiar",new{empleados=new[]{EmpA},vista="semana",fecha="2027-03-30"});Check((await De(EmpA)).Count==total,"Repetir la copia no duplica turnos");
  Check((await Json(Admin,"Patron",new{empleados=new[]{EmpA},ciclo=new[]{0},desde="2027-03-01",hasta="2027-03-02"})).Codigo==HttpStatusCode.BadRequest&&(await Json(Admin,"Pintar",new{tipoId=99999,celdas=new[]{Celda(EmpA,"2027-03-01")}})).Codigo==HttpStatusCode.BadRequest,"Datos inválidos se rechazan con mensaje");
  var tokenA=Input(await A.GetStringAsync("/TalentoHumano/Portal"),"__RequestVerificationToken");Check((await Json(A,"Pintar",new{tipoId=0,celdas=new[]{Celda(EmpA,"2027-03-01")}},tokenA)).Codigo!=HttpStatusCode.OK&&(await De(EmpA)).Count==total,"Un colaborador sin permiso no modifica el cuadro");
  var persona=await Html(await Admin.GetAsync(ruta+"/Colaborador/"+EmpA+"?fecha=2027-03-01"));Check(persona.Contains("Horas del mes")&&persona.Contains("Viernes Santo")&&persona.Contains("Recargo nocturno"),"Calendario individual con horas y festivos");
  var propio=await A.GetAsync("/TalentoHumano/Portal/Calendario?fecha=2027-03-01");var propioHtml=await Html(propio);Check(propio.IsSuccessStatusCode&&propioHtml.Contains("Mi calendario de turnos")&&!propioHtml.Contains("Hora ordinaria")&&!propioHtml.Contains("/Turnos/Editar"),"El colaborador ve solo su calendario, sin salario ni edición");
  Check(Denied(await A.GetAsync(ruta+"/Colaborador/"+EmpB))&&Denied(await A.GetAsync(ruta+"/Horas")),"El colaborador no consulta a otras personas ni las horas del personal");
  var horas=await Html(await Admin.GetAsync(ruta+"/Horas?vista=quincena&fecha=2027-03-01&q="+Prefix));Check(horas.Contains("Sin contrato activo en Nómina")&&horas.Contains("Pasar a Nómina"),"Horas avisa quién no tiene contrato");
  foreach(var x in new[]{"/Tipos","/Reporte?vista=mes&fecha=2027-03-01&q="+Prefix,"/Exportar?vista=mes&fecha=2027-03-01&q="+Prefix,"/ExportarHoras?fecha=2027-03-01&q="+Prefix,"?vista=semana&fecha=2027-03-01","?vista=quincena&fecha=2027-03-20","/Registrar?empleadoId="+EmpA+"&dia=2027-04-01"})Check((await Admin.GetAsync(ruta+x)).StatusCode==HttpStatusCode.OK,"Disponible "+x.Split('?')[0]+(x.StartsWith('?')?x:""));
  // Ventana Configurar turnos: crear, cambiar, ocultar y eliminar sin salir del cuadro.
  async Task<(HttpStatusCode Codigo,string Texto)> Tipo(HttpClient c,string accion,Dictionary<string,string> datos,string? t=null)
  {
   using var m=new HttpRequestMessage(HttpMethod.Post,ruta+"/"+accion){Content=new FormUrlEncodedContent(datos)};m.Headers.Accept.ParseAdd("application/json");m.Headers.Add("RequestVerificationToken",t??token);
   using var res=await c.SendAsync(m);return(res.StatusCode,await res.Content.ReadAsStringAsync());
  }
  var grupos=await Db.Set<ThGrupoTurno>().AsNoTracking().OrderBy(g=>g.Orden).ToListAsync();var asistencial=grupos[0];Check(grupos.Count>=2&&tipos.Values.All(t=>t.GrupoId!=null)&&grupos.Take(2).All(g=>html.Contains($"<span class=\"tq-section-name\">{g.Nombre}</span>")),"El cuadro separa los turnos por grupo");
  var nombreTipo="T"+Prefix;var sigla="Z"+Prefix[^3..].ToUpperInvariant();var sigla2="Y"+sigla[1..];Task<ThTipoTurno?> TipoDb(){Db.ChangeTracker.Clear();return Db.Set<ThTipoTurno>().AsNoTracking().SingleOrDefaultAsync(x=>x.Codigo==sigla);}
  Dictionary<string,string> Datos(ThTipoTurno? x,string desde,string hasta,string activo="true",string descanso="30")=>new(){["GrupoId"]=(x?.GrupoId??asistencial.Id).ToString(),["Id"]=(x?.Id??0).ToString(),["marca"]=x==null?"":Convert.ToBase64String(x.Version),["Codigo"]=sigla,["Nombre"]=nombreTipo,["HoraInicio"]=desde,["HoraFin"]=hasta,["DescansoMinutos"]=descanso,["Color"]="#0f766e",["Orden"]="900",["Activo"]=activo};
  try
  {
   var alta=await Tipo(Admin,"GuardarTipo",Datos(null,"10:00","18:30"));var nuevo=await TipoDb();Check(alta.Codigo==HttpStatusCode.OK&&nuevo is{Horas:8m,Activo:true},"La ventana crea un turno con sus horas");
   Check((await Tipo(Admin,"GuardarTipo",Datos(null,"10:00","18:00"))).Codigo==HttpStatusCode.BadRequest,"No repite siglas ni nombres");
   var igual=Datos(null,"10:00","18:30");igual["Codigo"]="ZQ9";igual["Nombre"]=Prefix+" igual";var rechazo=await Tipo(Admin,"GuardarTipo",igual);Check(rechazo.Codigo==HttpStatusCode.BadRequest&&rechazo.Texto.Contains("ya tiene ese horario"),"No crea otro turno con el mismo horario");
   Check((await Tipo(Admin,"GuardarTipo",Datos(nuevo,"10:00","11:00",descanso:"60"))).Codigo==HttpStatusCode.BadRequest,"Rechaza un turno sin horas");
   await Json(Admin,"Pintar",new{tipoId=nuevo!.Id,celdas=new[]{Celda(EmpA,"2027-05-04")}});
   var cambio=await Tipo(Admin,"GuardarTipo",Datos(nuevo,"20:00","04:00"));var viejo=nuevo;nuevo=await TipoDb();var puesto=(await De(EmpA)).Single(t=>t.Tipo==nombreTipo);
   Check(cambio.Codigo==HttpStatusCode.OK&&nuevo is{CruzaMedianoche:true,Horas:7.5m}&&(puesto.Fin-puesto.Inicio).TotalHours==8.5,"Cambiar las horas no altera lo programado");
   // Actualizar lo programado: cambia lo que no ha empezado y respeta cruces y vacaciones.
   await Json(Admin,"Pintar",new{tipoId=nuevo!.Id,celdas=new[]{Celda(EmpA,"2027-05-06"),Celda(EmpB,"2027-05-07")}});await Json(Admin,"Pintar",new{tipoId=tipos["M"].Id,celdas=new[]{Celda(EmpA,"2027-05-07")}});
   Db.ChangeTracker.Clear();Db.ThTurnos.Add(new(){EmpleadoId=EmpB,Inicio=RelojTh.Inicio(RelojTh.Hoy.AddDays(-3)).AddHours(8),Fin=RelojTh.Inicio(RelojTh.Hoy.AddDays(-3)).AddHours(10),Tipo=nombreTipo});await Db.SaveChangesAsync();Db.ChangeTracker.Clear();
   Check((await Html(await Admin.GetAsync(ruta+"?vista=semana&fecha=2027-05-04&q="+Prefix))).Contains("data-futuros=\"3\" data-distintos=\"1\""),"La ventana cuenta los turnos por empezar");
   var datosAct=Datos(nuevo,"22:00","08:00");datosAct["actualizar"]="true";var act=await Tipo(Admin,"GuardarTipo",datosAct);nuevo=await TipoDb();var trasA=(await De(EmpA)).Where(t=>t.Tipo==nombreTipo).OrderBy(t=>t.Inicio).ToList();var trasB=(await De(EmpB)).Where(t=>t.Tipo==nombreTipo).OrderBy(t=>t.Inicio).ToList();
   Check(act.Codigo==HttpStatusCode.OK&&trasA[0].Inicio.ToOffset(TimeSpan.FromHours(-5)).Hour==22&&(trasA[0].Fin-trasA[0].Inicio).TotalHours==10&&trasA[0].Id==puesto.Id&&trasB[1].Inicio.ToOffset(TimeSpan.FromHours(-5)).Hour==22,"Actualizar lleva lo programado al horario nuevo");
   Check(trasA[1].Inicio.ToOffset(TimeSpan.FromHours(-5)).Hour==20&&act.Texto.Contains("06/05: se cruza con otro turno"),"El turno que se cruza conserva su horario y se informa");
   Check((trasB[0].Fin-trasB[0].Inicio).TotalHours==2,"Lo que ya pasó no cambia");
   // Grupos: otro grupo puede tener un turno con el mismo nombre y distinto horario.
   Task<ThGrupoTurno?> GrupoDb(string n){Db.ChangeTracker.Clear();return Db.Set<ThGrupoTurno>().AsNoTracking().SingleOrDefaultAsync(g=>g.Nombre==n);}
   Dictionary<string,string> Gr(int id,string n,byte[]? v=null)=>new(){["id"]=id.ToString(),["nombre"]=n,["marca"]=v==null?"":Convert.ToBase64String(v)};
   Check((await Tipo(Admin,"GuardarGrupo",Gr(0,Prefix+" G"))).Codigo==HttpStatusCode.OK&&await GrupoDb(Prefix+" G")!=null,"Crea un grupo de turnos");var gru=(await GrupoDb(Prefix+" G"))!;
   Check((await Tipo(Admin,"GuardarGrupo",Gr(0,Prefix+" G"))).Codigo==HttpStatusCode.BadRequest&&(await Tipo(A,"GuardarGrupo",Gr(0,Prefix+" H"),tokenA)).Codigo!=HttpStatusCode.OK&&await GrupoDb(Prefix+" H")==null,"No repite grupos ni permite crearlos sin permiso");
   var gemelo=Datos(null,"08:00","12:00",descanso:"0");gemelo["GrupoId"]=gru.Id.ToString();Check((await Tipo(Admin,"GuardarTipo",gemelo)) is{Codigo:HttpStatusCode.BadRequest} repetida&&repetida.Texto.Contains("La sigla"),"La sigla no se repite entre grupos");
   gemelo["Codigo"]=sigla2;Check((await Tipo(Admin,"GuardarTipo",gemelo)).Codigo==HttpStatusCode.OK,"Dos grupos pueden usar el mismo nombre de turno");Db.ChangeTracker.Clear();var t2=await Db.Set<ThTipoTurno>().AsNoTracking().SingleAsync(x=>x.Codigo==sigla2);
   await Json(Admin,"Pintar",new{tipoId=t2.Id,celdas=new[]{Celda(EmpA,"2027-05-20")}});var otro=(await De(EmpA)).Single(t=>t.TipoTurnoId==t2.Id);
   gemelo["Id"]=t2.Id.ToString();gemelo["marca"]=Convert.ToBase64String(t2.Version);gemelo["HoraFin"]="13:00";gemelo["actualizar"]="true";await Tipo(Admin,"GuardarTipo",gemelo);var tras=await De(EmpA);
   Check(tras.Single(t=>t.Id==otro.Id) is var tr&&(tr.Fin-tr.Inicio).TotalHours==5&&tras.Where(t=>t.TipoTurnoId==nuevo!.Id).Select(t=>(t.Inicio,t.Fin)).SequenceEqual(trasA.Select(t=>(t.Inicio,t.Fin))),"Cambiar un turno no toca el del mismo nombre en otro grupo");
   var vista=await Html(await Admin.GetAsync(ruta+"?vista=mes&fecha=2027-05-01&q="+Prefix));Check(vista.Contains(">"+sigla2+"</span>")&&vista.Contains(">"+sigla+"</span>"),"El cuadro distingue ambos turnos");
   // Servicios: se usa un centro de costo libre para no tocar los ligados por la clínica.
   Db.ChangeTracker.Clear();var ligados=await Db.Set<ThServicioTurno>().AsNoTracking().OrderBy(s=>s.Id).ToListAsync();var ocupados=ligados.Select(s=>s.CentroCostoId).ToList();var centros=await Db.Database.SqlQuery<int>($"SELECT Id AS Value FROM dbo.NmCatalogo WHERE Tipo='centros-costo'").ToListAsync();var libre=centros.First(c=>!ocupados.Contains(c));
   async Task<int?> GrupoDe(int centro){Db.ChangeTracker.Clear();return(await Db.Set<ThServicioTurno>().AsNoTracking().SingleOrDefaultAsync(s=>s.CentroCostoId==centro))?.GrupoId;}
   Dictionary<string,string> Sv(string? servicio){var d=Gr(gru.Id,gru.Nombre,gru.Version);d["conServicios"]="true";if(servicio!=null)d["servicios"]=servicio;return d;}
   Check((await Tipo(Admin,"GuardarGrupo",Sv(libre.ToString()))).Codigo==HttpStatusCode.OK&&await GrupoDe(libre)==gru.Id,"Liga un servicio a su grupo");
   gru=(await GrupoDb(gru.Nombre))!;Check((await Tipo(Admin,"GuardarGrupo",Sv("99999999"))).Codigo==HttpStatusCode.BadRequest&&await GrupoDe(libre)==gru.Id,"Rechaza un servicio inexistente sin perder los ligados");
   gru=(await GrupoDb(gru.Nombre))!;await Tipo(Admin,"GuardarGrupo",Gr(gru.Id,gru.Nombre,gru.Version));Check(await GrupoDe(libre)==gru.Id,"Cambiar solo el nombre conserva los servicios");
   gru=(await GrupoDb(gru.Nombre))!;await Tipo(Admin,"GuardarGrupo",Sv(null));Check(await GrupoDe(libre)==null,"Desmarcar libera el servicio");
   gru=(await GrupoDb(gru.Nombre))!;await Tipo(Admin,"GuardarGrupo",Sv(libre.ToString()));gru=(await GrupoDb(gru.Nombre))!;Db.ChangeTracker.Clear();Check((await Db.Set<ThServicioTurno>().AsNoTracking().Where(s=>s.GrupoId!=gru.Id).OrderBy(s=>s.Id).ToListAsync()).Select(s=>(s.Id,s.CentroCostoId,s.GrupoId)).SequenceEqual(ligados.Select(s=>(s.Id,s.CentroCostoId,s.GrupoId))),"Los demás servicios conservan su grupo");
   var uci=await Html(await Admin.GetAsync(ruta+"?servicio=UCI"));var todos=await Html(await Admin.GetAsync(ruta));Check(uci.Contains("tq-section is-other")&&uci.Contains("data-tq-otros")&&!todos.Contains("tq-section is-other"),"Filtrar por servicio deja a la vista los turnos de su grupo");
   Check((await Tipo(Admin,"EliminarGrupo",Gr(gru.Id,"",gru.Version))).Codigo==HttpStatusCode.BadRequest,"Un grupo con turnos no se elimina");
   Check((await Tipo(Admin,"GuardarGrupo",Gr(gru.Id,Prefix+" G2",gru.Version))).Codigo==HttpStatusCode.OK&&(gru=(await GrupoDb(Prefix+" G2"))!)!=null,"Renombra un grupo");
   await Json(Admin,"Pintar",new{tipoId=0,celdas=new[]{Celda(EmpA,"2027-05-20")}});Db.ChangeTracker.Clear();t2=await Db.Set<ThTipoTurno>().AsNoTracking().SingleAsync(x=>x.Codigo==sigla2);
   await Tipo(Admin,"EliminarTipo",new(){["id"]=t2.Id.ToString(),["marca"]=Convert.ToBase64String(t2.Version)});Check((await Tipo(Admin,"EliminarGrupo",Gr(gru.Id,"",gru.Version))).Codigo==HttpStatusCode.OK&&await GrupoDb(Prefix+" G2")==null&&await Db.ThTurnos.AsNoTracking().AnyAsync(t=>t.Id==otro.Id&&t.Anulado&&t.TipoTurnoId==null)&&await GrupoDe(libre)==null,"Elimina un grupo vacío, libera sus servicios y conserva el historial");
   Check((await Tipo(Admin,"GuardarTipo",Datos(viejo,"09:00","12:00"))).Codigo==HttpStatusCode.BadRequest,"Un cambio simultáneo no se pisa");
   Dictionary<string,string> Baja()=>new(){["id"]=nuevo!.Id.ToString(),["marca"]=Convert.ToBase64String(nuevo.Version)};
   var usado=await Tipo(Admin,"EliminarTipo",Baja());Check(usado.Codigo==HttpStatusCode.BadRequest&&await TipoDb()!=null,"Un turno en uso no se elimina");
   Check((await Tipo(A,"GuardarTipo",Datos(nuevo,"06:00","12:00"),tokenA)).Codigo!=HttpStatusCode.OK&&(await Tipo(A,"EliminarTipo",Baja(),tokenA)).Codigo!=HttpStatusCode.OK&&(await TipoDb())!.HoraInicio==new TimeOnly(22,0),"Un colaborador no configura turnos");
   var oculta=Datos(nuevo,"20:00","04:00");oculta.Remove("Activo");oculta["Activo"]="false";await Tipo(Admin,"GuardarTipo",oculta);nuevo=await TipoDb();Check(!nuevo!.Activo&&!(await Html(await Admin.GetAsync(ruta+"?vista=semana&fecha=2027-05-04&q="+Prefix))).Contains($"data-tool=\"{nuevo.Id}\""),"Un turno oculto sale de las opciones");
   await Json(Admin,"Pintar",new{tipoId=0,celdas=new[]{Celda(EmpA,"2027-05-04"),Celda(EmpA,"2027-05-06"),Celda(EmpA,"2027-05-07"),Celda(EmpB,"2027-05-07"),Celda(EmpB,RelojTh.Hoy.AddDays(-3).ToString("yyyy-MM-dd"))}});var baja=await Tipo(Admin,"EliminarTipo",Baja());Check(baja.Codigo==HttpStatusCode.OK&&await TipoDb()==null,"Un turno sin uso se elimina");
  }
  finally{Db.ChangeTracker.Clear();Db.RemoveRange(await Db.Set<ThTipoTurno>().Where(x=>x.Codigo==sigla||x.Codigo==sigla2).ToListAsync());await Db.SaveChangesAsync();Db.RemoveRange(await Db.Set<ThServicioTurno>().Where(s=>s.Grupo.Nombre.StartsWith(Prefix)).ToListAsync());await Db.SaveChangesAsync();Db.RemoveRange(await Db.Set<ThGrupoTurno>().Where(g=>g.Nombre.StartsWith(Prefix)).ToListAsync());await Db.SaveChangesAsync();}
  await EnvioNomina();
 }
 /// <summary>Usa contratos reales dentro de una transacción que siempre se revierte.</summary>
 private async Task EnvioNomina()
 {
  using var scope=App.Services.CreateScope();var nomina=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();var admin=await Db.Usuarios.Where(u=>u.usuario=="admin").Select(u=>u.idCliente).SingleAsync();
  await using var cn=new SqlConnection(nomina.Database.GetConnectionString());await cn.OpenAsync();
  async Task<object?> Uno(SqlTransaction tx,string q,params (string,object)[] p){await using var c=new SqlCommand(q,cn,tx);foreach(var(k,v)in p)c.Parameters.AddWithValue(k,v);return await c.ExecuteScalarAsync();}
  const string aplicar="EXEC dbo.usp_Nm_AplicarHorasTurnos @u,@p,@f;";
  async Task Probar(string estado,Func<SqlTransaction,int,int,Task> f)
  {
   await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
   var emp=(int)(await Uno(tx,"SELECT TOP(1) EmpleadoId FROM dbo.NmContrato WHERE Activo=1 AND TipoSalario=N'Ordinario' AND Periodicidad=N'Quincenal' AND GrupoId IS NULL AND Inicio<'20270201' AND Fin IS NULL ORDER BY Id"))!;
   var periodo=(int)(await Uno(tx,"INSERT dbo.NmPeriodo(EmpresaId,Codigo,Nombre,Periodicidad,Inicio,Fin,Pago,Estado) SELECT TOP(1) EmpresaId,@c,N'Prueba',N'Quincenal','20270201','20270215','20270215',@e FROM dbo.NmContrato WHERE EmpleadoId=@x AND Activo=1;SELECT CONVERT(int,SCOPE_IDENTITY());",("@c",Prefix),("@e",estado),("@x",emp)))!;
   try{await f(tx,periodo,emp);}finally{if(tx.Connection!=null)await tx.RollbackAsync();}
  }
  string Filas(int emp,decimal noche,decimal extra)=>JsonSerializer.Serialize(new[]{new{EmpleadoId=emp,Codigo="DV05",Cantidad=noche},new{EmpleadoId=emp,Codigo="DV08",Cantidad=extra}});
  await Probar("Abierto",async(tx,p,e)=>
  {
   await Uno(tx,aplicar,("@u",admin),("@p",p),("@f",Filas(e,22,6)));await Uno(tx,aplicar,("@u",admin),("@p",p),("@f",Filas(e,20,0)));
   var ok=await Uno(tx,"SELECT CASE WHEN COUNT(*)=1 AND MAX(n.Cantidad)=20 AND MAX(n.Valor)=MAX(ROUND(COALESCE(s.Salario,c.Salario)/c.HorasMes*20*0.35,0)) THEN 1 ELSE 0 END FROM dbo.NmNovedad n JOIN dbo.NmContrato c ON c.Id=n.ContratoId OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<='20270201' ORDER BY s.Desde DESC)s WHERE n.PeriodoId=@p",("@p",p));Check(ok is 1,"El envío crea la novedad con su valor y reenviar reemplaza sin duplicar");
  });
  async Task Rechaza(string estado,int usuario,Func<SqlTransaction,int,int,Task>? antes,string mensaje){var error="";try{await Probar(estado,async(tx,p,e)=>{if(antes!=null)await antes(tx,p,e);await Uno(tx,aplicar,("@u",usuario),("@p",p),("@f",Filas(e,5,0)));});}catch(SqlException ex){error=ex.Message;}Check(error!="",mensaje+" → "+error[..Math.Min(90,error.Length)]);}
  await Rechaza("Borrador",admin,null,"Un periodo que no está abierto rechaza las horas");await Rechaza("Abierto",UsrA,null,"Un usuario sin acceso no envía horas");
  await Rechaza("Abierto",admin,async(tx,p,e)=>await Uno(tx,"INSERT dbo.NmNovedad(PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,Referencia) SELECT @p,c.Id,k.Id,'20270201',1,1,N'MANUAL' FROM dbo.NmContrato c JOIN dbo.NmConcepto k ON k.Codigo=N'DV05' WHERE c.EmpleadoId=@e AND c.Activo=1",("@p",p),("@e",e)),"Evita pagar dos veces lo registrado a mano");
  Check(await nomina.Periodos.CountAsync(p=>p.Codigo==Prefix)==0,"La prueba de Nómina no dejó registros");
 }
}
sealed class AlTerminar(Func<Task> accion):IAsyncDisposable{public async ValueTask DisposeAsync()=>await accion();}
