using System.Data;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Sigav.Services.TalentoHumano;

namespace Sigav.Services.Nomina;

public class ImportacionOrigenService(OrigenNominaService origen,NominaSp destino)
{
    public const string Servidor=@"26.1.90.101\SRVCCVC";
    // Lista cerrada: no se consultan cuentas, credenciales ni tablas de seguridad.
    public static readonly string[] Tablas=["tipo_identificacion","empleado","tipo_contratos","cargos","centros_de_costos","centros_de_trabajo","unidades_funcionales","tipo_de_vinculacion","eps","fondos_de_pension","fondos_de_cesantias","arl","cajas_de_compensacion","entidades_financieras","medios_pago","profesiones","tipos_de_ausencias","tipo_de_incapacidades","concepto","conceptos_base","conceptos_base_de_conceptos","conceptos_legales","grupos_de_conceptos","conceptos_contratos_empleados","contratos","contrato_centros_de_costos","parametros_anuales","parametros_anuales_horas","seguridad_social","retencion_en_la_fuente","periodos","apertura_periodo","nomina","nomina_empleados","nomina_empleados_conceptos","prestamos_y_libranzas","detalle_prestamos_y_libranzas","vacaciones_por_empleado","dias_disfrute_pendiente_por_empleado","detalle_dias_vacaciones","detalle_dias_ausencia_por_periodo","historico_contratos","historico_eps","historico_fondo_de_pension","saldos_para_liquidacion","provisiones_nomina","parafiscales_nomina","otros_conceptos_nomina","provisiones_de_vacaciones","detalle_provisiones_de_vacaciones","retencion_en_la_fuente_contratos","retencion_renta_exenta_anual_contratos","pagos_de_nomina","detalle_pagos_nomina","concepto_pagos_nomina"];

    public async Task<DataSet> ImportarConceptos()
    {
        await using var lectura=await origen.AbrirLectura(Servidor);
        await using var consulta=lectura.CreateCommand();consulta.CommandTimeout=120;
        consulta.CommandText="SELECT c.* FROM dbo.concepto c FOR JSON PATH,INCLUDE_NULL_VALUES;";
        var json=new StringBuilder();await using(var reader=await consulta.ExecuteReaderAsync())while(await reader.ReadAsync())json.Append(reader.GetString(0));
        return await destino.Ejecutar("usp_Nm_ImportarConceptosOrigen",NominaSp.P("@Confirmar",SqlDbType.Bit,true),NominaSp.P("@Datos",SqlDbType.NVarChar,json.Length==0?"[]":json.ToString(),-1));
    }

    public async Task<DataSet> Importar(Action<string>? progreso=null)
    {
        var registros=new List<object>();
        await using(var lectura=await origen.AbrirLectura(Servidor))
        {
            var disponibles=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using(var catalogo=lectura.CreateCommand())
            {
                catalogo.CommandText="SELECT o.name FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id WHERE s.name=N'dbo' AND o.type IN('U','V');";
                await using var reader=await catalogo.ExecuteReaderAsync();while(await reader.ReadAsync())disponibles.Add(reader.GetString(0));
            }
            foreach(var tabla in Tablas.Where(disponibles.Contains))
            {
                // Solo SELECT, nombres constantes de la lista anterior; no se ejecutan SP del origen.
                await using var consulta=lectura.CreateCommand();consulta.CommandTimeout=120;
                var filtro=tabla=="contratos"?" WHERE t.deshabilitar=0 AND t.fecha_liquidacion IS NULL":"";
                consulta.CommandText=$"SELECT t.* FROM dbo.[{tabla}] t{filtro} FOR JSON PATH,INCLUDE_NULL_VALUES;";
                var json=new StringBuilder();await using(var reader=await consulta.ExecuteReaderAsync())while(await reader.ReadAsync())json.Append(reader.GetString(0));
                using var datos=JsonDocument.Parse(json.Length==0?"[]":json.ToString());
                var claves=new Dictionary<string,int>(StringComparer.Ordinal);
                foreach(var fila in datos.RootElement.EnumerateArray())
                {
                    string? clave=null;
                    foreach(var campo in fila.EnumerateObject())if(campo.Name.Equals("id",StringComparison.OrdinalIgnoreCase))clave=campo.Value.ToString();
                    if(tabla=="centros_de_costos")clave=fila.GetProperty("idccosto").ToString();
                    if(tabla=="concepto_pagos_nomina")clave=fila.GetProperty("id_detalle_pagos_nomina")+":"+fila.GetProperty("id_concepto");
                    if(tabla=="saldos_para_liquidacion")clave=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(fila.GetRawText())));
                    if(string.IsNullOrWhiteSpace(clave))throw new ReglaNominaException($"La tabla {tabla} no tiene identificador estable. Se detuvo la extracción antes de escribir en SIGAV.");
                    if(claves.TryGetValue(clave,out var repetida))
                    {
                        if(tabla!="saldos_para_liquidacion")throw new ReglaNominaException($"La tabla {tabla} contiene identificadores repetidos. No se escribió en SIGAV.");
                        claves[clave]=repetida+1;clave+=":"+(repetida+1);
                    }
                    else claves[clave]=1;
                    registros.Add(new{Tabla=tabla,Clave=clave,Datos=fila.Clone()});
                }
                progreso?.Invoke($"Lectura {tabla}: {datos.RootElement.GetArrayLength()} registros.");
                if(registros.Count>250000)throw new ReglaNominaException("La extracción supera 250.000 registros. Divide el alcance antes de importar.");
            }
            // La periodicidad global del origen se incorpora de forma explícita, sin copiar sus otras configuraciones.
            await using var periodicidad=lectura.CreateCommand();periodicidad.CommandText="SELECT TOP(1) valor FROM dbo.parametros_generales WHERE parametro=N'tipo_de_nomina' ORDER BY id;";
            var valor=Convert.ToString(await periodicidad.ExecuteScalarAsync());
            registros.Add(new{Tabla="configuracion_importacion",Clave="periodicidad",Datos=JsonSerializer.SerializeToElement(new{Periodicidad=valor})});
        }
        progreso?.Invoke("Extracción de solo lectura completada. Incorporando en SIGAV Nómina.");
        return await destino.Ejecutar("usp_Nm_ImportarOrigenRemoto",NominaSp.P("@Servidor",SqlDbType.NVarChar,Servidor,128),NominaSp.P("@Datos",SqlDbType.NVarChar,NominaSp.Json(registros),-1));
    }
}
