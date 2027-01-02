namespace Sigav.Areas.Nomina.Models;

public record RequisitoFuncionalNm(string Codigo,string Titulo,string Estado,string AlcanceActual,string[] Requisitos,string Evidencia,string Responsable,string? Controlador=null);
public record FuenteNomina(string Nombre,string Url,string Uso);
public static class AlcanceProduccionNomina
{
    public static readonly RequisitoFuncionalNm[] Funciones = [
        new("empresa","Empresa y organización","Parcial","La empresa se consulta directamente desde Organización institucional de Configuración; los catálogos propios de Nómina se administran por separado.",
            ["Empresa, identificación fiscal, establecimientos, sedes, centros de costo y distribución porcentual.","Régimen laboral y tributario, clase de aportante, exoneraciones y convenios aplicables.","Cuentas pagadoras, calendarios, responsables y parámetros por empresa."],
            "Ficha empresarial aprobada y estructura de costos conciliada.","Administración / Nómina","Empresas"),
        new("personas","Empleados y expediente","Parcial","Identificación, contacto y estado del empleado disponibles.",
            ["Identificación única, datos personales, residencia, beneficiarios y dependientes cuando apliquen.","Afiliaciones, tipo y subtipo de cotizante, cambios de entidad y novedades de ingreso o retiro.","Documentos, autorizaciones, datos de pago verificados y vinculación controlada con Talento Humano."],
            "Expediente completo y datos bancarios verificados por un responsable.","Talento Humano / Nómina","Empleados"),
        new("contratos","Contratos y evolución salarial","Parcial","Registro de condiciones, salario, horas, afiliaciones y datos de pago disponible.",
            ["Modalidad contractual, vigencia, cargo, jornada, tipo de salario y condiciones pactadas.","Prórrogas, otrosíes, incrementos y cambios de cargo o centro de costo con fechas efectivas.","Historia salarial y de afiliaciones que permita recalcular sin alterar periodos anteriores."],
            "Contrato y cambios soportados; reconstrucción de condiciones vigentes a cualquier fecha.","Talento Humano / Nómina","Contratos"),
        new("reglas","Conceptos y reglas por vigencia","Parcial","Catálogos, parámetros y reglas de cálculo SQL fechadas disponibles; falta la matriz normativa completa.",
            ["Devengos, deducciones, aportes y provisiones con código, naturaleza, unidad y contabilización.","Fórmulas controladas, dependencias, bases, topes, redondeos y prioridades de cálculo.","Reglas versionadas por fecha, empresa y régimen; fuente normativa y revisión independiente.","Cambios de jornada y recargos aplicados por fecha efectiva, sin reemplazar reglas históricas."],
            "Matriz de conceptos y resultados esperados aprobada para cada vigencia.","Nómina / Contabilidad / Revisor normativo","Conceptos"),
        new("periodos","Calendarios y periodos","Parcial","Borradores y apertura, bloqueo y reapertura de captura disponibles.",
            ["Calendarios por empresa, grupo y periodicidad; cortes, fechas de pago y periodos extraordinarios.","Estados separados de captura, cálculo, revisión, aprobación, pago y cierre definitivo.","Permisos y motivos para reapertura; conciliación y bloqueo de periodos ya pagados."],
            "Transiciones autorizadas y periodo cerrado que no pueda modificarse directamente.","Nómina / Aprobador","Periodos"),
        new("tiempo","Asistencia, turnos y novedades","Parcial","Captura manual de cantidades, valores y soportes por periodo disponible.",
            ["Importación validada de asistencia y novedades con vista previa, errores por fila y control de duplicados.","Turnos, festivos, horas ordinarias, suplementarias, nocturnas, dominicales y descansos.","Ausencias, licencias, incapacidades y suspensiones con fechas, soportes y aprobación.","Autorizaciones, trazabilidad del origen y tratamiento de novedades retroactivas."],
            "Novedades aprobadas conciliadas con asistencia y soportes.","Jefaturas / Talento Humano / Nómina","Novedades"),
        new("liquidacion","Motor de liquidación","Parcial","Calcula la nómina y conserva versiones, bases y desglose. Falta conciliar un ciclo paralelo con resultados aprobados.",
            ["Cálculo individual y masivo de salario, auxilios, variables, recargos, descuentos y neto.","Prorrateos por ingresos, retiros y ausencias; salario integral, ajustes y retroactivos.","Desglose de bases y fórmulas por empleado y concepto; comparación con el periodo anterior.","Resultado reproducible, versión de reglas y datos congelados; recalcular sin duplicar movimientos.","Alertas por netos negativos, diferencias y deducciones superiores a límites aplicables."],
            "Casos de cálculo aprobados y nómina paralela conciliada por empleado, concepto y total.","Nómina / Revisor"),
        new("seguridad-social","Seguridad social y parafiscales","Parcial","Calcula salud, pensión, ARL, caja, ICBF y SENA de 2027 por contrato y ajusta el mes completo; resume los aportes por entidad y persona con sus novedades. No genera el archivo PILA y la solidaridad desde abril de 2027 requiere confirmar la tabla.",
            ["IBC, días, bases mínimas y máximas, tipos de cotizante y novedades de afiliación.","Salud, pensión, solidaridad cuando corresponda, ARL, cajas, SENA e ICBF y exoneraciones aplicables.","Ausencias, incapacidades, licencias, ingresos, retiros y variaciones según la planilla vigente.","Archivo o integración con el operador PILA, validación, correcciones y conciliación del pago."],
            "Planilla aceptada por el operador y conciliación de aportes.","Nómina / Seguridad social","Aportes"),
        new("prestaciones","Prestaciones y vacaciones","Parcial","Saldos soportados por contrato y fecha; cada nómina aprobada causa prima, cesantías, intereses y días de vacaciones. Prestaciones liquida, aprueba y anula cada pago. Falta registrar los saldos iniciales.",
            ["Prima, cesantías, intereses y provisiones con bases e historia de salarios.","Vacaciones causadas, disfrutadas, compensadas y pendientes con solicitudes y aprobación.","Promedios, suspensiones, fracciones de periodo y saldos iniciales soportados.","Conciliación de causación, provisión, obligación y pago."],
            "Saldos por trabajador conciliados y cálculos de ejemplo aprobados.","Nómina / Contabilidad","Vacaciones"),
        new("descuentos","Préstamos, libranzas y embargos","Parcial","Obligaciones, capital, cuotas por periodo, reservas, abonos documentales y cancelación de cuotas disponibles. Faltan intereses, prioridades y límites legales por régimen.",
            ["Entidad, autorización, capital, cuotas, vigencias, prioridades y saldo.","Embargos con soporte, beneficiario y reglas de descuento aplicables.","Pausas, abonos, cancelaciones y tratamiento de cuotas insuficientes.","Aplicación única por liquidación y reversos con trazabilidad."],
            "Obligaciones y cuotas conciliadas con sus autorizaciones y terceros.","Nómina / Jurídica / Tesorería","Obligaciones"),
        new("retencion","Retención y certificados tributarios","Parcial","Descuenta sola la retención de salarios en la última quincena (procedimiento 1, 25 % exento con tope anual de 790 UVT). Dependientes, vivienda, prepagada y aportes voluntarios se ajustan con una novedad.",
            ["Procedimiento aplicable, bases, depuración, rentas exentas, deducciones, límites y tablas por vigencia.","Soportes y vigencias de dependientes, salud, vivienda y demás tratamientos aplicables.","Acumulados anuales, ajustes y conciliación de retenciones.","Certificados de ingresos y retenciones y archivos tributarios que correspondan."],
            "Depuración revisada y certificados conciliados con los acumulados.","Nómina / Tributaria"),
        new("aprobacion","Revisión y aprobación","Parcial","Existen revisión, aprobación, cierre y reversos. No hay separación de funciones bajo la restricción de acceso exclusivo a admin.",
            ["Responsables y permisos de preparación, revisión, aprobación y pago separados.","Comparativos, alertas, observaciones, devolución y evidencia de aprobación.","Aprobación sobre una versión exacta e inmutable de la liquidación.","Cambios posteriores que invaliden la aprobación y requieran nueva revisión."],
            "Aprobación registrada por un responsable distinto al preparador.","Revisor / Aprobador"),
        new("pagos","Tesorería y pagos","Parcial","Prepara la relación de pago por persona, la exporta a CSV, evita pagos duplicados y registra la confirmación del banco. No usa el formato propio de cada banco ni transfiere dinero.",
            ["Bancos, cuentas verificadas, cuentas pagadoras y formato acordado con la entidad financiera.","Lotes por empresa y cuenta; autorización, archivo bancario y huella de la versión aprobada.","Respuestas del banco, rechazos, pagos parciales, reintentos y prevención de pagos duplicados.","Conciliación entre netos aprobados, archivos enviados y pagos efectivamente confirmados."],
            "Verificación bancaria y conciliación de un lote sin diferencias ni duplicados.","Tesorería / Aprobador","Pagos"),
        new("comprobantes","Comprobantes y autoservicio","Parcial","Comprobante final del mes por colaborador, con impresión, envío al correo y XML preparado. Faltan la transmisión a la DIAN y el portal del empleado.",
            ["Comprobante por empleado con periodo, devengos, deducciones, bases y neto aprobado.","Descarga individual y masiva, entrega y registro de consulta o envío.","Portal con acceso exclusivo a los documentos propios y atención de reclamos.","Versiones corregidas vinculadas a su emisión original."],
            "Comprobantes conciliados con la liquidación y revisión de privacidad del portal.","Nómina / Empleado","Comprobantes"),
        new("contabilidad","Contabilización","Parcial","Cuentas por concepto y centro de costo, terceros por entidad y comprobantes de nómina, provisiones, aportes, prestaciones y pagos que SIGAV Contabilidad recibe y reversa. Falta la aprobación de las cuentas por un contador.",
            ["Cuentas, terceros, centros de costo, distribuciones, fuentes y reglas por concepto.","Causaciones de nómina, prestaciones, aportes, provisiones y pagos.","Asientos balanceados, integración o exportación acordada y confirmación de recepción.","Correcciones y reversos controlados; conciliación entre nómina y mayor contable."],
            "Asiento aceptado por el sistema contable y conciliación sin diferencias.","Contabilidad","Contabilidad"),
        new("electronica","Documento soporte de nómina electrónica","Pendiente","No hay generación, firma, transmisión ni validación DIAN.",
            ["Identificación del obligado y modalidad de software o proveedor elegida.","Habilitación, identificadores, certificado y anexo técnico aplicable.","Generación y firma del documento y de notas de ajuste; transmisión y consulta de respuesta.","Conservación del XML y respuesta de validación, control de rechazos y reintentos.","Conciliación mensual con pagos y acumulados, incluida atención de contingencias."],
            "Habilitación y documentos con respuesta de validación conservada.","Nómina / Tributaria / Proveedor"),
        new("retiros","Terminación y liquidación definitiva","Parcial","La liquidación definitiva se calcula, ajusta, aprueba, paga y contabiliza; fija la fecha final del contrato. La nómina final del periodo la cierra. Los documentos de retiro se gestionan aparte.",
            ["Causa y fecha, novedades finales, saldos y condiciones contractuales vigentes.","Salarios pendientes, prestaciones, vacaciones e indemnizaciones cuando correspondan.","Deducciones autorizadas, revisión, pago y documentos de retiro.","Cierre de obligaciones y conservación del expediente e historia del empleado."],
            "Liquidación revisada y conciliada con el pago y los documentos de terminación.","Talento Humano / Nómina / Jurídica","Prestaciones"),
        new("historicos","Acumulados, migración y reportes","Parcial","Listados, comparativo mensual y acumulado anual por colaborador, con CSV. La historia importada se consulta aparte.",
            ["Saldos iniciales con fecha de corte, fuente, validaciones y conciliación de la migración.","Acumulados por empleado, concepto, empresa, periodo y año.","Comparativos, costos, bases, provisiones, pagos, retenciones y conciliaciones.","Reprocesos versionados y exportaciones controladas sin alterar la historia."],
            "Totales históricos firmados y reportes reconciliables con sus movimientos.","Nómina / Contabilidad / Migración","Reportes"),
        new("seguridad","Seguridad, auditoría y datos personales","Parcial","Autenticación central, acceso exclusivo de admin, concurrencia e historial básico disponibles.",
            ["Permisos por función, empresa y dato; separación de preparación, revisión, aprobación y pago.","Auditoría de valores anteriores y posteriores, motivo, actor y versión de registros sensibles.","Protección de credenciales y documentos, privacidad del portal, retención y acceso controlado.","Controles de sesión, trazabilidad de exportaciones y revisión de acceso indebido."],
            "Matriz de accesos y evidencias de seguridad y privacidad.","Sistemas / Responsable de datos"),
        new("operacion","Operación, recuperación y soporte","Parcial","Existe la mesa de Tickets; no hay evidencias de despliegue ni recuperación específica de Nómina.",
            ["Ambientes separados, publicación versionada, conexión y permisos mínimos de servicio.","Copias de bases y archivos, restauración probada y objetivos de recuperación acordados.","Monitoreo, alertas, manejo de errores, colas y recuperación de integraciones.","Verificación de volumen, continuidad, actualizaciones normativas y procedimiento de reversión.","Responsables, canales de soporte, prioridades y tiempos de atención."],
            "Restauración ejecutada, alertas verificadas y manual operativo probado.","Sistemas / Soporte"),
        new("guia","Guía del sistema y aceptación","Disponible","Guía de uso, alcance funcional y diagnóstico de preparación disponibles.",
            ["Instrucciones por proceso: requisitos, pasos, resultados, errores y responsables.","Procedimientos de cierre, corrección, integración, recuperación y escalamiento a Tickets.","Capacitación y aceptación de usuarios sobre los procesos efectivamente implementados.","Registro de versiones de reglas, aplicación y documentos de operación."],
            "Guía publicada y aceptación de usuarios para cada proceso habilitado.","Líder de Nómina / Usuarios","Guia")
    ];

    public static readonly FuenteNomina[] Fuentes = [
        new("DIAN: documento soporte de pago de nómina electrónica","https://www.dian.gov.co/impuestos/Paginas/Sistema-de-Factura-Electronica/Documento-Soporte-de-Pago-de-Nomina-Electronica.aspx","Alcance y requisitos del documento soporte y acceso al marco técnico."),
        new("DIAN: Resolución 227 de 2025","https://normograma.dian.gov.co/dian/compilacion/docs/resolucion_dian_0227_2025.htm","Revisar el texto consolidado aplicable y los anexos técnicos antes de integrar."),
        new("UGPP: empleadores","https://www.ugpp.gov.co/empleadores/","Obligaciones de aportes y relación con la planilla PILA."),
        new("Función Pública: Ley 2101 de 2021","https://www.funcionpublica.gov.co/eva/gestornormativo/norma.php?i=166506","Jornada laboral y aplicación gradual según el régimen del empleador."),
        new("Función Pública: Ley 2466 de 2025","https://www.funcionpublica.gov.co/eva/gestornormativo/norma.php?i=260676","Cambios laborales que requieren reglas y fechas de vigencia verificadas.")
    ];
}

public record ControlPreparacionNm(string Nombre,bool Cumple,string Evidencia);
public class PreparacionNominaVista
{
    public int Anio {get;set;}
    public NmEmpresa? Empresa {get;set;}
    public List<NmEmpresa> Empresas {get;set;}=[];
    public List<ControlPreparacionNm> Controles {get;set;}=[];
    public bool ConsultaDisponible {get;set;}=true;
    // La captura de datos no habilita una nómina de pago: los procesos pendientes siguen bloqueando la salida.
    public bool ListaParaProduccion=>ConsultaDisponible&&Controles.All(c=>c.Cumple)&&AlcanceProduccionNomina.Funciones.All(f=>f.Estado=="Disponible");
}
