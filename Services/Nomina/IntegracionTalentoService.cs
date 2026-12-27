using System.Data;


namespace Sigav.Services.Nomina;

public class IntegracionTalentoService(NominaSp procesos)
{
    public Task<DataSet> Consultar(string? q = null, int pagina = 1, int? empleadoId = null) =>
        procesos.Ejecutar("usp_Nm_ConsultarTalento", NominaSp.P("@Q", SqlDbType.NVarChar, q, 150),
            NominaSp.P("@Pagina", SqlDbType.Int, pagina), NominaSp.P("@EmpleadoId", SqlDbType.Int, empleadoId));

    public Task<DataSet> Incorporar(int? empleadoId = null) => procesos.Ejecutar("usp_Nm_IncorporarTalento",
        NominaSp.P("@EmpleadoId", SqlDbType.Int, empleadoId));

}
