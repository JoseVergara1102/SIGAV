using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Calidad.Controllers;

/// <summary>Tablero de indicadores de Calidad: el mismo recorrido de Sistemas, hasta Dirección de Proyectos.</summary>
[Area("Calidad"),Modulo("cal.tablero")]
public class TableroController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<Sigav.Areas.ActivoFijo.Controllers.IndicadoresController> log,IndicadoresSistemasService indicadores):Sigav.Areas.ActivoFijo.Controllers.IndicadoresController(db,nav,af,r,log,indicadores)
{
 protected override string Area=>TableroIndicadoresVista.Calidad;
}
