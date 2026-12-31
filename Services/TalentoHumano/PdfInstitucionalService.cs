using System.Diagnostics;
using System.Text.RegularExpressions;
namespace Sigav.Services.TalentoHumano;
public class PdfInstitucionalService(IWebHostEnvironment env,IConfiguration config,ArchivoThService archivos)
{
 public async Task<byte[]> Generar(string html,CancellationToken cancelacion)
 {
  var opciones=new[]{config["Impresion:ChromiumPath"],Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Google","Chrome","Application","chrome.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Microsoft","Edge","Application","msedge.exe")};
  var ejecutable=opciones.FirstOrDefault(p=>!string.IsNullOrWhiteSpace(p)&&File.Exists(p))??throw new ReglaThException("Configura Chrome o Edge en el servidor para generar los PDF institucionales.");
  var incorporados=0;
  foreach(var hoja in new[]{"reportes","formatos-hoja"})
  {
   var patron="<link\\b[^>]*href=\"[^\"]*/css/"+hoja+"\\.css[^\"]*\"[^>]*>";if(!Regex.IsMatch(html,patron,RegexOptions.IgnoreCase))continue;
   var css=await File.ReadAllTextAsync(Path.Combine(env.WebRootPath,"css",hoja+".css"),cancelacion);html=Regex.Replace(html,patron,_=>"<style>"+css+"</style>",RegexOptions.IgnoreCase);incorporados++;
  }
  if(incorporados==0)throw new ReglaThException("No se pudieron incorporar los estilos al PDF institucional.");
  html=Regex.Replace(html,"<script\\b[^>]*>[\\s\\S]*?</script>","",RegexOptions.IgnoreCase);
  foreach(Match imagen in Regex.Matches(html,"<img\\b[^>]*\\bsrc=\"([^\"]+)\"",RegexOptions.IgnoreCase))
  {
   var ruta=System.Net.WebUtility.HtmlDecode(imagen.Groups[1].Value);if(ruta.StartsWith("data:image/",StringComparison.Ordinal))continue;
   var logo=await archivos.Logo(ruta);if(logo==null)continue;
   var tipo=logo.Value.Extension switch{".svg"=>"image/svg+xml",".png"=>"image/png",_=>"image/jpeg"};
   html=html.Replace(imagen.Groups[1].Value,"data:"+tipo+";base64,"+Convert.ToBase64String(logo.Value.Bytes),StringComparison.Ordinal);
  }
  var carpeta=Path.Combine(Path.GetTempPath(),"SigavPdf-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(carpeta);
  try
  {
   var entrada=Path.Combine(carpeta,"documento.html");var salida=Path.Combine(carpeta,"documento.pdf");await File.WriteAllTextAsync(entrada,html,System.Text.Encoding.UTF8,cancelacion);
   var inicio=new ProcessStartInfo(ejecutable){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardError=true,RedirectStandardOutput=true};
   foreach(var argumento in new[]{"--headless=new","--disable-gpu","--disable-extensions","--disable-background-networking","--no-first-run","--no-default-browser-check","--no-pdf-header-footer","--print-to-pdf-no-header","--user-data-dir="+Path.Combine(carpeta,"perfil"),"--print-to-pdf="+salida,new Uri(entrada).AbsoluteUri})inicio.ArgumentList.Add(argumento);
   if(env.IsDevelopment()&&config.GetValue<bool>("Impresion:DesactivarSandbox"))inicio.ArgumentList.Insert(0,"--no-sandbox");
   using var proceso=Process.Start(inicio)??throw new ReglaThException("No fue posible iniciar el generador de PDF.");
   var errores=proceso.StandardError.ReadToEndAsync(cancelacion);var mensajes=proceso.StandardOutput.ReadToEndAsync(cancelacion);
   using var plazo=CancellationTokenSource.CreateLinkedTokenSource(cancelacion);plazo.CancelAfter(TimeSpan.FromSeconds(35));
   try{await proceso.WaitForExitAsync(plazo.Token);}catch(OperationCanceledException){if(!proceso.HasExited)proceso.Kill(true);throw new ReglaThException("La generación del PDF superó el tiempo disponible. Intenta nuevamente.");}
   await Task.WhenAll(errores,mensajes);
   if(proceso.ExitCode!=0||!File.Exists(salida))throw new ReglaThException("No fue posible generar el PDF institucional. Revisa la configuración de impresión del servidor.");
   var pdf=await File.ReadAllBytesAsync(salida,cancelacion);if(pdf.Length<5||System.Text.Encoding.ASCII.GetString(pdf,0,5)!="%PDF-")throw new ReglaThException("El archivo PDF no se generó correctamente.");return pdf;
  }
  finally{try{Directory.Delete(carpeta,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
}
