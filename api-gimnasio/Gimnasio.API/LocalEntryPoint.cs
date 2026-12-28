namespace Gimnasio.API;

public class LocalEntryPoint
{
    public static void Main(string[] args)
    {
        CargarCredencialesAsistenteLocales();
        CreateHostBuilder(args).Build().Run();
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>());

    /// <summary>
    /// Solo desarrollo local: carga infra/asistente/.credentials-asistente si existe.
    /// En Lambda es no-op: las variables llegan del stack.
    /// </summary>
    private static void CargarCredencialesAsistenteLocales()
    {
        var candidatos = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "infra", "asistente", ".credentials-asistente"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "infra", "asistente", ".credentials-asistente"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "infra", "asistente", ".credentials-asistente")
        };
        var ruta = candidatos.FirstOrDefault(File.Exists);
        if (ruta is null)
        {
            return;
        }
        foreach (var linea in File.ReadAllLines(ruta))
        {
            var recortada = linea.Trim();
            if (recortada.Length == 0 || recortada.StartsWith('#'))
            {
                continue;
            }
            var partes = recortada.Split('=', 2);
            if (partes.Length != 2)
            {
                continue;
            }
            var clave = partes[0].Trim();
            var valor = partes[1].Trim();
            if (!string.IsNullOrEmpty(clave) && Environment.GetEnvironmentVariable(clave) is null)
            {
                Environment.SetEnvironmentVariable(clave, valor);
            }
        }
    }
}
