# Liquidación y consulta mensual

En **Nómina → Liquidación de nómina** se selecciona la empresa y el mes de pago. La pantalla agrupa los periodos por su fecha prevista de pago y consolida el neto de cada colaborador. Los contratos actuales son quincenales: ambas quincenas se reúnen en la consulta del mes.

La consulta utiliza únicamente el resultado vigente de cada periodo. Las versiones sustituidas y reversadas permanecen en el historial y no suman al mes. Devengos menos deducciones forman el neto; aportes del empleador y provisiones se muestran por separado. El neto aprobado distingue resultados aprobados o cerrados de aquellos que todavía se están revisando. El calendario estándar mensual/quincenal pendiente se indica junto a los periodos sin calcular; los importes parciales no se presentan como un mes completo.

## Preparar y calcular

1. **Preparar calendario del mes** crea borradores para las periodicidades mensual o quincenal y los grupos de los contratos activos. Repetir la operación conserva los periodos existentes. Las fechas de pago propuestas son los cierres de las ventanas; se pueden editar en el borrador.
2. **Abrir captura** permite revisar novedades y bases.
3. **Preparar días y bases** presenta todos los contratos elegibles. Las filas nuevas proponen un criterio de mes de 30 días, con fin de mes equivalente al día 30, limitado al ingreso/retiro contractual. El IBC y la base prestacional se proponen a partir del salario proporcional y deben revisarse con los soportes. Las bases existentes conservan sus valores. Cambiar días no modifica silenciosamente el IBC ni la base prestacional.
4. El responsable registra el soporte y guarda las bases revisadas. El lote es transaccional: un valor inválido o una versión desactualizada impide guardar parcialmente. Se verifican versiones de periodo, contratos y bases.
5. Se registran las novedades con sus conceptos y referencias. Cada concepto utilizado requiere una regla compatible con la vigencia.
6. **Finalizar captura** bloquea el periodo. El cálculo utiliza el motor SQL existente, sin reinterpretar las fórmulas del origen ni activar automáticamente los conceptos importados.
7. El resultado muestra el neto por persona y permite desplegar conceptos, bases, cantidades y factores. Se conservan revisión, aprobación, cierre, reversos, comprobantes e historial.

## Reglas y alcance

El catálogo importado no contiene una matriz de reglas de cálculo aprobada. Al instalar esta mejora no se inventan porcentajes, condiciones de auxilios, retenciones, exoneraciones ni reglas del régimen laboral. Se debe definir la matriz aplicable a la empresa y a la vigencia antes de usar los resultados reales. La propuesta de días/bases es una ayuda de captura configurable mediante su revisión, no una validación normativa.

El motor continúa identificando los resultados como cálculo interno. Esta mejora permite preparar, calcular y comparar los registros; no habilita transferencias bancarias, PILA o transmisiones electrónicas oficiales. El CSV mensual entrega resultados consolidados, no un archivo de dispersión bancaria.

Los maestros compartidos y la organización institucional conservan su ubicación. La instalación solo utiliza las bases de trabajo configuradas y no consulta ni modifica la instancia externa.

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --preparar-nomina-mensual
dotnet run --project Tests/NominaMensual -- .
```

La prueba utiliza registros temporales y verifica quincenas, ingreso parcial en febrero, descuentos y novedades, concurrencia, reversión del lote, resultados sustituidos, exportación, autenticación y antifalsificación. Para revisión visual, el modo `--servir` mantiene las fichas ficticias hasta cerrar el host; `Tests/NominaMensual/Interfaz.cjs` verifica escritorio y móvil con Chromium mediante CDP, sin dependencias npm. La sesión temporal se elimina al terminar el host.

La configuración del régimen privado y las novedades de 2027 se describen en [Nómina privada 2027](Nomina-Privada-2027.md). Incluye mínimos por vigencia, transporte, salud por rangos y validación del tratamiento tributario.
