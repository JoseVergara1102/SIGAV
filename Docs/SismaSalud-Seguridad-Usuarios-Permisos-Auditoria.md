# SismaSalud: seguridad, usuarios, permisos y auditoría

Fecha del estudio: 25-12-2026. Solo lectura sobre el código activo de `ips` y las bases locales. Producción no se consultó.
Complementa a [SismaSalud-Estudio-Integracion.md](SismaSalud-Estudio-Integracion.md).

> **Documento sensible.** Describe debilidades sin corregir. No debe publicarse ni compartirse fuera del equipo responsable. No contiene contraseñas, nombres de usuario ni direcciones de servidores.

## 1. Idea central

SismaSalud controla **qué menú ve cada persona**, pero la protección de fondo es débil: contraseñas con MD5, algunas guardadas en texto, y una conexión a la base con permisos totales. La auditoría existe, pero es parcial.

**Para SIGAV:** compartir la persona (cédula), nunca la contraseña, la sesión ni los permisos de SismaSalud.

```mermaid
flowchart LR
  U[Usuario] --> L[Inicio de sesión: MD5]
  L --> N[Nivel de acceso]
  N --> M[Menús visibles]
  M --> C[Controlador PHP]
  C -->|cuenta sa| B[(SQL Server)]
  C --> G[SismaSaludLogs]
```

## 2. Usuarios

| Estado (`usuario.status`) | Cuentas |
|---|---:|
| 1, activas | 146 |
| 2 | 187 |
| 3 | 24 |
| **Total** | **357** |

- El inicio de sesión rechaza por bloqueo; el significado exacto de 2 y 3 debe confirmarse.
- 24 cuentas activas no entran desde antes de septiembre de 2026. Existe `SpBloquearUsuario` para bloquearlas por inactividad, pero su parámetro de días no está configurado.
- Una cuenta activa pertenece a un profesional inactivo. Cuatro profesionales activos no tienen cuenta.
- No hay cédulas repetidas entre las cuentas activas ni cuentas activas sin cédula: **la cédula sirve como llave con SIGAV**.

## 3. Contraseñas e inicio de sesión

| Hallazgo | Cuentas activas |
|---|---:|
| Contraseña vigente legible en la columna `pass` | 26 de 146 |
| Mantienen la contraseña genérica de reinicio | 39 |
| Contraseña igual al usuario o a la cédula | 6 |

Los grupos pueden cruzarse, así que no se deben sumar.

1. **MD5 sin sal.** Es rápido de descifrar y dos personas con igual contraseña tienen la misma huella.
2. **Texto legible.** La pantalla de usuarios guarda la contraseña también en `pass`. En 65 cuentas (26 activas y 39 del estado 2) ese texto coincide con la clave vigente.
3. **Datos de acceso en la dirección web.** Tras validar, el usuario y la huella viajan en la URL, donde pueden quedar en el historial o en los registros del servidor. La huella basta para entrar, así que equivale a la contraseña.
4. **Consulta sin parámetros en el inicio de sesión.** El nombre de usuario se une directamente al SQL. No encontré un filtro previo en los archivos revisados; es un riesgo de inyección antes de autenticarse.
5. **Acceso de soporte.** Hay una rama especial para cuentas `usuario_sys`, cuya clave se arma con la fecha. Hoy ninguna cuenta la usa, pero el código sigue activo.
6. **Sin freno a los intentos fallidos.** No encontré bloqueo ni registro de fallos. `unico_inicio_sesion` está en N: una cuenta puede usarse en varios equipos a la vez.

La otra aplicación (`SismaSeguridadActual`, financiera) está mejor: 20 usuarios con contraseñas de 60 caracteres en formato bcrypt. Aun así, 79 registros de `lista_log` incluyen la palabra «password» en el SQL guardado y deben revisarse.

## 4. Permisos

- Cada usuario tiene un nivel. Hay 59 niveles y 31 están en uso.
- `sis_nivelacceso.opciones` guarda los menús como texto separado por comas. Más de 40 casillas controlan acciones puntuales.
- Hay permisos adicionales en la propia cuenta (anular recibos, descuentos, cajas, bodegas), por lo que **el nivel no muestra todo lo que alguien puede hacer**.

| Permiso, en cuentas activas | Cuentas |
|---|---:|
| Ver historia clínica | 143 de 146 |
| Editar valores de facturación | 37 |
| Nivel de superusuario | 33 |
| Revertir facturas | 12 |
| Notas crédito | 9 |

- Un 23 % de superusuarios es alto. Conviene revisarlos uno por uno.
- El control se aplica sobre todo al mostrar el menú. De 457 controladores revisados, solo 17 mencionan el nivel o el superusuario, y 42 no mencionan la sesión. Es una búsqueda de texto: algunos pueden validarlo en archivos incluidos. Debe confirmarse, sobre todo en el reinicio de contraseñas.

## 5. Base de datos y archivos

- **Las dos conexiones configuradas usan `sa`**, la cuenta con control total. Si una pantalla falla, queda expuesto todo el servidor. Además, SQL Server no sabe qué persona hizo cada cambio.
- Los archivos de conexión están dentro de la carpeta web, con copias antiguas. El servidor local respondió 404 al pedirlos, lo cual es correcto; debe comprobarse en producción.
- `vistaSQL.php`, una pantalla para ejecutar consultas, sigue publicada. Su controlador está desactivado y responde que no se puede consultar. Conviene retirarla.
- Los reportes dinámicos insertan filtros sin parámetros (ver [contratos y reportes](SismaSalud-Contratos-Tarifas-Autorizaciones-Reportes.md)).
- Ninguna base está cifrada. Importa por las copias de seguridad, que contienen historias clínicas.

## 6. Auditoría

| Registro | Qué guarda | Estado |
|---|---|---|
| `SismaSaludLogs` | Copias de cambios en pacientes, cargos, cuentas, historias, contratos y parámetros | Activo |
| `log_inicio_sesion` | Usuario y hora de entrada | Activo: 82.139 en 2026 |
| `log_ingreso` | Apertura y cierre de ingresos | Activo: 190.966 |
| `log_citas` | Cambios de citas | Activo |
| `log_trazabilidad_hc` | Apertura y cierre de historias | Activo: 109.977 |
| `log_sis_menu` | Módulos abiertos | Activo |
| `logs` | Medicamentos, notas y órdenes | **Detenido desde diciembre de 2018** |

### Vacíos

1. **No se registra quién consulta una historia clínica**, solo aperturas y cierres. Con 143 cuentas habilitadas para verlas, es el vacío más importante.
2. La hora de salida está vacía en todos los inicios de sesión desde 2024: no se puede medir la duración.
3. No hay registro de intentos fallidos.
4. En `sis_deta_Log`, 328.944 de 643.040 registros (51 %) no indican si fue alta, cambio o eliminación.
5. Las copias de notas de enfermería, evoluciones y detalle de órdenes existen, pero están vacías.
6. Los triggers revisados no escriben en `SismaSaludLogs`. Un cambio hecho directamente en la base puede no dejar rastro.
7. La auditoría está en el mismo servidor y la aplicación puede modificarla, porque usa `sa`.

## 7. Comparación con SIGAV

| Tema | SismaSalud | SIGAV |
|---|---|---|
| Contraseñas | MD5 y texto | BCrypt |
| Permisos | Menú y casillas | Validados en el servidor por módulo y acción; se niega por defecto |
| Sesión | 30 minutos | 30 minutos configurables; se cierra si cambia la clave, el rol o el estado |
| Formularios | Sin protección general encontrada | Protección contra envíos falsificados |
| Auditoría | Parcial | Antes, después, usuario e IP en las entidades configuradas |

### Pendientes en SIGAV antes de integrar

1. **Administrador inicial.** `Data/InicializadorSeguridad.cs` crea `admin` con una contraseña fija y trivial, sin obligar a cambiarla. Hay que confirmar que ya se cambió en cada instalación y exigir el cambio.
2. **Intentos fallidos.** No encontré bloqueo ni registro en `CuentaController`.
3. **Cookie.** `SameAsRequest` permite enviarla por HTTP. En producción debería ser solo por HTTPS.
4. **Copias de seguridad.** En este equipo no hay copia registrada de `SigavInventario` ni de `SigavNomina`.

## 8. Reglas para la integración

1. Usar una cuenta de base de datos **propia y de solo lectura**, limitada a las tablas o vistas necesarias. Nunca `sa`.
2. Relacionar personas por cédula. No importar `usuario`, `pass`, `codigo` ni los niveles.
3. Asignar los permisos en SIGAV por cargo, sin copiar superusuarios.
4. Guardar en cada documento contable o de inventario el usuario de origen de SismaSalud y el usuario o proceso de SIGAV.
5. Registrar cada sincronización: fecha, cantidad, errores y responsable.
6. No llevar datos clínicos a la auditoría de SIGAV.
7. Al desactivar un colaborador en Talento Humano, avisar para desactivar también su cuenta en SismaSalud.

## 9. Orden sugerido de corrección en SismaSalud

| Prioridad | Acción |
|---|---|
| 1 | Vaciar la columna `pass`, dejar de escribirla y cambiar las claves genéricas |
| 1 | Usar parámetros en el inicio de sesión y en los reportes |
| 1 | Reemplazar `sa` por una cuenta con permisos limitados |
| 2 | Sacar usuario y huella de la URL, y cambiar MD5 por bcrypt en el siguiente ingreso |
| 2 | Validar sesión y permiso en cada controlador |
| 2 | Retirar el acceso de soporte y `vistaSQL.php` |
| 3 | Registrar consultas de historia e intentos fallidos |
| 3 | Revisar superusuarios y cuentas sin uso |

Cada cambio debe probarse primero en la base de prueba: `sa` puede estar siendo necesaria para algún proceso.

## 10. Preguntas para el equipo

1. ¿Quién administra las cuentas y quién autoriza un superusuario?
2. ¿Qué significan los estados 2 y 3?
3. ¿La aplicación está disponible por Internet o solo en la red interna? Cambia la urgencia.
4. ¿Producción también se conecta con `sa` y mantiene la columna `pass`?
5. ¿Algún proceso o proveedor depende del acceso de soporte?
6. ¿Se exige saber quién consultó una historia clínica?
7. ¿Dónde se guardan las copias de seguridad y quién puede abrirlas?

## 11. Límites

- Revisión de código y configuración; no es una prueba de penetración. No se intentó entrar, inyectar ni evadir controles.
- La coincidencia de contraseñas se calculó dentro de SQL Server y solo se obtuvieron totales. Ninguna se mostró.
- Los datos son de la copia local; producción puede diferir.
