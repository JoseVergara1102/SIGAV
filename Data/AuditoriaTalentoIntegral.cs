using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public static class AuditoriaTalentoIntegral
{
 // El log general guarda trazabilidad, nunca hechos disciplinarios, documentos o datos personales ampliados.
 public static bool Permitir(object entidad,string propiedad)=>entidad is Sigav.Areas.Tickets.Models.TkConocimiento
  ?propiedad is "AreaId" or "CategoriaId" or "Estado" or "AutorId" or "EditorId" or "Creado" or "Actualizado"
  :entidad is Sigav.Areas.Tickets.Models.TkRelacionTicket
  ?propiedad is "PrincipalId" or "RelacionadoId" or "Obligatoria" or "Activa" or "AutorId" or "Fecha" or "Retirada" or "RetiradaPorId"
  :entidad is ThSalario or ThCambioSalario
  ?propiedad is "EmpleadoId" or "Origen" or "ActualizadoPorId" or "Actualizado" or "UsuarioId" or "Fecha"
  :entidad is ThComunicacion or ThComunicacionDestino
  ?propiedad is "Tipo" or "Estado" or "Creada" or "Programada" or "Iniciada" or "Finalizada" or "CreadaPorId" or "AprobadaPorId" or "ComunicacionId" or "EmpleadoId" or "Enviado"
  :entidad is ThGestionIntegral or ThSeguimientoIntegral or ThEvidenciaIntegral or ThPerfilColaborador or ThTrayectoriaColaborador or ThVerificacionPersonal
  ?propiedad is "EmpleadoId" or "GestionId" or "RequisitoId" or "Proceso" or "Estado" or "Tipo" or "UsuarioId" or "RegistradoPorId" or "VerificadoPorId" or "AprobadoPorId" or "Registrado" or "Actualizado" or "Fecha" or "Conforme"
  :true;
}
