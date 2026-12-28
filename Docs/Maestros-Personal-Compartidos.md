# Maestro único de personal

Los colaboradores y contratos se almacenan únicamente en `SigavSeguridad.dbo.NmEmpleado` y `SigavSeguridad.dbo.NmContrato`. Los cargos usan `NmCatalogo`, con tipo `cargos`. En la misma base, `ThEmpleado`, `ThContrato` y `ThCargo` son **vistas**, no tablas de maestros duplicados.

Talento Humano utiliza esas vistas para listar, buscar, consultar fichas, contratos, reportes y relacionar documentos, vacaciones, ausencias, préstamos, evaluaciones, portal y activos. Ambos módulos comparten el mismo identificador. No hace falta copiar o sincronizar los maestros entre ellos.

Las cuentas del portal, dependencias, firmas y datos administrativos de ingreso se conservan en el registro compartido del empleado. El cargo y el inicio del contrato activo se consultan directamente desde el contrato de Nómina; si no hay contrato, se muestran los datos administrativos disponibles. Una fecha de ingreso desconocida permanece sin registrar. Los perfiles profesionales y demás procesos propios de Talento Humano conservan sus tablas de gestión; no constituyen otro maestro de personas.

Las altas y ediciones de colaboradores, tanto en Nómina como en Talento Humano, escriben en la misma tabla. El guardado desde Nómina actualiza solo los campos que recibe y conserva firma, cuenta y datos de gestión de personal. Las altas contractuales se completan en Nómina, con salario, jornada, empresa y afiliaciones. **Nuevo contrato** en Talento Humano abre ese formulario según los permisos de la cuenta. La gestión contractual existente utiliza el mismo contrato y conserva las restricciones sobre registros con movimientos o resultados.

## Migración e integridad

La migración se aplica únicamente a las bases configuradas del proyecto, en una transacción. La instancia externa no interviene. Se exige correspondencia por tipo y número de identificación para cada ficha local y por código o nombre para los cargos. Se remapean las relaciones existentes a los identificadores compartidos, y las fichas y contratos locales anteriores se conservan en auditoría antes de sustituir sus tablas por vistas.

`ThEmpleado`, `ThContrato` y `ThCargo` son vistas y no admiten claves foráneas. Las relaciones que apuntaban a los maestros locales se protegen mediante validaciones SQL: impiden registrar procesos para una persona inexistente y eliminar maestros con procesos asociados. Las claves foráneas internas de Nómina se conservan. La persistencia utiliza `OUTPUT INTO` para mantener los resultados y el control de versión junto con estas validaciones.

`ThReferenciaMaestroCompartido` guarda el catálogo técnico de relaciones; `ThMapaMaestroCompartido` conserva la equivalencia entre identificadores anteriores y compartidos. Ninguna contiene una segunda ficha de colaboradores o contratos.

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --unificar-maestros-personal
```

Se puede repetir: no vuelve a migrar datos ni crea fichas duplicadas. Los procedimientos de los maestros compartidos se mantienen en `MaestrosPersonal-Persistencia.sql`; el generador general no los sustituye por escrituras sobre tablas locales.

Validación con registros temporales y limpieza al finalizar:

```powershell
dotnet run --project Tests/MaestrosCompartidos -- .
```

La migración inicial unificó 119 fichas locales con los 141 colaboradores de Nómina y sustituyó 114 contratos locales por la consulta de los 100 contratos del maestro autorizado. Se remapearon 23 relaciones. Los datos anteriores se conservan en auditoría y no se incorporaron contratos inactivos al maestro de Nómina.
