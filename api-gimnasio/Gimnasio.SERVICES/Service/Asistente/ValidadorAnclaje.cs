using System.Text.RegularExpressions;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>
/// Verifica que toda cifra de la narración del LLM exista en el resultado
/// estructurado. Si el modelo inventa una cifra, la narración se descarta y
/// se responde con el mensaje determinístico.
/// </summary>
public static class ValidadorAnclaje
{
    private static readonly Regex SeparadorMiles =
        new(@"(?<=\d)[.,](?=\d{3}(?!\d))", RegexOptions.Compiled);
    private static readonly Regex GrupoDigitos = new(@"\d+", RegexOptions.Compiled);

    public static bool EstaAnclado(string? respuesta, string? fuente)
    {
        if (string.IsNullOrWhiteSpace(respuesta))
        {
            return false;
        }
        return NoAnclados(respuesta, fuente).Count == 0;
    }

    /// <summary>Grupos de dígitos de la respuesta que no aparecen en la fuente.</summary>
    public static IReadOnlyList<string> NoAnclados(string? respuesta, string? fuente)
    {
        if (string.IsNullOrWhiteSpace(respuesta))
        {
            return Array.Empty<string>();
        }
        var permitidos = Tokens(fuente);
        return Tokens(respuesta).Where(t => !permitidos.Contains(t)).ToList();
    }

    private static HashSet<string> Tokens(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }
        var limpio = SeparadorMiles.Replace(valor, string.Empty);
        return GrupoDigitos.Matches(limpio)
            .Select(m => m.Value.TrimStart('0'))
            .Select(v => v.Length == 0 ? "0" : v)
            .ToHashSet(StringComparer.Ordinal);
    }
}
