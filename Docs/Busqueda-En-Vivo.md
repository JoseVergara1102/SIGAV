# Búsquedas en vivo

Los formularios de consulta GET actualizan sus resultados mientras se escribe, con una espera de 350 ms para agrupar pulsaciones. Los filtros de selección, fechas y selectores de colaboradores también actualizan las consultas. Se utilizan los mismos controladores, permisos, filtros y paginación del servidor.

El formulario permanece en pantalla para conservar el foco, el cursor y los selectores. Cada cambio vuelve a la primera página. Las consultas anteriores se cancelan y sus respuestas se descartan; la dirección y los enlaces de impresión se actualizan con los criterios vigentes. Ante un fallo de conexión se conservan los resultados anteriores y se permite reintentar con el botón de búsqueda.

La implementación global está en `wwwroot/js/busqueda-en-vivo.js`, cargada desde el diseño compartido. El evento `sigav:content-updated` permite inicializar los controles de los resultados nuevos. Los filtros locales de tablas y los buscadores de ventanas mantienen su funcionamiento propio.

No se envían automáticamente formularios POST. Si existen cambios pendientes en un formulario de edición, se conserva el contenido para evitar perderlos. Los formularios que eligen un contexto de edición o preparan un registro usan `data-live-search="off"`.

## Verificación

`Tests/BusquedaViva` inicia una instancia aislada en el puerto 5215 con autenticación temporal. `Interfaz.cjs` utiliza Chrome con depuración remota en el puerto 9236 para comprobar búsquedas entre páginas, filtros, selectores, fechas, concurrencia, recuperación de errores y diseño móvil en los módulos principales. Solo ejecuta consultas y elimina la sesión temporal al terminar.
