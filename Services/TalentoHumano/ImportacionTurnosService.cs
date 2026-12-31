using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;

/// <summary>Lleva un cuadro de Excel al cuadro de turnos. Solo agrega lo que falta: lo que ya está igual no se vuelve a cargar.</summary>
public class ImportacionTurnosService(SigavSeguridadContext db,TalentoHumanoService th,TurnosService turnos,ProcesosSp sp)
{
 private const string Tipo="Turnos";private static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-CO");
 private sealed record Dicho(string Hoja,string Excel,bool Libre,ThTurno? Turno);
 public async Task<EquivalenciasTurnos> Equivalencias()
 {
  var ds=await sp.Ejecutar("usp_Th_LecturaTurnos");static T? V<T>(object o)where T:struct=>o is DBNull?null:(T)o;static string? X(object o)=>o as string;
  return new(ds.Tables[0].Rows.Cast<DataRow>().Select(r=>new LetraTurno((int)r["Id"],(string)r["Formato"],(string)r["Letra"],V<decimal>(r["Horas"]),(string)r["Clase"],V<int>(r["TipoTurnoId"]),X(r["Significado"]))).ToList(),
   ds.Tables[1].Rows.Cast<DataRow>().Select(r=>new NombreTurno((int)r["Id"],(string)r["Nombre"],V<int>(r["EmpleadoId"]))).ToList());
 }
 public async Task<InicioLecturaTurnos> Inicio(string? mes)
 {
  var e=await Equivalencias();var ids=e.Nombres.Select(n=>n.EmpleadoId).ToHashSet();
  return new(){Mes=mes??RelojTh.Hoy.ToString("yyyy-MM"),Equivalencias=e,Tipos=(await turnos.Tipos()).ToDictionary(t=>t.Id,t=>$"{t.Codigo} · {t.Nombre}"),Colaboradores=await db.ThEmpleados.AsNoTracking().Where(x=>ids.Contains(x.Id)).ToDictionaryAsync(x=>x.Id,x=>x.NombreCompleto)};
 }
 public Task Olvidar(string clase,int id)=>sp.Guardar("usp_Th_LecturaTurnosOlvidar",ProcesosSp.P("@Clase",SqlDbType.NVarChar,clase=="persona"?"persona":"letra",10),ProcesosSp.P("@Id",SqlDbType.Int,id));
 public async Task<Guid> Leer(IFormFile? archivo,string? mes)
 {
  if(!DateOnly.TryParseExact(mes+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var primero)||primero.Year is <2000 or >2099)throw new ReglaThException("Indica el mes del cuadro.");
  if(archivo==null)throw new ReglaThException("Selecciona el archivo de Excel.");
  if(!Path.GetExtension(archivo.FileName).Equals(".xlsx",StringComparison.OrdinalIgnoreCase))throw new ReglaThException("Usa un archivo .xlsx. Si es .xls, ábrelo en Excel y guárdalo como «Libro de Excel».");
  var cuadro=LectorCuadroTurnos.Leer(await ArchivoThService.LeerLimitado(archivo,10*1024*1024),primero);
  var nombre=Path.GetFileName(archivo.FileName.Replace('\\','/'));if(nombre.Length>180)nombre=nombre[..180];
  // El mismo archivo se puede cargar otra vez cuando lo corrigen; por eso la huella identifica la lectura y no el archivo.
  var lote=new ThImportacion{Tipo=Tipo,UsuarioId=th.UsuarioId,NombreArchivo=nombre,Fecha=RelojTh.Ahora,Filas=cuadro.Personas.Count,DatosJson=JsonSerializer.Serialize(cuadro)};lote.Sha256=RelojTh.Hash(lote.Id.ToString());
  db.ThImportaciones.Add(lote);await db.SaveChangesAsync();return lote.Id;
 }
 private async Task<ThImportacion> Lote(Guid id)
 {
  var l=await db.ThImportaciones.SingleOrDefaultAsync(i=>i.Id==id&&i.UsuarioId==th.UsuarioId&&i.Tipo==Tipo)??throw new ReglaThException("No se encontró tu archivo. Vuelve a cargarlo.");
  if(l.Confirmada)throw new ReglaThException("Este archivo ya se cargó al cuadro. Si lo corrigieron, vuelve a cargarlo.");
  if(l.Fecha<RelojTh.Ahora.AddHours(-4))throw new ReglaThException("La revisión venció. Vuelve a cargar el archivo.");return l;
 }
 public async Task Recordar(Guid id,List<NombreElegido> nombres,List<LetraElegida> letras)
 {
  await Lote(id);
  var p=nombres.Where(n=>n.EmpleadoId!=null&&!string.IsNullOrWhiteSpace(n.Nombre)).Select(n=>new{nombre=LectorCuadroTurnos.Limpio(n.Nombre),empleadoId=n.EmpleadoId>0?n.EmpleadoId:null}).ToList();
  var l=letras.Where(x=>!string.IsNullOrWhiteSpace(x.Valor)).Select(x=>new{formato=x.Formato,letra=x.Letra,horas=decimal.TryParse(x.Horas,NumberStyles.Number,CultureInfo.InvariantCulture,out var h)?h:(decimal?)null,clase=x.Valor=="libre"?"Libre":x.Valor=="novedad"?"Novedad":"Turno",tipoId=int.TryParse(x.Valor,out var t)?t:(int?)null}).ToList();
  if(p.Count+l.Count==0)throw new ReglaThException("Elige a quién corresponde cada nombre o qué turno es cada letra.");
  await sp.Guardar("usp_Th_LecturaTurnosGuardar",ProcesosSp.P("@Personas",SqlDbType.NVarChar,JsonSerializer.Serialize(p),-1),ProcesosSp.P("@Letras",SqlDbType.NVarChar,JsonSerializer.Serialize(l),-1));
 }

 // ---- Letra y horas a turno ----
 private static string N(decimal h)=>h.ToString("0.##",Es);
 private static string Celda(CeldaExcelTurno c)=>$"{(c.Letra==""?"sin letra":c.Letra)}{(c.Horas is{ } h?$" · {N(h)} h":"")}";
 private static IEnumerable<string> Formatos(string f)=>f switch{"Auxiliar de laboratorio"=>[f,"Laboratorio","General"],"General"=>[f],_=>[f,"General"]};
 /// <summary>Mandan las horas de la fila de abajo, no la letra: la C vale 12 horas en UCI y 8 en consulta externa.</summary>
 private static LetraTurno? Buscar(string formato,CeldaExcelTurno c,ILookup<(string,string),LetraTurno> reglas)
 {
  foreach(var f in Formatos(formato))
  {
   var suyas=reglas[(f,c.Letra)].ToList();if(suyas.Count==0)continue;
   if((suyas.FirstOrDefault(r=>r.Horas!=null&&r.Horas==c.Horas)??suyas.FirstOrDefault(r=>r.Horas==null)) is{ } exacta)return exacta;
   // Con menos horas de las habituales se usa el turno más corto que las cubra y se ajusta su duración.
   if(c.Horas>0&&suyas.Where(r=>r.Clase=="Turno"&&r.Horas>c.Horas).MinBy(r=>r.Horas) is{ } cercana)return cercana;
  }
  return null;
 }
 public static ThTurno Turno(int empleado,DateOnly dia,ThTipoTurno tipo,decimal? horas,string? nota)
 {
  var t=TurnosService.Nuevo(empleado,dia,tipo);if(nota!=null)t.Nota=nota.TrimEnd('.')+".";
  if(horas is{ } h&&h<tipo.Horas)
  {
   // En jornadas largas la hora que falta es de receso; en las cortas la persona sale antes.
   var faltan=(int)Math.Round((tipo.Horas-h)*60);if(tipo.Horas>=9)t.DescansoMinutos+=faltan;else t.Fin=t.Fin.AddMinutes(-faltan);
   t.Nota=(t.Nota==null?"":t.Nota+" ")+$"El Excel indica {N(h)} {(h==1?"hora":"horas")}.";
  }
  return t;
 }
 private static string Hora(DateTimeOffset f)=>f.ToOffset(TimeSpan.FromHours(-5)).ToString("HH:mm");
 private static string Texto(ThTurno t,IReadOnlyDictionary<int,ThTipoTurno> tipos)=>$"{(t.TipoTurnoId is int i&&tipos.TryGetValue(i,out var x)?x.Codigo:t.Tipo)} · {Hora(t.Inicio)} a {Hora(t.Fin)}{(t.DescansoMinutos>0?$" (receso {t.DescansoMinutos} min)":"")}";
 private static string Rangos(IEnumerable<int> dias)
 {
  var r=new List<(int De,int A)>();foreach(var d in dias.Distinct().Order())if(r.Count>0&&r[^1].A==d-1)r[^1]=(r[^1].De,d);else r.Add((d,d));
  return string.Join(", ",r.Select(x=>x.De==x.A?$"{x.De}":$"{x.De} al {x.A}"));
 }

 // ---- Comparación con el cuadro ----
 public async Task<ImportacionTurnosVista> Revisar(Guid id)=>await Comparar(await Lote(id));
 private async Task<ImportacionTurnosVista> Comparar(ThImportacion lote)
 {
  var cuadro=JsonSerializer.Deserialize<CuadroExcel>(lote.DatosJson)??throw new ReglaThException("La lectura del archivo está dañada. Vuelve a cargarlo.");
  var eq=await Equivalencias();var todos=await turnos.Tipos();var tipos=todos.ToDictionary(t=>t.Id);
  var m=new ImportacionTurnosVista{Lote=lote,Mes=cuadro.Mes,Avisos=cuadro.Avisos,Tipos=todos.Where(t=>t.Activo).ToList(),Grupos=await turnos.Grupos()};
  var empleados=await db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Where(e=>e.Activo).ToListAsync();var porId=empleados.ToDictionary(e=>e.Id);
  m.Colaboradores=empleados.Select(e=>new PersonaTurnoOpcion(e.Id,LectorCuadroTurnos.Limpio(e.NombreCompleto),e.Cargo?.Nombre??"")).OrderBy(e=>e.Nombre,StringComparer.CurrentCulture).ToList();
  var nombres=m.Colaboradores.Select(c=>(c.Id,c.Nombre)).ToList();var guardados=eq.Nombres.ToDictionary(n=>n.Nombre);var reglas=eq.Letras.ToLookup(l=>(l.Formato,l.Letra));

  // 1. Quién es cada persona: por documento, por lo que ya se eligió antes o por el nombre.
  var reconocidas=new List<(PersonaExcelTurno Persona,int EmpleadoId)>();
  foreach(var g in cuadro.Personas.GroupBy(p=>p.Nombre))
  {
   int? quien=null;var parecido=false;var hojas=string.Join(", ",g.Select(p=>p.Hoja).Distinct());var documento=g.Select(p=>p.Documento).FirstOrDefault(d=>d!=null);
   if(guardados.TryGetValue(g.Key,out var guardado)&&guardado.EmpleadoId==null){m.Dudas.Add(new(g.Key,"Todo el mes","Se indicó no cargar a esta persona."));continue;}
   if(guardado?.EmpleadoId is int elegido&&porId.ContainsKey(elegido))quien=elegido;
   else if(documento!=null&&empleados.FirstOrDefault(e=>e.NumeroIdentificacion.Trim()==documento) is{ } porDocumento)quien=porDocumento.Id;
   else{var (exactos,parecidos)=LectorCuadroTurnos.Buscar(g.Key,nombres);if(exactos.Count==1)quien=exactos[0];else if(exactos.Count==0&&parecidos.Count==1){quien=parecidos[0];parecido=true;}}
   if(quien==null||parecido)m.Nombres.Add(new(g.Key,hojas,quien,parecido));
   if(quien is int e2)reconocidas.AddRange(g.Select(p=>(p,e2)));
  }
  m.Nombres=m.Nombres.OrderBy(n=>n.EmpleadoId!=null).ThenBy(n=>n.Nombre).ToList();m.Personas=reconocidas.Select(r=>r.EmpleadoId).Distinct().Count();

  // 2. Qué dice cada día. Una persona puede estar en dos hojas.
  var dudas=new List<(int Empleado,int Dia,string Motivo)>();var novedades=new List<(int Empleado,int Dia,string Texto)>();var desconocidas=new List<(string Formato,CeldaExcelTurno Celda,string Ejemplo)>();
  var dichos=new List<(int Empleado,int Dia,Dicho Dicho)>();
  foreach(var (p,empleado)in reconocidas)foreach(var c in p.Celdas)
  {
   if(c.Letra==""){dudas.Add((empleado,c.Dia,$"tiene {N(c.Horas??0)} horas pero no trae letra"));continue;}
   var regla=Buscar(p.Formato,c,reglas);
   if(regla==null){if(c.Horas is null or 0&&Formatos(p.Formato).Any(f=>reglas.Contains((f,c.Letra))))dudas.Add((empleado,c.Dia,$"dice {c.Letra} {(c.Horas==0?"con 0 horas":"sin horas")}"));else desconocidas.Add((p.Formato,c,$"{porId[empleado].NombreCompleto}, día {c.Dia}"));continue;}
   if(regla.Clase=="Libre"&&c.Horas>0){dudas.Add((empleado,c.Dia,$"dice {c.Letra} (libre) pero tiene {N(c.Horas.Value)} horas"));continue;}
   if(regla.Clase=="Novedad")novedades.Add((empleado,c.Dia,regla.Significado??"Novedad"));
   if(regla.Clase!="Turno"){dichos.Add((empleado,c.Dia,new(p.Hoja,Celda(c),true,null)));continue;}
   dichos.Add((empleado,c.Dia,new(p.Hoja,Celda(c),false,Turno(empleado,cuadro.Mes.AddDays(c.Dia-1),tipos[regla.TipoTurnoId!.Value],c.Horas,regla.Significado))));
  }
  m.Letras=desconocidas.GroupBy(x=>(x.Formato,x.Celda.Letra,x.Celda.Horas)).Select(g=>new LetraExcel(g.Key.Formato,g.Key.Letra,g.Key.Horas,g.Count(),g.First().Ejemplo)).OrderBy(l=>l.Letra).ToList();

  // 3. Qué hay ya en SIGAV.
  var ids=reconocidas.Select(r=>r.EmpleadoId).Distinct().ToList();var ultimo=cuadro.Mes.AddMonths(1).AddDays(-1);var desde=RelojTh.Inicio(cuadro.Mes);var hasta=RelojTh.Inicio(ultimo.AddDays(2));var primerDia=cuadro.Mes;
  var programados=(await db.ThTurnos.AsNoTracking().Where(t=>ids.Contains(t.EmpleadoId)&&!t.Anulado&&t.Inicio>=desde&&t.Inicio<hasta).ToListAsync()).ToLookup(t=>(t.EmpleadoId,CalculoHorasTurno.Dia(t)));
  var vacaciones=(await db.ThVacaciones.AsNoTracking().Where(v=>ids.Contains(v.EmpleadoId)&&v.Estado==EstadoNovedad.Aprobada&&v.Inicio<=ultimo.AddDays(1)&&v.Fin>=primerDia).ToListAsync()).ToLookup(v=>v.EmpleadoId);
  var ausencias=(await db.ThAusencias.AsNoTracking().Where(a=>ids.Contains(a.EmpleadoId)&&a.Estado==EstadoNovedad.Aprobada&&a.Inicio<hasta&&a.Fin>desde).ToListAsync()).ToLookup(a=>a.EmpleadoId);
  static bool Igual(ThTurno a,ThTurno b)=>a.Inicio==b.Inicio&&a.Fin==b.Fin&&a.DescansoMinutos==b.DescansoMinutos;
  foreach(var g in dichos.GroupBy(d=>(d.Empleado,d.Dia)))
  {
   var dia=cuadro.Mes.AddDays(g.Key.Dia-1);var hay=programados[(g.Key.Empleado,dia)].ToList();var opciones=g.Select(x=>x.Dicho).ToList();var persona=porId[g.Key.Empleado].NombreCompleto;
   if(opciones.Any(o=>o.Turno!=null&&hay.Any(h=>Igual(h,o.Turno)))){m.Iguales++;continue;}
   if(opciones.Any(o=>o.Libre!=opciones[0].Libre||o.Turno!=null&&!Igual(o.Turno,opciones[0].Turno!)))
   {
    if(hay.Count==0||opciones.All(o=>!o.Libre))dudas.Add((g.Key.Empleado,g.Key.Dia,"las hojas no coinciden: "+string.Join("; ",opciones.Select(o=>$"{o.Hoja} dice {o.Excel}"))));
    continue;
   }
   var x=opciones[0];if(x.Libre&&hay.Count==0)continue;
   if(x.Turno is{ } t)
   {
    var finDia=DateOnly.FromDateTime(t.Fin.AddTicks(-1).DateTime);
    if(vacaciones[t.EmpleadoId].Any(v=>v.Inicio<=finDia&&v.Fin>=dia)){dudas.Add((t.EmpleadoId,g.Key.Dia,$"dice {x.Excel}, pero en SIGAV está en vacaciones"));continue;}
    if(ausencias[t.EmpleadoId].Any(a=>a.Inicio<t.Fin&&a.Fin>t.Inicio)){dudas.Add((t.EmpleadoId,g.Key.Dia,$"dice {x.Excel}, pero en SIGAV tiene una ausencia aprobada"));continue;}
   }
   (hay.Count==0?m.Nuevos:m.Distintos).Add(new(g.Key.Empleado,persona,dia,x.Turno==null?x.Excel:$"{x.Excel} → {Texto(x.Turno,tipos)}",string.Join("; ",hay.Select(h=>Texto(h,tipos))),x.Turno));
  }
  static List<DiaExcel> Orden(List<DiaExcel> l)=>l.OrderBy(d=>d.Colaborador,StringComparer.CurrentCulture).ThenBy(d=>d.Dia).ToList();m.Nuevos=Orden(m.Nuevos);m.Distintos=Orden(m.Distintos);
  m.Dudas.AddRange(dudas.Distinct().GroupBy(d=>(d.Empleado,d.Motivo)).Select(g=>(Persona:porId[g.Key.Empleado].NombreCompleto,Dias:g.Select(x=>x.Dia),g.Key.Motivo)).OrderBy(x=>x.Persona,StringComparer.CurrentCulture).ThenBy(x=>x.Dias.Min()).Select(x=>new DudaExcel(x.Persona,Rangos(x.Dias),x.Motivo)));
  m.Novedades=novedades.Distinct().GroupBy(n=>(n.Empleado,n.Texto)).Select(g=>
  {
   bool En(int d){var dia=cuadro.Mes.AddDays(d-1);return vacaciones[g.Key.Empleado].Any(v=>v.Inicio<=dia&&v.Fin>=dia)||ausencias[g.Key.Empleado].Any(a=>a.Inicio<RelojTh.Inicio(dia.AddDays(1))&&a.Fin>RelojTh.Inicio(dia));}
   var faltan=g.Select(x=>x.Dia).Where(d=>!En(d)).ToList();return new DudaExcel(porId[g.Key.Empleado].NombreCompleto,Rangos(g.Select(x=>x.Dia)),$"{g.Key.Texto}|{(faltan.Count==0?"Registrada en SIGAV":faltan.Count==g.Count()?"Sin registrar en SIGAV":"Sin registrar en SIGAV: "+Rangos(faltan))}");
  }).OrderBy(n=>n.Colaborador,StringComparer.CurrentCulture).ToList();
  return m;
 }
 /// <param name="actualizar">También cambia los días que en SIGAV están distintos. Sin marcar, se respetan.</param>
 public async Task<(DateOnly Mes,string Mensaje)> Confirmar(Guid id,bool actualizar)
 {
  var lote=await Lote(id);var m=await Comparar(lote);var dias=actualizar?m.Nuevos.Concat(m.Distintos).ToList():m.Nuevos;
  if(dias.Count==0)throw new ReglaThException(m.Distintos.Count>0?"No hay turnos nuevos. Marca la casilla si quieres cambiar los días distintos.":"No hay turnos nuevos para cargar.");
  var r=await turnos.Cargar(dias.Select(d=>(d.EmpleadoId,d.Dia,d.Turno)),actualizar&&m.Distintos.Count>0,async()=>{lote.Confirmada=true;await db.SaveChangesAsync();});
  var texto=$"{(r.Creados==1?"Se cargó 1 turno":$"Se cargaron {r.Creados} turnos")} de {m.Mes.ToString("MMMM 'de' yyyy",Es)}.";
  if(m.Iguales>0)texto+=$" {(m.Iguales==1?"1 ya estaba y no se repitió":$"{m.Iguales} ya estaban y no se repitieron")}.";
  if(r.Quitados>0)texto+=$" {(r.Quitados==1?"Se reemplazó 1 turno":$"Se reemplazaron {r.Quitados} turnos")} que en el Excel estaban distintos.";
  if(!actualizar&&m.Distintos.Count>0)texto+=$" {(m.Distintos.Count==1?"1 día distinto conserva":$"{m.Distintos.Count} días distintos conservan")} lo que había en SIGAV.";
  if(r.Omitidos.Count>0)texto+=$" No se cargaron {r.Omitidos.Count}: {string.Join("; ",r.Omitidos.Take(6))}{(r.Omitidos.Count>6?"…":".")}";
  return(m.Mes,texto);
 }
}
