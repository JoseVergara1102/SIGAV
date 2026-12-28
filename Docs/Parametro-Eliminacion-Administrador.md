# Parámetro general «Puede eliminar el rol Administrador»

Configuración · Parámetros generales · **Eliminación de registros**. Se guarda en `SistemaParametros.AdministradorElimina`.

| Valor | Efecto para el rol Administrador |
|---|---|
| `N` (inicial) | El botón Eliminar no aparece y el servidor rechaza la petición. |
| `S` | El botón aparece y la eliminación se ejecuta con sus validaciones habituales. |

Aplica a Talento Humano, Activo Fijo y sus áreas, Configuración (usuarios y roles), Nómina y Tickets. Los demás roles conservan sus propios permisos. Anular, desactivar y retirar no son eliminaciones y no dependen del parámetro.

## Para una eliminación nueva

- Acción con `[Permiso(AccionPermiso.Eliminar)]`: queda validada por `NavegacionService.PuedeAsync`.
- Acción con otro permiso, `AccesoSesion` o página previa GET: agregar `[Elimina]`.
- Botón: `Nav.PuedeAsync(modulo, AccionPermiso.Eliminar)`, `Nav.AdministradorEliminaAsync()` o, en Talento Humano, `<acciones-th tipo="…" id="…"/>`.
- Nómina además lo valida en `usp_Nm_EliminarRegistro`.

## Talento Humano

`AdministracionThService.Eliminables` reúne los registros que se pueden eliminar. La vista previa muestra lo que se elimina en conjunto y lo que se conserva sin vínculo. No se elimina un cargo con colaboradores, ni una persona o un contrato que Nómina todavía use.

Instalación repetible: `dotnet run -- --actualizar-cuentas-buscadores` y `Database/NominaEliminacion.sql` en SigavSeguridad.
