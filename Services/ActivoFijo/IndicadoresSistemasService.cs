using System.Data;
using System.Globalization;
using System.Text.Json;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;

/// <summary>Tableros de Sistemas (GC-FOR-13) y de Calidad (SST-FOR-18). Lee y escribe solo por procedimientos almacenados.</summary>
public class IndicadoresSistemasService(ProcesosSp sp)
{
 private static string? S(DataRow f,string c)=>f[c] is DBNull?null:Convert.ToString(f[c]);
 private static int I(DataRow f,string c)=>Convert.ToInt32(f[c]);
 private static DateOnly? D(DataRow f,string c)=>f[c] is DateTime d?DateOnly.FromDateTime(d):null;
 private static string V(DataRow f)=>f["Version"] is byte[] b?Convert.ToBase64String(b):"";
 private static DateTimeOffset? T(DataRow f,string c)=>f[c] is DateTimeOffset d?d:null;
 public async Task<TableroIndicadoresVista> Leer(int anio,int? mes=null,bool soloEnviados=false,string area=TableroIndicadoresVista.Sistemas)
 {
  var ds=await sp.Ejecutar("usp_Af_Indicadores",ProcesosSp.P("@Anio",SqlDbType.Int,anio),ProcesosSp.P("@SoloEnviados",SqlDbType.Bit,soloEnviados),ProcesosSp.P("@Area",SqlDbType.NVarChar,area,20));
  var x=new TableroIndicadoresVista{Area=area,Anio=anio,SoloLectura=soloEnviados};
  foreach(DataRow f in ds.Tables[0].Rows)x.Todos.Add(new(){Id=I(f,"Id"),Codigo=S(f,"Codigo")!,Nombre=S(f,"Nombre")!,Objetivo=S(f,"Objetivo")!,Numerador=S(f,"Numerador")!,Denominador=S(f,"Denominador")!,Unidad=S(f,"Unidad")!,Meta=(decimal)f["Meta"],MenorEsMejor=(bool)f["MenorEsMejor"],Dominio=S(f,"Dominio")!,Responsable=S(f,"Responsable")!,Interpretacion=S(f,"Interpretacion"),Fuente=S(f,"Fuente"),Interesados=S(f,"Interesados"),PorEquipos=(bool)f["PorEquipos"],Semestral=(bool)f["Semestral"],Acumula=S(f,"Acumula")!,Activo=(bool)f["Activo"],Version=V(f)});
  foreach(DataRow f in ds.Tables[6].Rows)x.Todos.First(i=>i.Id==I(f,"IndicadorId")).Items.Add(new(I(f,"Id"),S(f,"Grupo")!,S(f,"Pregunta")!,(decimal)f["Peso"]));
  foreach(DataRow f in ds.Tables[1].Rows)x.Todos.First(i=>i.Id==I(f,"IndicadorId")).Periodos[I(f,"Periodo")]=new(){Periodo=I(f,"Periodo"),Numerador=(decimal)f["Numerador"],Denominador=(decimal)f["Denominador"],Resultado=f["Resultado"] as decimal?,Meta=(decimal)f["Meta"],Cumple=f["Cumple"] is DBNull?null:Convert.ToBoolean(f["Cumple"]),Analisis=S(f,"Analisis"),Equipos=S(f,"Equipos") is {} j?JsonSerializer.Deserialize<List<EquiposMes>>(j)??[]:[],Items=S(f,"Items") is {} k?JsonSerializer.Deserialize<List<int>>(k)??[]:[],Usuario=S(f,"Usuario"),Fecha=T(f,"Fecha"),Version=V(f)};
  foreach(DataRow f in ds.Tables[2].Rows)x.Acciones.Add(new(){Id=I(f,"Id"),IndicadorId=I(f,"IndicadorId"),Anio=I(f,"Anio"),Mes=I(f,"Mes"),Que=S(f,"Que"),Como=S(f,"Como"),Quien=S(f,"Quien"),Programada=D(f,"Programada"),Ejecutada=D(f,"Ejecutada"),Comentarios=S(f,"Comentarios"),Version=V(f)});
  foreach(DataRow f in ds.Tables[3].Rows)x.Presentaciones.Add(new(I(f,"Mes"),S(f,"Estado")!,S(f,"PresentadoPor"),T(f,"Presentado")!.Value,S(f,"Nota"),S(f,"RevisadoPor"),T(f,"Revisado"),S(f,"Observacion")));
  foreach(DataRow f in ds.Tables[4].Rows)x.Sugeridos[(S(f,"Codigo")!,I(f,"Mes"),S(f,"Dato")!,S(f,"Clase")??"")]=Convert.ToDecimal(f["Valor"]);
  foreach(DataRow f in ds.Tables[5].Rows)x.Anios.Add(I(f,"Anio"));if(!x.Anios.Contains(anio))x.Anios.Add(anio);x.Anios.Sort((a,b)=>b.CompareTo(a));
  // Se abre en el mes pedido; si no, en el último con datos y, si no hay, en el mes en curso.
  var hoy=ActivoFijoService.Hoy;x.Mes=mes??x.Todos.SelectMany(i=>i.Periodos.Keys).Where(p=>p<=12).DefaultIfEmpty(anio==hoy.Year?hoy.Month:anio>hoy.Year?1:12).Max();
  return x;
 }
 private static EntregaIndicadores Entrega(DataRow f)=>new(I(f,"Id"),S(f,"Area")!,I(f,"Anio"),I(f,"Mes"),S(f,"Estado")!,S(f,"PresentadoPor"),T(f,"Presentado")!.Value,S(f,"Nota"),S(f,"Observacion"),I(f,"Cumplen"),I(f,"Medidos"));
 public async Task<List<EntregaIndicadores>> Entregas()=>(await sp.Ejecutar("usp_Af_IndicadorEntregas")).Tables[0].Rows.Cast<DataRow>().Select(Entrega).ToList();
 /// <summary>Reportes por revisar de quien recibe y reportes devueltos de quien los presentó.</summary>
 public async Task<List<EntregaIndicadores>> Avisos()=>(await sp.Ejecutar("usp_Af_IndicadorEntregas",ProcesosSp.P("@Avisos",SqlDbType.Bit,true))).Tables[0].Rows.Cast<DataRow>().Select(Entrega).ToList();
 // Acepta coma o punto decimal, como lo escriba el equipo.
 private static decimal? Numero(string? v)
 {
  if(string.IsNullOrWhiteSpace(v))return null;v=v.Trim().Replace(',','.');
  return decimal.TryParse(v,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var n)&&Math.Abs(n)<1_000_000_000?n:throw new ReglaThException("Escribe las cantidades solo con números.");
 }
 public Task GuardarMes(MesIndicadoresEntrada x,string area=TableroIndicadoresVista.Sistemas)
 {
  var filas=x.Filas.Select(f=>new
  {
   f.IndicadorId,Version=ProcesosSp.Version(f.Version) is {} v?"0x"+Convert.ToHexString(v):null,Numerador=Numero(f.Numerador),Denominador=Numero(f.Denominador),f.Analisis,
   Equipos=f.Equipos.Any(e=>e.Programados!=null||e.Realizados!=null||e.Correctivos!=null)||f.Equipos.Count>0&&!string.IsNullOrEmpty(f.Version)?f.Equipos:null,Items=f.PorItems&&(f.Items.Count>0||!string.IsNullOrEmpty(f.Version))?f.Items.Distinct().Order().ToList():null
  });
  return sp.Guardar("usp_Af_IndicadorMesGuardar",ProcesosSp.P("@Anio",SqlDbType.Int,x.Anio),ProcesosSp.P("@Mes",SqlDbType.Int,x.Mes),ProcesosSp.P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(filas),-1),ProcesosSp.P("@Area",SqlDbType.NVarChar,area,20));
 }
 public Task GuardarAccion(AccionIndicador a,bool retirar)=>sp.Guardar("usp_Af_IndicadorAccion",ProcesosSp.P("@Id",SqlDbType.Int,a.Id),ProcesosSp.P("@Version",SqlDbType.Binary,ProcesosSp.Version(a.Version),8),ProcesosSp.P("@Retirar",SqlDbType.Bit,retirar),ProcesosSp.P("@IndicadorId",SqlDbType.Int,a.IndicadorId),ProcesosSp.P("@Anio",SqlDbType.Int,a.Anio),ProcesosSp.P("@Mes",SqlDbType.Int,a.Mes),
  ProcesosSp.P("@Que",SqlDbType.NVarChar,a.Que,-1),ProcesosSp.P("@Como",SqlDbType.NVarChar,a.Como,-1),ProcesosSp.P("@Quien",SqlDbType.NVarChar,a.Quien,-1),ProcesosSp.P("@Programada",SqlDbType.Date,a.Programada),ProcesosSp.P("@Ejecutada",SqlDbType.Date,a.Ejecutada),ProcesosSp.P("@Comentarios",SqlDbType.NVarChar,a.Comentarios,-1));
 public Task GuardarFicha(IndicadorSistemas i,decimal? meta)=>sp.Guardar("usp_Af_IndicadorFicha",ProcesosSp.P("@Id",SqlDbType.Int,i.Id),ProcesosSp.P("@Version",SqlDbType.Binary,ProcesosSp.Version(i.Version),8),ProcesosSp.P("@Objetivo",SqlDbType.NVarChar,i.Objetivo,-1),ProcesosSp.P("@Meta",SqlDbType.Decimal,meta),ProcesosSp.P("@Responsable",SqlDbType.NVarChar,i.Responsable,-1),ProcesosSp.P("@Interpretacion",SqlDbType.NVarChar,i.Interpretacion,-1),ProcesosSp.P("@Fuente",SqlDbType.NVarChar,i.Fuente,-1),ProcesosSp.P("@Interesados",SqlDbType.NVarChar,i.Interesados,-1),ProcesosSp.P("@Activo",SqlDbType.Bit,i.Activo));
 public static decimal? LeerNumero(string? v)=>Numero(v);
 public Task Presentar(string accion,int anio,int mes,string? nota,string area=TableroIndicadoresVista.Sistemas)=>sp.Guardar("usp_Af_IndicadorPresentar",ProcesosSp.P("@Accion",SqlDbType.NVarChar,accion,12),ProcesosSp.P("@Anio",SqlDbType.Int,anio),ProcesosSp.P("@Mes",SqlDbType.Int,mes),ProcesosSp.P("@Nota",SqlDbType.NVarChar,nota is {Length:>600}?throw new ReglaThException("La nota admite hasta 600 caracteres."):nota,600),ProcesosSp.P("@Area",SqlDbType.NVarChar,area,20));
}
