using Sigav.Services.ActivoFijo;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
/// <summary>Tablero GC-FOR-13 y formatos de Sistemas. Escribe meses completos: solo corre sobre una copia local.</summary>
public partial class EscenarioAf
{
 private async Task<int> Contar(string sql)=>await Db.Database.SqlQueryRaw<int>("SELECT ("+sql+") Value").SingleAsync();
 public async Task Indicadores()
 {
  if(!Conexion.Contains("localdb",StringComparison.OrdinalIgnoreCase))throw new Exception("Esta prueba registra meses del tablero: ejecútala solo sobre una copia en LocalDB.");
  await Db.Database.ExecuteSqlRawAsync("DELETE AfIndicadorAccion;DELETE AfIndicadorPresentacion;DELETE AfIndicadorMes;UPDATE AfIndicador SET Meta=100 WHERE Codigo='MPM'");
  await Preparar();const string r="/ActivoFijo/Indicadores",dp="/TalentoHumano/DireccionProyectos";
  Check((await B.GetAsync(r)).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"El tablero rechaza a quien no tiene permiso");
  Check((await Get(r+"?anio=2025&mes=1")).Contains("Tablero de indicadores"),"Tablero vacío se muestra sin errores");
  foreach(var x in new[]{"Mes","Presentacion","Informe"})Check((await Get(r+$"/{x}?anio=2025&mes=1")).Contains("Mantenimiento preventivo mensual"),"Vista sin datos: "+x);
  Check((await A.GetAsync(r+"?mes=13")).StatusCode==HttpStatusCode.BadRequest,"Un mes inexistente se rechaza");
  // Orden del catálogo: MPM, ICU, ISU, TRT, TEP.
  async Task<Dictionary<string,string>> Mes(int mes,string icuN,string icuD,string? analisis=null,int prog=10,int real=10)
  {
   var html=await Get(r+$"/Mes?anio=2025&mes={mes}");var d=new Dictionary<string,string>{["Anio"]="2025",["Mes"]=mes.ToString()};
   for(var k=0;k<5;k++){d[$"Filas[{k}].IndicadorId"]=Input(html,$"Filas\\[{k}\\].IndicadorId");d[$"Filas[{k}].Version"]=Input(html,$"Filas\\[{k}\\].Version");}
   var clases=new[]{"Computadores","Impresoras","UPS","Otros"};for(var c=0;c<4;c++)d[$"Filas[0].Equipos[{c}].Clase"]=clases[c];
   d["Filas[0].Equipos[0].Programados"]=prog.ToString();d["Filas[0].Equipos[0].Realizados"]=real.ToString();d["Filas[0].Equipos[2].Programados"]="2";d["Filas[0].Equipos[2].Realizados"]="2";d["Filas[0].Equipos[2].Correctivos"]="1";
   d["Filas[1].Numerador"]=icuN;d["Filas[1].Denominador"]=icuD;d["Filas[2].Numerador"]="0";d["Filas[2].Denominador"]="0";d["Filas[3].Numerador"]="45";d["Filas[3].Denominador"]="50";d["Filas[4].Numerador"]="12,5";d["Filas[4].Denominador"]="50";
   if(analisis!=null)foreach(var k in new[]{0,1,3})d[$"Filas[{k}].Analisis"]=analisis;return d;
  }
  var antes=await Contar("SELECT COUNT(*) FROM AfIndicadorMes");var malo=await Mes(1,"3","0");var resp=await Post(r+"/Mes",malo,origen:r);var texto=WebUtility.HtmlDecode(await resp.Content.ReadAsStringAsync());
  Check(resp.StatusCode==HttpStatusCode.OK&&texto.Contains("ICU: No se puede calcular")&&texto.Contains("value=\"12,5\""),"El error nombra el indicador y conserva lo escrito");
  Check(await Contar("SELECT COUNT(*) FROM AfIndicadorMes")==antes,"Un error en un indicador no guarda el resto");
  Check(await Contar($"SELECT COUNT(*) FROM SigavProcesoError WHERE UsuarioId={Usr} AND Procedimiento LIKE '%usp_Af_IndicadorMes'")==1,"El error queda en la base una sola vez, con su procedimiento");
  await Redirect(await Post(r+"/Mes",await Mes(1,"4","5"),origen:r),"Guardar enero");
  Check(await Contar("SELECT COUNT(*) FROM AfIndicadorMes m JOIN AfIndicador i ON i.Id=m.IndicadorId WHERE Anio=2025 AND Mes=1 AND i.Codigo='MPM' AND m.Numerador=12 AND m.Denominador=12")==1,"MPM suma los equipos");
  var panel=await Get(r+"?anio=2025&mes=1");Check(panel.Contains("80 %")&&panel.Contains("Sin casos")&&panel.Contains("0,25 días"),"Resultados: 4 de 5, sin casos y promedio en días");
  Check(panel.Contains("Análisis de enero")&&panel.Contains("Falta explicar por qué no se cumplió la meta")&&panel.Contains("<small>Sin análisis</small>")&&panel.Contains("Para presentarlo falta el análisis de:")&&!panel.Contains("Completo y listo para presentar")&&panel.Contains("<small>Sin datos</small>"),"El tablero muestra el avance por mes y el análisis pendiente");
  var sig=ActivoFijoService.Hoy.Year+1;var delSiguiente=WebUtility.HtmlDecode(await Get(r+$"?anio={sig}"));Check(delSiguiente.Contains($"desde el 1 de enero de {sig}")&&!delSiguiente.Contains("Registrar enero")&&WebUtility.HtmlDecode(await Get(r+$"/Mes?anio={sig}&mes=1")).Contains("Este mes se podrá registrar"),"El año siguiente se consulta y se habilita mes a mes");
  if(ActivoFijoService.Hoy.Month==12)Check((await Get(r)).Contains($"<option value=\"{sig}\""),"En diciembre el año siguiente ya aparece en la lista");
  var futuro=await Mes(1,"1","1");futuro["Anio"]="2098";for(var k=0;k<5;k++)futuro[$"Filas[{k}].Version"]="";Check(WebUtility.HtmlDecode(await (await Post(r+"/Mes",futuro,origen:r)).Content.ReadAsStringAsync()).Contains("todavía no ha llegado"),"No se registran meses futuros");
  var vieja=await Mes(1,"5","5");await Redirect(await Post(r+"/Mes",await Mes(1,"4","5","Falta una cuenta por crear."),origen:r),"Corregir enero");
  Check(WebUtility.HtmlDecode(await (await Post(r+"/Mes",vieja,origen:r)).Content.ReadAsStringAsync()).Contains("cambió en otra sesión"),"Dos personas no se sobrescriben");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="2"},origen:r);Check((await Get(r+"?anio=2025&mes=2")).Contains("Faltan indicadores"),"No se presenta un mes incompleto");
  await Redirect(await Post(r+"/Mes",await Mes(2,"5","5",null,10,8),origen:r),"Guardar febrero");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="2"},origen:r);Check((await Get(r+"?anio=2025&mes=2")).Contains("por qué no se cumplió la meta: MPM, TRT"),"Exige análisis cuando no se cumple la meta");
  await Redirect(await Post(r+"/Mes",await Mes(2,"5","5","Dos equipos estaban en uso clínico; quedan para la semana siguiente.",10,8),origen:r),"Analizar febrero");Check((await Get(r+"?anio=2025&mes=2")).Contains("Completo y listo para presentar"),"Con los análisis escritos el mes queda listo");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="2",["nota"]="Entrega de febrero"},origen:r);Check((await Get(r+"?anio=2025&mes=2")).Contains("En espera de Dirección de Proyectos"),"Presentar el mes");
  Check(WebUtility.HtmlDecode(await (await Post(r+"/Mes",await Mes(2,"1","5"),origen:r)).Content.ReadAsStringAsync()).Contains("ya se presentó"),"El mes presentado no se cambia");
  Check((await Post(dp+"/Recibir",new(){["anio"]="2025",["mes"]="2"},origen:r)).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect&&await Contar("SELECT COUNT(*) FROM AfIndicadorPresentacion WHERE Estado='Recibido'")==0,"Sistemas no recibe su propio reporte");
  async Task<string> Bd(string ruta)=>WebUtility.HtmlDecode(await (await B.GetAsync(ruta)).Content.ReadAsStringAsync());
  // El rol es de una sola persona: en la copia se le retira a quien lo tenga para dárselo al usuario de esta prueba.
  var director=await Db.Roles.Where(x=>x.nombre=="Director de Proyecto").Select(x=>x.idRol).SingleAsync();var rolB=await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync();var titular=await Contar($"SELECT ISNULL((SELECT idCliente FROM Usuarios WHERE idRol={director}),0)");
  if(titular!=0){var choque=false;try{await Db.Database.ExecuteSqlAsync($"UPDATE Usuarios SET idRol={director} WHERE idCliente={UsrB}");}catch(Microsoft.Data.SqlClient.SqlException){choque=true;}Check(choque,"La base no admite dos personas con el rol Director de Proyecto");Db.ChangeTracker.Clear();Check((await Sigav.Security.RolUnico.Ocupado(Db,director))?.Contains("solo lo puede tener una persona")==true&&await Sigav.Security.RolUnico.Ocupado(Db,director,titular)==null&&await Sigav.Security.RolUnico.Ocupado(Db,rolB)==null,"El aviso nombra a quien ya tiene el rol");}
  await Post(r+"/EliminarPresentacion",new(){["anio"]="2025",["mes"]="2"},origen:r);Check(await Contar("SELECT COUNT(*) FROM AfIndicadorPresentacion WHERE Anio=2025 AND Mes=2")==1,"Sin permiso no se elimina la presentación");
  await Db.Database.ExecuteSqlAsync($"UPDATE Usuarios SET idRol=(SELECT idRol FROM Roles WHERE nombre='Talento Humano') WHERE idCliente={titular}");
  await Db.Database.ExecuteSqlRawAsync("DELETE AfIndicadorPresentacion");await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="2"},origen:r);Check((await Get(r+"?anio=2025&mes=2")).Contains("No hay una persona activa con el rol Director de Proyecto"),"No se presenta si nadie lo puede recibir");
  await Db.Database.ExecuteSqlAsync($"UPDATE Usuarios SET idRol={director} WHERE idCliente={UsrB}");await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="2",["nota"]="Entrega de febrero"},origen:r);
  B=Cliente();await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Inicio de sesión Director de Proyecto");
  Check((await B.GetAsync(r)).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"El Director de Proyecto no entra al tablero de Sistemas");
  var bandeja=await Bd(dp);Check(bandeja.Contains("Febrero de 2025")&&bandeja.Contains("Por revisar")&&bandeja.Contains("Entrega de febrero")&&bandeja.Contains("Dirección de proyectos"),"El reporte llega a Dirección de proyectos, Indicadores");
  var reporte=await Bd(dp+"?anio=2025&mes=2");Check(reporte.Contains("Análisis de febrero")&&reporte.Contains("uso clínico")&&!reporte.Contains("Enero:")&&!reporte.Contains("/ActivoFijo/Indicadores"),"El reporte trae el mes enviado y no los demás");
  Check((await Bd(dp+"?anio=2025&mes=1")).Length==0&&(await B.GetAsync(dp+"/Informe?anio=2025&mes=1")).StatusCode==HttpStatusCode.NotFound,"Un mes sin enviar no se abre");
  foreach(var x in new[]{"Presentacion","Informe"})Check((await Bd(dp+$"/{x}?anio=2025&mes=2")).Contains("Mantenimiento preventivo mensual"),"Dirección de proyectos: "+x);
  Check((await Bd(dp)).Contains("Indicadores de Sistemas · Febrero de 2025"),"El Director de Proyecto recibe la notificación");
  await Post(dp+"/Devolver",new(){["anio"]="2025",["mes"]="2",["nota"]="corto"},B,dp+"?anio=2025&mes=2");Check(await Contar("SELECT COUNT(*) FROM AfIndicadorPresentacion WHERE Estado='Devuelto'")==0,"Devolver exige una explicación");
  await Post(dp+"/Devolver",new(){["anio"]="2025",["mes"]="2",["nota"]="Revisar el total de tickets."},B,dp+"?anio=2025&mes=2");Check((await Get(r+"/Mes?anio=2025&mes=2")).Contains("Revisar el total de tickets.")&&(await Get(r)).Contains("Indicadores devueltos · Febrero de 2025"),"Se devuelve y Sistemas ve qué corregir");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="2"},origen:r);await Post(dp+"/Recibir",new(){["anio"]="2025",["mes"]="2",["nota"]="Conforme."},B,dp+"?anio=2025&mes=2");Check((await Get(r+"?anio=2025&mes=2")).Contains("✓ Recibido por"),"El Director de Proyecto recibe");
  Check(!(await Get(r+"?anio=2025&mes=2")).Contains("Eliminar presentación"),"Sin permiso no aparece Eliminar presentación");
  await Db.Database.ExecuteSqlAsync($"UPDATE p SET Eliminar=1 FROM NavPermisos p JOIN NavModulos m ON m.Id=p.ModuloId JOIN Usuarios u ON u.idRol=p.RolId WHERE m.Codigo='af.sistemas.indicadores' AND u.idCliente={Usr}");
  Check((await Get(r+"?anio=2025&mes=2")).Contains("Eliminar presentación"),"Con permiso aparece Eliminar presentación");
  var registros=await Contar("SELECT COUNT(*) FROM AfIndicadorMes");await Redirect(await Post(r+"/EliminarPresentacion",new(){["anio"]="2025",["mes"]="2"},origen:r),"Eliminar presentación");
  Check(await Contar("SELECT COUNT(*) FROM AfIndicadorPresentacion")==0&&await Contar("SELECT COUNT(*) FROM AfIndicadorMes")==registros&&(await Get(r+"?anio=2025&mes=2")).Contains("Completo y listo para presentar"),"El mes se reabre y conserva sus datos");
  Check(!(await Bd(dp)).Contains("Febrero de 2025")&&await Contar($"SELECT COUNT(*) FROM NavAuditoria WHERE Entidad='AfIndicadorPresentacion' AND Operacion='Deleted' AND Usuario='{Usuario}'")==1,"Desaparece de Dirección de proyectos y queda en la auditoría");
  await Db.Database.ExecuteSqlAsync($"UPDATE p SET Eliminar=0 FROM NavPermisos p JOIN NavModulos m ON m.Id=p.ModuloId JOIN Usuarios u ON u.idRol=p.RolId WHERE m.Codigo='af.sistemas.indicadores' AND u.idCliente={Usr}");
  await Db.Database.ExecuteSqlAsync($"UPDATE Usuarios SET idRol={rolB} WHERE idCliente={UsrB};UPDATE Usuarios SET idRol={director} WHERE idCliente={titular}");
  var mpm=await Contar("SELECT Id FROM AfIndicador WHERE Codigo='MPM'");
  await Redirect(await Post(r+"/Accion",new(){["IndicadorId"]=mpm.ToString(),["Anio"]="2025",["Mes"]="2",["Que"]="Reprogramar los equipos pendientes",["Como"]="Acordar horario con el servicio",["Quien"]="Auxiliar de Sistemas",["Programada"]="2025-03-05"},origen:r),"Agregar acción al plan");
  var detalle=await Get(r+$"/Detalle/{mpm}?anio=2025");Check(detalle.Contains("Reprogramar los equipos pendientes")&&detalle.Contains("91,7 %")&&detalle.Contains("Vencida"),"Detalle: semestre 22 de 24 y acción vencida");
  Check(detalle.Contains("data-ti-panel=")&&detalle.Contains("Acumulado de 2025")&&detalle.Contains("Ficha técnica")&&detalle.Contains("aria-current=\"page\""),"Detalle: resumen del año, análisis por mes, ficha y paso entre indicadores");
  var fv=Input(detalle,"version");await Redirect(await Post(r+"/Ficha",new(){["id"]=mpm.ToString(),["version"]=fv,["anio"]="2025",["objetivo"]="Cumplir los mantenimientos.",["meta"]="90",["responsable"]="Coordinación de Sistemas",["activo"]="true"},origen:r),"Ajustar meta");
  Check(await Contar($"SELECT COUNT(*) FROM AfIndicadorMes WHERE IndicadorId={mpm} AND Meta=100")==2,"Los meses registrados conservan la meta de su momento");
  var xls=await A.GetAsync(r+"/Excel?anio=2025");Check((await xls.Content.ReadAsByteArrayAsync()) is [0x50,0x4B,..],"Exportación a Excel");
  var pdf=await A.GetAsync(r+"/Informe?anio=2025&mes=2&pdf=1");var bytes=await pdf.Content.ReadAsByteArrayAsync();Check(bytes is [0x25,0x50,0x44,0x46,..],"Informe en PDF");var salida=Environment.GetEnvironmentVariable("IND_PDF");if(salida!=null)await File.WriteAllBytesAsync(salida,bytes);
  await IndicadoresCalidad();
  await FormatosSistemas();
 }
 /// <summary>El mismo recorrido con los indicadores de Calidad: tasas, metas en cero, lista de verificación y separación de áreas.</summary>
 private async Task IndicadoresCalidad()
 {
  const string r="/Calidad/Tablero",dp="/TalentoHumano/DireccionProyectos";var rol=await Db.Usuarios.Where(u=>u.idCliente==Usr).Select(u=>u.idRol).SingleAsync();
  await Db.Database.ExecuteSqlAsync($"DELETE NavPermisos WHERE RolId={rol} AND ModuloId=(SELECT Id FROM NavModulos WHERE Codigo='cal.tablero')");
  Check((await A.GetAsync(r)).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"Calidad: el permiso de Sistemas no abre su tablero");
  await Db.Database.ExecuteSqlAsync($"INSERT NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT {rol},Id,1,1,1,0,0,0,1,1 FROM NavModulos WHERE Codigo='cal.tablero'");
  async Task<string> Ver(string ruta)=>WebUtility.HtmlDecode(await Get(ruta));
  var inicio=await Ver(r+"?anio=2025&mes=6");Check(inicio.Contains("SST-FOR-18")&&inicio.Contains("Prevalencia de la enfermedad laboral")&&!inicio.Contains("Mantenimiento preventivo mensual")&&inicio.Contains("indicadores-sistemas.css"),"Calidad: el tablero trae solo sus indicadores");
  Check(!(await Ver("/ActivoFijo/Indicadores?anio=2025&mes=6")).Contains("Prevalencia de la enfermedad laboral"),"Sistemas no ve los de Calidad");
  // Orden del catálogo: EST, PTA, CAP, CDS, ATM, PEL, IEL, SAT, FAT, ACM, INV, INS, SIM, MED.
  async Task<Dictionary<string,string>> Mes(int mes,bool lista,string prevalencia="0",string? analisis=null)
  {
   var html=await Get(r+$"/Mes?anio=2025&mes={mes}");var d=new Dictionary<string,string>{["Anio"]="2025",["Mes"]=mes.ToString()};var datos=new[]{"","20/21","4/4","9/10","0/0",prevalencia+"/100","0/100","4/100","2/100","1/1","2/2","9/9","0/0","10/10"};
   for(var k=0;k<14;k++){d[$"Filas[{k}].IndicadorId"]=Input(html,$"Filas\\[{k}\\].IndicadorId");d[$"Filas[{k}].Version"]=Input(html,$"Filas\\[{k}\\].Version");if(k>0){var x=datos[k].Split('/');d[$"Filas[{k}].Numerador"]=x[0];d[$"Filas[{k}].Denominador"]=x[1];}}
   d["Filas[0].PorItems"]="true";if(lista)d["Filas[0].Items"]=(await Contar("SELECT t.Id FROM AfIndicadorItem t JOIN AfIndicador i ON i.Id=t.IndicadorId WHERE i.Codigo='EST' AND t.Orden=1")).ToString();
   if(analisis!=null)foreach(var k in new[]{0,5,7,8})d[$"Filas[{k}].Analisis"]=analisis;return d;
  }
  await Redirect(await Post(r+"/Mes",await Mes(5,false),origen:r),"Calidad: guardar mayo");
  Check(await Contar("SELECT COUNT(*) FROM AfIndicadorMes m JOIN AfIndicador i ON i.Id=m.IndicadorId WHERE i.Area='Calidad' AND m.Anio=2025 AND m.Mes=5")==13,"Calidad: la estructura solo se pide en junio y diciembre");
  var mayo=await Ver(r+"?anio=2025&mes=5");Check(mayo.Contains("2 por 100")&&mayo.Contains("4 por 100")&&mayo.Contains("95,2 %"),"Calidad: tasas y porcentajes");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="5"},origen:r);Check((await Ver(r+"?anio=2025&mes=5")).Contains("por qué no se cumplió la meta: SAT, FAT"),"Calidad: exige explicar solo lo que no cumple");
  await Redirect(await Post(r+"/Mes",await Mes(6,false,"1"),origen:r),"Calidad: guardar junio");Check(await Contar("SELECT CONVERT(int,dbo.fn_Af_Indicador(m.Numerador,m.Denominador,i.Unidad)) FROM AfIndicadorMes m JOIN AfIndicador i ON i.Id=m.IndicadorId WHERE i.Codigo='PEL' AND m.Anio=2025 AND m.Mes=6")==1000,"Calidad: un caso entre 100 es 1.000 por 100.000");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="6"},origen:r);Check((await Ver(r+"?anio=2025&mes=6")).Contains("Faltan indicadores por registrar en este mes: EST"),"Calidad: en junio la estructura es obligatoria");
  await Redirect(await Post(r+"/Mes",await Mes(6,true,"1","Se investigó cada caso y quedó plan de intervención."),origen:r),"Calidad: completar junio");
  Check(await Contar("SELECT COUNT(*) FROM AfIndicadorMes m JOIN AfIndicador i ON i.Id=m.IndicadorId WHERE i.Codigo='EST' AND m.Anio=2025 AND m.Numerador=0.2 AND m.Denominador=11 AND m.Items IS NOT NULL")==1,"Calidad: la lista de verificación promedia los componentes");
  var pel=await Contar("SELECT Id FROM AfIndicador WHERE Codigo='PEL'");var est=await Contar("SELECT Id FROM AfIndicador WHERE Codigo='EST'");
  Check((await Ver(r+$"/Detalle/{pel}?anio=2025&mes=6")).Contains("× 100.000")&&(await Ver(r+$"/Detalle/{est}?anio=2025&mes=6")).Contains("Lista de verificación de junio"),"Calidad: fórmula y lista en el detalle");
  var ficha=await Get(r+$"/Detalle/{pel}?anio=2025");await Redirect(await Post(r+"/Ficha",new(){["id"]=pel.ToString(),["version"]=Input(ficha,"version"),["anio"]="2025",["objetivo"]="Conocer los casos.",["meta"]="0",["responsable"]="Coordinación SST",["activo"]="true"},origen:r),"Calidad: una tasa admite meta cero");
  var mpm=await Contar("SELECT Id FROM AfIndicador WHERE Codigo='MPM'");var cruzado=await Mes(4,false);cruzado["Filas[1].IndicadorId"]=mpm.ToString();Check(WebUtility.HtmlDecode(await (await Post(r+"/Mes",cruzado,origen:r)).Content.ReadAsStringAsync()).Contains("no corresponde a este tablero"),"Calidad: no registra indicadores de Sistemas");
  var director=await Db.Roles.Where(x=>x.nombre=="Director de Proyecto").Select(x=>x.idRol).SingleAsync();var rolB=await Db.Usuarios.Where(u=>u.idCliente==UsrB).Select(u=>u.idRol).SingleAsync();var titular=await Contar($"SELECT ISNULL((SELECT idCliente FROM Usuarios WHERE idRol={director}),0)");
  await Db.Database.ExecuteSqlAsync($"UPDATE Usuarios SET idRol=(SELECT idRol FROM Roles WHERE nombre='Talento Humano') WHERE idCliente={titular};UPDATE Usuarios SET idRol={director} WHERE idCliente={UsrB}");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="6",["nota"]="Entrega de Calidad"},origen:r);Check((await Ver(r+"?anio=2025&mes=6")).Contains("En espera de Dirección de Proyectos"),"Calidad: presentar junio");
  B=Cliente();await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Inicio de sesión de quien recibe");async Task<string> Bd(string ruta)=>WebUtility.HtmlDecode(await (await B.GetAsync(ruta)).Content.ReadAsStringAsync());
  var bandeja=await Bd(dp);Check(bandeja.Contains("Entrega de Calidad")&&bandeja.Contains("Indicadores de Calidad · Junio de 2025")&&bandeja.Contains("origen=Calidad"),"Calidad: llega a Dirección de Proyectos con aviso");
  Check((await Bd(dp+"?anio=2025&mes=6")).Length==0,"Calidad: su reporte no se confunde con el de Sistemas");
  var reporte=await Bd(dp+"?anio=2025&mes=6&origen=Calidad");Check(reporte.Contains("Indicadores de Calidad")&&reporte.Contains("plan de intervención")&&!reporte.Contains("Mantenimiento preventivo mensual"),"Calidad: el Director abre el reporte");
  foreach(var x in new[]{"Presentacion","Informe"})Check((await Bd(dp+$"/{x}?anio=2025&mes=6&origen=Calidad")).Contains("Prevalencia de la enfermedad laboral"),"Calidad en Dirección de Proyectos: "+x);
  await Post(dp+"/Devolver",new(){["anio"]="2025",["mes"]="6",["origen"]="Calidad",["nota"]="Revisar los días cargados."},B,dp+"?anio=2025&mes=6&origen=Calidad");Check((await Ver(r)).Contains("Indicadores devueltos · Junio de 2025"),"Calidad: quien presentó recibe el aviso de devolución");
  await Post(r+"/Presentar",new(){["anio"]="2025",["mes"]="6"},origen:r);await Post(dp+"/Recibir",new(){["anio"]="2025",["mes"]="6",["origen"]="Calidad"},B,dp+"?anio=2025&mes=6&origen=Calidad");Check((await Ver(r+"?anio=2025&mes=6")).Contains("✓ Recibido por"),"Calidad: el Director recibe");
  Check((await (await A.GetAsync(r+"/Excel?anio=2025")).Content.ReadAsByteArrayAsync()) is [0x50,0x4B,..],"Calidad: Excel");var pdf=await (await A.GetAsync(r+"/Informe?anio=2025&mes=6&pdf=1")).Content.ReadAsByteArrayAsync();Check(pdf is [0x25,0x50,0x44,0x46,..],"Calidad: informe en PDF");var salida=Environment.GetEnvironmentVariable("IND_PDF");if(salida!=null)await File.WriteAllBytesAsync(salida+".cal.pdf",pdf);
  await Db.Database.ExecuteSqlAsync($"UPDATE Usuarios SET idRol={rolB} WHERE idCliente={UsrB};UPDATE Usuarios SET idRol={director} WHERE idCliente={titular}");
 }
 private async Task FormatosSistemas()
 {
  var lista=await Get("/TalentoHumano/Formatos/Sistemas");foreach(var f in FormatosInstitucionalesTh.Todos.Where(f=>f.Modulo.StartsWith("af.sistemas")))
  {
   if(f.DeCompras)continue;Check(lista.Contains(f.Nombre),"Listado de Sistemas: "+f.Nombre);if(f.Hoja!=null)continue; // Las hojas iguales al original se prueban en Talento Humano, --hojas.
   var ruta="/TalentoHumano/GestionIntegral/Nueva?proceso="+f.Proceso.Codigo;var html=await Get(ruta);foreach(var c in f.Campos)if(!html.Contains($"name=\"Datos[{c.Clave}]\""))throw new Exception("Falta el campo "+f.Id+"/"+c.Clave);
   var d=new Dictionary<string,string>{["Id"]="0",["Proceso"]=f.Proceso.Codigo,["Titulo"]=f.Nombre+" "+Tag,["Descripcion"]="Verificación del formato",["Responsable"]="Sistemas",["Fecha"]="2026-12-01",["Limite"]="2026-12-15"};
   foreach(var c in f.Campos)d[$"Datos[{c.Clave}]"]=f.Iniciales.GetValueOrDefault(c.Clave)??(c.Columnas.Length>0?string.Join(" | ",c.Columnas.Select((_,i)=>"dato"+i))+"\n":c.Tipo=="date"?"2026-12-02":c.Tipo=="number"?"10":c.Tipo=="checkbox"?"true":c.Tipo.StartsWith("select:")?c.Tipo[7..].Split('|')[0]:"Texto");
   var g=await Post("/TalentoHumano/GestionIntegral/Nueva",d,origen:ruta);await Redirect(g,"Diligenciar "+f.Id);var detalle=await Get(g.Headers.Location!.ToString());Check(detalle.Contains(f.Campos[0].Nombre),"Detalle "+f.Id);
   var id=g.Headers.Location!.ToString().Split('/').Last();Check((await Get($"/TalentoHumano/Formatos/Imprimir?id={f.Id}&registro={id}")).Contains(f.Codigo)&&(await Get("/TalentoHumano/Formatos/Imprimir?id="+f.Id)).Contains("Formato en blanco"),"Impresión "+f.Id);
  }
  Check((await Get("/ActivoFijo/Mantenimientos")).Contains("Formatos/Sistemas?modulo=af.sistemas.mantenimientos"),"Botón Formatos en Mantenimientos");
  var filtrada=await Get("/TalentoHumano/Formatos/Sistemas?modulo=af.sistemas.mantenimientos");Check(filtrada.Contains("Reporte de mantenimiento de UPS")&&!filtrada.Contains("Orden de compra"),"El botón muestra solo los de esa pantalla");
  Check((await A.GetAsync("/TalentoHumano/Formatos/Original?id=videos-cctv")).StatusCode==HttpStatusCode.OK&&(await A.GetAsync("/TalentoHumano/Formatos/Original?id=acta-usuario")).StatusCode==HttpStatusCode.NotFound,"Solo se entregan originales en blanco");
  Check((await A.GetAsync("/TalentoHumano/GestionIntegral/Nueva?proceso=fmt-acta-descargos")).StatusCode!=HttpStatusCode.OK,"Sistemas no abre formatos disciplinarios");
 }
}
