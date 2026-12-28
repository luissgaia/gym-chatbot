using System.Text.Json;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>
/// Carga alcance y capacidades del asistente desde archivos locales o SSM.
/// Si la fuente está incompleta o mal formada lanza; el controlador responde 503.
/// </summary>
public sealed class ConfiguracionAsistenteService : IConfiguracionAsistente
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly IAmazonSimpleSystemsManagement? _ssm;

    public ConfiguracionAsistenteService(
        IConfiguration configuration,
        IMemoryCache cache,
        IAmazonSimpleSystemsManagement? ssm = null)
    {
        _configuration = configuration;
        _cache = cache;
        _ssm = ssm;
    }

    public async Task<ConfiguracionAsistente> ObtenerAsync(CancellationToken ct = default)
    {
        var fuente = FuenteConfiguracionAsistente.Nombre(_configuration);
        var prefijo = FuenteConfiguracionAsistente.Prefijo(_configuration);
        var clave = $"asistente:config:{fuente}:{prefijo}";
        if (_cache.TryGetValue(clave, out ConfiguracionAsistente? cacheada) && cacheada is not null)
        {
            return cacheada;
        }

        var alcanceJson = await LeerAsync("alcance-lectura", ct);
        var funcionesJson = await LeerAsync("capacidades/funciones", ct);
        var asistenteJson = await LeerAsync("capacidades/asistente", ct);

        var alcance = JsonSerializer.Deserialize<AlcanceLecturaDoc>(alcanceJson, JsonOptions)
            ?? throw new InvalidOperationException("Configuración de alcance vacía.");
        var funciones = JsonSerializer.Deserialize<CapacidadesDoc>(funcionesJson, JsonOptions)
            ?? throw new InvalidOperationException("Configuración de funciones vacía.");
        var asistente = JsonSerializer.Deserialize<CapacidadesDoc>(asistenteJson, JsonOptions)
            ?? throw new InvalidOperationException("Configuración de capacidades vacía.");

        if (alcance.Version <= 0 || funciones.Funciones is null || asistente.Capacidades is null)
        {
            throw new InvalidOperationException("La configuración del asistente está incompleta.");
        }

        var config = new ConfiguracionAsistente
        {
            Version = alcance.Version,
            Modo = (_configuration["ASISTENTE_MODO"] ?? "deterministico").Trim().ToLowerInvariant(),
            Funciones = funciones.Funciones.Keys.OrderBy(k => k).ToList(),
            Capacidades = asistente.Capacidades.Keys.OrderBy(k => k).ToList(),
            Modulos = alcance.Modulos.Count > 0
                ? alcance.Modulos
                : CatalogoModulos.Modulos.Select(m => m.Id).ToList()
        };
        _cache.Set(clave, config, TimeSpan.FromMinutes(5));
        return config;
    }

    private async Task<string> LeerAsync(string nombre, CancellationToken ct)
    {
        return FuenteConfiguracionAsistente.UsaSsm(_configuration)
            ? await LeerSsmAsync(nombre, ct)
            : await LeerArchivoAsync(nombre, ct);
    }

    private static string RutaLocal(string nombre)
    {
        var baseDir = Directory.GetCurrentDirectory();
        var appBase = AppContext.BaseDirectory;
        var candidatos = new List<string>();
        for (var i = 0; i < 7; i++)
        {
            var up = string.Concat(Enumerable.Repeat("../", i));
            candidatos.Add(Path.GetFullPath(Path.Combine(baseDir, up, "infra", "asistente", $"{nombre}.json")));
            candidatos.Add(Path.GetFullPath(Path.Combine(appBase, up, "infra", "asistente", $"{nombre}.json")));
        }
        foreach (var candidato in candidatos)
        {
            if (File.Exists(candidato))
            {
                return candidato;
            }
        }
        throw new InvalidOperationException(
            $"No se encontró infra/asistente/{nombre}.json. Define ASISTENTE_CONFIG_PATH o usa ASISTENTE_CONFIG_FUENTE=ssm.");
    }

    private Task<string> LeerArchivoAsync(string nombre, CancellationToken ct)
    {
        var rutaConfigurada = _configuration["ASISTENTE_CONFIG_PATH"];
        var ruta = !string.IsNullOrWhiteSpace(rutaConfigurada)
            ? Path.Combine(rutaConfigurada, $"{nombre}.json")
            : RutaLocal(nombre);
        if (!File.Exists(ruta))
        {
            throw new InvalidOperationException($"No se encontró la configuración del asistente: {ruta}");
        }
        return File.ReadAllTextAsync(ruta, ct);
    }

    private async Task<string> LeerSsmAsync(string nombre, CancellationToken ct)
    {
        if (_ssm is null)
        {
            throw new InvalidOperationException("ASISTENTE_CONFIG_FUENTE=ssm requiere IAmazonSimpleSystemsManagement.");
        }
        var prefijo = FuenteConfiguracionAsistente.Prefijo(_configuration);
        var respuesta = await _ssm.GetParametersByPathAsync(new GetParametersByPathRequest
        {
            Path = prefijo,
            Recursive = true,
            WithDecryption = false
        }, ct);
        var parametro = respuesta.Parameters.FirstOrDefault(p =>
            p.Name.EndsWith($"/{nombre}", StringComparison.OrdinalIgnoreCase));
        return parametro?.Value
            ?? throw new InvalidOperationException($"No existe el parámetro SSM {prefijo}/{nombre}.");
    }

    private sealed class AlcanceLecturaDoc
    {
        public int Version { get; set; }
        public List<string> Modulos { get; set; } = new();
    }

    private sealed class CapacidadesDoc
    {
        public Dictionary<string, object>? Funciones { get; set; }
        public Dictionary<string, object>? Capacidades { get; set; }
        public Dictionary<string, object>? CapacidadesAsistente { get; set; }
    }
}
