# SismaSalud: contabilidad, activos fijos y presupuesto

Estudio del 25-12-2026, **solo lectura**, sobre el código y las copias locales de las bases. No se consultó producción ni se cambió nada. Amplía [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md). No incluye importes ni datos personales.

## 1. Idea central

| Proceso | Estado encontrado |
|---|---|
| Contabilidad | En uso y consistente: es el destino de todos los módulos |
| Activos fijos | Existe el código de una aplicación, pero no su base local. La contabilidad registra depreciación con una nota mensual, sin detalle por activo |
| Presupuesto | No existe: solo hay un botón en el menú financiero |

## 2. Contabilidad

### 2.1 Estructura

| Elemento | Tabla | Dato |
|---|---|---|
| Documento | `cabecera` | 84.734 en 2026 (hasta el 13 de noviembre) |
| Líneas | `causacion` | 687.703 en 2026; historia desde 2024 |
| Plan de cuentas | `plan_de_cuenta` | 2.000 cuentas; 628 con movimiento en 2026 |
| Centros de costo | `Centro_Costo` | 32 |
| Apertura anual | `saldo_*_acumulado`, periodo `AAAA00` | General, facturas, auxiliar y centro de costo |
| Apertura y cierre de fechas | `calendario` | Por día y módulo |
| Bloqueo por cuenta | `bloqueo_cuenta` | Por rango de fechas |

No hay mayor almacenado: `saldo_general` es una vista que suma la apertura y los movimientos.

### 2.2 De dónde vienen los documentos de 2026

- El 83 % procede de SismaSalud (factura, recibo, consumo, glosa), identificado por `id_fuente_salud`.
- El 17 % restante viene de inventario, nómina o digitación.
- Egresos, causaciones, transferencias recibidas y notas las registra una sola cuenta de usuario por tipo de documento.

### 2.3 Reglas de `Sp_NotaContable` y `Sp_ValidarDatos`

- Débito igual a crédito; no admite líneas en cero.
- La fecha debe estar abierta en `calendario` y coincidir con el periodo.
- La cuenta no puede estar bloqueada en esa fecha.
- Según la cuenta, exige medio de pago, auxiliar, base y tasa.
- Un abono no puede superar el saldo de la factura.
- **Anular** no borra: crea un documento contrario. La marca `anulado` no es uniforme: con reverso AN quedan marcados los dos, pero en facturas (DV), recibos (ANR) y varias notas de glosa solo se marca el original. **Para sumar saldos hay que incluir todas las líneas**; filtrar `anulado = 0` deja reversos sin su original y altera ingresos y cartera.
- **Editar** requiere permiso, pero borra las líneas y las vuelve a insertar. No queda la versión anterior en estas tablas.

### 2.4 Cierre

```mermaid
flowchart LR
  M[Movimientos del mes] --> A[Notas de ajuste<br/>DA, DT, 40, 42 y TM]
  A --> C[Cierre de fechas<br/>calendario]
  C --> Y[Cierre anual<br/>Sp_CierreAnio]
  Y --> O[Apertura del año siguiente<br/>periodo AAAA00]
```

- El último documento de cada mes se registró entre 13 y 24 días después de terminar el mes.
- El cierre anual **borra y vuelve a calcular** la apertura del año siguiente, y lleva el resultado a la cuenta de utilidad o de pérdida.
- El traslado a utilidades acumuladas se hizo aparte, con un documento TM.

### 2.5 Comprobaciones de 2026

| Comprobación | Resultado |
|---|---|
| Documentos descuadrados | 0 de 84.733 |
| Líneas sin tercero | 0 |
| Líneas de documentos inexistentes | 0 |
| Ingresos, gastos y costos sin centro de costo | 0 |
| Cuentas usadas que faltan en el plan o están deshabilitadas | 0 |
| Apertura 2026 frente al cierre recalculado de 2025, por cuenta y tercero | Igual; solo cambia la cuenta que recibe el resultado |
| Documentos de 2025 creados o editados después del cierre | 0 |
| Números faltantes en 13 tipos de documento revisados | 0 |

**Es una base confiable para integrar.**

### 2.6 Puntos débiles

- **Conciliación bancaria sin uso:** sus dos tablas están vacías. Además, el procedimiento contiene instrucciones que cambian la fecha y el periodo de documentos al mes siguiente; hay que revisarlo bien antes de usarlo.
- **Diferidos sin uso:** la amortización se digita cada mes.
- **Anulaciones sin motivo:** ninguno de los 2.463 documentos marcados como anulados tiene motivo en contabilidad. Puede estar en SismaSalud.
- **Autorretención sin reversar:** en 2.067 de 2.253 devoluciones de factura (DV) no se reversa la autorretención de la factura (1314 y 2201). Ingresos, cartera y depósitos sí quedan en cero. Confirmar si se corrige en la declaración o en otra nota.
- **Ediciones:** 310 documentos modificados; 153 de ellos en un mes posterior al suyo.
- **Fecha original al editar:** se valida la fecha nueva, pero no se vio una validación de la fecha original. Conviene probar si permite sacar un documento de un mes cerrado.
- **Clase 8 con saldo real:** la respuesta de glosas pasa parte de la cartera a «Acta por auditoría» (830306), sin cuenta de orden contraria. El balance de 2026 solo cuadra incluyendo la clase 8. Es glosa aceptada pendiente de nota de ajuste.
- **Homologación NIIF vacía:** ninguna cuenta usada tiene atributo NIIF.
- **Exógena:** hay formatos y conceptos, pero ninguna cuenta asociada a ellos.
- **Calendario:** solo el módulo 1 (contabilidad) tiene fechas de 2026.

## 3. Activos fijos

### 3.1 La aplicación recuperada

`SismaSeguridad_Actual_2\ActivoFijo` apunta a una base `SismaActivoFijo` que **no está en este equipo**. Se conoce por sus pantallas y llamadas, no por sus procedimientos ni sus datos.

| Proceso | Procedimientos invocados |
|---|---|
| Alta y entrada | `Sp_articulo_activos`, `Sp_entrada_activos_express` |
| Responsable y entrega | `Sp_responsables`, `Sp_entrega` |
| Ubicación y traslado | `Sp_Localizacion`, `Sp_traslado_activos` |
| Depreciación y reversión | `Sp_depreciacionPrincipal` |
| Mantenimiento | `Sp_solicitud_mantto_activos`, `Sp_salida_a_mantenimiento` y su entrada |
| Baja | `Sp_principal_baja_activos`, `Sp_Causales_baja` |
| Toma física y pólizas | `Sp_Toma_fisica_actf`, `Sp_Polizas_seguro` |

La ficha guarda placa, serie, costo histórico, salvamento, vida útil, método, tiempo depreciado, factura, centro de costo y responsable: es un buen modelo de referencia.

### 3.2 Lo que muestra la contabilidad

- **Compra:** causación 23 contra las cuentas 1501.
- **Depreciación:** un documento DA por mes, con seis pares de cuentas (5118 contra 1503). Son diez de enero a octubre.
- **Centro de costo:** toda la depreciación va a «Administrativo general», **también la del equipo médico**. El costo de cirugía, UCI o imágenes no la incluye.
- **Construcciones en curso:** cerca del 66 % del costo bruto de propiedad, planta y equipo. Esa parte no se deprecia hasta activarse.
- **Desgaste:** el equipo médico tiene depreciado cerca del 64 % de su costo.
- **Corrección de octubre:** se sacó el IVA del costo de los activos de 2025 y de enero a septiembre de 2026, y se reversó la depreciación correspondiente.
- **Bajas y ventas:** no se identificaron salidas de activos con su depreciación en 2026.

El formato de la nota sugiere un cálculo externo, por ejemplo en Excel. Falta confirmarlo.

### 3.3 Lo que ya tiene SIGAV

SIGAV Activo Fijo es fuerte en la parte **física**: 99 equipos de sistemas, todos con ubicación y 61 con responsable, además de mantenimientos, movimientos y bajas.

En la parte **financiera** tiene los campos (costo, residual, vida útil, fecha y factura) y un informe de depreciación lineal, pero:

- Ninguno de los 99 equipos tiene costo, fecha de compra ni factura.
- 31 no tienen serie.
- La vida útil parte de 36 meses y no hay cuenta contable ni centro de costo del gasto.
- El propio informe aclara que no genera asientos.
- Solo hay equipos de sistemas; faltan médicos, muebles, maquinaria e inmuebles.

## 4. Presupuesto

### 4.1 Lo encontrado

- El menú de SismaFinanciero muestra «Presupuesto», pero no se encontró pantalla, controlador, tabla ni procedimiento.
- No hay presupuesto anual, aprobación, ejecución ni alertas.
- En SismaSalud, los contratos con pagadores tienen monto y tope: de 30 vigentes, 14 tienen monto y 4 tope mínimo. Ninguno tiene activo el control de monto. Es un límite de contrato, no un presupuesto.
- En SIGAV, «presupuesto» solo aparece en propuestas de renovación de equipos y en textos de capacitación.

### 4.2 Qué se puede aprovechar

- Casi tres años de historia por cuenta, centro de costo y mes.
- Los gastos y costos siempre llevan centro de costo.
- En 2026 se usan 571 combinaciones de cuenta y centro: 328 cuentas y 21 centros. Es un tamaño manejable.
- Sueldos, aportes, prestaciones, depreciación y costo asistencial total varían poco de mes a mes, así que se pueden proyectar desde la historia. Honorarios, mantenimiento y otros gastos necesitan un responsable que los estime.

### 4.3 Modelo mínimo sugerido, para más adelante

```mermaid
flowchart LR
  P[Presupuesto aprobado<br/>año, cuenta y centro] --> D[Disponible]
  O[Orden aprobada en SIGAV<br/>compromiso] --> D
  E[Movimiento contable<br/>ejecución] --> D
```

- Disponible = aprobado y sus ajustes − compromisos abiertos − ejecutado.
- Cuando llega la factura, el compromiso se convierte en ejecución y no se cuenta dos veces.
- Empezar avisando, no bloqueando: una compra asistencial urgente no debe detenerse por un presupuesto mal cargado.

## 5. Qué significa para SIGAV

**Contabilidad**
- Mantener un solo libro oficial. Dos libros activos crearían diferencias difíciles de explicar.
- Empezar con lectura y conciliación; escribir después y siempre por `Sp_NotaContable`, no directamente en las tablas.
- Guardar en SIGAV el identificador del documento contable y evitar enviarlo dos veces.
- Copiar los controles que funcionan (cuadre, fecha abierta, tercero, centro) y mejorar edición, motivo de anulación y conciliación bancaria.

**Activos fijos**
- Tener una sola ficha con la parte física y la financiera.
- Hacer una toma física y conciliarla con las cuentas 1501 y 1503 **antes** de calcular depreciación.
- Asignar a cada activo su centro de costo.
- Definir el tratamiento del IVA y la fecha de activación de las obras.

**Presupuesto**
- Es un módulo nuevo, sin nada que migrar. Puede empezar como informe de presupuesto contra ejecución.

**Orden sugerido:** 1) lectura y conciliación contable; 2) ficha financiera de activos; 3) presupuesto contra ejecución; 4) generación de asientos.

## 6. Preguntas para el equipo

1. ¿Dónde está el detalle de activos que soporta la nota mensual: Excel, `SismaActivoFijo` u otro sistema?
2. ¿Por qué toda la depreciación va a «Administrativo general»?
3. ¿Qué obras en curso ya están en uso y deberían activarse?
4. ¿Cómo se hace hoy la conciliación bancaria y quién la aprueba?
5. ¿Existe un presupuesto anual en Excel? ¿Quién lo aprueba y con qué detalle?
6. ¿Cómo se ajusta la autorretención de las facturas anuladas?
7. ¿Cómo se preparan los estados NIIF y la información exógena, si el sistema no tiene la homologación?
8. ¿Qué se quiere a futuro: que SIGAV alimente a SismaContabilidad o que la reemplace?

## 7. Límites

- La copia contable llega al 13 de noviembre de 2026; octubre y noviembre pueden haber cambiado después.
- Que los asientos cuadren no prueba que la cuenta o el valor sean correctos. No se revisaron soportes ni cumplimiento tributario o NIIF.
- La edición de documentos cerrados se dedujo del código; no se probó.
