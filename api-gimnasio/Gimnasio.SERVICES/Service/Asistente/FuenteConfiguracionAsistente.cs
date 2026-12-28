using Microsoft.Extensions.Configuration;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Resuelve la fuente única de configuración del asistente (local o SSM).</summary>
internal static class FuenteConfiguracionAsistente
{
    public const string PrefijoPorDefecto = "/gimnasio/asistente/dev";
    public const string ParametroHabilitado = "habilitado";

    public static string Nombre(IConfiguration configuration) =>
        configuration["ASISTENTE_CONFIG_FUENTE"] ?? "local";

    public static bool UsaSsm(IConfiguration configuration) =>
        Nombre(configuration).Equals("ssm", StringComparison.OrdinalIgnoreCase);

    public static string Prefijo(IConfiguration configuration) =>
        string.IsNullOrWhiteSpace(configuration["AWS_SSM_PREFIX"])
            ? PrefijoPorDefecto
            : configuration["AWS_SSM_PREFIX"]!;

    public static string NombreParametroHabilitado(IConfiguration configuration) =>
        $"{Prefijo(configuration)}/{ParametroHabilitado}";
}
