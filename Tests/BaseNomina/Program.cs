using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Services.Nomina;
using System.Data;
using Microsoft.Data.SqlClient;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5197");
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var scope=app.Services.CreateAsyncScope();var seguridad=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var db=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
var admin=await seguridad.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
Check(admin.Rol.nombre=="Administrador"&&admin.estado&&!admin.DebeCambiarClave,"Prueba con la cuenta admin existente sin alterar sus credenciales");
var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme);
var actor=new ClaimsPrincipal(identidad);
var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5197")};
client.DefaultRequestHeaders.Add("Cookie",options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(20)},CookieAuthenticationDefaults.AuthenticationScheme)));
var tag="NMTEST"+Guid.NewGuid().ToString("N")[..8];
var creados=new List<(string Entidad,int Id)>();
var institucionesPrueba=new List<int>();
async Task<NmEmpresa> EmpresaPrueba(string nit,string nombre)
{
    var institucion=new Sigav.Models.Navegacion.Institucion{Nit=nit,Nombre=nombre,Sigla="NMTEST"};
    seguridad.Instituciones.Add(institucion);await seguridad.SaveChangesAsync();institucionesPrueba.Add(institucion.Id);
    await Proceso("usp_Nm_VincularOrganizacion");
    var empresa=await db.Empresas.AsNoTracking().SingleAsync(e=>e.InstitucionId==institucion.Id);
    creados.Add((nameof(NmEmpresa),empresa.Id));return empresa;
}
async Task Guardar<T>(T x,bool editar=false)where T:class,IRegistroNm
{
    await using var llamada=app.Services.CreateAsyncScope();
    llamada.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
    await llamada.ServiceProvider.GetRequiredService<NominaService>().Guardar(x,editar);
    if(!editar)creados.Add((typeof(T).Name,x.Id));
}
async Task<T> Leer<T>(int id)where T:class,IRegistroNm{await using var s=app.Services.CreateAsyncScope();return await s.ServiceProvider.GetRequiredService<SigavNominaContext>().Set<T>().AsNoTracking().SingleAsync(x=>x.Id==id);}
async Task Rechaza(Func<Task> accion,string mensaje){try{await accion();throw new Exception("No se rechazó: "+mensaje);}catch(ReglaNominaException){Console.WriteLine("OK: "+mensaje);}}
async Task Estado(NmPeriodo p,string accion){await using var s=app.Services.CreateAsyncScope();s.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};var actual=await Leer<NmPeriodo>(p.Id);await s.ServiceProvider.GetRequiredService<NominaService>().CambiarPeriodo(p.Id,actual.Version,accion);}
async Task<DataSet> Proceso(string nombre,params SqlParameter[] parametros)
{
    await using var s=app.Services.CreateAsyncScope();s.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};return await s.ServiceProvider.GetRequiredService<NominaSp>().Ejecutar(nombre,parametros);
}
async Task<HttpResponseMessage> Post(string ruta,Dictionary<string,string> campos,string origen)
{
    var html=await client.GetStringAsync(origen);campos["__RequestVerificationToken"]=Token(html);
    return await client.PostAsync(ruta,new FormUrlEncodedContent(campos));
}
int empresaId=0;int empleadoHttpId=0;
try
{
    foreach(var a in CatalogoNomina.Accesos)
    {
        var ruta="/Nomina/"+a.Controlador;var response=await client.GetAsync(ruta);var html=await response.Content.ReadAsStringAsync();
        Check(response.StatusCode==HttpStatusCode.OK,"Vista disponible: "+a.Nombre+(response.StatusCode==HttpStatusCode.OK?"":" "+html[..Math.Min(700,html.Length)]));
        if(a.Codigo is not("reportes" or "guia" or "produccion" or "comprobantes" or "talento" or "empresas" or "origen-importado" or "condiciones" or "historial" or "retiro" or "aportes" or "comparativos" or "horas-extras" or "captura"))Check((await client.GetAsync(ruta+"/Registrar")).StatusCode==HttpStatusCode.OK,"Formulario de creación: "+a.Nombre);
    }
    var inicio=await client.GetStringAsync("/Nomina/Panel");Check(CatalogoNomina.Accesos.All(a=>WebUtility.HtmlDecode(inicio).Contains(a.Nombre)),"Inicio presenta los módulos base y de preparación");
    var archivoOrigen=await client.GetStringAsync("/Nomina/OrigenImportado?tabla=contratos");
    Check(WebUtility.HtmlDecode(archivoOrigen).Contains("Información importada del origen de nómina")&&archivoOrigen.Contains("Identificador de origen"),"Consulta MVC presenta los contratos y referencias del origen");
    var origenDetalle=await db.Database.SqlQueryRaw<long>("SELECT TOP(1) Id AS [Value] FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' ORDER BY Id").FirstOrDefaultAsync();
    if(origenDetalle>0)Check((await client.GetAsync("/Nomina/OrigenImportado?tabla=contratos&id="+origenDetalle)).StatusCode==HttpStatusCode.OK,"Detalle MVC permite consultar los datos originales de un contrato");
    Check((await client.GetAsync("/Nomina/OrigenImportado?pagina=0")).StatusCode==HttpStatusCode.BadRequest,"Consulta ORIGEN valida la paginación");
    var guia=WebUtility.HtmlDecode(await client.GetStringAsync("/Nomina/Guia"));
    Check(guia.Contains("Guía del sistema")&&guia.Contains("Errores frecuentes")&&guia.Contains("Ingresar a Tickets")&&guia.Contains("Fuentes oficiales"),"Guía del sistema incluye uso, errores, fuentes y acceso a soporte");
    Check(AlcanceProduccionNomina.Funciones.All(f=>guia.Contains(f.Titulo)),"Guía contiene todo el inventario funcional de producción");
    var preparacion=WebUtility.HtmlDecode(await client.GetStringAsync("/Nomina/Produccion"));
    Check(preparacion.Contains("No lista para liquidación y pago en producción"),"Diagnóstico no presenta la captura básica como una nómina apta para producción");
    Check((await client.GetAsync("/Nomina/Produccion?anio=2201")).StatusCode==HttpStatusCode.BadRequest,"Diagnóstico valida la vigencia consultada");
    Check((await client.GetAsync("/Nomina/Produccion?empresaId=2147483647")).StatusCode==HttpStatusCode.NotFound,"Diagnóstico rechaza empresas inexistentes");
    Check(WebUtility.HtmlDecode(await client.GetStringAsync("/Guia?grupo=Nomina")).Contains("Guía del sistema"),"Guía general incorpora el módulo de Nómina");
    var empresa=await EmpresaPrueba(tag,"Prueba temporal de Nómina "+tag);empresaId=empresa.Id;
    var organizacion=await client.GetStringAsync("/Nomina/Empresas");
    Check(WebUtility.HtmlDecode(organizacion).Contains(empresa.Nombre)&&organizacion.Contains("Abrir organización institucional")&&!organizacion.Contains("Crear registro"),"Empresa se consulta desde Organización institucional sin formulario duplicado");
    Check((await client.GetAsync("/Nomina/Empresas/Registrar")).StatusCode==HttpStatusCode.Redirect,"Antiguo acceso de creación vuelve a la consulta institucional");
    await seguridad.Instituciones.Where(i=>i.Id==empresa.InstitucionId).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.Nombre,"Organización actualizada "+tag).SetProperty(i=>i.Email,"institucion@example.test"));
    empresa=await db.Empresas.AsNoTracking().SingleAsync(e=>e.Id==empresa.Id);
    Check(empresa.Nombre=="Organización actualizada "+tag&&empresa.Correo=="institucion@example.test","Nómina refleja cambios de Configuración directamente");
    await seguridad.Instituciones.Where(i=>i.Id==empresa.InstitucionId).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.Nit,(string?)null));
    Check(!await db.Empresas.AnyAsync(e=>e.Id==empresa.Id&&e.Activa),"Una organización sin NIT no habilita nuevos procesos");
    await seguridad.Instituciones.Where(i=>i.Id==empresa.InstitucionId).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.Nit,tag));
    await Rechaza(()=>Guardar(new NmEmpresa{Nit=tag,Nombre="Duplicada"}),"La empresa se administra exclusivamente en Configuración");
    var empleado=new NmEmpleado{Identificacion=tag,Nombres="Prueba",Apellidos=tag};await Guardar(empleado);
    await Rechaza(()=>Guardar(new NmEmpleado{Identificacion=tag,Nombres="Otra",Apellidos="Prueba"}),"No admite identificación duplicada");
    var monteria=await db.Municipios.AsNoTracking().SingleAsync(m=>m.Codigo=="23001");var medellin=await db.Municipios.AsNoTracking().SingleAsync(m=>m.Codigo=="05001");
    Check(monteria.NombreCompleto=="Montería · Córdoba"&&medellin.Departamento=="Antioquia"&&await db.Municipios.CountAsync()>=1121,"Catálogo de municipios con código DANE y departamento");
    var responseHttp=await Post("/Nomina/Empleados/Registrar",new(){["TipoIdentificacion"]="CC",["Identificacion"]=tag+"HTTP",["Nombres"]="Empleado HTTP",["Apellidos"]=tag,["MunicipioResidenciaId"]=monteria.Id.ToString(),["MunicipioNacimientoId"]=medellin.Id.ToString(),["Activo"]="true"},"/Nomina/Empleados/Registrar");
    Check(responseHttp.StatusCode==HttpStatusCode.Redirect,"Formulario MVC crea el empleado y vuelve al listado");
    empleadoHttpId=await db.Empleados.Where(x=>x.Identificacion==tag+"HTTP").Select(x=>x.Id).SingleAsync();creados.Add((nameof(NmEmpleado),empleadoHttpId));
    var conMunicipio=await Leer<NmEmpleado>(empleadoHttpId);
    Check(conMunicipio.MunicipioResidenciaId==monteria.Id&&conMunicipio.MunicipioNacimientoId==medellin.Id&&conMunicipio.Municipio=="Montería","El formulario guarda municipio de residencia y de nacimiento");
    conMunicipio.MunicipioResidenciaId=null;await Guardar(conMunicipio,true);conMunicipio=await Leer<NmEmpleado>(empleadoHttpId);
    Check(conMunicipio.MunicipioResidenciaId==null&&conMunicipio.Municipio==null&&conMunicipio.MunicipioNacimientoId==medellin.Id,"Quitar la residencia también retira su nombre");
    async Task<int> Opcion(string tipoCatalogo,string codigo)=>await db.Catalogos.Where(c=>c.Tipo==tipoCatalogo&&c.Codigo==codigo).Select(c=>c.Id).SingleAsync();
    var profesionPrueba=new NmCatalogo{Tipo="profesiones",Codigo=tag,Nombre="Profesión "+tag};await Guardar(profesionPrueba);
    conMunicipio.ProfesionId=await Opcion("profesiones",tag);conMunicipio.NivelEstudioId=await Opcion("niveles-estudio","6");conMunicipio.GeneroId=await Opcion("generos","1");conMunicipio.EstadoCivilId=await Opcion("estados-civiles","2");conMunicipio.TipoSangreId=await Opcion("tipos-sangre","7");conMunicipio.NumeroHijos=2;conMunicipio.PersonasACargo=0;
    await Guardar(conMunicipio,true);conMunicipio=await Leer<NmEmpleado>(empleadoHttpId);
    Check(conMunicipio.ProfesionId!=null&&conMunicipio.NivelEstudioId!=null&&conMunicipio.NumeroHijos==2&&conMunicipio.PersonasACargo==0,"La ficha guarda profesión, estudios y datos personales");
    var profesionId=conMunicipio.ProfesionId;conMunicipio.ProfesionId=conMunicipio.NivelEstudioId;await Rechaza(()=>Guardar(conMunicipio,true),"No admite como profesión una opción de otro catálogo");conMunicipio.ProfesionId=profesionId;
    conMunicipio.NumeroHijos=31;await Rechaza(()=>Guardar(conMunicipio,true),"No admite un número de hijos fuera de rango");conMunicipio.NumeroHijos=2;
    var formularioPersona=WebUtility.HtmlDecode(await client.GetStringAsync("/Nomina/Empleados/Editar/"+empleadoHttpId));Check(formularioPersona.Contains("name=\"ProfesionId\"")&&formularioPersona.Contains("Unión libre")&&formularioPersona.Contains("Formación"),"El formulario ofrece las opciones de los catálogos");
    Check((await client.GetAsync("/Nomina/Catalogos?tipo=niveles-estudio")).StatusCode==HttpStatusCode.OK,"Los niveles de estudio se administran en Catálogos");
    conMunicipio.MunicipioResidenciaId=-1;await Rechaza(()=>Guardar(conMunicipio,true),"No admite un municipio inexistente");
    var listaHtml=WebUtility.HtmlDecode(await client.GetStringAsync("/Nomina/Empleados?q="+tag+"HTTP"));Check(listaHtml.Contains("Nació en Medellín · Antioquia"),"El directorio muestra el lugar de nacimiento");
    var csvEmpleados=await client.GetStringAsync("/Nomina/Reportes/Exportar?conjunto=empleados");Check(csvEmpleados.Contains("Fondo de cesantías")&&csvEmpleados.Contains("Medellín"),"El reporte de empleados incluye municipios y afiliaciones");
    var editHtml=await client.GetStringAsync("/Nomina/Empleados/Editar/"+empleadoHttpId);
    Check(editHtml.Contains("Empleado HTTP")&&editHtml.Contains("name=\"Version\""),"Formulario MVC carga datos y versión del registro");
    var cargo=new NmCatalogo{Tipo="cargos",Codigo=tag,Nombre="Cargo de prueba"};await Guardar(cargo);
    var costo=new NmCatalogo{Tipo="centros-costo",Codigo=tag,Nombre="Centro de prueba"};await Guardar(costo);
    var tipo=await db.Catalogos.AsNoTracking().FirstAsync(x=>x.Tipo=="tipos-contrato");
    var contrato=new NmContrato{Numero=tag,EmpresaId=empresa.Id,EmpleadoId=empleado.Id,TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=costo.Id,Inicio=new(2091,1,1),Fin=new(2091,12,31),Salario=1000000,HorasMes=100};await Guardar(contrato);
    var eps=await db.Catalogos.AsNoTracking().FirstAsync(x=>x.Tipo=="eps"&&x.Activo);var fondo=await db.Catalogos.AsNoTracking().FirstAsync(x=>x.Tipo=="cesantias"&&x.Activo);
    var contratoHttp=await Post("/Nomina/Contratos/Registrar",new(){["Numero"]=tag+"HTTP",["EmpresaId"]=empresa.Id.ToString(),["EmpleadoId"]=empleadoHttpId.ToString(),["TipoContratoId"]=tipo.Id.ToString(),["CargoId"]=cargo.Id.ToString(),["CentroCostoId"]=costo.Id.ToString(),["Inicio"]="2091-01-01",["Fin"]="2091-12-31",["Salario"]="1234567,50",["HorasMes"]="100,5",["TipoSalario"]="Ordinario",["Periodicidad"]="Mensual",["EpsId"]=eps.Id.ToString(),["CesantiasId"]=fondo.Id.ToString(),["MunicipioId"]=monteria.Id.ToString(),["Activo"]="true"},"/Nomina/Contratos/Registrar");
    Check(contratoHttp.StatusCode==HttpStatusCode.Redirect,"Formulario MVC guarda contrato con decimales en formato local");
    var guardadoHttp=await db.Contratos.AsNoTracking().SingleAsync(x=>x.EmpresaId==empresa.Id&&x.Numero==tag+"HTTP");creados.Add((nameof(NmContrato),guardadoHttp.Id));
    var fichaHttp=WebUtility.HtmlDecode(await client.GetStringAsync("/TalentoHumano/Ficha/Index/"+empleadoHttpId));
    Check(fichaHttp.Contains("<dd>"+eps.Nombre+"</dd>")&&fichaHttp.Contains("<dd>"+fondo.Nombre+"</dd>")&&fichaHttp.Contains("<dd>Montería · Córdoba</dd>"),"La hoja de vida de Talento Humano muestra las afiliaciones y el municipio del contrato de Nómina");
    var perfilHttp=WebUtility.HtmlDecode(await client.GetStringAsync("/TalentoHumano/Ficha/Perfil/"+empleadoHttpId));
    Check(perfilHttp.Contains("Se edita en el contrato de Nómina")&&perfilHttp.Contains("id=\"Arl\""),"El perfil no duplica la afiliación registrada en Nómina");
    Check(guardadoHttp.Salario==1234568m&&guardadoHttp.HorasMes==100.5m,"El salario se guarda en pesos enteros y las horas conservan su valor");
    await Rechaza(()=>Guardar(new NmContrato{Numero=tag+"2",EmpresaId=empresa.Id,EmpleadoId=empleado.Id,TipoContratoId=tipo.Id,CargoId=cargo.Id,CentroCostoId=costo.Id,Inicio=new(2091,1,5),Fin=new(2091,2,1),Salario=1000000,HorasMes=100}),"Rechaza contratos activos con fechas cruzadas");
    var concepto=new NmConcepto{Codigo=tag,Nombre="Novedad de prueba",Naturaleza="Devengo"};await Guardar(concepto);
    var periodo=new NmPeriodo{EmpresaId=empresa.Id,Codigo=tag,Nombre="Prueba",Inicio=new(2091,1,1),Fin=new(2091,1,31),Pago=new(2091,1,31)};await Guardar(periodo);
    await Rechaza(()=>Guardar(new NmPeriodo{EmpresaId=empresa.Id,Codigo=tag+"2",Nombre="Cruce",Inicio=new(2091,1,10),Fin=new(2091,1,20),Pago=new(2091,1,31)}),"Rechaza periodos con fechas cruzadas");
    await Rechaza(()=>Guardar(new NmNovedad{PeriodoId=periodo.Id,ContratoId=contrato.Id,ConceptoId=concepto.Id,Fecha=new(2091,1,15),Valor=50,Referencia=tag}),"Rechaza novedades en periodos sin abrir");
    if(!await db.Parametros.AnyAsync(x=>x.Anio==2091)){var parametro=new NmParametroAnual{Anio=2091,SalarioMinimo=1000000,Uvt=10000,Fuente="Datos artificiales para prueba automatizada "+tag};await Guardar(parametro);}
    await Estado(periodo,"abrir");Check((await Leer<NmPeriodo>(periodo.Id)).Estado=="Abierto","Apertura exige y utiliza los datos base preparados");
    var novedad=new NmNovedad{PeriodoId=periodo.Id,ContratoId=contrato.Id,ConceptoId=concepto.Id,Fecha=new(2091,1,15),Valor=50,Referencia=tag};await Guardar(novedad);
    await Rechaza(()=>Guardar(new NmNovedad{PeriodoId=periodo.Id,ContratoId=contrato.Id,ConceptoId=concepto.Id,Fecha=new(2091,2,15),Valor=50,Referencia=tag+"FECHA"}),"Rechaza novedades fuera de la vigencia del periodo");
    await Rechaza(()=>Guardar(new NmNovedad{PeriodoId=periodo.Id,ContratoId=contrato.Id,ConceptoId=concepto.Id,Fecha=new(2091,1,15),Valor=50,Referencia=tag}),"Rechaza novedades duplicadas por referencia");
    var otraEmpresa=await EmpresaPrueba(tag+"OTRA","Otra empresa temporal");
    var otroPeriodo=new NmPeriodo{EmpresaId=otraEmpresa.Id,Codigo=tag,Nombre="Otro",Inicio=new(2091,1,1),Fin=new(2091,1,31),Pago=new(2091,1,31)};await Guardar(otroPeriodo);
    await db.Periodos.Where(x=>x.Id==otroPeriodo.Id).ExecuteUpdateAsync(set=>set.SetProperty(x=>x.Estado,"Abierto"));
    await Rechaza(()=>Guardar(new NmNovedad{PeriodoId=otroPeriodo.Id,ContratoId=contrato.Id,ConceptoId=concepto.Id,Fecha=new(2091,1,15),Valor=50,Referencia=tag+"CRUCE"}),"Rechaza mezclar empresas entre contrato y periodo");
    var antes=await Leer<NmEmpleado>(empleado.Id);var actual=await Leer<NmEmpleado>(empleado.Id);actual.Telefono="111111";await Guardar(actual,true);antes.Telefono="222222";
    await Rechaza(()=>Guardar(antes,true),"Rechaza guardar una edición con versión obsoleta");
    await Estado(periodo,"bloquear");var editarNovedad=await Leer<NmNovedad>(novedad.Id);editarNovedad.Valor=100;
    await Rechaza(()=>Guardar(editarNovedad,true),"Bloquear captura impide editar novedades");
    await Estado(periodo,"reabrir");await Guardar(editarNovedad,true);Check((await Leer<NmNovedad>(novedad.Id)).Valor==100,"Reabrir permite corregir las novedades");
    var editarContrato=await Leer<NmContrato>(contrato.Id);editarContrato.Salario=2000000;
    await Rechaza(()=>Guardar(editarContrato,true),"Conserva el salario histórico de contratos con novedades");
    var editarConcepto=await Leer<NmConcepto>(concepto.Id);editarConcepto.Naturaleza="Deduccion";
    await Rechaza(()=>Guardar(editarConcepto,true),"Conserva la naturaleza histórica de conceptos con novedades");
    var reporte=await client.GetAsync("/Nomina/Reportes/Exportar?conjunto=novedades&periodoId="+periodo.Id);
    Check(reporte.StatusCode==HttpStatusCode.OK&&(await reporte.Content.ReadAsStringAsync()).Contains(tag),"Exportación CSV contiene las novedades del periodo consultado");
    Check(await db.Auditoria.AnyAsync(x=>x.Entidad==nameof(NmNovedad)&&x.RegistroId==novedad.Id),"Operaciones de nómina quedan en el historial");
    // Se invocan los SP sin pasar por NominaService: SQL debe rechazar también los datos inválidos.
    await Rechaza(async()=>{await Proceso("usp_Nm_GuardarRegistro",NominaSp.P("@Entidad",SqlDbType.NVarChar,"NmEmpresa",80),NominaSp.P("@Datos",SqlDbType.NVarChar,NominaSp.Json(new{Nit=tag,Nombre="Duplicada desde SQL",Direccion=(string?)null,Correo=(string?)null,Telefono=(string?)null,Activa=true}),-1));},"El SP impide administrar empresas por fuera de Configuración");
    await Rechaza(async()=>{await Proceso("usp_Nm_GuardarRegistro",NominaSp.P("@Entidad",SqlDbType.NVarChar,"Usuarios",80),NominaSp.P("@Datos",SqlDbType.NVarChar,"{}",-1));},"El SP rechaza entidades fuera de la lista de Nómina");
    var salarioConcepto=new NmConcepto{Codigo=tag+"SAL",Nombre="Salario de prueba"};await Guardar(salarioConcepto);
    var deduccion=new NmConcepto{Codigo=tag+"DED",Nombre="Deducción artificial",Naturaleza="Deduccion"};await Guardar(deduccion);
    var aporte=new NmConcepto{Codigo=tag+"APO",Nombre="Aporte artificial",Naturaleza="Aporte"};await Guardar(aporte);
    var provision=new NmConcepto{Codigo=tag+"PRO",Nombre="Provisión artificial",Naturaleza="Provision"};await Guardar(provision);
    async Task<DataSet> Gestion(string vista,int? id=null,DateTime? corte=null)=>await Proceso("usp_Nm_ConsultarGestion",NominaSp.P("@Vista",SqlDbType.NVarChar,vista,30),NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@ContratoId",SqlDbType.Int,contrato.Id),NominaSp.P("@Corte",SqlDbType.Date,corte??new DateTime(2091,12,31)));
    async Task<int> Obligacion(string referencia)=>Convert.ToInt32((await Proceso("usp_Nm_RegistrarObligacion",NominaSp.P("@ContratoId",SqlDbType.Int,contrato.Id),NominaSp.P("@ConceptoId",SqlDbType.Int,deduccion.Id),NominaSp.P("@Tipo",SqlDbType.NVarChar,"Prestamo",20),NominaSp.P("@Tercero",SqlDbType.NVarChar,"Tercero artificial",150),NominaSp.P("@Referencia",SqlDbType.NVarChar,referencia,100),NominaSp.P("@Capital",SqlDbType.Decimal,100m),NominaSp.P("@Cuota",SqlDbType.Decimal,60m),NominaSp.P("@Desde",SqlDbType.Date,new DateTime(2091,1,1)),NominaSp.P("@Soporte",SqlDbType.NVarChar,"Soporte de prueba",1000))).Tables[0].Rows[0]["Id"]);
    var obligacionId=await Obligacion(tag);await Rechaza(async()=>{await Obligacion(tag);},"SQL rechaza obligaciones duplicadas");
    async Task<DataSet> ObligacionDetalle()=>await Gestion("DetalleObligacion",obligacionId);
    var versionObligacion=(await ObligacionDetalle()).Tables[0].Rows[0]["Version"];var claveCuota=Guid.NewGuid();
    async Task<int> Programar()=>Convert.ToInt32((await Proceso("usp_Nm_ProgramarCuota",NominaSp.P("@ObligacionId",SqlDbType.Int,obligacionId),NominaSp.P("@PeriodoId",SqlDbType.Int,periodo.Id),NominaSp.P("@Version",SqlDbType.Binary,versionObligacion,8),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,claveCuota))).Tables[0].Rows[0]["Id"]);
    var cuotaId=await Programar();Check(await Programar()==cuotaId,"Programar dos veces la solicitud conserva una sola cuota y novedad");
    var novedadCuota=await db.Novedades.AsNoTracking().SingleAsync(n=>n.PeriodoId==periodo.Id&&n.ConceptoId==deduccion.Id);creados.Add((nameof(NmNovedad),novedadCuota.Id));
    Check(novedadCuota.Valor==60m&&(decimal)(await ObligacionDetalle()).Tables[0].Rows[0]["Disponible"]==40m,"La cuota reserva saldo y genera el descuento mediante el SP de novedades");
    novedadCuota.Valor=1m;await Rechaza(()=>Guardar(novedadCuota,true),"Una novedad generada por cuota no puede alterarse desde la captura manual");
    async Task Abonar(decimal valor,Guid clave,string referencia,int? cuota=null)=>_ = await Proceso("usp_Nm_AbonarObligacion",NominaSp.P("@ObligacionId",SqlDbType.Int,obligacionId),NominaSp.P("@CuotaId",SqlDbType.Int,cuota),NominaSp.P("@Fecha",SqlDbType.Date,new DateTime(2091,1,31)),NominaSp.P("@Valor",SqlDbType.Decimal,valor),NominaSp.P("@Referencia",SqlDbType.NVarChar,referencia,100),NominaSp.P("@Soporte",SqlDbType.NVarChar,"Evidencia documental artificial",1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,clave));
    await Rechaza(()=>Abonar(41m,Guid.NewGuid(),tag+"EXCESO"),"Un abono libre no consume dinero reservado para cuotas");
    var cuota=(await ObligacionDetalle()).Tables[1].Rows[0];
    await Proceso("usp_Nm_CancelarCuota",NominaSp.P("@Id",SqlDbType.Int,cuotaId),NominaSp.P("@Version",SqlDbType.Binary,cuota["Version"],8),NominaSp.P("@Motivo",SqlDbType.NVarChar,"Cancelar prueba antes del cálculo",1000));
    Check(!await db.Novedades.AnyAsync(n=>n.Id==novedadCuota.Id)&&(decimal)(await ObligacionDetalle()).Tables[0].Rows[0]["Disponible"]==100m,"Cancelar la cuota conserva su historia y retira únicamente su novedad");
    var claveAbono=Guid.NewGuid();await Abonar(20m,claveAbono,tag+"AB");await Abonar(20m,claveAbono,tag+"AB");
    Check((decimal)(await ObligacionDetalle()).Tables[0].Rows[0]["SaldoDocumental"]==80m,"Abonos documentales repetidos no duplican la reducción del saldo");
    await Rechaza(()=>Abonar(81m,Guid.NewGuid(),tag+"SOBRE"),"SQL impide abonar por encima del capital pendiente");
    Check((await client.GetAsync("/Nomina/Obligaciones/Detalle/"+obligacionId)).StatusCode==HttpStatusCode.OK,"Vista de cuotas y abonos muestra el detalle SQL");
    async Task<int> Saldo(decimal valor,DateTime fecha,string referencia,Guid clave)=>Convert.ToInt32((await Proceso("usp_Nm_RegistrarSaldo",NominaSp.P("@ContratoId",SqlDbType.Int,contrato.Id),NominaSp.P("@Tipo",SqlDbType.NVarChar,"VacacionesDias",30),NominaSp.P("@Fecha",SqlDbType.Date,fecha),NominaSp.P("@Valor",SqlDbType.Decimal,valor),NominaSp.P("@Referencia",SqlDbType.NVarChar,referencia,100),NominaSp.P("@Soporte",SqlDbType.NVarChar,"Migración artificial conciliada",1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,clave))).Tables[0].Rows[0]["Id"]);
    var claveSaldo=Guid.NewGuid();var creditoId=await Saldo(10m,new(2091,1,1),tag+"INI",claveSaldo);Check(await Saldo(10m,new(2091,1,1),tag+"INI",claveSaldo)==creditoId,"Importar el mismo saldo inicial no duplica movimientos");
    await Saldo(-3m,new(2091,1,5),tag+"CONSUMO",Guid.NewGuid());
    Check((decimal)(await Gestion("Saldos",corte:new(2091,1,3))).Tables[6].Rows[0]["Saldo"]==10m,"El saldo a una fecha de corte excluye movimientos posteriores");
    await Rechaza(async()=>{await Saldo(-8m,new(2091,1,2),tag+"RETRO",Guid.NewGuid());},"Un movimiento retroactivo no puede dejar negativos en fechas posteriores");
    await Rechaza(async()=>{await Proceso("usp_Nm_ReversarSaldo",NominaSp.P("@Id",SqlDbType.Int,creditoId),NominaSp.P("@Fecha",SqlDbType.Date,new DateTime(2091,1,7)),NominaSp.P("@Motivo",SqlDbType.NVarChar,"Prueba de saldo insuficiente",1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));},"No se revierte un saldo inicial ya consumido sin compensar sus movimientos");
    async Task<int> SolicitarVacaciones(Guid clave)=>Convert.ToInt32((await Proceso("usp_Nm_SolicitarVacaciones",NominaSp.P("@ContratoId",SqlDbType.Int,contrato.Id),NominaSp.P("@Inicio",SqlDbType.Date,new DateTime(2091,1,10)),NominaSp.P("@Fin",SqlDbType.Date,new DateTime(2091,1,12)),NominaSp.P("@Dias",SqlDbType.Decimal,3m),NominaSp.P("@Soporte",SqlDbType.NVarChar,"Días artificiales revisados",1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,clave))).Tables[0].Rows[0]["Id"]);
    var claveVac=Guid.NewGuid();var vacId=await SolicitarVacaciones(claveVac);Check(await SolicitarVacaciones(claveVac)==vacId,"Reintentar una solicitud de vacaciones conserva el registro");
    await Rechaza(async()=>{await SolicitarVacaciones(Guid.NewGuid());},"SQL rechaza solicitudes con fechas cruzadas");
    async Task Vacacion(string accion){var v=(await Gestion("Vacaciones")).Tables[0].Rows.Cast<DataRow>().Single(r=>(int)r["Id"]==vacId);await Proceso("usp_Nm_AccionVacaciones",NominaSp.P("@Id",SqlDbType.Int,vacId),NominaSp.P("@Version",SqlDbType.Binary,v["Version"],8),NominaSp.P("@Accion",SqlDbType.NVarChar,accion,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,"Actuación artificial revisada",1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));}
    await Vacacion("Aprobar");Check((decimal)(await Gestion("Saldos")).Tables[6].Rows[0]["Saldo"]==4m,"Aprobar vacaciones consume únicamente los días explícitos del saldo");
    await Vacacion("Cancelar");Check((decimal)(await Gestion("Saldos")).Tables[6].Rows[0]["Saldo"]==7m,"Cancelar vacaciones aprobadas genera un movimiento inverso trazable");
    async Task Regla(int conceptoId,string metodo,decimal factor,decimal divisor)=>_ = await Proceso("usp_Nm_GuardarRegla",NominaSp.P("@EmpresaId",SqlDbType.Int,empresa.Id),NominaSp.P("@ConceptoId",SqlDbType.Int,conceptoId),NominaSp.P("@Desde",SqlDbType.Date,new DateTime(2091,1,1)),NominaSp.P("@Hasta",SqlDbType.Date,new DateTime(2091,12,31)),NominaSp.P("@Metodo",SqlDbType.NVarChar,metodo,40),NominaSp.P("@Factor",SqlDbType.Decimal,factor),NominaSp.P("@Divisor",SqlDbType.Decimal,divisor),NominaSp.P("@Fuente",SqlDbType.NVarChar,"Prueba aritmética artificial "+tag,1000));
    await Regla(salarioConcepto.Id,"Salario",1,30);await Regla(concepto.Id,"Novedad",1,1);await Regla(deduccion.Id,"PorcentajeIBC",10,1);await Regla(aporte.Id,"PorcentajePrestaciones",20,1);await Regla(provision.Id,"PorcentajeDevengado",3,1);
    Check((await client.GetStringAsync("/Nomina/Reglas")).Contains("Finalizar vigencia"),"Pantalla de reglas permite finalizar una vigencia con motivo y versión");
    await Rechaza(()=>Regla(salarioConcepto.Id,"Salario",1,30),"SQL rechaza reglas con vigencias superpuestas");
    async Task Base(int contratoId,decimal ibc,decimal prest)=>_ = await Proceso("usp_Nm_GuardarBase",NominaSp.P("@PeriodoId",SqlDbType.Int,periodo.Id),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),NominaSp.P("@DiasSalario",SqlDbType.Decimal,15m),NominaSp.P("@IBC",SqlDbType.Decimal,ibc),NominaSp.P("@BasePrestaciones",SqlDbType.Decimal,prest),NominaSp.P("@Fuente",SqlDbType.NVarChar,"Base artificial para prueba "+tag,1000));
    await Base(contrato.Id,200000,300000);await Base(guardadoHttp.Id,100000,200000);
    await Estado(periodo,"bloquear");var periodoCalculo=await Leer<NmPeriodo>(periodo.Id);var solicitud=Guid.NewGuid();
    async Task<int> Calcular(Guid clave){var resultado=await Proceso("usp_Nm_Liquidar",NominaSp.P("@PeriodoId",SqlDbType.Int,periodo.Id),NominaSp.P("@Version",SqlDbType.Binary,periodoCalculo.Version,8),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,clave));return (int)resultado.Tables[0].Rows[0]["Id"];}
    var lqId=await Calcular(solicitud);Check(await Calcular(solicitud)==lqId,"Repetir la misma solicitud no duplica liquidaciones");
    async Task<DataSet> Desglose()=>await Proceso("usp_Nm_ConsultarProceso",NominaSp.P("@Vista",SqlDbType.NVarChar,"Detalle",30),NominaSp.P("@Id",SqlDbType.Int,lqId));
    var desglose=await Desglose();Check(desglose.Tables[1].Rows.Count==2,"SQL conserva resultados individuales de ambos contratos");
    var totales=desglose.Tables[0].Rows[0];
    Check((decimal)totales["Devengos"]==1117384m&&(decimal)totales["Deducciones"]==30000m&&(decimal)totales["Aportes"]==100000m&&(decimal)totales["Provisiones"]==33522m&&(decimal)totales["Neto"]==1087384m,"Motor SQL calcula salario prorrateado, novedad, deducciones, aportes, provisiones y neto con valores de prueba");
    Check((await client.GetAsync("/Nomina/Liquidaciones/Detalle/"+lqId)).StatusCode==HttpStatusCode.OK,"La pantalla muestra el desglose calculado por SQL");
    await Rechaza(()=>Estado(periodo,"reabrir"),"SQL impide reabrir captura con una liquidación vigente");
    async Task Actuar(string accion){var detalle=await Desglose();await Proceso("usp_Nm_AccionLiquidacion",NominaSp.P("@Id",SqlDbType.Int,lqId),NominaSp.P("@Version",SqlDbType.Binary,detalle.Tables[0].Rows[0]["Version"],8),NominaSp.P("@Accion",SqlDbType.NVarChar,accion,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,"Prueba de transición "+tag,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,Guid.NewGuid()));}
    await Rechaza(()=>Actuar("Cerrar"),"SQL impide cerrar sin revisión y aprobación previas");await Actuar("Revisar");await Actuar("Aprobar");await Actuar("Cerrar");
    await Rechaza(async()=>{await Calcular(Guid.NewGuid());},"SQL impide recalcular resultados cerrados");
    async Task<int> Asiento()=>Convert.ToInt32((await Proceso("usp_Nm_GenerarAsiento",NominaSp.P("@LiquidacionId",SqlDbType.Int,lqId),NominaSp.P("@Version",SqlDbType.Binary,(await Desglose()).Tables[0].Rows[0]["Version"],8))).Tables[0].Rows[0]["Id"]);
    await Rechaza(async()=>{await Asiento();},"SQL impide contabilizar si faltan las cuentas requeridas");
    foreach(var c in new int?[]{salarioConcepto.Id,concepto.Id,deduccion.Id,aporte.Id,provision.Id,null})await Proceso("usp_Nm_GuardarMapaContable",NominaSp.P("@EmpresaId",SqlDbType.Int,empresa.Id),NominaSp.P("@ConceptoId",SqlDbType.Int,c),NominaSp.P("@CuentaDebito",SqlDbType.NVarChar,"PRUEBA-GASTO",30),NominaSp.P("@CuentaCredito",SqlDbType.NVarChar,"PRUEBA-POR-PAGAR",30),NominaSp.P("@Soporte",SqlDbType.NVarChar,"Mapa contable artificial",1000));
    var asientoId=await Asiento();Check(await Asiento()==asientoId,"Generar nuevamente el asiento devuelve el original sin duplicar líneas");
    var asiento=(await Gestion("DetalleAsiento",asientoId)).Tables[0].Rows[0];
    Check((decimal)asiento["TotalDebito"]==1250906m&&(decimal)asiento["TotalCredito"]==1250906m,"Asiento balancea devengos, deducciones, aportes, provisiones y neto");
    Check((await client.GetAsync("/Nomina/Contabilidad/Detalle/"+asientoId)).StatusCode==HttpStatusCode.OK&&(await client.GetAsync("/Nomina/Contabilidad/Exportar/"+asientoId)).StatusCode==HttpStatusCode.OK,"El asiento interno se consulta y exporta");
    var comprobante=WebUtility.HtmlDecode(await client.GetStringAsync("/Nomina/Comprobantes/Detalle?liquidacionId="+lqId));
    Check(comprobante.Contains("Comprobante de pago de n")&&comprobante.Contains(empresa.Nombre),"Comprobante muestra la empresa del resultado histórico y su título");
    Check((await client.GetAsync("/Nomina/Comprobantes/Detalle?liquidacionId="+lqId+"&empleadoLiquidacionId=2147483647")).StatusCode==HttpStatusCode.NotFound,"No admite comprobantes de empleados ajenos a la liquidación");
    await Actuar("Reversar");await Estado(periodo,"reabrir");Check((await Desglose()).Tables[0].Rows[0]["Estado"].ToString()=="Reversada","Reverso conserva el resultado y habilita corregir la captura");
    Check((await Gestion("DetalleAsiento",asientoId)).Tables[0].Rows[0]["Estado"].ToString()=="Reversado","Reversar la liquidación revierte atómicamente su asiento interno");
    var reglasActuales=await Proceso("usp_Nm_ConsultarProceso",NominaSp.P("@Vista",SqlDbType.NVarChar,"Reglas",30));var reglaSalario=reglasActuales.Tables[0].Rows.Cast<DataRow>().Single(r=>(int)r["EmpresaId"]==empresa.Id&&(int)r["ConceptoId"]==salarioConcepto.Id);
    await Rechaza(async()=>{await Proceso("usp_Nm_FinalizarRegla",NominaSp.P("@Id",SqlDbType.Int,reglaSalario["Id"]),NominaSp.P("@Version",SqlDbType.Binary,reglaSalario["Version"],8),NominaSp.P("@Hasta",SqlDbType.Date,new DateTime(2091,1,15)),NominaSp.P("@Motivo",SqlDbType.NVarChar,"No debe recortar el periodo ya calculado",1000));},"SQL impide acortar una regla por debajo de un periodo que la utilizó");
    await Proceso("usp_Nm_FinalizarRegla",NominaSp.P("@Id",SqlDbType.Int,reglaSalario["Id"]),NominaSp.P("@Version",SqlDbType.Binary,reglaSalario["Version"],8),NominaSp.P("@Hasta",SqlDbType.Date,new DateTime(2091,1,31)),NominaSp.P("@Motivo",SqlDbType.NVarChar,"Final de vigencia de prueba",1000));
    await Proceso("usp_Nm_GuardarRegla",NominaSp.P("@EmpresaId",SqlDbType.Int,empresa.Id),NominaSp.P("@ConceptoId",SqlDbType.Int,salarioConcepto.Id),NominaSp.P("@Desde",SqlDbType.Date,new DateTime(2091,2,1)),NominaSp.P("@Hasta",SqlDbType.Date,new DateTime(2091,12,31)),NominaSp.P("@Metodo",SqlDbType.NVarChar,"Salario",40),NominaSp.P("@Factor",SqlDbType.Decimal,1m),NominaSp.P("@Divisor",SqlDbType.Decimal,30m),NominaSp.P("@Fuente",SqlDbType.NVarChar,"Nueva vigencia de prueba "+tag,1000));
    Check((decimal)(await Desglose()).Tables[0].Rows[0]["Neto"]==1087384m,"Una nueva vigencia de regla no cambia los importes de una versión anterior");
    obligacionId=await Obligacion(tag+"PARCIAL");versionObligacion=(await ObligacionDetalle()).Tables[0].Rows[0]["Version"];claveCuota=Guid.NewGuid();cuotaId=await Programar();
    var novedadAplicada=await db.Novedades.AsNoTracking().SingleAsync(n=>n.PeriodoId==periodo.Id&&n.ConceptoId==deduccion.Id);creados.Add((nameof(NmNovedad),novedadAplicada.Id));
    await Abonar(20m,Guid.NewGuid(),tag+"ABPARCIAL",cuotaId);var parcial=(await ObligacionDetalle()).Tables[0].Rows[0];
    Check((decimal)parcial["SaldoDocumental"]==80m&&(decimal)parcial["Reservado"]==40m&&(decimal)parcial["Disponible"]==40m,"Un abono parcial reduce tanto el saldo como la reserva pendiente de la cuota");
    cuota=(await ObligacionDetalle()).Tables[1].Rows[0];await Rechaza(async()=>{await Proceso("usp_Nm_CancelarCuota",NominaSp.P("@Id",SqlDbType.Int,cuotaId),NominaSp.P("@Version",SqlDbType.Binary,cuota["Version"],8),NominaSp.P("@Motivo",SqlDbType.NVarChar,"Prueba con abono ya registrado",1000));},"No se cancela una cuota con abonos documentados");
    await Abonar(40m,Guid.NewGuid(),tag+"ABCUMPLIDA",cuotaId);Check((await ObligacionDetalle()).Tables[1].Rows[0]["Estado"].ToString()=="Aplicada","La cuota queda aplicada solo al completar su valor con abonos documentados");
    await Abonar(40m,Guid.NewGuid(),tag+"ABFINAL");Check(!(bool)(await ObligacionDetalle()).Tables[0].Rows[0]["Activa"],"Pagar documentalmente todo el capital desactiva la obligación");
    await using(var revision=app.Services.CreateAsyncScope())
    {
        revision.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=actor};
        var diagnostico=await revision.ServiceProvider.GetRequiredService<Sigav.Services.Nomina.PreparacionNominaService>().Consultar(empresa.Id,2091);
        Check(diagnostico.Empresa?.Id==empresa.Id&&diagnostico.Anio==2091&&!diagnostico.ListaParaProduccion,"Diagnóstico usa la empresa y vigencia seleccionadas y mantiene visibles los procesos faltantes");
        Check(diagnostico.Controles.Single(c=>c.Nombre=="Periodos de la empresa").Evidencia.StartsWith("1 periodos"),"Diagnóstico no mezcla periodos de distintas empresas");
    }
    using var anonimo=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=client.BaseAddress};
    Check((await anonimo.GetAsync("/Nomina/Empleados")).StatusCode==HttpStatusCode.Redirect,"Datos de empleados exigen autenticación");
    Check((await client.PostAsync("/Nomina/Empleados/Registrar",new FormUrlEncodedContent(new Dictionary<string,string>{{"Nombres","Sin token"}}))).StatusCode==HttpStatusCode.BadRequest,"Formularios exigen token antifalsificación");
}
finally
{
    db.ChangeTracker.Clear();
    var empresasProcesos=creados.Where(x=>x.Entidad==nameof(NmEmpresa)).Select(x=>x.Id).ToArray();var jsonEmpresas=System.Text.Json.JsonSerializer.Serialize(empresasProcesos);
    await db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @Empresas nvarchar(max)={jsonEmpresas};
DECLARE @Contratos TABLE(Id int PRIMARY KEY);INSERT @Contratos SELECT Id FROM dbo.NmContrato WHERE EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
;WITH Elementos AS(
 SELECT N'NmObligacion' Entidad,o.Id FROM dbo.NmObligacion o JOIN @Contratos c ON c.Id=o.ContratoId
 UNION ALL SELECT N'NmCuotaPeriodo',q.Id FROM dbo.NmCuotaPeriodo q JOIN dbo.NmObligacion o ON o.Id=q.ObligacionId JOIN @Contratos c ON c.Id=o.ContratoId
 UNION ALL SELECT N'NmAbonoObligacion',a.Id FROM dbo.NmAbonoObligacion a JOIN dbo.NmObligacion o ON o.Id=a.ObligacionId JOIN @Contratos c ON c.Id=o.ContratoId
 UNION ALL SELECT N'NmMovimientoSaldo',m.Id FROM dbo.NmMovimientoSaldo m JOIN @Contratos c ON c.Id=m.ContratoId
 UNION ALL SELECT N'NmSolicitudVacacion',v.Id FROM dbo.NmSolicitudVacacion v JOIN @Contratos c ON c.Id=v.ContratoId
 UNION ALL SELECT N'NmMapaContable',Id FROM dbo.NmMapaContable WHERE EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas))
 UNION ALL SELECT N'NmAsientoInterno',a.Id FROM dbo.NmAsientoInterno a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas))
) DELETE t FROM dbo.NmTrazaProceso t JOIN Elementos e ON e.Entidad=t.Entidad AND e.Id=t.RegistroId;
DELETE d FROM dbo.NmAsientoLinea d JOIN dbo.NmAsientoInterno a ON a.Id=d.AsientoId JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE a FROM dbo.NmAsientoInterno a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE a FROM dbo.ThAbonoPrestamo a JOIN dbo.ThPrestamo p ON p.Id=a.PrestamoId WHERE p.EmpleadoId IN(SELECT k.EmpleadoId FROM dbo.NmContrato k JOIN @Contratos x ON x.Id=k.Id);DELETE dbo.ThPrestamo WHERE EmpleadoId IN(SELECT k.EmpleadoId FROM dbo.NmContrato k JOIN @Contratos x ON x.Id=k.Id);
DELETE a FROM dbo.NmAbonoObligacion a JOIN dbo.NmObligacion o ON o.Id=a.ObligacionId JOIN @Contratos c ON c.Id=o.ContratoId;
DELETE q FROM dbo.NmCuotaPeriodo q JOIN dbo.NmObligacion o ON o.Id=q.ObligacionId JOIN @Contratos c ON c.Id=o.ContratoId;
DELETE o FROM dbo.NmObligacion o JOIN @Contratos c ON c.Id=o.ContratoId;
DELETE v FROM dbo.NmSolicitudVacacion v JOIN @Contratos c ON c.Id=v.ContratoId;
DELETE m FROM dbo.NmMovimientoSaldo m JOIN @Contratos c ON c.Id=m.ContratoId WHERE m.ReversaDeId IS NOT NULL;
DELETE m FROM dbo.NmMovimientoSaldo m JOIN @Contratos c ON c.Id=m.ContratoId;
DELETE FROM dbo.NmMapaContable WHERE EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE t FROM dbo.NmTrazaProceso t WHERE (t.Entidad=N'NmReglaCalculo' AND EXISTS(SELECT 1 FROM dbo.NmReglaCalculo r WHERE r.Id=t.RegistroId AND r.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas)))) OR(t.Entidad=N'NmBasePeriodo' AND EXISTS(SELECT 1 FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE b.Id=t.RegistroId AND p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas)))) OR(t.Entidad=N'NmLiquidacion' AND EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE l.Id=t.RegistroId AND p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas))));
DELETE a FROM dbo.NmAccionLiquidacion a JOIN dbo.NmLiquidacion l ON l.Id=a.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE d FROM dbo.NmLiquidacionLinea d JOIN dbo.NmLiquidacionEmpleado e ON e.Id=d.LiquidacionEmpleadoId JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE e FROM dbo.NmLiquidacionEmpleado e JOIN dbo.NmLiquidacion l ON l.Id=e.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE l FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE b FROM dbo.NmBasePeriodo b JOIN dbo.NmPeriodo p ON p.Id=b.PeriodoId WHERE p.EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));
DELETE FROM dbo.NmReglaCalculo WHERE EmpresaId IN(SELECT CONVERT(int,value) FROM OPENJSON(@Empresas));");
    foreach(var grupo in creados.GroupBy(x=>x.Entidad)){var ids=grupo.Select(x=>x.Id).ToArray();var jsonIds=System.Text.Json.JsonSerializer.Serialize(ids);await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.NmTrazaProceso WHERE Entidad={grupo.Key} AND RegistroId IN(SELECT CONVERT(int,value) FROM OPENJSON({jsonIds}));");}
    foreach(var grupo in creados.GroupBy(x=>x.Entidad)){var ids=grupo.Select(x=>x.Id).ToArray();await db.Auditoria.Where(x=>x.Entidad==grupo.Key&&ids.Contains(x.RegistroId)).ExecuteDeleteAsync();}
    var empleados=creados.Where(x=>x.Entidad==nameof(NmEmpleado)).Select(x=>x.Id).ToArray();var empresas=creados.Where(x=>x.Entidad==nameof(NmEmpresa)).Select(x=>x.Id).ToArray();var conceptos=creados.Where(x=>x.Entidad==nameof(NmConcepto)).Select(x=>x.Id).ToArray();var catalogos=creados.Where(x=>x.Entidad==nameof(NmCatalogo)).Select(x=>x.Id).ToArray();var parametros=creados.Where(x=>x.Entidad==nameof(NmParametroAnual)).Select(x=>x.Id).ToArray();
    await db.Novedades.Where(x=>empresas.Contains(x.Periodo.EmpresaId)).ExecuteDeleteAsync();await db.Periodos.Where(x=>empresas.Contains(x.EmpresaId)).ExecuteDeleteAsync();await db.Contratos.Where(x=>empresas.Contains(x.EmpresaId)).ExecuteDeleteAsync();await db.Conceptos.Where(x=>conceptos.Contains(x.Id)).ExecuteDeleteAsync();await db.Empleados.Where(x=>empleados.Contains(x.Id)).ExecuteDeleteAsync();foreach(var empresaBorrar in empresas)await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.NmEmpresa WHERE Id={empresaBorrar}");await seguridad.Instituciones.Where(i=>institucionesPrueba.Contains(i.Id)).ExecuteDeleteAsync();await db.Catalogos.Where(x=>catalogos.Contains(x.Id)).ExecuteDeleteAsync();await db.Parametros.Where(x=>parametros.Contains(x.Id)).ExecuteDeleteAsync();
    await app.StopAsync();
}
Console.WriteLine("RESULTADO: maestros, contratos, periodos, novedades, reportes y controles de Nómina aprobados. Datos temporales eliminados.");
static void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
static string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
