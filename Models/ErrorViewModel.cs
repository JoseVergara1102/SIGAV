namespace SigavCCV.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        /// <summary>Página que falló, solo si se puede volver a pedir sin repetir un guardado.</summary>
        public string? Ruta { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
