using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public class AdministracionActivoService(SigavSeguridadContext db,ContextoAf contexto,ActivoFijoService af,ArchivoActivoService archivos,ILogger<AdministracionActivoService> logger)
{
 public static readonly TipoRegistroAf[] Tipos=[new("AfEquipo","Equipos",typeof(AfEquipo)),new("AfCategoria","Categorías",typeof(AfCategoria)),new("AfProveedor","Proveedores",typeof(AfProveedor)),new("AfUbicacion","Ubicaciones",typeof(AfUbicacion)),new("AfComponente","Componentes",typeof(AfComponente)),new("AfPlanMantenimiento","Planes de mantenimiento",typeof(AfPlanMantenimiento)),new("AfMantenimiento","Órdenes de mantenimiento",typeof(AfMantenimiento)),new("AfComprobacion","Comprobaciones técnicas",typeof(AfComprobacion)),new("AfIncidencia","Incidencias",typeof(AfIncidencia)),new("AfMovimiento","Movimientos de equipos",typeof(AfMovimiento)),new("AfSalidaEquipo","Salidas externas",typeof(AfSalidaEquipo)),new("AfLicencia","Licencias",typeof(AfLicencia)),new("AfInstalacion","Instalaciones de software",typeof(AfInstalacion)),new("AfInventario","Inventarios físicos",typeof(AfInventario)),new("AfConteo","Conteos de inventario",typeof(AfConteo)),new("AfBaja","Solicitudes de baja",typeof(AfBaja)),new("AfAdjunto","Documentos",typeof(AfAdjunto)),new("AfImportacion","Lotes de importación",typeof(AfImportacion)),new("AfControlTecnico","Controles técnicos",typeof(AfControlTecnico)),new("AfEventoSeguridad","Eventos de seguridad",typeof(AfEventoSeguridad)),new("AfRepuesto","Repuestos",typeof(AfRepuesto)),new("AfMovimientoRepuesto","Movimientos de repuestos",typeof(AfMovimientoRepuesto)),new("AfContratoServicio","Contratos de servicio",typeof(AfContratoServicio)),new("AfCoberturaContrato","Coberturas contractuales",typeof(AfCoberturaContrato)),new("AfCapacitacionTecnica","Capacitaciones",typeof(AfCapacitacionTecnica))];
 public IEnumerable<TipoRegistroAf> Disponibles=>Tipos.Where(t=>(contexto.EsSistemas||t.Tipo!=typeof(AfLicencia)&&t.Tipo!=typeof(AfInstalacion))&&(contexto.EsBiomedica||t.Tipo!=typeof(AfEventoSeguridad)));
 private Type Tipo(string tipo)=>Disponibles.SingleOrDefault(t=>t.Clave==tipo)?.Tipo??throw new ReglaThException("Tipo de registro no disponible en esta área.");
 private IEntityType Meta(Type t)=>db.Model.FindEntityType(t)!;
 private object Clave(Type t,string id){var tipo=Meta(t).FindPrimaryKey()!.Properties.Single().ClrType;try{return tipo==typeof(Guid)?Guid.Parse(id):int.Parse(id,CultureInfo.InvariantCulture);}catch(FormatException){throw new ReglaThException("Identificador inválido.");}}
 private Task<List<object>> Consulta(Type t,string propiedad,object valor,int salto=0,int limite=20001,string? texto=null)=>(Task<List<object>>)GetType().GetMethod(nameof(ConsultaGenerica),BindingFlags.NonPublic|BindingFlags.Instance)!.MakeGenericMethod(t).Invoke(this,[propiedad,valor,salto,limite,texto])!;
 private async Task<List<object>> ConsultaGenerica<T>(string propiedad,object valor,int salto,int limite,string? texto)where T:class
 {
  var q=db.Set<T>().AsQueryable();var p=Expression.Parameter(typeof(T),"x");
  if(propiedad.Length>0){var miembro=Expression.Property(p,propiedad);var v=Expression.Convert(Expression.Constant(valor),miembro.Type);q=q.Where(Expression.Lambda<Func<T,bool>>(Expression.Equal(miembro,v),p));}
  if(!string.IsNullOrWhiteSpace(texto)){Expression? condicion=null;foreach(var campo in new[]{"Nombre","Codigo","Descripcion","Motivo","Producto","Referencia","Titulo","Actividad"}){if(Meta(typeof(T)).FindProperty(campo)?.ClrType!=typeof(string))continue;var miembro=Expression.Property(p,campo);var contiene=Expression.AndAlso(Expression.NotEqual(miembro,Expression.Constant(null,typeof(string))),Expression.Call(miembro,nameof(string.Contains),Type.EmptyTypes,Expression.Constant(texto)));condicion=condicion==null?contiene:Expression.OrElse(condicion,contiene);}if(condicion!=null)q=q.Where(Expression.Lambda<Func<T,bool>>(condicion,p));}
  var pk=Meta(typeof(T)).FindPrimaryKey()!.Properties.Single().Name;var orden=Expression.Lambda(Expression.Property(p,pk),p);q=(IQueryable<T>)q.Provider.CreateQuery(Expression.Call(typeof(Queryable),nameof(Queryable.OrderByDescending),[typeof(T),orden.ReturnType],q.Expression,Expression.Quote(orden)));
  return (await q.Skip(salto).Take(limite).ToListAsync()).Cast<object>().ToList();
 }
 public async Task<object> Buscar(string tipo,string id){var t=Tipo(tipo);return (await Consulta(t,Meta(t).FindPrimaryKey()!.Properties.Single().Name,Clave(t,id),limite:1)).SingleOrDefault()??throw new ReglaThException("El registro no existe en esta área.");}
 private IEnumerable<PropertyInfo> Escalares(object x)=>Meta(x.GetType()).GetProperties().Select(p=>p.PropertyInfo).OfType<PropertyInfo>();
 public string Huella(object x)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Escalares(x).OrderBy(p=>p.Name).ToDictionary(p=>p.Name,p=>p.GetValue(x))))));
 private static string Texto(object? v)=>v switch{null=>"",DateOnly d=>d.ToString("yyyy-MM-dd"),DateTimeOffset d=>d.ToString("O"),decimal d=>d.ToString(CultureInfo.InvariantCulture),_=>v.ToString()??""};
 private string Nombre(object x)=>string.Join(" · ",new[]{"Codigo","Nombre","Producto","Referencia","Titulo","Actividad","Descripcion","Motivo"}.Select(n=>x.GetType().GetProperty(n)?.GetValue(x)?.ToString()).Where(s=>!string.IsNullOrWhiteSpace(s)).Take(2));
 private static readonly HashSet<string> Protegidos=["Id","Especialidad","Codigo","Version","Estado","EstadoPrevio","Antes","Despues","FechaRegistro","Actualizado","Registrado","Fecha","Inicio","Cierre","Resuelta","FechaRetiro","FechaRetorno","FechaSalida","RetornoPrevisto","Clave","ClaveArchivo","NombreArchivo","TipoArchivo","TipoContenido","Sha256","Tamano","Existencia","CostoPromedio","Cantidad","CostoUnitario","Confirmada","Confirmado","Creada","Caduca","Filas","Errores","Datos","DatosJson","Longitud","Ruta","PropietarioId","Anulado","Retirado","Retirada","Activo","Activa"];
 private bool Editable(PropertyInfo p)=>!Protegidos.Contains(p.Name)&&!p.Name.EndsWith("Id",StringComparison.Ordinal)&&p.CanWrite&&p.PropertyType!=typeof(byte[])&&(p.PropertyType==typeof(string)||p.PropertyType==typeof(decimal)||p.PropertyType==typeof(int)||p.PropertyType==typeof(bool)||p.PropertyType==typeof(DateOnly)||p.PropertyType==typeof(DateOnly?)||p.PropertyType.IsEnum);
 private static string Etiqueta(string nombre)=>System.Text.RegularExpressions.Regex.Replace(nombre,"([a-záéíóúñ])([A-ZÁÉÍÓÚÑ])","$1 $2");
 public async Task<ListaAdministracionAf> Lista(string tipo,string? q,int pagina){var t=Tipo(tipo);pagina=Math.Clamp(pagina,1,100000);var filas=await Consulta(t,"",0,(pagina-1)*15,16,q);return new(){Tipo=tipo,Q=q,Pagina=pagina,Mas=filas.Count>15,Filas=filas.Take(15).Select(x=>new FilaAdministracionAf(Texto(Meta(t).FindPrimaryKey()!.Properties.Single().PropertyInfo!.GetValue(x)),Nombre(x),Estado(x))).ToList()};}
 private static string? PropiedadEstado(object x)=>new[]{"Activo","Activa","Anulado","Retirado","Retirada"}.FirstOrDefault(n=>x.GetType().GetProperty(n)?.PropertyType==typeof(bool));
 private static bool Inactivo(object x){var n=PropiedadEstado(x);return n!=null&&((bool)x.GetType().GetProperty(n)!.GetValue(x)! !=(n is "Activo" or "Activa"));}
 private static string Estado(object x)=>PropiedadEstado(x)!=null?(Inactivo(x)?"Inactivo / anulado":"Activo"):x.GetType().GetProperty("Estado")?.GetValue(x)?.ToString()??"Registrado";
 public async Task<RegistroAdministracionAf> Ficha(string tipo,string id,bool relaciones=false)
 {
  var x=await Buscar(tipo,id);var ficha=new RegistroAdministracionAf{Tipo=tipo,Id=id,Nombre=Nombre(x),Huella=Huella(x),PropiedadEstado=PropiedadEstado(x),Desactivado=Inactivo(x)};
  ficha.Campos=Escalares(x).Where(Editable).Select(p=>new CampoAdministracionAf(p.Name,Etiqueta(p.Name),Texto(p.GetValue(x)),p.PropertyType.IsEnum?"select":p.PropertyType==typeof(bool)?"bool":p.PropertyType==typeof(string)?"text":(Nullable.GetUnderlyingType(p.PropertyType)??p.PropertyType)==typeof(DateOnly)?"date":"number",p.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength,p.GetCustomAttribute<RequiredAttribute>()!=null,p.PropertyType.IsEnum?Enum.GetNames(p.PropertyType):[])).ToList();
  if(relaciones){var grafo=await Grafo(x);ficha.Relacionados=grafo.GroupBy(e=>Tipos.First(t=>t.Tipo==e.GetType()).Nombre).ToDictionary(g=>g.Key,g=>g.Count());ficha.Huella=HuellaGrafo(grafo);}
  return ficha;
 }
 private string HuellaGrafo(List<object> grafo)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|",grafo.Select(x=>x.GetType().Name+":"+Huella(x)).Order()))));
 private async Task<List<object>> Grafo(object raiz)
 {
  List<object> encontrados=[];HashSet<string> vistos=[];
  async Task Visitar(object x){var t=x.GetType();var meta=Meta(t);var id=meta.FindPrimaryKey()!.Properties.Single().PropertyInfo!.GetValue(x)!;if(!vistos.Add(t.Name+":"+id))return;if(vistos.Count>20000)throw new ReglaThException("La eliminación supera 20000 registros. Reduce los registros relacionados antes de continuar.");foreach(var fk in meta.GetReferencingForeignKeys().Where(f=>Tipos.Any(a=>a.Tipo==f.DeclaringEntityType.ClrType))){if(fk.Properties.Count!=1)throw new ReglaThException("Relación no admitida.");foreach(var hijo in await Consulta(fk.DeclaringEntityType.ClrType,fk.Properties.Single().Name,id))await Visitar(hijo);}encontrados.Add(x);}
  await Visitar(raiz);return encontrados;
 }
 public async Task Guardar(string tipo,string id,string huella,Dictionary<string,string> valores)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var x=await Buscar(tipo,id);if(Huella(x)!=huella)throw new ReglaThException("El registro cambió. Recarga antes de editar.");
  foreach(var p in Escalares(x).Where(Editable)){if(!valores.TryGetValue(p.Name,out var v))continue;var t=Nullable.GetUnderlyingType(p.PropertyType)??p.PropertyType;try{object? valor=t==typeof(string)?(string.IsNullOrWhiteSpace(v)&&p.GetCustomAttribute<RequiredAttribute>()==null?null:v.Trim()):string.IsNullOrWhiteSpace(v)&&Nullable.GetUnderlyingType(p.PropertyType)!=null?null:t.IsEnum?Enum.Parse(t,v):t==typeof(DateOnly)?DateOnly.ParseExact(v,"yyyy-MM-dd",CultureInfo.InvariantCulture):Convert.ChangeType(v,t,CultureInfo.InvariantCulture);p.SetValue(x,valor);}catch(Exception ex)when(ex is FormatException or ArgumentException or OverflowException){throw new ReglaThException("Revisa el campo "+Etiqueta(p.Name)+".");}}
  ActivoFijoService.Validar(x);await ValidarNegocio(x);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 private async Task ValidarNegocio(object x)
 {
  if(x is AfEquipo e){ActivoFijoService.ValidarDatos(ActivoFijoService.Entrada(e));if(e.SoporteVital)e.Criticidad=CriticidadEquipo.Alta;await af.RevalidarDisponibilidad(e);}
  if(x is AfPlanMantenimiento p&&(p.FrecuenciaMeses is <1 or >60||p.ProximaFecha.Year<1900||p.ProximaFecha.Year>2100))throw new ReglaThException("Revisa la frecuencia y la fecha del plan.");
  if(x is AfRepuesto r&&(r.Minimo<0||decimal.Round(r.Minimo,2)!=r.Minimo))throw new ReglaThException("El mínimo debe ser positivo con hasta dos decimales.");
  if(x is AfContratoServicio c&&(c.Fin<c.Inicio||c.Valor<0))throw new ReglaThException("Revisa fechas y valor del contrato.");
  if(x is AfControlTecnico control)
  {
   if(control.ProximaFecha<=control.Fecha||control.ProximaFecha?.Year>2100)throw new ReglaThException("La próxima fecha del control debe ser posterior al control y anterior al año 2101.");
   var equipo=await db.AfEquipos.SingleAsync(e=>e.Id==control.EquipoId);
   if(control.Tipo==TipoControlAf.Calibracion&&(string.IsNullOrWhiteSpace(control.Laboratorio)||string.IsNullOrWhiteSpace(control.Certificado)||equipo.RequiereCalibracion&&control.ProximaFecha==null))throw new ReglaThException("La calibración requiere laboratorio, certificado y próxima vigencia cuando corresponde.");
   if(!control.Anulado&&control.Resultado==ResultadoControlAf.NoConforme&&equipo.Estado is not EstadoEquipo.Baja and not EstadoEquipo.EnMantenimiento)equipo.Estado=EstadoEquipo.FueraServicio;
  }
  if(x is AfEventoSeguridad evento&&evento.Inmoviliza&&evento.Estado!=EstadoEventoAf.Cerrado){var equipo=await db.AfEquipos.SingleAsync(e=>e.Id==evento.EquipoId);if(equipo.Estado is not EstadoEquipo.Baja and not EstadoEquipo.EnMantenimiento)equipo.Estado=EstadoEquipo.FueraServicio;}
  if(x is AfBaja baja&&baja.ValorRecuperacion<0)throw new ReglaThException("El valor de recuperación no puede ser negativo.");
  foreach(var propiedad in Escalares(x).Where(p=>p.PropertyType==typeof(decimal))){var valor=(decimal)propiedad.GetValue(x)!;if(valor<0||valor>999999999999m||decimal.Round(valor,2)!=valor)throw new ReglaThException("Revisa los valores monetarios o cantidades: deben ser positivos con máximo dos decimales.");}
  if(x is AfLicencia l&&(l.Cupos<0||l.Vence<l.Inicio||l.Cupos>0&&await db.AfInstalaciones.CountAsync(i=>i.LicenciaId==l.Id&&!i.Retirada)>l.Cupos))throw new ReglaThException("Los cupos no pueden ser menores al uso y la vigencia debe ser válida.");
  if(x is AfMantenimiento o&&o.Costo<(await db.AfMovimientosRepuesto.Where(m=>m.OrdenId==o.Id&&m.Tipo==TipoMovimientoRepuestoAf.Salida).SumAsync(m=>(decimal?)(m.Cantidad*m.CostoUnitario))??0))throw new ReglaThException("El costo no puede ser menor al consumo de repuestos.");
 }
 public async Task EstadoRegistro(string tipo,string id,string huella,bool desactivar)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var x=await Buscar(tipo,id);if(Huella(x)!=huella)throw new ReglaThException("El registro cambió. Recarga la página.");if(x is AfEquipo e){await af.SinSalidaExterna(e.Id);if(await db.AfMantenimientos.AnyAsync(o=>o.EquipoId==e.Id&&o.Estado==EstadoMantenimientoAf.EnCurso))throw new ReglaThException("Cierra o cancela la intervención antes de desactivar el equipo.");e.Estado=EstadoEquipo.FueraServicio;}var nombre=PropiedadEstado(x)??throw new ReglaThException("Usa el flujo de cierre o cancelación correspondiente a este registro.");
  if(x is AfInstalacion or AfControlTecnico or AfAdjunto or AfComponente)throw new ReglaThException("Usa el flujo de anulación o retiro del módulo para conservar su motivo.");
  x.GetType().GetProperty(nombre)!.SetValue(x,nombre is "Activo" or "Activa"?!desactivar:desactivar);await ValidarNegocio(x);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task Eliminar(string tipo,string id,string huella,string confirmacion)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var raiz=await Buscar(tipo,id);var grafo=await Grafo(raiz);
  if(confirmacion!="ELIMINAR")throw new ReglaThException("Escribe ELIMINAR para confirmar.");if(HuellaGrafo(grafo)!=huella)throw new ReglaThException("Los registros relacionados cambiaron. Revisa nuevamente la eliminación.");
  var eliminados=grafo.OfType<AfMovimientoRepuesto>().ToList();foreach(var grupo in eliminados.GroupBy(m=>m.RepuestoId)){if(grafo.OfType<AfRepuesto>().Any(r=>r.Id==grupo.Key))continue;var r=await db.AfRepuestos.SingleAsync(r=>r.Id==grupo.Key);var ledger=await db.AfMovimientosRepuesto.Where(m=>m.RepuestoId==r.Id).OrderBy(m=>m.Id).ToListAsync();decimal cantidad=0,costo=0;foreach(var m in ledger.Where(m=>!eliminados.Any(e=>e.Id==m.Id))){if(m.Tipo==TipoMovimientoRepuestoAf.Entrada){costo=cantidad+m.Cantidad==0?0:decimal.Round((cantidad*costo+m.Cantidad*m.CostoUnitario)/(cantidad+m.Cantidad),2);cantidad+=m.Cantidad;}else{cantidad-=m.Cantidad;if(cantidad<0)throw new ReglaThException("La eliminación dejaría salidas de repuestos sin existencias de respaldo. Elimina o corrige primero esos consumos.");}}r.Existencia=cantidad;r.CostoPromedio=costo;}
  var equipos=grafo.OfType<AfMantenimiento>().Select(o=>o.EquipoId).Concat(grafo.OfType<AfSalidaEquipo>().Select(s=>s.EquipoId)).Distinct().Where(e=>!grafo.OfType<AfEquipo>().Any(x=>x.Id==e)).ToList();
  foreach(var x in grafo)db.Remove(x);await db.SaveChangesAsync();foreach(var idEquipo in equipos){var e=await db.AfEquipos.SingleAsync(e=>e.Id==idEquipo);e.Estado=await db.AfMantenimientos.AnyAsync(o=>o.EquipoId==e.Id&&o.Estado==EstadoMantenimientoAf.EnCurso)?EstadoEquipo.EnMantenimiento:EstadoEquipo.FueraServicio;}await db.SaveChangesAsync();await tx.CommitAsync();
  var documentos=grafo.OfType<AfAdjunto>().Concat(grafo.OfType<AfContratoServicio>().Where(c=>c.ClaveArchivo!=null).Select(c=>new AfAdjunto{Clave=c.ClaveArchivo!}));
  foreach(var documento in documentos)try{archivos.Descartar(documento);}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){logger.LogError(ex,"No fue posible retirar el archivo privado de un registro eliminado.");}
 }
}
