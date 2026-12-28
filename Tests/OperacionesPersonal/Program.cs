using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Data;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development"});
builder.Logging.ClearProviders();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();await using var scope=app.Services.CreateAsyncScope();
var db=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
var connectionString=db.Database.GetConnectionString();var target=new SqlConnectionStringBuilder(connectionString);
if(!target.DataSource.Equals("lpc:DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase)&&!target.DataSource.Equals("DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La instancia no corresponde al destino local autorizado.");
if(!target.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La base no corresponde a Nómina.");
await using var cn=new SqlConnection(connectionString);await cn.OpenAsync();
var apply=args.Contains("--aplicar");
var sql=apply?await File.ReadAllTextAsync(Path.Combine(root,"Database","DesactivarColaboradoresSinContratoActivo.sql")):"""
SELECT (SELECT COUNT(*) FROM dbo.NmEmpleado) Total,
 (SELECT COUNT(*) FROM dbo.NmEmpleado WHERE Activo=1) Activos,
 (SELECT COUNT(*) FROM dbo.NmEmpleado e WHERE Activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato c WHERE c.EmpleadoId=e.Id AND c.Activo=1 AND c.Anulado=0)) PorDesactivar,
 (SELECT COUNT(*) FROM dbo.NmEmpleado e WHERE Activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato c WHERE c.EmpleadoId=e.Id)) SinContrato,
 (SELECT COUNT(DISTINCT EmpleadoId) FROM dbo.NmContrato WHERE Activo=1 AND Anulado=0) ConContratoActivo;
""";
await using var cmd=new SqlCommand(sql,cn){CommandTimeout=120};await using var rd=await cmd.ExecuteReaderAsync();
do{while(await rd.ReadAsync())Console.WriteLine(string.Join("; ",Enumerable.Range(0,rd.FieldCount).Select(i=>rd.GetName(i)+"="+rd.GetValue(i))));}while(await rd.NextResultAsync());
