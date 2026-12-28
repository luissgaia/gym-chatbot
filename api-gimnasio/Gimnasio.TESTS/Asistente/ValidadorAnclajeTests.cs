using Gimnasio.SERVICES.Service.Asistente;

namespace Gimnasio.TESTS.Asistente;

public class ValidadorAnclajeTests
{
    [Fact]
    public void Acepta_cifras_presentes_en_la_fuente()
    {
        const string fuente = "{\"total\":12,\"fecha\":\"2026-12-28T10:15:00Z\",\"monto\":850}";
        Assert.True(ValidadorAnclaje.EstaAnclado("Se registraron 12 acciones el 28/12/2026 por $850.", fuente));
    }

    [Fact]
    public void Rechaza_cifras_inventadas()
    {
        const string fuente = "{\"total\":12}";
        Assert.False(ValidadorAnclaje.EstaAnclado("Se registraron 27 acciones.", fuente));
        Assert.Contains("27", ValidadorAnclaje.NoAnclados("Se registraron 27 acciones.", fuente));
    }
}
