# Organización institucional compartida

La ficha empresarial se administra en **Sistemas → Configuración → Organización institucional**. Nómina consulta directamente su nombre, NIT, dirección, correo y teléfono. Los cambios en Configuración se reflejan en la consulta y en los selectores de contratos y periodos sin importar o sincronizar una segunda ficha.

**Nómina → Organización institucional** muestra la información y ofrece un enlace a Configuración según los permisos de la cuenta. Los formularios antiguos de empresas redirigen a esta consulta; las escrituras de empresas por los procedimientos de Nómina se rechazan. La edición sigue requiriendo el permiso `cfg.institucion` de Configuración.

`Database/NominaOrganizacion.sql` agrega `InstitucionId` a la referencia interna `NmEmpresa` y crea la vista `vw_Nm_Empresa`. Los nuevos enlaces solo guardan el identificador institucional: no copian la razón social, el NIT ni los contactos. Los campos anteriores se conservan para compatibilidad histórica, pero no alimentan los datos de una empresa vinculada. Las referencias previas se reutilizan por coincidencia exacta de NIT; las no vinculadas conservan sus identificadores e información histórica y no habilitan nuevas operaciones. No se eliminan contratos, periodos ni resultados.

Los procesos SQL y las relaciones de consulta usan la vista institucional. Para iniciar operaciones se exige que la organización vinculada exista y tenga nombre y NIT. La información empresarial congelada en una liquidación interna conserva su valor histórico y no se sustituye al cambiar la ficha institucional.

Instalación aditiva con la configuración local:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --preparar-base-nomina
```

La instalación incorpora los enlaces mediante `usp_Nm_VincularOrganizacion`; repetirla conserva sus identificadores. Requiere acceso de lectura a `SigavSeguridad.dbo.NavInstitucion` desde la conexión de Nómina. Los permisos del módulo de consulta no conceden edición en Configuración.

Validación: `dotnet run --project Tests/BaseNomina -- .`. Las empresas de prueba se crean en Organización institucional y se eliminan, junto con sus referencias temporales, al finalizar.
