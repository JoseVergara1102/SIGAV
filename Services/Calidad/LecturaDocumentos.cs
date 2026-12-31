using Microsoft.EntityFrameworkCore;
using Sigav.Data;
namespace Sigav.Services.Calidad;

/// <summary>Documentos que el usuario ya leyó en su versión vigente. Los marca usp_Cal_DocumentoLeer.</summary>
public static class LecturaDocumentos
{
    public static IQueryable<int> Leidos(SigavSeguridadContext db,int usuarioId)=>db.Database.SqlQuery<int>($"SELECT l.RegistroId AS Value FROM dbo.CalLecturas l JOIN dbo.CalRegistros x ON x.Id=l.RegistroId AND l.Revision=ISNULL(x.Revision,N'') WHERE l.UsuarioId={usuarioId}");
}
