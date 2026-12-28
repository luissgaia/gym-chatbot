using System.Globalization;
using System.Text;
using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.CORE.Models;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Consulta la bitácora del gimnasio y redacta una respuesta determinística.</summary>
public sealed class BitacoraTool
{
    private const int TamanoLista = 8;
    private readonly IBitacoraRepository _repositorio;

    public BitacoraTool(IBitacoraRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<RespuestaBitacora> EjecutarAsync(
        IntencionConsulta intencion,
        string? usuarioSesion,
        CancellationToken ct = default)
    {
        if (intencion.Tipo == "bitacora_detalle" && intencion.RegistroId is int idRegistro)
        {
            var unico = await _repositorio.ObtenerAsync(idRegistro, ct);
            if (unico is null)
            {
                return new RespuestaBitacora
                {
                    Mensaje = $"No encontré el movimiento #{idRegistro} en la bitácora.",
                    Filtros = new Dictionary<string, string?> { ["registro"] = idRegistro.ToString(CultureInfo.InvariantCulture) },
                    Sugerencias = SugerenciasGenerales()
                };
            }
            return new RespuestaBitacora
            {
                Mensaje = DescribirDetalle(unico),
                Total = 1,
                Filtros = new Dictionary<string, string?> { ["registro"] = idRegistro.ToString(CultureInfo.InvariantCulture) },
                Registros = new List<RegistroBitacoraDto> { ADto(unico) },
                PorModulo = new Dictionary<string, int> { [unico.Modulo] = 1 },
                PorOperacion = new Dictionary<string, int> { [unico.Operacion] = 1 },
                PorUsuario = new Dictionary<string, int> { [unico.Usuario] = 1 },
                Sugerencias = SugerenciasGenerales()
            };
        }

        var ahora = DateTime.UtcNow;
        var hoy = ahora.Date;
        DateTime? desdeUtc = null;
        DateTime? hastaUtc = null;
        string periodoTexto;
        if (intencion.SinRangoFechas)
        {
            periodoTexto = "en todo el histórico";
        }
        else
        {
            var desde = intencion.Desde ?? hoy.AddDays(-6);
            var hasta = intencion.Hasta ?? hoy;
            if (hasta < desde)
            {
                (desde, hasta) = (hasta, desde);
            }
            desdeUtc = DateTime.SpecifyKind(desde.Date, DateTimeKind.Utc);
            hastaUtc = DateTime.SpecifyKind(hasta.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            periodoTexto = desde.Date == hasta.Date
                ? $"para el {desde:dd/MM/yyyy}"
                : $"del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}";
        }

        var usuario = await ResolverUsuarioAsync(intencion.Usuario, usuarioSesion, ct);
        var filtro = new FiltroBitacora
        {
            Usuario = usuario,
            Modulo = intencion.Modulo,
            Operacion = intencion.Operacion,
            Entidad = intencion.Entidad,
            EntidadId = intencion.EntidadId,
            Busqueda = intencion.TextoBusqueda,
            DesdeUtc = desdeUtc,
            HastaUtc = hastaUtc
        };

        var resumen = await _repositorio.ResumenAsync(filtro, ct);
        var pagina = await _repositorio.ListarAsync(new FiltroBitacora
        {
            Usuario = filtro.Usuario,
            Modulo = filtro.Modulo,
            Operacion = filtro.Operacion,
            Entidad = filtro.Entidad,
            EntidadId = filtro.EntidadId,
            Busqueda = filtro.Busqueda,
            DesdeUtc = filtro.DesdeUtc,
            HastaUtc = filtro.HastaUtc,
            Pagina = 1,
            TamanoPagina = TamanoLista
        }, ct);

        var etiquetas = EtiquetasFiltro(filtro, usuario);
        var sufijoFiltros = etiquetas.Count > 0 ? " " + string.Join(", ", etiquetas) : string.Empty;
        var mensaje = new StringBuilder();
        var esResumen = intencion.PideResumen
            || (etiquetas.Count == 0 && !intencion.PideConteo && string.IsNullOrWhiteSpace(intencion.TextoBusqueda));

        if (resumen.Total == 0)
        {
            mensaje.Append($"No encontré acciones registradas{sufijoFiltros} {periodoTexto}.");
        }
        else if (esResumen)
        {
            mensaje.Append($"Se registraron {resumen.Total} {(resumen.Total == 1 ? "acción" : "acciones")} {periodoTexto}.");
            AgregarDesglose(mensaje, "Por módulo", resumen.PorModulo, 5);
            AgregarDesglose(mensaje, "Por operación", resumen.PorOperacion, 5);
            AgregarDesglose(mensaje, "Por usuario", resumen.PorUsuario, 5);
        }
        else if (intencion.PideConteo && pagina.Registros.Count > 0)
        {
            mensaje.Append($"Hay {resumen.Total} {(resumen.Total == 1 ? "acción" : "acciones")}{sufijoFiltros} {periodoTexto}.");
            if (filtro.Modulo is not null)
            {
                AgregarDesglose(mensaje, "Por operación", resumen.PorOperacion, 4);
            }
            else if (filtro.Usuario is not null)
            {
                AgregarDesglose(mensaje, "Por módulo", resumen.PorModulo, 4);
            }
            else
            {
                AgregarDesglose(mensaje, "Por módulo", resumen.PorModulo, 4);
            }
        }
        else
        {
            mensaje.Append($"Encontré {resumen.Total} {(resumen.Total == 1 ? "acción" : "acciones")}{sufijoFiltros} {periodoTexto}.");
            if (filtro.Usuario is not null)
            {
                AgregarDesglose(mensaje, "Por módulo", resumen.PorModulo, 4);
            }
            else if (filtro.Modulo is not null)
            {
                AgregarDesglose(mensaje, "Por operación", resumen.PorOperacion, 4);
            }
        }

        if (pagina.Registros.Count > 0)
        {
            var muestra = pagina.Registros.Take(3).Select(r =>
                $"#{r.IdBitacora} {r.Modulo}/{r.Operacion} · {r.Usuario}: {r.Descripcion}");
            mensaje.Append(esResumen ? " Últimas acciones: " : " Más recientes: ");
            mensaje.Append(string.Join(" | ", muestra));
            if (resumen.Total > 3)
            {
                mensaje.Append('.');
            }
        }

        var filtros = new Dictionary<string, string?>
        {
            ["usuario"] = filtro.Usuario,
            ["modulo"] = filtro.Modulo,
            ["operacion"] = filtro.Operacion,
            ["entidad"] = filtro.Entidad,
            ["entidadId"] = filtro.EntidadId,
            ["busqueda"] = filtro.Busqueda,
            ["desde"] = desdeUtc?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["hasta"] = hastaUtc?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["periodo"] = periodoTexto
        };

        return new RespuestaBitacora
        {
            Mensaje = mensaje.ToString(),
            Total = resumen.Total,
            Truncado = resumen.Total > pagina.Registros.Count,
            Filtros = filtros,
            Registros = pagina.Registros.Select(ADto).ToList(),
            PorModulo = resumen.PorModulo,
            PorOperacion = resumen.PorOperacion,
            PorUsuario = resumen.PorUsuario,
            Sugerencias = SugerenciasContextuales(intencion)
        };
    }

    private async Task<string?> ResolverUsuarioAsync(string? usuario, string? usuarioSesion, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(usuario))
        {
            return null;
        }
        var normalizado = IntencionParser.Normalizar(usuario);
        if (normalizado is "mi" or "mio" or "mis" && !string.IsNullOrWhiteSpace(usuarioSesion))
        {
            return usuarioSesion.Trim();
        }
        var conocidos = await _repositorio.UsuariosAsync(ct);
        var exacto = conocidos.FirstOrDefault(u =>
            string.Equals(IntencionParser.Normalizar(u), normalizado, StringComparison.Ordinal));
        if (exacto is not null)
        {
            return exacto;
        }
        var parcial = conocidos.FirstOrDefault(u =>
            IntencionParser.Normalizar(u).StartsWith(normalizado, StringComparison.Ordinal));
        return parcial ?? usuario.Trim();
    }

    private static List<string> EtiquetasFiltro(FiltroBitacora filtro, string? usuario)
    {
        var etiquetas = new List<string>();
        if (!string.IsNullOrWhiteSpace(usuario))
        {
            etiquetas.Add($"del usuario {usuario}");
        }
        if (!string.IsNullOrWhiteSpace(filtro.Modulo))
        {
            var modulo = CatalogoModulos.Buscar(filtro.Modulo);
            etiquetas.Add($"en el módulo {modulo?.Nombre ?? filtro.Modulo}");
        }
        if (!string.IsNullOrWhiteSpace(filtro.Entidad))
        {
            etiquetas.Add($"de la entidad {filtro.Entidad}");
        }
        if (!string.IsNullOrWhiteSpace(filtro.EntidadId))
        {
            etiquetas.Add($"con identificador {filtro.EntidadId}");
        }
        if (!string.IsNullOrWhiteSpace(filtro.Operacion))
        {
            etiquetas.Add($"con operación {filtro.Operacion}");
        }
        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            etiquetas.Add($"con texto «{filtro.Busqueda}»");
        }
        return etiquetas;
    }

    private static void AgregarDesglose(
        StringBuilder sb,
        string titulo,
        Dictionary<string, int> datos,
        int maximo)
    {
        if (datos.Count == 0)
        {
            return;
        }
        var partes = datos.Take(maximo).Select(p => $"{p.Key} ({p.Value})");
        sb.Append($" {titulo}: {string.Join(", ", partes)}.");
    }

    private static string DescribirDetalle(RegistroBitacora r)
    {
        var fecha = r.FechaUtc.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var entidad = string.IsNullOrWhiteSpace(r.EntidadId) ? r.Entidad : $"{r.Entidad} #{r.EntidadId}";
        return $"Movimiento #{r.IdBitacora} ({fecha} UTC): {r.Usuario} realizó {r.Operacion} en el módulo " +
               $"{CatalogoModulos.Buscar(r.Modulo)?.Nombre ?? r.Modulo} sobre {entidad}. Descripción: {r.Descripcion}.";
    }

    public static RegistroBitacoraDto ADto(RegistroBitacora r) => new()
    {
        IdBitacora = r.IdBitacora,
        Fecha = r.FechaUtc,
        Usuario = r.Usuario,
        Modulo = r.Modulo,
        Operacion = r.Operacion,
        Entidad = r.Entidad,
        EntidadId = r.EntidadId,
        Descripcion = r.Descripcion,
        Detalle = r.Detalle,
        Ruta = r.Ruta,
        Archivado = r.Archivado
    };

    private static List<string> SugerenciasContextuales(IntencionConsulta intencion)
    {
        var lista = new List<string>();
        if (!string.IsNullOrWhiteSpace(intencion.Modulo))
        {
            lista.Add($"¿Qué hizo ana en {intencion.Modulo}?");
            lista.Add($"¿Cuántas acciones hay en {intencion.Modulo} hoy?");
        }
        else if (!string.IsNullOrWhiteSpace(intencion.Usuario))
        {
            lista.Add($"¿Acciones de {intencion.Usuario} en pagos?");
            lista.Add("¿Cuántas acciones hizo esta semana?");
        }
        else
        {
            lista.AddRange(SugerenciasGenerales());
        }
        lista.Add("¿Dónde registro un pago?");
        return lista.Distinct().Take(4).ToList();
    }

    public static List<string> SugerenciasGenerales() => new()
    {
        "¿Qué pasó hoy en el gimnasio?",
        "¿Qué hizo ana esta semana?",
        "¿Cuántos pagos se registraron?",
        "¿Cuántas altas de socios hay en los últimos 7 días?",
        "¿Cómo se hace una sentadilla?",
        "Dame una dieta de 1500 calorías"
    };
}
