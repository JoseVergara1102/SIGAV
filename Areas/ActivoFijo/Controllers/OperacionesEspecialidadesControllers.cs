using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Modulo("af.mantenimiento.controles")]
public class ControlesMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<ControlesMantenimientoController> log):ControlesEspecialidadController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.repuestos")]
public class RepuestosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<RepuestosMantenimientoController> log):RepuestosEspecialidadController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.contratos")]
public class ContratosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ArchivoActivoService archivos,ILogger<ContratosMantenimientoController> log):ContratosEspecialidadController(db,nav,af,r,archivos,log){}
[Modulo("af.mantenimiento.capacitaciones")]
public class CapacitacionesMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<CapacitacionesMantenimientoController> log):CapacitacionesEspecialidadController(db,nav,af,r,log){}
[Modulo("af.biomedica.controles")]
public class ControlesBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<ControlesBiomedicaController> log):ControlesEspecialidadController(db,nav,af,r,log){}
[Modulo("af.biomedica.tecnovigilancia")]
public class EventosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<EventosBiomedicaController> log):EventosEspecialidadController(db,nav,af,r,log){}
[Modulo("af.biomedica.repuestos")]
public class RepuestosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<RepuestosBiomedicaController> log):RepuestosEspecialidadController(db,nav,af,r,log){}
[Modulo("af.biomedica.contratos")]
public class ContratosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ArchivoActivoService archivos,ILogger<ContratosBiomedicaController> log):ContratosEspecialidadController(db,nav,af,r,archivos,log){}
[Modulo("af.biomedica.capacitaciones")]
public class CapacitacionesBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<CapacitacionesBiomedicaController> log):CapacitacionesEspecialidadController(db,nav,af,r,log){}

