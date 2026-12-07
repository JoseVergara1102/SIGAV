using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Controllers;
[AccesoSesion]
public class PreferenciasController(SigavSeguridadContext db,NavegacionService nav) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Modulo(string codigo)
    {
        if(codigo=="inicio"){nav.GuardarModuloSeleccionado(null);return RedirectToAction("Index","Home",new{area=""});}
        var vista=await nav.EntornoAsync();var raiz=vista.Menu.SingleOrDefault(n=>n.Modulo.Codigo==codigo&&codigo!="inicio");
        if(raiz==null)return Forbid();
        IEnumerable<NodoMenu> Nodos(NodoMenu n)=>new[]{n}.Concat(n.Hijos.SelectMany(Nodos));
        var destino=Nodos(raiz).FirstOrDefault(n=>n.PuedeAbrir)?.Modulo;
        nav.GuardarModuloSeleccionado(codigo);
        return destino==null?RedirectToAction("Index","Home",new{area=""}):RedirectToAction(destino.Accion,destino.Controlador,new{area=destino.Area??""});
    }
    [HttpPost]
    public async Task<IActionResult> Favorito(int moduloId,string? returnUrl)
    {
        var m=await db.Modulos.AsNoTracking().SingleOrDefaultAsync(m=>m.Id==moduloId);
        if(m==null || string.IsNullOrEmpty(m.Controlador) || !await nav.PuedeAsync(m.Codigo)) return Forbid();
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var favorito=await db.Favoritos.SingleOrDefaultAsync(f=>f.UsuarioId==nav.UsuarioId && f.ModuloId==moduloId);
        if(favorito==null) db.Favoritos.Add(new Favorito { UsuarioId=nav.UsuarioId,ModuloId=moduloId }); else db.Favoritos.Remove(favorito);
        await db.SaveChangesAsync();await tx.CommitAsync();
        return Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl!):RedirectToAction("Index","Home",new { area="" });
    }
}
