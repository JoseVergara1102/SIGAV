using Sigav.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.EventLog;
var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    // Aislar las claves locales de las de otras aplicaciones y perfiles de Windows.
    builder.Services.AddDataProtection()
        .SetApplicationName("SigavCCV")
        .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtection")));
    if (OperatingSystem.IsWindows())
        builder.Logging.AddFilter<EventLogLoggerProvider>((_, _) => false);
}
builder.Services.AddSeguridadSigav(builder.Configuration);
// Solo la aplicación lee el buzón de facturas; los sitios de prueba no lo registran.
builder.Services.AddHostedService<Sigav.Services.Contabilidad.RadianWorker>();
var app = builder.Build();
if(args.Contains("--preparar-mesa-servicios"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorMesaServicios.Preparar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Mejoras de la mesa de servicios preparadas en la base local de trabajo.");return;
}
if(args.Contains("--preparar-integracion-servicios"))
{
    using var scope=app.Services.CreateScope();await InicializadorIntegracionMesa.Preparar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Mesa de servicios integrada con las cinco áreas de atención.");return;
}
if(args.Contains("--cargar-maestros-inventario"))
{
    var posicion=Array.IndexOf(args,"--archivo");if(posicion<0||posicion+1>=args.Length)throw new InvalidOperationException("Indica --archivo con el paquete local de maestros.");
    using var scope=app.Services.CreateScope();var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var inventario=scope.ServiceProvider.GetRequiredService<SigavInventarioContext>();
    var actorId=await seguridad.Usuarios.AsNoTracking().Where(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado).Select(u=>u.idCliente).SingleAsync();
    var resumen=await Sigav.Services.Inventario.CargaMaestrosInventario.Ejecutar(inventario,actorId,args[posicion+1],args.Contains("--aplicar"),Guid.NewGuid());
    Console.WriteLine(args.Contains("--aplicar")?"Carga manual de maestros aplicada en SigavInventario.":"Simulación de carga terminada; registros revertidos.");Console.WriteLine(resumen);return;
}
if(args.Contains("--preparar-existencias-inventario"))
{
    using var scope=app.Services.CreateScope();await InicializadorInventario.PrepararExistencias(scope.ServiceProvider.GetRequiredService<SigavInventarioContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Consulta y carga local de existencias preparadas en SigavInventario.");return;
}
if(args.Contains("--cargar-existencias-inventario"))
{
    var posicion=Array.IndexOf(args,"--archivo");if(posicion<0||posicion+1>=args.Length)throw new InvalidOperationException("Indica --archivo con el paquete local de existencias.");
    using var scope=app.Services.CreateScope();var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    var actorId=await seguridad.Usuarios.AsNoTracking().Where(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado).Select(u=>u.idCliente).SingleAsync();
    Console.WriteLine(await Sigav.Services.Inventario.CargaExistenciasInventario.Ejecutar(scope.ServiceProvider.GetRequiredService<SigavInventarioContext>(),actorId,args[posicion+1],args.Contains("--aplicar")));return;
}
if(args.Contains("--cargar-compras-inventario"))
{
    var posicion=Array.IndexOf(args,"--archivo");if(posicion<0||posicion+1>=args.Length)throw new InvalidOperationException("Indica --archivo con el paquete local del historial de compras.");
    using var scope=app.Services.CreateScope();var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    var actorId=await seguridad.Usuarios.AsNoTracking().Where(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado).Select(u=>u.idCliente).SingleAsync();
    Console.WriteLine(await Sigav.Services.Inventario.CargaComprasInventario.Ejecutar(scope.ServiceProvider.GetRequiredService<SigavInventarioContext>(),actorId,args[posicion+1],args.Contains("--aplicar")));return;
}
if(args.Contains("--cargar-referencias-inventario"))
{
    var posicion=Array.IndexOf(args,"--archivo");if(posicion<0||posicion+1>=args.Length)throw new InvalidOperationException("Indica --archivo con el paquete local de costos y entregas.");
    using var scope=app.Services.CreateScope();var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    var actorId=await seguridad.Usuarios.AsNoTracking().Where(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado).Select(u=>u.idCliente).SingleAsync();
    Console.WriteLine(await Sigav.Services.Inventario.CargaReferenciasInventario.Ejecutar(scope.ServiceProvider.GetRequiredService<SigavInventarioContext>(),actorId,args[posicion+1],args.Contains("--aplicar")));return;
}
if(args.Contains("--preparar-contabilidad"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorContabilidad.Preparar(scope.ServiceProvider.GetRequiredService<SigavContabilidadContext>(),scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Contabilidad preparada en SigavContabilidad.");return;
}
if(args.Contains("--cargar-contabilidad"))
{
    string Valor(string clave,string mensaje){var i=Array.IndexOf(args,clave);return i>=0&&i+1<args.Length?args[i+1]:throw new InvalidOperationException(mensaje);}
    using var scope=app.Services.CreateScope();var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    var actorId=await seguridad.Usuarios.AsNoTracking().Where(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado).Select(u=>u.idCliente).SingleAsync();
    var resumen=await Sigav.Services.Contabilidad.CargaContabilidad.Ejecutar(scope.ServiceProvider.GetRequiredService<SigavContabilidadContext>(),actorId,Valor("--origen","Indica --origen con la base contable de origen."),Valor("--nit","Indica --nit con la identificación de la empresa."),args.Contains("--aplicar"),Console.WriteLine);
    Console.WriteLine(args.Contains("--aplicar")?"Carga contable aplicada en SigavContabilidad.":"Simulación terminada; nada quedó registrado.");Console.WriteLine(resumen);return;
}
if(args.Contains("--preparar-inventario"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorInventario.Preparar(scope.ServiceProvider.GetRequiredService<SigavInventarioContext>(),scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Inventario preparado en SigavInventario. Permisos y organización institucional en SigavSeguridad.");return;
}
if(args.Contains("--ajustar-nomina-2027"))
{
    using var scope=app.Services.CreateScope();var servicios=scope.ServiceProvider;var nomina=servicios.GetRequiredService<SigavNominaContext>();var seguridad=servicios.GetRequiredService<SigavSeguridadContext>();
    await InicializadorNominaMensual.Preparar(nomina,seguridad,app.Environment.ContentRootPath);
    var empresas=await nomina.Empresas.Where(e=>e.Activa).Select(e=>e.Id).ToListAsync();
    if(empresas.Count!=1)throw new InvalidOperationException("El ajuste requiere seleccionar la empresa desde Normativa de nómina.");
    var admin=await seguridad.Usuarios.SingleAsync(u=>u.usuario=="admin");
    servicios.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"MantenimientoLocal"))};
    await servicios.GetRequiredService<Sigav.Services.Nomina.NominaSp>().Ejecutar("usp_Nm_AplicarPrivada2027",Sigav.Services.Nomina.NominaSp.P("@EmpresaId",System.Data.SqlDbType.Int,empresas[0]));
    await servicios.GetRequiredService<Sigav.Services.Nomina.NominaSp>().Ejecutar("usp_Nm_CompletarReglas2027",Sigav.Services.Nomina.NominaSp.P("@EmpresaId",System.Data.SqlDbType.Int,empresas[0]));
    Console.WriteLine("Parámetros y reglas privadas 2027 preparados; mínimo y transporte oficiales. El perfil tributario y la UVT requieren verificación. Se conserva el histórico contractual y el origen externo.");return;
}
if(args.Contains("--preparar-nomina-mensual"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorNominaMensual.Preparar(scope.ServiceProvider.GetRequiredService<SigavNominaContext>(),scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Nómina mensual preparada en las bases de trabajo del proyecto. El origen externo no se modificó.");return;
}
if(args.Contains("--trasladar-nomina"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorTrasladoNomina.Ejecutar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),scope.ServiceProvider.GetRequiredService<SigavContabilidadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Nómina y Talento Humano operan en SigavSeguridad; Contabilidad consulta la nómina desde allí. SigavNomina no se modificó.");return;
}
if(args.Contains("--unificar-maestros-personal"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorMaestrosCompartidos.Preparar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Maestros de personal compartidos: Talento Humano consulta colaboradores, cargos y contratos desde Nómina. No se modificó el origen externo.");return;
}
if(args.Contains("--importar-datos-sisma"))
{
    using var scope=app.Services.CreateScope();var servicios=scope.ServiceProvider;
    var admin=await servicios.GetRequiredService<SigavSeguridadContext>().Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado);
    await InicializadorBaseNomina.PrepararUbicacion(servicios.GetRequiredService<SigavNominaContext>(),app.Environment.ContentRootPath);
    servicios.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"MantenimientoLocal"))};
    var r=(await servicios.GetRequiredService<Sigav.Services.Nomina.NominaSp>().Ejecutar("usp_Nm_ImportarUbicacionOrigen")).Tables[0].Rows[0];
    Console.WriteLine($"Colaboradores con contrato activo: {r["Revisados"]}. Actualizados: {r["Actualizados"]}. Sin residencia: {r["SinResidencia"]}. Sin municipio de nacimiento: {r["SinNacimiento"]}. Diferentes al origen (se conservan): {r["Diferentes"]}.");
    var a=(await servicios.GetRequiredService<Sigav.Services.Nomina.NominaSp>().Ejecutar("usp_Nm_ImportarAfiliacionesOrigen")).Tables[0].Rows[0];
    Console.WriteLine($"Contratos activos: {a["Contratos"]}. Sin contrato en SIGAV: {a["SinContratoSigav"]}. Contratos completados: {a["ContratosActualizados"]}. Cargos asignados a la ficha: {a["Cargos"]}. Entidades con código o NIT: {a["Entidades"]}. Afiliaciones diferentes (se conservan): {a["Diferentes"]}. Cargos diferentes (se conservan): {a["CargosDiferentes"]}.");
    var d=(await servicios.GetRequiredService<Sigav.Services.Nomina.NominaSp>().Ejecutar("usp_Nm_ImportarDatosPersonalesOrigen")).Tables[0].Rows[0];
    Console.WriteLine($"Datos personales revisados: {d["Revisados"]}. Actualizados: {d["Actualizados"]}. Sin profesión: {d["SinProfesion"]}. Sin nivel de estudio: {d["SinNivel"]}. Sin estado civil: {d["SinEstadoCivil"]}. Sin tipo de sangre: {d["SinSangre"]}. Diferentes al origen (se conservan): {d["Diferentes"]}.");return;
}
if(args.Contains("--importar-origen-remoto")||args.Contains("--reprocesar-origen-local"))
{
    using var scope=app.Services.CreateScope();var servicios=scope.ServiceProvider;
    var seguridad=servicios.GetRequiredService<SigavSeguridadContext>();var nomina=servicios.GetRequiredService<SigavNominaContext>();
    var admin=await seguridad.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado);
    await InicializadorBaseNomina.Preparar(nomina,seguridad,app.Environment.ContentRootPath);
    servicios.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"MantenimientoLocal"))};
    var resultado=args.Contains("--reprocesar-origen-local")
        ? await servicios.GetRequiredService<Sigav.Services.Nomina.NominaSp>().Ejecutar("usp_Nm_ReprocesarOrigenLocal")
        : await servicios.GetRequiredService<Sigav.Services.Nomina.ImportacionOrigenService>().Importar(Console.WriteLine);
    var resumen=resultado.Tables.Cast<System.Data.DataTable>().Select(t=>t.Rows.Cast<System.Data.DataRow>().Select(r=>t.Columns.Cast<System.Data.DataColumn>().ToDictionary(c=>c.ColumnName,c=>r[c] is DBNull?null:r[c])).ToList()).ToList();
    var carpeta=Path.Combine(app.Environment.ContentRootPath,"artifacts","origen-remoto");Directory.CreateDirectory(carpeta);
    await File.WriteAllTextAsync(Path.Combine(carpeta,"resultado.json"),System.Text.Json.JsonSerializer.Serialize(resumen,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
    foreach(System.Data.DataRow fila in resultado.Tables[0].Rows)Console.WriteLine($"{fila["Entidad"]}: {fila["Incorporados"]} incorporados.");
    Console.WriteLine("Importación completada en SIGAV Nómina. Origen consultado exclusivamente en lectura.");return;
}
if(args.Contains("--inspeccionar-origen-remoto"))
{
    using var scope=app.Services.CreateScope();
    await using var origen=await scope.ServiceProvider.GetRequiredService<Sigav.Services.TalentoHumano.OrigenNominaService>().AbrirLectura(@"26.1.90.101\SRVCCVC");
    await using var consulta=origen.CreateCommand();
    consulta.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) Servidor,DB_NAME() Base; SELECT t.name Tabla,c.name Columna,ty.name Tipo,c.max_length Longitud FROM sys.objects t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE t.type IN('U','V') ORDER BY t.name,c.column_id; SELECT t.name Tabla,SUM(p.rows) Filas FROM sys.tables t JOIN sys.partitions p ON p.object_id=t.object_id AND p.index_id IN(0,1) GROUP BY t.name; SELECT modalidad_de_remuneracion,tipo_de_salario,tipo_de_cuenta,deshabilitar,horas_mes,COUNT(*) Contratos,MIN(sueldo_basico) SalarioMinimo FROM dbo.contratos GROUP BY modalidad_de_remuneracion,tipo_de_salario,tipo_de_cuenta,deshabilitar,horas_mes; SELECT id,codigo,descripcion FROM dbo.tipo_contratos; SELECT id_centro_de_costo,COUNT(*) Contratos FROM dbo.contratos GROUP BY id_centro_de_costo; SELECT parametro,valor FROM dbo.parametros_generales WHERE parametro LIKE '%nomina%' OR parametro LIKE '%empresa%' OR parametro LIKE '%nit%';";
    await using var lector=await consulta.ExecuteReaderAsync();await lector.ReadAsync();Console.WriteLine($"Origen de lectura: {lector.GetString(0)} / base configurada en la conexión protegida");
    await lector.NextResultAsync();var esquema=new List<object>();
    while(await lector.ReadAsync())esquema.Add(new{Tabla=lector.GetString(0),Columna=lector.GetString(1),Tipo=lector.GetString(2),Longitud=lector.GetInt16(3)});
    var carpeta=Path.Combine(app.Environment.ContentRootPath,"artifacts","origen-remoto");Directory.CreateDirectory(carpeta);
    await File.WriteAllTextAsync(Path.Combine(carpeta,"esquema.json"),System.Text.Json.JsonSerializer.Serialize(esquema));
    var perfiles=new List<object>();
    while(await lector.NextResultAsync())
    {
        var filas=new List<Dictionary<string,object?>>();
        while(await lector.ReadAsync()){var fila=new Dictionary<string,object?>();for(var i=0;i<lector.FieldCount;i++)fila[lector.GetName(i)]=lector.IsDBNull(i)?null:lector.GetValue(i);filas.Add(fila);}
        perfiles.Add(filas);
    }
    await File.WriteAllTextAsync(Path.Combine(carpeta,"perfiles.json"),System.Text.Json.JsonSerializer.Serialize(perfiles));
    await lector.DisposeAsync();
    await using var equivalencias=origen.CreateCommand();equivalencias.CommandText="SELECT o.name,m.definition FROM sys.sql_modules m JOIN sys.objects o ON o.object_id=m.object_id WHERE (m.definition LIKE '%tipo_de_cuenta%' AND m.definition LIKE '%ahorro%') OR (m.definition LIKE '%tipo_de_salario%' AND m.definition LIKE '%integral%');";
    await using var definiciones=await equivalencias.ExecuteReaderAsync();var textos=new List<string>();
    while(await definiciones.ReadAsync())textos.Add(definiciones.GetString(0)+"\n"+definiciones.GetString(1));
    await File.WriteAllTextAsync(Path.Combine(carpeta,"equivalencias.txt"),string.Join("\n\n",textos));
    Console.WriteLine($"Esquema de lectura guardado: {esquema.Count} columnas.");return;
}
if(args.Contains("--importar-conceptos-origen"))
{
    using var scope=app.Services.CreateScope();
    var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    var nomina=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
    var admin=await seguridad.Usuarios.AsNoTracking().Include(u=>u.Rol)
        .SingleAsync(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado);
    await InicializadorBaseNomina.Preparar(nomina,seguridad,app.Environment.ContentRootPath);
    scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext
    {
        User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
            new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"MantenimientoLocal"))
    };
    var resultado=await scope.ServiceProvider.GetRequiredService<Sigav.Services.Nomina.ImportacionOrigenService>().ImportarConceptos();
    var fila=resultado.Tables[0].Rows[0];
    Console.WriteLine($"Conceptos ORIGEN: {fila["Origen"]} en origen, {fila["Incorporados"]} incorporados, {fila["Conservados"]} existentes conservados; {fila["Devengos"]} devengos y {fila["Deducciones"]} deducciones. Configuración original archivada; fórmulas pendientes de adaptación.");
    return;
}
if(args.Contains("--incorporar-talento-nomina"))
{
    using var scope=app.Services.CreateScope();
    var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    var nomina=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
    var admin=await seguridad.Usuarios.AsNoTracking().Include(u=>u.Rol)
        .SingleAsync(u=>u.usuario=="admin"&&u.estado&&u.Rol.nombre=="Administrador"&&u.Rol.estado);
    await InicializadorBaseNomina.Preparar(nomina,seguridad,app.Environment.ContentRootPath);
    scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext
    {
        User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
            new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,admin.idCliente.ToString())},"MantenimientoLocal"))
    };
    var fila=(await scope.ServiceProvider.GetRequiredService<Sigav.Services.Nomina.IntegracionTalentoService>().Incorporar()).Tables[0].Rows[0];
    Console.WriteLine($"Talento Humano incorporado a Nómina: {fila["Empleados"]} empleados y {fila["Catalogos"]} catálogos nuevos. Registros existentes conservados; contratos y soportes disponibles para revisión.");
    return;
}
if(args.Contains("--documentar-nomina"))
{
    var carpeta=Path.Combine(app.Environment.ContentRootPath,"Docs");Directory.CreateDirectory(carpeta);
    await File.WriteAllTextAsync(Path.Combine(carpeta,"Nomina-Produccion.md"),Sigav.Services.Nomina.DocumentacionNomina.GenerarMarkdown());
    Console.WriteLine("Alcance funcional de Nómina documentado en Docs/Nomina-Produccion.md.");return;
}
if(args.Contains("--preparar-base-nomina")||args.Contains("--generar-base-nomina"))
{
    using var scope=app.Services.CreateScope();var nomina=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
    if(args.Contains("--generar-base-nomina"))await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","BaseNomina.sql"),InicializadorBaseNomina.Esquema(nomina));
    if(args.Contains("--preparar-base-nomina"))await InicializadorBaseNomina.Preparar(nomina,scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Base de Nómina: operación completada. Datos y accesos en SigavSeguridad.");return;
}
if(args.Contains("--preparar-modulos") || args.Contains("--preparar-sigav-nomina"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorSigavNomina.Preparar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Módulos y permisos preparados en SigavSeguridad.");return;
}
if(args.Contains("--actualizar-salarios-th"))
{
 using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
 await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarSalariosTalento.sql"),InicializadorSalariosTalento.Generar(db));
 await InicializadorSalariosTalento.Actualizar(db,app.Environment.ContentRootPath);
 Console.WriteLine("Tablas, procedimientos y permisos salariales preparados. No se modificaron salarios ni colaboradores.");return;
}
if(args.Contains("--preparar-grupos-responsables"))
{
 using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
 await using var tx=await db.Database.BeginTransactionAsync();
 foreach(var sql in new[]{await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarResponsableGenerico.sql")),ProcedimientosActivoFijo.Generar(db.Model,[typeof(Sigav.Areas.ActivoFijo.Models.AfGrupoResponsable)])})
  await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,sql);
 await tx.CommitAsync();Console.WriteLine("Grupos responsables: catálogo y procedimientos preparados.");return;
}
if(args.Contains("--preparar-turnos"))
{
 using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
 await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarTurnosTalento.sql"),InicializadorTurnosTalento.Generar(db));
 await InicializadorTurnosTalento.Actualizar(db,scope.ServiceProvider.GetRequiredService<SigavNominaContext>(),app.Environment.ContentRootPath);
 Console.WriteLine("Tipos de turno, reglas y procedimientos preparados. No se modificaron turnos ni novedades.");return;
}
if(args.Contains("--configurar-origen-nomina"))
{
 using var scope=app.Services.CreateScope();
 var conexion=Environment.GetEnvironmentVariable("SIGAV_NOMINA_CONNECTION");
 if(string.IsNullOrWhiteSpace(conexion))throw new InvalidOperationException("Define SIGAV_NOMINA_CONNECTION para configurar el origen.");
 await scope.ServiceProvider.GetRequiredService<Sigav.Services.TalentoHumano.OrigenNominaService>().Configurar(conexion);
 Console.WriteLine("Conexión del origen de nómina validada y guardada de forma protegida en App_Data. No se modificaron colaboradores.");return;
}
if(args.Contains("--revisar-origen-nomina"))
{
 using var scope=app.Services.CreateScope();var servicios=scope.ServiceProvider;var db=servicios.GetRequiredService<SigavSeguridadContext>();
 var actor=await db.Usuarios.AsNoTracking().Where(u=>u.estado&&u.Rol.nombre=="Administrador").Select(u=>new{u.idCliente,u.usuario}).FirstAsync();
 servicios.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([new(System.Security.Claims.ClaimTypes.NameIdentifier,actor.idCliente.ToString()),new(System.Security.Claims.ClaimTypes.Name,actor.usuario)],"RevisionLocal"))};
 var importador=servicios.GetRequiredService<Sigav.Services.TalentoHumano.ImportacionColaboradoresService>();var reportes=servicios.GetRequiredService<Sigav.Services.TalentoHumano.TalentoHumanoService>();var excel=servicios.GetRequiredService<Sigav.Services.TalentoHumano.ExcelThService>();
 var carpeta=Path.Combine(app.Environment.ContentRootPath,"artifacts","nomina-validacion");Directory.CreateDirectory(carpeta);
 var resumen=new List<object>();
 foreach(var incluir in new[]{false,true}){
  var consulta=await importador.ConsultarNuevosNomina(incluir);var reporte=await reportes.Reporte("Colaboradores nuevos del origen de nómina",incluir?"Incluye retirados; revisar antes de incorporar":"Solo activos según el último contrato");
  reporte.Columnas=Sigav.Services.TalentoHumano.ImportacionColaboradoresService.Columnas.ToList();reporte.Filas=consulta.Filas.Select(f=>reporte.Columnas.Select(c=>f.Campos.GetValueOrDefault(Sigav.Services.TalentoHumano.RelojTh.Normalizar(c),"")).ToList()).ToList();
  var archivo=incluir?"faltantes-incluye-retirados.xlsx":"faltantes-activos.xlsx";var contenidoExcel=await excel.Crear(reporte,false,true);
  if(consulta.Filas.Count>0&&excel.Leer(contenidoExcel,Sigav.Services.TalentoHumano.ImportacionColaboradoresService.Columnas.Select(Sigav.Services.TalentoHumano.RelojTh.Normalizar).ToArray()).Count!=consulta.Filas.Count)throw new InvalidOperationException("El archivo generado no contiene todas las filas de la consulta.");
  await File.WriteAllBytesAsync(Path.Combine(carpeta,archivo),contenidoExcel);
  var resultado=new{IncluyeInactivos=incluir,consulta.Consultados,consulta.Omitidos,Nuevos=consulta.Filas.Count,Listos=consulta.Filas.Count(f=>f.Errores.Count==0),ConErrores=consulta.Filas.Count(f=>f.Errores.Count>0),Errores=consulta.Filas.SelectMany(f=>f.Errores).Distinct().ToArray(),Archivo=archivo};resumen.Add(resultado);Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(resultado));
 }
 await File.WriteAllTextAsync(Path.Combine(carpeta,"resumen.json"),System.Text.Json.JsonSerializer.Serialize(resumen,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
 Console.WriteLine("Revisión terminada sin insertar ni modificar colaboradores en ninguna base.");return;
}
if(args.Contains("--generar-integracion-tickets"))
{
    using var scope=app.Services.CreateScope();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","IntegrarTicketsTalentoSistemas.sql"),InicializadorIntegracionTickets.Generar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>()));
    Console.WriteLine("SQL de integración de tickets generado.");return;
}
if(args.Contains("--integrar-tickets-th-sistemas"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorIntegracionTickets.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Tickets integrados con Talento Humano y Sistemas.");return;
}
if(args.Contains("--aplicar-accesos-usuario"))
{
    using var scope=app.Services.CreateScope();
    var resultado=await scope.ServiceProvider.GetRequiredService<Sigav.Services.AccesosUsuarioService>().Aplicar();
    Console.WriteLine($"Accesos de Usuario agregados a {resultado.Roles} roles. Permisos nuevos: {resultado.PermisosAgregados}; ampliados: {resultado.PermisosAmpliados}. Áreas de tickets nuevas: {resultado.AreasAgregadas}; ampliadas: {resultado.AreasAmpliadas}.");
    return;
}
if(args.Contains("--generar-comunicaciones-th"))
{
    using var scope=app.Services.CreateScope();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarComunicacionesTalento.sql"),InicializadorComunicacionesTalento.Generar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>()));
    Console.WriteLine("SQL de comunicaciones de Talento Humano generado.");return;
}
if(args.Contains("--actualizar-comunicaciones-th"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorComunicacionesTalento.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Comunicaciones de Talento Humano habilitadas.");return;
}
if(args.Contains("--generar-correo-th"))
{
    using var scope=app.Services.CreateScope();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarCorreoTalento.sql"),InicializadorCorreoTalento.Generar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>()));
    Console.WriteLine("SQL de correo de Talento Humano generado.");return;
}
if(args.Contains("--actualizar-correo-th"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorCorreoTalento.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Correo de Talento Humano: esquema y configuración habilitados.");return;
}
if(args.Contains("--actualizar-documentacion-th"))
{
    using var scope=app.Services.CreateScope();var contexto=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await contexto.Database.BeginTransactionAsync();
    await contexto.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","AgregarDocumentacionTH.sql")));
    await tx.CommitAsync();Console.WriteLine("Documentación de Talento Humano habilitada sin modificar expedientes ni permisos existentes.");return;
}
if(args.Contains("--generar-th-integral"))
{
    using var scope=app.Services.CreateScope();
    var contexto=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarTalentoIntegral.sql"),InicializadorTalentoIntegral.Generar(contexto));
    Console.WriteLine("SQL aditivo de Talento Humano generado sin conectar a SQL Server.");return;
}
if(args.Contains("--actualizar-th-integral"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorTalentoIntegral.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Talento Humano integral actualizado de forma aditiva.");return;
}
if(args.Contains("--actualizar-control-sistemas")||args.Contains("--actualizar-plan-coordinador"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorControlSistemas.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Control de Sistemas actualizado: revisión, evidencias, cierres, entregas, tickets, renovación y software.");return;
}
if(args.Contains("--generar-sp-sistema"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ProcedimientosSistema.sql"),ProcedimientosSistema.Generar(db.Model));
    Console.WriteLine("Contratos SP de todos los módulos generados sin conectar a SQL Server.");return;
}
if(args.Contains("--actualizar-sp-sistema"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    foreach(var archivo in new[]{"ActualizarSistemasProcesos.sql","ActualizarControlDiarioBackups.sql","ActualizarPerifericosEquipos.sql","ActualizarAntivirusEquipos.sql","ActualizarMonitorEquipos.sql","ActualizarLicenciaWindows.sql","ActualizarResponsableGenerico.sql","ActualizarMantenimientoAsignado.sql","ActualizarNotificacionesLectura.sql","AgregarDocumentacionSistemas.sql","ProcedimientosActivoFijo.sql","ProcedimientosSistema.sql","ConsultasSistema.sql"})
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database",archivo)));
    await tx.CommitAsync();Console.WriteLine("SP globales de SIGAV actualizados.");return;
}
if(args.Contains("--generar-sp-activo-fijo"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ProcedimientosActivoFijo.sql"),ProcedimientosActivoFijo.Generar(db.Model));
    Console.WriteLine("Contratos SP de Activo Fijo generados sin conectar a la base de datos.");return;
}
if(args.Contains("--actualizar-sp-activo-fijo"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    foreach(var archivo in new[]{"ActualizarSistemasProcesos.sql","ActualizarControlDiarioBackups.sql","ActualizarPerifericosEquipos.sql","ActualizarAntivirusEquipos.sql","ActualizarMonitorEquipos.sql","ActualizarLicenciaWindows.sql","ActualizarResponsableGenerico.sql","ActualizarMantenimientoAsignado.sql","ActualizarNotificacionesLectura.sql","AgregarDocumentacionSistemas.sql","ProcedimientosActivoFijo.sql"})
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database",archivo)));
    await tx.CommitAsync();Console.WriteLine("Activo Fijo: SP, mantenimiento y copias NAS actualizados.");return;
}
if(args.Contains("--actualizar-cuentas-buscadores"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarCuentasBuscadores.sql")));
    await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,ProcedimientosSistema.Generar(db.Model,[typeof(Sigav.Areas.Tickets.Models.SistemaParametros)]));
    await tx.CommitAsync();Console.WriteLine("Cuentas y buscadores: esquema actualizado.");return;
}
if(args.Contains("--actualizar-gestion-informacion"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarGestionInformacion.sql")));
    await tx.CommitAsync();Console.WriteLine("Gestión de la Información: esquema, menú y permisos actualizados.");return;
}
if(args.Contains("--actualizar-tickets"))
{
    using var scope=app.Services.CreateScope();await InicializadorTickets.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Tickets y configuración institucional actualizados.");return;
}
if(args.Contains("--organizar-navegacion"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorNavegacion.OrganizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Navegación doble organizada sin modificar rutas ni permisos.");return;
}
if(args.Contains("--actualizar-calidad"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorCalidad.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Calidad: esquema, navegación y permisos actualizados."); return;
}
if(args.Contains("--generar-activo-fijo")||args.Contains("--actualizar-activo-fijo"))
{
    using var scope=app.Services.CreateScope();var contexto=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    if(args.Contains("--generar-activo-fijo"))await InicializadorActivoFijo.GenerarEsquemaAsync(contexto,app.Environment.ContentRootPath);
    if(args.Contains("--actualizar-activo-fijo"))await InicializadorActivoFijo.ActualizarAsync(contexto,app.Environment.ContentRootPath);
    Console.WriteLine("Activo Fijo: operación completada.");return;
}
if(args.Contains("--actualizar-talento-humano"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorTalentoHumano.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Talento Humano e información institucional actualizados.");
    return;
}
if (args.Contains("--actualizar-navegacion"))
{
    using var scope = app.Services.CreateScope();
    await InicializadorNavegacion.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(), app.Environment.ContentRootPath);
    Console.WriteLine("Navegación y permisos inicializados sin modificar usuarios existentes.");
    return;
}
if (args.Contains("--inicializar-db"))
{
    using var scope = app.Services.CreateScope();
    await InicializadorSeguridad.InicializarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(), app.Environment.ContentRootPath);
    Console.WriteLine("Base de seguridad inicializada. Cuenta admin disponible.");
    return;
}
if(args.Contains("--subdividir-roles-sistemas"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","SubdividirRolesSistemas.sql")));
    Console.WriteLine("Perfiles Coordinador y Auxiliar de Sistemas preparados. Asigna cada cuenta desde Configuración / Usuarios.");return;
}
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
if (!app.Environment.IsDevelopment() ||
    (builder.Configuration["urls"] ?? "").Split(';').Any(url => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
    app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapRutasSigav();
app.Run();

