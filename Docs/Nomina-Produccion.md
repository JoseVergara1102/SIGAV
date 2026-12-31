# Nómina: alcance funcional y condiciones de producción

Este documento describe los procesos necesarios y el estado real del código. **El módulo aún no está listo para liquidar ni pagar nómina en producción.**

Los datos base, usuarios y permisos se guardan en SigavSeguridad. Nómina sigue reservada a la cuenta admin con rol Administrador. Tickets utiliza sus permisos existentes.

## Alcance de la implementación actual

Empresas, catálogos, empleados, contratos, parámetros anuales y conceptos; borradores y apertura, bloqueo y reapertura de captura de periodos; novedades manuales; CSV e historial; Guía del sistema y preparación para producción. Existe cálculo SQL de pruebas internas por reglas, con revisión, aprobación, cierre y reversos. Incluye obligaciones con cuotas y abonos documentales; saldos por contrato y fecha; vacaciones administrativas con movimientos reversibles; comprobantes históricos imprimibles; mapas de cuentas y asientos internos balanceados con exportación y reverso. No hay liquidación oficial validada, pagos o transmisiones oficiales. Consulta también [Gestión y salidas SQL](Nomina-Gestion-SQL.md).

## Inventario funcional

| Proceso | Estado actual | Responsable |
| --- | --- | --- |
| Empresa y organización | Parcial | Administración / Nómina |
| Empleados y expediente | Parcial | Talento Humano / Nómina |
| Contratos y evolución salarial | Parcial | Talento Humano / Nómina |
| Conceptos y reglas por vigencia | Parcial | Nómina / Contabilidad / Revisor normativo |
| Calendarios y periodos | Parcial | Nómina / Aprobador |
| Asistencia, turnos y novedades | Parcial | Jefaturas / Talento Humano / Nómina |
| Motor de liquidación | Parcial | Nómina / Revisor |
| Seguridad social y parafiscales | Parcial | Nómina / Seguridad social |
| Prestaciones y vacaciones | Parcial | Nómina / Contabilidad |
| Préstamos, libranzas y embargos | Parcial | Nómina / Jurídica / Tesorería |
| Retención y certificados tributarios | Parcial | Nómina / Tributaria |
| Revisión y aprobación | Parcial | Revisor / Aprobador |
| Tesorería y pagos | Parcial | Tesorería / Aprobador |
| Comprobantes y autoservicio | Parcial | Nómina / Empleado |
| Contabilización | Parcial | Contabilidad |
| Documento soporte de nómina electrónica | Pendiente | Nómina / Tributaria / Proveedor |
| Terminación y liquidación definitiva | Parcial | Talento Humano / Nómina / Jurídica |
| Acumulados, migración y reportes | Parcial | Nómina / Contabilidad / Migración |
| Seguridad, auditoría y datos personales | Parcial | Sistemas / Responsable de datos |
| Operación, recuperación y soporte | Parcial | Sistemas / Soporte |
| Guía del sistema y aceptación | Disponible | Líder de Nómina / Usuarios |

## Empresa y organización

**Estado:** Parcial. La empresa se consulta directamente desde Organización institucional de Configuración; los catálogos propios de Nómina se administran por separado.

- Empresa, identificación fiscal, establecimientos, sedes, centros de costo y distribución porcentual.
- Régimen laboral y tributario, clase de aportante, exoneraciones y convenios aplicables.
- Cuentas pagadoras, calendarios, responsables y parámetros por empresa.

**Evidencia de aceptación:** Ficha empresarial aprobada y estructura de costos conciliada.

**Responsable:** Administración / Nómina

## Empleados y expediente

**Estado:** Parcial. Identificación, contacto y estado del empleado disponibles.

- Identificación única, datos personales, residencia, beneficiarios y dependientes cuando apliquen.
- Afiliaciones, tipo y subtipo de cotizante, cambios de entidad y novedades de ingreso o retiro.
- Documentos, autorizaciones, datos de pago verificados y vinculación controlada con Talento Humano.

**Evidencia de aceptación:** Expediente completo y datos bancarios verificados por un responsable.

**Responsable:** Talento Humano / Nómina

## Contratos y evolución salarial

**Estado:** Parcial. Registro de condiciones, salario, horas, afiliaciones y datos de pago disponible.

- Modalidad contractual, vigencia, cargo, jornada, tipo de salario y condiciones pactadas.
- Prórrogas, otrosíes, incrementos y cambios de cargo o centro de costo con fechas efectivas.
- Historia salarial y de afiliaciones que permita recalcular sin alterar periodos anteriores.

**Evidencia de aceptación:** Contrato y cambios soportados; reconstrucción de condiciones vigentes a cualquier fecha.

**Responsable:** Talento Humano / Nómina

## Conceptos y reglas por vigencia

**Estado:** Parcial. Catálogos, parámetros y reglas de cálculo SQL fechadas disponibles para pruebas; falta la matriz normativa completa.

- Devengos, deducciones, aportes y provisiones con código, naturaleza, unidad y contabilización.
- Fórmulas controladas, dependencias, bases, topes, redondeos y prioridades de cálculo.
- Reglas versionadas por fecha, empresa y régimen; fuente normativa y revisión independiente.
- Cambios de jornada y recargos aplicados por fecha efectiva, sin reemplazar reglas históricas.

**Evidencia de aceptación:** Matriz de conceptos y resultados esperados aprobada para cada vigencia.

**Responsable:** Nómina / Contabilidad / Revisor normativo

## Calendarios y periodos

**Estado:** Parcial. Borradores y apertura, bloqueo y reapertura de captura disponibles.

- Calendarios por empresa, grupo y periodicidad; cortes, fechas de pago y periodos extraordinarios.
- Estados separados de captura, cálculo, revisión, aprobación, pago y cierre definitivo.
- Permisos y motivos para reapertura; conciliación y bloqueo de periodos ya pagados.

**Evidencia de aceptación:** Transiciones autorizadas y periodo cerrado que no pueda modificarse directamente.

**Responsable:** Nómina / Aprobador

## Asistencia, turnos y novedades

**Estado:** Parcial. Captura manual de cantidades, valores y soportes por periodo disponible.

- Importación validada de asistencia y novedades con vista previa, errores por fila y control de duplicados.
- Turnos, festivos, horas ordinarias, suplementarias, nocturnas, dominicales y descansos.
- Ausencias, licencias, incapacidades y suspensiones con fechas, soportes y aprobación.
- Autorizaciones, trazabilidad del origen y tratamiento de novedades retroactivas.

**Evidencia de aceptación:** Novedades aprobadas conciliadas con asistencia y soportes.

**Responsable:** Jefaturas / Talento Humano / Nómina

## Motor de liquidación

**Estado:** Parcial. Calcula pruebas y, desde la fecha que autorice la empresa, nómina oficial. Conserva versiones, bases y desglose. Falta conciliar un ciclo paralelo con resultados aprobados.

- Cálculo individual y masivo de salario, auxilios, variables, recargos, descuentos y neto.
- Prorrateos por ingresos, retiros y ausencias; salario integral, ajustes y retroactivos.
- Desglose de bases y fórmulas por empleado y concepto; comparación con el periodo anterior.
- Resultado reproducible, versión de reglas y datos congelados; recalcular sin duplicar movimientos.
- Alertas por netos negativos, diferencias y deducciones superiores a límites aplicables.

**Evidencia de aceptación:** Casos de cálculo aprobados y nómina paralela conciliada por empleado, concepto y total.

**Responsable:** Nómina / Revisor

## Seguridad social y parafiscales

**Estado:** Parcial. Calcula salud, pensión, ARL, caja, ICBF y SENA de 2027 por contrato y ajusta el mes completo; resume los aportes por entidad y persona con sus novedades. No genera el archivo PILA y la solidaridad desde abril de 2027 requiere confirmar la tabla.

- IBC, días, bases mínimas y máximas, tipos de cotizante y novedades de afiliación.
- Salud, pensión, solidaridad cuando corresponda, ARL, cajas, SENA e ICBF y exoneraciones aplicables.
- Ausencias, incapacidades, licencias, ingresos, retiros y variaciones según la planilla vigente.
- Archivo o integración con el operador PILA, validación, correcciones y conciliación del pago.

**Evidencia de aceptación:** Planilla aceptada en pruebas por el operador y conciliación de aportes.

**Responsable:** Nómina / Seguridad social

## Prestaciones y vacaciones

**Estado:** Parcial. Saldos soportados por contrato y fecha; la nómina oficial causa prima, cesantías, intereses y días de vacaciones. Prestaciones liquida, aprueba y anula cada pago. Falta registrar los saldos iniciales.

- Prima, cesantías, intereses y provisiones con bases e historia de salarios.
- Vacaciones causadas, disfrutadas, compensadas y pendientes con solicitudes y aprobación.
- Promedios, suspensiones, fracciones de periodo y saldos iniciales soportados.
- Conciliación de causación, provisión, obligación y pago.

**Evidencia de aceptación:** Saldos por trabajador conciliados y cálculos de ejemplo aprobados.

**Responsable:** Nómina / Contabilidad

## Préstamos, libranzas y embargos

**Estado:** Parcial. Obligaciones, capital, cuotas por periodo, reservas, abonos documentales y cancelación de cuotas disponibles. Faltan intereses, prioridades y límites legales por régimen.

- Entidad, autorización, capital, cuotas, vigencias, prioridades y saldo.
- Embargos con soporte, beneficiario y reglas de descuento aplicables.
- Pausas, abonos, cancelaciones y tratamiento de cuotas insuficientes.
- Aplicación única por liquidación y reversos con trazabilidad.

**Evidencia de aceptación:** Obligaciones y cuotas conciliadas con sus autorizaciones y terceros.

**Responsable:** Nómina / Jurídica / Tesorería

## Retención y certificados tributarios

**Estado:** Parcial. Con la UVT oficial muestra una retención de referencia sin deducciones personales; el valor definitivo se registra como novedad.

- Procedimiento aplicable, bases, depuración, rentas exentas, deducciones, límites y tablas por vigencia.
- Soportes y vigencias de dependientes, salud, vivienda y demás tratamientos aplicables.
- Acumulados anuales, ajustes y conciliación de retenciones.
- Certificados de ingresos y retenciones y archivos tributarios que correspondan.

**Evidencia de aceptación:** Depuración revisada y certificados conciliados con los acumulados.

**Responsable:** Nómina / Tributaria

## Revisión y aprobación

**Estado:** Parcial. Existen revisión, aprobación, cierre y reversos SQL de pruebas internas. No hay separación de funciones bajo la restricción de acceso exclusivo a admin.

- Responsables y permisos de preparación, revisión, aprobación y pago separados.
- Comparativos, alertas, observaciones, devolución y evidencia de aprobación.
- Aprobación sobre una versión exacta e inmutable de la liquidación.
- Cambios posteriores que invaliden la aprobación y requieran nueva revisión.

**Evidencia de aceptación:** Aprobación registrada por un responsable distinto al preparador.

**Responsable:** Revisor / Aprobador

## Tesorería y pagos

**Estado:** Parcial. Prepara la relación de pago por persona, la exporta a CSV, evita pagos duplicados y registra la confirmación del banco. No usa el formato propio de cada banco ni transfiere dinero.

- Bancos, cuentas verificadas, cuentas pagadoras y formato acordado con la entidad financiera.
- Lotes por empresa y cuenta; autorización, archivo bancario y huella de la versión aprobada.
- Respuestas del banco, rechazos, pagos parciales, reintentos y prevención de pagos duplicados.
- Conciliación entre netos aprobados, archivos enviados y pagos efectivamente confirmados.

**Evidencia de aceptación:** Prueba bancaria y conciliación de un lote sin diferencias ni duplicados.

**Responsable:** Tesorería / Aprobador

## Comprobantes y autoservicio

**Estado:** Parcial. Comprobantes internos por trabajador desde resultados históricos, impresión y CSV disponibles. No acreditan pago; faltan entrega y portal del empleado.

- Comprobante por empleado con periodo, devengos, deducciones, bases y neto aprobado.
- Descarga individual y masiva, entrega y registro de consulta o envío.
- Portal con acceso exclusivo a los documentos propios y atención de reclamos.
- Versiones corregidas vinculadas a su emisión original.

**Evidencia de aceptación:** Comprobantes conciliados con la liquidación y prueba de privacidad del portal.

**Responsable:** Nómina / Empleado

## Contabilización

**Estado:** Parcial. Cuentas por concepto y centro de costo, terceros por entidad y comprobantes de nómina, provisiones, aportes, prestaciones y pagos que SIGAV Contabilidad recibe y reversa. Falta la aprobación de las cuentas por un contador.

- Cuentas, terceros, centros de costo, distribuciones, fuentes y reglas por concepto.
- Causaciones de nómina, prestaciones, aportes, provisiones y pagos.
- Asientos balanceados, integración o exportación acordada y confirmación de recepción.
- Correcciones y reversos controlados; conciliación entre nómina y mayor contable.

**Evidencia de aceptación:** Asiento aceptado por el sistema contable y conciliación sin diferencias.

**Responsable:** Contabilidad

## Documento soporte de nómina electrónica

**Estado:** Pendiente. No hay generación, firma, transmisión ni validación DIAN.

- Identificación del obligado y modalidad de software o proveedor elegida.
- Habilitación, identificadores, certificado y anexo técnico aplicable.
- Generación y firma del documento y de notas de ajuste; transmisión y consulta de respuesta.
- Conservación del XML y respuesta de validación, control de rechazos y reintentos.
- Conciliación mensual con pagos y acumulados, incluida atención de contingencias.

**Evidencia de aceptación:** Pruebas de habilitación y documentos con respuesta de validación conservada.

**Responsable:** Nómina / Tributaria / Proveedor

## Terminación y liquidación definitiva

**Estado:** Parcial. La liquidación definitiva se calcula, ajusta, aprueba, paga, contabiliza y revierte; desactiva el contrato al registrarse. La nómina final del periodo paga los últimos días. Los documentos de retiro se gestionan aparte.

- Causa y fecha, novedades finales, saldos y condiciones contractuales vigentes.
- Salarios pendientes, prestaciones, vacaciones e indemnizaciones cuando correspondan.
- Deducciones autorizadas, revisión, pago y documentos de retiro.
- Cierre de obligaciones y conservación del expediente e historia del empleado.

**Evidencia de aceptación:** Liquidación revisada y conciliada con el pago y los documentos de terminación.

**Responsable:** Talento Humano / Nómina / Jurídica

## Acumulados, migración y reportes

**Estado:** Parcial. Listados, comparativo mensual y acumulado anual por colaborador, con CSV. La historia importada se consulta aparte.

- Saldos iniciales con fecha de corte, fuente, validaciones y conciliación de la migración.
- Acumulados por empleado, concepto, empresa, periodo y año.
- Comparativos, costos, bases, provisiones, pagos, retenciones y conciliaciones.
- Reprocesos versionados y exportaciones controladas sin alterar la historia.

**Evidencia de aceptación:** Totales históricos firmados y reportes reconciliables con sus movimientos.

**Responsable:** Nómina / Contabilidad / Migración

## Seguridad, auditoría y datos personales

**Estado:** Parcial. Autenticación central, acceso exclusivo de admin, concurrencia e historial básico disponibles.

- Permisos por función, empresa y dato; separación de preparación, revisión, aprobación y pago.
- Auditoría de valores anteriores y posteriores, motivo, actor y versión de registros sensibles.
- Protección de credenciales y documentos, privacidad del portal, retención y acceso controlado.
- Controles de sesión, trazabilidad de exportaciones y pruebas de acceso indebido.

**Evidencia de aceptación:** Matriz de accesos y evidencias de pruebas de seguridad y privacidad.

**Responsable:** Sistemas / Responsable de datos

## Operación, recuperación y soporte

**Estado:** Parcial. Existe la mesa de Tickets; no hay evidencias de despliegue ni recuperación específica de Nómina.

- Ambientes separados, publicación versionada, conexión y permisos mínimos de servicio.
- Copias de bases y archivos, restauración probada y objetivos de recuperación acordados.
- Monitoreo, alertas, manejo de errores, colas y recuperación de integraciones.
- Pruebas de volumen, continuidad, actualizaciones normativas y procedimiento de reversión.
- Responsables, canales de soporte, prioridades y tiempos de atención.

**Evidencia de aceptación:** Restauración ejecutada, alertas verificadas y manual operativo probado.

**Responsable:** Sistemas / Soporte

## Guía del sistema y aceptación

**Estado:** Disponible. Guía de uso, alcance funcional y diagnóstico de preparación disponibles.

- Instrucciones por proceso: requisitos, pasos, resultados, errores y responsables.
- Procedimientos de cierre, corrección, integración, recuperación y escalamiento a Tickets.
- Capacitación y aceptación de usuarios sobre los procesos efectivamente implementados.
- Registro de versiones de reglas, aplicación y documentos de operación.

**Evidencia de aceptación:** Guía publicada y aceptación de usuarios para cada proceso habilitado.

**Responsable:** Líder de Nómina / Usuarios

## Casos mínimos de aceptación del motor y del cierre

- Mes completo, ingreso y retiro a mitad de periodo; contratos con distintas periodicidades y salarios.
- Horas y recargos que atraviesan cambios de fecha, jornada o regla; festivos y descansos.
- Incapacidades, licencias remuneradas y no remuneradas, vacaciones y suspensiones.
- Devengos variables, deducciones, topes, exoneraciones y tratamientos por tipo de cotizante.
- Prima, cesantías, intereses, provisiones, vacaciones, saldos iniciales y liquidaciones definitivas.
- Retención, acumulados y cambios de vigencia.
- Recalcular con los mismos datos no duplica valores; cada resultado explica sus bases y reglas.
- Cambiar una liquidación aprobada exige nueva revisión; lo pagado no se modifica directamente.
- Banco, PILA, DIAN y contabilidad: aceptación, rechazo, tiempo de espera, reintento y conciliación.
- Segunda ejecución del mismo lote no duplica pagos ni documentos.
- Exportaciones y portal respetan permisos y privacidad.
- Restauración probada, reversión de publicación y continuidad verificadas.

## Secuencia de puesta en marcha

1. Confirmar empresa, régimen, personal, vigencia y responsables.
2. Acordar banco, operador PILA, proveedor DIAN, sistema contable y formatos.
3. Aprobar la matriz de conceptos, reglas, bases y redondeos por vigencia.
4. Conciliar datos maestros, contratos, saldos iniciales e históricos.
5. Implementar y probar los procesos pendientes; documentar resultados esperados.
6. Ejecutar un ciclo paralelo y cerrar diferencias por trabajador, concepto y total.
7. Validar integraciones y separar preparación, revisión, aprobación y pago.
8. Probar recuperación, monitoreo y reversión; capacitar a los responsables.
9. Registrar aceptación y autorizar una puesta en marcha controlada.

## Información pendiente del empleador

Empresa y régimen laboral y tributario; tipos de trabajadores; banco y formato de dispersión; operador PILA; proveedor o modalidad de nómina electrónica; plan de cuentas; fecha de corte; históricos y responsables. No enviar contraseñas ni certificados en documentos o Tickets.

## Accesos en la aplicación

- Selector inicial: /
- Tickets: /Cuenta/Login?modulo=tk
- Guía de Nómina: /Nomina/Guia
- Preparación para producción: /Nomina/Produccion
- Guía general filtrada por Nómina: /Guia?grupo=Nomina

## Fuentes oficiales de Colombia

La aplicabilidad debe revisarse por régimen y vigencia. Los enlaces son referencias para la parametrización y no certifican los cálculos de la aplicación.

- [DIAN: documento soporte de pago de nómina electrónica](https://www.dian.gov.co/impuestos/Paginas/Sistema-de-Factura-Electronica/Documento-Soporte-de-Pago-de-Nomina-Electronica.aspx): Alcance y requisitos del documento soporte y acceso al marco técnico.
- [DIAN: Resolución 227 de 2025](https://normograma.dian.gov.co/dian/compilacion/docs/resolucion_dian_0227_2025.htm): Revisar el texto consolidado aplicable y los anexos técnicos antes de integrar.
- [UGPP: empleadores](https://www.ugpp.gov.co/empleadores/): Obligaciones de aportes y relación con la planilla PILA.
- [Función Pública: Ley 2101 de 2021](https://www.funcionpublica.gov.co/eva/gestornormativo/norma.php?i=166506): Jornada laboral y aplicación gradual según el régimen del empleador.
- [Función Pública: Ley 2466 de 2025](https://www.funcionpublica.gov.co/eva/gestornormativo/norma.php?i=260676): Cambios laborales que requieren reglas y fechas de vigencia verificadas.
