using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.SERVICES.Service;
using Gimnasio.SERVICES.Service.Asistente;
using Microsoft.AspNetCore.Mvc;

namespace Gimnasio.API.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class ModulosController : ControllerBase
{
    private readonly BitacoraService _bitacora;

    public ModulosController(BitacoraService bitacora)
    {
        _bitacora = bitacora;
    }

    /// <summary>Catálogo de módulos, acciones, operaciones y entidades del gimnasio.</summary>
    [HttpGet("api/modulos/catalogo")]
    public IActionResult Catalogo()
    {
        return Ok(new Reply
        {
            result = 1,
            data = CatalogoModulos.Modulos.Select(m => new
            {
                m.Id,
                m.Nombre,
                m.Ruta,
                m.Descripcion,
                m.Aliases,
                acciones = m.Acciones.Select(a => new
                {
                    a.Id,
                    a.Operacion,
                    a.Entidad,
                    a.Etiqueta,
                    a.DescripcionBase
                })
            })
        });
    }

    /// <summary>
    /// Registra una acción de un módulo en la bitácora. El cuerpo trae
    /// accion, entidadId, descripcion, detalle y opcionalmente usuario
    /// (también se acepta en el encabezado X-Usuario).
    /// </summary>
    [HttpPost("api/modulos/{modulo}/acciones")]
    public async Task<IActionResult> RegistrarAccion(
        string modulo,
        [FromBody] AccionModuloRequest solicitud,
        CancellationToken ct)
    {
        try
        {
            var usuarioHeader = Request.Headers["X-Usuario"].FirstOrDefault();
            var registro = await _bitacora.RegistrarAccionAsync(modulo, solicitud, usuarioHeader, ct);
            return StatusCode(StatusCodes.Status201Created, new Reply
            {
                result = 1,
                mensaje = "Acción registrada en la bitácora.",
                data = BitacoraTool.ADto(registro)
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new Reply { result = 0, mensaje = ex.Message });
        }
    }
}
