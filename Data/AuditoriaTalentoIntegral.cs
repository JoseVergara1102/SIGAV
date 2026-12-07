using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public static class AuditoriaTalentoIntegral
{
 // El log general guarda trazabilidad, nunca hechos disciplinarios, documentos o datos personales ampliados.
 public static bool Permitir(object entidad,string propiedad)=>entidad is ThGestionIntegral or ThSeguimientoIntegral or ThEvidenciaIntegral or ThPerfilColaborador or ThTrayectoriaColaborador or ThVerificacionPersonal
  ?propiedad is "EmpleadoId" or "GestionId" or "RequisitoId" or "Proceso" or "Estado" or "Tipo" or "UsuarioId" or "RegistradoPorId" or "VerificadoPorId" or "AprobadoPorId" or "Registrado" or "Actualizado" or "Fecha" or "Conforme"
  :true;
}
