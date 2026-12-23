using System.Text;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.Tickets;
namespace Sigav.Data;
public static class InicializadorIntegracionTickets
{
 public static string Generar(SigavSeguridadContext db)
 {
  var sql = new StringBuilder("""
SET XACT_ABORT ON;
IF COL_LENGTH(N'dbo.TkArea',N'DependenciaId') IS NULL ALTER TABLE dbo.TkArea ADD DependenciaId int NULL;
IF COL_LENGTH(N'dbo.TkCategoria',N'ServicioCodigo') IS NULL ALTER TABLE dbo.TkCategoria ADD ServicioCodigo nvarchar(50) NULL;
IF COL_LENGTH(N'dbo.ThSolicitudDocumento',N'TicketId') IS NULL ALTER TABLE dbo.ThSolicitudDocumento ADD TicketId int NULL;
ALTER TABLE dbo.ThSolicitudDocumento ALTER COLUMN Detalle nvarchar(max) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_TkArea_Dependencias_DependenciaId') EXEC(N'ALTER TABLE dbo.TkArea ADD CONSTRAINT FK_TkArea_Dependencias_DependenciaId FOREIGN KEY(DependenciaId) REFERENCES dbo.Dependencias(Id)');
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_ThSolicitudDocumento_TkTicket_TicketId') EXEC(N'ALTER TABLE dbo.ThSolicitudDocumento ADD CONSTRAINT FK_ThSolicitudDocumento_TkTicket_TicketId FOREIGN KEY(TicketId) REFERENCES dbo.TkTicket(Id)');
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThSolicitudDocumento_TicketId' AND object_id=OBJECT_ID(N'dbo.ThSolicitudDocumento')) EXEC(N'CREATE UNIQUE INDEX IX_ThSolicitudDocumento_TicketId ON dbo.ThSolicitudDocumento(TicketId) WHERE TicketId IS NOT NULL');

"""
  );
  sql.AppendLine(ProcedimientosSistema.Generar(db.Model, [typeof(TkArea), typeof(TkCategoria), typeof(ThSolicitudDocumento)]));
  // Ejecutar el catálogo en un lote dinámico para que SQL compile después de agregar columnas.
  var catalogo = new StringBuilder("""
UPDATE a SET DependenciaId=d.Id FROM dbo.TkArea a CROSS APPLY(SELECT MIN(d.Id) Id FROM dbo.Dependencias d JOIN dbo.Sedes s ON s.Id=d.SedeId WHERE d.Activa=1 AND s.Activa=1 AND d.Nombre COLLATE Latin1_General_CI_AI=a.Nombre COLLATE Latin1_General_CI_AI HAVING COUNT(*)=1) d WHERE a.Codigo IN(N'TH',N'SIS') AND a.DependenciaId IS NULL AND d.Id IS NOT NULL;
DECLARE @TH int=(SELECT Id FROM dbo.TkArea WHERE Codigo=N'TH');
IF @TH IS NULL THROW 51000,N'Falta el área de Talento Humano en la ticketera.',1;

"""
  );
  string Texto(string valor) => "N'" + valor.Replace("'", "''") + "'";
  foreach (var s in ServiciosSolicitudTh.Todos)
   catalogo.AppendLine($"IF NOT EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND ServicioCodigo={Texto(s.Codigo)}) BEGIN IF EXISTS(SELECT 1 FROM dbo.TkCategoria WHERE AreaId=@TH AND Nombre={Texto(s.Nombre)}) UPDATE dbo.TkCategoria SET ServicioCodigo={Texto(s.Codigo)} WHERE AreaId=@TH AND Nombre={Texto(s.Nombre)}; ELSE INSERT dbo.TkCategoria(AreaId,Nombre,Ayuda,Activa,ServicioCodigo) VALUES(@TH,{Texto(s.Nombre)},{Texto(s.Ayuda)},1,{Texto(s.Codigo)}); END;");
  catalogo.AppendLine("""
UPDATE dbo.TkCategoria SET Activa=0 WHERE AreaId=@TH AND ServicioCodigo IS NULL AND Nombre IN(N'Certificados y solicitudes laborales',N'Novedades y documentos',N'Consultas de talento humano') AND Activa=1;
-- Mantener categorías de Sistemas e identificar sus servicios sin cambiar los casos históricos.
UPDATE c SET ServicioCodigo=CASE c.Nombre WHEN N'Soporte software' THEN N'sis.software' WHEN N'Soporte técnico' THEN N'sis.hardware' WHEN N'Accesos y conectividad' THEN N'sis.accesos' END FROM dbo.TkCategoria c JOIN dbo.TkArea a ON a.Id=c.AreaId WHERE a.Codigo=N'SIS' AND c.ServicioCodigo IS NULL AND c.Nombre IN(N'Soporte software',N'Soporte técnico',N'Accesos y conectividad');
-- Los responsables de cada área reciben su bandeja de atención, conservando otros accesos.
DECLARE @Responsables table(RolId int,AreaId int,Perfil nvarchar(30));
INSERT @Responsables SELECT r.idRol,a.Id,CASE WHEN r.nombre=N'Auxiliar de Sistemas' THEN N'Agente' ELSE N'Administrador de área' END FROM dbo.Roles r JOIN dbo.TkArea a ON (a.Codigo=N'TH' AND r.nombre=N'Talento Humano') OR (a.Codigo=N'SIS' AND r.nombre IN(N'Sistemas',N'Coordinador de Sistemas',N'Auxiliar de Sistemas'));
INSERT dbo.TkPoliticaRol(RolId,AdministradorGlobal,RevisarMigracion,Configurado) SELECT DISTINCT r.RolId,0,0,1 FROM @Responsables r WHERE NOT EXISTS(SELECT 1 FROM dbo.TkPoliticaRol p WHERE p.RolId=r.RolId);
INSERT dbo.TkRolArea(RolId,AreaId,Perfil,PuedeCrear,PuedeAsignar,PuedeTransferir,VerInternos,VerIndicadores,Exportar,Cancelar) SELECT r.RolId,r.AreaId,r.Perfil,1,CASE WHEN r.Perfil=N'Administrador de área' THEN 1 ELSE 0 END,0,1,1,0,0 FROM @Responsables r WHERE NOT EXISTS(SELECT 1 FROM dbo.TkRolArea x WHERE x.RolId=r.RolId AND x.AreaId=r.AreaId);
UPDATE x SET Perfil=r.Perfil,PuedeCrear=1,PuedeAsignar=CASE WHEN r.Perfil=N'Administrador de área' THEN 1 ELSE x.PuedeAsignar END,VerInternos=1,VerIndicadores=1 FROM dbo.TkRolArea x JOIN @Responsables r ON r.RolId=x.RolId AND r.AreaId=x.AreaId WHERE x.Perfil IN(N'Sin acceso',N'Solicitante',N'Consulta de área') OR (r.Perfil=N'Administrador de área' AND x.Perfil=N'Agente');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir) SELECT DISTINCT r.RolId,m.Id,1,0,CASE WHEN m.Codigo=N'tk.bandeja' THEN 1 ELSE 0 END,0,0,0,0,0 FROM @Responsables r CROSS JOIN dbo.NavModulos m WHERE m.Codigo IN(N'tk',N'tk.dashboard',N'tk.bandeja') AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.RolId AND p.ModuloId=m.Id);
UPDATE p SET Consultar=1,Editar=1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId WHERE m.Codigo=N'tk.bandeja' AND p.RolId IN(SELECT RolId FROM @Responsables) AND (p.Consultar=0 OR p.Editar=0);
-- Vincular tickets laborales existentes de colaboradores identificados, sin duplicar solicitudes.
INSERT dbo.ThSolicitudDocumento(EmpleadoId,Tipo,Detalle,Fecha,Estado,DocumentoId,Respuesta,TicketId)
SELECT e.Id,CASE WHEN LEN(c.Nombre)>100 THEN LEFT(c.Nombre,100) ELSE c.Nombre END,t.Descripcion,t.Creado,CASE WHEN t.Estado=N'Cancelado' THEN N'Anulada' WHEN t.Estado IN(N'Resuelto',N'Cerrado') THEN N'Atendida' ELSE N'Pendiente' END,NULL,NULL,t.Id FROM dbo.TkTicket t JOIN dbo.TkArea a ON a.Id=t.AreaId JOIN dbo.TkCategoria c ON c.Id=t.CategoriaId JOIN dbo.ThEmpleado e ON e.UsuarioId=t.SolicitanteId AND e.Activo=1 WHERE a.Codigo=N'TH' AND NOT EXISTS(SELECT 1 FROM dbo.ThSolicitudDocumento s WHERE s.TicketId=t.Id);
IF NOT EXISTS(SELECT 1 FROM dbo.NavAuditoria WHERE Entidad=N'IntegracionTickets' AND Registro=N'TH-SIS-2026-01') INSERT dbo.NavAuditoria(Fecha,Usuario,Entidad,Operacion,Registro,Despues) VALUES(SYSDATETIMEOFFSET(),N'Sistema',N'IntegracionTickets',N'Instalacion',N'TH-SIS-2026-01',N'Integración de solicitudes y responsables de Talento Humano y Sistemas.');
"""
  );
  return sql.AppendLine("EXEC(N'" + catalogo.ToString().Replace("'", "''") + "');").ToString();
 }
 public static async Task Actualizar(SigavSeguridadContext db, string root)
 {
  await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root, "Database", "IntegrarTicketsTalentoSistemas.sql")));
  await tx.CommitAsync();
 }
}
