# Importación del origen de nómina remoto

Origen autorizado: `26.1.90.101\SRVCCVC`. La base se toma de la conexión protegida existente, sin nombres físicos incrustados en el proyecto. La extracción usa `ApplicationIntent=ReadOnly` y envía exclusivamente sentencias `SELECT` a una lista cerrada de tablas y vistas. No instala objetos, ejecuta procedimientos ni modifica datos en la instancia de origen ni en ninguna de sus bases. No consulta usuarios, contraseñas ni tablas de seguridad. `nomina_externa` es un identificador lógico de procedencia en SIGAV, no una base que deba crearse ni renombrarse en el servidor de origen.

Los datos se leen completos antes de iniciar la incorporación. Todas las escrituras se ejecutan mediante procedimientos en `sigavNomina`, con permisos de creación de empleados, contratos y catálogos, transacción y auditoría. La empresa utilizada es la única organización institucional disponible desde Configuración; no se importa una segunda ficha empresarial.

## Datos operativos

- Empleados por tipo y número de identificación. Las coincidencias existentes se conservan.
- Cargos, centros de costo y de trabajo, unidades, vinculaciones, tipos contractuales, EPS, pensiones, cesantías, ARL, cajas, bancos, medios de pago, profesiones e incapacidades. Las colisiones de código con diferente nombre usan una referencia ORIGEN separada; no se sustituyen los catálogos existentes.
- Solo contratos activos (`deshabilitar=0`) y sin fecha de liquidación, con salario, jornada mensual, fechas, afiliaciones y cuenta bancaria. El filtro se aplica tanto en el SELECT del origen como en el procedimiento de SIGAV. La periodicidad proviene del parámetro `tipo_de_nomina` del origen. `modalidad_de_remuneracion=1` corresponde a integral; `tipo_de_salario` representa fijo/variable y se conserva en la referencia original. Las cuentas `1` y `2` corresponden a ahorros y corriente. Estas equivalencias se contrastaron con los procedimientos del origen de nómina.
- La fecha de vencimiento `1900-01-01` utilizada por ORIGEN se interpreta como ausencia de fecha final, sin modificar el registro original. Los contratos retirados no se incorporan al maestro ni a la categoría de contratos importados. Las inconsistencias de contratos activos quedan pendientes para conciliación.
- Conceptos por código y parámetros anuales completos, con los valores de salario mínimo, auxilio, UVT y porcentajes registrados en origen. No se sobrescriben vigencias ni conceptos existentes ni se certifica su aplicación normativa.

## Históricos y consulta

`NmRegistroOrigen` conserva el registro original completo, servidor, base, tabla, identificador, fecha, actor, lote, correspondencia en SIGAV y estado de incorporación. Incluye configuraciones, conceptos por contrato, distribuciones de costos, cambios contractuales y salariales, afiliaciones, periodos, resultados por empleado y concepto, préstamos y cuotas, vacaciones, provisiones, parafiscales, retenciones, acumulados y pagos históricos.

Se consulta desde **Nómina → Información importada del origen de nómina**, con filtros por categoría y detalle de cada registro. Los contratos incorporados también están en **Nómina → Contratos**. El histórico no se transforma en periodos abiertos, descuentos nuevos, pagos, reservas de saldo ni reglas ejecutables. Las fórmulas del origen se conservan como datos de referencia.

Las tablas sin identificador simple, como los acumulados de `saldos_para_liquidacion`, se conservan mediante claves de contenido para distinguir sus registros de referencia. La información ya capturada no se sobrescribe con una lectura posterior; cambios posteriores requieren conciliación explícita. El reprocesamiento local reevalúa pendientes usando la extracción conservada.

## Ejecución

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --importar-origen-remoto
```

La conexión protegida requiere ejecutarse con la cuenta de Windows que la configuró. El resumen sin datos personales queda en `artifacts/origen-remoto/resultado.json`. Para reevaluar la extracción existente sin volver a acceder al origen:

```powershell
dotnet run --project SigavCCV.csproj -- --reprocesar-origen-local
```

Validaciones locales, sin cambios en ORIGEN:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/OrigenRemoto/Validar.ps1
dotnet run --project Tests/BaseNomina -- .
```

Carga ajustada a la solicitud de solo activos: 100 contratos activos incorporados, sin contratos inactivos ni pendientes históricos; 140 empleados asociados, de los cuales 40 nuevos y 100 previamente registrados; 263 catálogos nuevos, 2 vigencias y 34.728 registros conservados en 50 categorías. Se retiraron los 41 contratos inactivos de la primera carga y las 44 referencias contractuales inactivas, dejando sus registros anteriores en auditoría. El procedimiento `usp_Nm_ExcluirContratosInactivosOrigen` realiza esta corrección únicamente sobre registros importados, y rechaza retirar contratos con movimientos asociados.
