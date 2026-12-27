# SismaSalud: parámetros, maestros y configuración general

Fecha del estudio: 25-12-2026. Solo lectura sobre el código activo de `ips`, las bases locales y el código de SIGAV. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md).

Sin contraseñas, direcciones de servidores, importes ni datos de personas.

## 1. Idea central

- La configuración de Sisma está **repartida en cuatro bases**, cada una con sus propios parámetros. Un cambio contable puede exigir tocar más de una.
- Los maestros están enlazados por código o por id según el caso. **La llave segura del artículo es el `id`**: el código se repite mucho.
- SIGAV ya cargó los maestros de inventario y conserva la referencia a Sisma. Es una buena base. Falta el **centro de costo de cada bodega**, y el de Sisma tiene asignaciones dudosas que no conviene copiar sin revisar.

```mermaid
flowchart LR
  PS[Parámetros de salud] --> S[SismaSalud]
  PI[Parámetros de inventario] --> I[SismaInventario]
  PC[Parámetros contables] --> C[SismaContabilidad]
  SG[Empresa, usuarios y menús] --> G[SismaSeguridad]
  S -->|bodega por código| I
  I -->|centro de costo y tercero por id| C
  S -->|cuentas y fuentes por código| C
  I -.carga con referencia.-> V[SIGAV Inventario]
  C -.32 centros de costo.-> N[SIGAV Nómina]
```

## 2. Parámetros de Sisma

### Dónde están

| Base | Tabla | Cantidad | Para qué |
|---|---|---:|---|
| SismaSalud | `parametrosGenerales` | 900 | Casi todo el comportamiento clínico, de facturación y contable |
| SismaSalud | `ParametrosGeneralesSede` | 51 | Valores por sede (hoy una sede) |
| SismaSalud | `bd_interfaces_zeus` | 3 | Qué bases usan inventario, contabilidad y factura electrónica |
| SismaInventario | `parametros_generales` | 50 | Costo, conteos, retenciones, envío a contabilidad |
| SismaContabilidad | `parametros_generales` | 27 | Interfaz, anulaciones y documento soporte |
| Las tres bases .NET | `interfaces` | 4 a 7 | Nombre de la base de cada aplicación |

En salud, los módulos con más parámetros son historia clínica (196), facturación (115), contabilidad (97), configuración (82) y citas (74).

### Los que definen la integración

| Parámetro | Valor | Efecto |
|---|---|---|
| `inventario_contabilidad` | SISMA | Elige el motor de inventario y contabilidad |
| `interfaz_contable_zeus` | S | Activa la contabilización |
| `facadmofarm` | Al administrar | Momento en que se cobra el medicamento |
| `UsarCuentasContratos` | S | Las cuentas salen del contrato |
| `forma_contabilizacion` | LINEA | Contabiliza en el momento |
| `ZC_FNTE_RV_Facts`, `ZC_FuenteRadicacionGlosa` y similares | Códigos | Tipo de documento de cada operación |
| Modo de costo (inventario) | Bodega por grupo | De dónde sale la cuenta de costo |
| Enviar traslados a contabilidad (inventario) | No | Los traslados no generan asiento |

Muchos nombres dicen «Zeus» por historia del producto. No significa que otro sistema esté conectado.

### Calidad

| Comprobación | Resultado |
|---|---|
| Nombres repetidos | 0 |
| Con valor distinto al de fábrica | 498; 430 no tienen valor de fábrica |
| Sin uso visible en el código revisado | 63 |
| Pedidos por el código y que no existen | 33 (por ejemplo, `endpoint_envioListado_fev` y `concepto_salida_inventario_general`) |
| Cuentas contables configuradas que no existen en el plan | 2: `cuenta_pagare` y `CuentaCaja_ZeusContabilidad` |
| Parámetros con nombre de clave o token | 11; 7 sin marca para ocultar el valor en pantalla |

### Puntos débiles

- **El módulo no se respeta:** `getParametroGeneral` recibe módulo y nombre, pero busca solo por nombre. Funciona porque hoy no hay repetidos.
- **Un parámetro inexistente no avisa:** devuelve vacío y el programa sigue.
- **La bitácora existe, pero es ruidosa.** Está en `SismaSaludLogs`. En 2026 hay 1.247 registros de solo 57 parámetros, casi siempre los mismos 50 y en bloque. Parece que al guardar se anotan parámetros sin cambio real. Hay que comparar valores para saber qué se modificó.
- **Porcentajes y cuentas sin vigencia:** la autorretención (3,5 %) es un solo valor. Si cambia, no queda desde cuándo aplica.
- **Sin aprobación** para cambiar cuentas o fuentes.
- **Rutas distintas en seguridad:** `SismaSeguridadActual.interfaces` apunta a bases de **prueba** de contabilidad e inventario que no existen en este equipo. Las demás bases apuntan a las correctas. No se confirmó qué pantallas usan esa tabla.

## 3. Maestros

| Maestro | Dueño hoy | Registros | Llave recomendada |
|---|---|---:|---|
| Artículos | SismaInventario | 2.673 | `id` |
| Bodegas | SismaInventario | 53 | `codigo` |
| Terceros | SismaContabilidad | 10.360 | Tipo + número de identificación |
| Plan de cuentas | SismaContabilidad | 2.000 (628 usadas en 2026) | `cuenta` |
| Centros de costo | SismaContabilidad | 32 (22 usados en 2026) | `codigo` |
| Tipos de documento | SismaContabilidad | 100 (48 usados en 2026) | `id`; el código es el que se muestra |
| Entidades pagadoras | SismaSalud (`sis_empre`) | 95 | NIT + código |
| Médicos | SismaSalud (`sis_medi`) | 352, 290 activos | Identificación |
| Unidades funcionales | SismaSalud (`Ufuncionales`) | 12, 8 habilitadas | `codigo` |
| Áreas y bodegas de salud | SismaSalud (`sis_costo`) | 73 | `codigo`; bodega en `stock_externo` |
| Servicios | SismaSalud (`sis_tipo`) | 246 | `fuente` |
| Procedimientos | SismaSalud (`sis_proc`) | 44.065, 14.187 inactivos | `codigo` + CUPS |

### Artículos

- **El código no identifica al artículo.** Hay 384 códigos repetidos que suman 1.287 artículos. En 80 códigos, más de un artículo repetido tiene existencias.
- Cualquier cruce o importación por código mezclaría productos.

### Bodegas

- `sis_costo` se une a las bodegas por **código** (`stock_externo`), no por id. Hacerlo por id da nombres equivocados.
- 6 bodegas de salud no existen en la copia de inventario: 5 pretransfusionales, que parecen recientes, y una inactiva.
- 20 de las 53 bodegas de inventario no tuvieron movimiento en 2026. Todas siguen activas, incluidas las canastas COVID.

### Centro de costo de las bodegas

El costo del consumo va al centro de la bodega. Estas asignaciones no coinciden con el nombre:

| Bodega | Centro asignado |
|---|---|
| Almacén | Electrofisiología |
| Productos de electrofisiología | Cirugía |
| Medicamentos tomografía | Consulta externa |
| Insumos de laboratorio, laboratorio clínico | UCI |
| Canasta posquirúrgica | UCI |
| Gestión pretransfusional | UCI |

**Tiene efecto real:** en octubre, las 1.246 líneas de tomografía fueron a consulta externa, y las canastas posquirúrgicas a UCI. Imagenología y apoyo diagnóstico no recibieron ningún asiento en 2026. Los informes por centro de costo deben leerse con esa reserva.

`sis_costo` guarda aparte su propio centro (`codigo_zeus`), casi siempre vacío en las bodegas. Prevalece el de inventario.

### Terceros

- Solo 3.577 de los 10.360 aparecen en asientos de 2026. Muchos son pacientes.
- **88 % de esos terceros activos no tiene correo**, un dato necesario para factura y documento soporte electrónicos.
- 18 nombres están repetidos con identificación distinta; hay que revisarlos.
- La mezcla de tipos de identificación es coherente con pacientes: 644 registros civiles y 584 tarjetas de identidad. Solo unos pocos registros combinan mal la categoría y el tipo.
- De los 95 pagadores, solo 1 no tiene tercero contable. 20 NIT se repiten porque una entidad puede tener varios planes.
- De los 290 médicos activos, 60 no tienen tercero y 205 no están en SIGAV Nómina. Lo segundo es esperable si facturan por honorarios.

### Consecutivos

- Contabilidad: 0 números repetidos en 2026.
- En los tres tipos de nómina (12, 28 y 29) el contador está **por detrás** del último número usado: la nómina envía su propia numeración. Si alguien usa el contador, podría repetir un número.
- En dos tipos de radicación el número se guarda a veces con prefijo y a veces sin él.
- Salud tiene su propia tabla de contadores (`consecutivo`, 122).

## 4. Lo que ya tiene SIGAV

### Configuración general

- Parámetros propios en una sola tabla con columnas fijas y rangos validados: sesión, archivos, clave mínima, mesa de servicio y otros.
- Control de versión: si dos personas editan a la vez, la segunda recibe un aviso.
- Información institucional con el **mismo NIT** que Sisma.
- 1 sede y 5 dependencias. SIGAV Nómina tiene, aparte, los mismos 32 centros de costo de contabilidad, incluidos los que no se usan.
- Tipos de identificación: 3 (CC, CE y TI). **Faltan NIT, pasaporte, permiso de protección temporal y registro civil**, necesarios si se comparten terceros.

### Maestros de inventario

Se cargaron el 25-12-2026 desde un paquete, sin rechazos:

| Dato | Cargados | Contra la copia de Sisma |
|---|---:|---|
| Artículos | 2.685 | Los 2.673 de la copia están; 12 son más recientes |
| Bodegas | 58 | Las 53 de la copia y 5 pretransfusionales |
| Proveedores | 59 | Los 43 con compras en 2026 están |
| Precios de proveedor | 1.511 | — |
| Unidades | 762 | Solo 19 se usan |

**Lo que está bien resuelto:** cada registro guarda el `id` de Sisma (`IvReferenciaMaestro`), y SIGAV asigna un código único conservando el original en `CodigoReferencia`. Así evita el problema de los códigos repetidos.

**Lo que falta o conviene revisar:**

- Ninguna bodega tiene dependencia. El centro de costo quedó guardado solo dentro de la referencia.
- Las 58 bodegas entraron activas, aunque unas 20 no se usan.
- 18 artículos inactivos en SIGAV tienen existencias en la copia de Sisma.
- Hay categorías equivalentes: «Medicamentos» y «Medicamentos POS», «Aseo y limpieza» y «ASEO», «Insumos clínicos» e «INSUMOS».
- La carga es una fotografía. No hay actualización periódica.

## 5. Qué significa para SIGAV

1. **Definir un dueño por maestro** y que solo él lo edite. Propuesta durante la convivencia:

| Maestro | Dueño | SIGAV |
|---|---|---|
| Artículos, bodegas, proveedores | Sisma | Copia con referencia |
| Terceros, cuentas, centros de costo, documentos | SismaContabilidad | Solo consulta |
| Colaboradores, cargos, contratos | SIGAV | Edita |
| Sedes y dependencias | SIGAV | Edita, con equivalencia al centro de costo |
| Tarifas, contratos y servicios | SismaSalud | Solo consulta |

2. **Extender el modelo de referencia** de Inventario a terceros, cuentas, centros de costo y documentos: origen, llave de origen y registro de SIGAV.
3. **Una sola tabla de centros de costo** para Nómina, Inventario y Contabilidad. Hoy está en Nómina y no en Configuración.
4. **Equivalencias con vigencia** (desde y hasta), para no alterar los periodos cerrados.
5. **Parámetros contables con vigencia, autor, motivo y aprobación:** cuentas, porcentajes y tipos de documento.
6. **Validar al guardar:** que la cuenta exista, esté activa y permita movimiento.
7. **Avisar si falta un parámetro**, en lugar de seguir con un valor vacío.
8. **Claves fuera de la base**, en un almacén seguro.
9. **Actualización diaria de maestros**, con informe de altas, cambios y retiros antes de aplicarlos.

Orden sugerido: corregir centros de costo de bodegas, completar tipos de identificación, unificar centros de costo, cargar terceros y cuentas, y automatizar la actualización.

## 6. Preguntas para el equipo

1. ¿Son correctos los centros de costo de almacén, tomografía, laboratorio y electrofisiología?
2. ¿Qué bodegas se pueden inactivar? ¿Las canastas COVID siguen en uso?
3. ¿Quién puede cambiar cuentas, porcentajes y tipos de documento, y quién lo aprueba?
4. ¿La tabla de seguridad que apunta a bases de prueba está igual en producción?
5. ¿Quién será dueño de los terceros?
6. ¿Se siguen usando los pagarés de particulares? Su cuenta no existe en el plan.
7. ¿Los artículos con código repetido son variantes por fabricante o presentación?
8. ¿Cada cuánto deben actualizarse los maestros en SIGAV?

## 7. Límites

- Copia local: la carga de SIGAV parece venir de datos más recientes que la copia de Sisma, así que algunas diferencias son de fecha.
- «Sin uso visible» se midió buscando el nombre en procedimientos, PHP y JavaScript. Un parámetro puede leerse de otra forma, así que no debe borrarse solo por esta lista.
- No se comprobó el efecto de cada uno de los 900 parámetros.
- No se cambió ningún parámetro, maestro ni base.
