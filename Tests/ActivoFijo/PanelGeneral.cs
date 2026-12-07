using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 private Task<PanelSistemas> Panel(int usuario)
 {
  var http=new HttpContextAccessor{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,usuario.ToString())],"Prueba"))}};
  return new PanelSistemasService(Db,new NavegacionService(Db,http)).Consultar();
 }
 public async Task PanelGeneral()
 {
  await Preparar();var antes=await Panel(Usr);var hoy=ActivoFijoService.Hoy;
  var html=await Get("/ActivoFijo/Sistemas");Check(html.Contains("Estado de la infraestructura tecnológica"),"Vista general operativa disponible");
  if(antes.Total==0)Check(html.Contains("Construye el inventario")&&antes.Disponibilidad==null,"Sin activos no se inventa un porcentaje de disponibilidad");
  AfEquipo EquipoPanel(string sufijo,EstadoEquipo estado,decimal costo,DateOnly? garantia)=>new(){Codigo="SIS-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),Nombre=Prefix+" panel "+sufijo,CategoriaId=Categoria,Marca="Prueba",Modelo="Panel",Serie=Prefix+sufijo,UbicacionId=U1,Criticidad=CriticidadEquipo.Alta,Estado=estado,Costo=costo,GarantiaHasta=garantia,FechaRegistro=ActivoFijoService.Ahora,Actualizado=ActivoFijoService.Ahora};
  var a=EquipoPanel("Disponible",EstadoEquipo.Disponible,1000,hoy.AddDays(-1));var b=EquipoPanel("Fuera",EstadoEquipo.FueraServicio,2000,hoy);var c=EquipoPanel("Intervención",EstadoEquipo.EnMantenimiento,0,null);var baja=EquipoPanel("Baja",EstadoEquipo.Baja,9000000,hoy);
  Db.AddRange(a,b,c,baja);await Db.SaveChangesAsync();
  var plan=new AfPlanMantenimiento{EquipoId=a.Id,Nombre=Prefix+" Preventivo sin orden",ProximaFecha=hoy.AddDays(-1)};var planConOrden=new AfPlanMantenimiento{EquipoId=b.Id,Nombre=Prefix+" Preventivo con orden",ProximaFecha=hoy.AddDays(-1)};Db.AddRange(plan,planConOrden);await Db.SaveChangesAsync();
  AfMantenimiento OrdenPanel(string sufijo,EstadoMantenimientoAf estado,DateOnly fecha,DateOnly? cierre=null,decimal costo=0)=>new(){EquipoId=a.Id,Descripcion=Prefix+sufijo,Tecnico="Prueba panel",Estado=estado,Programada=fecha,Cierre=cierre,Costo=costo,RegistradoPorId=Usr};
  var vencida=OrdenPanel("Vencida",EstadoMantenimientoAf.Programado,hoy.AddDays(-1));vencida.PlanId=planConOrden.Id;vencida.EquipoId=b.Id;
  Db.AddRange(vencida,OrdenPanel("Hoy",EstadoMantenimientoAf.Programado,hoy),OrdenPanel("En curso",EstadoMantenimientoAf.EnCurso,hoy.AddDays(-10)),OrdenPanel("Cancelada",EstadoMantenimientoAf.Cancelado,hoy.AddDays(-8)),OrdenPanel("Finalizada reciente",EstadoMantenimientoAf.Finalizado,hoy,hoy,1234.50m),OrdenPanel("Fuera período",EstadoMantenimientoAf.Finalizado,hoy.AddDays(-100),hoy.AddDays(-100),999),OrdenPanel("Cierre futuro",EstadoMantenimientoAf.Finalizado,hoy.AddDays(1),hoy.AddDays(1),888));
  foreach(var estado in Enum.GetValues<EstadoIncidenciaAf>())Db.AfIncidencias.Add(new(){Codigo="INC-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),EquipoId=b.Id,Estado=estado,Prioridad=estado==EstadoIncidenciaAf.EnAtencion?CriticidadEquipo.Media:CriticidadEquipo.Alta,Descripcion=Prefix+" incidencia "+estado,Reportante="Prueba panel",UsuarioId=Usr,Fecha=ActivoFijoService.Ahora});
  var vencidaLic=new AfLicencia{Producto=Prefix+" Vencida",Referencia=Prefix+" L1",Cupos=2,Inicio=hoy.AddYears(-1),Vence=hoy.AddDays(-1)};
  Db.AddRange(vencidaLic,new AfLicencia{Producto=Prefix+" Inactiva",Referencia=Prefix+" L2",Cupos=1,Inicio=hoy.AddYears(-1),Vence=hoy.AddDays(-1),Activa=false},new AfLicencia{Producto=Prefix+" Hoy",Referencia=Prefix+" L3",Cupos=1,Inicio=hoy,Vence=hoy},new AfLicencia{Producto=Prefix+" Límite",Referencia=Prefix+" L4",Cupos=1,Inicio=hoy,Vence=hoy.AddDays(30)},new AfLicencia{Producto=Prefix+" Fuera horizonte",Referencia=Prefix+" L5",Cupos=1,Inicio=hoy,Vence=hoy.AddDays(31)});await Db.SaveChangesAsync();
  Db.AfInstalaciones.Add(new(){EquipoId=a.Id,LicenciaId=vencidaLic.Id,Fecha=hoy});Db.AfInstalaciones.Add(new(){EquipoId=b.Id,LicenciaId=vencidaLic.Id,Fecha=hoy,Retirada=true});
  Db.AfAdjuntos.Add(new(){EquipoId=a.Id,Categoria=CategoriaAdjuntoAf.Factura,Nombre="Prueba panel.pdf",Clave=Guid.NewGuid().ToString("N")+".pdf",Sha256=new string('0',64),TipoContenido="application/pdf",UsuarioId=Usr,Fecha=ActivoFijoService.Ahora});
  var jornada=new AfInventario{Nombre=Prefix+" Cerrada",Fecha=hoy,Estado=EstadoConteoAf.Cerrado,UsuarioId=Usr,Cierre=ActivoFijoService.Ahora};Db.AfInventarios.Add(jornada);Db.AfInventarios.Add(new(){Nombre=Prefix+" Anulada",Fecha=hoy,Estado=EstadoConteoAf.Anulado,UsuarioId=Usr,Cierre=ActivoFijoService.Ahora.AddSeconds(1)});Db.AfInventarios.Add(new(){Nombre=Prefix+" Abierta",Fecha=hoy,UsuarioId=Usr});await Db.SaveChangesAsync();
  Db.AfConteos.Add(new(){InventarioId=jornada.Id,EquipoId=a.Id,UbicacionEsperadaId=U1,Resultado=ResultadoConteoAf.NoEncontrado});Db.AfConteos.Add(new(){InventarioId=jornada.Id,EquipoId=b.Id,UbicacionEsperadaId=U1,UbicacionEncontradaId=U2,Resultado=ResultadoConteoAf.Encontrado});await Db.SaveChangesAsync();
  var m=await Panel(Usr);
  Check(m.Total==antes.Total+3&&m.PorEstado.GetValueOrDefault(EstadoEquipo.Baja)==antes.PorEstado.GetValueOrDefault(EstadoEquipo.Baja)+1,"Vigentes y bajas se contabilizan por separado");
  Check(m.Operativos==antes.Operativos+1&&m.CriticosNoOperativos==antes.CriticosNoOperativos+2,"Disponibilidad registrada excluye fuera de servicio y mantenimiento");
  Check(m.Inversion==antes.Inversion+3000&&m.SinCosto==antes.SinCosto+1,"Adquisición no incluye equipos dados de baja y advierte costos vacíos");
  Check(m.OrdenesVencidas==antes.OrdenesVencidas+1&&m.OrdenesEnCurso==antes.OrdenesEnCurso+1,"Órdenes de hoy, canceladas y en curso no cuentan como programadas vencidas");
  Check(m.PlanesVencidosSinOrden==antes.PlanesVencidosSinOrden+1&&m.ConPlan==antes.ConPlan+2,"Cobertura preventiva cuenta equipos distintos y planes vencidos sin órdenes pendientes");
  Check(m.Costo90Dias==antes.Costo90Dias+1234.50m&&m.Mantenimientos90Dias==antes.Mantenimientos90Dias+1,"Costos de conservación usan cierres de los últimos 90 días, sin futuros");
  Check(m.IncidenciasAbiertas==antes.IncidenciasAbiertas+2&&m.IncidenciasAltas==antes.IncidenciasAltas+1,"Resueltas y cerradas se excluyen de casos por resolver");
  Check(m.GarantiasProximas==antes.GarantiasProximas+1&&m.GarantiasVencidas==antes.GarantiasVencidas+1,"Garantías: hoy entra en próximos vencimientos; bajas se excluyen");
  Check(m.LicenciasVencidas==antes.LicenciasVencidas+1&&m.LicenciasProximas==antes.LicenciasProximas+2&&m.InstalacionesVencidas==antes.InstalacionesVencidas+1,"Licencias: límites de hoy y 30 días, inactivas e instalaciones retiradas controlados");
  Check(m.ConSoportes==antes.ConSoportes+1,"Cobertura documental por equipo, sin duplicar soportes");
  Check(m.UltimoInventario?.Id==jornada.Id&&m.UltimoInventario.NoEncontrados==1&&m.UltimoInventario.OtraUbicacion==1,"Último conteo cerrado muestra sus diferencias; anulado se excluye");
  var oculto=await Panel(UsrB);Check(!oculto.InventarioVisible&&!oculto.MantenimientoVisible&&!oculto.LicenciasVisibles&&oculto.Total==0&&oculto.Alertas.Count==0&&oculto.UltimoInventario==null,"Dashboard no expone métricas de módulos sin permiso");
  html=await Get("/ActivoFijo/Sistemas");Check(html.Contains("Equipos que requieren seguimiento")&&html.Contains("Mantenimientos sin iniciar")&&html.Contains(Prefix+" panel Fuera"),"Vista muestra prioridades reales y enlaces a sus registros");
 }
}
