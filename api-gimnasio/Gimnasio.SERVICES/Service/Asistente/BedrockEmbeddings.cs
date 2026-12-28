using System.Text;
using System.Text.Json;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using Gimnasio.CORE.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Embeddings con Amazon Titan Text Embeddings v2 en Bedrock.</summary>
public sealed class BedrockEmbeddings : IEmbeddingsDocumentales
{
    private readonly IAmazonBedrockRuntime _bedrock;

    public BedrockEmbeddings(IAmazonBedrockRuntime bedrock, IConfiguration configuration)
        : this(
            bedrock,
            configuration["ASISTENTE_EMBEDDINGS_MODEL_ID"],
            configuration.GetValue("ASISTENTE_EMBEDDINGS_DIMENSIONES", 1024))
    {
    }

    public BedrockEmbeddings(IAmazonBedrockRuntime bedrock, string? modelo, int dimensiones)
    {
        _bedrock = bedrock;
        Modelo = string.IsNullOrWhiteSpace(modelo)
            ? "amazon.titan-embed-text-v2:0"
            : modelo;
        if (dimensiones < 8 || dimensiones > 4096)
        {
            throw new InvalidOperationException("ASISTENTE_EMBEDDINGS_DIMENSIONES debe estar entre 8 y 4096.");
        }
        Dimensiones = dimensiones;
    }

    public string Modelo { get; }
    public int Dimensiones { get; }

    public async Task<float[]> GenerarAsync(string texto, CancellationToken ct = default)
    {
        var recortado = texto ?? string.Empty;
        if (recortado.Length > 8000)
        {
            recortado = recortado[..8000];
        }
        var esTitanV2 = Modelo.Contains("titan-embed-text-v2", StringComparison.OrdinalIgnoreCase)
            || Modelo.Contains("embed-text-v2", StringComparison.OrdinalIgnoreCase);
        var cuerpo = esTitanV2
            ? JsonSerializer.Serialize(new { inputText = recortado, dimensions = Dimensiones, normalize = true })
            : JsonSerializer.Serialize(new { inputText = recortado });
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(cuerpo));
        var response = await _bedrock.InvokeModelAsync(new InvokeModelRequest
        {
            ModelId = Modelo,
            ContentType = "application/json",
            Accept = "application/json",
            Body = body
        }, ct);
        using var reader = new StreamReader(response.Body, Encoding.UTF8);
        using var doc = JsonDocument.Parse(await reader.ReadToEndAsync(ct));
        if (!doc.RootElement.TryGetProperty("embedding", out var arreglo)
            || arreglo.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"Bedrock ({Modelo}) no devolvió un embedding válido.");
        }
        var valores = arreglo.EnumerateArray().Select(x => x.GetSingle()).ToArray();
        if (valores.Length != Dimensiones)
        {
            throw new InvalidOperationException(
                $"El embedding tiene {valores.Length} dimensiones y se esperaban {Dimensiones}.");
        }
        return valores;
    }
}
