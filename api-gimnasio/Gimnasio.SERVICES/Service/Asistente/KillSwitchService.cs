using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Gimnasio.CORE.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Kill switch fail-closed. Local: ASISTENTE_HABILITADO. SSM: {prefijo}/habilitado.</summary>
public sealed class KillSwitchService : IKillSwitch
{
    private const string ClaveCache = "asistente:killswitch";
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly ILogger<KillSwitchService> _logger;
    private readonly IAmazonSimpleSystemsManagement? _ssm;

    public KillSwitchService(
        IConfiguration configuration,
        IMemoryCache cache,
        ILogger<KillSwitchService> logger,
        IAmazonSimpleSystemsManagement? ssm = null)
    {
        _configuration = configuration;
        _cache = cache;
        _logger = logger;
        _ssm = ssm;
    }

    public async Task<bool> EstaHabilitadoAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(ClaveCache, out bool cacheado))
        {
            return cacheado;
        }
        var habilitado = await LeerAsync(ct);
        var ttl = int.TryParse(_configuration["ASISTENTE_KILL_SWITCH_TTL_SECONDS"], out var seg) ? seg : 30;
        _cache.Set(ClaveCache, habilitado, TimeSpan.FromSeconds(Math.Clamp(ttl, 5, 300)));
        return habilitado;
    }

    private Task<bool> LeerAsync(CancellationToken ct) =>
        FuenteConfiguracionAsistente.UsaSsm(_configuration) ? LeerSsmAsync(ct) : Task.FromResult(LeerLocal());

    private bool LeerLocal()
    {
        var valor = _configuration["ASISTENTE_HABILITADO"];
        if (string.IsNullOrWhiteSpace(valor))
        {
            var archivo = BuscarHabilitadoLocal();
            if (archivo is not null)
            {
                valor = File.ReadAllText(archivo).Trim();
            }
        }
        if (string.IsNullOrWhiteSpace(valor))
        {
            return true;
        }
        return bool.TryParse(valor.Trim(), out var habilitado) && habilitado;
    }

    private static string? BuscarHabilitadoLocal()
    {
        var baseDir = Directory.GetCurrentDirectory();
        for (var i = 0; i < 7; i++)
        {
            var candidato = Path.GetFullPath(Path.Combine(baseDir, string.Concat(Enumerable.Repeat("../", i)), "infra", "asistente", "habilitado"));
            if (File.Exists(candidato))
            {
                return candidato;
            }
        }
        return null;
    }

    private async Task<bool> LeerSsmAsync(CancellationToken ct)
    {
        if (_ssm is null)
        {
            return false;
        }
        var nombre = FuenteConfiguracionAsistente.NombreParametroHabilitado(_configuration);
        try
        {
            var respuesta = await _ssm.GetParameterAsync(new GetParameterRequest
            {
                Name = nombre,
                WithDecryption = false
            }, ct);
            return bool.TryParse(respuesta.Parameter?.Value, out var habilitado) && habilitado;
        }
        catch (ParameterNotFoundException)
        {
            _logger.LogWarning("No existe el parámetro SSM {Parametro}; asistente deshabilitado.", nombre);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo leer el kill switch en SSM; asistente deshabilitado.");
            return false;
        }
    }
}
