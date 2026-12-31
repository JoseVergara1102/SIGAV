using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;

public record ResultadoGeneracionUsuario(int ColaboradorId,string Colaborador,string Estado,string Mensaje,int? UsuarioId=null,string? Usuario=null);
public class GeneracionUsuariosService(SigavSeguridadContext db,Sigav.Services.NavegacionService nav)
{
 public const int MaximoLote=10;
 public async Task Verificar(bool masivo=false)
 {
  if(!await nav.PuedeAsync("th.empleados",AccionPermiso.Crear)||!await nav.PuedeAsync("th.empleados",AccionPermiso.Editar))throw new ReglaThException("La generación requiere permisos de crear y editar colaboradores.");
  await Habilitada(masivo);
 }
 private async Task Habilitada(bool masivo)
 {
  var p=await db.ParametrosSistema.AsNoTracking().SingleAsync();
  if(!p.GenerarUsuariosColaboradores||masivo&&!p.GenerarUsuariosMasivo)throw new ReglaThException("La generación de usuarios está deshabilitada en Configuración / Parámetros generales.");
 }
 /// <summary>Crea y asocia la cuenta. Sin usuario indicado se propone uno libre; sin rol indicado se usa "Usuario". La clave inicial es la identificación y debe cambiarse al ingresar.</summary>
 public async Task<ResultadoGeneracionUsuario> Generar(int id,string? version=null,int? rolId=null,string? usuario=null,NombresUsuario? nombres=null)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var e=await Ficha(id,version);nombres??=await NombresUsuario.Preparar(db);var completo=nombres.NombreCompleto(e.Nombres,e.Apellidos);
  if(e.UsuarioId.HasValue)return new(id,completo,"Omitido","El colaborador ya tiene una cuenta asociada.",e.UsuarioId);
  var documento=e.NumeroIdentificacion.Trim();
  if(documento.Length is <3 or >30||!System.Text.RegularExpressions.Regex.IsMatch(documento,@"^[A-Za-z0-9-]+$"))return new(id,completo,"Conflicto","Revisa la identificación del colaborador.");
  if(!e.TipoIdentificacion.estado)return new(id,completo,"Conflicto","El tipo de identificación está inactivo.");
  var rol=rolId.HasValue?await db.Roles.SingleOrDefaultAsync(r=>r.idRol==rolId&&r.estado):await db.Roles.SingleOrDefaultAsync(r=>r.nombre=="Usuario"&&r.estado);
  if(rol==null)throw new ReglaThException(rolId.HasValue?"Selecciona un rol activo y válido.":"Debe existir un rol Usuario activo antes de generar cuentas.");
  if(await Sigav.Security.RolUnico.Ocupado(db,rol.idRol) is {} unico)throw new ReglaThException(unico);
  if(rol.nombre=="Administrador")throw new ReglaThException("El rol Administrador no se asigna desde la generación de cuentas.");
  var existente=await db.Usuarios.AsNoTracking().Where(u=>u.idTipoIdentificacion==e.TipoIdentificacionId&&u.numeroIdentificacion==documento).Select(u=>u.usuario).FirstOrDefaultAsync();
  if(existente!=null)return new(id,completo,"Conflicto",$"Ya existe la cuenta {existente} con esta identificación. Vincúlala al colaborador; no se creó otra.");
  usuario=usuario?.Trim().ToUpperInvariant();
  if(!string.IsNullOrEmpty(usuario)&&!System.Text.RegularExpressions.Regex.IsMatch(usuario,@"^[A-Z0-9_.-]{2,50}$"))return new(id,completo,"Conflicto","El usuario debe tener entre 2 y 50 caracteres: letras, números, punto, guion o guion bajo.");
  var ocupado=!string.IsNullOrEmpty(usuario)&&await db.Usuarios.AnyAsync(u=>u.usuario==usuario);
  // Un nombre escrito a mano que ya existe se informa; una propuesta que se ocupó entretanto se reemplaza por la siguiente libre.
  if(ocupado&&!nombres.Candidatos(e.Nombres,e.Apellidos).Contains(usuario!))return new(id,completo,"Conflicto",$"El usuario {usuario} ya existe. Escribe uno diferente.");
  if(ocupado||string.IsNullOrEmpty(usuario))usuario=nombres.Proponer(e.Nombres,e.Apellidos,await Ocupados());
  if(usuario==null)return new(id,completo,"Conflicto","La ficha no tiene nombres y apellidos suficientes para proponer el usuario.");
  var u=new Usuario{usuario=usuario,numeroIdentificacion=documento,nombre=completo[..Math.Min(completo.Length,100)],idTipoIdentificacion=e.TipoIdentificacionId,idRol=rol.idRol,estado=e.Activo,DebeCambiarClave=true,pass=BCrypt.Net.BCrypt.HashPassword(documento),fechaRegistro=RelojTh.Ahora,FirmaImagen=null,FirmaTipo=null};
  db.Usuarios.Add(u);e.Usuario=u;
  await db.SaveChangesAsync();await tx.CommitAsync();
  return new(id,completo,"Creado",$"Usuario {usuario} con rol {rol.nombre}. "+(e.Activo?"La contraseña inicial es su identificación y debe cambiarla al ingresar.":"Quedó inhabilitado porque el colaborador está inactivo."),u.idCliente,usuario);
 }
 /// <summary>Acción individual de la ficha: si la persona ya tiene una cuenta con su identificación la vincula; si no, la crea.</summary>
 public async Task<ResultadoGeneracionUsuario> GenerarOVincular(int id,string version)
 {
  var existe=await db.ThEmpleados.AsNoTracking().AnyAsync(e=>e.Id==id&&e.UsuarioId==null&&db.Usuarios.Any(u=>u.idTipoIdentificacion==e.TipoIdentificacionId&&u.numeroIdentificacion==e.NumeroIdentificacion.Trim()));
  return existe?await Vincular(id,version):await Generar(id,version);
 }
 /// <summary>Usuario que ya existe con la identificación de cada colaborador sin cuenta, por ficha.</summary>
 public async Task<Dictionary<int,string>> CuentasPorVincular(IEnumerable<Sigav.Areas.TalentoHumano.Models.ThEmpleado> fichas)
 {
  var pendientes=fichas.Where(e=>e.UsuarioId==null).ToList();var documentos=pendientes.Select(e=>e.NumeroIdentificacion.Trim()).ToList();if(documentos.Count==0)return [];
  var cuentas=(await db.Usuarios.AsNoTracking().Where(u=>documentos.Contains(u.numeroIdentificacion)).Select(u=>new{u.idTipoIdentificacion,u.numeroIdentificacion,u.usuario}).ToListAsync()).ToDictionary(u=>(u.idTipoIdentificacion,u.numeroIdentificacion.Trim()),u=>u.usuario);
  return pendientes.Where(e=>cuentas.ContainsKey((e.TipoIdentificacionId,e.NumeroIdentificacion.Trim()))).ToDictionary(e=>e.Id,e=>cuentas[(e.TipoIdentificacionId,e.NumeroIdentificacion.Trim())]);
 }
 /// <summary>Asocia la ficha con la cuenta que ya existe para la misma identificación. No cambia usuario, rol ni contraseña.</summary>
 public async Task<ResultadoGeneracionUsuario> Vincular(int id,string? version)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var e=await Ficha(id,version);if(e.UsuarioId.HasValue)return new(id,e.NombreCompleto,"Omitido","El colaborador ya tiene una cuenta asociada.",e.UsuarioId);
  var documento=e.NumeroIdentificacion.Trim();var u=await db.Usuarios.SingleOrDefaultAsync(u=>u.idTipoIdentificacion==e.TipoIdentificacionId&&u.numeroIdentificacion==documento);
  if(u==null)return new(id,e.NombreCompleto,"Conflicto","No hay una cuenta con esta identificación.");
  if(await db.ThEmpleados.AnyAsync(x=>x.UsuarioId==u.idCliente))return new(id,e.NombreCompleto,"Conflicto",$"La cuenta {u.usuario} pertenece a otra ficha.");
  e.UsuarioId=u.idCliente;await db.SaveChangesAsync();await tx.CommitAsync();
  return new(id,e.NombreCompleto,"Vinculado",$"Cuenta {u.usuario} vinculada. Conserva su rol y su contraseña.",u.idCliente,u.usuario);
 }
 private async Task<Sigav.Areas.TalentoHumano.Models.ThEmpleado> Ficha(int id,string? version)
 {
  var e=await db.ThEmpleados.Include(e=>e.TipoIdentificacion).SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("Colaborador no encontrado.");
  if(version!=null&&e.UsuarioId==null&&version!=Convert.ToBase64String(e.Version))throw new ReglaThException("La ficha cambió. Recarga antes de generar su cuenta.");
  return e;
 }
 private async Task<HashSet<string>> Ocupados()=>new(await db.Usuarios.AsNoTracking().Select(u=>u.usuario).ToListAsync(),StringComparer.OrdinalIgnoreCase);
 /// <summary>Colaboradores sin cuenta con su usuario propuesto. Las propuestas son distintas entre sí y de las cuentas existentes.</summary>
 public async Task<List<ColaboradorSinCuenta>> Pendientes()
 {
  var nombres=await NombresUsuario.Preparar(db);var ocupados=await Ocupados();
  var cuentas=(await db.Usuarios.AsNoTracking().Select(u=>new{u.idTipoIdentificacion,u.numeroIdentificacion,u.usuario}).ToListAsync()).ToDictionary(u=>(u.idTipoIdentificacion,u.numeroIdentificacion.Trim()),u=>u.usuario);
  var fichas=await db.ThEmpleados.AsNoTracking().Where(e=>e.UsuarioId==null).OrderByDescending(e=>e.Activo).ThenBy(e=>e.Id).Select(e=>new{e.Id,e.Version,e.Nombres,e.Apellidos,e.TipoIdentificacionId,e.NumeroIdentificacion,e.Activo,Cargo=e.Cargo!.Nombre,Dependencia=e.Dependencia!.Nombre}).ToListAsync();
  var filas=new List<ColaboradorSinCuenta>();
  foreach(var e in fichas)
  {
   var cuenta=cuentas.GetValueOrDefault((e.TipoIdentificacionId,e.NumeroIdentificacion.Trim()));
   var propuesta=cuenta==null?nombres.Proponer(e.Nombres,e.Apellidos,ocupados):null;if(propuesta!=null)ocupados.Add(propuesta);
   filas.Add(new(e.Id,Convert.ToBase64String(e.Version),nombres.NombreCompleto(e.Nombres,e.Apellidos),e.NumeroIdentificacion,e.Cargo,e.Dependencia,e.Activo,propuesta,nombres.Invertido(e.Nombres,e.Apellidos),cuenta));
  }
  return filas.OrderBy(f=>f.Nombre,StringComparer.Create(new System.Globalization.CultureInfo("es-CO"),true)).ToList();
 }
 public async Task<List<ResultadoGeneracionUsuario>> Crear(List<CuentaNueva> cuentas)
 {
  if(cuentas.Count is 0 or >MaximoLote||cuentas.Select(c=>c.Id).Distinct().Count()!=cuentas.Count)throw new ReglaThException($"Envía entre 1 y {MaximoLote} colaboradores diferentes por grupo.");
  await Habilitada(cuentas.Count>1);var nombres=await NombresUsuario.Preparar(db);var resultado=new List<ResultadoGeneracionUsuario>();
  foreach(var c in cuentas)resultado.Add(await Controlar(c.Id,()=>string.IsNullOrWhiteSpace(c.Version)?throw new ReglaThException("Recarga la lista antes de crear la cuenta."):c.Vincular?Vincular(c.Id,c.Version):Generar(c.Id,c.Version,c.RolId,c.Usuario,nombres)));
  return resultado;
 }
 private async Task<ResultadoGeneracionUsuario> Controlar(int id,Func<Task<ResultadoGeneracionUsuario>> accion)
 {
  try{return await accion();}
  catch(Exception ex)when(ex is ReglaThException||ErroresDatos.EsError(ex)){return new(id,"Colaborador "+id,"Error",ex is ReglaThException?ex.Message:"No se pudo generar esta cuenta. Reintenta al finalizar; las otras cuentas se conservaron.");}
  finally{db.ChangeTracker.Clear();}
 }
 public async Task<List<ResultadoGeneracionUsuario>> Lote(int ultimo,int hasta)
 {
  await Verificar(true);if(ultimo<0||hasta<1||ultimo>hasta)throw new ReglaThException("El intervalo del lote no es válido.");
  var ids=await db.ThEmpleados.AsNoTracking().Where(e=>e.UsuarioId==null&&e.Id>ultimo&&e.Id<=hasta).OrderBy(e=>e.Id).Select(e=>e.Id).Take(MaximoLote).ToListAsync();
  var nombres=await NombresUsuario.Preparar(db);var resultado=new List<ResultadoGeneracionUsuario>();
  foreach(var id in ids)resultado.Add(await Controlar(id,()=>Generar(id,nombres:nombres)));
  return resultado;
 }
}
