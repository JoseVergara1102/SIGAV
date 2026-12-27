# Propuesta: integrar SIGAV Inventario con SismaSalud

Fecha: 25-12-2026. Estado: **propuesta, sin implementar**.
Las cifras son de 2026 y salen de copias locales con corte al 13-11-2026. No se consultó producción.
Detalle técnico: [fases 0 y 1](SismaSalud-Integracion-Inventario-Fases-0-y-1.md). Antecedentes: [estudio general](SismaSalud-Estudio-Integracion.md) e [inventario, costos y cierres](SismaSalud-Inventario-Costos-Cierres.md).

## 1. Idea central

**SIGAV lee a Sisma sin escribirle nada.** Guarda una copia propia de cada movimiento, registra cada cambio que detecta y concilia a diario. Sisma sigue despachando, costeando y contabilizando igual que hoy.

## 2. Punto de partida

| Hallazgo | Consecuencia |
|---|---|
| Los artículos, bodegas y proveedores usados en Sisma ya tienen equivalencia en SIGAV | La base para integrar existe |
| El neto de 2026 se reconstruyó desde los documentos: 12.913 de 12.917 combinaciones coinciden | La copia puede comprobarse contra `existencia` |
| 35 de los 924 artículos con movimiento están inactivos en SIGAV. Los 32 que tuvieron consumo también figuran inactivos en Sisma | La copia debe aceptar artículos inactivos; no hay que reactivarlos |
| El 98 % de las salidas y el 90 % de los traslados quedan con un usuario genérico | El responsable se obtiene de `Documento`, en salud |
| Hay 152 préstamos y 371 cambios de lote | SIGAV no tiene esos tipos de documento |
| Hay 128 líneas con producto vencido y 39 documentos con varias bodegas | SIGAV no los aceptaría como documentos propios |
| Sisma costea por artículo; SIGAV, por bodega, lote y vencimiento | El mismo consumo tendría dos valores |
| Inventario solo admite al usuario `admin` | Hay que abrir permisos por rol |

Por eso los movimientos de Sisma **no se cargan como documentos normales de SIGAV**. Van en tablas separadas, de solo consulta.

## 3. Cómo funcionaría

```mermaid
flowchart LR
  S[(Sisma: solo lectura)] --> L[Lector de SIGAV]
  L --> E[(Copia de movimientos)]
  L --> B[(Bitácora de cambios)]
  E --> C[Conciliación diaria]
  E --> P[Existencias, kardex, alertas e indicadores]
  C --> I[Diferencias por resolver]
```

- **Lectura:** consulta lo nuevo cada pocos minutos, con una cuenta que solo puede leer.
- **Repaso:** relee los últimos minutos y, cada noche, los meses abiertos, para detectar anulaciones y correcciones.
- **Sin duplicados:** cada movimiento se identifica por origen, tipo e `id` de Sisma.
- **Costo:** SIGAV muestra el de Sisma y no calcula otro.
- **Fallas:** si SIGAV se detiene, Sisma no se entera. Al volver, continúa donde quedó.

## 4. Cómo no afectar a Sisma

- No se crean tablas, triggers, índices ni procedimientos en sus bases, ni se cambian parámetros.
- Consultas cortas, con límite de tiempo y un interruptor para apagarlas.
- No se copian datos clínicos, solo el número del documento de origen.
- Durante las fases 0 a 3, entradas, salidas, traslados y ajustes se registran **solo en Sisma**.

## 5. Qué se registra

| Registro | Contenido |
|---|---|
| Cambios en Sisma | Valor anterior y nuevo, documento, responsable disponible y momento de detección |
| Acciones en SIGAV | Usuario, fecha, motivo, antes y después |
| Lecturas | Inicio, fin, cantidades, errores y reintentos |
| Diferencias | Causa, responsable de revisarla y cierre |

**Límite:** si un dato cambia dos veces entre lecturas, SIGAV solo ve el último valor. Verlo todo exigiría activar algo dentro de Sisma.

## 6. Fases

| Fase | Qué se hace | Para avanzar |
|---|---|---|
| 0. Preparación | Cuenta de lectura, permisos, equivalencias y revisión de producción | Lista de comprobación completa |
| 1. Copia | Movimientos, existencias, costos y foto mensual | Un mes sin faltantes ni duplicados |
| 2. Conciliación | Por artículo, bodega, lote y cuenta contable | Un cierre mensual con toda diferencia explicada |
| 3. Uso en SIGAV | Alertas, reposición, presupuesto, proveedores y control ambiental | Usuarios trabajando sin doble registro |
| 4. Escritura (opcional) | Un proceso y una bodega piloto, con los procedimientos de Sisma | Aprobación expresa, prueba y plan de reversa |

**La fase 4 sí toca procesos de Sisma** y queda fuera hasta que se autorice.

## 7. Riesgos

| Riesgo | Respuesta |
|---|---|
| Producción difiere de la copia local | Comparar tablas y configuración en la fase 0 |
| Alguien registra el mismo movimiento en los dos sistemas | Separar la copia y bloquear documentos propios en bodegas administradas por Sisma |
| Carga adicional en el servidor | Lecturas por `id`, medición y apagado automático |
| Diferencias que nadie revisa | Nombrar responsables antes de la fase 2 |
| El código de SIGAV Inventario no está en ningún commit | Respaldarlo antes de empezar |

## 8. Alcance del estudio de Sisma

No se estudiaron absolutamente todos los procesos con la misma profundidad:

- **Relacionados con inventario y aún sin cubrir en SIGAV:** préstamos, facturación de remisiones (157), solicitudes de compra (137) y recepción técnica (658).
- **Con uso, medidos sin detalle:** oxígeno, adjuntos, eventos adversos y unidades productivas.
- **Con poco o ningún uso visible:** dietas, encuestas, vacunación y odontología.
- **Sin poder estudiar:** «Nueva Farmacia»; su código no está en esta copia.

**Corrección a un documento anterior:** `SismaSalud-Inventario-Costos-Cierres.md` dice que rectificar un lote reescribe la historia. Eso ocurre con `Sp_Rectificar_lote`, registrado una sola vez en 2026. Las otras 371 correcciones son movimientos nuevos (`traslados_de_lotes`).

## 9. Decisiones pendientes

| Decisión | Recomendación |
|---|---|
| ¿Sisma sigue siendo el único que mueve existencias en las fases 0 a 3? | Sí |
| ¿Se mantiene el costo promedio de Sisma durante la convivencia? | Sí; cambiarlo impediría conciliar |
| ¿Cada cuánto se actualiza? | Cada 5 minutos; hay unas 100 salidas diarias |
| ¿Quién resuelve las diferencias? | Farmacia las cantidades; contabilidad los valores |
