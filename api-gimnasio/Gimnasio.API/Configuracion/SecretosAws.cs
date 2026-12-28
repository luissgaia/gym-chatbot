using System.Text;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;

namespace Gimnasio.API.Configuracion;

/// <summary>
/// Carga en la configuración los secretos de AWS Secrets Manager listados en
/// Secretos:Nombres (separados por coma). Cada secreto es un JSON con pares
/// clave/valor como {"DB_CONNECTION_STRING":"...","ASISTENTE_DOCUMENTOS_CONEXION":"..."}.
/// Sin nombres no hace nada (local y pruebas).
/// </summary>
public static class SecretosAws
{
    public const string ClaveNombres = "Secretos:Nombres";

    public static IConfigurationBuilder AddSecretosAws(
        this IConfigurationBuilder configuracion,
        Func<string, string>? leerSecreto = null)
    {
        var nombres = (configuracion.Build()[ClaveNombres] ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (nombres.Length == 0)
        {
            return configuracion;
        }

        AmazonSecretsManagerClient? cliente = null;
        try
        {
            leerSecreto ??= nombre =>
            {
                cliente ??= new AmazonSecretsManagerClient();
                return cliente
                    .GetSecretValueAsync(new GetSecretValueRequest { SecretId = nombre })
                    .GetAwaiter().GetResult().SecretString;
            };
            foreach (var nombre in nombres)
            {
                var valores = new ConfigurationBuilder()
                    .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(leerSecreto(nombre))))
                    .Build()
                    .AsEnumerable();
                configuracion.AddInMemoryCollection(valores);
            }
        }
        finally
        {
            cliente?.Dispose();
        }
        return configuracion;
    }
}
