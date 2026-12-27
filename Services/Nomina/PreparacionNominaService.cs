using System.Data;
using Sigav.Areas.Nomina.Models;
namespace Sigav.Services.Nomina;

public class PreparacionNominaService(NominaSp sql)
{
    public async Task<PreparacionNominaVista> Consultar(int? empresaId,int anio)
    {
        var datos=await sql.Ejecutar("usp_Nm_Preparacion",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio));
        var vista=new PreparacionNominaVista{Anio=anio};
        foreach(DataRow fila in datos.Tables[0].Rows)
        {
            var empresa=new NmEmpresa{Id=(int)fila["Id"],Nombre=(string)fila["Nombre"],Nit=(string)fila["Nit"],Activa=(bool)fila["Activa"]};vista.Empresas.Add(empresa);
            if((bool)fila["Seleccionada"])vista.Empresa=empresa;
        }
        foreach(DataRow fila in datos.Tables[1].Rows)vista.Controles.Add(new((string)fila["Nombre"],(bool)fila["Cumple"],(string)fila["Evidencia"]));
        return vista;
    }
}
