using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Data;

/// <summary>Gestión documental: lectura por usuario, contador del menú, aprobación en lote y nueva versión.</summary>
public static class DocumentosCalidadPruebas
{
    public static async Task Validar(HttpClient admin,SigavSeguridadContext db,string tag,string raiz,Func<string,Dictionary<string,string>> campos,Func<string,Dictionary<string,string>,string,Task<HttpResponseMessage>> post,Action<bool,string> check)
    {
        const string ruta="/Calidad/Documentos";var ids=new List<int>();
        foreach(var n in new[]{"A","B","C"})
        {
            var c=campos("documentos");c["Codigo"]=tag+"-doc"+n;c["Titulo"]="Documento "+n;c["Revision"]="01";c.Remove("Vencimiento");c.Remove("Analisis");c.Remove("Control");
            await post(ruta+"/Registrar",c,"/Calidad/Panel");ids.Add(await db.CalRegistros.Where(r=>r.Codigo==tag+"-doc"+n).Select(r=>r.Id).SingleAsync());
        }
        await db.CalRegistros.Where(r=>ids.Contains(r.Id)).ExecuteUpdateAsync(s=>s.SetProperty(r=>r.Estado,"En revisión"));
        db.CalEvidencias.AddRange(ids.Take(2).Select(id=>new CalEvidencia{RegistroId=id,Nombre="archivo.pdf",Clave=Guid.NewGuid().ToString("N")+".pdf",Sha256=new string('0',64),Bytes=1,Usuario="admin"}));await db.SaveChangesAsync();
        var uid=await db.Usuarios.Where(u=>u.usuario=="admin").Select(u=>u.idCliente).SingleAsync();
        Task<int> PorLeer()=>db.Database.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM dbo.CalRegistros r WHERE r.Tipo=N'documentos' AND r.Estado=N'En revisión' AND NOT EXISTS(SELECT 1 FROM dbo.CalLecturas l WHERE l.RegistroId=r.Id AND l.UsuarioId={uid} AND l.Revision=ISNULL(r.Revision,N''))").SingleAsync();
        async Task<string> Pagina(string url)=>WebUtility.HtmlDecode(await admin.GetStringAsync(url));
        async Task<string> Enviar(string accion,params (string,string)[] datos)
        {
            // Las claves repetidas viajan como ids[0], ids[1]…
            var d=datos.ToDictionary(x=>x.Item1,x=>x.Item2);var r=await post(ruta+"/"+accion,d,"/Calidad/Panel");if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(accion+" "+r.StatusCode);return await Pagina(r.Headers.Location!.ToString());
        }
        Task<CalRegistro> Registro(int i)=>db.CalRegistros.AsNoTracking().SingleAsync(r=>r.Id==ids[i]);
        var antes=await PorLeer();var html=await Pagina(ruta+"?lectura=pendientes&buscar="+tag);
        check(html.Contains($"<strong>{antes}</strong> por leer")&&ids.All(id=>html.Contains($"value=\"{id}\""))&&html.Contains("Aprobar y terminar"),"El listado muestra los documentos por leer y permite elegirlos");
        check(System.Text.RegularExpressions.Regex.IsMatch(html,@"nav-count[^>]*>\s*"+(antes>99?"99\\+":antes.ToString())+@"\s*<"),"El menú cuenta los documentos por leer");
        html=await Enviar("Leer",("ids[0]",ids[0].ToString()),("volver",ruta+"/Detalle/"+ids[0]));
        check(html.Contains("Documento marcado como leído.")&&html.Contains("Marcar como no leído")&&await PorLeer()==antes-1,"Marcar como leído baja el pendiente en uno");
        html=await Pagina(ruta);check(html.Contains($"<strong>{antes-1}</strong> por leer")&&System.Text.RegularExpressions.Regex.IsMatch(html,@"nav-count[^>]*>\s*"+(antes-1>99?"99\\+":(antes-1).ToString())+@"\s*<"),"El contador del menú baja al leer");
        html=await Enviar("Leer",("ids[0]",ids[0].ToString()),("leido","false"));check(html.Contains("Quedó otra vez por leer.")&&await PorLeer()==antes,"Se puede devolver a no leído");
        html=await Enviar("Leer",("ids[0]",ids[1].ToString()),("siguiente","true"));check(html.Contains("Marcar como leído y abrir el siguiente")&&await PorLeer()==antes-1,"Al leer uno se abre el siguiente pendiente");
        check((await Enviar("Leer")).Contains("Selecciona al menos un documento."),"Exige elegir documentos");
        check((await Enviar("Leer",("ids[0]",ids[0].ToString()),("volver","https://ejemplo.com"))).Contains("Gestión documental"),"No redirige fuera de SIGAV");

        html=await Enviar("Aprobar",("ids[0]",ids[0].ToString()),("ids[1]",ids[2].ToString()));
        check(html.Contains("Adjunta el archivo antes de aprobar: "+tag+"-docC")&&(await Registro(0)).Estado=="En revisión","Sin archivo no se aprueba, y el lote no queda a medias");
        html=await Enviar("Aprobar",("ids[0]",ids[0].ToString()),("ids[1]",ids[1].ToString()),("nota","Revisado en comité"));var a=await Registro(0);a.CargarCampos();
        check(html.Contains("2 documentos aprobados.")&&a.Estado=="Cerrado"&&(await Registro(1)).Estado=="Cerrado"&&a.Analisis=="Revisado en comité"&&!string.IsNullOrEmpty(a.Campos["aprobador"])&&a.Campos["elaborador"]=="Contenido de prueba","Aprueba en lote y deja constancia de quién aprobó");
        check((await Enviar("Aprobar",("ids[0]",ids[0].ToString()))).Contains("Ya están finalizados"),"No aprueba dos veces");
        html=await Pagina(ruta+"/Detalle/"+ids[0]);check(html.Contains("Crear nueva versión")&&html.Contains("Documento aprobado. Revisado en comité"),"La ficha conserva la aprobación y ofrece una nueva versión");

        string V(CalRegistro r)=>Convert.ToBase64String(r.Version);
        check((await Enviar("NuevaVersion/"+ids[0],("revision","01"),("motivo","Cambio"),("version",V(a)))).Contains("debe ser distinta"),"La nueva versión debe cambiar de número");
        html=await Enviar("NuevaVersion/"+ids[0],("revision","02"),("motivo","Cambio de norma"),("version",V(a)));var nueva=await Registro(0);
        check(html.Contains("Nueva versión abierta")&&nueva.Estado=="En gestión"&&nueva.Revision=="02"&&nueva.Analisis==null&&html.Contains("Marcar como leído"),"La nueva versión reabre el documento y queda por leer");
        var revision=await db.CalRevisiones.AsNoTracking().SingleAsync(r=>r.RegistroId==ids[0]);html=await Pagina(ruta+"/VersionAnterior/"+ids[0]+"?revisionId="+revision.Id);check(html.Contains("Revisado en comité")||html.Contains("01"),"La versión anterior se puede consultar");
        check((await Enviar("NuevaVersion/"+ids[0],("revision","03"),("motivo","Otra"),("version",V(a)))).Contains("cambió en otra sesión"),"Una edición simultánea no sobrescribe");
        check((await Enviar("Aprobar",("ids[0]",ids[0].ToString()))).Contains("Documento aprobado."),"La nueva versión se aprueba y termina");
        html=await Enviar("Leer",("todos","true"));check(await PorLeer()==0&&html.Contains("<strong>0</strong> por leer"),"Marcar todos deja el pendiente en cero");

        // Eliminar: solo lo que nunca se aprobó y no atiende un ticket.
        check((await Enviar("Eliminar/"+ids[1],("motivo","Error"),("version",V(await Registro(1))))).Contains("ya fue aprobado"),"Un documento aprobado no se elimina");
        await Enviar("NuevaVersion/"+ids[1],("revision","09"),("motivo","Cambio"),("version",V(await Registro(1))));
        html=await Enviar("Eliminar/"+ids[1],("motivo","Error"),("version",V(await Registro(1))));check(html.Contains("ya fue aprobado")&&!html.Contains("Eliminar documento"),"Tampoco si se reabrió con otra versión");
        var c3=await Registro(2);html=await Pagina(ruta+"/Detalle/"+ids[2]);check(html.Contains("Eliminar documento"),"La ficha ofrece eliminar un documento sin aprobar");
        check((await Enviar("Eliminar/"+ids[2],("motivo"," "),("version",V(c3)))).Contains("Escribe el motivo"),"Eliminar exige el motivo");
        var vinculo=new CalVinculo{RegistroId=ids[2],Fuente="ticket",OrigenId=1,Justificacion="Atención",Usuario="admin"};db.CalVinculos.Add(vinculo);await db.SaveChangesAsync();
        check((await Enviar("Eliminar/"+ids[2],("motivo","Error"),("version",V(await Registro(2))))).Contains("vinculado a un ticket"),"Un documento vinculado a un ticket no se elimina");
        await db.CalVinculos.Where(v=>v.RegistroId==ids[2]).ExecuteDeleteAsync();
        await using(var bloqueo=await ParametroEliminacion.Permitir(db.Database.GetConnectionString()!))
        {
            await bloqueo.Cambiar("N");var r=await post(ruta+"/Eliminar/"+ids[2],new(){["motivo"]="Error",["version"]=V(await Registro(2))},"/Calidad/Panel");
            check(await db.CalRegistros.AnyAsync(x=>x.Id==ids[2])&&!(await Pagina(ruta+"/Detalle/"+ids[2])).Contains("Eliminar documento"),"Con el parámetro en N el Administrador no elimina");
            await bloqueo.Cambiar("S");
            var clave=Guid.NewGuid().ToString("N")+".pdf";var archivo=Path.Combine(raiz,"App_Data","Calidad","Evidencias",clave);await File.WriteAllTextAsync(archivo,"%PDF-1.4");
            db.CalEvidencias.Add(new CalEvidencia{RegistroId=ids[2],Nombre="borrar.pdf",Clave=clave,Sha256=new string('0',64),Bytes=8,Usuario="admin"});await db.SaveChangesAsync();
            check((await Enviar("Eliminar/"+ids[2],("motivo","Error"),("version",V(a)))).Contains("cambió en otra sesión")&&File.Exists(archivo),"Eliminar respeta los cambios de otra sesión");
            html=await Enviar("Eliminar/"+ids[2],("motivo","Cargado por error"),("version",V(await Registro(2))));
            check(html.Contains("Documento eliminado.")&&!File.Exists(archivo)&&!await db.CalRegistros.AnyAsync(x=>x.Id==ids[2])&&!await db.CalSeguimientos.AnyAsync(x=>x.RegistroId==ids[2]),"Elimina el documento, su archivo y su historial");
            var referencia="documentos:eliminar:"+ids[2];check(await db.Auditoria.AnyAsync(x=>x.Registro==referencia&&x.Operacion=="Deleted"&&x.Usuario=="admin"&&x.Despues!.Contains("Cargado por error")&&x.Despues.Contains("borrar.pdf")),"La auditoría conserva quién eliminó, qué y por qué");
        }
    }
}
