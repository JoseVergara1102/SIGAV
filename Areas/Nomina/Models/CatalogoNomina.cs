namespace Sigav.Areas.Nomina.Models;

public record TipoCatalogoNm(string Codigo, string Nombre, string Descripcion);
public record AccesoNm(string Codigo, string Nombre, string Icono, string Descripcion, string Controlador, string Grupo);
public static class CatalogoNomina
{
    public static readonly string[] Periodicidades = ["Mensual", "Quincenal", "Semanal"];
    /// <summary>Causas que distinguen el cálculo de la indemnización en usp_Nm_SimularRetiro.</summary>
    public static readonly List<OpcionNm> CausasRetiro=[new("Voluntario","Renuncia o mutuo acuerdo"),new("JustaCausa","Despido con justa causa"),new("SinJustaCausa","Despido sin justa causa"),new("Vencimiento","Vencimiento del contrato")];
    public static readonly string[] Identificaciones = ["CC", "CE", "TI", "PA", "PEP", "PPT", "OTRO"];
    /// <summary>Catálogos de entidades externas, con código oficial y NIT.</summary>
    public static readonly string[] Entidades = ["eps","pensiones","cesantias","arl","cajas"];
    public static readonly string[] Naturalezas = ["Devengo", "Deduccion", "Aporte", "Provision"];
    public static readonly string[] Unidades = ["Valor", "Dias", "Horas", "Unidades"];
    public static readonly TipoCatalogoNm[] Catalogos = [
        new("cargos","Cargos","Define los cargos utilizados en los contratos."),
        new("centros-costo","Centros de costo","Clasifica los costos de personal."),
        new("centros-trabajo","Centros de trabajo","Organiza las sedes y lugares de prestación del servicio."),
        new("unidades","Unidades funcionales","Agrupa los equipos y servicios de la empresa."),
        new("grupos","Grupos de nómina","Separa calendarios y novedades de diferentes grupos de empleados."),
        new("tipos-contrato","Tipos de contrato","Define las modalidades de contratación utilizadas."),
        new("vinculaciones","Tipos de vinculación","Clasifica la vinculación laboral del personal."),
        new("eps","EPS","Administra las entidades de salud."),
        new("pensiones","Fondos de pensiones","Administra las administradoras de pensiones."),
        new("cesantias","Fondos de cesantías","Administra las entidades de cesantías."),
        new("arl","ARL","Administra las aseguradoras de riesgos laborales."),
        new("cajas","Cajas de compensación","Administra las cajas de compensación familiar."),
        new("bancos","Entidades financieras","Registra los bancos utilizados para el pago."),
        new("medios-pago","Medios de pago","Clasifica los medios de pago de los contratos."),
        new("ausencias","Tipos de ausencia","Clasifica permisos y ausencias para los siguientes procesos."),
        new("incapacidades","Tipos de incapacidad","Prepara los tipos de incapacidad y sus descripciones."),
        new("retiros","Causas de retiro","Prepara las causas de terminación de contratos."),
        new("profesiones","Profesiones","Registra las profesiones del personal."),
        new("niveles-estudio","Niveles de estudio","Clasifica la formación alcanzada por el personal."),
        new("generos","Géneros","Opciones de género de la ficha del colaborador."),
        new("estados-civiles","Estados civiles","Opciones de estado civil de la ficha del colaborador."),
        new("tipos-sangre","Tipos de sangre","Grupo sanguíneo y RH de la ficha del colaborador.")
    ];
    public static readonly AccesoNm[] Accesos = [
        new("empresas","Organización institucional","building-2","Consulta la empresa registrada en Configuración para utilizarla en Nómina.","Empresas","Preparación"),
        new("catalogos","Catálogos y entidades","list-tree","Cargos, centros de costo, bancos y entidades de seguridad social.","Catalogos","Preparación"),
        new("parametros","Parámetros anuales","sliders-horizontal","Valores de referencia por vigencia y su fuente de revisión.","Parametros","Preparación"),
        new("conceptos","Conceptos de nómina","panels-top-left","Devengos, deducciones, aportes y provisiones.","Conceptos","Preparación"),
        new("talento","Información de Talento Humano","users-round","Incorpora colaboradores y cargos; consulta contratos, salarios y soportes aprobados.","Talento","Personas y contratos"),
        new("empleados","Colaboradores","users-round","Identificación, contacto y datos personales para nómina.","Empleados","Personas y contratos"),
        new("contratos","Contratos","folder","Vinculación, salario, afiliaciones y datos de pago.","Contratos","Personas y contratos"),
        new("periodos","Periodos de nómina","clock","Fechas, grupos y apertura de la captura de novedades.","Periodos","Operación"),
        new("ausencias","Ausencias e incapacidades","calendar-days","Incapacidades, licencias y suspensiones que ajustan los días y valores del periodo.","Ausencias","Operación"),
        new("captura","Captura de novedades","pencil","Corrige o agrega valores de una persona en un periodo y vuelve a calcular.","Captura","Operación"),
        new("novedades","Novedades","pencil","Registra valores soportados por contrato, concepto y periodo.","Novedades","Operación"),
        new("horas-extras","Pago de horas extras","clock","Horas extras por colaborador: se pagan en la nómina o se compensan con tiempo libre.","HorasExtras","Operación"),
        new("condiciones","Condiciones de cotización","shield-check","Pensión y riesgo ARL por contrato, y bases que forma cada concepto.","Condiciones","Liquidación"),
        new("reglas","Reglas de cálculo","sliders-horizontal","Métodos, factores, divisores y vigencias de cada concepto.","Reglas","Liquidación"),
        new("bases","Días y bases de liquidación","list-tree","Días salariales y bases explícitas por contrato y periodo.","Bases","Liquidación"),
        new("liquidaciones","Liquidación de nómina","chart-no-axes-combined","Resumen mensual, preparación por periodo y neto por colaborador.","Liquidaciones","Liquidación"),
        new("obligaciones","Préstamos, libranzas y embargos","folder","Obligaciones soportadas, abonos documentales y cuotas programadas.","Obligaciones","Obligaciones y saldos"),
        new("saldos","Saldos de prestaciones y vacaciones","list-tree","Movimientos documentados, saldos por fecha y reversos controlados.","Saldos","Obligaciones y saldos"),
        new("vacaciones","Solicitudes de vacaciones","clock","Fechas, días revisados, aprobación y reserva del saldo registrado.","Vacaciones","Obligaciones y saldos"),
        new("retiro","Simulador de retiro","badge-check","Prima, cesantías, intereses, vacaciones e indemnización estimadas a una fecha.","Retiro","Obligaciones y saldos"),
        new("prestaciones","Prestaciones y retiros","badge-check","Prima, cesantías, intereses y liquidación definitiva con aprobación y soporte.","Prestaciones","Obligaciones y saldos"),
        new("comprobantes","Comprobantes de nómina","folder","Comprobante final del mes por colaborador: impresión, correo y XML.","Comprobantes","Salidas y conciliación"),
        new("pagos","Pagos de nómina","folder","Relación de pago por persona, archivo para el banco y confirmación.","Pagos","Salidas y conciliación"),
        new("contabilidad","Preparación contable","building-2","Mapas de cuentas, asientos balanceados y reversos vinculados.","Contabilidad","Salidas y conciliación"),
        new("aportes","Aportes y seguridad social","shield-check","Resumen mensual por entidad y persona para conciliar la planilla.","Aportes","Salidas y conciliación"),
        new("reportes","Consultas y reportes","chart-no-axes-combined","Consulta y exporta la información base registrada.","Reportes","Control"),
        new("comparativos","Comparativos y acumulados","chart-no-axes-combined","Diferencias contra el mes anterior y acumulado anual por colaborador.","Comparativos","Control"),
        new("historial","Historial y control de diferencias","clock","Quincenas anteriores y comparación de aportes contra las tarifas legales.","Historial","Control"),
        new("origen-importado","Información importada del origen de nómina","folder","Contratos, parámetros, préstamos, vacaciones y resultados históricos del origen.","OrigenImportado","Control"),
        new("produccion","Preparación para producción","shield-check","Estado de los datos, alcance funcional y pendientes para operar una nómina real.","Produccion","Control"),
        new("guia","Guía del sistema","circle-help","Manual de uso, procesos, responsabilidades y alcance de la nómina.","Guia","Control")
    ];
}

public class InicioNominaVista
{
    public int Empresas { get; set; }
    public int Empleados { get; set; }
    public int Contratos { get; set; }
    public int PeriodosAbiertos { get; set; }
    public int Conceptos { get; set; }
    public int Novedades { get; set; }
    public bool Instalada { get; set; } = true;
    public List<NmPeriodo> Periodos { get; set; } = [];
}

public class AbrirPeriodoVista
{
    public DateOnly Mes { get; set; }
    public int EmpresaId { get; set; }
    public int Parte { get; set; }
    public List<NmEmpresa> Empresas { get; set; } = [];
    public System.Data.DataTable? Plan { get; set; }
    public string? Aviso { get; set; }
}

public class ListadoNm<T>
{
    public List<T> Filas { get; set; } = [];
    public int Total { get; set; }
    public int Pagina { get; set; }
    public string? Q { get; set; }
}
