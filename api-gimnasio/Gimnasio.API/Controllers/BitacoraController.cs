using Gimnasio.API.Controllers;
using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.SERVICES.Service;
using Gimnasio.SERVICES.Service.Asistente;
using Microsoft.AspNetCore.Mvc;

namespace Gimnasio.API.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class BitacoraController : ControllerBase
{
    private readonly BitacoraService _bitacora;
    private readonly IBitacoraRepository _repositorio;

    public BitacoraController(BitacoraService bitacora, IBitacoraRepository repositorio)
    {
        _bitacora = bitacora;
        _repositorio = repositorio;
    }

    /// <summary>Lista paginada de movimientos de bitácora con filtros.</summary>
    [HttpGet("api/bitacora")]
    public async Task<IActionResult> Listar(
        [FromQuery] string? usuario,
        [FromQuery] string? modulo,
        [FromQuery] string? operacion,
        [FromQuery] string? entidad,
        [FromQuery] string? entidadId,
        [FromQuery] string? busqueda,
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] bool incluirArchivados = false,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 25,
        CancellationToken ct = default)
    {
        var filtro = new FiltroBitacora
        {
            Usuario = Vacio(usuario),
            Modulo = Vacio(modulo),
            Operacion = Vacio(operacion)?.ToUpperInvariant(),
            Entidad = Vacio(entidad),
            EntidadId = Vacio(entidadId),
            Busqueda = Vacio(busqueda),
            DesdeUtc = desde.HasValue ? DateTime.SpecifyKind(desde.Value.Date, DateTimeKind.Utc) : null,
            HastaUtc = hasta.HasValue
                ? DateTime.SpecifyKind(hasta.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
                : null,
            IncluirArchivados = incluirArchivados,
            Pagina = pagina,
            TamanoPagina = tamanoPagina
        };
        var resultado = await _bitacora.ListarAsync(filtro, ct);
        return Ok(new Reply
        {
            result = 1,
            data = new
            {
                total = resultado.Total,
                pagina = resultado.Pagina,
                tamanoPagina = resultado.TamanoPagina,
                registros = resultado.Registros.Select(BitacoraTool.ADto).ToList()
            }
        });
    }

    /// <summary>Usuarios distintos registrados en la bitácora.</summary>
    [HttpGet("api/bitacora/usuarios")]
    public async Task<IActionResult> Usuarios(CancellationToken ct)
    {
        var usuarios = await _repositorio.UsuariosAsync(ct);
        return Ok(new Reply { result = 1, data = new { usuarios } });
    }

    /// <summary>Detalle de un movimiento de bitácora.</summary>
    [HttpGet("api/bitacora/{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var registro = await _bitacora.ObtenerAsync(id, ct);
        if (registro is null)
        {
            return NotFound(new Reply { result = 0, mensaje = "El registro de bitácora no existe." });
        }
        return Ok(new Reply { result = 1, data = BitacoraTool.ADto(registro) });
    }

    /// <summary>Archiva lógicamente un movimiento de bitácora.</summary>
    [HttpPost("api/bitacora/{id:int}/archivar")]
    public async Task<IActionResult> Archivar(int id, CancellationToken ct)
    {
        var archivado = await _bitacora.ArchivarAsync(id, ct);
        if (!archivado)
        {
            return NotFound(new Reply { result = 0, mensaje = "El registro de bitácora no existe." });
        }
        return Ok(new Reply { result = 1, mensaje = "Registro archivado." });
    }

    private static string? Vacio(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
