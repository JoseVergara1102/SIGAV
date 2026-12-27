using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
namespace Sigav.Services.Tickets;
public static class ControlDependenciasTicket
{
    public static async Task Bloquear(SigavSeguridadContext db)
    {
        if(db.Database.CurrentTransaction==null)throw new InvalidOperationException("La gestión de dependencias requiere una transacción.");
        await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'Sigav.MesaServicio.Relaciones',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=10000; IF @r<0 THROW 50001,N'No se pudo reservar el proceso. Intenta nuevamente.',1;");
    }
    public static Task<bool> Incompletas(SigavSeguridadContext db,int principalId)=>db.TkRelacionesTicket.AnyAsync(r=>r.PrincipalId==principalId&&r.Activa&&r.Obligatoria&&r.Relacionado.Estado!=EstadosTicket.Resuelto&&r.Relacionado.Estado!=EstadosTicket.Cerrado);
}
