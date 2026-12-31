using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 private const string Borrar="/TalentoHumano/Administracion/Eliminar";
 private static Dictionary<string,string> FormularioParametros(Sigav.Areas.Tickets.Models.SistemaParametros p,string valor)=>new(){["Version"]=Convert.ToBase64String(p.Version),["SesionMinutos"]=p.SesionMinutos.ToString(),["MaxArchivoMb"]=p.MaxArchivoMb.ToString(),["MaxAdjuntosTicket"]=p.MaxAdjuntosTicket.ToString(),["ReaperturaDias"]=p.ReaperturaDias.ToString(),["RecibirTickets"]=p.RecibirTickets.ToString(),["NombreMesa"]=p.NombreMesa,["CorreoSoporte"]=p.CorreoSoporte??"",["MensajePortal"]=p.MensajePortal,["ResultadosBusqueda"]=p.ResultadosBusqueda.ToString(),["UmbralSelectorBusqueda"]=p.UmbralSelectorBusqueda.ToString(),["LongitudMinimaClave"]=p.LongitudMinimaClave.ToString(),["HorizontePreventivosDias"]=p.HorizontePreventivosDias.ToString(),["GenerarUsuariosColaboradores"]=p.GenerarUsuariosColaboradores.ToString(),["GenerarUsuariosMasivo"]=p.GenerarUsuariosMasivo.ToString(),["ManejaNominaContratos"]=p.ManejaNominaContratos,["DiasContratosPorVencer"]=p.DiasContratosPorVencer.ToString(),["DiasContratosInicio"]=p.DiasContratosInicio.ToString(),["DiasAvisoLicencias"]=p.DiasAvisoLicencias.ToString(),["DiasVencimientosActivos"]=p.DiasVencimientosActivos.ToString(),["SemanasCicloTurnos"]=p.SemanasCicloTurnos.ToString(),["AusenciasBajanMeta"]=p.AusenciasBajanMeta,["AdministradorElimina"]=valor};
 /// <summary>«Puede eliminar el rol Administrador»: pantalla de configuración, botones y rechazo del servidor.</summary>
 private async Task ParametroGeneral()
 {
  Dictionary<string,string> Formulario(string valor)=>FormularioParametros(Db.ParametrosSistema.AsNoTracking().Single(),valor);
  Task<string> Valor()=>Db.ParametrosSistema.AsNoTracking().Select(p=>p.AdministradorElimina).SingleAsync();
  var confirmacion=Input(await AdminHtml(Borrar+"?tipo=ThEmpleado&id="+EmpA),"huella");
  Check((await AdminHtml("/Configuracion/Parametros")).Contains("Puede eliminar el rol Administrador"),"El parámetro aparece en Parámetros generales");
  await Redirigir(await Post(Admin,"/Configuracion/Parametros",Formulario("N")),"Guardar el parámetro en N");Check(await Valor()=="N","El parámetro queda en N");
  await Post(Admin,"/Configuracion/Parametros",Formulario("X"));Check(await Valor()=="N","Solo se admite S o N");
  Check(Denied(await Admin.GetAsync(Borrar+"?tipo=ThEmpleado&id="+EmpA)),"Con N no se abre la eliminación");
  Check(Denied(await Post(Admin,Borrar,new(){["tipo"]="ThEmpleado",["id"]=EmpA.ToString(),["huella"]=confirmacion,["confirmacion"]="ELIMINAR"}))&&await Db.ThEmpleados.AnyAsync(e=>e.Id==EmpA),"Con N el servidor rechaza la eliminación aunque se envíe el formulario");
  Check(Denied(await Post(Admin,"/TalentoHumano/Turnos/EliminarTipo",new(){["id"]="0"}))&&Denied(await Post(Admin,"/ActivoFijo/Administracion/Eliminar",new(){["tipo"]="AfCategoria",["id"]="0"}))&&Denied(await Post(Admin,"/Nomina/Eliminacion/Eliminar",new(){["entidad"]="NmPeriodo",["id"]="1"})),"Con N se rechaza también en turnos, Activo Fijo y Nómina");
  var paginas=new[]{"/TalentoHumano/Empleados","/TalentoHumano/Salarios","/TalentoHumano/Catalogos/Cargos","/TalentoHumano/Turnos/Tipos","/TalentoHumano/Ficha/Index/"+EmpA,"/TalentoHumano/Administracion","/ActivoFijo/Administracion","/Configuracion/Roles"};
  foreach(var pagina in paginas)Check(!(await AdminHtml(pagina)).Contains("/Eliminar"),"Con N no hay botón Eliminar en "+pagina);
  Check((await AdminHtml("/TalentoHumano/Empleados")).Contains("Administracion/Editar"),"Con N se conserva la edición");
  await Redirigir(await Post(Admin,"/Configuracion/Parametros",Formulario("S")),"Guardar el parámetro en S");
  foreach(var pagina in paginas)Check((await AdminHtml(pagina)).Contains("/Eliminar"),"Con S aparece el botón Eliminar en "+pagina);
 }
 /// <summary>Registros que antes no tenían eliminación administrativa.</summary>
 private async Task RegistrosIntegrales(int usuario)
 {
  Db.ChangeTracker.Clear();var ahora=RelojTh.Ahora;
  var perfil=new ThPerfilColaborador{EmpleadoId=EmpB,Profesion="Prueba",Actualizado=ahora};var paso=new ThTrayectoriaColaborador{EmpleadoId=EmpB,Titulo=Prefix+" formación",Inicio=Hoy,RegistradoPorId=usuario,Registrado=ahora};
  var salario=new ThSalario{EmpleadoId=EmpB,SalarioBase=2000000,VigenteDesde=Hoy,Origen="Manual",ActualizadoPorId=usuario,Actualizado=ahora};var cambio=new ThCambioSalario{EmpleadoId=EmpB,Nuevo=2000000,Motivo="Prueba",UsuarioId=usuario,Fecha=ahora};
  var requisito=new ThRequisitoPersonal{Codigo=Prefix,Nombre=Prefix+" requisito",Activo=false};
  var gestion=new ThGestionIntegral{Proceso="bienestar",EmpleadoId=EmpB,Titulo=Prefix+" gestión",Descripcion="Prueba",Responsable="Prueba",Fecha=Hoy,Limite=Hoy,RegistradoPorId=usuario,Registrado=ahora,Actualizado=ahora};
  var grupo=new ThGrupoTurno{Nombre=Prefix+" grupo",Orden=9999};var aviso=new ThComunicacion{Tipo="bienvenida",Asunto=Prefix+" aviso",Cuerpo="Prueba",Estado="Borrador",Creada=ahora,CreadaPorId=usuario};
  Db.AddRange(perfil,paso,salario,cambio,requisito,gestion,grupo,aviso);await Db.SaveChangesAsync();
  var tipo=new ThTipoTurno{GrupoId=grupo.Id,Codigo="Z"+Tag[..3].ToUpperInvariant(),Nombre=Prefix+" tipo",HoraInicio=new(7,0),HoraFin=new(15,0),Orden=999};Db.Add(tipo);
  var clave=Guid.NewGuid().ToString("N")+".pdf";Directory.CreateDirectory(PrivateRoot);await File.WriteAllBytesAsync(Path.Combine(PrivateRoot,clave),Pdf);
  var evidencia=new ThEvidenciaIntegral{GestionId=gestion.Id,NombreOriginal="evidencia.pdf",ClaveArchivo=clave,TipoContenido="application/pdf",Sha256=new string('A',64),Longitud=Pdf.Length,UsuarioId=usuario,Fecha=ahora};
  var verificacion=new ThVerificacionPersonal{EmpleadoId=EmpB,RequisitoId=requisito.Id,Verificada=Hoy,Referencia="Prueba",Conforme=true,VerificadoPorId=usuario,Registrado=ahora};
  var actuacion=new ThSeguimientoIntegral{GestionId=gestion.Id,Nota="Actuación de prueba",UsuarioId=usuario,Fecha=ahora};var destino=new ThComunicacionDestino{ComunicacionId=aviso.Id,EmpleadoId=EmpB,Destinatario="prueba@example.com"};
  Db.AddRange(evidencia,verificacion,actuacion,destino);await Db.SaveChangesAsync();
  var turno=new ThTurno{EmpleadoId=EmpB,TipoTurnoId=tipo.Id,Tipo=tipo.Nombre[..Math.Min(20,tipo.Nombre.Length)],Inicio=RelojTh.Inicio(Hoy).AddHours(7),Fin=RelojTh.Inicio(Hoy).AddHours(15)};Db.Add(turno);await Db.SaveChangesAsync();
  foreach(var pagina in new[]{"/TalentoHumano/Comunicaciones","/TalentoHumano/Comunicaciones/Detalle/"+aviso.Id,"/TalentoHumano/Salarios/Detalle/"+EmpB,"/TalentoHumano/GestionIntegral?proceso=bienestar","/TalentoHumano/GestionIntegral/Detalle/"+gestion.Id,"/TalentoHumano/Habilitacion/Requisitos","/TalentoHumano/Habilitacion/Verificar?empleadoId="+EmpB+"&requisitoId="+requisito.Id,"/TalentoHumano/Ficha/Index/"+EmpB,"/TalentoHumano/Turnos/Colaborador/"+EmpB})
   Check((await AdminHtml(pagina)).Contains(Borrar),"Botón Eliminar en "+pagina.Split('?')[0]);
  async Task Quitar(string entidad,object id,string contiene)
  {
   var vista=await AdminHtml(Borrar+"?tipo="+entidad+"&id="+id+"&volver=%2FTalentoHumano%2FEmpleados");Check(vista.Contains(contiene),"Vista previa de "+entidad+": "+contiene);
   var r=await Post(Admin,Borrar,new(){["tipo"]=entidad,["id"]=id.ToString()!,["huella"]=Input(vista,"huella"),["confirmacion"]="ELIMINAR",["volver"]=Input(vista,"volver")});
   Check(r.Headers.Location?.ToString()=="/TalentoHumano/Empleados"&&(await Html(await Admin.GetAsync("/TalentoHumano/Empleados"))).Contains("Registro eliminado"),"Elimina "+entidad+" y regresa al listado de origen");
  }
  await Quitar("ThPerfilColaborador",perfil.Id,"Perfiles ampliados");await Quitar("ThTrayectoriaColaborador",paso.Id,"Trayectoria");
  await Quitar("ThCambioSalario",cambio.Id,"Historial salarial");await Quitar("ThSalario",salario.Id,"Salarios vigentes");
  await Quitar("ThSeguimientoIntegral",actuacion.Id,"Actuaciones");await Quitar("ThGestionIntegral",gestion.Id,"Evidencias");Check(!File.Exists(Path.Combine(PrivateRoot,clave)),"La evidencia privada se retira con su gestión");
  await Quitar("ThRequisitoPersonal",requisito.Id,"Verificaciones");await Quitar("ThComunicacion",aviso.Id,"Destinatarios");
  await Quitar("ThGrupoTurno",grupo.Id,"Tipos de turno");Check(await Db.ThTurnos.AsNoTracking().AnyAsync(t=>t.Id==turno.Id&&t.TipoTurnoId==null)&&!await Db.Set<ThTipoTurno>().AnyAsync(t=>t.Id==tipo.Id),"El turno programado se conserva sin su tipo");
  await Quitar("ThTurno",turno.Id,"Turnos");
  var ocupado=await Admin.GetAsync(Borrar+"?tipo=ThCargo&id="+CargoId);Check(ocupado.StatusCode==HttpStatusCode.BadRequest&&(await Html(ocupado)).Contains("Cámbiales el cargo"),"Un cargo ocupado no arrastra a sus colaboradores");
  Check((await Admin.GetAsync("/TalentoHumano/Administracion/Editar?tipo=ThSalario&id=1")).StatusCode==HttpStatusCode.BadRequest,"Los registros de solo eliminación no abren el editor genérico");
  Check(Denied(await A.GetAsync(Borrar+"?tipo=ThTurno&id=1")),"Otro rol no elimina aunque el parámetro esté en S");
  Db.ChangeTracker.Clear();
 }
}
