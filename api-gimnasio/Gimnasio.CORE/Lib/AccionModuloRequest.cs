namespace Gimnasio.CORE.Lib;

/// <summary>Payload que envían las pantallas de módulo para registrar una acción en bitácora.</summary>
public sealed class AccionModuloRequest
{
    public string? Usuario { get; set; }
    public string? Accion { get; set; }
    public string? EntidadId { get; set; }
    public string? Descripcion { get; set; }
    public Dictionary<string, object?>? Detalle { get; set; }
}
