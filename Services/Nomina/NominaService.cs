using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using System.Data;

namespace Sigav.Services.Nomina;

public class ReglaNominaException(string mensaje) : Exception(mensaje);

public class NominaService(SigavNominaContext db,NominaSp procesos)
{
    public async Task<InicioNominaVista> Inicio()
    {
        var datos=await procesos.Ejecutar("usp_Nm_Inicio");var resumen=datos.Tables[0].Rows[0];
        var vista=new InicioNominaVista{Empresas=(int)resumen["Empresas"],Empleados=(int)resumen["Empleados"],Contratos=(int)resumen["Contratos"],PeriodosAbiertos=(int)resumen["PeriodosAbiertos"],Conceptos=(int)resumen["Conceptos"],Novedades=(int)resumen["Novedades"]};
        foreach(DataRow fila in datos.Tables[1].Rows)vista.Periodos.Add(new(){Id=(int)fila["Id"],Codigo=(string)fila["Codigo"],Nombre=(string)fila["Nombre"],Inicio=DateOnly.FromDateTime((DateTime)fila["Inicio"]),Fin=DateOnly.FromDateTime((DateTime)fila["Fin"]),Estado=(string)fila["Estado"],EmpresaId=(int)fila["EmpresaId"],Empresa=new(){Id=(int)fila["EmpresaId"],Nombre=(string)fila["Empresa"]}});
        return vista;
    }
    public async Task Guardar<T>(T dato,bool editar)where T:class,IRegistroNm
    {
        var metadatos=db.Model.FindEntityType(typeof(T))??throw new InvalidOperationException("Entidad de Nómina inválida.");
        var campos=metadatos.GetProperties().Where(p=>p.Name is not("Id" or "Version")).ToDictionary(p=>p.Name,p=>typeof(T).GetProperty(p.Name)!.GetValue(dato));
        var resultado=await procesos.Ejecutar("usp_Nm_GuardarRegistro",
            NominaSp.P("@Entidad",SqlDbType.NVarChar,typeof(T).Name,80),NominaSp.P("@Datos",SqlDbType.NVarChar,NominaSp.Json(campos),-1),
            NominaSp.P("@Id",SqlDbType.Int,editar?dato.Id:0),NominaSp.P("@Version",SqlDbType.Binary,dato.Version is {Length:8}?dato.Version:null,8));
        dato.Id=(int)resultado.Tables[0].Rows[0]["Id"];dato.Version=(byte[])resultado.Tables[0].Rows[0]["Version"];
    }
    public async Task CambiarPeriodo(int id,byte[] version,string accion)=>_ = await procesos.Ejecutar("usp_Nm_CambiarPeriodo",
        NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Accion",SqlDbType.NVarChar,accion,20));
}
