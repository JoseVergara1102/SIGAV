using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public partial class AdministracionThService(SigavSeguridadContext db,NavegacionService nav,ArchivoThService archivos,ILogger<AdministracionThService> logger,IHttpContextAccessor contexto)
{
 public static readonly TipoAdministracionTh[] Tipos=[
  new("ThEmpleado","Colaboradores",typeof(ThEmpleado)),new("ThCargo","Cargos",typeof(ThCargo)),new("Sede","Sedes",typeof(Sede)),new("Dependencia","Dependencias",typeof(Dependencia)),
  new("ThContrato","Contratos",typeof(ThContrato)),new("ThVencimiento","Pólizas y cursos normativos",typeof(ThVencimiento)),new("ThDocumento","Documentos",typeof(ThDocumento)),new("ThSolicitudDocumento","Solicitudes de documentos",typeof(ThSolicitudDocumento)),
  new("ThMotivoAusencia","Motivos de ausencia",typeof(ThMotivoAusencia)),new("ThAusencia","Permisos, incapacidades y novedades",typeof(ThAusencia)),new("ThTurno","Turnos",typeof(ThTurno)),new("ThVacacion","Vacaciones",typeof(ThVacacion)),
  new("ThPrestamo","Préstamos y libranzas",typeof(ThPrestamo)),new("ThAbonoPrestamo","Abonos",typeof(ThAbonoPrestamo)),new("ThCertificado","Certificados y cartas",typeof(ThCertificado)),
  new("ThEvaluacion","Evaluaciones y encuestas",typeof(ThEvaluacion)),new("ThPregunta","Preguntas de evaluación",typeof(ThPregunta)),new("ThAsignacionEvaluacion","Asignaciones de evaluación",typeof(ThAsignacionEvaluacion)),new("ThRespuestaEvaluacion","Respuestas de evaluación",typeof(ThRespuestaEvaluacion)),
  new("ThRutaInduccion","Rutas de inducción",typeof(ThRutaInduccion)),new("ThPasoInduccion","Contenido de inducción",typeof(ThPasoInduccion)),new("ThAsignacionInduccion","Asignaciones de inducción",typeof(ThAsignacionInduccion)),new("ThProgresoInduccion","Avances de inducción",typeof(ThProgresoInduccion)),
  new("ThEleccion","Elecciones",typeof(ThEleccion)),new("ThPostulacion","Postulaciones",typeof(ThPostulacion)),new("ThVoto","Participaciones en elecciones",typeof(ThVoto)),
  new("ThVacante","Vacantes",typeof(ThVacante)),new("ThCandidato","Candidatos",typeof(ThCandidato)),new("ThMovimientoCandidato","Seguimiento de candidatos",typeof(ThMovimientoCandidato)),new("ThImportacion","Importaciones",typeof(ThImportacion)),new("ThParametros","Parámetros de alertas",typeof(ThParametros))];
 /// <summary>Registros que se corrigen en su propia pantalla; aquí el Administrador únicamente los elimina.</summary>
 public static readonly TipoAdministracionTh[] SoloEliminar=[
  new("ThPerfilColaborador","Perfiles ampliados",typeof(ThPerfilColaborador)),new("ThTrayectoriaColaborador","Trayectoria de colaboradores",typeof(ThTrayectoriaColaborador)),
  new("ThSalario","Salarios vigentes",typeof(ThSalario)),new("ThCambioSalario","Historial salarial",typeof(ThCambioSalario)),
  new("ThRequisitoPersonal","Requisitos por cargo y servicio",typeof(ThRequisitoPersonal)),new("ThVerificacionPersonal","Verificaciones de requisitos",typeof(ThVerificacionPersonal)),
  new("ThGestionIntegral","Registros de gestión integral",typeof(ThGestionIntegral)),new("ThSeguimientoIntegral","Actuaciones de gestión integral",typeof(ThSeguimientoIntegral)),new("ThEvidenciaIntegral","Evidencias de gestión integral",typeof(ThEvidenciaIntegral)),
  new("ThGrupoTurno","Grupos de turnos",typeof(ThGrupoTurno)),new("ThServicioTurno","Servicios asignados a grupos de turnos",typeof(ThServicioTurno)),new("ThTipoTurno","Tipos de turno",typeof(ThTipoTurno)),
  new("ThComunicacion","Comunicaciones por correo",typeof(ThComunicacion)),new("ThComunicacionDestino","Destinatarios de comunicaciones",typeof(ThComunicacionDestino)),new("ThCertificadoEnvio","Envíos por correo del certificado",typeof(ThCertificadoEnvio))];
 public static readonly TipoAdministracionTh[] Eliminables=[..Tipos,..SoloEliminar];
 private Type Tipo(string clave)=>Eliminables.SingleOrDefault(t=>t.Clave==clave)?.Entidad??throw new ReglaThException("Tipo de registro no disponible.");
 private static void ExigirEditable(string clave){if(!Tipos.Any(t=>t.Clave==clave))throw new ReglaThException("Este registro se corrige desde su propia pantalla.");}
 private IEntityType Meta(Type t)=>db.Model.FindEntityType(t)??throw new ReglaThException("Registro no disponible.");
 private object Id(Type t,string id){try{return Meta(t).FindPrimaryKey()!.Properties.Single().ClrType==typeof(Guid)?Guid.Parse(id):int.Parse(id,CultureInfo.InvariantCulture);}catch(Exception ex)when(ex is FormatException or OverflowException or ArgumentException){throw new ReglaThException("Identificador inválido.");}}
 private string IdTexto(object x)=>Texto(Meta(x.GetType()).FindPrimaryKey()!.Properties.Single().PropertyInfo!.GetValue(x));
 private IEnumerable<IProperty> Propiedades(object x)=>Meta(x.GetType()).GetProperties();
 private static string Texto(object? valor)=>valor switch{null=>"",DateOnly f=>f.ToString("yyyy-MM-dd"),DateTimeOffset f=>f.ToOffset(TimeSpan.FromHours(-5)).ToString("yyyy-MM-ddTHH:mm:ss"),decimal n=>n.ToString(CultureInfo.InvariantCulture),_=>valor.ToString()??""};
 public static string Etiqueta(string nombre)=>nombre switch{"SabadoLaboral"=>"El sábado es laboral","EmpleadoId"=>"Colaborador","VotanteId"=>"Colaborador votante","UsuarioId"=>"Cuenta del portal","TipoIdentificacionId"=>"Tipo de identificación","NumeroIdentificacion"=>"Número de identificación","Direccion"=>"Dirección","Telefono"=>"Teléfono","Email"=>"Correo electrónico","FechaIngreso"=>"Fecha de ingreso","FechaNacimiento"=>"Fecha de nacimiento","DiasHabiles"=>"Días hábiles","DependenciaId"=>"Dependencia","CargoId"=>"Cargo","SedeId"=>"Sede","CandidatoId"=>"Candidato / postulación","MotivoId"=>"Motivo de ausencia","DocumentoId"=>"Documento de respuesta","SolicitudId"=>"Solicitud asociada",_=>System.Text.RegularExpressions.Regex.Replace(nombre.EndsWith("Id")?nombre[..^2]:nombre,"([a-záéíóúñ])([A-ZÁÉÍÓÚÑ])","$1 $2")};
 private static int OrdenCampo(string nombre){string[] orden=["TipoIdentificacionId","NumeroIdentificacion","Nombres","Apellidos","EmpleadoId","CargoId","DependenciaId","SedeId","Nombre","Titulo","Tipo","MotivoId","FechaNacimiento","FechaIngreso","Inicio","Fin","Reintegro","Email","Telefono","Direccion","Estado","Activo","Activa","UsuarioId"];var posicion=Array.IndexOf(orden,nombre);return posicion<0?100:posicion;}
 private static readonly HashSet<string> Automaticos=["Id","Codigo","Version","FechaRegistro","RegistradoPorId","SubidoPorId","EmitidoPorId","ClaveArchivo","Sha256","Longitud","TipoContenido","FirmaImagen","FirmaTipo","InstitucionJson","RespuestaHash","DatosJson","Confirmada","Filas","DeNomina","ConceptoId"];
 private bool Editable(Type t,IProperty p)=>!p.IsPrimaryKey()&&!p.IsConcurrencyToken&&!Automaticos.Contains(p.Name)&&!(p.Name=="NumeroIdentificacion"&&t==typeof(ThEmpleado))&&!(p.Name=="Numero"&&(t==typeof(ThContrato)||t==typeof(ThCertificado)))&&!(p.Name=="UsuarioId"&&t!=typeof(ThEmpleado));
 private string Codigo(object x)=>x.GetType().GetProperty("Codigo")?.GetValue(x)?.ToString()??(x is ThContrato contrato?contrato.Numero:x is ThCertificado certificado?certificado.Numero:x is ThEmpleado empleado?empleado.NumeroIdentificacion:IdTexto(x));
 private string Nombre(object x)
 {
  if(x is ThEmpleado e)return e.NumeroIdentificacion+" · "+e.NombreCompleto;
  if(x is ThVoto)return "Participación registrada";
  var nombre=string.Join(" · ",new[]{"Nombre","Titulo","Numero","Referencia","Entidad","Texto","Tipo","Comentario","Observacion","NombreArchivo","Asunto","Destinatario","NombreOriginal"}.Select(n=>x.GetType().GetProperty(n)?.GetValue(x)?.ToString()).Where(s=>!string.IsNullOrWhiteSpace(s)).Take(2));
  return nombre.Length==0?Eliminables.FirstOrDefault(t=>t.Entidad==x.GetType())?.Nombre+" #"+IdTexto(x):nombre;
 }
 private Task<List<object>> Consultar(Type t,Dictionary<string,object?>? condiciones=null,string? q=null,int salto=0,int limite=20001)=>(Task<List<object>>)GetType().GetMethod(nameof(ConsultarGenerico),BindingFlags.NonPublic|BindingFlags.Instance)!.MakeGenericMethod(t).Invoke(this,[condiciones,q,salto,limite])!;
 private async Task<List<object>> ConsultarGenerico<T>(Dictionary<string,object?>? condiciones,string? q,int salto,int limite)where T:class
 {
  var consulta=db.Set<T>().AsQueryable();var p=Expression.Parameter(typeof(T),"r");Expression? filtro=null;
  foreach(var c in condiciones??[]){var miembro=Expression.Property(p,c.Key);var igualdad=Expression.Equal(miembro,Expression.Convert(Expression.Constant(c.Value,c.Value?.GetType()??miembro.Type),miembro.Type));filtro=filtro==null?igualdad:Expression.AndAlso(filtro,igualdad);}
  if(filtro!=null)consulta=consulta.Where(Expression.Lambda<Func<T,bool>>(filtro,p));
  foreach(var termino in (q??"").Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(6))
  {
   Expression? contiene=null;foreach(var campo in new[]{"Codigo","Numero","NumeroIdentificacion","Nombres","Apellidos","Nombre","Titulo","Texto","Referencia","Entidad","Tipo","Comentario","Observacion","NombreArchivo","Asunto","Destinatario","NombreOriginal","usuario","Empleado.Nombres","Empleado.Apellidos","Empleado.NumeroIdentificacion","Evaluacion.Titulo","Ruta.Titulo","Vacante.Titulo","Candidato.Nombre","Asignacion.Empleado.Nombres","Asignacion.Empleado.Apellidos","Asignacion.Empleado.NumeroIdentificacion"})
   {
    Expression miembro=p;IEntityType? entidad=Meta(typeof(T));var partes=campo.Split('.');foreach(var parteNombre in partes[..^1]){var navegacion=entidad?.FindNavigation(parteNombre);if(navegacion==null){entidad=null;break;}miembro=Expression.Property(miembro,parteNombre);entidad=navegacion.TargetEntityType;}if(entidad?.FindProperty(partes[^1])?.ClrType!=typeof(string))continue;miembro=Expression.Property(miembro,partes[^1]);var parte=Expression.AndAlso(Expression.NotEqual(miembro,Expression.Constant(null,typeof(string))),Expression.Call(miembro,nameof(string.Contains),Type.EmptyTypes,Expression.Constant(termino)));contiene=contiene==null?parte:Expression.OrElse(contiene,parte);
   }
   if(contiene!=null)consulta=consulta.Where(Expression.Lambda<Func<T,bool>>(contiene,p));
  }
  var clave=Meta(typeof(T)).FindPrimaryKey()!.Properties.First().Name;var orden=Expression.Lambda(Expression.Property(p,clave),p);consulta=consulta.Provider.CreateQuery<T>(Expression.Call(typeof(Queryable),nameof(Queryable.OrderByDescending),[typeof(T),orden.ReturnType],consulta.Expression,Expression.Quote(orden)));
  return (await consulta.Skip(salto).Take(limite).ToListAsync()).Cast<object>().ToList();
 }
 public async Task<object> Buscar(string tipo,string id){var t=Tipo(tipo);var clave=Meta(t).FindPrimaryKey()!.Properties.Single().Name;return (await Consultar(t,new(){[clave]=Id(t,id)},limite:1)).SingleOrDefault()??throw new ReglaThException("Registro no encontrado.");}
 private string Huella(object x)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Propiedades(x).OrderBy(p=>p.Name).ToDictionary(p=>p.Name,p=>p.PropertyInfo!.GetValue(x))))));
 public async Task<ListaAdministracionTh> Lista(string tipo,string? q,int pagina,int tamano=15)
 {
  tamano=15;pagina=Math.Clamp(pagina,1,100000);q=q?.Trim();if(q?.Length>100)throw new ReglaThException("La búsqueda admite hasta 100 caracteres.");var filas=await Consultar(Tipo(tipo),q:q,salto:(pagina-1)*tamano,limite:tamano+1);var etiquetas=await Etiquetas(filas);return new(){Tipo=tipo,Q=q,Pagina=pagina,Mas=filas.Count>tamano,Registros=filas.Take(tamano).Select(x=>new OpcionAdministracionTh(IdTexto(x),etiquetas[x])).ToList()};
 }
 private async Task<Dictionary<object,string>> Etiquetas(List<object> filas)
 {
  static int? Asociado(object x,string nombre)=>x.GetType().GetProperty(nombre)?.GetValue(x) is int id?id:null;
  var empleados=filas.Select(x=>Asociado(x,"EmpleadoId")).OfType<int>().Distinct().ToList();var nombres=await db.ThEmpleados.AsNoTracking().Where(e=>empleados.Contains(e.Id)).ToDictionaryAsync(e=>e.Id,e=>e.NumeroIdentificacion+" · "+e.Nombres+" "+e.Apellidos);
  var evaluaciones=filas.Select(x=>Asociado(x,"EvaluacionId")).OfType<int>().Distinct().ToList();var titulos=await db.ThEvaluaciones.AsNoTracking().Where(e=>evaluaciones.Contains(e.Id)).ToDictionaryAsync(e=>e.Id,e=>e.Titulo);
  var rutas=filas.Select(x=>Asociado(x,"RutaId")).OfType<int>().Distinct().ToList();var rutasTitulos=await db.ThRutas.AsNoTracking().Where(e=>rutas.Contains(e.Id)).ToDictionaryAsync(e=>e.Id,e=>e.Titulo);
  return filas.ToDictionary(x=>x,x=>
  {
   if(x is ThVoto)return Nombre(x);
   var partes=new List<string>{Nombre(x)};
   if(Asociado(x,"EmpleadoId") is int empleado&&nombres.TryGetValue(empleado,out var nombre))partes.Add(nombre);
   if(Asociado(x,"EvaluacionId") is int evaluacion&&titulos.TryGetValue(evaluacion,out var titulo))partes.Add(titulo);
   if(Asociado(x,"RutaId") is int ruta&&rutasTitulos.TryGetValue(ruta,out var tituloRuta))partes.Add(tituloRuta);
   var fecha=x.GetType().GetProperty("Inicio")?.GetValue(x)??x.GetType().GetProperty("FechaPago")?.GetValue(x);if(fecha is DateOnly d)partes.Add(d.ToString("dd/MM/yyyy"));else if(fecha is DateTimeOffset f)partes.Add(RelojTh.Fecha(f));
   return string.Join(" · ",partes);
  });
 }
 private IForeignKey? Relacion(Type t,string campo)=>Meta(t).FindProperty(campo)?.GetContainingForeignKeys().OrderBy(f=>f.Properties.Count).FirstOrDefault();
 private async Task<string> TextoRelacion(object x,IProperty propiedad)
 {
  var fk=Relacion(x.GetType(),propiedad.Name);if(fk==null)return "";var condiciones=fk.PrincipalKey.Properties.Select((p,i)=>new{p.Name,Valor=fk.Properties[i].PropertyInfo!.GetValue(x)}).ToDictionary(p=>p.Name,p=>p.Valor);if(condiciones.Values.Any(v=>v==null))return "Sin vincular";
  var registro=(await Consultar(fk.PrincipalEntityType.ClrType,condiciones,limite:1)).SingleOrDefault();return registro==null?"Sin vincular":NombreRelacionado(registro);
 }
 private string NombreRelacionado(object x)=>x is Sigav.Models.Usuario u?u.usuario+" · "+u.nombre:x is Sigav.Models.TipoIdentificacion i?i.codigo+" · "+i.nombre:Nombre(x)+" · ID "+IdTexto(x);
 public async Task<RegistroAdministracionTh> Ficha(string tipo,string id,bool eliminar=false)
 {
  if(!eliminar)ExigirEditable(tipo);var x=await Buscar(tipo,id);var ficha=new RegistroAdministracionTh{Tipo=tipo,Id=id,Nombre=Nombre(x),Codigo=Codigo(x),Huella=Huella(x),ArchivoActual=(x as ThDocumento)?.NombreOriginal,FirmaActual=x switch{ThCertificado c when c.FirmaImagen!=null=>"data:"+c.FirmaTipo+";base64,"+Convert.ToBase64String(c.FirmaImagen),ThEmpleado e when e.FirmaImagen!=null=>"data:"+e.FirmaTipo+";base64,"+Convert.ToBase64String(e.FirmaImagen),_=>null}};
  foreach(var p in Propiedades(x).Where(p=>Editable(x.GetType(),p)).OrderBy(p=>p.Name=="UsuarioId"?200:OrdenCampo(p.Name)))
  {
   var t=Nullable.GetUnderlyingType(p.ClrType)??p.ClrType;var fk=Relacion(x.GetType(),p.Name);var requerido=!p.IsNullable||p.PropertyInfo!.GetCustomAttribute<RequiredAttribute>()!=null;
   var estadosSolicitud=x is ThSolicitudDocumento&&p.Name=="Estado";
   ficha.Campos.Add(new(p.Name,Etiqueta(p.Name),Texto(p.PropertyInfo!.GetValue(x)),fk!=null?"relacion":t.IsEnum||estadosSolicitud?"select":t==typeof(bool)?"bool":t==typeof(DateOnly)?"date":t==typeof(DateTimeOffset)?"datetime-local":t==typeof(string)?"text":"number",requerido,p.GetMaxLength()??p.PropertyInfo.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength,t.IsEnum?Enum.GetNames(t):estadosSolicitud?["Pendiente","Atendida","Rechazada","Anulada"]:[],fk==null?null:await TextoRelacion(x,p)));
  }
  if(eliminar){var plan=await Plan(x);ficha.Eliminaciones=plan.Registros.GroupBy(NombreTipo).ToDictionary(g=>g.Key,g=>g.Count());ficha.Desvinculaciones=plan.Efectos;ficha.Huella=plan.Huella;ficha.TipoReemplazo=plan.Reemplazo;}
  return ficha;
 }
 public async Task<object> BuscarRelacion(string tipo,string id,string campo,string? q,int pagina,int? tipoIdentificacionId,string? numeroIdentificacion)
 {
  ExigirEditable(tipo);var raiz=await Buscar(tipo,id);var p=Meta(raiz.GetType()).FindProperty(campo);if(p==null||!Editable(raiz.GetType(),p))throw new ReglaThException("Campo no disponible.");var fk=Relacion(raiz.GetType(),campo)??throw new ReglaThException("El campo no es una asociación.");var t=fk.PrincipalEntityType.ClrType;
  if((q??"").Length>100)throw new ReglaThException("La búsqueda admite hasta 100 caracteres.");pagina=Math.Clamp(pagina,1,10000);
  Dictionary<string,object?>? condiciones=null;
  if(t==typeof(Sigav.Models.Usuario))
  {
   if(raiz is ThEmpleado empleado)condiciones=new(){["idTipoIdentificacion"]=tipoIdentificacionId??empleado.TipoIdentificacionId,["numeroIdentificacion"]=(numeroIdentificacion??empleado.NumeroIdentificacion).Trim(),["estado"]=true};
   else if(raiz is ThAsignacionEvaluacion&&campo=="EvaluadorId"){condiciones=new(){["estado"]=true};}
   else throw new ReglaThException("Cuenta no disponible.");
  }
  var tamano=15;var encontrados=await Consultar(t,condiciones,q,(pagina-1)*tamano,tamano+1);
  if(t==typeof(Sigav.Models.Usuario)&&raiz is ThEmpleado empleadoActual){var ids=await db.ThEmpleados.Where(e=>e.Id!=empleadoActual.Id&&e.UsuarioId!=null).Select(e=>e.UsuarioId!.Value).ToListAsync();encontrados=encontrados.Where(u=>!ids.Contains(((Sigav.Models.Usuario)u).idCliente)).ToList();}
  var etiquetas=await Etiquetas(encontrados);
  return new{pagina,hayMas=encontrados.Count>tamano,items=encontrados.Take(tamano).Select(e=>new{ id=Texto(fk.PrincipalKey.Properties[fk.Properties.ToList().FindIndex(p=>p.Name==campo)].PropertyInfo!.GetValue(e)),texto=e is Sigav.Models.Usuario or Sigav.Models.TipoIdentificacion?NombreRelacionado(e):etiquetas[e]+" · ID "+IdTexto(e)})};
 }
 public async Task Guardar(string tipo,string id,string huella,Dictionary<string,string> valores,IFormFile? archivo,IFormFile? firma,string? respuestaInduccion)
 {
  ExigirEditable(tipo);ThDocumento? nuevo=null;ThDocumento? anterior=null;
  try
  {
   await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var x=await Buscar(tipo,id);if(Huella(x)!=huella)throw new ReglaThException("El registro cambió. Recarga antes de guardar.");
   if(x is ThPostulacion postulacion&&valores.TryGetValue("EleccionId",out var eleccionTexto)&&int.TryParse(eleccionTexto,out var nuevaEleccion)&&nuevaEleccion!=postulacion.EleccionId)
   {
    if(await db.ThVotos.AnyAsync(v=>v.CandidatoId==postulacion.Id))throw new ReglaThException("La postulación tiene votos asociados. Administra esos registros antes de trasladarla a otra elección.");
    var anteriorEleccion=postulacion.EleccionId;db.Entry(postulacion).State=EntityState.Detached;
    await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_ThPostulacion_CambiarEleccion @Id={postulacion.Id},@EleccionId={nuevaEleccion}");
    db.Auditoria.Add(new(){Fecha=RelojTh.Ahora,Usuario=contexto.HttpContext?.User.Identity?.Name??nav.UsuarioId.ToString(),Entidad=nameof(ThPostulacion),Operacion="Modified",Registro=id,Antes=JsonSerializer.Serialize(new{EleccionId=anteriorEleccion}),Despues=JsonSerializer.Serialize(new{EleccionId=nuevaEleccion})});x=await Buscar(tipo,id);
   }
   var decisionAnterior=(x as ThAusencia)?.Estado??(x as ThVacacion)?.Estado;
   foreach(var p in Propiedades(x).Where(p=>Editable(x.GetType(),p)))
   {
    if(!valores.TryGetValue(p.Name,out var valor))continue;var t=Nullable.GetUnderlyingType(p.ClrType)??p.ClrType;
    try{object? dato=string.IsNullOrWhiteSpace(valor)&&p.IsNullable?null:t==typeof(string)?valor.Trim():t.IsEnum?Enum.Parse(t,valor):t==typeof(Guid)?Guid.Parse(valor):t==typeof(DateOnly)?DateOnly.ParseExact(valor,"yyyy-MM-dd",CultureInfo.InvariantCulture):t==typeof(DateTimeOffset)?new DateTimeOffset(DateTime.SpecifyKind(DateTime.Parse(valor,CultureInfo.InvariantCulture),DateTimeKind.Unspecified),TimeSpan.FromHours(-5)):Convert.ChangeType(valor,t,CultureInfo.InvariantCulture);p.PropertyInfo!.SetValue(x,dato);}
    catch(Exception ex)when(ex is FormatException or ArgumentException or OverflowException){throw new ReglaThException("Revisa el campo "+Etiqueta(p.Name)+".");}
   }
   if(x is ThPasoInduccion paso){if(respuestaInduccion?.Length>250)throw new ReglaThException("La respuesta admite hasta 250 caracteres.");paso.RespuestaHash=string.IsNullOrWhiteSpace(paso.Pregunta)?null:string.IsNullOrWhiteSpace(respuestaInduccion)?paso.RespuestaHash:RelojTh.Hash(RelojTh.Normalizar(respuestaInduccion));}
   if(firma!=null){var leida=await FirmasUsuario.Leer(firma);if(leida.HasValue)switch(x){case ThCertificado certificado:certificado.FirmaImagen=leida.Value.Imagen;certificado.FirmaTipo=leida.Value.Tipo;break;case ThEmpleado empleado:empleado.FirmaImagen=leida.Value.Imagen;empleado.FirmaTipo=leida.Value.Tipo;break;default:throw new ReglaThException("Este registro no admite firma.");}}
   await Validar(x);if(archivo!=null){if(x is not ThDocumento documento)throw new ReglaThException("Este registro no admite un archivo.");nuevo=await archivos.Guardar(archivo,documento.Titulo,documento.Categoria,nav.UsuarioId,documento.EmpleadoId,documento.CandidatoId);anterior=new(){ClaveArchivo=documento.ClaveArchivo};documento.ClaveArchivo=nuevo.ClaveArchivo;documento.NombreOriginal=nuevo.NombreOriginal;documento.TipoContenido=nuevo.TipoContenido;documento.Sha256=nuevo.Sha256;documento.Longitud=nuevo.Longitud;}
   var decision=(x as ThAusencia)?.Estado??(x as ThVacacion)?.Estado;
   if(decision!=decisionAnterior&&(decision is EstadoNovedad.Aprobada or EstadoNovedad.Anulada))await Sigav.Services.Tickets.SincronizacionGestion.DesdeLaboral(db,(x as ThAusencia)?.Id,(x as ThVacacion)?.Id,decision==EstadoNovedad.Aprobada,nav.UsuarioId);
   AuditarAuxiliares(x,"Modified");await db.SaveChangesAsync();
   if(x is ThPrestamo or ThAbonoPrestamo){var prestamoId=(x as ThPrestamo)?.Id??((ThAbonoPrestamo)x).PrestamoId;await PrestamosNomina.Sincronizar(db,await db.ThPrestamos.Where(p=>p.Id==prestamoId).Select(p=>p.EmpleadoId).SingleAsync(),nav.UsuarioId);}
   await tx.CommitAsync();
  }
  catch{if(nuevo!=null)archivos.Descartar(nuevo);throw;}
  if(anterior!=null)RetirarArchivo(anterior);
 }
 private void RetirarArchivo(ThDocumento documento){try{archivos.Descartar(documento);}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){logger.LogError(ex,"No fue posible retirar el archivo privado del registro eliminado o reemplazado.");}}
 private void AuditarAuxiliares(object x,string operacion)
 {
  if(x is IRegistroTh or Sede or Dependencia or Sigav.Areas.Tickets.Models.TkGestionLaboral)return;
  db.Auditoria.Add(new(){Fecha=RelojTh.Ahora,Usuario=contexto.HttpContext?.User.Identity?.Name??nav.UsuarioId.ToString(),Entidad=x is ThVoto?"Votacion":x.GetType().Name,Operacion=operacion,Registro=x is ThVoto voto?voto.EleccionId.ToString():IdTexto(x),Despues=x is ThVoto?"Participación administrada; contenido del voto omitido.":"Registro administrado por Administrador."});
 }
}

