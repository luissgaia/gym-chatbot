namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Ejemplos de consulta que ofrece el chat.</summary>
public sealed class SugerenciasAsistenteService
{
    private static readonly string[] Generales =
    {
        "¿Qué pasó hoy en el gimnasio?",
        "¿Qué hizo ana esta semana?",
        "¿Cuántos pagos se registraron?",
        "¿Cuántas altas de socios hay en los últimos 7 días?",
        "¿Cómo se hace una sentadilla?",
        "¿Para qué sirve el press de banca?",
        "Dame una dieta de 1500 calorías",
        "¿Qué incluye el menú semanal?",
        "¿Dónde registro un pago?",
        "¿Dónde veo la bitácora?"
    };

    public List<string> Obtener(string? modulo = null, string? usuario = null)
    {
        var lista = new List<string>();
        if (!string.IsNullOrWhiteSpace(modulo) && modulo != "bitacora")
        {
            lista.Add($"¿Qué acciones hay en {modulo} hoy?");
        }
        if (!string.IsNullOrWhiteSpace(usuario))
        {
            lista.Add($"¿Qué hizo {usuario} esta semana?");
        }
        lista.AddRange(Generales);
        return lista.Distinct().Take(6).ToList();
    }
}
