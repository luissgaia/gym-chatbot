using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Detector acotado de insultos comunes para no repetir lenguaje ofensivo.</summary>
public static class ContenidoOfensivo
{
    private static readonly Regex Patron = new(
        @"\b(?:" +
        @"pendej\w*|ching\w*|mierd\w*|jod\w*|cabron\w*|put[oa]s?|verga\w*|" +
        @"pinche\w*|culer\w*|mamad\w*|cagad\w*|cagar\w*|cag[oó]n\w*|" +
        @"idiot\w*|imbecil\w*|estupid\w*|tarad\w*|maricon\w*|jot[oa]s?|" +
        @"ojete\w*|zorr[ao]\w*|" +
        @"fuck\w*|shit\w*|bitch\w*|asshole\w*|cunt\w*" +
        @")\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool Contiene(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(caracter);
            }
        }
        return Patron.IsMatch(sb.ToString().ToLowerInvariant());
    }
}
