# SismaSalud: contratos, tarifas, autorizaciones y reportes

Fecha del estudio: 25-12-2026. Solo lectura sobre el código activo y la base local `SismaSalud`. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md).

Salvo que se indique otra cosa, las cifras son de enero a octubre de 2026. No se incluyen valores de tarifas ni nombres de aseguradoras.

## 1. Idea central

El contrato decide **a quién se cobra, con qué tarifa y en qué cuenta contable**. La tarifa se consulta al cargar el servicio y queda copiada en `sis_deta`. A partir de ahí, lo cobrado ya no depende del manual.

```mermaid
flowchart LR
  E[Empresa sis_empre] --> C[Contrato]
  C --> M1[manual: procedimientos]
  C --> M2[manual_med: medicamentos e insumos]
  M1 --> P[sis_proc.manual_X]
  M2 --> A[sis_prod.manual_X]
  P --> D[Cargo sis_deta]
  A --> D
  AU[Autorización] --> D
  C --> K[Cuentas contables]
  D --> F[Factura y RIPS]
  K --> F
```

**Regla para SIGAV:** tomar siempre el valor copiado en `sis_deta` o en la factura. No recalcularlo con el manual actual.

## 2. Contratos

### Tipos y uso

| Tipo | Nombre | Contratos usados | Estudios |
|---:|---|---:|---:|
| 3 | Evento | 21 | 35.362 |
| 1 | Capitado | 3 | 14.351 |
| 4 | Consolidado | 2 | 1.673 |
| 5 | Particular | 1 | 10 |
| | **Total** | **27** | **51.396** |

El tipo 2 (Monto) existe, pero no tiene contratos. Cuatro contratos capitados activos se manejan como PGP; los cuatro tienen tope mínimo y tres bloquean al alcanzarlo.

Los tipos 1 y 4 se facturan agrupados: sus totales están en las columnas `gru_*`, no en las individuales. Un reporte que las mezcle cuenta mal.

### Estado del catálogo

| Medida | Contratos |
|---|---:|
| Activos / inactivos | 61 / 22 |
| Activos con la fecha final vencida al 25-12-2026 | 31 |
| Activos sin centro de costo | 57 de 61 |
| Activos sin cuenta contable | 2 |

- **No hubo atenciones después del vencimiento**: ninguno de los 51.396 estudios ingresó con el contrato vencido o inactivo. Los 31 vencidos son un tema de orden: conviene inactivarlos.
- 30 contratos terminan durante 2026 y solo 2 llegan a 2027. Los que sigan en uso necesitarán renovación.
- Sin centro de costo en el contrato, el ingreso debe asignarse por unidad funcional o servicio.

### Tablas

- `contratos`: cabecera, manuales, cuentas de cartera, radicación, glosa, notas y capitación.
- `sis_contrato`: **no es la lista de contratos**, sino los servicios habilitados por contrato y unidad funcional (345.543 filas). Contiene 222 códigos de contrato, más que los 83 existentes: hay configuración de contratos que ya no están.
- `ContratosPuntoAtencion`, `ContratosResolucionFact`: sedes y resoluciones.
- `ContratoRestriccionCita`: topes de asuntos (A), procedimientos (P) y cirugías (Q).

### Topes

Hay 75 topes (31 de asuntos en 4 contratos y 44 de procedimientos en 3) con 759 usos registrados. Ninguno supera su límite y 42 no tienen uso. Todavía no hay topes de cirugía en esta copia.

## 3. Tarifas

### Cómo se guardan

Cada manual es una **columna** de `sis_proc` y `sis_prod` (`manual_02`, `manual_103`…). Solo `sis_proc` tiene 431. Crear un manual implica agregar una columna y los precios se consultan con SQL dinámico.

Las cirugías se desglosan por componente en `cirugias`; los paquetes están en `paquete_maes` y `paquete_deta`.

De los 123 manuales, 76 no están en ningún contrato activo.

### ¿Se cobra lo pactado?

Se compararon los cargos de octubre con la tarifa actual del contrato:

| Resultado | Procedimientos | Medicamentos e insumos |
|---|---:|---:|
| Igual a la tarifa | 14.498 | 11.998 |
| Cobrado en cero con tarifa mayor que cero | 1.716 | 298 |
| Cobrado por debajo | 60 | 2 |
| Cobrado por encima | 91 | 9 |
| Cobrado sin tarifa definida | 19 | 0 |
| En cero y sin tarifa definida | 5 | 4.352 |
| **Total** | **16.389** | **16.659** |

- Las diferencias de valor son muy pocas: 162 de 33.048 cargos. Pueden deberse a cambios de tarifa posteriores a octubre o a valores digitados.
- Los cobros en cero se concentran en materiales e insumos, interconsultas y manejo intrahospitalario, y laboratorios. Suelen corresponder a servicios incluidos en otro, pero **conviene confirmarlo por servicio**.
- Los 4.352 insumos en cero y sin tarifa son la causa probable de los «consumos sin cobro» vistos en farmacia. Tienen costo aunque no generen ingreso.

### Cambios de tarifa

- `spCambioTarifas` aplica un porcentaje a un manual completo o a un rango. `CambioTarifaManual_Log` guarda usuario, fecha y porcentaje: 6 cambios en 2026.
- La carga por Excel (`spTarifasMasivas`) deja sus filas en `tarifas_masivas`, pero es una tabla de paso que se borra parcialmente.
- **Ninguno guarda el valor anterior ni la vigencia.** No se puede reconstruir qué tarifa regía en una fecha; solo el valor copiado en cada cargo.

## 4. Autorizaciones

### Dónde está el dato

| Lugar | Uso |
|---|---|
| `sis_maes.nro_autoriza` | Autorización general de la cuenta |
| `sis_deta.autorizacion` | Autorización de cada cargo |
| `citas.autorizacion`, `ordenes.autorizacion`, `quirofanos_procedimientos.autorizacion` | Dato previo a la atención; en la práctica está vacío o dice «null» (ver el [estudio ampliado](SismaSalud-Autorizaciones-Referencia-Contrarreferencia.md)) |
| `Anexo3` | Solicitudes formales: 235 en total, 45 en 2026 |
| `autorizaciones`, `SolicitudAutorizacion` | Vacías: corresponden a un módulo para aseguradoras |
| `Autoriza` | Sin uso desde 2020 |

La autorización es prácticamente un **número escrito a mano**: no tiene cantidad autorizada, vigencia ni saldo. El sistema no avisa si se agotó o venció.

### Calidad

| Medida | Resultado |
|---|---:|
| Cuentas cerradas | 48.078 |
| Sin autorización en la cabecera | 6.887 (14 %) |
| De ellas, en 8 contratos que casi nunca la usan | 975 |
| De ellas, en 12 contratos que la usan de forma parcial | 5.771 |
| Números repetidos en pacientes distintos | 4 |

La revisión útil está en esos 12 contratos: allí la autorización sí se maneja, pero falta en 5.771 de 32.138 cuentas.

### Autorización que no llega al RIPS

El parámetro `soloAutorizacionDeta = 'S'` hace que el RIPS electrónico tome solo la autorización del **cargo** y no use la de la cabecera. Otros bloques del procedimiento hacen lo mismo sin consultar el parámetro.

En los RIPS generados en 2026, de 46.212 cuentas con autorización en la cabecera, **14.265 (31 %) no la llevan en ninguna línea**:

| Tipo de contrato | Con autorización | Sin ella en el RIPS |
|---|---:|---:|
| Capitado | 15.143 | 7.805 |
| Evento | 30.313 | 6.108 |
| Consolidado | 756 | 352 |

Por mes de ingreso, **la situación mejora con claridad**: 37 % en enero, 20 % en septiembre y octubre, y 4 % en noviembre (99 de 2.565). Algo cambió en el registro o en el proceso.

Que falte no implica un rechazo: depende de lo que exija cada aseguradora. Importa sobre todo en los 6.108 casos de evento, que conviene cruzar con las glosas por autorización. Además, el RIPS conserva solo los últimos 30 caracteres; 16.076 cuentas usan números con guion y deben revisarse si son largos.

## 5. Reportes

### Cómo funcionan

| Pieza | Contenido |
|---|---|
| `rep_informe` | Reportes base: 136 activos, 3 inactivos |
| `rep_cliente_informe` | Reportes propios: 106 activos |
| `sis_nivelacceso_informes` | Permisos por nivel de acceso |
| `Reportes/Cliente/html/consolidados` | Archivos PHP |
| `sis_report` | Generador antiguo: 55 consultas, las últimas de 2007 |

De los 242 activos, 137 usan `reporte_dinamico.php`: la consulta SQL está guardada en la tabla y el archivo solo reemplaza los filtros. El resto son archivos o plantillas propios. En la base hay 517 procedimientos con nombre de reporte o informe, muchos sin uso visible.

### Puntos débiles

1. **Riesgo de inyección SQL.** `reporte_dinamico.php` reemplaza los filtros recibidos directamente en la consulta, sin parámetros. Un usuario con acceso podría alterarla. Es el punto más importante para corregir en SismaSalud.
2. **Los reportes de honorarios (309 y 311) no son confiables.** Multiplican el total por la cantidad, aunque el total ya la incluye; usan un 6 % fijo y solo toman cargos con valor unitario cero. En diez meses, solo 5 cargos cumplen esa condición.
3. **Reporte de prueba activo.** El 284 muestra el registro completo de un paciente. Debería desactivarse.
4. **Reportes propios que no abrirían en esta copia.** No se encontraron los archivos de los reportes 319, 347, 348, 349 y 351 (recibo de caja y facturas radicadas, devueltas, objetadas y generadas). Pueden existir en producción.
5. **Cada reporte define «facturado» a su manera**: por fecha de servicio, de egreso o de agrupación. Dos reportes pueden dar cifras distintas sin que ninguno falle.
6. **No se sabe cuáles se usan.** El registro de menús solo guarda la apertura del módulo, no el reporte elegido.

## 6. Qué significa para SIGAV

| Módulo | Qué tomar | Regla |
|---|---|---|
| Contabilidad | Empresa, contrato, tipo y cuentas | Sincronizar como catálogo de solo lectura; el contrato se sigue creando en SismaSalud |
| Contabilidad | Ingreso | Valor copiado en el cargo o la factura, nunca la tarifa actual |
| Contabilidad | Contratos agrupados (1 y 4) | Leer los totales del grupo para no duplicar |
| Contabilidad | Centro de costo | Asignarlo por unidad funcional: 57 contratos no lo tienen |
| Inventario | Costo de insumos sin tarifa | Registrar el costo aunque el cobro sea cero |
| Reportes | Margen por contrato | Ingreso de `sis_deta` menos costo de Inventario, por estudio |

Reglas de diseño:

1. En SIGAV, una tarifa debe ser una fila con manual, código, valor y **vigencia**, no una columna.
2. No migrar los 242 reportes. Elegir los que el equipo usa y definir cada indicador una sola vez.
3. Todo filtro debe viajar como parámetro.
4. Guardar quién consultó cada reporte, para saber cuáles vale la pena mantener.
5. Los reportes con datos clínicos permanecen en SismaSalud.

## 7. Preguntas para el equipo

1. ¿Qué cambió en noviembre para que la autorización llegue casi siempre al RIPS? ¿Se corrigieron las cuentas anteriores?
2. ¿Qué contratos de evento exigen autorización en cada línea?
3. ¿Qué insumos, interconsultas y laboratorios en cero están incluidos en otra tarifa?
4. ¿Qué diez o quince reportes se usan cada mes, y para qué?
5. ¿Qué fecha define lo «facturado» para la gerencia?
6. ¿Alguien usa los reportes de honorarios 309 y 311?
7. ¿Se pueden inactivar los contratos vencidos y los manuales sin contrato?

## 8. Límites

- Base local de prueba, con diciembre incompleto; producción puede diferir.
- La comparación de tarifas usa octubre contra los manuales actuales, porque no hay historial. Los paquetes solo se compararon por su cargo.
- El cruce con RIPS es por cuenta: una cuenta cuenta como correcta si al menos una línea lleva autorización.
- La revisión de reportes cubre sus definiciones y archivos. No se ejecutó ninguno ni se probó la inyección.
