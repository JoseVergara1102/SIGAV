using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sigav.Areas.Nomina.Models;

public interface IRegistroNm { int Id { get; set; } byte[] Version { get; set; } }

public class NmEmpresa : IRegistroNm
{
    public int Id { get; set; }
    public int? InstitucionId { get; set; }
    [Required, StringLength(30), Display(Name="NIT / identificación")] public string Nit { get; set; } = "";
    [Required, StringLength(160), Display(Name="Razón social")] public string Nombre { get; set; } = "";
    [StringLength(200), Display(Name="Dirección")] public string? Direccion { get; set; }
    [EmailAddress, StringLength(150)] public string? Correo { get; set; }
    [StringLength(30), Display(Name="Teléfono")] public string? Telefono { get; set; }
    public bool Activa { get; set; } = true;
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmCatalogo : IRegistroNm
{
    public int Id { get; set; }
    [Required, StringLength(40)] public string Tipo { get; set; } = "";
    [Required, StringLength(30), Display(Name="Código")] public string Codigo { get; set; } = "";
    [Required, StringLength(150)] public string Nombre { get; set; } = "";
    [StringLength(300), Display(Name="Descripción")] public string? Descripcion { get; set; }
    [StringLength(30), Display(Name="Código oficial")] public string? CodigoExterno { get; set; }
    [StringLength(20), Display(Name="NIT")] public string? Nit { get; set; }
    public bool Activo { get; set; } = true;
    [Timestamp] public byte[] Version { get; set; } = [];
}

/// <summary>División política de Colombia por código DANE.</summary>
public class NmMunicipio
{
    public int Id { get; set; }
    [Required, StringLength(5)] public string Codigo { get; set; } = "";
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [Required, StringLength(100)] public string Departamento { get; set; } = "";
    [NotMapped] public string NombreCompleto => Nombre + " · " + Departamento;
}

public class NmEmpleado : IRegistroNm
{
    public int Id { get; set; }
    [Required, StringLength(10), Display(Name="Tipo de identificación")] public string TipoIdentificacion { get; set; } = "CC";
    [Required, StringLength(30), Display(Name="Identificación")] public string Identificacion { get; set; } = "";
    [Required, StringLength(100)] public string Nombres { get; set; } = "";
    [Required, StringLength(100)] public string Apellidos { get; set; } = "";
    [DataType(DataType.Date), Display(Name="Fecha de nacimiento")] public DateOnly? Nacimiento { get; set; }
    [EmailAddress, StringLength(150)] public string? Correo { get; set; }
    [StringLength(30), Display(Name="Teléfono")] public string? Telefono { get; set; }
    [StringLength(200), Display(Name="Dirección")] public string? Direccion { get; set; }
    /// <summary>Nombre del municipio de residencia; lo mantiene el procedimiento de guardado.</summary>
    [StringLength(100)] public string? Municipio { get; set; }
    [Display(Name="Municipio de nacimiento")] public int? MunicipioNacimientoId { get; set; } public NmMunicipio? MunicipioNacimiento { get; set; }
    [Display(Name="Municipio de residencia")] public int? MunicipioResidenciaId { get; set; } public NmMunicipio? MunicipioResidencia { get; set; }
    [Display(Name="Profesión")] public int? ProfesionId { get; set; } public NmCatalogo? Profesion { get; set; }
    [Display(Name="Nivel de estudio")] public int? NivelEstudioId { get; set; } public NmCatalogo? NivelEstudio { get; set; }
    [Display(Name="Género")] public int? GeneroId { get; set; } public NmCatalogo? Genero { get; set; }
    [Display(Name="Estado civil")] public int? EstadoCivilId { get; set; } public NmCatalogo? EstadoCivil { get; set; }
    [Display(Name="Tipo de sangre")] public int? TipoSangreId { get; set; } public NmCatalogo? TipoSangre { get; set; }
    [Range(0,30), Display(Name="Número de hijos")] public int? NumeroHijos { get; set; }
    [Range(0,30), Display(Name="Personas a cargo")] public int? PersonasACargo { get; set; }
    public bool Activo { get; set; } = true;
    [NotMapped] public string NombreCompleto => Nombres + " " + Apellidos;
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmContrato : IRegistroNm
{
    public int Id { get; set; }
    [Required, StringLength(40), Display(Name="Número de contrato")] public string Numero { get; set; } = "";
    [Range(1,int.MaxValue), Display(Name="Empresa")] public int EmpresaId { get; set; }
    public NmEmpresa Empresa { get; set; } = null!;
    [Range(1,int.MaxValue), Display(Name="Empleado")] public int EmpleadoId { get; set; }
    public NmEmpleado Empleado { get; set; } = null!;
    [Range(1,int.MaxValue), Display(Name="Tipo de contrato")] public int TipoContratoId { get; set; }
    public NmCatalogo TipoContrato { get; set; } = null!;
    [Display(Name="Tipo de vinculación")] public int? VinculacionId { get; set; }
    public NmCatalogo? Vinculacion { get; set; }
    [Range(1,int.MaxValue), Display(Name="Cargo")] public int CargoId { get; set; }
    public NmCatalogo Cargo { get; set; } = null!;
    [Range(1,int.MaxValue), Display(Name="Centro de costo")] public int CentroCostoId { get; set; }
    public NmCatalogo CentroCosto { get; set; } = null!;
    [Display(Name="Centro de trabajo")] public int? CentroTrabajoId { get; set; }
    public NmCatalogo? CentroTrabajo { get; set; }
    [Display(Name="Unidad funcional")] public int? UnidadId { get; set; }
    public NmCatalogo? Unidad { get; set; }
    [Display(Name="Grupo de nómina")] public int? GrupoId { get; set; }
    public NmCatalogo? Grupo { get; set; }
    [DataType(DataType.Date), Display(Name="Fecha de inicio")] public DateOnly Inicio { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [DataType(DataType.Date), Display(Name="Fecha de terminación")] public DateOnly? Fin { get; set; }
    [Range(typeof(decimal),"0.01","999999999999",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Salario básico")] public decimal Salario { get; set; }
    [Required, StringLength(20), Display(Name="Tipo de salario")] public string TipoSalario { get; set; } = "Ordinario";
    [Required, StringLength(20)] public string Periodicidad { get; set; } = "Mensual";
    [Range(typeof(decimal),"0.01","744",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Horas pactadas por mes")] public decimal HorasMes { get; set; }
    [Display(Name="Municipio de trabajo")] public int? MunicipioId { get; set; } public NmMunicipio? Municipio { get; set; }
    [Display(Name="EPS")] public int? EpsId { get; set; } public NmCatalogo? Eps { get; set; }
    [Display(Name="Fondo de pensiones")] public int? PensionId { get; set; } public NmCatalogo? Pension { get; set; }
    [Display(Name="Fondo de cesantías")] public int? CesantiasId { get; set; } public NmCatalogo? Cesantias { get; set; }
    [Display(Name="ARL")] public int? ArlId { get; set; } public NmCatalogo? Arl { get; set; }
    [Display(Name="Caja de compensación")] public int? CajaId { get; set; } public NmCatalogo? Caja { get; set; }
    [Display(Name="Banco")] public int? BancoId { get; set; } public NmCatalogo? Banco { get; set; }
    [Display(Name="Medio de pago")] public int? MedioPagoId { get; set; } public NmCatalogo? MedioPago { get; set; }
    [StringLength(20), Display(Name="Tipo de cuenta")] public string? TipoCuenta { get; set; }
    [StringLength(40), Display(Name="Cuenta bancaria")] public string? Cuenta { get; set; }
    [StringLength(1000)] public string? Observaciones { get; set; }
    public bool Activo { get; set; } = true;
    /// <summary>Liquidación definitiva que cerró el contrato. La escriben solo los procedimientos.</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public int? RetiroId { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmPeriodo : IRegistroNm
{
    public int Id { get; set; }
    [Range(1,int.MaxValue), Display(Name="Empresa")] public int EmpresaId { get; set; }
    public NmEmpresa Empresa { get; set; } = null!;
    [Required, StringLength(40), Display(Name="Código")] public string Codigo { get; set; } = "";
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    [Required, StringLength(20)] public string Periodicidad { get; set; } = "Mensual";
    [Display(Name="Grupo de nómina")] public int? GrupoId { get; set; } public NmCatalogo? Grupo { get; set; }
    [DataType(DataType.Date)] public DateOnly Inicio { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [DataType(DataType.Date)] public DateOnly Fin { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [DataType(DataType.Date), Display(Name="Fecha prevista de pago")] public DateOnly Pago { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [StringLength(20)] public string Estado { get; set; } = "Borrador";
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmConcepto : IRegistroNm
{
    public int Id { get; set; }
    [Required, StringLength(30), Display(Name="Código")] public string Codigo { get; set; } = "";
    [Required, StringLength(150)] public string Nombre { get; set; } = "";
    [Required, StringLength(20)] public string Naturaleza { get; set; } = "Devengo";
    [Required, StringLength(20)] public string Unidad { get; set; } = "Valor";
    [Display(Name="Constituye salario")] public bool Salarial { get; set; }
    [Display(Name="Integra base de seguridad social")] public bool BaseSeguridadSocial { get; set; }
    [Display(Name="Integra base de prestaciones")] public bool BasePrestaciones { get; set; }
    [StringLength(500), Display(Name="Descripción / criterio de aplicación")] public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmNovedad : IRegistroNm
{
    public int Id { get; set; }
    [Range(1,int.MaxValue), Display(Name="Periodo")] public int PeriodoId { get; set; } public NmPeriodo Periodo { get; set; } = null!;
    [Range(1,int.MaxValue), Display(Name="Contrato")] public int ContratoId { get; set; } public NmContrato Contrato { get; set; } = null!;
    [Range(1,int.MaxValue), Display(Name="Concepto")] public int ConceptoId { get; set; } public NmConcepto Concepto { get; set; } = null!;
    [DataType(DataType.Date)] public DateOnly Fecha { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Range(typeof(decimal),"0.0001","999999999",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Cantidad")] public decimal Cantidad { get; set; } = 1;
    [Range(typeof(decimal),"0.01","999999999999",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Valor total registrado")] public decimal Valor { get; set; }
    [Required, StringLength(100), Display(Name="Referencia / soporte")] public string Referencia { get; set; } = "";
    [StringLength(1000)] public string? Observaciones { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmParametroAnual : IRegistroNm
{
    public int Id { get; set; }
    [Range(2000,2200), Display(Name="Año")] public int Anio { get; set; } = DateTime.Today.Year;
    [Range(typeof(decimal),"0.01","999999999",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Salario mínimo de referencia")] public decimal SalarioMinimo { get; set; }
    [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Auxilio de transporte")] public decimal AuxilioTransporte { get; set; }
    [Range(typeof(decimal),"0.01","999999999",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="UVT oficial (pendiente si está vacía)")] public decimal? Uvt { get; set; }
    [Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Salud empleado (%)")] public decimal SaludEmpleado { get; set; }
    [Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Salud empleador (%)")] public decimal SaludEmpleador { get; set; }
    [Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Pensión empleado (%)")] public decimal PensionEmpleado { get; set; }
    [Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true), Display(Name="Pensión empleador (%)")] public decimal PensionEmpleador { get; set; }
    /// <summary>S: cada quincena lleva sus descuentos. N: la primera se paga plena y la segunda descuenta todo el mes.</summary>
    [Required, RegularExpression("^[SN]$",ErrorMessage="Selecciona S o N."), StringLength(1), Display(Name="Se descuenta en ambos periodos")] public string DescuentaAmbosPeriodos { get; set; } = "N";
    /// <summary>S: en ese año aparece el botón para subir los contratos al salario mínimo.</summary>
    [Required, RegularExpression("^[SN]$",ErrorMessage="Selecciona S o N."), StringLength(1), Display(Name="Mostrar el botón de subir salario mínimo")] public string PermiteAjusteMinimo { get; set; } = "S";
    [Required, StringLength(500), Display(Name="Fuente de los valores / soporte de revisión")] public string Fuente { get; set; } = "";
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class NmAuditoria
{
    public long Id { get; set; }
    public DateTimeOffset Fecha { get; set; }
    [StringLength(50)] public string Usuario { get; set; } = "";
    [StringLength(80)] public string Entidad { get; set; } = "";
    public int RegistroId { get; set; }
    [StringLength(30)] public string Operacion { get; set; } = "";
}
