namespace Gimnasio.CORE.Lib.Asistente;

public sealed class AsistenteException : Exception
{
    public int StatusCode { get; }
    public object? Payload { get; }

    public AsistenteException(int statusCode, string message, object? payload = null) : base(message)
    {
        StatusCode = statusCode;
        Payload = payload;
    }
}
