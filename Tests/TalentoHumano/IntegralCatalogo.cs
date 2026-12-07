using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
public static class IntegralCatalogoTh
{
 public static void Validar()
 {
  void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);Console.WriteLine("OK: "+mensaje);}
  void Rechaza(Action accion,string mensaje){try{accion();throw new Exception("No se rechazó: "+mensaje);}catch(ReglaThException){Check(true,mensaje);}}
  var hoy=new DateOnly(2026,12,6);var r=new ThRequisitoPersonal{Activo=true,CargoId=2,DependenciaId=3,Profesion="Enfermería",RequiereVencimiento=true,DiasAlerta=30};
  var e=new ThEmpleado{Id=8,CargoId=2,DependenciaId=3};var perfil=new ThPerfilColaborador{Profesion="enfermería"};
  Check(TalentoIntegralService.Aplica(r,e,perfil),"Requisitos combinan cargo, servicio y profesión sin distinguir mayúsculas");
  Check(!TalentoIntegralService.Aplica(r,new(){CargoId=2,DependenciaId=4},perfil),"Otro servicio no recibe el requisito");
  Check(TalentoIntegralService.EstadoCumplimiento(r,null,hoy)=="Faltante","Sin evidencia no hay cumplimiento ficticio");
  var v=new ThVerificacionPersonal{Conforme=true,Verificada=hoy,Vencimiento=hoy.AddDays(60)};
  Check(TalentoIntegralService.EstadoCumplimiento(r,v,hoy)=="Cumple","Vigencia futura verificada");v.Vencimiento=hoy.AddDays(20);
  Check(TalentoIntegralService.EstadoCumplimiento(r,v,hoy)=="Por vencer","Alerta dentro de la ventana configurada");v.Vencimiento=hoy.AddDays(-1);
  Check(TalentoIntegralService.EstadoCumplimiento(r,v,hoy)=="Vencido","Vigencia expirada");v.Vencimiento=hoy.AddDays(60);v.DocumentoId=9;v.Documento=new(){Estado=EstadoDocumento.Rechazado};
  Check(TalentoIntegralService.EstadoCumplimiento(r,v,hoy)=="No cumple","Un soporte rechazado invalida la conformidad");
  Check(ProcesosTalentoIntegral.Todos.Select(p=>p.Codigo).Distinct().Count()==9,"Nueve procesos con formularios y permisos propios");
  Check(ProcesosTalentoIntegral.Obtener("sst").Reservado&&ProcesosTalentoIntegral.Obtener("disciplinarios").Reservado,"SST y disciplinarios definidos como restringidos");
  var nomina=ProcesosTalentoIntegral.Obtener("nomina");var datos=new Dictionary<string,string>{{"periodo","2027-01"},{"concepto","Horas adicionales"},{"cantidad","4.50"},{"valor","20000.00"},{"soporte","Autorización institucional"}};
  Check(ProcesosTalentoIntegral.Validar(nomina,datos).Count==5,"Novedad de nómina conserva concepto, período, cantidad y referencia");datos["valor"]="-1";Rechaza(()=>ProcesosTalentoIntegral.Validar(nomina,datos),"No se aceptan importes negativos");datos["valor"]="10";datos["rol"]="Administrador";Rechaza(()=>ProcesosTalentoIntegral.Validar(nomina,datos),"No se aceptan campos ajenos al formulario");
  ProcesosTalentoIntegral.ValidarTransicion(EstadoGestionTh.Programado,EstadoGestionTh.EnCurso,false,true,true);
  Rechaza(()=>ProcesosTalentoIntegral.ValidarTransicion(EstadoGestionTh.EnRevision,EstadoGestionTh.Aprobado,true,true,true),"El creador no aprueba su propio expediente");
  Rechaza(()=>ProcesosTalentoIntegral.ValidarTransicion(EstadoGestionTh.EnRevision,EstadoGestionTh.Aprobado,false,false,true),"La aprobación requiere evidencia");
  Rechaza(()=>ProcesosTalentoIntegral.ValidarTransicion(EstadoGestionTh.Aprobado,EstadoGestionTh.Finalizado,true,false,false),"No se cierra retiro con paz y salvo incompleto");
  Rechaza(()=>ProcesosTalentoIntegral.ValidarTransicion(EstadoGestionTh.Finalizado,EstadoGestionTh.EnCurso,true,false,true),"Un expediente cerrado no se reabre por cambio de estado");
  Check(!AuditoriaTalentoIntegral.Permitir(new ThGestionIntegral(),"Descripcion")&&!AuditoriaTalentoIntegral.Permitir(new ThSeguimientoIntegral(),"Nota")&&!AuditoriaTalentoIntegral.Permitir(new ThPerfilColaborador(),"ContactoEmergencia"),"El log general excluye contenidos sensibles y datos personales ampliados");
  using var db=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer("Server=localhost;Database=SinConexion;Integrated Security=True").Options);
  var sql=InicializadorTalentoIntegral.Generar(db);
  Check(InicializadorTalentoIntegral.Tipos.All(t=>sql.Contains("CREATE TABLE ["+t.Name+"]")&&sql.Contains("usp_"+t.Name+"_Insertar")),"Siete tablas nuevas y sus procedimientos de persistencia");
  Check(!sql.Contains("CREATE TABLE [ThEmpleado]")&&!sql.Contains("DROP TABLE")&&!sql.Contains("ALTER TABLE [ThEmpleado]"),"La instalación no duplica ni sustituye el maestro de colaboradores");
  Check(db.Model.FindEntityType(typeof(ThPerfilColaborador))!.GetIndexes().Any(i=>i.IsUnique&&i.Properties.Single().Name=="EmpleadoId"),"Un perfil ampliado por colaborador");
  Check(GuiaInstitucional.Describir(new(){Codigo="th.portal",Nombre="Portal"}).Pasos.Length>0,"Guía específica del portal disponible");
  Check(Sigav.Areas.Calidad.Models.CatalogoCalidad.Modulos.All(c=>GuiaInstitucional.Describir(new(){Codigo="cal."+c.Key,Area="Calidad",Nombre=c.Value.Nombre}).Objetivo==c.Value.Descripcion),"La guía de Calidad reutiliza la descripción real de cada proceso");
  Check(GuiaInstitucional.Describir(new(){Codigo="af.sistemas.mantenimientos",Area="ActivoFijo",Nombre="Mantenimiento"}).Pasos.Any(p=>p.Contains("mantenimiento",StringComparison.OrdinalIgnoreCase)||p.Contains("orden",StringComparison.OrdinalIgnoreCase)),"La guía de Activo Fijo reutiliza los pasos de su manual");
  Console.WriteLine("RESULTADO: reglas de Talento Humano integral verificadas sin SQL Server.");
 }
}
