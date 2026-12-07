using System.Data.Common;
using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class ErroresDatos
{
    public static bool EsError(Exception ex) => ex is DbException or DbUpdateException or TimeoutException
        || ex is InvalidOperationException { InnerException: DbException };
}
