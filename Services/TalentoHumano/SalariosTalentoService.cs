using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;

public class SalariosTalentoService(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,OrigenNominaService origen)
{
 private async Task Exigir(AccionPermiso accion=AccionPermiso.Consultar)
 {
  if(!await nav.PuedeAsync("th.salarios",accion))throw new ReglaThException("Tu perfil no tiene autorización para consultar o modificar salarios.");
 }
 public async Task<SalariosLista> Lista(string? q,int pagina=1)
 {
  await Exigir();q=q?.Trim();if(q?.Length>100)throw new ReglaThException("La búsqueda admite hasta 100 caracteres.");
  var consulta=db.ThEmpleados.AsNoTracking().Where(e=>string.IsNullOrEmpty(q)||e.Nombres.Contains(q)||e.Apellidos.Contains(q)||e.NumeroIdentificacion.Contains(q));
  var total=await consulta.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
  var empleados=await consulta.Include(e=>e.TipoIdentificacion).Include(e=>e.Cargo).OrderBy(e=>e.Apellidos).ThenBy(e=>e.Nombres).Skip((pagina-1)*15).Take(15).ToListAsync();var ids=empleados.Select(e=>e.Id).ToArray();
  var salarios=await db.Set<ThSalario>().AsNoTracking().Where(s=>ids.Contains(s.EmpleadoId)).ToDictionaryAsync(s=>s.EmpleadoId);
  return new(){Q=q,Pagina=pagina,Total=total,Filas=empleados.Select(e=>new SalarioDetalle{Empleado=e,Salario=salarios.GetValueOrDefault(e.Id)}).ToList()};
 }
 public async Task<SalarioDetalle> Detalle(int empleadoId)
 {
  await Exigir();
  return new(){Empleado=await db.ThEmpleados.AsNoTracking().Include(e=>e.TipoIdentificacion).SingleOrDefaultAsync(e=>e.Id==empleadoId)??throw new ReglaThException("Colaborador no encontrado."),Salario=await db.Set<ThSalario>().AsNoTracking().SingleOrDefaultAsync(s=>s.EmpleadoId==empleadoId),Historial=await db.Set<ThCambioSalario>().AsNoTracking().Where(s=>s.EmpleadoId==empleadoId).OrderByDescending(s=>s.Fecha).ThenByDescending(s=>s.Id).Take(100).ToListAsync()};
 }
 private static bool ValorValido(decimal? valor)=>valor.HasValue&&valor>=0&&valor<=9999999999999999.99m&&decimal.Round(valor.Value,2)==valor.Value;
 private static bool FechaValida(DateOnly? fecha)=>fecha.HasValue&&fecha.Value.Year>=1900&&fecha<=RelojTh.Hoy;
 private void Cambiar(ThSalario salario,decimal valor,DateOnly vigente,string origen,int? contratoId,string motivo)
 {
  db.Set<ThCambioSalario>().Add(new(){EmpleadoId=salario.EmpleadoId,Anterior=salario.SalarioBase,Nuevo=valor,VigenteDesde=vigente,Origen=origen,Motivo=motivo,UsuarioId=nav.UsuarioId,Fecha=RelojTh.Ahora});
  salario.SalarioBase=valor;salario.VigenteDesde=vigente;salario.Origen=origen;salario.ContratoNominaId=contratoId;salario.Actualizado=RelojTh.Ahora;salario.ActualizadoPorId=nav.UsuarioId;
 }
 public async Task Guardar(SalarioEntrada x)
 {
  await Exigir(AccionPermiso.Editar);
  if(!ValorValido(x.SalarioBase)||!FechaValida(x.VigenteDesde)||string.IsNullOrWhiteSpace(x.Motivo)||x.Motivo.Length>500)throw new ReglaThException("Registra un salario no negativo con hasta dos decimales, una fecha vigente y el motivo del cambio.");
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  if(!await db.ThEmpleados.AnyAsync(e=>e.Id==x.EmpleadoId))throw new ReglaThException("Colaborador no encontrado.");
  var actual=await db.Set<ThSalario>().SingleOrDefaultAsync(s=>s.EmpleadoId==x.EmpleadoId);
  if(actual==null){if(!string.IsNullOrEmpty(x.Version))throw new ReglaThException("Recarga la información salarial.");actual=new(){EmpleadoId=x.EmpleadoId};db.Set<ThSalario>().Add(actual);}
  else th.Version(actual,x.Version);
  Cambiar(actual,x.SalarioBase!.Value,x.VigenteDesde!.Value,"Manual",null,x.Motivo.Trim());
  await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task<ResultadoSalarios> Sincronizar(){await Exigir(AccionPermiso.Editar);return await AplicarNomina(await origen.LeerSalarios());}
 public async Task<ResultadoSalarios> AplicarNomina(IReadOnlyCollection<SalarioNomina> datos)
 {
  await Exigir(AccionPermiso.Editar);
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  var empleados=await db.ThEmpleados.AsNoTracking().Include(e=>e.TipoIdentificacion).ToListAsync();var actuales=await db.Set<ThSalario>().ToDictionaryAsync(s=>s.EmpleadoId);
  static string Clave(string tipo,string doc)=>tipo.Trim().ToUpperInvariant()+"|"+doc.Trim().ToUpperInvariant();
  var grupos=datos.GroupBy(s=>Clave(s.TipoIdentificacion,s.NumeroIdentificacion)).ToDictionary(g=>g.Key,g=>g.ToList());
  var actualizados=0;var sinCoincidencia=0;var manuales=0;var porRevisar=0;
  foreach(var empleado in empleados)
  {
   if(!actuales.TryGetValue(empleado.Id,out var actual)){actual=new(){EmpleadoId=empleado.Id,Actualizado=RelojTh.Ahora,ActualizadoPorId=nav.UsuarioId};actuales.Add(empleado.Id,actual);db.Set<ThSalario>().Add(actual);}
   // Lo registrado en SIGAV, a mano o como aumento, es más reciente que el origen externo.
   if(actual.Origen is "Manual" or "Nómina SIGAV"){manuales++;continue;}
   if(!grupos.TryGetValue(Clave(empleado.TipoIdentificacion.codigo,empleado.NumeroIdentificacion),out var candidatos)){sinCoincidencia++;continue;}
   if(candidatos.Count!=1){porRevisar++;continue;}
   var fuente=candidatos[0];
   if(!ValorValido(fuente.SalarioBase)||!FechaValida(fuente.VigenteDesde)||!fuente.ContratoId.HasValue){porRevisar++;continue;}
   if(actual.SalarioBase==fuente.SalarioBase&&actual.VigenteDesde==fuente.VigenteDesde&&actual.Origen=="NOMINA_EXTERNA"&&actual.ContratoNominaId==fuente.ContratoId)continue;
   Cambiar(actual,fuente.SalarioBase!.Value,fuente.VigenteDesde!.Value,"NOMINA_EXTERNA",fuente.ContratoId,"Actualización desde el último contrato del origen de nómina.");actualizados++;
  }
  await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
  return new(empleados.Count,actuales.Values.Count(s=>s.SalarioBase.HasValue),actualizados,sinCoincidencia,manuales,porRevisar);
 }
}
