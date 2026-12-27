using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
namespace Sigav.Areas.ActivoFijo.Controllers;
// Activo fijo no tiene dashboard propio: los enlaces anteriores abren el panel del área autorizada.
[Area("ActivoFijo")]
public class PanelController : Controller
{
    [HttpGet,AccesoSesion] public IActionResult Index()=>RedirectToAction("Abrir","Home",new{area="",modulo="af"});
}
