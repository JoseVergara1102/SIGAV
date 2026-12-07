namespace Sigav.Areas.ActivoFijo.Models;

public class PanelSistemas
{
 public int ProgramadosMes{get;set;}public int FinalizadosProgramacionMes{get;set;}public int CierresMes{get;set;}
 public decimal? CumplimientoMes=>ProgramadosMes==0?null:FinalizadosProgramacionMes*100m/ProgramadosMes;
 public int? ControlesVencidos{get;set;}public int? EventosPendientes{get;set;}public int? RepuestosEnMinimo{get;set;}public int? ContratosVencidos{get;set;}
 public DateTimeOffset Consultado{get;set;}
 public DateOnly Hoy{get;set;}
 public DateOnly Desde{get;set;}
 public bool InventarioVisible{get;set;}
 public bool MantenimientoVisible{get;set;}
 public bool IncidenciasVisibles{get;set;}
 public bool LicenciasVisibles{get;set;}
 public bool ConteosVisibles{get;set;}
 public bool DocumentosVisibles{get;set;}
 public bool BajasVisibles{get;set;}
 public int Teclados{get;set;}public int Mouse{get;set;}public int Monitores{get;set;}public int MonitoresSinSerie{get;set;}
 public int EquiposAntivirus{get;set;}public int ConAntivirus{get;set;}public int SinAntivirus{get;set;}public int AntivirusSinVerificar=>EquiposAntivirus-ConAntivirus-SinAntivirus;
 public decimal? CoberturaAntivirus=>EquiposAntivirus==0?null:ConAntivirus*100m/EquiposAntivirus;
 public List<DistribucionPanelAf> Responsables{get;set;}=[];
 public int Total{get;set;}
 public int Operativos=>PorEstado.GetValueOrDefault(EstadoEquipo.Disponible)+PorEstado.GetValueOrDefault(EstadoEquipo.Asignado);
 public decimal? Disponibilidad=>Total==0?null:decimal.Round(Operativos*100m/Total,1);
 public Dictionary<EstadoEquipo,int> PorEstado{get;set;}=[];
 public int CriticosNoOperativos{get;set;}
 public int SinSerie{get;set;}
 public int SinCosto{get;set;}
 public int SinGarantia{get;set;}
 public int SinResponsable{get;set;}
 public int CustodiosInactivos{get;set;}
 public int ConSoportes{get;set;}
 public int ConPlan{get;set;}
 public int GarantiasProximas{get;set;}
 public int GarantiasVencidas{get;set;}
 public int Altas90Dias{get;set;}
 public decimal Inversion{get;set;}
 public int OrdenesPendientes{get;set;}
 public int OrdenesVencidas{get;set;}
 public int PlanesVencidosSinOrden{get;set;}
 public int OrdenesEnCurso{get;set;}
 public int Mantenimientos90Dias{get;set;}
 public decimal Costo90Dias{get;set;}
 public int IncidenciasAbiertas{get;set;}
 public int IncidenciasAltas{get;set;}
 public int IncidenciasSinTecnico{get;set;}
 public int LicenciasVencidas{get;set;}
 public int LicenciasProximas{get;set;}
 public int InstalacionesVencidas{get;set;}
 public int JornadasAbiertas{get;set;}
 public int BajasPendientes{get;set;}
 public JornadaPanelAf? UltimoInventario{get;set;}
 public List<DistribucionPanelAf> Categorias{get;set;}=[];
 public List<DistribucionPanelAf> Ubicaciones{get;set;}=[];
 public List<AfEquipo> EquiposPrioritarios{get;set;}=[];
 public List<AfEquipo> Garantias{get;set;}=[];
 public List<AfMantenimiento> Ordenes{get;set;}=[];
 public List<AfIncidencia> Incidencias{get;set;}=[];
 public List<AfLicencia> Licencias{get;set;}=[];
 public List<AlertaPanelAf> Alertas{get;set;}=[];
}
public record DistribucionPanelAf(string Nombre,int Total,int? Id=null);
public record AlertaPanelAf(string Tono,string Titulo,string Detalle,int Cantidad,string Controlador,string Accion="Index",int? Id=null);
public class JornadaPanelAf
{
 public int Id{get;set;}public string Nombre{get;set;}="";public DateOnly Fecha{get;set;}
 public int Teclados{get;set;}public int Mouse{get;set;}public int Monitores{get;set;}public int MonitoresSinSerie{get;set;}
 public int EquiposAntivirus{get;set;}public int ConAntivirus{get;set;}public int SinAntivirus{get;set;}public int AntivirusSinVerificar=>EquiposAntivirus-ConAntivirus-SinAntivirus;
 public decimal? CoberturaAntivirus=>EquiposAntivirus==0?null:ConAntivirus*100m/EquiposAntivirus;
 public List<DistribucionPanelAf> Responsables{get;set;}=[];
 public int Total{get;set;}public int NoEncontrados{get;set;}public int OtraUbicacion{get;set;}
}
