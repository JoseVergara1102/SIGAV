# Nómina de clínica privada: vigencia 2027

Configuración aplicada a la base de trabajo del proyecto. No interviene la instancia externa.

| Elemento | Configuración |
| --- | --- |
| Mínimo mensual | $1.927.746, desde 01/01/2027; Decreto 1985/2026 |
| Transporte mensual | $294.254, según requisitos y días reconocidos; Decreto 1986/2026 |
| Reforma fiscal | Ley 2646 del 24/12/2026, texto sancionado |
| Salud dependiente | Tarifas por IBC mensual: 4; 4,5; 5,5; 6 y 6,5 %, según artículo 25 |
| Empleador beneficiario | Artículo 23: umbral mensual de tres mínimos y tarifas sobre el exceso de cada base |
| Retención | Tabla del artículo 383 ET actualizado; base mensual previamente depurada y revisada |
| UVT 2027 | $ 55.673, Resolución DIAN 000045 del 23/12/2026 (fuentes secundarias; contrastar con el texto oficial) |

Fuentes: [Decreto 1985](https://dapre.presidencia.gov.co/normativa/normativa/DECRETO%20No.%201985%20DEL%2023%20DE%20DICIEMBRE%20DE%202026.pdf), [Decreto 1986](https://dapre.presidencia.gov.co/normativa/normativa/DECRETO%20No.%201986%20DEL%2023%20DE%20DICIEMBRE%20DE%202026.pdf), [Ley 2646](https://dapre.presidencia.gov.co/normativa/normativa/LEY%20No.%202646%20DEL%2024%20DICIEMBRE%20DE%202026%201.pdf), [proyecto UVT de la DIAN](https://www.dian.gov.co/normatividad/Proyectosnormas/Proyecto-Resolucion-000000-de-25-11-2026.pdf). Consulta: 25/12/2026.

## Operación

En **Nómina → Liquidación de nómina → Normativa 2027** se revisan los parámetros, el tratamiento tributario, las condiciones salariales y las reglas. La calidad de clínica privada no basta para presumir exoneración: debe confirmarse la condición del empleador con el soporte tributario. Hasta entonces los métodos patronales impiden calcular.

Los ajustes del mínimo de los contratos ordinarios con jornada registrada de 210 horas se guardan en `NmSalarioVigencia`, desde enero de 2027. El salario contractual anterior permanece intacto y los salarios superiores conservan su valor. Los contratos integrales inferiores al mínimo de su modalidad requieren revisar salario y clasificación; no se reclasifican ni incrementan automáticamente por presunción.

La preparación de días y bases utiliza el salario vigente a la fecha inicial del periodo. Un cambio de salario dentro del intervalo exige dividir el periodo. Se conservan las condiciones usadas en cada resultado histórico.

Después de guardar los días y bases se abre **Revisión legal 2027** en la fila del contrato. Allí se confirman los días con derecho a transporte y las referencias mensuales del devengado, IBC y base parafiscal. Una referencia quincenal no sustituye el valor mensual para identificar los tramos. En personas con varios contratos deben revisarse los valores conjuntos. El exceso exonerado mensual se distribuye proporcionalmente a la base de cada periodo; no se concede de nuevo el umbral completo en cada quincena.

Las bases mensuales requieren soporte y control de versión. Modificar días o bases invalida su revisión legal anterior. La captura admite cero días de transporte cuando corresponda y rechaza su duplicación con novedades de transporte o conectividad.

La retención monetaria y la solidaridad pensional se registran como novedades revisadas. La consulta de retención recibe una base mensual ya depurada; no presume dependientes, exenciones personales ni transición pensional. La UVT sin confirmar bloquea el cálculo de retención en pesos y el resultado completo de los métodos privados de 2027, sin impedir preparar la captura. ARL, caja de compensación y prestaciones requieren las reglas y soportes particulares de la clínica; esta configuración no las presume resueltas.

El motor mantiene el carácter de cálculo interno y conserva sus bloqueos de salidas oficiales.

## Ajuste masivo al salario mínimo

En **Nómina → Contratos → Ajuste al salario mínimo** se listan los contratos activos que quedan bajo el mínimo de la vigencia elegida (desde 2027), con el salario vigente y el nuevo. Se desmarcan las excepciones y se aplica en una sola operación: si un contrato ya no corresponde, no se cambia ninguno. Cada ajuste crea un salario fechado desde el 1 de enero, o desde el inicio del contrato si es posterior, y queda en la traza. Los contratos vencidos, de jornada distinta a 210 horas, integrales bajo su límite o con nómina ya calculada se muestran aparte para revisión. Para otro año basta con registrar antes su salario mínimo en Parámetros anuales. En la misma pantalla, **Actualizar nuevo salario mínimo** registra el mínimo y el subsidio de transporte del año (`usp_Nm_GuardarSalarioMinimo`): un año nuevo toma los porcentajes del anterior y deja la UVT pendiente; con nómina calculada en el año, los valores no se cambian. El parámetro anual «Mostrar el botón de subir salario mínimo» (`PermiteAjusteMinimo`, S/N) muestra u oculta el acceso en Contratos y el botón de aplicar, y el procedimiento también lo exige. Procedimientos: `Database/NominaSalarioMinimo.sql`.

## Aumento de salario de un contrato

En **Nómina → Contratos → Registrar aumento** se guarda el nuevo salario con la fecha desde la que rige; el salario original y los anteriores quedan en el historial de la misma ventana. La fecha debe coincidir con el inicio de un periodo (día 1 o 16 si es quincenal, día 1 si es mensual), ser posterior al ingreso y a la última nómina calculada del contrato, y no pasar de un año. El valor debe superar el salario que regía antes y respetar el mínimo del año. Para corregir un valor de la misma fecha se marca «Reemplazar». Cada registro queda en `NmTrazaProceso` como `RegistrarAumento`. El salario base de Talento Humano y su historial se actualizan con el aumento: al registrarlo si ya rige, o al llegar la fecha mediante `AumentosTalentoWorker`, que revisa cada hora. Después, «Actualizar salarios desde nómina» conserva ese valor. El ajuste masivo al mínimo hace lo mismo. Procedimientos: `usp_Nm_ActualizarSalarioTalento`, `usp_Nm_ConsultarSalarios` y `usp_Nm_RegistrarAumento`, en `Database/NominaSalarioMinimo.sql`.

## Eliminación de registros

Solo el rol **Administrador** ve el botón **Eliminar** en periodos, liquidaciones, bases, novedades, ausencias, contratos, colaboradores, catálogos, conceptos, parámetros anuales, reglas, obligaciones, saldos, vacaciones, mapas y asientos. El procedimiento `usp_Nm_EliminarRegistro` (`Database/NominaEliminacion.sql`) vuelve a comprobar el rol, la versión y las dependencias, y guarda en `NmTrazaProceso` una copia de lo eliminado.

Eliminar un periodo retira también sus novedades, cuotas, días, bases, revisiones y cálculos. Las liquidaciones aprobadas o cerradas deben reversarse antes. Un registro en uso no se elimina: el mensaje indica dónde se usa. La empresa, la auditoría y la información importada del origen no se eliminan.

## Instalación y verificación

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project SigavCCV.csproj -- --ajustar-nomina-2027
dotnet run --project Tests/Normativa2027 -- .
```

El comando aplica las reglas a la única empresa activa. En instalaciones con varias empresas la selección se realiza desde Normativa. Los cruces con reglas o resultados existentes se rechazan; no se sustituyen silenciosamente.

La prueba verifica fronteras de tarifas y topes, transporte proporcional, tabla de retención, protección de UVT pendiente, salario histórico, regla por vigencia, perfil tributario, guardado MVC y cálculo integrado. Para comprobar el motor sin publicar una UVT artificial se utiliza una transacción no confirmada que revierte tanto el dato sintético como sus resultados. Los registros institucionales ficticios se eliminan al finalizar.
