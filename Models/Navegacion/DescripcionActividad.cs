using Sigav.Services.TalentoHumano;
namespace Sigav.Models.Navegacion;
/// <summary>Traduce la auditoría a palabras de quien usa el sistema: nunca muestra nombres de tablas.</summary>
public static class DescripcionActividad
{
    private static readonly Dictionary<string,string> Nombres=new()
    {
        // Talento Humano
        ["ThEmpleado"]="la ficha de un colaborador",["ThFichaIntegral"]="la ficha de un colaborador",["ThPerfilColaborador"]="el perfil de un colaborador",["ThTrayectoriaColaborador"]="la trayectoria de un colaborador",
        ["ThContrato"]="un contrato",["ThDocumento"]="un documento de un colaborador",["ThVencimiento"]="una fecha de vencimiento",["ThSolicitudDocumento"]="una solicitud de documentos",
        ["ThSalario"]="un salario base",["ThCambioSalario"]="un cambio de salario",["ThCargo"]="un cargo",["ThAusencia"]="una ausencia",["ThMotivoAusencia"]="un motivo de ausencia",["ThVacacion"]="unas vacaciones",
        ["ThTurno"]="un turno",["ThTipoTurno"]="un tipo de turno",["ThGrupoTurno"]="un grupo de turnos",["ThServicioTurno"]="un servicio del cuadro de turnos",["ThReglaTurno"]="una regla de turnos",
        ["ThPrestamo"]="un préstamo o libranza",["ThAbonoPrestamo"]="un abono a un préstamo",["ThCertificado"]="un certificado o carta",["ThCertificadoEnvio"]="el envío de un certificado",
        ["ThComunicacion"]="una comunicación al personal",["ThComunicacionDestino"]="los destinatarios de una comunicación",
        ["ThVacante"]="una vacante",["ThCandidato"]="un candidato",["ThMovimientoCandidato"]="el seguimiento de un candidato",
        ["ThEvaluacion"]="una evaluación",["ThPregunta"]="una pregunta de evaluación",["ThRespuestaEvaluacion"]="la respuesta de una evaluación",["ThAsignacionEvaluacion"]="un participante de una evaluación",
        ["ThRutaInduccion"]="una ruta de inducción",["ThPasoInduccion"]="un contenido de inducción",["ThAsignacionInduccion"]="la asignación de una inducción",["ThProgresoInduccion"]="el avance de una inducción",
        ["ThEleccion"]="una elección",["ThPostulacion"]="una postulación",["ThVoto"]="una votación",["Votacion"]="una votación",
        ["ThGestionIntegral"]="un registro de gestión",["ThFormatoInstitucional"]="un formato institucional",["ThSeguimientoIntegral"]="el seguimiento de un registro",["ThEvidenciaIntegral"]="un soporte adjunto",["ThProcedimiento"]="un procedimiento",
        ["ThMatrizPersonal"]="la matriz de personal",["ThOrganigrama"]="el organigrama",["ThRequisitoPersonal"]="un requisito de personal",["ThVerificacionPersonal"]="la verificación de un requisito",
        ["ThImportacion"]="una importación de datos",["ThParametros"]="la configuración de alertas",["CorreoTalento"]="el correo de Talento Humano",["GestionLaboral"]="la gestión laboral",["TalentoHumano"]="el módulo de Talento Humano",["TalentoIntegral"]="la gestión integral de Talento Humano",
        // Activo fijo y Sistemas
        ["AfEquipo"]="un equipo",["AfComponente"]="un componente de un equipo",["AfCategoria"]="una categoría de equipos",["AfUbicacion"]="una ubicación",["AfProveedor"]="un proveedor",["AfGrupoResponsable"]="un grupo responsable",
        ["AfMovimiento"]="un movimiento de un equipo",["AfAceptacionMovimiento"]="la aceptación de un equipo",["AfSalidaEquipo"]="la salida de un equipo",["AfBaja"]="la baja de un equipo",["AfPropuestaRenovacion"]="una propuesta de renovación",
        ["AfMantenimiento"]="un mantenimiento",["AfComprobacion"]="una actividad de un mantenimiento",["AfRevisionOrden"]="la revisión de un mantenimiento",["AfEvidenciaOrden"]="un soporte de un mantenimiento",["AfPlanMantenimiento"]="un plan de mantenimiento",["AfActividadPlanSistemas"]="una actividad del plan de Sistemas",
        ["AfControlTecnico"]="un control técnico",["AfIncidencia"]="una incidencia de un equipo",["AfEventoSeguridad"]="un evento de seguridad",["AfVinculoTicket"]="la relación de un equipo con un ticket",["AfAdjunto"]="un archivo adjunto",
        ["AfRepuesto"]="un repuesto",["AfMovimientoRepuesto"]="un movimiento de repuestos",["AfInventario"]="un inventario de equipos",["AfConteo"]="un conteo de inventario",["AfCierreAnual"]="un cierre anual",
        ["AfLicencia"]="una licencia de software",["AfInstalacion"]="una instalación de software",["AfVerificacionSoftware"]="una verificación de software",["AfContratoServicio"]="un contrato de servicio",["AfCoberturaContrato"]="la cobertura de un contrato",
        ["AfBackupNas"]="un control de copias de seguridad",["AfOrigenBackup"]="un origen de copias de seguridad",["AfCapacitacionTecnica"]="una capacitación técnica",
        ["AfGestionInformacion"]="un registro de gestión de la información",["AfSeguimientoGi"]="el seguimiento de gestión de la información",["AfEvidenciaGi"]="un soporte de gestión de la información",
        ["AfIndicadorMes"]="el resultado mensual de un indicador",["AfIndicadorPresentacion"]="la presentación de indicadores",["AfImportacion"]="una importación de equipos",["ActivoFijo"]="el módulo de Activo fijo",
        // Tickets
        ["TkTicket"]="un ticket",["TkRelacionTicket"]="la relación entre tickets",["TkGestionLaboral"]="una gestión laboral de un ticket",["TkAgente"]="un responsable de tickets",["TkArea"]="un área de tickets",["TkCategoria"]="una categoría de tickets",["TkTipoSolicitud"]="un tipo de solicitud",
        ["TkPrioridad"]="una prioridad de tickets",["TkMatrizPrioridad"]="la matriz de prioridades",["TkSla"]="un tiempo de atención",["TkReglaServicio"]="una regla de atención",["TkConocimiento"]="un artículo de ayuda",["TkRolArea"]="el acceso de un rol a tickets",["TkPoliticaRol"]="la política de tickets de un rol",["IntegracionTickets"]="la integración de tickets",
        // Calidad
        ["CalRegistro"]="un registro de Calidad",["CalSeguimiento"]="el seguimiento de un registro de Calidad",["CalCompromiso"]="un compromiso de Calidad",["CalEvidencia"]="un soporte de Calidad",["CalConfiguracion"]="la configuración de Calidad",["CalVinculo"]="un vínculo entre registros de Calidad",
        // Configuración
        ["Usuario"]="un usuario",["Cuenta"]="la cuenta",["Rol"]="un rol",["PermisoRol"]="los permisos de un rol",["Modulo"]="una opción del menú",["Navegacion"]="el menú",["Institucion"]="los datos de la institución",["Sede"]="una sede",["Dependencia"]="una dependencia",
        ["AvisoInstitucional"]="un aviso institucional",["TipoIdentificacion"]="un tipo de identificación",["SistemaParametros"]="los parámetros del sistema",["Nomenclatura"]="la nomenclatura"
    };
    public static bool Conoce(string entidad)=>Nombres.ContainsKey(entidad);
    public static string Nombre(RegistroAuditoria a)
    {
        // Los formatos y procesos guardan cuál fue: «gestion:fmt-acta-usuario:1044» o «acta-usuario/registro:1044».
        string? codigo=a.Entidad switch{"ThGestionIntegral"=>a.Registro.StartsWith("gestion:")?a.Registro.Split(':').ElementAtOrDefault(1):a.Registro,"ThFormatoInstitucional"=>"fmt-"+a.Registro.Split('/')[0],_=>null};
        if(codigo!=null)
        {
            var nombre=ProcesosTalentoIntegral.Todos.FirstOrDefault(p=>p.Codigo==codigo)?.Nombre??(codigo.StartsWith("fmt-")?FormatosInstitucionalesTh.Todos.FirstOrDefault(f=>f.Id==codigo[4..])?.Nombre:null);
            if(nombre!=null)return $"«{nombre}»"+(int.TryParse(a.Registro.Split(':')[^1],out var n)&&n>0?$" n.º {n}":"");
        }
        var texto=Nombres.GetValueOrDefault(a.Entidad,"un registro");
        return a.Entidad is "Usuario" or "AfEquipo" or "Rol"&&!string.IsNullOrWhiteSpace(a.Registro)?$"{texto}: {a.Registro}":texto;
    }
    public static string Titulo(string entidad)
    {
        var texto=Nombres.GetValueOrDefault(entidad,"un registro");texto=texto[(texto.IndexOf(' ')+1)..];
        return char.ToUpper(texto[0])+texto[1..];
    }
    public static string Evento(string operacion)=>operacion switch
    {
        "Added"=>"Registro creado","Modified"=>"Registro actualizado","Deleted"=>"Registro eliminado","Instalacion"=>"Configuración inicial","CambioClave"=>"Cambio de contraseña","Participacion"=>"Participación registrada",
        "Impresion"=>"Impresión","Exportacion"=>"Exportación","Importacion"=>"Importación","Migracion"=>"Actualización del sistema",_=>operacion
    };
    /// <summary>Lo que hizo la persona, dicho para ella: «Consultaste …».</summary>
    public static string Frase(RegistroAuditoria a)
    {
        if(a.Operacion=="CambioClave")return "Cambiaste tu contraseña";
        if(a.Operacion=="Participacion")return "Participaste en una votación";
        var verbo=a.Operacion switch{"Added"=>"Registraste","Modified"=>"Actualizaste","Deleted" or "Eliminación administrativa"=>"Eliminaste","Consulta"=>"Consultaste","Impresion"=>"Imprimiste","Exportacion"=>"Exportaste","Descarga"=>"Descargaste","Importacion"=>"Importaste","Instalacion"=>"Configuraste",_=>"Gestionaste"};
        return $"{verbo} {Nombre(a)}";
    }
}
