using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"),Modulo("nom.origen-importado")]
public class OrigenImportadoController(NominaSp procesos):Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? tabla,int pagina=1,long? id=null)
    {
        if(tabla?.Length>80||pagina<1||pagina>100000||id<=0)return BadRequest();
        ViewData["Tabla"]=tabla;ViewData["Pagina"]=pagina;ViewData["Detalle"]=id;
        return View(await procesos.Ejecutar("usp_Nm_ConsultarOrigenImportado",NominaSp.P("@Tabla",SqlDbType.NVarChar,tabla,80),NominaSp.P("@Pagina",SqlDbType.Int,pagina),NominaSp.P("@Id",SqlDbType.BigInt,id)));
    }
}
