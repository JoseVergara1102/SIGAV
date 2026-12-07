using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Area("ActivoFijo")]
public class DivisionesController:Controller
{
 [HttpGet,Modulo("af.mantenimiento")]public IActionResult Mantenimiento()=>RedirectToAction("Index","Mantenimiento");
 [HttpGet,Modulo("af.biomedica")]public IActionResult Biomedica()=>RedirectToAction("Index","Biomedica");
}
