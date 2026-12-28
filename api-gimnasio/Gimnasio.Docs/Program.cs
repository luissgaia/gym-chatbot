using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Amazon;
using Amazon.BedrockRuntime;
using Amazon.Runtime.CredentialManagement;
using Gimnasio.CORE.Interfaces;
using Gimnasio.SERVICES.Service.Asistente;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Gimnasio.Docs;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static async Task<int> Main(string[] args)
    {
        var primerArg = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? args[0] : null;
        var comando = (primerArg ?? "reindexar").ToLowerInvariant();
        var resto = primerArg is null ? args : args.Skip(1).ToArray();
        var opciones = LeerOpciones(resto);

        if (comando is "ayuda" or "help" or "-h" or "--help")
        {
            MostrarAyuda();
            return 0;
        }
        if (comando is not ("reindexar" or "actualizar-textos"))
        {
            Console.Error.WriteLine($"Comando desconocido: {comando}");
            MostrarAyuda();
            return 1;
        }
        try
        {
            var docsDir = ResolverDocsDir(opciones.GetValueOrDefault("docs"));
            if (opciones.ContainsKey("actualizar-textos") || comando == "actualizar-textos")
            {
                var pdfsDir = opciones.GetValueOrDefault("pdfs");
                await ExtraerTextosAsync(docsDir, pdfsDir, opciones.GetValueOrDefault("solo"));
            }
            if (comando == "actualizar-textos")
            {
                return 0;
            }
            var conexion = opciones.GetValueOrDefault("conexion")
                ?? Environment.GetEnvironmentVariable("ASISTENTE_DOCUMENTOS_CONEXION");
            if (string.IsNullOrWhiteSpace(conexion))
            {
                throw new InvalidOperationException(
                    "Falta --conexion o ASISTENTE_DOCUMENTOS_CONEXION para reindexar en pgvector.");
            }
            var tabla = opciones.GetValueOrDefault("tabla")
                ?? Environment.GetEnvironmentVariable("ASISTENTE_DOCUMENTOS_TABLA")
                ?? RepositorioDocumentosSql.TablaPorDefecto;
            var embeddings = CrearEmbeddings(opciones);
            var indexador = new IndexadorDocumentos(embeddings);
            var resultado = await indexador.ReindexarAsync(docsDir, conexion, tabla, opciones.GetValueOrDefault("solo"));
            Console.WriteLine(JsonSerializer.Serialize(resultado, JsonOptions));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static void MostrarAyuda()
    {
        Console.WriteLine("""
            Gimnasio.Docs — ingesta y reindexado del corpus documental a pgvector

            Uso:
              dotnet run --project Gimnasio.Docs -- reindexar [opciones]
              dotnet run --project Gimnasio.Docs -- actualizar-textos [--docs <dir>] [--pdfs <dir>] [--solo <id>]

            Opciones de reindexar:
              --docs <dir>            Directorio docs/ del proyecto (si se omite, se busca automáticamente).
              --conexion <conn>       Cadena Npgsql a PostgreSQL con pgvector (o ASISTENTE_DOCUMENTOS_CONEXION).
              --tabla <nombre>        Tabla de chunks; default asistente_documento_chunks.
              --solo <documentoId>    Reindexa solo un documento.
              --embeddings bedrock|local  Proveedor de embeddings (default bedrock).
              --modelo <id>           Modelo de embeddings de Bedrock (default amazon.titan-embed-text-v2:0).
              --dimensiones <n>       Dimensión del vector; debe coincidir con el índice (default 1024).
              --perfil <aws-profile>  Perfil AWS para Bedrock (opcional).
              --region <region>       Región de Bedrock (default us-east-1).

            Notas:
              - ASISTENTE_EMBEDDINGS_PROVEEDOR=local solo para pruebas/desarrollo local; no usar en producción.
              - El catálogo está en docs/biblioteca/catalogo-documentos.json.
              - Los textos .txt ya vienen incluidos; actualizar-textos regenera desde PDFs colocados en --pdfs.
            """);
    }

    private static Dictionary<string, string?> LeerOpciones(string[] args)
    {
        var opciones = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }
            var clave = arg[2..];
            if (clave == "actualizar-textos" || i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                opciones[clave] = "true";
            }
            else
            {
                opciones[clave] = args[++i];
            }
        }
        return opciones;
    }

    private static string ResolverDocsDir(string? configurado)
    {
        if (!string.IsNullOrWhiteSpace(configurado))
        {
            return Path.GetFullPath(configurado);
        }
        var actual = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (var i = 0; i < 6 && actual is not null; i++, actual = actual.Parent)
        {
            var candidato = Path.Combine(actual.FullName, "docs");
            if (File.Exists(Path.Combine(candidato, "biblioteca", "catalogo-documentos.json")))
            {
                return candidato;
            }
        }
        var desdeBase = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && desdeBase is not null; i++, desdeBase = desdeBase.Parent)
        {
            var candidato = Path.Combine(desdeBase.FullName, "docs");
            if (File.Exists(Path.Combine(candidato, "biblioteca", "catalogo-documentos.json")))
            {
                return candidato;
            }
        }
        throw new InvalidOperationException("No se encontró docs/biblioteca/catalogo-documentos.json.");
    }

    private static IEmbeddingsDocumentales CrearEmbeddings(Dictionary<string, string?> opciones)
    {
        var proveedor = (opciones.GetValueOrDefault("embeddings")
            ?? Environment.GetEnvironmentVariable("ASISTENTE_EMBEDDINGS_PROVEEDOR")
            ?? "bedrock").Trim().ToLowerInvariant();
        var dimensiones = opciones.TryGetValue("dimensiones", out var dimStr) && int.TryParse(dimStr, out var d)
            ? d
            : int.TryParse(Environment.GetEnvironmentVariable("ASISTENTE_EMBEDDINGS_DIMENSIONES"), out var envD)
                ? envD
                : 1024;
        if (proveedor == "local")
        {
            return new EmbeddingsLocales(dimensiones);
        }
        var modelo = opciones.GetValueOrDefault("modelo")
            ?? Environment.GetEnvironmentVariable("ASISTENTE_EMBEDDINGS_MODEL_ID")
            ?? "amazon.titan-embed-text-v2:0";
        var region = opciones.GetValueOrDefault("region")
            ?? Environment.GetEnvironmentVariable("ASISTENTE_BEDROCK_REGION")
            ?? Environment.GetEnvironmentVariable("AWS_REGION")
            ?? "us-east-1";
        var perfil = opciones.GetValueOrDefault("perfil") ?? Environment.GetEnvironmentVariable("AWS_PROFILE");
        Amazon.Runtime.AWSCredentials? credenciales = null;
        if (!string.IsNullOrWhiteSpace(perfil))
        {
            var cadena = new CredentialProfileStoreChain();
            if (cadena.TryGetAWSCredentials(perfil, out var dePerfil))
            {
                credenciales = dePerfil;
            }
        }
        var cfg = new AmazonBedrockRuntimeConfig { RegionEndpoint = RegionEndpoint.GetBySystemName(region) };
        var cliente = credenciales is null
            ? new AmazonBedrockRuntimeClient(cfg)
            : new AmazonBedrockRuntimeClient(credenciales, cfg);
        return new BedrockEmbeddings(cliente, modelo, dimensiones);
    }

    private static async Task ExtraerTextosAsync(string docsDir, string? pdfsDir, string? solo)
    {
        var bibliotecaDir = Path.Combine(docsDir, "biblioteca");
        var rutaCatalogo = Path.Combine(bibliotecaDir, "catalogo-documentos.json");
        var catalogo = JsonSerializer.Deserialize<CatalogoDocumentos>(await File.ReadAllTextAsync(rutaCatalogo), JsonOptions)
            ?? throw new InvalidOperationException("Catálogo vacío.");
        var dirPdfs = string.IsNullOrWhiteSpace(pdfsDir) ? bibliotecaDir : Path.GetFullPath(pdfsDir);
        var procesados = 0;
        foreach (var doc in catalogo.Documentos)
        {
            if (!string.IsNullOrWhiteSpace(solo)
                && !string.Equals(doc.Id, solo, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (string.IsNullOrWhiteSpace(doc.OrigenPdf))
            {
                continue;
            }
            var rutaPdf = Path.Combine(dirPdfs, doc.OrigenPdf);
            if (!File.Exists(rutaPdf))
            {
                Console.Error.WriteLine($"Aviso: no existe {rutaPdf}; se conserva {doc.Archivo}.");
                continue;
            }
            var sb = new StringBuilder();
            using var pdf = PdfDocument.Open(rutaPdf);
            for (var i = 1; i <= pdf.NumberOfPages; i++)
            {
                var page = pdf.GetPage(i);
                var raw = ContentOrderTextExtractor.GetText(page) ?? string.Empty;
                raw = raw.Replace('\u00A0', ' ').Replace("\r\n", "\n").Replace('\r', '\n');
                raw = Regex.Replace(raw, @"[ \t]+", " ");
                raw = Regex.Replace(raw, @"\n{3,}", "\n\n");
                sb.AppendLine($"\n=== Página {i} ===");
                sb.AppendLine(raw.Trim());
            }
            var rutaTxt = Path.Combine(bibliotecaDir, doc.Archivo);
            await File.WriteAllTextAsync(rutaTxt, sb.ToString().Trim() + "\n", new UTF8Encoding(false));
            Console.WriteLine($"Texto actualizado: {doc.Archivo}");
            procesados++;
        }
        Console.WriteLine($"Documentos extraídos: {procesados}");
    }
}
