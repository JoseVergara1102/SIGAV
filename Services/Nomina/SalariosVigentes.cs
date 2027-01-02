using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Nomina;

/// <summary>Salario fechado que rige en un contrato y el que tenía antes.</summary>
public record SalarioVigente(decimal Salario,DateOnly Desde,decimal Anterior);
public static class SalariosVigentes
{
    private class Fila{public int ContratoId{get;set;}public DateOnly Desde{get;set;}public decimal Salario{get;set;}public decimal Contrato{get;set;}}
    /// <summary>Solo devuelve los contratos con salario fechado: en los demás rige el del contrato. En los contratos terminados e inactivos se toma el que regía al terminar.</summary>
    public static async Task<Dictionary<int,SalarioVigente>> SalariosVigentesAsync(this SigavNominaContext db,IReadOnlyCollection<int>? contratos=null)
    {
        var hoy=DateOnly.FromDateTime(DateTime.Today);
        var consulta=db.Database.SqlQuery<Fila>($"SELECT s.ContratoId,s.Desde,s.Salario,c.Salario Contrato FROM dbo.NmSalarioVigencia s JOIN dbo.NmContrato c ON c.Id=s.ContratoId WHERE s.Desde<=CASE WHEN c.Activo=0 AND c.Fin<{hoy} THEN c.Fin ELSE {hoy} END");
        if(contratos!=null)consulta=consulta.Where(f=>contratos.Contains(f.ContratoId));
        return (await consulta.ToListAsync()).GroupBy(f=>f.ContratoId).ToDictionary(g=>g.Key,g=>
        {
            var filas=g.OrderByDescending(f=>f.Desde).ToList();
            return new SalarioVigente(filas[0].Salario,filas[0].Desde,filas.Count>1?filas[1].Salario:filas[0].Contrato);
        });
    }
}
