using System.Text.RegularExpressions;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Resuelve en qué módulo y acción se realiza una operación del gimnasio.</summary>
public sealed class NavegacionTool
{
    private static readonly HashSet<string> PalabrasVacias = new(StringComparer.Ordinal)
    {
        "de", "del", "la", "el", "los", "las", "un", "una", "unos", "unas",
        "a", "al", "en", "y", "o", "para", "por", "con", "sin", "que", "como",
        "donde", "mi", "su", "sus", "tu", "tus", "se", "lo"
    };

    public RespuestaNavegacion Ejecutar(string mensaje, string? usuario, string? moduloContexto)
    {
        var texto = IntencionParser.Normalizar(mensaje);
        var rutaUsuario = string.IsNullOrWhiteSpace(usuario) ? "usuario" : usuario.Trim();

        if (Regex.IsMatch(texto, @"\b(?:bitacora|auditoria)\b"))
        {
            return new RespuestaNavegacion
            {
                Modulo = "bitacora",
                ModuloNombre = "Bitácora",
                Ruta = $"/inicio/{Uri.EscapeDataString(rutaUsuario)}/bitacora",
                Mensaje = $"Puedes consultar todas las acciones registradas en la bitácora desde /inicio/{rutaUsuario}/bitacora.",
                Sugerencias = new List<string> { "¿Qué pasó hoy en el gimnasio?", "¿Qué hizo ana esta semana?" }
            };
        }

        var modulo = DetectarModulo(texto)
            ?? (moduloContexto is not null ? CatalogoModulos.Buscar(moduloContexto) : null)
            ?? BuscarPorAccion(texto)?.Modulo;

        if (modulo is null)
        {
            return new RespuestaNavegacion
            {
                Modulo = "inicio",
                ModuloNombre = "Panel general",
                Ruta = $"/inicio/{Uri.EscapeDataString(rutaUsuario)}",
                Mensaje = $"No identifiqué un módulo concreto. Puedes empezar desde el panel general o preguntar por socios, pagos, clases, rutinas, nutrición o inventario.",
                Sugerencias = new List<string>
                {
                    "¿Dónde registro un pago?",
                    "¿Dónde doy de alta un socio?",
                    "¿Dónde asigno una rutina?",
                    "¿Dónde veo la bitácora?"
                }
            };
        }

        var accion = BuscarAccionEnModulo(modulo, texto) ?? BuscarPorAccion(texto)?.Accion;
        if (accion is not null && modulo.Acciones.All(a => a.Id != accion.Id))
        {
            modulo = CatalogoModulos.Buscar(CatalogoModulos.Modulos.First(m => m.Acciones.Contains(accion)).Id)!;
        }

        var ruta = modulo.Id == "inicio"
            ? $"/inicio/{Uri.EscapeDataString(rutaUsuario)}"
            : $"/inicio/{Uri.EscapeDataString(rutaUsuario)}/{modulo.Ruta}";
        var mensajeResp = accion is not null
            ? $"Para «{accion.Etiqueta}» entra al módulo {modulo.Nombre} ({ruta})."
            : $"El módulo {modulo.Nombre} está en {ruta}. {modulo.Descripcion}";

        return new RespuestaNavegacion
        {
            Modulo = modulo.Id,
            ModuloNombre = modulo.Nombre,
            Ruta = ruta,
            AccionId = accion?.Id,
            AccionEtiqueta = accion?.Etiqueta,
            Mensaje = mensajeResp,
            Sugerencias = new List<string>
            {
                $"¿Qué acciones hay en {modulo.Nombre.ToLowerInvariant()} hoy?",
                "¿Dónde veo la bitácora?",
                "¿Cómo se hace una sentadilla?"
            }
        };
    }

    private static ModuloDefinicion? DetectarModulo(string texto)
    {
        ModuloDefinicion? mejor = null;
        var largo = 0;
        foreach (var modulo in CatalogoModulos.Modulos)
        {
            foreach (var alias in modulo.Aliases.Append(modulo.Id).Append(modulo.Nombre))
            {
                var normalizado = IntencionParser.Normalizar(alias);
                if (normalizado.Length <= largo)
                {
                    continue;
                }
                var coincide = normalizado.Contains(' ')
                    ? texto.Contains(normalizado, StringComparison.Ordinal)
                    : Regex.IsMatch(texto, $@"\b{Regex.Escape(normalizado)}\b");
                if (coincide)
                {
                    mejor = modulo;
                    largo = normalizado.Length;
                }
            }
        }
        return mejor;
    }

    private static AccionModuloDefinicion? BuscarAccionEnModulo(ModuloDefinicion modulo, string texto)
    {
        AccionModuloDefinicion? mejor = null;
        var mejorPuntaje = 0;
        foreach (var accion in modulo.Acciones)
        {
            var tokens = IntencionParser.Normalizar($"{accion.Id.Replace('_', ' ')} {accion.Etiqueta}")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 3 && !PalabrasVacias.Contains(t))
                .Distinct()
                .ToList();
            var puntaje = tokens.Count(t => Regex.IsMatch(texto, $@"\b{Regex.Escape(t)}\b"));
            if (puntaje > mejorPuntaje)
            {
                mejor = accion;
                mejorPuntaje = puntaje;
            }
        }
        return mejorPuntaje > 0 ? mejor : null;
    }

    private static (ModuloDefinicion Modulo, AccionModuloDefinicion Accion)? BuscarPorAccion(string texto)
    {
        foreach (var modulo in CatalogoModulos.Modulos)
        {
            var accion = BuscarAccionEnModulo(modulo, texto);
            if (accion is not null)
            {
                return (modulo, accion);
            }
        }
        return null;
    }
}
