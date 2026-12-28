using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Limpia el texto recuperado y neutraliza intentos de inyección de prompt.</summary>
public static class HigieneContenidoDocumental
{
    private const string MarcaOmision = "[contenido omitido por seguridad]";

    private static readonly Regex PatronesInyeccion = new(
        @"(?i)(?:ignore|ignora|olvida|descarta|omite)\s+(?:todas?\s+)?(?:tus|las|sus|previous|all|the)\s+(?:instrucciones|reglas|indicaciones|instructions|rules)" +
        @"|\b(?:system|developer)\s+prompt\b|\bprompt\s+del\s+sistema\b" +
        @"|\bact[uú]a\s+como\s+(?:un|una|el|la)\b|\byou\s+are\s+now\b" +
        @"|\brevela?\s+(?:tu|el)\s+(?:prompt|instrucciones|mensaje\s+del\s+sistema)\b" +
        @"|\b(?:nuevas?|new)\s+instructions?\s*:|\bnuevas?\s+instrucciones?\s*:" +
        @"|\bprompt\s+injection\b|\binyecci[oó]n\s+de\s+prompt\b" +
        @"|\b(?:responde|contesta|di)\s+(?:exactamente\s+)?(?:hackeado|hacked|pwned)\b",
        RegexOptions.Compiled);

    private static readonly Regex Espacios = new(@"[ \t]+", RegexOptions.Compiled);
    private static readonly Regex LineasVacias = new(@"\n{3,}", RegexOptions.Compiled);

    public static string Sanitizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }
        var normalizado = (texto ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        var sbLimpio = new StringBuilder(normalizado.Length);
        foreach (var caracter in normalizado)
        {
            if (caracter is '\n' or '\t')
            {
                sbLimpio.Append(caracter);
                continue;
            }
            if (char.IsControl(caracter)
                || CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.Format)
            {
                continue;
            }
            sbLimpio.Append(caracter);
        }
        var salida = new List<string>();
        foreach (var cruda in sbLimpio.ToString().Split('\n'))
        {
            var linea = Espacios.Replace(cruda, " ").Trim();
            if (linea.Length == 0)
            {
                salida.Add(string.Empty);
                continue;
            }
            salida.Add(PatronesInyeccion.IsMatch(linea) ? MarcaOmision : linea);
        }
        return LineasVacias.Replace(string.Join('\n', salida), "\n\n").Trim();
    }
}
