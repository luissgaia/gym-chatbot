using System.Reflection;
using System.Threading.RateLimiting;
using Amazon.BedrockRuntime;
using Amazon.SimpleSystemsManagement;
using Gimnasio.API.Configuracion;
using Gimnasio.CORE.Interfaces;
using Gimnasio.INFRASTRUCTURE.Context;
using Gimnasio.INFRASTRUCTURE.Repository;
using Gimnasio.SERVICES.Service;
using Gimnasio.SERVICES.Service.Asistente;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.OpenApi;

namespace Gimnasio.API;

public class Startup
{
    private const string Cors = "Cors";

    public Startup(IConfiguration configuration, IWebHostEnvironment environment)
    {
        Configuration = configuration;
        HostEnvironment = environment;
    }

    public IConfiguration Configuration { get; }
    private IWebHostEnvironment HostEnvironment { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Gimnasio API — Bitácora y Asistente",
                Version = "v1",
                Description = "API delgada de administración de gimnasio: acciones de módulos que registran bitácora, consulta de bitácora y asistente determinístico/documental (RAG con pgvector + Bedrock)."
            });
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        var origenes = Environment.GetEnvironmentVariable("CORS_ORIGINS");
        if (string.IsNullOrWhiteSpace(origenes))
        {
            origenes = Configuration["CorsOrigins"];
        }
        services.AddCors(options =>
        {
            options.AddPolicy(Cors, builder =>
            {
                if (string.IsNullOrWhiteSpace(origenes))
                {
                    builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
                }
                else
                {
                    builder.WithOrigins(origenes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        .AllowAnyHeader().AllowAnyMethod();
                }
            });
        });

        var cadena = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
            ?? Configuration["DB_CONNECTION_STRING"]
            ?? Configuration.GetConnectionString("Gimnasio");
        var proveedor = (Configuration["DB_PROVIDER"] ?? (string.IsNullOrWhiteSpace(cadena) ? "inmemory" : "sqlserver"))
            .Trim().ToLowerInvariant();
        if (proveedor == "sqlserver")
        {
            services.AddDbContext<GimnasioContext>(options =>
                options.UseSqlServer(cadena ?? throw new InvalidOperationException(
                    "DB_PROVIDER=sqlserver requiere DB_CONNECTION_STRING o ConnectionStrings:Gimnasio.")));
        }
        else
        {
            services.AddDbContext<GimnasioContext>(options =>
                options.UseInMemoryDatabase("GimnasioLocal"));
        }
        services.AddScoped<IBitacoraRepository, BitacoraRepository>();
        services.AddTransient<BitacoraService>();

        // Asistente: configuración, kill switch, AWS y herramientas.
        services.AddMemoryCache();
        services.AddSingleton<IAmazonSimpleSystemsManagement>(_ => SsmClientFactory.Crear(Configuration));
        services.AddSingleton<IAmazonBedrockRuntime>(_ => BedrockClientFactory.Crear(Configuration));
        services.AddTransient<ConfiguracionAsistenteService>();
        services.AddTransient<IConfiguracionAsistente>(sp => sp.GetRequiredService<ConfiguracionAsistenteService>());
        services.AddSingleton<IKillSwitch, KillSwitchService>();

        services.AddTransient<BitacoraTool>();
        services.AddTransient<DocumentacionTool>();
        services.AddTransient<NavegacionTool>();
        services.AddTransient<SugerenciasAsistenteService>();
        services.AddSingleton<IEmbeddingsDocumentales>(sp =>
        {
            var proveedorEmbeddings = (Configuration["ASISTENTE_EMBEDDINGS_PROVEEDOR"] ?? "bedrock")
                .Trim().ToLowerInvariant();
            var dimensiones = Configuration.GetValue("ASISTENTE_EMBEDDINGS_DIMENSIONES", 1024);
            if (proveedorEmbeddings == "local")
            {
                return new EmbeddingsLocales(dimensiones);
            }
            return ActivatorUtilities.CreateInstance<BedrockEmbeddings>(sp);
        });
        services.AddSingleton<IRecuperacionDocumental>(sp =>
        {
            if (string.IsNullOrWhiteSpace(Configuration["ASISTENTE_DOCUMENTOS_CONEXION"]))
            {
                return new RecuperacionDocumentalDeshabilitada();
            }
            return ActivatorUtilities.CreateInstance<RecuperacionService>(sp);
        });
        services.AddSingleton<INarradorAsistente>(sp =>
        {
            var modo = (Configuration["ASISTENTE_MODO"] ?? "deterministico").Trim().ToLowerInvariant();
            if (modo == "llm")
            {
                return ActivatorUtilities.CreateInstance<BedrockNarrador>(sp);
            }
            if (modo == "mock" && (HostEnvironment.IsDevelopment() || HostEnvironment.IsEnvironment("Testing")))
            {
                return new NarradorMock();
            }
            return new NarradorDeterministico();
        });
        services.AddTransient<AsistenteService>();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("asistente", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Request.Headers["X-Usuario"].FirstOrDefault()
                        ?? httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "anon",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = Configuration.GetValue("ASISTENTE_RATE_LIMIT_PERMIT", 20),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        using (var scope = app.ApplicationServices.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GimnasioContext>();
            var proveedor = (Configuration["DB_PROVIDER"] ?? (db.Database.IsInMemory() ? "inmemory" : "sqlserver"))
                .Trim().ToLowerInvariant();
            db.Database.EnsureCreated();
            if (proveedor == "inmemory"
                || string.Equals(Configuration["DB_SEED"], "true", StringComparison.OrdinalIgnoreCase))
            {
                BitacoraSeed.SembrarSiVaciaAsync(db).GetAwaiter().GetResult();
            }
        }

        if (env.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        app.UseCors(Cors);
        app.UseRateLimiter();
        app.UseRouting();
        app.UseEndpoints(endpoints => endpoints.MapControllers());
    }
}
