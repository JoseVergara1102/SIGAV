namespace Sigav.Data;
public static class EnrutamientoSigav
{
    public static void MapRutasSigav(this WebApplication app)
    {
        app.MapControllerRoute("areas", "{area:exists}/{controller=Panel}/{action=Index}/{id?}");
        foreach(var controller in new[]{"Usuarios","Roles","TiposIdentificacion"})
            app.MapControllerRoute("legacy-"+controller,controller+"/{action=Index}/{id?}",new{area="Configuracion",controller});
        app.MapControllerRoute("default","{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
    }
}
