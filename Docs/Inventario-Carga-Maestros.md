# Carga manual de maestros de Inventario

## Resultado del 25 de diciembre de 2026

La carga se aplicó únicamente en `SigavInventario`, en la conexión local del proyecto. La consulta del sistema de referencia fue exclusivamente de lectura. No se instaló sincronización, conexión permanente, tarea programada ni integración asistencial.

| Información | Registros de referencia procesados | Resultado |
|---|---:|---|
| Artículos | 2.685 | 2.685 fichas: 2.557 activas y 128 inactivas |
| Unidades | 773 | 758 nuevas; 15 correspondencias conservadas |
| Grupos / categorías | 8 | 8 nuevas; se conservan las 4 categorías iniciales |
| Fabricantes | 449 | 449 nuevos |
| Clasificaciones | 1 | 1 nueva |
| Tipos de artículo | 3 | 3 nuevos |
| Embalajes | 54 | 54 nuevos |
| Principios activos / ATC | 461 | 458 nuevos; 3 correspondencias conservadas |
| Bodegas | 58 | 58 nuevas |
| Proveedores utilizados en operaciones | 59 | 59 nuevos |
| Reglas de mínimo y máximo por bodega | 10 | 10 nuevas |
| Precios de referencia por proveedor y artículo | 1.511 | 1.511 nuevos |

Se conservaron 6.072 referencias individuales con sus datos originales en JSON, asociadas a la carga. No quedaron incidencias pendientes. Las correspondencias por código y nombre equivalentes no generan duplicados de catálogo.

Los fabricantes conservan también sus datos de contacto en la referencia completa. Los artículos incluyen sus fichas adicionales, registros sanitarios, presentaciones, unidades, clasificación, indicadores disponibles y datos descriptivos. Los valores no equivalentes a campos operativos actuales permanecen en la referencia para su uso posterior, sin convertirlos en reglas automáticas de cálculo o contabilización.

## Identidad y conservación de datos

Un código de artículo de referencia puede identificar varias fichas con diferente fabricante o unidad. Los 386 grupos de códigos compartidos se conservaron como fichas distintas mediante códigos internos estables con sufijo de referencia. `CodigoReferencia` conserva el código original y participa en la búsqueda; las listas y el selector muestran fabricante y presentación para distinguir variantes.

`IvReferenciaMaestro` registra la identidad física de cada ficha y su correspondencia local. Repetir un paquete conserva los registros ya relacionados y no sobrescribe cambios realizados en SIGAV. Un conflicto sin correspondencia segura se registra en `IvIncidenciaMaestro`; no se inventan unidades, proveedores ni sedes para resolverlo.

Las bodegas se cargaron sin asignar automáticamente `SedeId` ni `DependenciaId`: los identificadores institucionales del sistema de referencia no son identificadores de SIGAV. Los datos originales se conservan para una asociación explícita posterior.

Los proveedores corresponden a terceros usados por entradas, compras o listas de precios. La vista consultada no suministra un estado de inactividad; se habilitaron en el catálogo de proveedores y queda disponible su administración local.

La fecha asociada al registro sanitario se guarda en `FechaRegistroSanitario`. No se interpreta como una fecha de vencimiento ni se asigna a la vigencia del registro. Un dato desconocido en las fichas adicionales permanece nulo.

## Precios, existencias e historia

Los precios se consultan en **Inventario → Catálogos → Precios de referencia**. Su fecha de captura identifica la carga, no una vigencia comercial. No asignan costos a compras, saldos ni movimientos.

No se importaron existencias, lotes físicos, documentos, movimientos, órdenes históricas, pacientes, cuentas por pagar ni asientos contables. Antes y después de la carga había cero saldos y cero documentos operativos. La carga de saldos iniciales requiere una conciliación independiente por bodega, artículo, lote, vencimiento y valor.

## Operación técnica

`InventarioMaestrosCarga.sql` instala las estructuras y el procedimiento `usp_Iv_ImportarMaestros`. La instalación del módulo no aplica paquetes automáticamente.

Un operador autorizado puede ejecutar un paquete local con la herramienta del proyecto:

```powershell
dotnet SigavCCV.dll --cargar-maestros-inventario --archivo C:\ruta\paquete.json
dotnet SigavCCV.dll --cargar-maestros-inventario --archivo C:\ruta\paquete.json --aplicar
```

El primer comando simula y revierte la carga. El segundo aplica una transacción auditada. La herramienta verifica tanto la base `SigavInventario` como el servidor local real configurado para esta instalación; no contiene un lector de bases externas. Requiere la configuración de conexión del proyecto y un administrador activo con permiso para crear catálogos. Los archivos de trabajo usados para la extracción no forman parte del proyecto ni del despliegue.

Formato del paquete: `Formato=1`, `Origen=CATALOGO_OPERATIVO` y arreglos `Catalogos`, `Articulos`, `Bodegas`, `Proveedores`, `Niveles`, `Precios`. Los catálogos utilizan `Clase`, `Clave`, `Codigo`, `Nombre` y `Activo`; las referencias entre arreglos utilizan claves físicas de referencia. Cada fila puede conservar su objeto `Datos` completo. La huella SHA-256 permite identificar el contenido del paquete.

## Validación

Se aprobaron 50 escenarios transaccionales: reglas de inventario, variantes de códigos, repetición sin duplicados, conservación de ediciones locales, simulación sin persistencia y rechazo de unidades sin correspondencia. Se comprobaron los totales aplicados, referencias completas, ausencia de códigos internos repetidos y ausencia del texto excluido en los nombres o definiciones de objetos de la base.

Una simulación posterior a la carga conservó los 6.072 registros relacionados, con cero incorporaciones y cero pendientes. Las pruebas de navegador verificaron los diez catálogos, las variantes, las fichas sanitarias, la consulta paginada de precios, la búsqueda mientras se escribe y la presentación móvil. Los listados de Inventario usan su paginación del servidor y evitan que el control genérico agregue una segunda paginación sobre la misma tabla.
