using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;

public class OrigenNominaService(IConfiguration config,IWebHostEnvironment env)
{
 private string Carpeta=>Path.Combine(env.ContentRootPath,"App_Data","Nomina");
 private IDataProtector Protector()
 {
  var provider=DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(Carpeta,"Claves")),builder=>{
   builder.SetApplicationName("Sigav.Nomina");if(OperatingSystem.IsWindows())builder.ProtectKeysWithDpapi();
  });
  return provider.CreateProtector("ConexionOrigenNomina.v1");
 }
 public async Task Configurar(string conexion)
 {
  var builder=new SqlConnectionStringBuilder(conexion);
  if(string.IsNullOrWhiteSpace(builder.DataSource)||string.IsNullOrWhiteSpace(builder.InitialCatalog))throw new ReglaThException("Indica el servidor y la base de nómina.");
  await using var cn=new SqlConnection(builder.ConnectionString);await cn.OpenAsync();
  await using var command=cn.CreateCommand();command.CommandText="SELECT TOP(0) e.identificacion,c.fecha_inicio_contrato,t.codigo FROM dbo.empleado e LEFT JOIN dbo.contratos c ON c.id_empleado=e.id LEFT JOIN dbo.tipo_identificacion t ON t.id=e.tipo_identificacion";
  await using(var reader=await command.ExecuteReaderAsync()){}
  Directory.CreateDirectory(Carpeta);await File.WriteAllTextAsync(Path.Combine(Carpeta,"conexion.protegida"),Protector().Protect(builder.ConnectionString));
 }
 private async Task<string> Conexion()
 {
  var configurada=config.GetConnectionString("OrigenNomina");if(!string.IsNullOrWhiteSpace(configurada))return configurada;
  var archivo=Path.Combine(Carpeta,"conexion.protegida");
  if(!File.Exists(archivo))throw new ReglaThException("Configura la conexión del origen de nómina antes de consultar colaboradores.");
  try{return Protector().Unprotect(await File.ReadAllTextAsync(archivo));}
  catch(CryptographicException){throw new ReglaThException("La conexión de nómina debe configurarse nuevamente con la cuenta que ejecuta SIGAV.");}
 }
 public async Task<SqlConnection> AbrirLectura(string servidor)
 {
  var builder=new SqlConnectionStringBuilder(await Conexion())
  {
   DataSource=servidor,ApplicationIntent=ApplicationIntent.ReadOnly,ConnectTimeout=15
  };
  var conexion=new SqlConnection(builder.ConnectionString);
  try{await conexion.OpenAsync();return conexion;}catch{await conexion.DisposeAsync();throw;}
 }
 public static string CodigoIdentificacion(string codigo)=>codigo.Trim().ToUpperInvariant() switch{"13"=>"CC","12"=>"TI","22"=>"CE","31"=>"NIT","41"=>"PA",var valor=>valor};
 public async Task<List<SalarioNomina>> LeerSalarios()
 {
  try{
   await using var cn=new SqlConnection(await Conexion());await cn.OpenAsync();await using var command=cn.CreateCommand();command.CommandTimeout=60;
   command.CommandText="""
    WITH Ultimos AS(
     SELECT t.codigo,e.identificacion,c.id,c.sueldo_basico,COALESCE(c.fecha_ultimo_aumento,c.fecha_inicio_contrato) AS vigente,
      ROW_NUMBER() OVER(PARTITION BY e.id ORDER BY c.fecha_inicio_contrato DESC,c.id DESC) AS fila
     FROM dbo.empleado e LEFT JOIN dbo.tipo_identificacion t ON t.id=e.tipo_identificacion
     LEFT JOIN dbo.contratos c ON c.id_empleado=e.id
    ) SELECT codigo,identificacion,id,sueldo_basico,vigente FROM Ultimos WHERE fila=1;
    """;
   var filas=new List<SalarioNomina>();await using var reader=await command.ExecuteReaderAsync();
   while(await reader.ReadAsync()){
    if(filas.Count>=10000)throw new ReglaThException("La consulta salarial supera diez mil personas. Revisa el alcance.");
    filas.Add(new(CodigoIdentificacion(reader.IsDBNull(0)?"":reader.GetString(0)),reader.IsDBNull(1)?"":reader.GetString(1).Trim(),reader.IsDBNull(3)?null:Convert.ToDecimal(reader.GetValue(3),CultureInfo.InvariantCulture),reader.IsDBNull(4)?null:DateOnly.FromDateTime(reader.GetDateTime(4)),reader.IsDBNull(2)?null:reader.GetInt32(2)));
   }
   return filas;
  }catch(SqlException){throw new ReglaThException("No fue posible consultar los salarios del origen de nómina. Revisa la conexión y los permisos de lectura.");}
 }
 public async Task<List<FilaColaborador>> Leer(bool incluirInactivos=false)
 {
  var filas=new List<FilaColaborador>();
  try{
   await using var cn=new SqlConnection(await Conexion());await cn.OpenAsync();
   await using var command=cn.CreateCommand();command.CommandTimeout=60;
   command.CommandText="""
    WITH Ultimos AS (
     SELECT e.id,e.identificacion,t.codigo AS tipo_identificacion,e.primer_nombre,e.segundo_nombre,e.primer_apellido,e.segundo_apellido,e.fecha_nacimiento,e.email,e.telefono,e.celular,e.direccion_de_residencia,e.deshabilitar AS empleado_inactivo,
      c.fecha_inicio_contrato,c.deshabilitar,c.fecha_liquidacion,
      ROW_NUMBER() OVER(PARTITION BY e.id ORDER BY c.fecha_inicio_contrato DESC,c.id DESC) AS fila
     FROM dbo.empleado e
     LEFT JOIN dbo.tipo_identificacion t ON t.id=e.tipo_identificacion
     LEFT JOIN dbo.contratos c ON c.id_empleado=e.id
    )
    SELECT tipo_identificacion,identificacion,primer_nombre,segundo_nombre,primer_apellido,segundo_apellido,fecha_nacimiento,fecha_inicio_contrato,email,
     COALESCE(NULLIF(LTRIM(RTRIM(telefono)),''),NULLIF(LTRIM(RTRIM(celular)),'')),direccion_de_residencia,deshabilitar,empleado_inactivo,fecha_liquidacion,id
    FROM Ultimos WHERE fila=1 AND (@incluir=1 OR (deshabilitar=0 AND empleado_inactivo=0 AND fecha_liquidacion IS NULL))
    ORDER BY primer_apellido,primer_nombre,identificacion;
    """;
   command.Parameters.AddWithValue("@incluir",incluirInactivos);
   await using var reader=await command.ExecuteReaderAsync();
   while(await reader.ReadAsync()){
    if(filas.Count>=10000)throw new ReglaThException("La consulta supera diez mil personas. Revisa el alcance de nómina.");
    string V(int i)=>reader.IsDBNull(i)?"":Convert.ToString(reader.GetValue(i),CultureInfo.InvariantCulture)?.Trim()??"";
    string F(int i)=>reader.IsDBNull(i)?"":Convert.ToDateTime(reader.GetValue(i),CultureInfo.InvariantCulture).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    filas.Add(new(){Fila=filas.Count+1,Campos=new(){["ORIGEN"]="NOMINA_EXTERNA",["ORIGENID"]=V(14),["ESTADOCONTRATO"]=V(11),["TIPOIDENTIFICACION"]=CodigoIdentificacion(V(0)),["NUMEROIDENTIFICACION"]=V(1),["NOMBRES"]=string.Join(" ",new[]{V(2),V(3)}.Where(s=>s.Length>0)),["APELLIDOS"]=string.Join(" ",new[]{V(4),V(5)}.Where(s=>s.Length>0)),["FECHANACIMIENTO"]=F(6),["FECHAINGRESO"]=F(7),["EMAIL"]=V(8),["TELEFONO"]=V(9),["DIRECCION"]=V(10),["ACTIVO"]=V(11)=="0"&&V(12)=="False"&&reader.IsDBNull(13)?"SI":"NO"}});
   }
  }catch(ReglaThException){throw;}
  catch(SqlException){throw new ReglaThException("No fue posible consultar el servidor del origen de nómina. Revisa conexión, base de datos y permisos de lectura.");}
  return filas;
 }
}
