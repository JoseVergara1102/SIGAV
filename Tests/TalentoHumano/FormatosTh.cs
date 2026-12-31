using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Sigav.Services.TalentoHumano;
using Sigav.Areas.TalentoHumano.Controllers;
public static class FormatosTh
{
 public static void Validar(string root)
 {
  void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK: "+msg);}
  void Rechaza(Action a,string msg){try{a();}catch(ReglaThException){Check(true,msg);return;}throw new Exception("Se aceptó: "+msg);}
  Dictionary<string,string> Datos(FormatoInstitucionalTh f)=>f.Campos.ToDictionary(c=>c.Clave,c=>c.Tipo switch{"date"=>"2027-01-02","datetime-local"=>"2027-01-02T08:00","month"=>"2027-01","time"=>"08:00","number"=>"10","checkbox"=>"true",_=>c.Columnas.Length>0?string.Join(" | ",c.Columnas.Select((_,i)=>"dato"+i)):c.Tipo.StartsWith("select:")?c.Tipo[7..].Split('|')[0]:"Dato revisado"});
  var formatos=FormatosInstitucionalesTh.Todos;
  var manifest=JsonSerializer.Deserialize<Dictionary<string,FormatosController.OriginalFormatoTh>>(File.ReadAllText(Path.Combine(root,"Content","FormatosTH","manifest.json")))!;
  Check(formatos.Length==105&&manifest.Count==40&&manifest.Keys.All(k=>formatos.Any(f=>f.Id==k)),"105 formatos digitales y 40 plantillas originales en blanco");
  Check(formatos.Select(f=>f.Id).Distinct().Count()==formatos.Length&&formatos.All(f=>f.Proceso.Codigo.Length<=40&&f.Campos.Select(c=>c.Clave).Distinct().Count()==f.Campos.Length),"Identificadores distintos pese a códigos documentales repetidos");
  foreach(var f in formatos){if(manifest.TryGetValue(f.Id,out var original)){var path=Path.Combine(root,"Content","FormatosTH",original.Archivo);var bytes=File.ReadAllBytes(path);
   Check(bytes.LongLength==original.Longitud&&Convert.ToHexString(SHA256.HashData(bytes))==original.Sha256,"Integridad de original: "+f.Nombre);}
   Check(ProcesosTalentoIntegral.Obtener(f.Proceso.Codigo).Modulo==f.Modulo,"Permiso del proceso: "+f.Id);
   var datos=Datos(f);if(f.Id=="vacaciones")datos["regreso"]="2027-01-03";if(f.Campos.Any(c=>c.Clave=="inicio"&&c.Tipo=="datetime-local"))datos["fin"]="2027-01-02T09:00";
   Check(ProcesosTalentoIntegral.Validar(f.Proceso,datos).Count==f.Campos.Length,"Diligenciamiento válido: "+f.Id);
   var obligatorio=f.Campos.First(c=>c.Obligatorio);datos[obligatorio.Clave]="";Rechaza(()=>ProcesosTalentoIntegral.Validar(f.Proceso,datos),"Campos obligatorios: "+f.Id);
  }
  var vacaciones=FormatosInstitucionalesTh.Obtener("vacaciones");var d=Datos(vacaciones);d["inicio"]="2027-02-01";d["fin"]="2027-01-01";Rechaza(()=>ProcesosTalentoIntegral.Validar(vacaciones.Proceso,d),"Rechaza disfrute con fechas invertidas");d["inicio"]="2027-01-01";d["regreso"]=d["fin"];Rechaza(()=>ProcesosTalentoIntegral.Validar(vacaciones.Proceso,d),"Rechaza regreso anterior o igual al fin del disfrute");
  var evaluacion=FormatosInstitucionalesTh.Obtener("evaluacion-induccion");d=Datos(evaluacion);d["item-0"]="2";Rechaza(()=>ProcesosTalentoIntegral.Validar(evaluacion.Proceso,d),"La escala de inducción admite únicamente 1, 3 y 5");
  d=Datos(evaluacion);d["campo-inyectado"]="Administrador";Rechaza(()=>ProcesosTalentoIntegral.Validar(evaluacion.Proceso,d),"Rechaza campos ajenos al formato");
  d=Datos(evaluacion);d["evidencias"]=new string('x',2001);Rechaza(()=>ProcesosTalentoIntegral.Validar(evaluacion.Proceso,d),"Límite de longitud en los datos del formato");
  foreach(var x in new[]{"acta-usuario","usuario-sistemas","acta-equipos","hoja-vida-tic","orden-compra","servicio-computo","servicio-ups"})Check(x=="usuario-sistemas"||!manifest.ContainsKey(x),"No se entrega como plantilla un archivo diligenciado: "+x);
  var ip=FormatosInstitucionalesTh.Obtener("mapa-ip");d=Datos(ip);d["direcciones"]=ip.Iniciales["direcciones"];Check(ProcesosTalentoIntegral.Validar(ip.Proceso,d)["direcciones"].Split('\n').Length==254,"El mapa abre con las 254 direcciones del formato");
  d["direcciones"]="a | b | c | d | e";Rechaza(()=>ProcesosTalentoIntegral.Validar(ip.Proceso,d),"Una fila con columnas de más se rechaza");
  var pm=JsonSerializer.Deserialize<Dictionary<string,FormatosController.OriginalFormatoTh>>(File.ReadAllText(Path.Combine(root,"Content","ProcedimientosTH","manifest.json")))!;
  foreach(var p in ProcedimientosTh.Todos){var o=pm[p.Id];Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(root,"Content","ProcedimientosTH",o.Archivo))))==o.Sha256&&p.Formatos.All(x=>FormatosInstitucionalesTh.Obtener(x)!=null)&&ProcedimientosTh.Leer(root,p.Id).Result.Count(b=>b.t!="h")>3,"Procedimiento completo y enlazado: "+p.Id);}
  var archivo=manifest["competencia"].Archivo;using(var zip=ZipFile.OpenRead(Path.Combine(root,"Content","FormatosTH",archivo)))Check(archivo.EndsWith(".docx")&&zip.GetEntry("word/document.xml")!=null,"Competencias se entrega con la extensión DOCX correcta");
  Check(FormatosInstitucionalesTh.Obtener("ocupacional").Modulo=="th.sst"&&FormatosInstitucionalesTh.Obtener("ocupacional").Proceso.Reservado,"Remisión ocupacional conserva acceso SST restringido");
  Console.WriteLine("RESULTADO: formatos, integridad, permisos declarados y reglas de diligenciamiento verificados.");
 }
}
