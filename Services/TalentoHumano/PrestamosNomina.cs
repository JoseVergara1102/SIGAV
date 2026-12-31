using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;
/// <summary>Un préstamo aprobado en Talento Humano se descuenta en Nómina, y lo descontado allá aparece aquí como abono.</summary>
public static class PrestamosNomina
{
 /// <summary>Se llama dentro de la transacción que cambió el préstamo: si Nómina rechaza el cambio, no se guarda nada.</summary>
 public static async Task Sincronizar(SigavSeguridadContext db,int empleadoId,int usuarioId)
 {
  try{await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_Nm_SincronizarPrestamos @UsuarioId={usuarioId},@EmpleadoId={empleadoId}");}
  catch(SqlException ex)when(ex.Number is >=51000 and <52000){throw new ReglaThException(ex.Errors[0].Message);}
 }
 public class Descuento{public int Id{get;set;}public string Contrato{get;set;}="";public string Concepto{get;set;}="";public bool Activa{get;set;}public decimal Reservado{get;set;}}
 public class Cuota{public string Periodo{get;set;}="";public decimal Valor{get;set;}public string Estado{get;set;}="";}
 public static Task<Descuento?> Consultar(SigavSeguridadContext db,int prestamoId)=>db.Database.SqlQuery<Descuento>($"SELECT o.Id,c.Numero Contrato,k.Codigo+N' · '+k.Nombre Concepto,o.Activa,ISNULL((SELECT SUM(q.Valor) FROM dbo.NmCuotaPeriodo q WHERE q.ObligacionId=o.Id AND q.Estado=N'Reservada'),0) Reservado FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId JOIN dbo.NmConcepto k ON k.Id=o.ConceptoId WHERE o.PrestamoId={prestamoId}").SingleOrDefaultAsync();
 public static Task<List<Cuota>> Cuotas(SigavSeguridadContext db,int prestamoId)=>db.Database.SqlQuery<Cuota>($"SELECT p.Nombre Periodo,q.Valor,q.Estado FROM dbo.NmCuotaPeriodo q JOIN dbo.NmObligacion o ON o.Id=q.ObligacionId JOIN dbo.NmPeriodo p ON p.Id=q.PeriodoId WHERE o.PrestamoId={prestamoId} AND q.Estado<>N'Cancelada' ORDER BY p.Inicio").ToListAsync();
}
