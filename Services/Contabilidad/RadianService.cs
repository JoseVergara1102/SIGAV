using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;

namespace Sigav.Services.Contabilidad;

/// <summary>Une el buzón con los procedimientos. Las reglas y el registro están en la base; aquí solo se lee, se abre y se entrega.</summary>
public class RadianService(ContabilidadService s,IBuzonRadian buzon,IDataProtectionProvider proteccion,ILogger<RadianService> logger)
{
 private readonly IDataProtector protector=proteccion.CreateProtector("SigavCCV.Radian.Clave.v1");
 public Task Guardar(string? version,string? clave,bool activo,string? servidor,int puerto,string? seguridad,string? usuario,string? carpeta,DateOnly leerDesde,int minutos)=>
  s.RadianBuzon("Guardar",version:version,datos:new{Activo=activo,Servidor=servidor,Puerto=puerto,Seguridad=seguridad,Usuario=usuario,Carpeta=carpeta,LeerDesde=leerDesde.ToString("yyyy-MM-dd"),Minutos=minutos,ClaveProtegida=string.IsNullOrEmpty(clave)?null:protector.Protect(clave)});
 private string Clave(DataRow r){try{return protector.Unprotect(r.S("ClaveProtegida"));}catch(CryptographicException){throw new ReglaContabilidadException("No se pudo abrir la contraseña guardada del buzón. Escríbela de nuevo en la configuración.");}}
 private static CuentaBuzon Cuenta(DataRow r)=>new(r.S("Servidor"),r.I("Puerto"),r.S("Seguridad"),r.S("Usuario"),r.S("Carpeta"),DateOnly.FromDateTime(Convert.ToDateTime(r["LeerDesde"])),r["UidValidity"] as long?,r["UltimoUid"] as long?);
 public async Task Probar(CancellationToken ct){var r=(await s.RadianBuzon("Probar")).Tables[0].Rows[0];await buzon.Probar(Cuenta(r),Clave(r),ct);}
 /// <summary>Devuelve null cuando no toca leer. Se avanza correo por correo: si algo falla, la siguiente lectura sigue desde ahí.</summary>
 public async Task<string?> Leer(bool automatico,CancellationToken ct)
 {
  var t=(await s.RadianBuzon("Tomar",automatico)).Tables[0];if(t.Rows.Count==0)return automatico?null:throw new ReglaContabilidadException("El buzón se está leyendo en este momento. Espera un momento y actualiza la página.");
  var r=t.Rows[0];var turno=(Guid)r["Turno"];var cuenta=Cuenta(r);int nuevas=0,errores=0;
  try
  {
   var l=await buzon.Leer(cuenta,Clave(r),automatico?TimeSpan.FromMinutes(4):TimeSpan.FromSeconds(45),async c=>
   {
    if(c.Archivos!=null)
    {
     var x=(await s.RadianRecibir(turno,automatico,new{Origen="Correo",Cuenta=cuenta.Usuario,cuenta.Carpeta,c.UidValidity,c.Uid,c.MessageId,c.Remitente,c.Asunto,c.Fecha,c.Aviso,c.Archivos})).Tables[0].Rows[0];
     nuevas+=x.I("Nuevas");if(x.S("Estado")=="Error")errores++;
    }
    await s.RadianBuzon("Avanzar",automatico,turno,datos:new{c.UidValidity,c.Uid});
   },ct);
   var texto=$"{l.Revisados} correo(s) revisados, {nuevas} documento(s) nuevos"+(errores>0?$", {errores} correo(s) con error":"")+(l.Faltan>0?$". Faltan {l.Faltan} por leer":"")+".";
   await s.RadianBuzon("Soltar",automatico,turno,datos:new{Resultado=texto,Faltan=l.Faltan>0});return texto;
  }
  catch(Exception ex)
  {
   var texto=ex is OperationCanceledException?"La lectura se interrumpió. Continuará desde el último correo leído.":ex is ReglaContabilidadException?ex.Message:"No fue posible completar la lectura del buzón. Continuará desde el último correo leído.";
   if(ex is not(ReglaContabilidadException or OperationCanceledException))logger.LogError(ex,"Falló la lectura del buzón de facturas.");
   try{await s.RadianBuzon("Soltar",automatico,turno,datos:new{Error=texto.Length>500?texto[..500]:texto,Tecnico=ex.GetType().Name+": "+ex.Message});}
   // Si la configuración cambió, el turno ya no existe y no hay nada que soltar.
   catch(Exception otra)when(otra is ReglaContabilidadException||ErroresDatos.EsError(otra)){logger.LogWarning(otra,"No se pudo cerrar la lectura del buzón de facturas.");}
   if(ex is ReglaContabilidadException or OperationCanceledException)throw;throw new ReglaContabilidadException(texto);
  }
 }
 public async Task<DataRow> Cargar(IEnumerable<(string Nombre,byte[] Contenido)> archivos)
 {
  var lista=archivos.ToList();var (contenido,aviso)=ExtractorRadian.Cargados(lista);if(contenido.Count==0)throw new ReglaContabilidadException(aviso??"Los archivos no contienen el XML de una factura electrónica.");
  var nombres=string.Join(", ",lista.Select(a=>a.Nombre));
  return(await s.RadianRecibir(null,false,new{Origen="Archivo",Asunto=nombres,Fecha=DateTimeOffset.Now,Aviso=aviso,Archivos=contenido})).Tables[0].Rows[0];
 }
}

/// <summary>Revisa cada minuto si toca leer. No hace nada mientras el buzón no esté configurado y habilitado.</summary>
public class RadianWorker(IServiceScopeFactory scopes,ILogger<RadianWorker> logger):BackgroundService
{
 protected override async Task ExecuteAsync(CancellationToken stoppingToken)
 {
  using var timer=new PeriodicTimer(TimeSpan.FromMinutes(1));
  try
  {
   while(await timer.WaitForNextTickAsync(stoppingToken))
   {
    try
    {
     using var scope=scopes.CreateScope();
     // Permite publicar el código antes de instalar las tablas.
     if(await scope.ServiceProvider.GetRequiredService<SigavContabilidadContext>().Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.usp_Cn_RadianRecibir',N'P') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync(stoppingToken)==0)continue;
     await scope.ServiceProvider.GetRequiredService<RadianService>().Leer(true,stoppingToken);
    }
    catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){return;}
    catch(ReglaContabilidadException ex){logger.LogWarning("Lectura del buzón de facturas: {Mensaje}",ex.Message);}
    catch(Exception ex){logger.LogError(ex,"No se pudo revisar el buzón de facturas.");}
   }
  }
  catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){}
 }
}
