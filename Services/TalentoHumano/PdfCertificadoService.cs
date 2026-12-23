using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public interface IPdfCertificado
{
 Task<byte[]> Generar(ActionContext contexto, ThCertificado certificado, CancellationToken ct);
}
public class PdfCertificadoService(IRazorViewEngine vistas, ITempDataProvider temporales, PdfInstitucionalService pdf) : IPdfCertificado
{
 public async Task<byte[]> Generar(ActionContext contexto, ThCertificado certificado, CancellationToken ct)
 {
  var vista = vistas.GetView(null, "~/Areas/TalentoHumano/Views/Certificados/Imprimir.cshtml", true);
  if (!vista.Success) throw new ReglaThException("No se encontró el formato de impresión del certificado.");
  using var texto = new StringWriter();
  var datos = new ViewDataDictionary<CertificadoImpresion>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = GestionLaboralService.Impresion(certificado) };
  var render = new ViewContext(contexto, vista.View, datos, new TempDataDictionary(contexto.HttpContext, temporales), texto, new HtmlHelperOptions());
  await vista.View.RenderAsync(render);
  return await pdf.Generar(texto.ToString(), ct);
 }
}
