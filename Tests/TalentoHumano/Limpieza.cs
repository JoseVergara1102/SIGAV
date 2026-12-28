using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh
{
 public async ValueTask DisposeAsync()
 {
  Db.ChangeTracker.Clear();
  await Db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={UsrA} OR UsuarioId={UsrB} OR UsuarioId IN(SELECT idCliente FROM dbo.Usuarios WHERE usuario={RevisorIntegral})");
  var activosPrueba=await Db.AfEquipos.Where(e=>e.Codigo=="THAF"+Tag).Select(e=>e.Id).ToListAsync();await Db.AfMovimientos.Where(m=>activosPrueba.Contains(m.EquipoId)).ExecuteDeleteAsync();await Db.AfEquipos.Where(e=>activosPrueba.Contains(e.Id)).ExecuteDeleteAsync();await Db.AfUbicaciones.Where(u=>u.Nombre==Prefix+" AF").ExecuteDeleteAsync();await Db.AfCategorias.Where(c=>c.Nombre==Prefix+" AF").ExecuteDeleteAsync();
  var ids=await Db.ThEmpleados.Where(e=>e.NumeroIdentificacion==DocA||e.NumeroIdentificacion==DocB).Select(e=>e.Id).ToListAsync();
  await Db.Database.ExecuteSqlInterpolatedAsync($"IF OBJECT_ID(N'dbo.ThCambioSalario',N'U') IS NOT NULL DELETE dbo.ThCambioSalario WHERE EmpleadoId IN(SELECT Id FROM dbo.ThEmpleado WHERE NumeroIdentificacion={DocA} OR NumeroIdentificacion={DocB}); IF OBJECT_ID(N'dbo.ThSalario',N'U') IS NOT NULL DELETE dbo.ThSalario WHERE EmpleadoId IN(SELECT Id FROM dbo.ThEmpleado WHERE NumeroIdentificacion={DocA} OR NumeroIdentificacion={DocB});");
  var gestiones=await Db.Set<Sigav.Areas.TalentoHumano.Models.ThGestionIntegral>().Where(g=>g.Titulo.StartsWith(Prefix)).Select(g=>g.Id).ToListAsync();
  var soportes=await Db.Set<Sigav.Areas.TalentoHumano.Models.ThEvidenciaIntegral>().AsNoTracking().Where(f=>gestiones.Contains(f.GestionId)).ToListAsync();
  using(var scope=App.Services.CreateScope()){var archivo=scope.ServiceProvider.GetRequiredService<ArchivoThService>();foreach(var f in soportes)archivo.Descartar(new(){ClaveArchivo=f.ClaveArchivo});}
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThSeguimientoIntegral>().Where(s=>gestiones.Contains(s.GestionId)).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThEvidenciaIntegral>().Where(s=>gestiones.Contains(s.GestionId)).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThGestionIntegral>().Where(g=>gestiones.Contains(g.Id)).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThPerfilColaborador>().Where(p=>ids.Contains(p.EmpleadoId)).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThTrayectoriaColaborador>().Where(p=>ids.Contains(p.EmpleadoId)).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThVerificacionPersonal>().Where(p=>ids.Contains(p.EmpleadoId)).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThRequisitoPersonal>().Where(p=>p.Codigo==Prefix).ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThComunicacionDestino>().Where(d=>d.Comunicacion.Asunto==Prefix+" aviso").ExecuteDeleteAsync();await Db.Set<Sigav.Areas.TalentoHumano.Models.ThComunicacion>().Where(c=>c.Asunto==Prefix+" aviso").ExecuteDeleteAsync();
  await Db.Set<Sigav.Areas.TalentoHumano.Models.ThTipoTurno>().Where(t=>t.Nombre==Prefix+" tipo").ExecuteDeleteAsync();await Db.Set<Sigav.Areas.TalentoHumano.Models.ThGrupoTurno>().Where(t=>t.Nombre==Prefix+" grupo").ExecuteDeleteAsync();
  await Db.CertificadoEnvios.Where(e=>ids.Contains(e.Certificado.EmpleadoId)).ExecuteDeleteAsync();await Db.ThCertificados.Where(c=>ids.Contains(c.EmpleadoId)).ExecuteDeleteAsync();
  await Db.ThAbonosPrestamo.Where(a=>ids.Contains(a.Prestamo.EmpleadoId)).ExecuteDeleteAsync();
  await Db.ThPrestamos.Where(p=>ids.Contains(p.EmpleadoId)).ExecuteDeleteAsync();
  await Db.ThVacaciones.Where(v=>ids.Contains(v.EmpleadoId)).ExecuteDeleteAsync();
  await Db.ThEmpleados.Where(e=>e.Nombres=="Masivo"+Tag).ExecuteDeleteAsync();
  await Db.Usuarios.Where(u=>u.usuario==Prefix+"bulk").ExecuteDeleteAsync();
  var evaluaciones=await Db.ThEvaluaciones.Where(e=>e.Titulo=="Clima "+Tag||e.Titulo=="Desempeño "+Tag).Select(e=>e.Id).ToListAsync();
  var rutas=await Db.ThRutas.Where(r=>r.Titulo=="Ruta "+Tag).Select(r=>r.Id).ToListAsync();var elecciones=await Db.ThElecciones.Where(e=>e.Titulo=="Elección "+Tag).Select(e=>e.Id).ToListAsync();
  var vacantes=await Db.ThVacantes.Where(v=>v.Titulo=="Vacante "+Tag).Select(v=>v.Id).ToListAsync();var candidatos=await Db.ThCandidatos.Where(c=>vacantes.Contains(c.VacanteId)).Select(c=>c.Id).ToListAsync();
  await Db.ThSolicitudes.Where(s=>ids.Contains(s.EmpleadoId)).ExecuteDeleteAsync();await Db.ThProgresos.Where(p=>rutas.Contains(p.Asignacion.RutaId)).ExecuteDeleteAsync();await Db.ThAsignacionesInduccion.Where(a=>rutas.Contains(a.RutaId)).ExecuteDeleteAsync();await Db.ThPasos.Where(p=>rutas.Contains(p.RutaId)).ExecuteDeleteAsync();await Db.ThRutas.Where(r=>rutas.Contains(r.Id)).ExecuteDeleteAsync();
  await Db.ThRespuestas.Where(r=>evaluaciones.Contains(r.Asignacion.EvaluacionId)).ExecuteDeleteAsync();await Db.ThAsignacionesEvaluacion.Where(a=>evaluaciones.Contains(a.EvaluacionId)).ExecuteDeleteAsync();await Db.ThPreguntas.Where(p=>evaluaciones.Contains(p.EvaluacionId)).ExecuteDeleteAsync();await Db.ThEvaluaciones.Where(e=>evaluaciones.Contains(e.Id)).ExecuteDeleteAsync();
  await Db.ThVotos.Where(v=>elecciones.Contains(v.EleccionId)).ExecuteDeleteAsync();await Db.ThPostulaciones.Where(p=>elecciones.Contains(p.EleccionId)).ExecuteDeleteAsync();await Db.ThElecciones.Where(e=>elecciones.Contains(e.Id)).ExecuteDeleteAsync();
  // Solo los tickets radicados por las cuentas temporales de esta prueba.
  var tickets=await Db.TkTickets.Where(t=>t.Solicitante.usuario==UserA||t.Solicitante.usuario==UserB).Select(t=>t.Id).ToListAsync();
  await Db.TkGestionesLaborales.Where(g=>tickets.Contains(g.TicketId)).ExecuteDeleteAsync();await Db.ThSolicitudes.Where(s=>s.TicketId!=null&&tickets.Contains(s.TicketId.Value)).ExecuteDeleteAsync();await Db.TkMensajes.Where(m=>tickets.Contains(m.TicketId)).ExecuteDeleteAsync();await Db.TkEventos.Where(e=>tickets.Contains(e.TicketId)).ExecuteDeleteAsync();await Db.TkTickets.Where(t=>tickets.Contains(t.Id)).ExecuteDeleteAsync();
  await Db.ThAusencias.Where(a=>ids.Contains(a.EmpleadoId)).ExecuteDeleteAsync();await Db.ThTurnos.Where(t=>ids.Contains(t.EmpleadoId)).ExecuteDeleteAsync();await Db.ThContratos.Where(c=>ids.Contains(c.EmpleadoId)).ExecuteDeleteAsync();await Db.ThVencimientos.Where(v=>v.Nombre=="Póliza "+Tag||v.Nombre=="Curso "+Tag).ExecuteDeleteAsync();
  var files=await Db.ThDocumentos.AsNoTracking().Where(d=>ids.Contains(d.EmpleadoId??0)||candidatos.Contains(d.CandidatoId??0)).ToListAsync();using(var scope=App.Services.CreateScope()){var svc=scope.ServiceProvider.GetRequiredService<ArchivoThService>();foreach(var f in files)svc.Descartar(f);}
  await Db.ThDocumentos.Where(d=>ids.Contains(d.EmpleadoId??0)||candidatos.Contains(d.CandidatoId??0)).ExecuteDeleteAsync();await Db.ThMovimientosCandidato.Where(m=>candidatos.Contains(m.CandidatoId)).ExecuteDeleteAsync();await Db.ThCandidatos.Where(c=>candidatos.Contains(c.Id)).ExecuteDeleteAsync();await Db.ThVacantes.Where(v=>vacantes.Contains(v.Id)).ExecuteDeleteAsync();
  await Db.ThEmpleados.Where(e=>ids.Contains(e.Id)).ExecuteDeleteAsync();await Db.Usuarios.Where(u=>u.usuario==UserA||u.usuario==UserB).ExecuteDeleteAsync();await Db.ThImportaciones.Where(i=>Importaciones.Contains(i.Id)||i.DatosJson.Contains(Prefix)).ExecuteDeleteAsync();await Db.Dependencias.Where(d=>d.Nombre=="Dependencia "+Tag).ExecuteDeleteAsync();await Db.Sedes.Where(s=>s.Codigo==Prefix.ToUpper()||s.Codigo==Prefix.ToUpper()+"R").ExecuteDeleteAsync();await Db.ThCargos.Where(c=>c.Nombre=="Cargo "+Tag).ExecuteDeleteAsync();await Db.ThMotivos.Where(m=>m.Codigo=="THM"+Tag).ExecuteDeleteAsync();
  await Db.Usuarios.Where(u=>u.usuario==RevisorIntegral).ExecuteDeleteAsync();
  var rolesIntegral=await Db.Roles.Where(r=>r.nombre=="THI_"+Tag).Select(r=>r.idRol).ToListAsync();await Db.Permisos.Where(p=>rolesIntegral.Contains(p.RolId)).ExecuteDeleteAsync();await Db.Roles.Where(r=>rolesIntegral.Contains(r.idRol)).ExecuteDeleteAsync();
  Db.ChangeTracker.Clear();var actual=await Db.Instituciones.SingleAsync(i=>i.Id==Original.Id);
  if(VersionInstitucion!=null&&actual.Version.SequenceEqual(VersionInstitucion))
  {
   actual.Nombre=Original.Nombre;actual.Sigla=Original.Sigla;actual.Lema=Original.Lema;actual.Logo=Original.Logo;actual.CodigoPrestador=Original.CodigoPrestador;actual.Nit=Original.Nit;actual.Direccion=Original.Direccion;actual.Telefono=Original.Telefono;actual.Web=Original.Web;actual.Email=Original.Email;actual.ColorPrimario=Original.ColorPrimario;actual.ColorSidebar=Original.ColorSidebar;await Db.SaveChangesAsync();
   if(TestLogo!=null&&TestLogo.StartsWith("/images/institucion-")&&TestLogo!=Original.Logo){var path=Path.GetFullPath(Path.Combine(Root,"wwwroot",TestLogo.TrimStart('/')));var allowed=Path.GetFullPath(Path.Combine(Root,"wwwroot","images"))+Path.DirectorySeparatorChar;if(path.StartsWith(allowed,StringComparison.OrdinalIgnoreCase)&&File.Exists(path))File.Delete(path);}
  }
  if(Directory.Exists(PrivateRoot)&&PrivateRoot.StartsWith(Path.GetFullPath(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase)&&!Directory.EnumerateFileSystemEntries(PrivateRoot).Any())Directory.Delete(PrivateRoot);
  await App.StopAsync();await App.DisposeAsync();await Db.DisposeAsync();Admin.Dispose();A.Dispose();B.Dispose();Console.WriteLine("Datos temporales eliminados; información institucional restaurada. Auditoría conservada.");
 }
}
