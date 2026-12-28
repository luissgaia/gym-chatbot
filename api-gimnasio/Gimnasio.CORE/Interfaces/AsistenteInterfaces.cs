using Gimnasio.CORE.Lib.Asistente;

namespace Gimnasio.CORE.Interfaces;

public interface IConfiguracionAsistente
{
    Task<ConfiguracionAsistente> ObtenerAsync(CancellationToken ct = default);
}

public interface IKillSwitch
{
    Task<bool> EstaHabilitadoAsync(CancellationToken ct = default);
}

public interface IEmbeddingsDocumentales
{
    string Modelo { get; }
    int Dimensiones { get; }
    Task<float[]> GenerarAsync(string texto, CancellationToken ct = default);
}

public interface IRecuperacionDocumental
{
    Task<ResultadoRecuperacionDocumental> BuscarAsync(
        ConsultaRecuperacionDocumental consulta,
        CancellationToken ct = default);
}

public interface INarradorAsistente
{
    bool Habilitado { get; }
    bool ConsumeTokens { get; }
    Task<NarracionAsistente?> NarrarAsync(
        string tipoConsulta,
        object datos,
        CancellationToken ct = default);
}

public sealed class ConfiguracionAsistente
{
    public int Version { get; set; } = 1;
    public string Modo { get; set; } = "deterministico";
    public bool Habilitado { get; set; } = true;
    public List<string> Funciones { get; set; } = new();
    public List<string> Capacidades { get; set; } = new();
    public List<string> Modulos { get; set; } = new();
}

public sealed class ConsultaRecuperacionDocumental
{
    public string Pregunta { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new() { "*" };
    public string? Modulo { get; set; }
    public string? DocumentoId { get; set; }
    public int TopK { get; set; } = 4;
}

public sealed class ResultadoRecuperacionDocumental
{
    public bool Disponible { get; set; }
    public string? Motivo { get; set; }
    public string? VersionIndice { get; set; }
    public List<CitaDocumental> Citas { get; set; } = new();

    public static ResultadoRecuperacionDocumental NoDisponible(string motivo) =>
        new() { Disponible = false, Motivo = motivo };
}

public sealed class NarracionAsistente
{
    public string Texto { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public int TokensEntrada { get; set; }
    public int TokensSalida { get; set; }
}
