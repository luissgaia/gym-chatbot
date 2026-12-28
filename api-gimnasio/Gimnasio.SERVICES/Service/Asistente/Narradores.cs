using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib.Asistente;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Modo determinístico: la respuesta ya viene redactada por la tool.</summary>
public sealed class NarradorDeterministico : INarradorAsistente
{
    public bool Habilitado => false;
    public bool ConsumeTokens => false;

    public Task<NarracionAsistente?> NarrarAsync(
        string tipoConsulta,
        object datos,
        CancellationToken ct = default) => Task.FromResult<NarracionAsistente?>(null);
}

/// <summary>Narrador de prueba para Development/Testing; no usa Bedrock.</summary>
public sealed class NarradorMock : INarradorAsistente
{
    public bool Habilitado => true;
    public bool ConsumeTokens => false;

    public Task<NarracionAsistente?> NarrarAsync(
        string tipoConsulta,
        object datos,
        CancellationToken ct = default)
    {
        var mensaje = datos.GetType().GetProperty("Mensaje")?.GetValue(datos) as string;
        return Task.FromResult<NarracionAsistente?>(new NarracionAsistente
        {
            Texto = $"[mock] {mensaje ?? "Respuesta simulada."}",
            Modelo = "mock"
        });
    }
}
