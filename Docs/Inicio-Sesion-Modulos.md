# Inicio de sesión y selección de módulo

La raíz de la aplicación dirige al login. El formulario valida las credenciales, el estado de la cuenta y el estado de su rol antes de ofrecer cualquier módulo.

## Destino después de autenticarse

- **USUARIO:** entra directamente a la ticketera sin selector. Se reconoce el nombre del rol sin depender de mayúsculas. Un enlace previo a otro módulo no modifica este destino inicial.
- **Otros roles:** ven un modal de selección, incluso con un único módulo disponible. Se muestran únicamente raíces de módulos que tengan funciones operativas visibles y autorizadas en la navegación existente. Los módulos reservados conservan sus restricciones.
- **Sin módulos asignados:** el modal informa que no hay accesos disponibles y permite cerrar sesión. No concede accesos por defecto.
- **Cambio obligatorio de contraseña:** se atiende primero, con el procedimiento ya existente.

Las sesiones vigentes conservan su autenticación. Volver al inicio conduce al selector de los demás roles o a Tickets para USUARIO, sin pedir nuevamente credenciales mientras la sesión siga siendo válida. Cerrar sesión dirige al login.

## Rutas

| Ruta | Comportamiento |
|---|---|
| `/` y `/Home/Index` | Dirigen al login; una sesión vigente continúa según su rol. |
| `/Cuenta/Login` | Formulario cuando no hay sesión; destino correspondiente cuando ya está autenticado. |
| `/Cuenta/SeleccionarModulo` | Modal autenticado para los demás roles; USUARIO continúa a Tickets. |
| `/Home/Abrir?modulo=...` | Revalida el acceso y conserva la ruta propia del módulo elegido. USUARIO continúa a Tickets. |
| `/Home/Panel` | Panel institucional existente. Los enlaces antiguos de navegación que apuntaban a Home/Index para ese panel se normalizan en memoria. |
| `/Cuenta/Salir` | POST con antifalsificación, cierra la sesión y vuelve al login. |

Los parámetros antiguos `Modulo` y `ReturnUrl` no sustituyen la selección posterior al login. No hay redirecciones a direcciones externas ni apertura de módulos por una preferencia previa. Las rutas internas siguen verificando sus permisos; el destino inicial a Tickets no concede permisos nuevos.

## Presentación y permisos

El botón «Cerrar sesión» se ubica en la esquina superior derecha del selector. En la barra lateral, Inicio se muestra siempre; cuando hay hasta tres módulos operativos autorizados, todos aparecen como accesos directos y se resalta el seleccionado. Inicio no cuenta para ese límite. Con más de tres módulos se conserva la barra con Inicio y el módulo actual, y el cambio de módulo se realiza desde el selector.

El selector ocupa toda la pantalla y presenta a la empresa (logo y nombre de Información institucional); SIGAV solo se menciona en el pie. El login sigue el mismo criterio y también ocupa toda la pantalla. Señala el último módulo usado en ese navegador, pero no lo abre solo. Incluye avisos activos, hasta seis favoritos, cambio de tema, teclas 1 a 9 y flechas.

El modal tiene tarjetas por módulo, foco en el último módulo usado o en la primera opción, navegación con teclado, cierre explícito de sesión y diseño adaptable a móvil. El clic fuera del modal y Escape no omiten la elección. El contenido y los enlaces también se renderizan en el servidor. Las respuestas de cuenta y selección se marcan para no almacenarse en caché.

No se cambian contraseñas, roles, permisos, datos ni tablas para habilitar el flujo. Se utiliza `NavegacionService` y el árbol de accesos existente. La comprobación activa de cuenta, rol, credencial y expiración de sesión se conserva.

## Verificación

`Tests/InicioSesion` comprueba 35 condiciones HTTP de login, roles activos e inactivos, selector de uno o varios módulos, barra lateral con dos módulos o más de tres, selección del módulo activo, cuentas sin acceso, restricciones reservadas, destinos anteriores, retorno externo, ticketera directa, revocación de cuenta, cambio obligatorio de contraseña y cierre de sesión. Usa cuentas y roles sintéticos y elimina sus registros al finalizar; no cambia credenciales ni permisos existentes.

Con `. --servidor` mantiene un host aislado en el puerto 5229 y prepara cuentas sintéticas para `node Tests/InicioSesion/Interfaz.cjs`. La prueba de navegador usa un perfil independiente en el puerto 9238 y verifica login, error de credenciales, foco del modal, elección autorizada, cierre, USUARIO directo a Tickets, ausencia de errores JavaScript y presentación móvil. Al terminar se cierra el host y se eliminan sus cuentas, roles y archivo temporal de sesión.
