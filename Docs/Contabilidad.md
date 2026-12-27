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
