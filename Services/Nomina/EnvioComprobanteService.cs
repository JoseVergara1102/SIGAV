using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MimeKit;
using Sigav.Areas.Nomina.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.TalentoHumano;

namespace Sigav.Services.Nomina;

/// <summary>Envía al correo del colaborador el comprobante final del mes en PDF. Las reglas y el registro viven en NominaElectronica.sql.</summary>
public class EnvioComprobanteService(NominaSp sql,CorreoTalentoService correo,PdfInstitucionalService pdf,IRazorViewEngine vistas,ITempDataProvider temporales,IWebHostEnvironment entorno,ILogger<EnvioComprobanteService> logger)
{
    private static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-CO");
    public async Task<string> Enviar(ActionContext contexto,int empresaId,DateOnly mes,int contratoId,Guid solicitud,CancellationToken ct)
    {
        if(solicitud==Guid.Empty)throw new ReglaNominaException("Recarga la página antes de enviar.");
        // El correo se comprueba antes de registrar el envío.
        var config=await correo.Configuracion(ct);var clave=correo.AbrirClave(config);
        var r=(await sql.Ejecutar("usp_Nm_IniciarEnvioComprobante",NominaSp.P("@Id",SqlDbType.UniqueIdentifier,solicitud),NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Mes",SqlDbType.Date,mes.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId))).Tables[0].Rows[0];
        var iniciado=false;
        try
        {
            var destino=CorreoTalentoService.Direccion((string)r["Correo"]);var hoja=await Hoja(r);
            if(hoja.Neto!=(decimal)r["Neto"])throw new ReglaNominaException("El comprobante no coincide con el total del mes. Actualiza el listado y revisa la nómina antes de enviar.");
            var bytes=await Pdf(contexto,hoja,ct);
            var nombreMes=mes.ToString("MMMM 'de' yyyy",Es);var nombre=Es.TextInfo.ToTitleCase(((string)r["Nombre"]).ToLower(Es));
            string Texto(string t)=>t.Replace("{mes}",nombreMes,StringComparison.OrdinalIgnoreCase).Replace("{nombre}",nombre,StringComparison.OrdinalIgnoreCase).Replace("{empresa}",hoja.Empresa.Nombre,StringComparison.OrdinalIgnoreCase);
            using var mensaje=new MimeMessage();mensaje.From.Add(new MailboxAddress(config.NombreRemitente,config.Remitente));mensaje.To.Add(destino);mensaje.Subject=Texto((string)r["Asunto"]);
            var cuerpo=new BodyBuilder{TextBody=Texto((string)r["Mensaje"])+"\n\n"+hoja.Empresa.Nombre};
            cuerpo.Attachments.Add($"Comprobante-{mes:yyyy-MM}-{new string(hoja.Identificacion.Where(char.IsLetterOrDigit).ToArray())}.pdf",bytes,new ContentType("application","pdf"));mensaje.Body=cuerpo.ToMessageBody();
            using var plazo=CancellationTokenSource.CreateLinkedTokenSource(ct);plazo.CancelAfter(TimeSpan.FromSeconds(60));
            iniciado=true;await correo.Enviar(config,clave,mensaje,plazo.Token);
        }
        catch(Exception ex)
        {
            logger.LogError(ex,"Error en el envío {EnvioId} del comprobante del contrato {ContratoId}.",solicitud,contratoId);
            var texto=ex is ReglaThException or ReglaNominaException?ex.Message:iniciado?"No se pudo confirmar el envío. Verifica la recepción antes de repetirlo.":"No se pudo preparar el comprobante en PDF. Revisa la configuración de impresión del servidor.";
            await Terminar(solicitud,iniciado&&ex is not CorreoNoEnviadoException?"Por confirmar":"Fallido",texto);
            throw new ReglaNominaException(texto);
        }
        try{await Terminar(solicitud,"Enviado",null);}
        catch(Exception ex){logger.LogError(ex,"El envío {EnvioId} salió, pero no se registró.",solicitud);throw new ReglaNominaException("El servidor aceptó el correo, pero no se pudo registrar. No lo repitas sin confirmar con el colaborador.");}
        return (string)r["Correo"];
    }
    private Task Terminar(Guid id,string estado,string? detalle)=>sql.Ejecutar("usp_Nm_TerminarEnvioComprobante",NominaSp.P("@Id",SqlDbType.UniqueIdentifier,id),NominaSp.P("@Estado",SqlDbType.NVarChar,estado,20),NominaSp.P("@Detalle",SqlDbType.NVarChar,detalle is {Length:>500}?detalle[..500]:detalle,500));
    private async Task<ComprobantePago> Hoja(DataRow r)
    {
        if(r["LiquidacionId"] is int liquidacion)
        {
            var id=(int)r["EmpleadoLiquidacionId"];
            return ComprobantePago.Nomina(await sql.Ejecutar("usp_Nm_Comprobante",NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacion),NominaSp.P("@EmpleadoLiquidacionId",SqlDbType.Int,id),NominaSp.P("@DelMes",SqlDbType.Bit,true)),true).Single(h=>h.Id==id);
        }
        throw new ReglaNominaException("Este mes el colaborador solo tiene prestaciones. Imprime su comprobante desde Prestaciones.");
    }
    /// <summary>La misma hoja que se imprime en pantalla, en PDF.</summary>
    public async Task<byte[]> Pdf(ActionContext contexto,ComprobantePago hoja,CancellationToken ct)
    {
        var vista=vistas.GetView(null,"~/Areas/Nomina/Views/Comprobantes/Pdf.cshtml",true);if(!vista.Success)throw new ReglaNominaException("No se encontró el formato del comprobante.");
        using var texto=new StringWriter();
        var datos=new ViewDataDictionary<ComprobantePago>(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=hoja};datos["Estilos"]=await File.ReadAllTextAsync(Path.Combine(entorno.WebRootPath,"css","nomina-comprobantes.css"),ct);
        await vista.View.RenderAsync(new ViewContext(contexto,vista.View,datos,new TempDataDictionary(contexto.HttpContext,temporales),texto,new HtmlHelperOptions()));
        return await pdf.Generar(texto.ToString(),ct);
    }
}
