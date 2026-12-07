using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
// Controladores por especialidad: comparten los flujos verificados; el contexto EF y los permisos aíslan sus registros.
[Modulo("af.mantenimiento")]
public class MantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,PanelSistemasService panel,ILogger<SistemasController> log):SistemasController(db,nav,af,r,panel,log){}
[Modulo("af.mantenimiento.inventario")]
public class EquiposMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<EquiposController> log):EquiposController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.movimientos")]
public class MovimientosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<MovimientosController> log):MovimientosController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.mantenimientos")]
public class MantenimientosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<MantenimientosController> log):MantenimientosController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.incidencias")]
public class IncidenciasMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<IncidenciasController> log):IncidenciasController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.conteos")]
public class InventariosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<InventariosController> log):InventariosController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.documentos")]
public class DocumentosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ArchivoActivoService archivos,ILogger<DocumentosController> log):DocumentosController(db,nav,af,r,archivos,log){}
[Modulo("af.mantenimiento.bajas")]
public class BajasMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<BajasController> log):BajasController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.etiquetas")]
public class EtiquetasMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<EtiquetasController> log):EtiquetasController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.importacion")]
public class ImportacionesMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ImportacionActivoService importador,ILogger<ImportacionesController> log):ImportacionesController(db,nav,af,r,importador,log){}
[Modulo("af.mantenimiento.catalogos")]
public class CatalogosMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<CatalogosController> log):CatalogosController(db,nav,af,r,log){}
[Modulo("af.mantenimiento.reportes")]
public class ReportesMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<ReportesController> log):ReportesController(db,nav,af,r,log){}
[Modulo("af.biomedica")]
public class BiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,PanelSistemasService panel,ILogger<SistemasController> log):SistemasController(db,nav,af,r,panel,log){}
[Modulo("af.biomedica.inventario")]
public class EquiposBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<EquiposController> log):EquiposController(db,nav,af,r,log){}
[Modulo("af.biomedica.movimientos")]
public class MovimientosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<MovimientosController> log):MovimientosController(db,nav,af,r,log){}
[Modulo("af.biomedica.mantenimientos")]
public class MantenimientosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<MantenimientosController> log):MantenimientosController(db,nav,af,r,log){}
[Modulo("af.biomedica.incidencias")]
public class IncidenciasBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<IncidenciasController> log):IncidenciasController(db,nav,af,r,log){}
[Modulo("af.biomedica.conteos")]
public class InventariosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<InventariosController> log):InventariosController(db,nav,af,r,log){}
[Modulo("af.biomedica.documentos")]
public class DocumentosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ArchivoActivoService archivos,ILogger<DocumentosController> log):DocumentosController(db,nav,af,r,archivos,log){}
[Modulo("af.biomedica.bajas")]
public class BajasBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<BajasController> log):BajasController(db,nav,af,r,log){}
[Modulo("af.biomedica.etiquetas")]
public class EtiquetasBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<EtiquetasController> log):EtiquetasController(db,nav,af,r,log){}
[Modulo("af.biomedica.importacion")]
public class ImportacionesBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ImportacionActivoService importador,ILogger<ImportacionesController> log):ImportacionesController(db,nav,af,r,importador,log){}
[Modulo("af.biomedica.catalogos")]
public class CatalogosBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<CatalogosController> log):CatalogosController(db,nav,af,r,log){}
[Modulo("af.biomedica.reportes")]
public class ReportesBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<ReportesController> log):ReportesController(db,nav,af,r,log){}

