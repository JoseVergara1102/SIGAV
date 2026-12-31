# SIGAV Contabilidad

Módulo contable propio sobre la base `SigavContabilidad`. Los usuarios, los permisos y el menú siguen en `SigavSeguridad`.

La revisión funcional, las correcciones de filtros y las nuevas pantallas de validación y equivalencias se detallan en [Revisión de Contabilidad e integración](Contabilidad-Revision.md).

## Estado del libro

El parámetro **Libro oficial** nace en «No»: el libro oficial sigue en el sistema de origen y SIGAV trabaja en paralelo. En ese estado los comprobantes importados son de solo lectura y no se pueden reversar desde SIGAV. La decisión de pasar a «Sí» y la fecha de corte son de Contabilidad.

## Preparar y cargar

```
dotnet SigavCCV.dll --preparar-contabilidad
dotnet SigavCCV.dll --cargar-contabilidad --origen <base> --nit <nit>             (simulación, se revierte)
dotnet SigavCCV.dll --cargar-contabilidad --origen <base> --nit <nit> --aplicar   (guarda)
```

- La cadena es `SigavContabilidadContext` en `appsettings.json` y `appsettings.Development.json`.
- `--preparar-contabilidad` se puede repetir: no borra datos.
- El origen solo se lee. La carga compara número de movimientos, débitos y neto por mes y cuenta. Con una sola diferencia no se guarda nada.
- Al repetirla agrega los documentos nuevos y reemplaza los que cambiaron en el origen. No toca los registros hechos en SIGAV.
- No se cargan nombres de pacientes: los textos de recibos, glosas y ajustes se reemplazan por uno genérico y los auxiliares de copagos conservan solo el código.
- Un tercero repetido en el origen se conserva como dos registros; el segundo lleva el sufijo `-DUP`.

## Estructura

| Archivo | Contenido |
|---|---|
| `Database/Contabilidad.sql` | Tablas `Cn*`, saldos indexados, protección del libro |
| `Database/ContabilidadProcesos.sql` | Comprobantes, tesorería, causación, cierres, diferidos, conciliación, catálogos |
| `Database/ContabilidadIntegracion.sql` | Hechos de otros módulos y reglas |
| `Database/ContabilidadCarga.sql` | Carga histórica y control |
| `Database/ContabilidadConsultas.sql` | Pantallas e informes |
| `Database/ContabilidadNavegacion.sql` | Menú y permisos `con.*` |

## Reglas

- `CnMovimiento` no admite cambios ni borrados. Un comprobante contabilizado se corrige con una reversión con motivo.
- El valor es positivo en débito y negativo en crédito; cada documento suma cero.
- El número se asigna al contabilizar, no al guardar el borrador.
- Cuentas por cobrar y por pagar exigen documento; ingresos, costos y gastos, centro; impuestos y retenciones, base y tasa.
- Un abono no puede superar el saldo del documento.
- Un mes se cierra solo sin borradores, hechos ni meses anteriores pendientes. El cierre anual exige los doce meses cerrados.

## Contabilización de nómina

`Contabilidad → Registro contable → Contabilización de nómina` (`con.nomina`). Todas las consultas salen de `usp_Cn_Nomina` (`Database/ContabilidadNomina.sql`), que no modifica datos. Recibir y contabilizar usan `usp_Cn_TraerHechos` y `usp_Cn_ProcesarHechos`.

- **Recepción:** cada quincena con Nómina (12), Provisiones (28) y Parafiscales (29), su comprobante y la diferencia con el libro.
- **Movimientos, Resumen y Costo de personal:** usan las líneas del libro si el documento está contabilizado y las preparadas por Nómina si no. No suman comprobantes reversados.
- **Saldos por pagar:** solo el libro, con todos los movimientos de los pasivos que usa Nómina, incluidos pagos y ajustes manuales.
- **Revisión:** cuentas, centros, terceros, base, periodo, cuadre y diferencias. No confirma si la cuenta de un concepto es la adecuada.

Para revisar un caso en la base: `EXEC dbo.usp_Cn_Nomina @UsuarioId=<id>,@Vista=N'Revision',@Desde=202612,@Hasta=202612`.

## Programación de pagos

`Contabilidad → Registro contable → Programación de pagos` (`con.pagos`). Script: `Database/ContabilidadPagos.sql`.

- **Tablas:** `CnProgramacion` (fecha, caja o banco, medio, tope) y `CnProgramacionDetalle` (documentos y valor a pagar).
- **Procesos:** `usp_Cn_GuardarProgramacion` y `usp_Cn_ProcesarProgramacion` (Aprobar, Devolver, Anular, Retirar, Pagar). Consultas: `usp_Cn_Pagos`.
- **Estados:** En preparación, Aprobada, Parcial, Pagada y Anulada. Parcial y Pagada se deducen de los egresos contabilizados; si se reversa un egreso, sus documentos vuelven a quedar por pagar.
- **Disponible:** saldo del documento menos lo programado en otros lotes sin pagar (`fn_Cn_PorPagar`).
- **Pago:** un egreso contabilizado por proveedor, con el tipo del parámetro `TipoPago`. Si uno falla, no se registra ninguno.
- **Alcance:** cuentas de tipo «Por pagar» con documento de referencia. La nómina se paga desde su módulo. Los anticipos, descuentos y retenciones al pagar se registran en Recaudos y pagos. No genera archivo plano para el banco.
- **Errores:** quedan en `CnAuditoria` con `Entidad='Programacion'` y `Operacion='Error'`.

## Monitor RADIAN (primera etapa)

Lee el buzón donde llegan las facturas electrónicas y las muestra. **No envía nada a la DIAN**: no hay acuse, recibo, aceptación ni reclamo.

- **Buzón**: se configura en Monitor RADIAN / Configurar buzón (IMAP). La contraseña se cifra con DataProtection y nunca vuelve a la pantalla ni pasa por la auditoría. Gmail exige contraseña de aplicación; Microsoft 365 no admite contraseña por IMAP y requeriría OAuth2, que no está incluido.
- **Lectura**: `RadianWorker` revisa cada minuto si toca leer, según el intervalo. La carpeta se abre en modo de solo lectura: no se marca, mueve ni borra ningún correo. Los que no traen ZIP o XML no se guardan. Se avanza correo por correo, así que un corte continúa donde quedó.
- **Registro**: `usp_Cn_RadianRecibir` interpreta el XML UBL y guarda una sola vez cada CUFE con artículos, impuestos, XML y PDF.
- **Estados** (`vw_Cn_Radian`, calculados): *Por revisar* (otro NIT, sin validación de la DIAN, no aprobada, validación de otro documento o CUFE con formato extraño), *Causada* (hay un movimiento por pagar contabilizado con ese proveedor y número), *Nota recibida* y *Recibida*. No se recalcula el CUFE ni se consulta la DIAN: la validación es la que viene en el archivo.
- **Simulación**: solo las facturas con `Ficticia=1` muestran botones de eventos (`usp_Cn_RadianSimular`): acuse, recibo y aceptación o reclamo. Se guardan en `CnRadianEvento`, que solo admite registros simulados. Las reales se rechazan en la base. `usp_Cn_RadianQuitarFicticias` retira todo lo ficticio.
- **Errores**: pestaña Correos revisados. En la base:

```sql
SELECT * FROM CnRadianRecepcion WHERE Estado=N'Error' ORDER BY Id DESC;
SELECT UltimaLectura,UltimoResultado,UltimoError FROM CnRadianBuzon;
SELECT * FROM CnAuditoria WHERE Entidad LIKE N'Radian%' AND Operacion=N'Error' ORDER BY Id DESC;
```

Pruebas, siempre sobre la copia `(localdb)\SigavEnsayo`: `ContabilidadTests --radian`; para la interfaz, `--interfaz --copia --con-buzon` y `node Tests/Contabilidad/EjecutarInterfaz.cjs --radian`.

## Contrato de integración

`usp_Cn_RecibirHechos @UsuarioId, @Paquete` recibe una lista JSON. También se puede pegar en **Integración**.

```json
[{"Origen":"Asistencial","Hecho":"FA","Clave":"CCV123","Fecha":"2026-11-10",
  "Tercero":{"Tipo":"NIT","Identificacion":"900000001","Nombre":"Entidad pagadora"},
  "Detalle":"Factura CCV123",
  "Componentes":[{"Componente":"Servicio","Clave":"01","Valor":150000,"Centro":"1105",
                  "DocRef":"CCV123","FechaRef":"2026-11-10","Vence":"2026-12-10"}]}]
```

- `Origen` + `Hecho` + `Clave` identifican el hecho. Repetirlo no duplica nada; con otros datos se rechaza si ya fue contabilizado.
- La carga histórica guarda la misma clave (`Asistencial|FA|…`), así que un hecho que ya está en el libro queda «Omitido».
- `Reversa` lleva la clave original en las anulaciones.
- La regla decide las cuentas por componente y clave. Un componente puede enviar `Cuenta` y `Lado` si ya las conoce, como hace Nómina.
- No se deben enviar nombres de pacientes, diagnósticos ni datos clínicos: basta el número del documento.

| Hecho | Significado | Documento |
|---|---|---|
| FA / RVFA | Factura / anulación | FE / DV |
| RC / RVRC | Recaudo / anulación | 01 / ANR |
| RD / RVRD | Radicación / anulación | 16 / 36 |
| RDG / RVRDG | Glosa / reversión | 19 / 101 |
| RG / RVRG | Respuesta de glosa / reversión | 20 / 100 |
| CD | Costo de despachos | 30 |
| NC | Nota crédito | 11 |

Las reglas asistenciales nacen **sin cuentas**. Contabilidad debe definirlas antes de activar la conexión. Un hecho sin cuenta queda en «Error» con la explicación y no se contabiliza.

## Pruebas

```
dotnet run --project Tests/Contabilidad -- .              (todo se revierte)
dotnet run --project Tests/Contabilidad -- . --interfaz   (sitio en 5220)
node Tests/Contabilidad/EjecutarInterfaz.cjs              (abre Chrome de prueba y cierra el sitio al terminar)
```

## Límites

- No incluye presupuesto, facturación electrónica, reportes a Supersalud ni cálculo de depreciación.
- La exógena es preparatoria: hay que asociar las cuentas y validar formatos y topes con la resolución vigente.
- Las tarifas de retención se configuran en Conceptos de compra; no vienen precargadas.
- El certificado de retenciones se debe revisar contra lo declarado y consignado.
