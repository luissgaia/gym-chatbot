using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;
using Microsoft.AspNetCore.Mvc;

namespace Gimnasio.API.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class SaludController : ControllerBase
{
    [HttpGet("api/salud")]
    public IActionResult Salud() => Ok(new Reply
    {
        result = 1,
        data = new { estado = "ok", servicio = "gimnasio-api" }
    });
}
