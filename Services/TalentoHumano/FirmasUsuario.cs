namespace Sigav.Services.TalentoHumano;
public static class FirmasUsuario
{
 public static async Task<(byte[] Imagen,string Tipo)?> Leer(IFormFile? firma)
 {
  if(firma==null)return null;
  var extension=Path.GetExtension(firma.FileName).ToLowerInvariant();
  if(extension is not ".png" and not ".jpg" and not ".jpeg")throw new ReglaThException("La firma debe ser una imagen PNG o JPG de hasta 1 MB.");
  var imagen=await ArchivoThService.LeerLimitado(firma,1024*1024);
  ArchivoThService.ValidarImagen(imagen,extension);
  return(imagen,extension==".png"?"image/png":"image/jpeg");
 }
 public static string? DataUrl(byte[]? imagen,string? tipo)=>imagen is {Length:>0}&&tipo is "image/png" or "image/jpeg"?"data:"+tipo+";base64,"+Convert.ToBase64String(imagen):null;
}
