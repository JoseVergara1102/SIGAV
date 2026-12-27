# SismaSalud: estudio de procesos para integrar Inventario y Contabilidad en SIGAV

Estudio del 25-12-2026, de solo lectura, sobre el código activo (`SismaSalud/ips`) y las bases de la instancia local. No se modificó SismaSalud ni ninguna base de datos.

**Alcance.** Se mapeó la arquitectura completa y se siguió en el SQL instalado el circuito salud → inventario → contabilidad. Los procesos clínicos se describen a nivel funcional (menú, servicios PHP, tablas). No se leyó línea a línea cada uno de los cerca de 2.000 procedimientos ni se ejecutaron operaciones. Lo no comprobado está en la sección 9.

## 1. Conclusión

SismaSalud no contiene la contabilidad ni el inventario valorizado: los **consume** de motores separados, `SismaInventario` y `SismaContabilidad`, mediante vistas y procedimientos. La integración con SIGAV puede apoyarse en esa frontera ya existente, sin tocar las pantallas clínicas.

```mermaid
flowchart LR
  subgraph Asistencial
    SS[(SismaSalud<br/>PHP ips)]
  end
  subgraph Suite administrativa .NET Core 3.1
    INV[(SismaInventario)]
    CON[(SismaContabilidad)]
    NOM[(Sisma_Nomina)]
    SEG[(SismaSeguridadActual)]
  end
  FE[(Sisma_FacturacionElectronica)]
  SS -->|consumos, devoluciones, traslados| INV
  INV -->|asiento por documento| CON
  SS -->|facturas, recibos, radicación, glosas| CON
  NOM -->|nómina, provisiones, parafiscales| CON
  SS --> FE
  CON --> FE
  SEG -->|usuarios, empresas, unidades| INV
  SEG --> CON
  SIGAV[(SIGAV .NET 10<br/>SigavSeguridad / sigavnomina)] -. futuro .-> CON
  SIGAV -. futuro .-> INV
```

## 2. Bases y aplicaciones

| Base | Función | Tablas (con datos) | Procedimientos T-SQL |
|---|---|---:|---:|
| SismaSalud | Asistencial y facturación | 1.887 (635) | 2.049 |
| SismaInventario | Compras, existencias, lotes, costo | 158 (83) | 211 |
| SismaContabilidad | Contabilidad, cartera, tesorería, costos | 182 (68) | 384 |
| Sisma_FacturacionElectronica | DIAN, RADIAN, documento soporte | 69 (55) | 127 |
| Sisma_Nomina, SismaSeguridadActual | Nómina; usuarios y empresas | — | — |

- SismaSalud: PHP + SQL Server. Aplicación activa `ips`; `ips2` e `ipsOLD` son copias. Hay muchos archivos y procedimientos con sufijos `OLD`, `_2`, fechas o nombres: comprobar siempre cuál se invoca.
- Inventario y Financiero: solución recuperada por descompilación en `wwwroot/SismaSeguridad_Actual_2` (ver su `docs/conocimiento`). No hay fuentes originales. **La lógica de negocio está en SQL**, no en C#.
- Las copias locales tienen cortes distintos: inventario y contabilidad llegan al 13-11-2026; SismaSalud, a comienzos de diciembre. No comparar totales posteriores al 13-11.

## 3. Procesos de SismaSalud

| Proceso | Qué hace | Tablas principales | Impacto en inventario / contabilidad |
|---|---|---|---|
| Configuración | Maestros, sedes, puntos de atención, parámetros, permisos, unidades funcionales | `parametrosGenerales`, `sis_costo`, `puntoAtencion`, `Ufuncionales`, `sis_menu` | Mapeos de bodega, centro de costo, cuentas y fuentes |
| Contratación | Contratos, tarifas, topes, PGP, capitación | `contratos`, `sis_empre`, `sis_proc` | Cuentas de radicación, capitación, notas y reversión por contrato |
| Citas y quirófanos | Agenda, confirmación, cupos por contrato, cirugías | `citas`, `programacion_medico_detalle`, `cirugias` | Canastas quirúrgicas y cargos |
| Admisión y censo | Ingreso, estudio, camas, traslados, corte de pacientes | `sis_paci`, `ingresos`, `ingresos_deta`, `sis_maes`, `sis_cama` | Abre la cuenta que recibirá los cargos |
| Historia clínica | Triage, evolución, órdenes, epicrisis, consentimientos, IHCE/RDA | `hcingres`, `detalleshc_AAAA`, `ordenes`, `orden_med` | La orden médica origina el pedido a farmacia |
| Enfermería | Dosis, administración, insumos, devoluciones, notas | `dosis_orden_med`, `movStock`, `orden_enfer` | Origina devoluciones y cargos |
| Farmacia | Pedidos, despacho, traslado, consumo, devolución | `Documento`, `Documento_Item`, `Documento_Paciente` | **Principal puente con inventario** |
| Paraclínicos | Laboratorio e imágenes, resultados | `ordenes_detalle` | Cargos e insumos |
| Facturación | Cargos, liquidación, cierre, agrupación, FE, RIPS | `sis_deta`, `sis_maes`, `sis_deta_cuenta` | Ingreso, cartera, autorretención |
| Caja | Copagos, anticipos, devoluciones, cuadre | `pagos` | Recibos de caja |
| Auditoría y glosas | Radicación, glosa, respuesta, conciliación, notas | `glosas_radicadas`, `GlosasRadicadasConceptos`, `Transac_Radicacion` | Reclasifica cartera y reconoce aceptaciones |
| EPS, PyP, dietas, vacunación, PQRS, informes | Complementarios | varias | Sin puente contable propio identificado |

Conceptos que no deben confundirse: `ingresos.id` (episodio), `sis_maes.con_estudio` (cuenta/plan facturable), `citas.id_sede` (punto de atención) y `$_SESSION['id_sede']` (sede institucional).

## 4. Circuito de inventario

### Flujo

```mermaid
flowchart TD
  A[Orden médica / canasta / solicitud] --> B[Solicitud: Documento tipo 4, 11, 17 o 21]
  B --> C[spDocumentoZS EnviarInventario]
  C -->|tipo 10| T[spTrasladoSismaInventario]
  C -->|tipos 9, 18| S[spConsumoSismaInventario]
  C -->|tipos 12, 20| D[spDevConsumoSismaInventario]
  T --> TI[SismaInventario.Sp_traslado_bodega]
  S --> SI[SismaInventario.Sp_salida_mercancia]
  D --> SI
  SI --> K[salida / salida_detalle / existencia / costo]
  SI --> N[Sp_NotaContable] --> CC[(cabecera + causacion)]
  S --> F[Cargo en sis_deta] --> G[Factura]
```

### Contratos que SismaSalud invoca en SismaInventario

| Envoltorio en SismaSalud | Procedimiento destino | Operación |
|---|---|---|
| `spConsumoSismaInventario` | `Sp_salida_mercancia` | `Generar_salida` |
| `spRevertirConsumoSismaInventario` | `Sp_salida_mercancia` | `Anular` |
| `spDevConsumoSismaInventario`, `spDevAprovechamientoSismaInventario` | `Sp_salida_mercancia` | `Generar_Devolucion_Multiple` |
| `spRevertirDevConsumoSismaInventario` | `Sp_salida_mercancia` | `Anular_Devolucion_Salida` |
| `spTrasladoSismaInventario` | `Sp_traslado_bodega` | `Generar_traslado` |
| `spRevertirTrasladoSismaInventario` | `Sp_traslado_bodega` | `Anular` |
| `spSolTrasladoSismaInventario` | `Sp_solicitud_traslado` | `Generar_traslado` |
| `spSolConsumoSismaInventario` | `Sp_Solicitud_consumo` | `Guardar` |

El detalle viaja en XML `Root/grilla`. La respuesta esperada es una fila `Tipo, Mensaje, numc, id`, con `Tipo='success'`. El id devuelto vuelve a `Documento.cons_zeus_inven`, y la salida guarda `id_fuente_salud='CD'` y `numero_referencia_salud=Documento.id`: esa es la **llave de trazabilidad**.

Lecturas mediante vistas de SismaSalud: `ArticulosZI` (usada por unos 100 procedimientos), `ExistenciasSisma`, `ExistenciasSismaDevolucion`, `BodegaSisma`, `FuentesInventario`, `ConceptosInventario`, `UndNegocios`, `costo_articulo`, `comprasInventario`.

### Reglas observadas

- Costo promedio por artículo, con costo de consignación aparte. Sin costo conocido, las vistas devuelven 1.
- Lote y vencimiento forman parte de la identidad de la existencia. `existencia` guarda **movimientos**: el saldo es la suma, no una fila.
- Se valida periodo abierto por módulo en `calendario`.
- Todo ocurre en **una transacción entre bases de la misma instancia**: si falla inventario o contabilidad, falla el despacho clínico.
- El consumo contabiliza al generarse. **Los traslados no contabilizan** (parámetro en 0).
- Modo de costo configurado: bodega × grupo. Cuenta de inventario según el grupo del artículo; centro de costo según la bodega.
- Procesos propios del motor, sin intervención de SismaSalud: solicitud, cotización y orden de compra; entrada, consignación y remisión; devolución a proveedor; ajustes, conteo físico, préstamos, vencimientos y kardex.

## 5. Circuito contable

`Sp_NotaContable` (`Guardar` / `Anular`) es la **puerta única de los asientos integrados**: la usan salud, inventario y procesos internos. Recibe cabecera y detalle XML; valida periodo, cuentas, auxiliares, bases y duplicados (`Sp_ValidarDatos`); numera por tipo documental y graba `cabecera` + `causacion`. Débito positivo y crédito negativo en un solo campo `transaccion`.

| Hecho | Origen | Tipo doc. | Asiento observado en 2026 (resumen) |
|---|---|---|---|
| Factura | `ContabilizarFactSisma` | FE | Db cartera por radicar 130125 / Cr ingresos 41xx; autorretención 131407 / 220114; cruza anticipos 250208 |
| Reversión de factura | ídem, `ANULACION` | DV | Inverso, con documento nuevo |
| Recibo de caja | `contabilizarRecibo` | 01 | Db caja 110101 / Cr depósitos 250208 |
| Radicación | `SpRadicacionDeFacturas` | 16 | Db radicada 130126 / Cr por radicar 130125 |
| Radicación y respuesta de glosa | `SpMovimientosContablesGlosas` | 19, 20 | Reclasificación de cartera; aceptación a 8303 |
| Consumo | `Sp_salida_mercancia` | 30 | Db costo 6101xx / Cr inventario 1401xx |
| Devolución en consumo | ídem | 31 | Inverso |
| Compra / consignación | entradas de inventario | 34, 51, 53, RF | Db inventario 1401xx / Cr proveedores 2106010601 o puente de remisionados 2106010603; retenciones 2201 |
| Nómina, provisiones, parafiscales | nómina | 12, 28, 29 | Db costo 61 y gasto 51 / Cr pasivos 23 |
| Depreciación | contabilidad | DA | Db 5118 / Cr 1503 |

Trazabilidad: `cabecera.id_fuente_salud` + `numero_referencia_salud` (FA, RC, RD, RDG, RG, CD y sus reversos `RV*`). Las devoluciones en consumo (31) **no** llevan esa referencia en contabilidad; hay que seguirlas por inventario.

Funciones propias de contabilidad: cuentas por pagar, egresos, recaudos, conciliación bancaria, cartera por edades, deterioro, diferidos, distribución de costos, exógena, Circular 030, documento soporte, RADIAN, estados financieros y cierre anual. No todas se usan: ver [la ampliación](SismaSalud-Compras-Cartera-Tesoreria.md).

Saldos: `saldo_general` = `saldo_general_acumulado` + `causacion`. Los periodos `AAAA00` son **aperturas anuales y no se suman entre sí**; el saldo de un año es su apertura más sus movimientos.

## 6. Volumen y calidad comprobados

| Control | Resultado |
|---|---|
| Documentos contables 2026 (hasta 13-11) | Unas 29.900 facturas, 29.800 consumos, 6.800 recibos, 6.600 devoluciones |
| Cabeceras descuadradas | 0 |
| Salidas de inventario sin asiento | 0 de 83.422 |
| Salidas de salud sin su `Documento` origen | 0 |
| Entradas sin asiento | 2 de 3.562 (bonificaciones); aparte, 120 saldos iniciales de remisiones |
| Envíos de consumo/devolución registrados sin éxito | 0. El registro se escribe con la operación: un fallo revertido puede no quedar anotado |
| Inventario valorizado frente a cuentas 14 | Diferencia total cercana al 0,05 %. Por cuenta: medicamentos −4,5 %, material +0,2 %, laboratorio +12 % |
| Saldos negativos artículo-bodega-lote | 4 combinaciones |
| Códigos de artículo | 384 códigos repetidos (1.287 artículos): usar `id`, no `codigo`, como llave |
| Terceros | 10.360, sin números repetidos |

La diferencia de inventario es aproximada: valora existencias al último costo promedio. Las diferencias por cuenta se compensan entre sí, lo que sugiere clasificación por grupo; contabilidad debe confirmarlo.

## 7. Punto de partida en SIGAV

- En `Models/ModulosSigav.cs`, **Inventario** (`inv`) ya figura como disponible y **Contabilidad** (`con`) como próxima etapa (revisado el 25-12-2026).
- Reutilizable: seguridad, permisos, auditoría, sedes y dependencias, colaboradores, y el patrón de Nómina (base propia, procedimientos, bloqueo de `SaveChanges`).
- `NmMapaContable` y `NmAsientoInterno` ya modelan el asiento de nómina, pero están vacíos y sin conexión a contabilidad.
- `AfProveedor` y `AfRepuesto` son locales de Activo Fijo: deben enlazarse con terceros y artículos, no duplicarse.

| SIGAV | Sisma | Llave propuesta |
|---|---|---|
| Dependencia | `Centro_Costo` | Tabla de equivalencias; no son iguales |
| Sede | Unidad de negocio / centro de operación | Id explícito (hoy hay una unidad activa) |
| Colaborador, proveedor | `Terceros` | Tipo + número de identificación |
| Repuesto | `articulos` | `id`, no `codigo` |
| Usuario | Usuario de SismaSeguridad | Mapeo explícito; hoy salud usa un usuario por defecto |

## 8. Ruta propuesta

La recomendación es **convivir primero y reemplazar después**. SismaSalud ya elige proveedor con el parámetro `inventario_contabilidad` (`SISMA`, `ZEUS`, `GENERAL`) y ubica las bases en `bd_interfaces_zeus`; ese punto permitiría un relevo futuro.

1. **Consulta.** SIGAV lee existencias, kardex, vencimientos, cartera, balances y trazabilidad paciente → consumo → asiento. Cuenta SQL de solo lectura. Incluye tablero de conciliación diaria.
2. **Maestros.** Equivalencias de centros de costo, terceros, artículos, bodegas y usuarios; definir el dueño de cada dato.
3. **Nómina → contabilidad.** Primera escritura: pocos comprobantes al mes (tipos 12, 28 y 29), fáciles de verificar. Vía `Sp_NotaContable`, con llave de idempotencia.
4. **Activo fijo.** Depreciación y bajas; repuestos contra inventario.
5. **Inventario operativo en SIGAV.** Compras, entradas, conteos y ajustes con interfaz nueva sobre el motor actual.
6. **Relevo de motores, si se decide.** SIGAV implementa los contratos de las secciones 4 y 5 y opera en paralelo hasta conciliar al menos un cierre mensual.

Reglas técnicas: no insertar directamente en `causacion`, `cabecera`, `existencia` ni `costo`; usar los procedimientos. Cada documento necesita llave única de origen. Corregir con reversos, no borrados. No volver a contabilizar lo que Sisma ya contabiliza. Decidir si un fallo contable debe seguir bloqueando el despacho clínico.

## 9. Pendientes y riesgos

- **Por decidir:** convivencia permanente o reemplazo; dueño de terceros y artículos; mapeo de centros de costo; si los traslados deben contabilizarse; fecha de corte y migración de saldos.
- **Por comprobar en producción:** versiones instaladas de los procedimientos. El estudio usó copias locales.
- **Menús sin código local:** `Nueva Farmacia` y `Censo Enfermería` apuntan a `public/sismaphp`, que no está en esta copia. Si se usan en producción, son otra entrada a inventario por estudiar.
- **Nómina local** apunta a `SismaContabilidad_test`. Verificar el destino real antes de integrar.
- **Suite administrativa sin fuentes originales** y sobre .NET Core 3.1, sin soporte: argumento a favor del relevo gradual.
- **Seguridad:** hay 26 notas de rescate de ransomware (`HOW TO RECOVER ENCRYPTED FILES.TXT`) dentro de `ips`. Pueden ser restos antiguos; confirmar si el incidente se cerró. SIGAV se conecta como `sa`: usar cuentas con permisos mínimos antes de integrar.
- **Datos sensibles:** `xml_salud` y los registros de envío contienen datos de pacientes; restringirlos en las consultas de SIGAV.

## 10. Referencias

- [SismaSalud-Compras-Cartera-Tesoreria.md](SismaSalud-Compras-Cartera-Tesoreria.md): ampliación de compras, entradas, cartera y tesorería.
- [SismaSalud-Facturacion-Radicacion-Glosas.md](SismaSalud-Facturacion-Radicacion-Glosas.md): ampliación de facturación, radicación y glosas.
- [SismaSalud-Farmacia-Consumos-Traslados.md](SismaSalud-Farmacia-Consumos-Traslados.md): ampliación de farmacia, consumos y traslados.
- [SismaSalud-Caja-Honorarios-Nomina.md](SismaSalud-Caja-Honorarios-Nomina.md): ampliación de caja, honorarios médicos y nómina.
- [SismaSalud-Contabilidad-Activos-Presupuesto.md](SismaSalud-Contabilidad-Activos-Presupuesto.md): ampliación de contabilidad, activos fijos y presupuesto.
- [SismaSalud-Citas-Admisiones-Historia.md](SismaSalud-Citas-Admisiones-Historia.md): ampliación de citas, admisiones e historia clínica.
- [SismaSalud-Cirugia-Enfermeria-Laboratorio-Imagenes.md](SismaSalud-Cirugia-Enfermeria-Laboratorio-Imagenes.md): ampliación de cirugía, enfermería, laboratorio e imágenes.
- [SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md](SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md): ampliación de contratos, tarifas, autorizaciones y reportes.
- [SismaSalud-Seguridad-Usuarios-Permisos-Auditoria.md](SismaSalud-Seguridad-Usuarios-Permisos-Auditoria.md): ampliación de seguridad, usuarios, permisos y auditoría (documento sensible).
- [SismaSalud-Interfaces-RIPS-Facturacion-Electronica.md](SismaSalud-Interfaces-RIPS-Facturacion-Electronica.md): ampliación de interfaces, RIPS y facturación electrónica.
- [SismaSalud-Inventario-Costos-Cierres.md](SismaSalud-Inventario-Costos-Cierres.md): ampliación de inventario, costos y cierres contables.
- [SismaSalud-Parametros-Maestros-Configuracion.md](SismaSalud-Parametros-Maestros-Configuracion.md): ampliación de parámetros, maestros y configuración general.
- [SismaSalud-Reportes-Indicadores-Tableros.md](SismaSalud-Reportes-Indicadores-Tableros.md): ampliación de reportes, indicadores y tableros gerenciales.
- [SismaSalud-Autorizaciones-Referencia-Contrarreferencia.md](SismaSalud-Autorizaciones-Referencia-Contrarreferencia.md): ampliación de autorizaciones, referencia y contrarreferencia.
- [SismaSalud-Propuesta-Integracion-Inventario.md](SismaSalud-Propuesta-Integracion-Inventario.md): propuesta de integración con SIGAV Inventario (sin implementar).
- [SismaSalud-Integracion-Inventario-Fases-0-y-1.md](SismaSalud-Integracion-Inventario-Fases-0-y-1.md): detalle de las fases 0 y 1.
- `SismaSalud/MEMORIA_PROYECTO.md` y `SismaSalud/Database/Documentacion` (Citas, Contratos, SISDIS).
- `SismaSeguridad_Actual_2/docs/conocimiento` (Financiero, Inventario, Nómina, Activo Fijo).
- `SismaSalud/Interface General Asistencial.txt`: antecedente de la interfaz con otro ERP.
- En SIGAV: `Docs/Nomina-Gestion-SQL.md` y `Docs/Nomina-OrigenRemoto.md`.
