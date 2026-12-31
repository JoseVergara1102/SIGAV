using System.Text;
using Sigav.Areas.Nomina.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.Nomina;

public static class DocumentacionNomina
{
    public static GuiaProcesoInstitucional Describir(Modulo modulo)
    {
        var pasos=modulo.Controlador switch {
            "Empresas"=>new[]{"Consulta el nombre, NIT y contacto de la organización institucional.","Actualiza esos datos desde Configuración / Organización institucional, según tus permisos.","Utiliza la misma empresa en contratos y periodos de Nómina."},
            "Catalogos"=>["Selecciona el catálogo que vas a administrar.","Registra código, nombre, descripción y estado.","Usa entidades del tipo correcto al completar los contratos."],
            "Parametros"=>["Selecciona la vigencia de los valores.","Registra valores revisados y la fuente de soporte.","Verifica que exista la vigencia antes de abrir un periodo."],
            "Conceptos"=>["Registra código, nombre, naturaleza y unidad.","Revisa las marcas de salario y bases con el responsable de Nómina.","Conserva la naturaleza de conceptos utilizados; crea otro para una clasificación diferente."],
            "Empleados"=>["Busca por identificación o nombre antes de crear.","Registra identificación, nombres, apellidos y contacto.","Verifica el estado del empleado antes de vincular un contrato."],
            "Contratos"=>["Selecciona empleado y empresa activos.","Completa cargo, centro de costo, fechas, salario, horas y periodicidad.","Registra afiliaciones y datos de pago; comprueba el grupo de nómina.","Los contratos con novedades conservan sus condiciones históricas."],
            "Periodos"=>["Elige el mes en Abrir periodo; el código, las quincenas y las fechas se proponen solos.","Ábrelo de una vez, o déjalo en borrador y ábrelo después desde el listado.","Bloquea la captura para revisión; reabre si necesitas corregir.","El bloqueo de captura no liquida ni paga la nómina."],
            "Novedades"=>["Selecciona un periodo abierto y un contrato coincidente.","Registra concepto, fecha, cantidad, valor total y soporte.","Verifica las fechas y evita referencias duplicadas.","Consulta las novedades antes de bloquear la captura."],
            "Reportes"=>["Elige el conjunto de datos a consultar.","Exporta el CSV y verifica sus totales de entrada.","Consulta el historial por fecha, usuario y registro.","Los CSV no representan nóminas liquidadas ni pagos."],
            "Reglas"=>["Selecciona empresa y concepto activos.","Registra vigencia, método, factor, divisor y fuente de revisión.","Evita vigencias cruzadas y conserva las reglas usadas en resultados anteriores.","Finaliza la vigencia antes de registrar otra regla futura para el mismo concepto."],
            "Bases"=>["Selecciona un periodo abierto y un contrato coincidente.","Registra los días salariales y las bases revisadas para seguridad social y prestaciones.","Relaciona la fuente de revisión; estas bases no se depuran automáticamente.","Corrige usando la versión actual antes de bloquear la captura."],
            "Liquidaciones"=>["Prepara reglas y bases de todos los contratos del periodo.","Bloquea captura y ejecuta el cálculo.","Revisa resultados, líneas, factores y bases por contrato.","Registra revisión, aprobación y cierre con motivo; revierte antes de corregir.","Al aprobar se causan saldos y se habilitan pagos y contabilidad."],
            "Condiciones"=>["Confirma qué contratos no cotizan pensión y la clase de riesgo ARL de cada uno.","Revisa el porcentaje de cada devengo que entra en salud, parafiscales, prestaciones, vacaciones y ARL.","Completa las reglas de 2027 antes de preparar el primer periodo.","Registra siempre el soporte; cada cambio queda en la traza."],
            "Ausencias"=>["Registra tipo, fechas y número de soporte, sin diagnóstico.","Indica los días acumulados cuando la incapacidad es una prórroga.","Prepara de nuevo los periodos abiertos que toca la ausencia.","Anula con motivo; un periodo calculado debe reversarse antes."],
            "Historial"=>["Consulta las quincenas importadas y sus totales por concepto.","Revisa los controles con diferencias antes de usar el historial como saldo inicial.","Contrasta la ARL con las planillas PILA pagadas."],
            "Retiro"=>["Selecciona colaborador, fecha y causa.","Corrige el promedio variable, los días de vacaciones y las fechas de causación con sus soportes.","Imprime la simulación para revisión; no registra el retiro ni autoriza el pago."],
            "Prestaciones"=>["Selecciona prestación, fecha de corte y modalidad; en un retiro, también colaborador y causa.","Revisa bases, promedios, avisos y descuentos autorizados.","Aprueba para cancelar lo provisionado y preparar el asiento; un retiro termina el contrato.","Calcula después la nómina final del periodo y registra el pago en Pagos."],
            "Pagos"=>["Selecciona un resultado aprobado y la cuenta de origen.","Exporta la relación de personas para el banco.","Confirma con la fecha y la referencia reales; SIGAV no transfiere dinero.","Anula el pago antes de reversar la nómina o la prestación."],
            "Aportes"=>["Selecciona empresa y mes.","Compara los totales por entidad con la planilla del operador.","Revisa días y novedades por persona; exporta a CSV."],
            "Comparativos"=>["Selecciona empresa y mes.","Revisa primero los colaboradores con cambios mayores del 20 %.","Consulta el acumulado anual y expórtalo."],
            "HorasExtras"=>["Elige el periodo: aparecen los colaboradores con horas extras del cuadro de turnos.","Marca si se pagan en la nómina o quedan como compensatorio, por persona o para varias a la vez.","Si el periodo ya estaba calculado, recalcúlalo para que la decisión llegue al pago."],
            "Obligaciones"=>["Registra contrato, concepto de deducción, tercero, capital, cuota, vigencia y soporte; los préstamos aprobados en Talento Humano llegan solos.","La cuota se programa al preparar el periodo; también puedes programarla a mano.","Cancela cuotas sin abonos antes de calcular; conserva su historia.","Registra abonos solo con evidencia documental; el cierre no confirma recaudos."],
            "Saldos"=>["Registra saldos soportados en días de vacaciones o valores de prestaciones.","Consulta los saldos por contrato y fecha de corte.","Corrige con movimientos inversos y motivo; SQL evita saldos negativos incluso en fechas posteriores."],
            "Vacaciones"=>["Prepara el saldo de vacaciones del contrato.","Solicita fechas y días hábiles revisados con soporte.","Aprueba para consumir saldo; cancela para registrar su movimiento inverso.","La solicitud administrativa no causa ni paga automáticamente vacaciones."],
            "Comprobantes"=>["Selecciona una liquidación y consulta sus trabajadores.","Imprime o exporta los resultados históricos.","El comprobante no reemplaza la nómina electrónica."],
            "Contabilidad"=>["Configura las cuentas por empresa y concepto y el neto por pagar.","Genera el asiento de una liquidación aprobada o cerrada.","Revisa débitos, créditos y centros de costo antes de exportar.","Reversar la liquidación revierte su asiento; el CSV no confirma recepción externa."],
            "Produccion"=>["Selecciona empresa y vigencia.","Revisa las comprobaciones de datos registrados.","Despliega el alcance funcional y las evidencias de aceptación.","Resuelve los pendientes de cálculo, aprobaciones e integraciones antes de operar pagos reales."],
            "Guia"=>["Consulta el orden de preparación de maestros, contratos, periodos y novedades.","Revisa errores frecuentes, procesos necesarios y responsables.","Consulta las fuentes oficiales para definir reglas por régimen y vigencia.","Escala incidentes a Tickets con referencias y sin adjuntar secretos."],
            _=>["Prepara empresa, catálogos, parámetros y conceptos.","Registra empleados y contratos.","Abre periodos y captura novedades soportadas.","Consulta la Guía y la preparación para producción para conocer el alcance actual."]
        };
        var requisito=AlcanceProduccionNomina.Funciones.FirstOrDefault(f=>f.Controlador==modulo.Controlador);
        return new(modulo.Codigo,modulo.Nombre,modulo.Descripcion??"Gestión y preparación de los procesos de Nómina.",pasos,requisito?.Evidencia??"Registros base e información de preparación.","Acceso reservado a admin con rol Administrador. Los datos base y las novedades manuales no habilitan liquidación automática, pagos ni transmisiones oficiales.");
    }

    public static string GenerarMarkdown()
    {
        var texto=new StringBuilder("# Nómina: alcance funcional y condiciones de producción\n\n");
        texto.AppendLine("Este documento describe los procesos necesarios y el estado real del código. **El módulo aún no está listo para liquidar ni pagar nómina en producción.**\n");
        texto.AppendLine("Los datos base, usuarios y permisos se guardan en SigavSeguridad. Nómina sigue reservada a la cuenta admin con rol Administrador. Tickets utiliza sus permisos existentes.\n");
        texto.AppendLine("## Alcance de la implementación actual\n\nEmpresas, catálogos, empleados, contratos, parámetros anuales y conceptos; borradores y apertura, bloqueo y reapertura de captura de periodos; novedades manuales; CSV e historial; Guía del sistema y preparación para producción. Existe cálculo SQL por reglas, con revisión, aprobación, cierre y reversos. Incluye obligaciones con cuotas y abonos documentales; saldos por contrato y fecha; vacaciones administrativas con movimientos reversibles; comprobantes históricos imprimibles; mapas de cuentas y asientos balanceados con exportación y reverso. No hay transferencias bancarias ni transmisiones a la DIAN o a la PILA. Consulta también [Gestión y salidas SQL](Nomina-Gestion-SQL.md).\n");
        texto.AppendLine("## Inventario funcional\n\n| Proceso | Estado actual | Responsable |\n| --- | --- | --- |");
        foreach(var f in AlcanceProduccionNomina.Funciones)texto.AppendLine($"| {f.Titulo} | {f.Estado} | {f.Responsable} |");
        foreach(var f in AlcanceProduccionNomina.Funciones)
        {
            texto.AppendLine($"\n## {f.Titulo}\n\n**Estado:** {f.Estado}. {f.AlcanceActual}\n");
            foreach(var requisito in f.Requisitos)texto.AppendLine("- "+requisito);
            texto.AppendLine($"\n**Evidencia de aceptación:** {f.Evidencia}\n\n**Responsable:** {f.Responsable}");
        }
        texto.AppendLine("\n## Casos mínimos de aceptación del motor y del cierre\n\n- Mes completo, ingreso y retiro a mitad de periodo; contratos con distintas periodicidades y salarios.\n- Horas y recargos que atraviesan cambios de fecha, jornada o regla; festivos y descansos.\n- Incapacidades, licencias remuneradas y no remuneradas, vacaciones y suspensiones.\n- Devengos variables, deducciones, topes, exoneraciones y tratamientos por tipo de cotizante.\n- Prima, cesantías, intereses, provisiones, vacaciones, saldos iniciales y liquidaciones definitivas.\n- Retención, acumulados y cambios de vigencia.\n- Recalcular con los mismos datos no duplica valores; cada resultado explica sus bases y reglas.\n- Cambiar una liquidación aprobada exige nueva revisión; lo pagado no se modifica directamente.\n- Banco, PILA, DIAN y contabilidad: aceptación, rechazo, tiempo de espera, reintento y conciliación.\n- Segunda ejecución del mismo lote no duplica pagos ni documentos.\n- Exportaciones y portal respetan permisos y privacidad.\n- Restauración probada, reversión de publicación y continuidad verificadas.\n");
        texto.AppendLine("## Secuencia de puesta en marcha\n\n1. Confirmar empresa, régimen, personal, vigencia y responsables.\n2. Acordar banco, operador PILA, proveedor DIAN, sistema contable y formatos.\n3. Aprobar la matriz de conceptos, reglas, bases y redondeos por vigencia.\n4. Conciliar datos maestros, contratos, saldos iniciales e históricos.\n5. Implementar y probar los procesos pendientes; documentar resultados esperados.\n6. Ejecutar un ciclo paralelo y cerrar diferencias por trabajador, concepto y total.\n7. Validar integraciones y separar preparación, revisión, aprobación y pago.\n8. Probar recuperación, monitoreo y reversión; capacitar a los responsables.\n9. Registrar aceptación y autorizar una puesta en marcha controlada.\n");
        texto.AppendLine("## Información pendiente del empleador\n\nEmpresa y régimen laboral y tributario; tipos de trabajadores; banco y formato de dispersión; operador PILA; proveedor o modalidad de nómina electrónica; plan de cuentas; fecha de corte; históricos y responsables. No enviar contraseñas ni certificados en documentos o Tickets.\n");
        texto.AppendLine("## Accesos en la aplicación\n\n- Selector inicial: /\n- Tickets: /Cuenta/Login?modulo=tk\n- Guía de Nómina: /Nomina/Guia\n- Preparación para producción: /Nomina/Produccion\n- Guía general filtrada por Nómina: /Guia?grupo=Nomina\n");
        texto.AppendLine("## Fuentes oficiales de Colombia\n\nLa aplicabilidad debe revisarse por régimen y vigencia. Los enlaces son referencias para la parametrización y no certifican los cálculos de la aplicación.\n");
        foreach(var fuente in AlcanceProduccionNomina.Fuentes)texto.AppendLine($"- [{fuente.Nombre}]({fuente.Url}): {fuente.Uso}");
        return texto.ToString();
    }
}
