using Amazon;
using Amazon.BedrockRuntime;
using Amazon.SimpleSystemsManagement;
using Microsoft.Extensions.Configuration;

namespace Gimnasio.API.Configuracion;

public static class SsmClientFactory
{
    public static IAmazonSimpleSystemsManagement Crear(IConfiguration config)
    {
        var region = RegionEndpoint.GetBySystemName(
            config["AWS_SSM_REGION"] ?? config["AWS_REGION"] ?? "us-east-1");
        var clientConfig = new AmazonSimpleSystemsManagementConfig { RegionEndpoint = region };
        var endpoint = config["AWS_SSM_ENDPOINT"];
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            clientConfig.ServiceURL = endpoint;
        }
        var credenciales = CredencialesBot.Crear(config);
        return credenciales is null
            ? new AmazonSimpleSystemsManagementClient(clientConfig)
            : new AmazonSimpleSystemsManagementClient(credenciales, clientConfig);
    }
}

public static class BedrockClientFactory
{
    public static IAmazonBedrockRuntime Crear(IConfiguration config)
    {
        var region = RegionEndpoint.GetBySystemName(
            config["ASISTENTE_BEDROCK_REGION"] ?? config["AWS_REGION"] ?? "us-east-1");
        var clientConfig = new AmazonBedrockRuntimeConfig { RegionEndpoint = region };
        var credenciales = CredencialesBot.Crear(config);
        return credenciales is null
            ? new AmazonBedrockRuntimeClient(clientConfig)
            : new AmazonBedrockRuntimeClient(credenciales, clientConfig);
    }
}
