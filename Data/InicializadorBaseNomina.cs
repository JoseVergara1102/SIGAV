using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using System.Text;
using System.Text.RegularExpressions;

namespace Sigav.Data;

public static class InicializadorBaseNomina
{
    public static string Esquema(SigavNominaContext db)
    {
        var sql=new StringBuilder("-- Base de Nómina. Instalación aditiva; no copia datos ni cuentas de otras bases.\nSET XACT_ABORT ON;\nIF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS THROW 50001,N'Este esquema solo se instala en SigavSeguridad.',1;\n");
        foreach(var batch in Regex.Split(db.Database.GenerateCreateScript(),@"^\s*GO\s*$",RegexOptions.Multiline))
        {
            var tabla=Regex.Match(batch,@"CREATE TABLE (?:\[dbo\]\.)?\[(Nm\w+)\]");
            if(tabla.Success){sql.AppendLine($"IF OBJECT_ID(N'dbo.{tabla.Groups[1].Value}',N'U') IS NULL BEGIN\n{batch.Trim()}\nEND;");continue;}
            var indice=Regex.Match(batch,@"CREATE (?:UNIQUE )?INDEX \[([^\]]+)\] ON (?:\[dbo\]\.)?\[(Nm\w+)\]");
            if(indice.Success)sql.AppendLine($"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.{indice.Groups[2].Value}') AND name=N'{indice.Groups[1].Value}') BEGIN\n{batch.Trim()}\nEND;");
        }
        return sql.ToString();
    }

    /// <summary>Va antes del esquema base: agrega las columnas que sus índices necesitan en una base ya instalada.</summary>
    public static async Task PrepararMunicipios(SigavNominaContext nomina,string root)
    {
        await using var tx=await nomina.Database.BeginTransactionAsync();
        await EjecutarLotes(nomina,(Microsoft.Data.SqlClient.SqlTransaction)Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(tx),Path.Combine(root,"Database","NominaMunicipios.sql"));
        await EjecutarLotes(nomina,(Microsoft.Data.SqlClient.SqlTransaction)Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(tx),Path.Combine(root,"Database","NominaDatosPersonales.sql"));
        await tx.CommitAsync();
    }
    /// <summary>Instala el catálogo de municipios y la regla de guardado que lo usa, sin tocar lo demás.</summary>
    public static async Task PrepararUbicacion(SigavNominaContext nomina,string root)
    {
        if(!nomina.Database.GetDbConnection().Database.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Los datos de Nómina deben instalarse en SigavSeguridad.");
        await PrepararMunicipios(nomina,root);
        await using var tx=await nomina.Database.BeginTransactionAsync();var sql=(Microsoft.Data.SqlClient.SqlTransaction)Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(tx);
        await nomina.Database.ExecuteSqlRawAsync(Esquema(nomina));
        await EjecutarLotes(nomina,sql,Path.Combine(root,"Database","NominaProcesos.sql"),"dbo.fn_Nm_NombrePeriodo");
        await EjecutarLotes(nomina,sql,Path.Combine(root,"Database","NominaProcesos.sql"),"dbo.usp_Nm_GuardarRegistro");
        await EjecutarLotes(nomina,sql,Path.Combine(root,"Database","NominaAfiliacionesOrigen.sql"));
        await tx.CommitAsync();
    }
    private static async Task EjecutarLotes(SigavNominaContext nomina,Microsoft.Data.SqlClient.SqlTransaction tx,string ruta,string? soloProcedimiento=null)
    {
        foreach(var lote in Regex.Split(await File.ReadAllTextAsync(ruta),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(l=>!string.IsNullOrWhiteSpace(l)&&(soloProcedimiento==null||Regex.IsMatch(l,@"CREATE OR ALTER (?:PROCEDURE|FUNCTION)\s+"+Regex.Escape(soloProcedimiento)+@"\b"))))
        {await using var comando=new Microsoft.Data.SqlClient.SqlCommand(lote,tx.Connection,tx){CommandTimeout=120};await comando.ExecuteNonQueryAsync();}
    }

    public static async Task Preparar(SigavNominaContext nomina,SigavSeguridadContext seguridad,string root)
    {
        var conexion=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(nomina.Database.GetConnectionString());
        if(!conexion.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Los datos de Nómina deben instalarse en SigavSeguridad.");
        await PrepararMunicipios(nomina,root);
        await using(var tx=await nomina.Database.BeginTransactionAsync())
        {
            await nomina.Database.ExecuteSqlRawAsync(Esquema(nomina));
            await nomina.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ConsultasSistema.sql")));
            await nomina.Database.ExecuteSqlRawAsync(@"
INSERT dbo.NmCatalogo(Tipo,Codigo,Nombre,Activo)
SELECT s.Tipo,s.Codigo,s.Nombre,1 FROM(VALUES(N'tipos-contrato',N'IND',N'Indefinido'),(N'tipos-contrato',N'FIJO',N'Fijo'),(N'tipos-contrato',N'OBRA',N'Obra o labor'),(N'medios-pago',N'TRANSF',N'Transferencia'),(N'medios-pago',N'EFECT',N'Efectivo'))s(Tipo,Codigo,Nombre)
WHERE NOT EXISTS(SELECT 1 FROM dbo.NmCatalogo c WHERE c.Tipo=s.Tipo AND c.Codigo=s.Codigo);");
            await tx.CommitAsync();
        }
        await InicializadorSigavNomina.Preparar(seguridad,root);
        await using var nav=await seguridad.Database.BeginTransactionAsync();
        foreach(var (acceso,indice) in CatalogoNomina.Accesos.Select((a,i)=>(a,i)))
        {
            var codigo="nom."+acceso.Codigo;
            await seguridad.Database.ExecuteSqlInterpolatedAsync($@"
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo={codigo})
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,PadreId,Icono,Orden,Implementado,Activo,Visible,Area,Controlador,Accion)
SELECT {codigo},{acceso.Nombre},{acceso.Descripcion},Id,{acceso.Icono},{10+indice*10},1,1,1,N'Nomina',{acceso.Controlador},N'Index' FROM dbo.NavModulos WHERE Codigo=N'nom';
UPDATE dbo.NavModulos SET Nombre={acceso.Nombre},Descripcion={acceso.Descripcion},Orden={10+indice*10} WHERE Codigo={codigo};
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,CASE WHEN {codigo}=N'nom.liquidaciones' THEN 1 ELSE 0 END,1,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m
WHERE r.nombre=N'Administrador' AND m.Codigo={codigo}
AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);");
        }
        await seguridad.Database.ExecuteSqlRawAsync("UPDATE dbo.NavModulos SET Descripcion=N'Empleados, contratos, periodos y novedades de nómina.' WHERE Codigo=N'nom';");
        await seguridad.Database.ExecuteSqlRawAsync("UPDATE p SET Crear=0,Editar=0,Eliminar=0,Aprobar=0,Anular=0 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId WHERE m.Codigo=N'nom.empresas';");
        await nav.CommitAsync();
        // GO delimita los lotes CREATE OR ALTER; no se envía como una sentencia a SQL Server.
        await using var conexionSp=new Microsoft.Data.SqlClient.SqlConnection(nomina.Database.GetConnectionString());await conexionSp.OpenAsync();
        await using var transaccionSp=await conexionSp.BeginTransactionAsync();
        foreach(var archivo in new[]{"NominaOrganizacion.sql","NominaProcesos.sql","NominaPrivada2027.sql","NominaSalarioMinimo.sql","NominaLiquidacion.sql","NominaMensual.sql","NominaGestion.sql","NominaTalento.sql","NominaConceptosOrigen.sql","NominaOrigenRemoto.sql","NominaAutomatizacion.sql","NominaValidacion.sql","NominaContratoFechas.sql","NominaAfiliacionesOrigen.sql","NominaDatosPersonales.sql","NominaOperacion.sql","NominaElectronica.sql","NominaCaptura.sql","NominaEliminacion.sql"})
        {
            var ruta=Path.Combine(root,"Database",archivo);
            foreach(var lote in Regex.Split(await File.ReadAllTextAsync(ruta),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(l=>!string.IsNullOrWhiteSpace(l)))
            {await using var comandoSp=new Microsoft.Data.SqlClient.SqlCommand(lote,conexionSp,(Microsoft.Data.SqlClient.SqlTransaction)transaccionSp){CommandTimeout=120};await comandoSp.ExecuteNonQueryAsync();}
        }
        await transaccionSp.CommitAsync();
        // El enlace no modifica la ficha de Configuración ni mantiene una copia de sus datos.
        await using var vincular=new Microsoft.Data.SqlClient.SqlCommand("dbo.usp_Nm_VincularOrganizacion",conexionSp){CommandType=System.Data.CommandType.StoredProcedure};
        vincular.Parameters.AddWithValue("@UsuarioId",await seguridad.Usuarios.Where(u=>u.usuario=="admin").Select(u=>u.idCliente).SingleAsync());
        await vincular.ExecuteNonQueryAsync();
    }
}
