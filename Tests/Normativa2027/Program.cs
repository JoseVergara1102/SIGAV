using System.Data;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Services.Nomina;

var root=Path.GetFullPath(args.FirstOrDefault()??".");var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5214");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;var th=sp.GetRequiredService<SigavSeguridadContext>();var db=sp.GetRequiredService<SigavNominaContext>();var sql=sp.GetRequiredService<NominaSp>();var servicio=sp.GetRequiredService<NominaService>();
var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));sp.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5214")};cliente.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="NL27"+Guid.NewGuid().ToString("N")[..8];int empresaId=0,institucionId=0;var empleados=new List<int>();var contratos=new List<int>();var catalogos=new List<int>();var minimo=1927746m;
async Task<DataSet> Proceso(string nombre,params SqlParameter[] p)=>await sql.Ejecutar(nombre,p);
async Task<NmCatalogo> Catalogo(string tipo){var x=new NmCatalogo{Tipo=tipo,Codigo=tag,Nombre="Prueba normativa "+tag};await servicio.Guardar(x,false);catalogos.Add(x.Id);return x;}
async Task<DataSet> Consulta(string texto){await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();await using var cmd=new SqlCommand(texto,cn);await using var rd=await cmd.ExecuteReaderAsync();var ds=new DataSet();do{if(rd.FieldCount==0)continue;var t=new DataTable();for(var i=0;i<rd.FieldCount;i++)t.Columns.Add(rd.GetName(i),rd.GetFieldType(i));while(await rd.ReadAsync()){var v=new object[rd.FieldCount];rd.GetValues(v);t.Rows.Add(v);}ds.Tables.Add(t);}while(await rd.NextResultAsync());return ds;}
try
{
    var parametros=await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027);Check(parametros.SalarioMinimo==minimo&&parametros.AuxilioTransporte==294254,"Los parámetros de 2027 coinciden con los decretos oficiales");
    var funciones=await Consulta("SELECT dbo.fn_Nm_SaludDependiente2027(10000,1927746*3,1927746) T3,dbo.fn_Nm_SaludDependiente2027(10000,1927746*3+1,1927746) T3Mas,dbo.fn_Nm_SaludDependiente2027(10000,1927746*4+1,1927746) T4Mas,dbo.fn_Nm_SaludDependiente2027(10000,1927746*10+1,1927746) T10Mas,dbo.fn_Nm_SaludDependiente2027(10000,1927746*20+1,1927746) T20Mas;SELECT dbo.fn_Nm_AuxilioTransporte2027(30,1927746*2,1927746,294254) Tope,dbo.fn_Nm_AuxilioTransporte2027(30,1927746*2+1,1927746,294254) Superior,dbo.fn_Nm_AuxilioTransporte2027(15,1927746,1927746,294254) Quincena;SELECT dbo.fn_Nm_RetencionUvt2027(65) R65,dbo.fn_Nm_RetencionUvt2027(80) R80,dbo.fn_Nm_RetencionUvt2027(100) R100,dbo.fn_Nm_RetencionUvt2027(700) R700;");
    Check(funciones.Tables[0].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{400m,450m,550m,600m,650m}),"La salud dependiente distingue todos los tramos de la Ley 2646");
    Check(funciones.Tables[1].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{294254m,0m,147127m}),"El transporte respeta el tope inclusivo de dos mínimos y los días reconocidos");
    Check(funciones.Tables[2].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{0m,1.35m,3.95m,185m}),"La tabla de retención aplica el umbral y las constantes del texto sancionado");
    var patronal=await Consulta("SELECT dbo.fn_Nm_Patronal2027(10000,1927746*4,1927746*4,1927746,1,N'Salud') Salud,dbo.fn_Nm_Patronal2027(10000,1927746*4,1927746*4,1927746,1,N'ICBF') Icbf,dbo.fn_Nm_Patronal2027(10000,1927746*4,1927746*4,1927746,1,N'SENA') Sena,dbo.fn_Nm_Patronal2027(10000,1927746*4,1927746*4,1927746,0,N'Salud') General;SELECT dbo.fn_Nm_AuxilioTransporte2027(31,1927746,1927746,294254) DiasInvalidos,dbo.fn_Nm_Patronal2027(10000,1927746*4,1927746*4,1927746,NULL,N'Salud') PerfilPendiente;");
    Check(patronal.Tables[0].Rows[0].ItemArray.Cast<decimal>().SequenceEqual(new[]{375m,125m,75m,850m}),"El aporte patronal distingue tarifas marginales de las generales sin exoneración");
    Check(patronal.Tables[1].Rows[0].ItemArray.All(v=>v is DBNull),"Los días fuera del límite y el perfil sin confirmar no producen importes válidos");
    if(parametros.Uvt==null)await Rechaza(()=>Proceso("usp_Nm_ConsultarRetencion2027",P("@BaseMensual",SqlDbType.Decimal,7000000m)),"La retención en pesos se bloquea mientras no exista UVT oficial verificada");
    var institucion=new Sigav.Models.Navegacion.Institucion{Nit=tag,Nombre="Clínica ficticia "+tag,Sigla=tag};th.Instituciones.Add(institucion);await th.SaveChangesAsync();institucionId=institucion.Id;
    await Proceso("usp_Nm_VincularOrganizacion");empresaId=await db.Empresas.Where(e=>e.InstitucionId==institucion.Id).Select(e=>e.Id).SingleAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.NmPerfilLegalEmpresa(EmpresaId,Regimen) VALUES({empresaId},N'Privado')");
    var cargo=await Catalogo("cargos");var centro=await Catalogo("centros-costo");var tipo=await db.Catalogos.FirstAsync(c=>c.Tipo=="tipos-contrato"&&c.Codigo=="IND");
    for(var i=0;i<2;i++){var e=new NmEmpleado{Identificacion=tag+i,Nombres="Prueba legal "+i,Apellidos=tag};await servicio.Guardar(e,false);empleados.Add(e.Id);var c=new NmContrato{EmpleadoId=e.Id,EmpresaId=empresaId,Numero=tag+i,TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=centro.Id,Inicio=new(2026,1,1),Salario=i==0?1750905:4*minimo,HorasMes=210,Periodicidad="Quincenal"};await servicio.Guardar(c,false);contratos.Add(c.Id);}
    async Task<string> EstadoMinimo(int contrato)=>(string)(await Proceso("usp_Nm_ConsultarSalarioMinimo",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2027))).Tables[3].Rows.Cast<DataRow>().Single(r=>(int)r["Id"]==contrato)["Estado"];
    Task<DataSet> Masivo(decimal valor,params int[] ids)=>Proceso("usp_Nm_AplicarSalarioMinimo",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2027),P("@Minimo",SqlDbType.Decimal,valor),P("@Contratos",SqlDbType.NVarChar,NominaSp.Json(ids),-1));
    Check(await EstadoMinimo(contratos[0])=="Por ajustar"&&await EstadoMinimo(contratos[1])=="Conservado","El ajuste masivo separa los contratos bajo el mínimo de los superiores");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NmContrato SET Salario=1000000,HorasMes=105 WHERE Id={contratos[1]}");Check(await EstadoMinimo(contratos[1])=="Revisar jornada","Una jornada parcial no se ajusta de forma masiva");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NmContrato SET HorasMes=210,Fin='20261231' WHERE Id={contratos[1]}");Check(await EstadoMinimo(contratos[1])=="Contrato vencido","Un contrato terminado antes de la vigencia queda por revisar");
    await Rechaza(()=>Masivo(minimo,contratos[0],contratos[1]),"Un contrato no ajustable detiene toda la operación");Check(await EstadoMinimo(contratos[0])=="Por ajustar","El rechazo no deja ajustes parciales");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NmContrato SET Salario={4*minimo},Fin=NULL WHERE Id={contratos[1]}");
    await Rechaza(()=>Masivo(minimo-1,contratos[0]),"No aplica un mínimo distinto al registrado en la vigencia");await Rechaza(()=>Masivo(minimo),"Exige seleccionar contratos");
    var rutaMinimo="/Nomina/SalarioMinimo?empresaId="+empresaId+"&anio=2027";var paginaMinimo=await cliente.GetStringAsync(rutaMinimo);
    var datosMinimo=new Dictionary<string,string>{["__RequestVerificationToken"]=Regex.Match(paginaMinimo,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value,["empresaId"]=empresaId.ToString(),["anio"]="2027",["minimo"]=Regex.Match(paginaMinimo,"name=\"minimo\" value=\"([^\"]+)\"").Groups[1].Value,["contratos"]=contratos[0].ToString()};
    Check((await cliente.PostAsync("/Nomina/SalarioMinimo/Aplicar",new FormUrlEncodedContent(datosMinimo))).StatusCode==HttpStatusCode.Redirect&&await EstadoMinimo(contratos[0])=="En el mínimo","La pantalla aplica el salario mínimo a los contratos marcados");
    await Rechaza(()=>Masivo(minimo,contratos[0]),"Repetir el ajuste no duplica el salario fechado");
    await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));await Proceso("usp_Nm_AplicarPrivada2027",P("@EmpresaId",SqlDbType.Int,empresaId));
    Check(await db.Contratos.AsNoTracking().AnyAsync(c=>c.Id==contratos[0]&&c.Salario==1750905),"El ajuste del mínimo conserva el salario contractual de 2026");
    var normativa=await Proceso("usp_Nm_ConsultarNormativa",P("@EmpresaId",SqlDbType.Int,empresaId));Check((decimal)normativa.Tables[3].Rows.Cast<DataRow>().Single(r=>(int)r["Id"]==contratos[0])["Salario2027"]==minimo,"El salario vigente de enero aplica el mínimo de 2027");
    Check(normativa.Tables[4].Rows.Count==10,"Repetir la configuración no duplica las reglas");
    // Aumento individual: se prueba con fechas posteriores a enero para no alterar el cálculo que sigue.
    Task<DataSet> Aumento(int contrato,decimal valor,DateTime desde,bool reemplazar=false)=>Proceso("usp_Nm_RegistrarAumento",P("@ContratoId",SqlDbType.Int,contrato),P("@Desde",SqlDbType.Date,desde),P("@Salario",SqlDbType.Decimal,valor),P("@Motivo",SqlDbType.NVarChar,"Prueba",500),P("@Reemplazar",SqlDbType.Bit,reemplazar));
    DateTime abril=new(2027,4,1),mayo=new(2027,5,16);
    foreach(var (valor,desde,texto) in new[]{(2000000m,new DateTime(2026,12,16),"El aumento no admite fechas anteriores a 2027"),(2000000m,new DateTime(2027,4,10),"El aumento empieza con la quincena"),(2000000m,new DateTime(2029,1,1),"El aumento no se anticipa más de un año"),(minimo,abril,"El aumento debe superar el salario anterior"),(0m,abril,"El aumento exige un valor")})await Rechaza(()=>Aumento(contratos[0],valor,desde),texto);
    await Aumento(contratos[0],2100000,abril);await Rechaza(()=>Aumento(contratos[0],2200000,abril),"Reemplazar un salario de la misma fecha exige confirmarlo");await Aumento(contratos[0],2200000,abril,true);
    await Rechaza(()=>Aumento(contratos[0],2300000,new(2027,3,1)),"El aumento no puede superar un salario posterior");
    var rutaAumento="/Nomina/Contratos/Aumento/"+contratos[0];var ventana=await cliente.GetStringAsync(rutaAumento);
    async Task<string> PorVentana(string salario,string desde)=>WebUtility.HtmlDecode(await(await cliente.PostAsync(rutaAumento,new FormUrlEncodedContent(new Dictionary<string,string>{["__RequestVerificationToken"]=Regex.Match(ventana,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value,["salario"]=salario,["desde"]=desde}))).Content.ReadAsStringAsync());
    Check(ventana.Contains("value=\"2027-")&&(await PorVentana("2500000","2027-05-10")).Contains("día 1 o el 16"),"La ventana propone fecha y explica el rechazo");
    Check((await PorVentana("2500000","2027-05-16")).Contains("data-ficha-recargar=\"true\""),"La ventana registra el aumento y pide actualizar el listado");
    var salarios=(await Proceso("usp_Nm_ConsultarSalarios",P("@ContratoId",SqlDbType.Int,contratos[0]))).Tables[1].Rows.Cast<DataRow>().Select(r=>((DateTime)r["Desde"],(decimal)r["Salario"])).ToArray();
    Check(salarios.SequenceEqual(new[]{(mayo,2500000m),(abril,2200000m),(new DateTime(2027,1,1),minimo),(new DateTime(2026,1,1),1750905m)}),"El historial conserva el salario original y cada aumento");
    Check((await Consulta($"SELECT COUNT(*) FROM dbo.NmTrazaProceso WHERE Entidad=N'NmContrato' AND RegistroId={contratos[0]} AND Operacion=N'RegistrarAumento'")).Tables[0].Rows[0][0] is 3,"Cada aumento queda en la traza");
    // Salario base de Talento Humano: contrato aparte, que se inactiva para no entrar en el cálculo que sigue.
    Check((await Consulta($"SELECT SalarioBase FROM dbo.ThSalario WHERE EmpleadoId={empleados[0]}")).Tables[0].Rows[0][0] is decimal masivo&&masivo==minimo,"El ajuste masivo actualiza Talento Humano y un aumento futuro todavía no");
    // Registro del mínimo de un año: el que se crea es el siguiente y se retira al terminar.
    var nuevo=DateTime.Today.Year+1;if(!await db.Parametros.AnyAsync(p=>p.Anio==nuevo))
    {
        Task<DataSet> Registrar(int anio,decimal valor,decimal auxilio,byte[]? version=null)=>Proceso("usp_Nm_GuardarSalarioMinimo",P("@Anio",SqlDbType.Int,anio),P("@Minimo",SqlDbType.Decimal,valor),P("@Auxilio",SqlDbType.Decimal,auxilio),P("@Fuente",SqlDbType.NVarChar,"Prueba "+tag,500),P("@Version",SqlDbType.Binary,version,8));
        try
        {
            await Rechaza(()=>Registrar(nuevo,minimo-1,300000),"El mínimo no puede bajar frente al año anterior");await Rechaza(()=>Registrar(nuevo+1,3000000,300000),"No se registra un año lejano");await Rechaza(()=>Registrar(2027,minimo,294254),"Una vigencia existente exige su versión");
            var formulario=new Dictionary<string,string>(datosMinimo){["anio"]=nuevo.ToString(),["minimo"]="2100000",["auxilio"]="320000",["fuente"]="Prueba "+tag};formulario.Remove("contratos");
            Check(paginaMinimo.Contains("Actualizar nuevo salario mínimo")||WebUtility.HtmlDecode(paginaMinimo).Contains("Actualizar nuevo salario mínimo"),"La pantalla ofrece registrar el salario mínimo");
            var registro=await cliente.PostAsync("/Nomina/SalarioMinimo/Registrar",new FormUrlEncodedContent(formulario));var creado=await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==nuevo);
            Check(registro.StatusCode==HttpStatusCode.Redirect&&creado.SalarioMinimo==2100000&&creado.AuxilioTransporte==320000&&creado.Uvt==null&&creado.PensionEmpleador==12&&creado.PermiteAjusteMinimo=="S","La pantalla registra el mínimo y el subsidio, y copia los porcentajes");
            await Registrar(nuevo,2150000,330000,creado.Version);creado=await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==nuevo);Check(creado.SalarioMinimo==2150000&&creado.AuxilioTransporte==330000,"Los valores del año se corrigen con su versión");
            Task<DataSet> AplicarNuevo()=>Proceso("usp_Nm_AplicarSalarioMinimo",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,nuevo),P("@Minimo",SqlDbType.Decimal,2150000m),P("@Contratos",SqlDbType.NVarChar,"[0]",-1));
            creado.PermiteAjusteMinimo="N";await servicio.Guardar(creado,true);var oculta=await cliente.GetStringAsync($"/Nomina/SalarioMinimo?empresaId={empresaId}&anio={nuevo}");
            Check(oculta.Contains("Aplicar salario m")==false&&WebUtility.HtmlDecode(oculta).Contains("desactivado para "+nuevo),"Con N el botón no aparece");
            try{await AplicarNuevo();throw new Exception("Con N se aplicó el mínimo");}catch(ReglaNominaException ex){Check(ex.Message.Contains("desactivado"),"Con N el procedimiento también rechaza el ajuste");}
        }
        finally{await db.Parametros.Where(p=>p.Anio==nuevo&&p.Fuente=="Prueba "+tag).ExecuteDeleteAsync();}
    }
    Check((await cliente.GetStringAsync("/Nomina/Contratos")).Contains("/Nomina/SalarioMinimo"),"Con S el acceso aparece en Contratos");
    var et=new NmEmpleado{Identificacion=tag+"T",Nombres="Prueba talento",Apellidos=tag};await servicio.Guardar(et,false);empleados.Add(et.Id);var ct=new NmContrato{EmpleadoId=et.Id,EmpresaId=empresaId,Numero=tag+"T",TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=centro.Id,Inicio=new(2026,1,1),Salario=2000000,HorasMes=210,Periodicidad="Quincenal"};await servicio.Guardar(ct,false);
    async Task<(decimal,DateTime,string,int)> Talento(){var r=(await Consulta($"SELECT SalarioBase,VigenteDesde,Origen,(SELECT COUNT(*) FROM dbo.ThCambioSalario WHERE EmpleadoId={et.Id}) Cambios FROM dbo.ThSalario WHERE EmpleadoId={et.Id}")).Tables[0].Rows[0];return((decimal)r[0],(DateTime)r[1],(string)r[2],(int)r[3]);}
    var hoy=DateTime.Today;var rige=new DateTime(hoy.Year,hoy.Month,hoy.Day>=16?16:1);
    Check((string)(await Aumento(ct.Id,3000000,rige)).Tables[0].Rows[0]["Talento"]=="Actualizado"&&await Talento()==(3000000m,rige,"Nómina SIGAV",1),"El aumento vigente actualiza el salario base de Talento Humano y su historial");
    await Aumento(ct.Id,3100000,rige,true);Check(await Talento()==(3100000m,rige,"Nómina SIGAV",2),"Corregir el aumento corrige Talento Humano");
    Check((string)(await Aumento(ct.Id,3500000,rige.AddMonths(2))).Tables[0].Rows[0]["Talento"]=="Programado"&&(await Talento()).Item1==3100000,"Un aumento futuro queda programado");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ThSalario SET SalarioBase=2000000,VigenteDesde='20260101' WHERE EmpleadoId={et.Id}");
    await Proceso("usp_Nm_ActualizarSalarioTalento");await Proceso("usp_Nm_ActualizarSalarioTalento");Check(await Talento()==(3100000m,rige,"Nómina SIGAV",3),"La revisión periódica aplica el aumento que ya rige una sola vez");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ThSalario SET SalarioBase=3200000,Origen=N'Manual' WHERE EmpleadoId={et.Id}");await Proceso("usp_Nm_ActualizarSalarioTalento");Check((await Talento()).Item1==3200000,"La revisión periódica respeta un cambio manual de Talento Humano");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NmContrato SET Activo=0 WHERE Id={ct.Id}");
    var periodo=new NmPeriodo{EmpresaId=empresaId,Codigo=tag,Nombre="Escenario interno enero 2027",Inicio=new(2027,1,1),Fin=new(2027,1,15),Pago=new(2027,1,15),Periodicidad="Quincenal"};await servicio.Guardar(periodo,false);
    await servicio.CambiarPeriodo(periodo.Id,periodo.Version,"abrir");
    Check(await db.Periodos.AsNoTracking().AnyAsync(p=>p.Id==periodo.Id&&p.Estado=="Abierto"),"La captura se puede preparar mientras se verifica la UVT, sin generar resultados");
    var preparar=await Proceso("usp_Nm_PrepararPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id));Check((decimal)preparar.Tables[1].Rows.Cast<DataRow>().Single(r=>(int)r["ContratoId"]==contratos[0])["Salario"]==minimo,"La preparación propone bases a partir del salario fechado de 2027");
    for(var i=0;i<2;i++){var mensual=i==0?minimo:4*minimo;await Proceso("usp_Nm_GuardarBase",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[i]),P("@DiasSalario",SqlDbType.Decimal,15),P("@IBC",SqlDbType.Decimal,mensual/2),P("@BasePrestaciones",SqlDbType.Decimal,mensual/2+(i==0?147127:0)),P("@Fuente",SqlDbType.NVarChar,"Base ficticia revisada",1000));}
    var legal=await Proceso("usp_Nm_ConsultarLegalPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[0]));var baseVersion=(byte[])legal.Tables[0].Rows[0]["BaseVersion"];
    var ruta=$"/Nomina/Normativa/Revisar?periodoId={periodo.Id}&contratoId={contratos[0]}";var html=await cliente.GetStringAsync(ruta);var token=Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    var respuesta=await cliente.PostAsync("/Nomina/Normativa/Revisar",new FormUrlEncodedContent(new Dictionary<string,string>{{"PeriodoId",periodo.Id.ToString()},{"ContratoId",contratos[0].ToString()},{"BaseVersion",Convert.ToBase64String(baseVersion)},{"DiasTransporte","15"},{"DevengoMensual",minimo.ToString("0")},{"IbcMensual",minimo.ToString("0")},{"BaseParafiscal",(minimo/2).ToString("0")},{"BaseParafiscalMensual",minimo.ToString("0")},{"Fuente","Soportes ficticios de asistencia"},{"__RequestVerificationToken",WebUtility.HtmlDecode(token)}}));
    Check(respuesta.StatusCode==HttpStatusCode.Redirect,"La revisión legal se guarda desde el formulario MVC con antifalsificación");
    legal=await Proceso("usp_Nm_ConsultarLegalPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[1]));
    await Proceso("usp_Nm_DatoLegalPeriodo",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@ContratoId",SqlDbType.Int,contratos[1]),P("@DiasTransporte",SqlDbType.Decimal,0),P("@DevengoMensual",SqlDbType.Decimal,4*minimo),P("@IbcMensual",SqlDbType.Decimal,4*minimo),P("@BaseParafiscal",SqlDbType.Decimal,2*minimo),P("@BaseParafiscalMensual",SqlDbType.Decimal,4*minimo),P("@Fuente",SqlDbType.NVarChar,"Bases ficticias mensuales conjuntas",1000),P("@BaseVersion",SqlDbType.Binary,legal.Tables[0].Rows[0]["BaseVersion"],8));
    var pActual=await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==periodo.Id);await servicio.CambiarPeriodo(pActual.Id,pActual.Version,"bloquear");pActual=await db.Periodos.AsNoTracking().SingleAsync(p=>p.Id==periodo.Id);
    async Task<DataSet> Calcular()=>await Proceso("usp_Nm_Liquidar",P("@PeriodoId",SqlDbType.Int,periodo.Id),P("@Version",SqlDbType.Binary,pActual.Version,8),P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));
    await Rechaza(Calcular,"Los aportes patronales exigen confirmar la calidad tributaria del empleador");
    normativa=await Proceso("usp_Nm_ConsultarNormativa",P("@EmpresaId",SqlDbType.Int,empresaId));await Proceso("usp_Nm_PerfilLegal",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Exonerado",SqlDbType.Bit,true),P("@Soporte",SqlDbType.NVarChar,"Clasificación tributaria ficticia",1000),P("@Version",SqlDbType.Binary,normativa.Tables[1].Rows[0]["Version"],8));
    if(parametros.Uvt==null)await Rechaza(Calcular,"El neto no se presenta como completo mientras falta la UVT oficial");
    // Valor artificial aislado en una transacción no confirmada: nunca se publica como UVT oficial.
    DataSet detalle;
    await using(var cn=new SqlConnection(db.Database.GetConnectionString()))
    {
        await cn.OpenAsync();await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        try
        {
            await using var cmd=new SqlCommand("UPDATE dbo.NmParametroAnual SET Uvt=10000,DescuentaAmbosPeriodos=N'S' WHERE Anio=2027; EXEC dbo.usp_Nm_Liquidar @UsuarioId,@PeriodoId,@Version,@Solicitud;",cn,tx);
            cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,admin.idCliente));cmd.Parameters.Add(P("@PeriodoId",SqlDbType.Int,periodo.Id));cmd.Parameters.Add(P("@Version",SqlDbType.Binary,pActual.Version,8));cmd.Parameters.Add(P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));var id=Convert.ToInt32(await cmd.ExecuteScalarAsync());
            cmd.Parameters.Clear();cmd.CommandText="EXEC dbo.usp_Nm_ConsultarProceso @UsuarioId,N'Detalle',@Id";cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,admin.idCliente));cmd.Parameters.Add(P("@Id",SqlDbType.Int,id));
            await using var rd=await cmd.ExecuteReaderAsync();detalle=new DataSet();do{if(rd.FieldCount==0)continue;var tabla=new DataTable();for(var n=0;n<rd.FieldCount;n++)tabla.Columns.Add(rd.GetName(n),rd.GetFieldType(n));while(await rd.ReadAsync()){var valores=new object[rd.FieldCount];rd.GetValues(valores);tabla.Rows.Add(valores);}detalle.Tables.Add(tabla);}while(await rd.NextResultAsync());
        }
        finally{await tx.RollbackAsync();}
    }
    decimal Linea(string codigo,int persona)=>detalle.Tables[2].Rows.Cast<DataRow>().Where(r=>(string)r["Codigo"]==codigo&&r["Contrato"].ToString()==(tag+persona).ToUpperInvariant()).Sum(r=>(decimal)r["Valor"]);
    Check(Linea("DV01",0)==963873&&Linea("DV03",0)==147127&&Linea("DX02",0)==38555m&&Linea("DX03",0)==38555m,"El motor integra mínimo, transporte, salud y pensión de la quincena");
    Check(Linea("DX02",1)==173497m&&Linea("AP-SALUD",1)==144581m&&Linea("AP-ICBF",1)==48194m&&Linea("AP-SENA",1)==28916m,"Las tarifas de rescate usan el rango mensual y el exceso proporcional de cada base");
    Check(Linea("AP-SALUD",0)==0&&Linea("AP-ICBF",0)==0&&Linea("AP-SENA",0)==0,"La exoneración del empleador se aplica al caso inferior a tres mínimos");
    Check((await cliente.GetAsync("/Nomina/Normativa?empresaId="+empresaId)).StatusCode==HttpStatusCode.OK,"La pantalla de normativa presenta los parámetros y las vigencias");
    var resumen=await Proceso("usp_Nm_ConsultarMes",P("@EmpresaId",SqlDbType.Int,empresaId),P("@Anio",SqlDbType.Int,2027),P("@Mes",SqlDbType.Int,1));
    Check((bool)resumen.Tables[1].Rows[0]["RequiereLegal"]&&(bool)resumen.Tables[1].Rows[0]["ConfigLegal"]==(parametros.Uvt!=null),"El resumen mensual refleja si el perfil tributario y la UVT permiten calcular");
    Check((await db.Parametros.AsNoTracking().SingleAsync(p=>p.Anio==2027)).Uvt==parametros.Uvt,"La UVT de prueba y sus resultados se revierten sin alterar los parámetros reales");
    // Eliminación definitiva: solo rol Administrador, con dependencias y resultados aprobados protegidos.
    async Task<byte[]> VersionDe(string tabla,int id)=>(byte[])(await Consulta($"SELECT Version FROM dbo.{tabla} WHERE Id={id}")).Tables[0].Rows[0][0];
    async Task<int> Contar(string filtro)=>(int)(await Consulta("SELECT COUNT(*) FROM "+filtro)).Tables[0].Rows[0][0];
    async Task Eliminar(string entidad,int id)=>await Proceso("usp_Nm_EliminarRegistro",P("@Entidad",SqlDbType.NVarChar,entidad,80),P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,await VersionDe(entidad,id),8));
    async Task<int> Resultado(string estado){await Consulta($"INSERT dbo.NmLiquidacion(PeriodoId,Secuencia,Estado,EsPrueba,Creada,UsuarioId,Solicitud,PeriodoVersion,Entrada,Devengos,Deducciones,Aportes,Provisiones,Neto) VALUES({periodo.Id},1,N'{estado}',1,SYSDATETIMEOFFSET(),{admin.idCliente},NEWID(),0x01,N'{{}}',1,0,0,0,1);DECLARE @L int=SCOPE_IDENTITY();INSERT dbo.NmLiquidacionEmpleado(LiquidacionId,ContratoId,EmpleadoId,Identificacion,Nombre,Contrato,Salario,HorasMes,DiasSalario,IBC,BasePrestaciones,DatosContrato,Devengos,Deducciones,Aportes,Provisiones,Neto) VALUES(@L,{contratos[0]},{empleados[0]},N'X',N'X',N'X',1,210,15,1,1,N'{{}}',1,0,0,0,1);DECLARE @E int=SCOPE_IDENTITY();INSERT dbo.NmLiquidacionLinea(LiquidacionEmpleadoId,ConceptoId,ReglaId,Codigo,Nombre,Naturaleza,Metodo,Base,Cantidad,Factor,Divisor,Valor,DetalleRegla) SELECT TOP(1) @E,ConceptoId,Id,N'X',N'X',N'Devengo',N'Fijo',1,1,1,1,1,N'{{}}' FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId} ORDER BY Id;");return (int)(await Consulta($"SELECT Id FROM dbo.NmLiquidacion WHERE PeriodoId={periodo.Id}")).Tables[0].Rows[0][0];}
    await using var permiso=await ParametroEliminacion.Permitir(db.Database.GetConnectionString()!);
    var liquidacionId=await Resultado("Aprobada");
    await Rechaza(()=>Eliminar("NmPeriodo",periodo.Id),"Un periodo con liquidación aprobada no se elimina");
    await Rechaza(()=>Eliminar("NmLiquidacion",liquidacionId),"Una liquidación aprobada exige reversarla primero");
    Check(await Contar($"dbo.NmBasePeriodo WHERE PeriodoId={periodo.Id}")==2&&await Contar($"dbo.NmLiquidacionEmpleado WHERE LiquidacionId={liquidacionId}")==1,"El rechazo conserva bases y resultados");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NmLiquidacion SET Estado=N'Calculada' WHERE Id={liquidacionId}");
    var baseId=(int)(await Consulta($"SELECT MIN(Id) FROM dbo.NmBasePeriodo WHERE PeriodoId={periodo.Id}")).Tables[0].Rows[0][0];
    await Rechaza(()=>Eliminar("NmBasePeriodo",baseId),"Una base usada en un cálculo vigente no se elimina");
    var reglaId=(int)(await Consulta($"SELECT MIN(Id) FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId}")).Tables[0].Rows[0][0];
    await Rechaza(()=>Eliminar("NmReglaCalculo",reglaId),"Una regla usada en un resultado no se elimina");
    await Eliminar("NmLiquidacion",liquidacionId);Check(await Contar($"dbo.NmLiquidacion WHERE Id={liquidacionId}")==0&&await Contar($"dbo.NmBasePeriodo WHERE PeriodoId={periodo.Id}")==2,"Eliminar un cálculo conserva los días y bases del periodo");
    await permiso.Cambiar("N");await Rechaza(()=>Eliminar("NmReglaCalculo",reglaId),"Con el parámetro general en N la base de datos rechaza la eliminación");
    Check(!(await cliente.GetStringAsync("/Nomina/Periodos?q="+tag)).Contains("/Nomina/Eliminacion/Eliminar"),"Con N los periodos no muestran el botón");await permiso.Cambiar("S");
    await Eliminar("NmReglaCalculo",reglaId);await Eliminar("NmBasePeriodo",baseId);Check(await Contar($"dbo.NmDatoLegalPeriodo WHERE PeriodoId={periodo.Id}")==1,"Eliminar una base retira su revisión legal y conserva las demás");
    await Rechaza(()=>Eliminar("NmEmpleado",empleados[1]),"Un colaborador con contrato no se elimina");
    await Rechaza(()=>Eliminar("NmContrato",contratos[1]),"Un contrato con registros del periodo no se elimina");
    await Rechaza(()=>Eliminar("NmCatalogo",cargo.Id),"Un cargo asignado a contratos no se elimina");
    await Rechaza(()=>Eliminar("NmParametroAnual",parametros.Id),"Una vigencia con periodos o salarios no se elimina");
    await Rechaza(()=>Proceso("usp_Nm_EliminarRegistro",P("@Entidad",SqlDbType.NVarChar,"NmAuditoria",80),P("@Id",SqlDbType.Int,1)),"La auditoría no se puede eliminar");
    await Rechaza(()=>Proceso("usp_Nm_EliminarRegistro",P("@Entidad",SqlDbType.NVarChar,"NmPeriodo",80),P("@Id",SqlDbType.Int,periodo.Id),P("@Version",SqlDbType.Binary,new byte[8],8)),"Exige la versión vigente del registro");
    await Resultado("Calculada");
    async Task<HttpResponseMessage> PorPantalla(HttpClient c,string origen)=>await c.PostAsync("/Nomina/Eliminacion/Eliminar",new FormUrlEncodedContent(new Dictionary<string,string>{["__RequestVerificationToken"]=Regex.Match(await c.GetStringAsync(origen),"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value,["entidad"]="NmPeriodo",["id"]=periodo.Id.ToString(),["version"]=Convert.ToBase64String(await VersionDe("NmPeriodo",periodo.Id)),["volver"]="/Nomina/Periodos"}));
    var otroRol=await th.Roles.AsNoTracking().SingleAsync(r=>r.nombre=="Sistemas");
    foreach(var rol in new[]{otroRol,admin.Rol})
    {
        var cuenta=new Sigav.Models.Usuario{usuario=tag+rol.idRol,nombre="Prueba "+tag,numeroIdentificacion=tag+rol.idRol,idTipoIdentificacion=admin.idTipoIdentificacion,idRol=rol.idRol,pass="credencial-inutilizada-para-prueba",estado=true};th.Usuarios.Add(cuenta);await th.SaveChangesAsync();
        try
        {
            var persona=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,cuenta.idCliente.ToString()),new Claim(ClaimTypes.Name,cuenta.usuario),new Claim(ClaimTypes.Role,rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(cuenta.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
            using var c=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=cliente.BaseAddress};c.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(persona,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
            var r=await PorPantalla(c,"/Cuenta/SeleccionarModulo");Check(r.StatusCode==HttpStatusCode.Redirect&&(rol.nombre=="Administrador"||r.Headers.Location!.ToString()!="/Nomina/Periodos")&&await Contar($"dbo.NmPeriodo WHERE Id={periodo.Id}")==1,rol.nombre=="Administrador"?"Una cuenta sin acceso a Nómina no elimina aunque sea Administrador":"Otro rol no puede eliminar aunque envíe la petición");
        }
        finally{th.ChangeTracker.Clear();await th.Usuarios.Where(u=>u.idCliente==cuenta.idCliente).ExecuteDeleteAsync();}
    }
    Check((await cliente.GetStringAsync("/Nomina/Periodos?q="+tag)).Contains("/Nomina/Eliminacion/Eliminar"),"Periodos muestra el botón de eliminar al Administrador");
    foreach(var pagina in new[]{"/Nomina/Reglas","/Nomina/Bases","/Nomina/Contratos","/Nomina/Empleados","/Nomina/Conceptos","/Nomina/Liquidaciones?periodoId="+periodo.Id,"/Nomina/Liquidaciones/Detalle/"+(await Consulta($"SELECT Id FROM dbo.NmLiquidacion WHERE PeriodoId={periodo.Id}")).Tables[0].Rows[0][0]})Check((await cliente.GetStringAsync(pagina)).Contains("/Nomina/Eliminacion/Eliminar"),"Administrador puede eliminar desde "+pagina.Split('?')[0]);
    foreach(var pagina in new[]{"Ausencias","Obligaciones","Saldos","Vacaciones","Contabilidad"})Check((await cliente.GetAsync("/Nomina/"+pagina)).StatusCode==HttpStatusCode.OK,"Pantalla disponible: "+pagina);
    var borrado=await PorPantalla(cliente,"/Nomina/Periodos?q="+tag);Check(borrado.Headers.Location?.ToString()=="/Nomina/Periodos"&&await Contar($"dbo.NmPeriodo WHERE Id={periodo.Id}")+await Contar($"dbo.NmBasePeriodo WHERE PeriodoId={periodo.Id}")+await Contar($"dbo.NmDatoLegalPeriodo WHERE PeriodoId={periodo.Id}")+await Contar($"dbo.NmLiquidacion WHERE PeriodoId={periodo.Id}")==0,"Administrador elimina el periodo con todo su contenido");
    Check(await Contar($"dbo.NmTrazaProceso WHERE Entidad=N'NmPeriodo' AND RegistroId={periodo.Id} AND Operacion=N'Eliminar' AND JSON_QUERY(Antes,'$.Bases') IS NOT NULL AND JSON_QUERY(Antes,'$.Liquidaciones[0].Empleados[0].Lineas') IS NOT NULL")==1,"La traza conserva una copia de lo eliminado");
    await Eliminar("NmContrato",contratos[0]);Check(await Contar($"dbo.NmSalarioVigencia WHERE ContratoId={contratos[0]}")==0,"El contrato sin movimientos se elimina con sus salarios fechados");
    await Rechaza(()=>Eliminar("NmEmpleado",empleados[0]),"Un colaborador con historial salarial se conserva");await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.ThCambioSalario WHERE EmpleadoId={empleados[0]};DELETE dbo.ThSalario WHERE EmpleadoId={empleados[0]}");
    await Eliminar("NmEmpleado",empleados[0]);Check(await Contar($"dbo.NmEmpleado WHERE Id={empleados[0]}")==0,"El colaborador sin contratos ni gestión se elimina");
    // Préstamos, saldos, vacaciones, ausencias, novedades, mapas y conceptos sobre el contrato restante.
    var contrato=contratos[1];var concepto=(int)(await Consulta("SELECT Id FROM dbo.NmConcepto WHERE Codigo=N'DX01'")).Tables[0].Rows[0][0];
    var otros=(await Consulta($@"INSERT dbo.NmObligacion(ContratoId,ConceptoId,Tipo,Tercero,Referencia,Capital,Cuota,Desde,Soporte,Activa) VALUES({contrato},{concepto},N'Prestamo',N'X',N'{tag}',100,10,'20270101',N'X',1);DECLARE @O int=SCOPE_IDENTITY();
INSERT dbo.NmAbonoObligacion(ObligacionId,Fecha,Valor,Referencia,Soporte,UsuarioId,Solicitud) VALUES(@O,'20270102',10,N'X',N'X',1,NEWID());
INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,UsuarioId,Solicitud) VALUES({contrato},N'VacacionesDias','20270101',-5,N'{tag}V',N'X',N'Vacaciones',1,NEWID());DECLARE @M int=SCOPE_IDENTITY();
INSERT dbo.NmMovimientoSaldo(ContratoId,Tipo,Fecha,Valor,Referencia,Soporte,Origen,ReversaDeId,UsuarioId,Solicitud) VALUES({contrato},N'VacacionesDias','20270102',5,N'{tag}R',N'X',N'Vacaciones',@M,1,NEWID());
INSERT dbo.NmSolicitudVacacion(ContratoId,Inicio,Fin,Dias,Soporte,Estado,MovimientoId,UsuarioId,Solicitud) VALUES({contrato},'20270105','20270110',5,N'X',N'Aprobada',@M,1,NEWID());DECLARE @V int=SCOPE_IDENTITY();SELECT @O O,@M M,@V V;")).Tables[0].Rows[0];
    int obligacion=(int)otros["O"],movimiento=(int)otros["M"],vacacion=(int)otros["V"];
    await Rechaza(()=>Eliminar("NmObligacion",obligacion),"Un préstamo con abonos se conserva");await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.NmAbonoObligacion WHERE ObligacionId={obligacion}");await Eliminar("NmObligacion",obligacion);
    await Rechaza(()=>Proceso("usp_Nm_EliminarRegistro",P("@Entidad",SqlDbType.NVarChar,"NmMovimientoSaldo",80),P("@Id",SqlDbType.Int,movimiento)),"El movimiento de unas vacaciones no se borra por separado");
    await Rechaza(()=>Eliminar("NmSolicitudVacacion",vacacion),"Unas vacaciones aprobadas se cancelan antes de eliminarlas");await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NmSolicitudVacacion SET Estado=N'Cancelada' WHERE Id={vacacion}");await Eliminar("NmSolicitudVacacion",vacacion);
    Check(await Contar($"dbo.NmMovimientoSaldo WHERE ContratoId={contrato}")+await Contar($"dbo.NmObligacion WHERE ContratoId={contrato}")==0,"Se eliminan el préstamo sin abonos y las vacaciones canceladas con sus movimientos");
    Console.WriteLine("RESULTADO: normativa 2027, límites, vigencias, régimen tributario y cálculo integrado aprobados.");
}
finally
{
    if(empresaId>0)await db.Database.ExecuteSqlInterpolatedAsync($@"
DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE a FROM dbo.ThAbonoPrestamo a JOIN dbo.ThPrestamo p ON p.Id=a.PrestamoId WHERE p.EmpleadoId IN(SELECT EmpleadoId FROM dbo.NmContrato WHERE EmpresaId={empresaId});DELETE dbo.ThPrestamo WHERE EmpleadoId IN(SELECT EmpleadoId FROM dbo.NmContrato WHERE EmpresaId={empresaId});DELETE x FROM dbo.NmAbonoObligacion x JOIN dbo.NmObligacion o ON o.Id=x.ObligacionId JOIN dbo.NmContrato c ON c.Id=o.ContratoId WHERE c.EmpresaId={empresaId};DELETE o FROM dbo.NmObligacion o JOIN dbo.NmContrato c ON c.Id=o.ContratoId WHERE c.EmpresaId={empresaId};
DELETE v FROM dbo.NmSolicitudVacacion v JOIN dbo.NmContrato c ON c.Id=v.ContratoId WHERE c.EmpresaId={empresaId};DELETE m FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId} AND m.ReversaDeId IS NOT NULL;DELETE m FROM dbo.NmMovimientoSaldo m JOIN dbo.NmContrato c ON c.Id=m.ContratoId WHERE c.EmpresaId={empresaId};
DELETE a FROM dbo.NmAccionLiquidacion a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE e FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE l FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE d FROM dbo.NmDatoLegalPeriodo d JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId WHERE p.EmpresaId={empresaId};
DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId={empresaId};DELETE FROM dbo.NmPeriodo WHERE EmpresaId={empresaId};DELETE FROM dbo.NmReglaCalculo WHERE EmpresaId={empresaId};
DELETE z FROM dbo.NmTrazaProceso z JOIN dbo.NmContrato c ON c.Id=z.RegistroId AND z.Entidad=N'NmContrato' AND z.Operacion IN(N'AjustarSalarioMinimo',N'RegistrarAumento') WHERE c.EmpresaId={empresaId};
DELETE s FROM dbo.NmSalarioVigencia s JOIN dbo.NmContrato c ON c.Id=s.ContratoId WHERE c.EmpresaId={empresaId};DELETE FROM dbo.NmContrato WHERE EmpresaId={empresaId};DELETE FROM dbo.NmPerfilLegalEmpresa WHERE EmpresaId={empresaId};DELETE FROM dbo.NmEmpresa WHERE Id={empresaId};");
    foreach(var e in empleados)await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.ThCambioSalario WHERE EmpleadoId={e};DELETE dbo.ThSalario WHERE EmpleadoId={e}");
    await db.Empleados.Where(e=>empleados.Contains(e.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(c=>catalogos.Contains(c.Id)).ExecuteDeleteAsync();if(institucionId>0)await th.Instituciones.Where(i=>i.Id==institucionId).ExecuteDeleteAsync();await app.StopAsync();Console.WriteLine("Escenario ficticio eliminado. Se conservan los parámetros oficiales y los datos reales.");
}
static SqlParameter P(string n,SqlDbType t,object? v,int size=0)=>NominaSp.P(n,t,v,size);
static void Check(bool valor,string texto){if(!valor)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaNominaException){Console.WriteLine("OK: "+texto);return;}throw new Exception("No se rechazó: "+texto);}
