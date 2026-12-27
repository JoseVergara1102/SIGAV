# SismaSalud: interfaces, RIPS y facturación electrónica

Fecha del estudio: 25-12-2026. Solo lectura sobre el código activo de `ips` y las bases locales. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md) y a [SismaSalud-Facturacion-Radicacion-Glosas.md](SismaSalud-Facturacion-Radicacion-Glosas.md).

Sin importes, credenciales, direcciones de servidores ni datos de pacientes. Salvo indicación, las cifras son de 2026.

## 1. Idea central

SismaSalud se comunica de dos maneras:

- **Hacia dentro** (contabilidad e inventario): llamadas directas entre bases, en la misma operación. Si falla el destino, falla la operación completa.
- **Hacia fuera** (DIAN, Ministerio, historia clínica interoperable, laboratorio): colas o servicios web, con respuesta posterior.

Las primeras son sólidas. En las segundas, **el estado guardado no siempre refleja lo que respondió la entidad**. SIGAV no debe tomar «Enviada» o «Procesado Correctamente» como prueba suficiente.

## 2. Recorrido de una factura

```mermaid
flowchart LR
  A[Cierre de cuenta] --> B[Asiento contable]
  A --> C[Cola de factura electrónica]
  C --> D[Servicio local de envío]
  D --> E[DIAN: CUFE]
  E --> F[Correo al pagador]
  E --> G[RIPS en JSON]
  G --> H[Validador del Ministerio: CUV]
  H --> I[Radicación]
  I --> J[Glosa o reversión]
  J --> K[Nota crédito electrónica]
  K --> L[RIPS de la nota]
```

## 3. Facturación electrónica

### Cómo funciona

1. `SpEnviarFacturaElectronica` (salud) arma los datos y exige que los ítems sumen lo mismo que la factura.
2. `SpAlimentarColaFacturacionElectronica` valida resolución, municipio y tipo de persona, y deja el documento «Pendiente».
3. `JobEnvioDocumentosElectronicos` toma facturas pendientes con menos de 5 intentos; otro proceso toma las notas, y solo si la factura de origen ya está «Enviada».
4. `SpEnviarDocumento` crea el XML y llama a un servicio web local, que se comunica con la DIAN.
5. La respuesta queda en `Procesados`; el estado, en `Informacion_Documentos_Electronicos`.

### Tablas

| Dato | Tabla (`Sisma_FacturacionElectronica`) |
|---|---|
| Documento, estado e intentos | `Informacion_Documentos_Electronicos` |
| CUFE, XML y respuesta | `Procesados` |
| Ítems y pacientes | `ItemsFacturasSalud`, `PacientesPorFactura` |
| Documento soporte | `informacionDocumentoSoporte` |
| Nómina electrónica | `informacion_comprobante_nomina` |

`sis_maes.cufe` está vacío y `facturacion_electronica` (salud) solo tiene datos de 2019: no usarlas.

### Situación encontrada

| Documento (enero–noviembre) | Total | Observación |
|---|---:|---|
| Facturas de salud | 29.905 | 29.901 enviadas, 3 pendientes, 1 rechazada |
| Notas por reversión | 2.253 | Todas enviadas; la mayoría de octubre |
| Notas por conciliación de glosa | 461 | Todas enviadas |
| Documentos soporte | 401 | Todos con código en `Procesados` |
| Nómina individual | 1.105 | Todas enviadas |
| Ajustes de nómina | 101 | **Pendientes desde septiembre** |

### Reproceso de septiembre

De las facturas contabilizadas en julio y agosto, **3.309 tienen fecha electrónica de septiembre**. No parece una emisión tardía: 3.303 ya tenían CUV antes de ese proceso.

La explicación más probable es un reenvío masivo entre el 3 y el 8 de septiembre:

- Cuando se reenvía un documento otro día, `SpEnviarDocumento` **cambia la fecha de emisión a la fecha actual**, rehace el XML y borra el registro anterior de `Procesados`.
- 2.505 recibieron «documento procesado anteriormente», es decir, la DIAN ya las tenía.
- 804 recibieron **«Intente más tarde»**. Aun así quedaron «Enviada» y «Procesado Correctamente».

Esto explica casi todas las facturas sin CUFE: de las 860 del año, 849 son de septiembre y 847 pertenecen a este grupo. Las otras 11 son de julio, con un código interno de error.

**Consecuencia:** para esas facturas, la fecha y el XML locales pueden no coincidir con lo que aceptó la DIAN. En las que quedaron sin CUFE, el código que aparece dentro de su XML tampoco es fiable: el XML se rehízo con la fecha nueva. El dato correcto debe consultarse en la DIAN.

### Otros puntos débiles

- **«Procesado anteriormente» se trata como éxito.** Es razonable, pero de enero a marzo fue la respuesta de casi todas las facturas (7.102 de 8.071). Indica que la primera respuesta se perdía y se reenviaba. Desde abril mejora.
- **Correo de notas crédito:** 18 de 2.715 figuran enviadas al destinatario. En facturas, casi todas. Puede enviarse por otra vía; hay que confirmarlo.
- **Fechas fijas en el código:** el correo de facturas solo toma las emitidas desde el 1-9-2026 (7 anteriores quedaron sin envío) y el proceso de notas solo desde el 1-1-2026. Otra nota está excluida por número.
- **Programación sin confirmar:** los procesos de envío no están programados en el SQL Server local, por lo que no se pudo confirmar su frecuencia real.
- **Bitácora muy grande:** `lista_log` tiene 20,8 millones de filas. Los XML y las respuestas ocupan unos 37 GB.
- **Resolución vigente:** la principal vence el 10-10-2027 y llega al número 160.000. La última factura es la 138.525. Al ritmo de 2026 (unas 30.000 al año), **el rango puede agotarse hacia agosto o septiembre de 2027, antes de vencer**.

## 4. RIPS y CUV

### Cómo funciona

1. `SpRipsJson` (o `SpRipsJsonCapitado`) arma el RIPS a partir de `FevRips` y los cargos, descontando notas crédito.
2. La pantalla `MonitorFev.php` pide a un servicio aparte que encole las facturas y las envíe al validador.
3. El servicio guarda el resultado en `RipsElectronicos.ripsJson`. Ningún procedimiento de SismaSalud escribe allí.

### Situación encontrada

| Control | Resultado |
|---|---|
| Registros de RIPS | 32.862 |
| Con CUV | 32.779 (99,7 %) |
| Rechazados, sin CUV | 83: 47 por factura o CUFE, 27 por valores, 7 por usuario, 2 otros |
| Con CUV pero con notificaciones | 32.702: casi todos pasan con advertencias |
| Facturas electrónicas sin registro de RIPS | 238 |
| Valor RIPS igual a la factura (octubre, evento) | 2.847 de 2.862; en 15 el RIPS es mayor |
| Consultas y procedimientos sin diagnóstico o sin profesional | 0 de 161.966 |
| Líneas repetidas por cargo | 0 |

La clasificación de rechazos es aproximada, por palabras del mensaje. Las diferencias de valor pueden deberse a notas posteriores.

**Plazo:** solo 17 facturas muestran más de 22 días entre el proceso en la DIAN y el CUV. El reproceso de septiembre distorsiona ese cálculo.

### RIPS de las notas crédito

| Nota | Total (enero–octubre) | Con datos de RIPS de nota |
|---|---:|---:|
| Reversión de factura | 2.253 | 1.361 |
| Conciliación de glosa | 249 | 0 |

Ninguna de estas notas tiene CUV propio en la base local. Casi todas corresponden a facturas que sí lo tenían. Hay que confirmar si el CUV de las notas se guarda en otro lugar o si falta el trámite.

### Otros puntos débiles

- La pantalla muestra «Documentos encolados con éxito» **sin revisar la respuesta** del servicio.
- `ripsJson` guarda una fila por factura: no conserva los intentos anteriores.
- Autorización: 14.265 cuentas la tenían en la cabecera y no en las líneas del RIPS (ver el documento de contratos).
- Siguen existiendo los generadores de archivos planos y muchas copias con fecha en el nombre.

## 5. Inventario de interfaces

| Interfaz | Destino | Mecanismo | Estado en la copia local |
|---|---|---|---|
| Contabilidad | `SismaContabilidad` | Procedimiento entre bases, misma transacción | Activa; unas 44.000 operaciones registradas |
| Inventario | `SismaInventario` | Procedimiento entre bases | Activa; 36.927 envíos, todos correctos |
| Factura electrónica | DIAN | Cola y servicio local | Activa |
| RIPS | Ministerio | Servicio aparte con cola | Activa |
| Historia clínica interoperable | Ministerio | Cola con 3 intentos | En pruebas: 7 enviados y 20 con error |
| Documento soporte | DIAN | Desde contabilidad | Activa |
| Eventos RADIAN | DIAN | Módulo contable | Activa |
| Nómina electrónica | DIAN | Desde `Sisma_Nomina` | Activa |
| Laboratorio Baxlab | Servicio externo | Servicio web | Activa |
| GoTelemedicina | Servicio externo | API | Envía; última respuesta en abril de 2024 |
| Annarlab, ImexHS, Oculus, SIESA, Coosalud | Varios | Varios | Apagadas |
| Mensajería interna | Navegador | Node.js | Avisos entre usuarios, no integra datos |

`Interface General Asistencial.txt` documenta la conexión con otro inventario, incluidos los procedimientos cambiados. Es el mejor antecedente para saber **qué piezas habría que reemplazar** si SIGAV asume inventario.

### Bitácoras

- **Contabilidad (`logXmlContabilidad`):** guarda el valor de salud y el contable. Sin diferencias, salvo 23 facturas agrupadas donde el valor de salud quedó en cero o vacío.
- **Inventario (`EnvioInventarioLog`):** solo consumos y devoluciones. Los traslados escriben en una tabla temporal que se pierde; la instrucción definitiva está comentada.
- **Ambas** se escriben dentro de la operación. Un fallo que se revierte no deja rastro: **«cero errores» no significa que no hubo intentos fallidos**.

### Dependencia de un servidor vinculado

Unas 30 vistas de la base electrónica (terceros, resoluciones, nómina) apuntan a un servidor vinculado que no existe en el equipo local, y fallan. En producción, ese vínculo es un punto único de falla.

## 6. Documento soporte y RADIAN

Son los puntos más cercanos a **SIGAV Contabilidad**.

- **Documento soporte:** se arma desde `radicacion` y `causacion`, con impuestos y retenciones. Exige una resolución marcada como electrónica e impide enviar dos veces.
- **RADIAN:** `radicacion_radian` registra 1.873 facturas de proveedor en 2026. Faltan 11 acuses de recibo, 321 recibos del bien y 1.096 aceptaciones expresas. La aceptación puede ser tácita, así que esta última cifra no es por sí sola un incumplimiento.

## 7. Qué significa para SIGAV

1. **Un solo emisor ante la DIAN y el Ministerio.** SismaSalud debe seguir emitiendo facturas, notas y RIPS. SIGAV solo consulta CUFE, CUV y estado.
2. **Mostrar la respuesta real.** Separar «enviado», «aceptado» y «requiere verificación». Tratar como dudoso todo documento sin CUFE o con «Intente más tarde».
3. **Nunca sobrescribir.** Guardar cada intento con fecha, respuesta y huella del contenido. La fecha de emisión original no se cambia.
4. **Bandeja de salida para lo que envíe SIGAV.** El documento y su mensaje se guardan juntos; un proceso lo envía después, con llave única de origen, reintentos limitados y aviso.
5. **Registrar los fallos fuera de la transacción**, para que un error revertido quede visible.
6. **Nómina electrónica:** SIGAV Nómina la tiene como pendiente (`AlcanceProduccion.cs`). Mientras tanto, la emite Sisma; no pueden emitirla ambos.
7. **Documento soporte:** decidir quién lo emite cuando SIGAV registre compras. No pueden emitirlo ambos ni compartir numeración.
8. **Conciliación diaria:** factura sin CUFE, sin CUV, nota sin RIPS, compra sin RADIAN, ajuste de nómina pendiente y rango de resolución por agotarse.
9. **No depender de fechas fijas ni de vínculos con nombre de servidor en el código.**

La base electrónica contiene datos de pacientes. SIGAV Contabilidad no necesita leer ítems, pacientes ni XML: basta una vista con número, fecha, estado, CUFE y CUV.

## 8. Preguntas para el equipo

1. ¿Qué ocurrió entre el 3 y el 8 de septiembre? ¿Se reenviaron las facturas a propósito?
2. ¿Se verificaron en la DIAN las 860 facturas sin CUFE?
3. ¿Las notas de glosa y reversión llevan RIPS y CUV? ¿Dónde se guarda?
4. ¿Por qué siguen pendientes los 101 ajustes de nómina de septiembre?
5. ¿Las notas crédito se envían al pagador por correo o por otro medio?
6. ¿Qué pasa con las 238 facturas sin registro de RIPS?
7. ¿Quién mantiene los servicios de envío a la DIAN y al Ministerio? ¿Hay código fuente y soporte?
8. ¿Quién solicitará la nueva resolución de facturación en 2027?
9. ¿SIGAV emitirá documentos soporte o seguirá haciéndolo SismaContabilidad?

## 9. Límites

- Copia local: producción puede tener datos más recientes, y noviembre y diciembre están incompletos.
- No se consultó la DIAN ni el Ministerio. La causa del reproceso de septiembre es una deducción a partir del código y los datos.
- No se revisó el código de los servicios de envío: no está en las carpetas estudiadas.
- No se ejecutó ningún envío, proceso ni procedimiento.
- Los plazos legales deben confirmarse con el área de facturación.
