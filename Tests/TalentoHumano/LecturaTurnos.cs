using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 /// <summary>Libro mínimo con el formato de la clínica. Cada fila es el conjunto de celdas «columna, texto»; los números van como número.</summary>
 private static byte[] LibroTurnos(params (string Hoja,Dictionary<int,Dictionary<int,string>> Filas)[] hojas)
 {
  static string Col(int c)=>c>26?((char)('A'+(c-1)/26-1)).ToString()+(char)('A'+(c-1)%26):((char)('A'+c-1)).ToString();const string ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main",rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
  using var ms=new MemoryStream();using(var z=new ZipArchive(ms,ZipArchiveMode.Create,true))
  {
   void P(string n,string x){using var w=new StreamWriter(z.CreateEntry(n).Open());w.Write(x);}
   P("[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>");P("xl/printerSettings/printerSettings1.bin","x");
   P("xl/workbook.xml",$"<workbook xmlns=\"{ns}\" xmlns:r=\"{rel}\"><sheets>{string.Concat(hojas.Select((h,i)=>$"<sheet name=\"{h.Hoja}\" sheetId=\"{i+1}\" r:id=\"r{i+1}\"/>"))}</sheets></workbook>");
   P("xl/_rels/workbook.xml.rels",$"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">{string.Concat(hojas.Select((h,i)=>$"<Relationship Id=\"r{i+1}\" Type=\"w\" Target=\"worksheets/sheet{i+1}.xml\"/>"))}</Relationships>");
   for(var i=0;i<hojas.Length;i++)P($"xl/worksheets/sheet{i+1}.xml",$"<worksheet xmlns=\"{ns}\"><sheetData>{string.Concat(hojas[i].Filas.OrderBy(f=>f.Key).Select(f=>$"<row r=\"{f.Key}\">{string.Concat(f.Value.OrderBy(c=>c.Key).Select(c=>decimal.TryParse(c.Value,out _)?$"<c r=\"{Col(c.Key)}{f.Key}\"><f>1</f><v>{c.Value}</v></c>":$"<c r=\"{Col(c.Key)}{f.Key}\" t=\"inlineStr\"><is><t>{WebUtility.HtmlEncode(c.Value)}</t></is></c>"))}</row>"))}</sheetData></worksheet>");
  }
  return ms.ToArray();
 }
 private static Dictionary<int,Dictionary<int,string>> HojaTurnos(DateOnly mes,string titulo,params (string Nombre,Dictionary<int,(string Letra,string? Horas)> Dias)[] personas)
 {
  var n=DateTime.DaysInMonth(mes.Year,mes.Month);var f=new Dictionary<int,Dictionary<int,string>>{[1]=new(){[4]=titulo},[3]=new(){[2]="DIAS"},[4]=new(){[2]="DIA SEMANA"}};
  for(var d=1;d<=n;d++){f[3][d+3]=d.ToString();f[4][d+3]="DLMMJVS"[(int)mes.AddDays(d-1).DayOfWeek].ToString();}
  var r=6;foreach(var (nombre,dias)in personas){f[r]=new(){[2]=nombre};f[r+1]=new(){[2]="SERVICIO",[3]="CONSULTA EXTERNA"};foreach(var (d,c)in dias){f[r][d+3]=c.Letra;if(c.Horas!=null)f[r+1][d+3]=c.Horas;}r+=3;}
  f[r+3]=new(){[6]="LETRA",[17]="HORAS"};f[r+4]=new(){[6]="M",[8]="MAÑANA 07:00 - 13:00",[17]="6"};return f;
 }
 public async Task LecturaTurnos()
 {
  // Nombres: exactos, con una letra distinta, en otro orden y ambiguos.
  var gente=new[]{(1,"JANYT PAOLA ROJAS MORELOS"),(2,"MARIA JOSE RICARDO GONZALEZ"),(3,"MARIA JOSE ARCIRIA MIRANDA"),(4,"BLEIDY  LUZ ZAPATA MORENO")};(int Ex,int Pa) B(string x){var r=LectorCuadroTurnos.Buscar(LectorCuadroTurnos.Limpio(x),gente);return(r.Exactos.Count,r.Parecidos.Count);}
  Check(B("María José Arciria")==(1,0)&&B("JANIT ROJAS")==(0,1)&&B("ZAPATA MORENO BLEYDY LUZ")==(0,1)&&B("MARIA JOSE")==(2,0)&&B("MARIA JOSE SUAREZ")==(0,0)&&B("ROJAS")==(0,0),"El lector reconoce nombres incompletos, en otro orden o con una letra distinta");
  await PrepararTurnos();const string ruta="/TalentoHumano/Turnos";var mes=new DateOnly(2027,6,1);
  // Los nombres del Excel no llevan números: se usan nombres propios de la prueba, de solo letras.
  var marca=new string(Prefix.Where(char.IsLetter).ToArray()).ToUpperInvariant();marca=marca+string.Concat(Prefix.Where(char.IsDigit).Select(c=>(char)('A'+c-'0')));string na="ZAIDA "+marca,nb="ZORAIDA "+marca,nc="NADIE "+marca;
  async Task Renombrar(int id,string nombre){Db.ChangeTracker.Clear();var e=await Db.ThEmpleados.SingleAsync(x=>x.Id==id);e.Nombres=nombre;await Db.SaveChangesAsync();Db.ChangeTracker.Clear();}
  var antes=await Db.ThEmpleados.AsNoTracking().Where(e=>e.Id==EmpA||e.Id==EmpB).ToDictionaryAsync(e=>e.Id,e=>e.Nombres);await Renombrar(EmpA,na);await Renombrar(EmpB,nb);
  Db.ThVacaciones.Add(new(){EmpleadoId=EmpB,CausacionInicio=Hoy.AddYears(-1),CausacionFin=Hoy,Inicio=new(2027,6,10),Fin=new(2027,6,12),Reintegro=new(2027,6,13),DiasHabiles=3,Estado=EstadoNovedad.Aprobada,RegistradoPorId=UsrA});await Db.SaveChangesAsync();
  Task<List<ThTurno>> De(int id)=>Db.ThTurnos.AsNoTracking().Where(t=>t.EmpleadoId==id&&!t.Anulado).OrderBy(t=>t.Inicio).ToListAsync();
  async Task<(Guid Id,string Html)> Subir(byte[] libro,string m="2027-06")
  {
   var r=await Upload(Admin,ruta+"/Importar",new(){["mes"]=m},libro,"cuadro.xlsx","archivo");if(r.StatusCode!=HttpStatusCode.Redirect)return(Guid.Empty,await Html(r));
   var id=Guid.Parse(Regex.Match(r.Headers.Location!.ToString(),"[a-f0-9-]{36}").Value);Importaciones.Add(id);return(id,await Html(await Admin.GetAsync(ruta+"/Revisar/"+id)));
  }
  async Task<string> Enviar(string accion,Dictionary<string,string> d){var r=await Post(Admin,ruta+"/"+accion,d);await Redirigir(r,accion);while(r.StatusCode==HttpStatusCode.Redirect)r=await Admin.GetAsync(r.Headers.Location!.ToString());return await Html(r);}
  bool Kpi(string h,int nuevos,int iguales,int distintos)=>h.Contains($"<strong>{nuevos}</strong><span>Turnos nuevos")&&h.Contains($"<strong>{iguales}</strong><span>Ya estaban")&&h.Contains($"<strong>{distintos}</strong><span>Distintos");
  try
  {
   var a=new Dictionary<int,(string,string?)>{[1]=("C","12"),[2]=("N","12"),[3]=("L","0"),[4]=("C","8"),[5]=("M","2"),[6]=("N","11"),[8]=("N",null),[9]=("L","12"),[30]=("N","12")};
   var b=new Dictionary<int,(string,string?)>{[1]=("Q","6"),[2]=("R","6"),[10]=("C","12"),[20]=("V","0"),[21]=("V","0")};
   byte[] Libro(string titulo="ENFERMERIA UCI MES: JUNIO AÑO: 2027")=>LibroTurnos(("UCI",HojaTurnos(mes,titulo,(na,a),(nb,b),(nc,new(){[1]=("C","12")}))));
   var (id,html)=await Subir(Libro());
   Check(Kpi(html,7,0,0)&&(await De(EmpA)).Count==0,"El Excel se lee y no guarda nada hasta confirmar");
   Check(html.Contains(nc)&&html.Contains("Q</strong> con 6 horas")&&html.Contains("Dice N sin horas")&&html.Contains("Dice L (libre) pero tiene 12 horas")&&html.Contains("está en vacaciones")&&html.Contains("Sin registrar en SIGAV"),"Explica nombres, letras y días que no se pueden cargar");
   var tl=await Db.Set<ThTipoTurno>().AsNoTracking().SingleAsync(t=>t.Codigo=="T6");
   html=await Enviar("Recordar",new(){["id"]=id.ToString(),["nombres[0].Nombre"]=nc,["nombres[0].EmpleadoId"]="-1",["letras[0].Formato"]="General",["letras[0].Letra"]="Q",["letras[0].Horas"]="6",["letras[0].Valor"]=tl.Id.ToString()});
   Check(Kpi(html,8,0,0)&&html.Contains("Se indicó no cargar a esta persona")&&!html.Contains("Q</strong> con 6 horas"),"Lo que se elige se recuerda y se aplica");
   html=await Enviar("Cargar",new(){["id"]=id.ToString()});var de=await De(EmpA);var dl=await De(EmpB);DateTimeOffset H(int d,int h)=>RelojTh.Inicio(mes.AddDays(d-1)).AddHours(h);
   Check(html.Contains("Se cargaron 8 turnos de junio de 2027")&&de.Count==6&&dl.Count==2,"Confirmar carga los turnos nuevos");
   Check(de[0].Inicio==H(1,7)&&de[0].Fin==H(1,19)&&de[1].Fin==H(3,7)&&de[2].Fin==H(4,15)&&de[3].Fin==H(5,9)&&de[3].Nota=="El Excel indica 2 horas."&&de[4].DescansoMinutos==60,"Mandan las horas: la C vale 12 u 8, la M corta sale antes y la noche de 11 lleva receso");
   Check(dl[0].TipoTurnoId==tl.Id&&dl[1].Nota=="Refuerzo.","Usa los turnos de SIGAV y anota el refuerzo");
   Check((await Enviar("Cargar",new(){["id"]=id.ToString()})).Contains("ya se cargó"),"Un archivo confirmado no se carga dos veces");
   var (id2,h2)=await Subir(Libro());Check(Kpi(h2,0,8,0)&&h2.Contains("No hay turnos nuevos"),"Volver a subir el mismo Excel no repite turnos");await Enviar("Cargar",new(){["id"]=id2.ToString()});Check((await De(EmpA)).Count==6,"Confirmar sin novedades no agrega nada");
   // Correcciones: agrega lo nuevo y solo cambia lo distinto si se pide.
   a[1]=("M","6");a[2]=("L","0");a[15]=("C","12");var (id3,h3)=await Subir(Libro());Check(Kpi(h3,1,6,2)&&h3.Contains("C12 · 07:00 a 19:00"),"Un Excel corregido muestra lo nuevo y lo distinto");
   html=await Enviar("Cargar",new(){["id"]=id3.ToString()});de=await De(EmpA);Check(de.Count==7&&de[0].Fin==H(1,19)&&html.Contains("2 días distintos conservan"),"Sin marcar la casilla se respeta lo que está en SIGAV");
   var (id4,_)=await Subir(Libro());html=await Enviar("Cargar",new(){["id"]=id4.ToString(),["actualizar"]="true"});de=await De(EmpA);Check(de.Count==6&&de[0].Fin==H(1,13)&&de.All(t=>CalculoHorasTurno.Dia(t)!=mes.AddDays(1)),"Con la casilla cambia los días distintos y libera los que el Excel deja libres");
   // Mes equivocado y archivos que no son un cuadro.
   Check((await Subir(Libro(),"2027-07")).Html.Contains("El archivo no es de julio de 2027: dice junio de 2027"),"Rechaza un archivo de otro mes");
   Check((await Subir(Libro("ENFERMERIA MES: MAYO AÑO: 2027"))).Html.Contains("dice mayo de 2027, pero sus días corresponden al mes elegido"),"Avisa si el título quedó del mes anterior");
   Check((await Subir(LibroTurnos(("Hoja",new(){[1]=new(){[1]="Nada"}})))).Html.Contains("No se encontró un cuadro de turnos")&&(await Subir([1,2,3])).Html.Contains("No se reconoce el archivo"),"Explica cuando el archivo no sirve");
   var dos=LibroTurnos(("UCI",HojaTurnos(mes,"JUNIO 2027",(na,new(){[25]=("C","12")}))),("PISO",HojaTurnos(mes,"JUNIO 2027",(na,new(){[25]=("N","12")}))));Check((await Subir(dos)).Html.Contains("Las hojas no coinciden: UCI dice C · 12 h; PISO dice N · 12 h"),"Si dos hojas se contradicen no carga ninguna");
   Check(Denied(await A.GetAsync(ruta+"/Importar"))&&Denied(await A.GetAsync(ruta+"/Revisar/"+id)),"Un colaborador no puede cargar cuadros");
   html=await Html(await Admin.GetAsync(ruta+"/Importar"));Check(html.Contains(nc)&&html.Contains("No se carga"),"La pantalla muestra las equivalencias guardadas");
  }
  finally
  {
   await Db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.ThLecturaPersona WHERE Nombre={nc};DELETE dbo.ThLecturaTurno WHERE Letra=N'Q'");foreach(var (id,n)in antes)await Renombrar(id,n);
  }
  Console.WriteLine("RESULTADO: lector de cuadros de Excel aprobado.");
 }
}
