namespace Sigav.Models;

public record ModuloIngreso(string Codigo, string Nombre, string Icono, string Descripcion, bool Disponible = true);

public static class ModulosSigav
{
    public static IReadOnlyList<ModuloIngreso> Todos { get; } = [
        new("nom", "Nómina", "contact-round", "El nuevo espacio para gestionar la nómina de tu institución."),
        new("con", "Contabilidad", "chart-no-axes-combined", "Comprobantes, cartera, bancos, cierres e informes de tu institución."),
        new("inv", "Inventario", "package", "Artículos, compras, bodegas, existencias y movimientos de tu institución."),
        new("af", "Activo fijo", "building-2", "Administra activos, equipos, mantenimientos y los procesos de Sistemas."),
        new("th", "Talento humano", "users-round", "Gestiona colaboradores, contratos y los procesos de tu equipo."),
        new("cal", "Calidad", "badge-check", "Organiza procesos, documentos y la mejora institucional."),
        new("tk", "Tickets", "circle-help", "Ingresa a la mesa de servicio para registrar solicitudes y consultar su atención.")
    ];

    public static ModuloIngreso? Buscar(string? codigo) => Todos.FirstOrDefault(m => m.Codigo == codigo);
}
