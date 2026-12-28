# Información compartida de personal

Nómina y Talento Humano utilizan un único maestro de colaboradores, contratos y cargos, almacenado en `SigavSeguridad`. Las vistas `ThEmpleado`, `ThContrato` y `ThCargo` permiten a Talento Humano consultar los mismos registros. No se requiere copiar ni sincronizar fichas entre módulos.

Las altas y ediciones de colaboradores desde cualquiera de los módulos actualizan el mismo registro. Se conservan cuentas del portal, firmas, dependencias, documentos y procesos asociados. Los nuevos contratos se completan en Nómina con las condiciones salariales y de pago; el botón de registro en Talento Humano abre ese formulario según los permisos de la cuenta.

En **Nómina → Información de Talento Humano** se consultan las fichas compartidas y los soportes de ausencias, vacaciones, salarios de referencia y préstamos aprobados. Los soportes conservan sus aprobaciones y no generan descuentos ni pagos automáticamente.

La empresa se consulta desde [Organización institucional de Configuración](Nomina-OrganizacionInstitucional.md). La [documentación del maestro único](Maestros-Personal-Compartidos.md) describe la migración, las relaciones y sus protecciones. Ambas bases deben estar en la misma instancia SQL Server. La instancia externa permanece exclusivamente de lectura.

Instalación y validación en las bases de trabajo configuradas:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --unificar-maestros-personal
dotnet run --project Tests/MaestrosCompartidos -- .
```