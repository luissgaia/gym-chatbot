using System.Globalization;
using System.Text;
using Gimnasio.CORE.Interfaces;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>
/// Embeddings determinísticos por hashing para desarrollo local y pruebas sin
/// Bedrock. El índice y las consultas deben usar el mismo proveedor y dimensión.
/// </summary>
public sealed class EmbeddingsLocales : IEmbeddingsDocumentales
{
    private static readonly HashSet<string> PalabrasVacias = new(StringComparer.Ordinal)
    {
        "que", "con", "para", "por", "como", "los", "las", "una", "uno",
        "del", "esta", "este", "son", "mas", "sus", "nos", "the", "and",
        "of", "to", "in", "is", "se", "la", "el", "de", "en", "a", "y",
        "o", "un", "su", "lo", "al", "si", "no", "me", "mi", "tu"
    };

    public EmbeddingsLocales(int dimensiones = 1024)
    {
        if (dimensiones < 8 || dimensiones > 4096)
        {
            throw new ArgumentOutOfRangeException(nameof(dimensiones));
        }
        Dimensiones = dimensiones;
    }

    public string Modelo => "local-hash-v1";
    public int Dimensiones { get; }

    public Task<float[]> GenerarAsync(string texto, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var vector = new float[Dimensiones];
        var tokens = Tokenizar(texto);
        if (tokens.Count == 0)
        {
            vector[(int)(HashEstable(Normalizar(texto)) % (uint)Dimensiones)] = 1f;
            return Task.FromResult(vector);
        }
        foreach (var token in tokens)
        {
            var hash = HashEstable(token);
            var indice = (int)(hash % (uint)Dimensiones);
            var signo = (hash & 0x8000_0000u) == 0 ? 1f : -1f;
            vector[indice] += signo;
        }
        for (var i = 0; i + 1 < tokens.Count; i++)
        {
            var hash = HashEstable(tokens[i] + " " + tokens[i + 1]);
            var indice = (int)(hash % (uint)Dimensiones);
            var signo = (hash & 0x8000_0000u) == 0 ? 1f : -1f;
            vector[indice] += 0.5f * signo;
        }
        var norma = MathF.Sqrt(vector.Sum(v => v * v));
        if (norma > 0)
        {
            for (var i = 0; i < vector.Length; i++)
            {
                vector[i] /= norma;
            }
        }
        return Task.FromResult(vector);
    }

    private static List<string> Tokenizar(string? texto)
    {
        var partes = Normalizar(texto).Split(
            new[] { ' ', '\n', '\r', '\t', '.', ',', ';', ':', '(', ')', '[', ']',
                '{', '}', '"', '\'', '«', '»', '-', '_', '/', '\\', '|', '!', '?', '¿', '¡' },
            StringSplitOptions.RemoveEmptyEntries);
        return partes.Where(p => p.Length >= 2 && !PalabrasVacias.Contains(p)).ToList();
    }

    private static string Normalizar(string? texto)
    {
        var descompuesto = (texto ?? string.Empty).Normalize(NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return sb.ToString();
    }

    private static uint HashEstable(string texto)
    {
        const uint offset = 2166136261;
        const uint prime = 16777619;
        var hash = offset;
        foreach (var c in texto)
        {
            hash ^= c;
            hash *= prime;
        }
        return hash;
    }
}
