using System.Text.Json.Serialization;

namespace Gimnasio.CORE.Lib.Asistente;

/// <summary>Petición del endpoint determinístico del asistente.</summary>
public sealed class SolicitudAsistente
{
    public string Mensaje { get; set; } = string.Empty;
    public string? Usuario { get; set; }
    public string? Modulo { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool? UsarFiltros { get; set; }
    public IntencionConsulta? Borrador { get; set; }
    public ContextoConversacion? Contexto { get; set; }
}

/// <summary>Contexto mínimo de la última consulta para seguimientos cortos.</summary>
public sealed class ContextoConversacion
{
    public string? Tipo { get; set; }
    public string? Modulo { get; set; }
    public string? Usuario { get; set; }
    public string? Entidad { get; set; }
    public string? Operacion { get; set; }
    public string? DocumentoId { get; set; }
    public int? UltimoRegistroId { get; set; }
}

/// <summary>Intención reconocida por el parser determinístico.</summary>
public sealed class IntencionConsulta
{
    public string Tipo { get; set; } = "desconocida";
    public string Mensaje { get; set; } = string.Empty;
    public string? Modulo { get; set; }
    public string? Usuario { get; set; }
    public string? Entidad { get; set; }
    public string? EntidadId { get; set; }
    public string? Operacion { get; set; }
    public string? DocumentoId { get; set; }
    public int? RegistroId { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool SinRangoFechas { get; set; }
    public bool PideConteo { get; set; }
    public bool PideDetalle { get; set; }
    public bool PideLista { get; set; }
    public bool PideResumen { get; set; }
    public string? TextoBusqueda { get; set; }
    public string? AccionId { get; set; }
    public List<string> FaltanDatos { get; set; } = new();
}

public sealed class MetaAsistente
{
    public string Modo { get; set; } = "deterministico";
    public string? Modelo { get; set; }
    public int? ToolCalls { get; set; } = 1;
    public long? LatenciaMs { get; set; }
    public string? Recuperacion { get; set; }
    public string? IndiceVersion { get; set; }
    public int ConfigVersion { get; set; }
    public string? Usuario { get; set; }
    public string? Modulo { get; set; }
}

public sealed class RegistroBitacoraDto
{
    public int IdBitacora { get; set; }
    public DateTime Fecha { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string Operacion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? EntidadId { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string? Detalle { get; set; }
    public string? Ruta { get; set; }
    public bool Archivado { get; set; }
}

public sealed class RespuestaBitacora
{
    public string Tipo { get; set; } = "bitacora";
    public string Mensaje { get; set; } = string.Empty;
    public int Total { get; set; }
    public bool Truncado { get; set; }
    public Dictionary<string, string?> Filtros { get; set; } = new();
    public List<RegistroBitacoraDto> Registros { get; set; } = new();
    public Dictionary<string, int> PorModulo { get; set; } = new();
    public Dictionary<string, int> PorOperacion { get; set; } = new();
    public Dictionary<string, int> PorUsuario { get; set; } = new();
    public List<string> Sugerencias { get; set; } = new();
    public MetaAsistente Meta { get; set; } = new();
}

public sealed class CitaDocumental
{
    public string? DocumentoId { get; set; }
    public string Documento { get; set; } = string.Empty;
    public string? Version { get; set; }
    public string? Fuente { get; set; }
    public string Seccion { get; set; } = string.Empty;
    public int? Pagina { get; set; }
    public string Extracto { get; set; } = string.Empty;
}

public sealed class RespuestaDocumental
{
    public string Tipo { get; set; } = "documental";
    public bool Disponible { get; set; } = true;
    public string? Mensaje { get; set; }
    public string? Motivo { get; set; }
    public List<CitaDocumental> Citas { get; set; } = new();
    public List<string> Sugerencias { get; set; } = new();
    public bool RequiereAdvertenciaSalud { get; set; }
    public MetaAsistente Meta { get; set; } = new();
}

public sealed class RespuestaNavegacion
{
    public string Tipo { get; set; } = "navegacion";
    public string Mensaje { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string ModuloNombre { get; set; } = string.Empty;
    public string Ruta { get; set; } = string.Empty;
    public string? AccionId { get; set; }
    public string? AccionEtiqueta { get; set; }
    public List<string> Sugerencias { get; set; } = new();
    public MetaAsistente Meta { get; set; } = new();
}

public sealed class RespuestaSimple
{
    public string Tipo { get; set; } = "ayuda";
    public string Mensaje { get; set; } = string.Empty;
    public List<string> Sugerencias { get; set; } = new();
    public MetaAsistente Meta { get; set; } = new();
}

/// <summary>Respuesta estándar de los endpoints de la API.</summary>
public sealed class Reply
{
    public int result { get; set; } = 1;
    public string? mensaje { get; set; }
    public object? data { get; set; }
}
