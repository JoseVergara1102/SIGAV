using System.Data;
using System.Globalization;
using Sigav.Areas.TalentoHumano.Models;

namespace Sigav.Areas.Nomina.Models;

/// <summary>Pasa a Excel el resultado de usp_Nm_ArchivoNomina, con los valores como números y los cambiados a mano resaltados.</summary>
public static class ArchivoNomina
{
    public static void Llenar(ReporteInstitucional reporte,DataTable tabla)
    {
        var columnas=tabla.Columns.Cast<DataColumn>().ToList();reporte.Columnas=columnas.Select(c=>c.ColumnName).ToList();
        for(var i=0;i<columnas.Count;i++)if(columnas[i].DataType==typeof(decimal))reporte.Numericas.Add(i);
        foreach(DataRow fila in tabla.Rows)
        {
            var n=reporte.Filas.Count;reporte.Filas.Add(columnas.Select(c=>fila[c] is decimal d?d.ToString("0.####",CultureInfo.InvariantCulture):fila[c]?.ToString()??"").ToList());
            if((fila["Cambiado a mano"] as string) is not {Length:>0} marca)continue;
            // El vertical marca el valor de la fila; el horizontal nombra las columnas cambiadas.
            var cambiadas=tabla.Columns.Contains("Valor")?["Valor"]:marca.Split(", ");
            foreach(var nombre in cambiadas)if(reporte.Columnas.IndexOf(nombre) is >=0 and var c)reporte.Resaltadas.Add((n,c));
            reporte.Resaltadas.Add((n,reporte.Columnas.IndexOf("Cambiado a mano")));
        }
    }
}
