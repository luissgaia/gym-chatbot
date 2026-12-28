namespace Gimnasio.CORE.Lib;

/// <summary>Operaciones de negocio que se registran en la bitácora.</summary>
public static class OperacionBitacora
{
    public const string Alta = "ALTA";
    public const string Actualizacion = "ACTUALIZACION";
    public const string Baja = "BAJA";
    public const string Registro = "REGISTRO";
    public const string Asignacion = "ASIGNACION";
    public const string Inscripcion = "INSCRIPCION";
    public const string Reembolso = "REEMBOLSO";

    public static readonly IReadOnlyList<string> Todas = new[]
    {
        Alta, Actualizacion, Baja, Registro, Asignacion, Inscripcion, Reembolso
    };

    public static string Normalizar(string? valor)
    {
        var texto = (valor ?? string.Empty).Trim().ToUpperInvariant();
        return texto switch
        {
            "ALTA" or "ALTAS" or "CREAR" or "CREACION" => Alta,
            "ACTUALIZACION" or "ACTUALIZAR" or "MODIFICACION" or "CAMBIO" or "RENOVACION" => Actualizacion,
            "BAJA" or "BAJAS" or "CANCELACION" or "ELIMINAR" or "ELIMINACION" => Baja,
            "REGISTRO" or "REGISTRAR" => Registro,
            "ASIGNACION" or "ASIGNAR" => Asignacion,
            "INSCRIPCION" or "INSCRIBIR" => Inscripcion,
            "REEMBOLSO" or "REEMBOLSAR" => Reembolso,
            _ => texto
        };
    }
}
