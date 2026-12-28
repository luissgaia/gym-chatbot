using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.SERVICES.Service.Asistente;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gimnasio.API.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class AsistenteController : ControllerBase
{
    private readonly AsistenteService _asistente;
    private readonly IConfiguracionAsistente _configuracion;
    private readonly IKillSwitch _killSwitch;
    private readonly SugerenciasAsistenteService _sugerencias;

    public AsistenteController(
        AsistenteService asistente,
        IConfiguracionAsistente configuracion,
        IKillSwitch killSwitch,
        SugerenciasAsistenteService sugerencias)
    {
        _asistente = asistente;
        _configuracion = configuracion;
        _killSwitch = killSwitch;
        _sugerencias = sugerencias;
    }

    /// <summary>Estado del kill switch; responde aunque el asistente esté apagado.</summary>
    [HttpGet("api/asistente/estado")]
    public async Task<IActionResult> Estado(CancellationToken ct)
    {
        var habilitado = await _killSwitch.EstaHabilitadoAsync(ct);
        return Ok(new Reply { result = 1, data = new { habilitado } });
    }

    /// <summary>Capacidades, módulos y documentos disponibles del asistente.</summary>
    [HttpGet("api/asistente/capacidades")]
    public async Task<IActionResult> Capacidades(CancellationToken ct)
    {
        if (!await _killSwitch.EstaHabilitadoAsync(ct))
        {
            return Apagado();
        }
        try
        {
            var config = await _configuracion.ObtenerAsync(ct);
            var (corpus, _) = CorpusDocumentalLoader.Obtener();
            return Ok(new Reply
            {
                result = 1,
                data = new
                {
                    version = config.Version,
                    modo = config.Modo,
                    funciones = config.Funciones,
                    capacidades = config.Capacidades,
                    modulos = CatalogoModulos.Modulos.Select(m => new
                    {
                        m.Id,
                        m.Nombre,
                        m.Ruta,
                        m.Descripcion,
                        acciones = m.Acciones.Select(a => new { a.Id, a.Operacion, a.Entidad, a.Etiqueta })
                    }),
                    documentos = corpus?.Documentos.Select(d => new { d.Id, d.Documento, d.Version }) ?? Enumerable.Empty<object>()
                }
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
        {
            return ConfiguracionNoDisponible();
        }
    }

    /// <summary>Ejemplos de consulta para el chat.</summary>
    [HttpGet("api/asistente/sugerencias")]
    public async Task<IActionResult> Sugerencias(
        [FromQuery] string? usuario,
        [FromQuery] string? modulo,
        CancellationToken ct)
    {
        if (!await _killSwitch.EstaHabilitadoAsync(ct))
        {
            return Apagado();
        }
        try
        {
            await _configuracion.ObtenerAsync(ct);
            return Ok(new Reply { result = 1, data = _sugerencias.Obtener(modulo, usuario) });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
        {
            return ConfiguracionNoDisponible();
        }
    }

    /// <summary>Consulta determinística o narrada del asistente.</summary>
    [HttpPost("api/asistente/consulta")]
    [EnableRateLimiting("asistente")]
    public async Task<IActionResult> Consulta([FromBody] SolicitudAsistente solicitud, CancellationToken ct)
    {
        if (!await _killSwitch.EstaHabilitadoAsync(ct))
        {
            return Apagado();
        }
        try
        {
            if (string.IsNullOrWhiteSpace(solicitud.Usuario))
            {
                solicitud.Usuario = Request.Headers["X-Usuario"].FirstOrDefault();
            }
            return Ok(await _asistente.ConsultarAsync(solicitud, ct));
        }
        catch (AsistenteException ex)
        {
            return StatusCode(ex.StatusCode, new Reply
            {
                result = 0,
                mensaje = ex.Message,
                data = ex.Payload
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
        {
            return ConfiguracionNoDisponible();
        }
    }

    private ObjectResult Apagado() => StatusCode(503, new Reply
    {
        result = 0,
        mensaje = "El asistente está deshabilitado temporalmente."
    });

    private ObjectResult ConfiguracionNoDisponible() => StatusCode(503, new Reply
    {
        result = 0,
        mensaje = "La configuración del asistente no está disponible."
    });
}
