using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Gimnasio.SERVICES.Service.Asistente;

public sealed class DocumentoMetadata
{
    public string Id { get; set; } = string.Empty;
    public string Documento { get; set; } = string.Empty;
    public string Archivo { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Fuente { get; set; } = string.Empty;
    public string? OrigenPdf { get; set; }
    public List<string> RolesPermitidos { get; set; } = new();
    public List<string> Modulos { get; set; } = new();
    public string? TCode { get; set; }
    public string? VigenteDesde { get; set; }
    public bool RequiereAdvertenciaVigencia { get; set; }
    public List<string> Alias { get; set; } = new();
}

public sealed class CatalogoDocumentos
{
    public string Version { get; set; } = string.Empty;
    public List<DocumentoMetadata> Documentos { get; set; } = new();
}

public sealed class FragmentoCorpus
{
    public string DocumentoId { get; init; } = string.Empty;
    public string Documento { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string Fuente { get; init; } = string.Empty;
    public string? TCode { get; init; }
    public string? VigenteDesde { get; init; }
    public bool RequiereAdvertenciaVigencia { get; init; }
    public IReadOnlyList<string> RolesPermitidos { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Modulos { get; init; } = Array.Empty<string>();
    public string Seccion { get; init; } = string.Empty;
    public int? Pagina { get; init; }
    public string Texto { get; init; } = string.Empty;
    public string TextoPlano { get; init; } = string.Empty;
    public string SeccionPlano { get; init; } = string.Empty;
    public string HashContenido { get; init; } = string.Empty;
    public string ChunkId { get; init; } = string.Empty;
}

public sealed class CorpusDocumental
{
    public string Version { get; init; } = string.Empty;
    public string? RutaDocs { get; init; }
    public List<DocumentoMetadata> Documentos { get; init; } = new();
    public List<FragmentoCorpus> Fragmentos { get; init; } = new();

    public DocumentoMetadata? Documento(string id) =>
        Documentos.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<FragmentoCorpus> FragmentosVisibles(
        IReadOnlyCollection<string>? roles,
        string? modulo) =>
        Fragmentos.Where(f => EsVisible(f, roles, modulo)).ToList();

    public bool EsVisible(FragmentoCorpus fragmento, IReadOnlyCollection<string>? roles, string? modulo)
    {
        var permitidoRol = fragmento.RolesPermitidos.Contains("*", StringComparer.Ordinal)
            || (roles is not null && fragmento.RolesPermitidos.Any(r =>
                roles.Any(rol => string.Equals(rol, r, StringComparison.OrdinalIgnoreCase))));
        if (!permitidoRol)
        {
            return false;
        }
        if (string.IsNullOrWhiteSpace(modulo) || fragmento.Modulos.Count == 0)
        {
            return true;
        }
        var buscado = modulo.Trim();
        return fragmento.Modulos.Any(m =>
            m == "*"
            || string.Equals(m, "todos", StringComparison.OrdinalIgnoreCase)
            || string.Equals(m, buscado, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Carga catálogo y textos de docs/biblioteca, y produce los mismos chunks que
/// consume el índice pgvector. Cada página se trocea en fragmentos de ~900
/// caracteres con solapamiento de 100.
/// </summary>
public static class CorpusDocumentalLoader
{
    private const int MaxChunk = 900;
    private const int Overlap = 100;

    private static readonly object Candado = new();
    private static CorpusDocumental? _corpus;
    private static string? _motivo;

    private static readonly Regex PaginaRegex = new(@"^=== Página (\d+) ===$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ItemRegex = new(@"^(?:[•\-*]|\d+[.)]|[a-zA-Z]\))\s+", RegexOptions.Compiled);
    private static readonly Regex Espacios = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex SeparadorOracion = new(@"[.!?]\s+|\n+", RegexOptions.Compiled);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static (CorpusDocumental? Corpus, string? Motivo) Obtener()
    {
        lock (Candado)
        {
            if (_corpus is not null)
            {
                return (_corpus, null);
            }
            if (_motivo is not null)
            {
                return (null, _motivo);
            }
            var docsDir = BuscarDirectorioDocs();
            if (docsDir is null)
            {
                _motivo = "No se encontró docs/biblioteca";
                return (null, _motivo);
            }
            try
            {
                _corpus = CargarDirectorio(docsDir);
                if (_corpus.Fragmentos.Count == 0)
                {
                    _motivo = "El catálogo documental no tiene fragmentos disponibles";
                    return (null, _motivo);
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException)
            {
                _motivo = $"No se pudo cargar el corpus documental: {ex.Message}";
                return (null, _motivo);
            }
            return (_corpus, null);
        }
    }

    public static void LimpiarCache()
    {
        lock (Candado)
        {
            _corpus = null;
            _motivo = null;
        }
    }

    public static string? BuscarDirectorioDocs()
    {
        var bases = new List<string>();
        var configurado = Environment.GetEnvironmentVariable("ASISTENTE_DOCS_PATH");
        if (!string.IsNullOrWhiteSpace(configurado))
        {
            bases.Add(configurado);
        }
        bases.Add(AppContext.BaseDirectory);
        bases.Add(Directory.GetCurrentDirectory());
        foreach (var baseDir in bases)
        {
            var actual = new DirectoryInfo(baseDir);
            for (var i = 0; i < 8 && actual is not null; i++, actual = actual.Parent)
            {
                var candidato = Path.Combine(actual.FullName, "docs");
                if (File.Exists(Path.Combine(candidato, "biblioteca", "catalogo-documentos.json")))
                {
                    return candidato;
                }
            }
        }
        return null;
    }

    public static CorpusDocumental CargarDirectorio(string docsDir)
    {
        var bibliotecaDir = Path.Combine(docsDir, "biblioteca");
        var rutaCatalogo = Path.Combine(bibliotecaDir, "catalogo-documentos.json");
        if (!File.Exists(rutaCatalogo))
        {
            throw new InvalidOperationException($"No se encontró el catálogo documental: {rutaCatalogo}");
        }
        var catalogo = JsonSerializer.Deserialize<CatalogoDocumentos>(
            File.ReadAllText(rutaCatalogo), JsonOptions)
            ?? throw new InvalidOperationException("El catálogo documental está vacío.");
        var documentos = catalogo.Documentos
            .Where(d => !string.Equals(d.Id, "indice", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (documentos.Count == 0)
        {
            throw new InvalidOperationException("El catálogo documental no tiene documentos.");
        }

        var fragmentos = new List<FragmentoCorpus>();
        foreach (var documento in documentos)
        {
            if (string.IsNullOrWhiteSpace(documento.Id) || string.IsNullOrWhiteSpace(documento.Documento)
                || string.IsNullOrWhiteSpace(documento.Archivo))
            {
                throw new InvalidOperationException("El catálogo documental tiene una entrada incompleta.");
            }
            if (documento.RolesPermitidos.Count == 0)
            {
                documento.RolesPermitidos.Add("*");
            }
            var ruta = Path.Combine(bibliotecaDir, documento.Archivo);
            if (!File.Exists(ruta))
            {
                continue;
            }
            foreach (var (seccion, pagina, texto) in LeerPaginas(ruta))
            {
                foreach (var chunk in Trocear(texto))
                {
                    AgregarFragmento(documento, fragmentos, seccion, pagina, chunk);
                }
            }
        }

        return new CorpusDocumental
        {
            Version = CalcularVersion(catalogo, fragmentos),
            RutaDocs = docsDir,
            Documentos = documentos,
            Fragmentos = fragmentos
        };
    }

    private static string CalcularVersion(CatalogoDocumentos catalogo, List<FragmentoCorpus> fragmentos)
    {
        var piezas = new List<string> { catalogo.Version };
        piezas.AddRange(catalogo.Documentos.Select(d => $"{d.Id}:{d.Version}:{d.Archivo}"));
        piezas.AddRange(fragmentos.Select(f => $"{f.DocumentoId}:{f.ChunkId}:{f.HashContenido}"));
        return $"lex-{Sha256(string.Join("|", piezas))[..12]}";
    }

    /// <summary>Separa el texto por marcadores de página y deduce un título de sección por página.</summary>
    private static IEnumerable<(string Seccion, int Pagina, string Texto)> LeerPaginas(string ruta)
    {
        var paginaActual = 0;
        var lineas = new List<string>();
        foreach (var cruda in File.ReadAllLines(ruta))
        {
            var linea = cruda.Trim();
            var marca = PaginaRegex.Match(linea);
            if (marca.Success)
            {
                if (paginaActual > 0)
                {
                    var resultado = ConstruirPagina(lineas, paginaActual);
                    if (resultado is not null)
                    {
                        yield return resultado.Value;
                    }
                }
                paginaActual = int.Parse(marca.Groups[1].Value, CultureInfo.InvariantCulture);
                lineas.Clear();
                continue;
            }
            if (paginaActual > 0 && linea.Length > 0)
            {
                lineas.Add(linea);
            }
        }
        if (paginaActual > 0)
        {
            var resultado = ConstruirPagina(lineas, paginaActual);
            if (resultado is not null)
            {
                yield return resultado.Value;
            }
        }
    }

    private static (string Seccion, int Pagina, string Texto)? ConstruirPagina(List<string> lineas, int pagina)
    {
        if (lineas.Count == 0)
        {
            return null;
        }
        var seccion = DeduccionTitulo(lineas, pagina);
        var sb = new StringBuilder();
        foreach (var linea in lineas)
        {
            if (ItemRegex.IsMatch(linea) && sb.Length > 0)
            {
                sb.Append('\n');
            }
            else if (sb.Length > 0)
            {
                sb.Append(' ');
            }
            sb.Append(linea);
        }
        var texto = Espacios.Replace(sb.ToString().Replace(" \n", "\n").Replace("\n ", "\n"), " ").Trim();
        return texto.Length >= 40 ? (seccion, pagina, texto) : null;
    }

    private static string DeduccionTitulo(List<string> lineas, int pagina)
    {
        foreach (var linea in lineas.Take(4))
        {
            var limpia = linea.Trim();
            if (limpia.Length < 6 || limpia.Length > 105 || limpia.StartsWith("•"))
            {
                continue;
            }
            if (Regex.IsMatch(limpia, @"^[0-9\s._-]+$"))
            {
                continue;
            }
            return limpia.TrimEnd('.', '-', ' ');
        }
        return $"Página {pagina}";
    }

    private static IEnumerable<string> Trocear(string texto)
    {
        var limpio = HigieneContenidoDocumental.Sanitizar(texto);
        if (limpio.Length <= MaxChunk)
        {
            if (limpio.Length >= 40)
            {
                yield return limpio;
            }
            yield break;
        }
        var inicio = 0;
        while (inicio < limpio.Length)
        {
            var largo = Math.Min(MaxChunk, limpio.Length - inicio);
            if (inicio + largo < limpio.Length)
            {
                var ventana = limpio.Substring(inicio, largo);
                var corte = ventana.LastIndexOfAny(new[] { '.', '\n' });
                if (corte < MaxChunk / 2)
                {
                    corte = ventana.LastIndexOf(' ');
                }
                if (corte > MaxChunk / 3)
                {
                    largo = corte + 1;
                }
            }
            var chunk = limpio.Substring(inicio, largo).Trim();
            if (chunk.Length >= 40)
            {
                yield return chunk;
            }
            if (inicio + largo >= limpio.Length)
            {
                yield break;
            }
            var siguiente = inicio + largo - Overlap;
            if (siguiente <= inicio)
            {
                siguiente = inicio + largo;
            }
            // Alinear el siguiente inicio al comienzo de una palabra para no partir tokens.
            var espacio = limpio.IndexOf(' ', siguiente);
            inicio = espacio > 0 && espacio < inicio + largo ? espacio + 1 : siguiente;
        }
    }

    private static void AgregarFragmento(
        DocumentoMetadata documento,
        List<FragmentoCorpus> fragmentos,
        string seccion,
        int? pagina,
        string texto)
    {
        var sanitizado = HigieneContenidoDocumental.Sanitizar(texto);
        if (sanitizado.Length < 40)
        {
            return;
        }
        var hash = Sha256(sanitizado);
        fragmentos.Add(new FragmentoCorpus
        {
            DocumentoId = documento.Id,
            Documento = documento.Documento,
            Version = documento.Version,
            Fuente = documento.Fuente,
            TCode = documento.TCode,
            VigenteDesde = documento.VigenteDesde,
            RequiereAdvertenciaVigencia = documento.RequiereAdvertenciaVigencia,
            RolesPermitidos = documento.RolesPermitidos.AsReadOnly(),
            Modulos = documento.Modulos.AsReadOnly(),
            Seccion = seccion,
            Pagina = pagina,
            Texto = sanitizado,
            TextoPlano = Normalizar(sanitizado),
            SeccionPlano = Normalizar(seccion),
            HashContenido = hash,
            ChunkId = Sha256($"{documento.Id}|{seccion}|{pagina}|{sanitizado}")[..16]
        });
    }

    public static string ClaveTitulo(string? texto) =>
        Regex.Replace(Normalizar(texto), @"[^a-z0-9]+", " ").Trim();

    public static bool CoincideConTituloSeccion(string? texto, IEnumerable<FragmentoCorpus> fragmentos)
    {
        var consulta = ClaveTitulo(texto);
        if (consulta.Length < 8)
        {
            return false;
        }
        foreach (var fragmento in fragmentos)
        {
            var seccion = ClaveTitulo(fragmento.Seccion);
            if (seccion.Length < 8)
            {
                continue;
            }
            if (string.Equals(seccion, consulta, StringComparison.Ordinal))
            {
                return true;
            }
            if (seccion.Length >= 18 && consulta.Contains(seccion, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public static string Normalizar(string? texto)
    {
        var descompuesto = (texto ?? string.Empty).Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return Espacios.Replace(sb.ToString(), " ").Trim();
    }

    private static string Sha256(string texto)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(texto));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
