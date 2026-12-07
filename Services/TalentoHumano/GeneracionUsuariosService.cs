using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;

public record ResultadoGeneracionUsuario(int ColaboradorId,string Colaborador,string Estado,string Mensaje,int? UsuarioId=null);
public class GeneracionUsuariosService(SigavSeguridadContext db,Sigav.Services.NavegacionService nav)
{
 public async Task Verificar(bool masivo=false)
 {
  if(!await nav.PuedeAsync("th.empleados",AccionPermiso.Crear)||!await nav.PuedeAsync("th.empleados",AccionPermiso.Editar))throw new ReglaThException("La generación requiere permisos de crear y editar colaboradores.");
  var p=await db.ParametrosSistema.AsNoTracking().SingleAsync();
  if(!p.GenerarUsuariosColaboradores||masivo&&!p.GenerarUsuariosMasivo)throw new ReglaThException("La generación de usuarios está deshabilitada en Configuración / Parámetros generales.");
 }
 public async Task<ResultadoGeneracionUsuario> Generar(int id,string? version=null)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var e=await db.ThEmpleados.Include(e=>e.TipoIdentificacion).SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("Colaborador no encontrado.");
  if(e.UsuarioId.HasValue)return new(id,e.NombreCompleto,"Omitido","El colaborador ya tiene una cuenta asociada.",e.UsuarioId);
  if(version!=null&&version!=Convert.ToBase64String(e.Version))throw new ReglaThException("La ficha cambió. Recarga antes de generar su cuenta.");
  var documento=e.NumeroIdentificacion.Trim();
  if(documento.Length is <1 or >30||!System.Text.RegularExpressions.Regex.IsMatch(documento,@"^[A-Za-z0-9-]+$"))return new(id,e.NombreCompleto,"Conflicto","Revisa la identificación del colaborador.");
  if(!e.TipoIdentificacion.estado)return new(id,e.NombreCompleto,"Conflicto","El tipo de identificación está inactivo.");
  var rol=await db.Roles.SingleOrDefaultAsync(r=>r.nombre=="Usuario"&&r.estado)??throw new ReglaThException("Debe existir un rol Usuario activo antes de generar cuentas.");
  if(await db.Usuarios.AnyAsync(u=>u.usuario==documento||u.idTipoIdentificacion==e.TipoIdentificacionId&&u.numeroIdentificacion==documento))return new(id,e.NombreCompleto,"Conflicto","Ya existe una cuenta con ese usuario o identificación. Revísala y vincúlala manualmente; no se sobrescribió.");
  var nombre=e.NombreCompleto.Trim();
  var u=new Usuario{usuario=documento,numeroIdentificacion=documento,nombre=nombre[..Math.Min(nombre.Length,100)],idTipoIdentificacion=e.TipoIdentificacionId,idRol=rol.idRol,estado=e.Activo,DebeCambiarClave=true,pass=BCrypt.Net.BCrypt.HashPassword(documento),fechaRegistro=RelojTh.Ahora,FirmaImagen=null,FirmaTipo=null};
  db.Usuarios.Add(u);e.Usuario=u;
  await db.SaveChangesAsync();await tx.CommitAsync();
  return new(id,e.NombreCompleto,"Creado",e.Activo?"Cuenta creada y asociada. Debe cambiar la contraseña al ingresar.":"Cuenta creada y asociada, inhabilitada porque el colaborador está inactivo.",u.idCliente);
 }
 public async Task<List<ResultadoGeneracionUsuario>> Lote(int ultimo,int hasta)
 {
  await Verificar(true);if(ultimo<0||hasta<1||ultimo>hasta)throw new ReglaThException("El intervalo del lote no es válido.");
  var ids=await db.ThEmpleados.AsNoTracking().Where(e=>e.UsuarioId==null&&e.Id>ultimo&&e.Id<=hasta).OrderBy(e=>e.Id).Select(e=>e.Id).Take(10).ToListAsync();
  var resultado=new List<ResultadoGeneracionUsuario>();
  foreach(var id in ids){try{resultado.Add(await Generar(id));}catch(Exception ex)when(ex is ReglaThException||ErroresDatos.EsError(ex)){resultado.Add(new(id,"Colaborador "+id,"Error",ex is ReglaThException?ex.Message:"No se pudo generar esta cuenta. Reintenta al finalizar; las otras cuentas se conservaron."));}finally{db.ChangeTracker.Clear();}}
  return resultado;
 }
}
