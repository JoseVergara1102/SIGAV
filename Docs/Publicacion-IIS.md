# Publicación en IIS

La base de datos debe actualizarse junto con la aplicación. Restaurar un respaldo antiguo y copiar los DLL nuevos puede permitir el inicio de sesión y fallar después al consultar módulos, notificaciones o turnos.

Desde la carpeta del proyecto, actualiza la base configurada en el IIS con:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Database\ActualizarPublicacion.ps1 -ConfigurationPath C:\inetpub\wwwroot\SIGAV\appsettings.json -ScriptsPath .\Database -Backup
```

El comando toma la conexión `SigavSeguridadContext` del archivo indicado. No muestra las credenciales. Genera un respaldo `COPY_ONLY` con checksum en el directorio de respaldos de SQL Server, verifica ese respaldo y aplica los cambios en una transacción. Si falla un lote, revierte la actualización y muestra el archivo que falló. Puede repetirse sobre una base actualizada.

Para comprobar la misma actualización en local, usa `-ConfigurationPath .\appsettings.Development.json`. Ejecuta el comando desde la carpeta que contiene los scripts de la versión que vas a publicar, o indica su ruta absoluta en `-ScriptsPath`.

La actualización conserva las tablas y los registros existentes de Talento Humano. Instala los campos y procesos requeridos por Tickets, Activo Fijo, comunicaciones, salarios, vacaciones, turnos, Nómina, formatos institucionales, indicadores y gestión documental de Calidad. No importa empleados, contratos o liquidaciones desde otras bases y no ejecuta cálculos de nómina. El respaldo anterior a la actualización queda disponible en el servidor.

Antes de ejecutarla, la sede de Sistemas debe tener activas las dependencias `SISTEMAS`, `BIOMEDICA` y `MANTENIMIENTO`, y debe existir el rol `Talento Humano`. Si falta alguna, la actualización se cancela completa e indica cuál. Cada ejecución completa en Biomédica y Mantenimiento las ubicaciones activas de Sistemas que falten.

Revisa por separado las tres conexiones de `appsettings.json`: seguridad, inventario y contabilidad pueden apuntar a instancias diferentes. No copies `appsettings.Development.json` sobre la configuración de producción.

Después de actualizar, comprueba el inicio de sesión y las pantallas de Calidad, Talento Humano, Activo Fijo y Turnos, incluidas las vistas de horas y tipos de turno. Revisa también los eventos de aplicación: una pantalla puede responder HTTP 200 y mostrar un aviso porque falló una consulta secundaria.
