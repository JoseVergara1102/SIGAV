using Sigav.Areas.Calidad.Models;
using Sigav.Services.Calidad;
public static class CatalogoIntegralCalidad
{
 public static void Validar()
 {
  void Check(bool b,string s){if(!b)throw new Exception(s);Console.WriteLine("OK: "+s);}
  var temas=DocumentacionCalidad.Temas();Check(temas.Count==30&&temas.Select(t=>t.Id).Distinct().Count()==30,"30 guías completas sin duplicados");
  foreach(var (id,m) in CatalogoCalidad.Modulos){var t=temas.Single(x=>x.Id==id);Check(t.Campos.SequenceEqual(FichasCalidad.Campos[id])&&t.Modulo=="cal."+id,"Campos y módulo documentados: "+m.Nombre);}
  Check(temas.All(t=>new[]{t.Objetivo,t.Responsable,t.Preparacion,t.Estados,t.Evidencias,t.Verificacion,t.Errores,t.Ejemplo,t.Alcance}.All(s=>!string.IsNullOrWhiteSpace(s))&&t.Pasos.Length>=4&&t.Funciones.Length>0),"Secciones operativas completas");
  Check(DocumentacionCalidad.Consultar("AUDITORIA").Temas.Select(t=>t.Id).SequenceEqual(DocumentacionCalidad.Consultar("auditoría").Temas.Select(t=>t.Id)),"Búsqueda normalizada");
  Check(DocumentacionCalidad.Consultar("zzzinexistente").Temas.Count==0,"Búsqueda vacía válida");
  foreach(var t in temas)Check(DocumentacionCalidad.Consultar(tema:t.Id).Temas.Single().Id==t.Id,"Selección individual: "+t.Id);
  foreach(var id in new[]{"hallazgos","cambios","continuidad","direccion"}){var r=new CalRegistro{Tipo=id};Check(FichaCalidadService.ImpedimentoCierre(r)!=null,"Cierre con resultado obligatorio: "+id);}
  var continuidad=new CalRegistro{Tipo="continuidad",DatosJson="{\"fechaPrueba\":\"2099-01-01\",\"resultado\":\"Una prueba futura\"}"};Check(FichaCalidadService.ImpedimentoCierre(continuidad)!=null,"Prueba de continuidad futura no permite cierre");
  Check(IntegracionCalidadService.Fuentes.All(f=>f.Codigo is not "sst" and not "disciplinarios"),"Fuentes administrativas separadas de expedientes sensibles");
  Console.WriteLine("RESULTADO: catálogo, búsqueda, documentación y reglas de cierre aprobados.");
 }
}
