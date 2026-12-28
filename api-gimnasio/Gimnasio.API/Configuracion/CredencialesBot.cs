using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Microsoft.Extensions.Configuration;

namespace Gimnasio.API.Configuracion;

/// <summary>
/// Credenciales para SSM y Bedrock. Precedencia:
/// 1) AWS_SSM_ACCESS_KEY + AWS_SSM_SECRET, 2) AWS_SSM_PROFILE,
/// 3) cadena por defecto del SDK (rol de Lambda o perfil del proceso).
/// </summary>
public static class CredencialesBot
{
    public static AWSCredentials? Crear(IConfiguration config)
    {
        var accessKey = config["AWS_SSM_ACCESS_KEY"];
        var secret = config["AWS_SSM_SECRET"];
        var token = config["AWS_SSM_SESSION_TOKEN"];
        if (!string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secret))
        {
            return string.IsNullOrWhiteSpace(token)
                ? new BasicAWSCredentials(accessKey, secret)
                : new SessionAWSCredentials(accessKey, secret, token);
        }
        var perfil = config["AWS_SSM_PROFILE"];
        if (!string.IsNullOrWhiteSpace(perfil))
        {
            var cadena = new CredentialProfileStoreChain();
            if (cadena.TryGetAWSCredentials(perfil, out var dePerfil))
            {
                return dePerfil;
            }
        }
        return null;
    }
}
