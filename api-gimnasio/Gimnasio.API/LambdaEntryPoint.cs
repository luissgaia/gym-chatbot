using Gimnasio.API.Configuracion;

namespace Gimnasio.API;

/// <summary>
/// Entrada de AWS Lambda (API Gateway REST/HTTP proxy). El handler configurado
/// en serverless.template debe ser Gimnasio.API::Gimnasio.API.LambdaEntryPoint::FunctionHandlerAsync.
/// </summary>
public class LambdaEntryPoint : Amazon.Lambda.AspNetCoreServer.APIGatewayProxyFunction
{
    protected override void Init(IWebHostBuilder builder)
    {
        builder
            .ConfigureAppConfiguration((_, configuracion) => configuracion.AddSecretosAws())
            .UseStartup<Startup>();
    }
}
