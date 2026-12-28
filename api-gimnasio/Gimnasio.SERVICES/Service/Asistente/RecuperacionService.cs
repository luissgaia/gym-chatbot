using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib.Asistente;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>Recuperación semántica sobre PostgreSQL + pgvector.</summary>
public sealed class RecuperacionService : IRecuperacionDocumental
{
    private readonly IConfiguration _configuration;
    private readonly IEmbeddingsDocumentales _embeddings;
    private readonly ILogger<RecuperacionService> _logger;

    public RecuperacionService(
        IConfiguration configuration,
        IEmbeddingsDocumentales embeddings,
        ILogger<RecuperacionService> logger)
    {
        _configuration = configuration;
        _embeddings = embeddings;
        _logger = logger;
    }

    public async Task<ResultadoRecuperacionDocumental> BuscarAsync(
        ConsultaRecuperacionDocumental consulta,
        CancellationToken ct = default)
    {
        var conexion = _configuration["ASISTENTE_DOCUMENTOS_CONEXION"];
        if (string.IsNullOrWhiteSpace(conexion))
        {
            return ResultadoRecuperacionDocumental.NoDisponible(
                "La recuperación semántica no está configurada (ASISTENTE_DOCUMENTOS_CONEXION vacío).");
        }
        try
        {
            var segundos = _configuration.GetValue("ASISTENTE_DOCUMENTOS_TIMEOUT_SECONDS", 8);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(segundos, 1, 60)));

            var vector = await _embeddings.GenerarAsync(consulta.Pregunta, timeout.Token);
            var tabla = RepositorioDocumentosSql.ValidarTabla(_configuration["ASISTENTE_DOCUMENTOS_TABLA"]);
            var distanciaMaxima = _configuration.GetValue("ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA", 0.55);
            var topK = Math.Clamp(consulta.TopK, 1, 10);
            var modulo = string.IsNullOrWhiteSpace(consulta.Modulo) ? null : consulta.Modulo.Trim();
            var documentoId = string.IsNullOrWhiteSpace(consulta.DocumentoId) ? null : consulta.DocumentoId.Trim();

            await using var cn = new NpgsqlConnection(conexion);
            await cn.OpenAsync(timeout.Token);
            await using var cmd = new NpgsqlCommand(RepositorioDocumentosSql.SqlBusqueda(tabla), cn);
            cmd.CommandTimeout = Math.Clamp(segundos, 1, 60);
            cmd.Parameters.Add(new NpgsqlParameter("embedding", NpgsqlDbType.Text)
            {
                Value = RepositorioDocumentosSql.FormatearVector(vector)
            });
            cmd.Parameters.Add(new NpgsqlParameter("roles", NpgsqlDbType.Array | NpgsqlDbType.Text)
            {
                Value = consulta.Roles.ToArray()
            });
            cmd.Parameters.Add(new NpgsqlParameter("modulo", NpgsqlDbType.Text)
            {
                Value = (object?)modulo ?? DBNull.Value
            });
            cmd.Parameters.Add(new NpgsqlParameter("documento_id", NpgsqlDbType.Text)
            {
                Value = (object?)documentoId ?? DBNull.Value
            });
            cmd.Parameters.Add(new NpgsqlParameter("distancia_maxima", NpgsqlDbType.Double)
            {
                Value = distanciaMaxima
            });
            cmd.Parameters.Add(new NpgsqlParameter("top_k", NpgsqlDbType.Integer)
            {
                Value = topK
            });

            var resultado = new ResultadoRecuperacionDocumental { Disponible = true };
            await using var reader = await cmd.ExecuteReaderAsync(timeout.Token);
            while (await reader.ReadAsync(timeout.Token))
            {
                if (resultado.VersionIndice is null && !reader.IsDBNull(11))
                {
                    resultado.VersionIndice = reader.GetString(11);
                }
                var extracto = HigieneContenidoDocumental.Sanitizar(reader.GetString(5));
                if (string.IsNullOrWhiteSpace(extracto))
                {
                    continue;
                }
                resultado.Citas.Add(new CitaDocumental
                {
                    DocumentoId = reader.GetString(0),
                    Documento = reader.GetString(1),
                    Version = reader.GetString(2),
                    Seccion = reader.GetString(3),
                    Pagina = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    Extracto = extracto,
                    Fuente = reader.GetString(6)
                });
            }
            _logger.LogInformation(
                "Recuperación documental: citas={Citas} versionIndice={Version} modelo={Modelo}",
                resultado.Citas.Count, resultado.VersionIndice, _embeddings.Modelo);
            return resultado;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("La recuperación semántica excedió el timeout; se usa el fallback léxico.");
            return ResultadoRecuperacionDocumental.NoDisponible("Timeout de recuperación semántica.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falló la recuperación semántica; se usa el fallback léxico.");
            return ResultadoRecuperacionDocumental.NoDisponible(ex.Message);
        }
    }
}

public sealed class RecuperacionDocumentalDeshabilitada : IRecuperacionDocumental
{
    public Task<ResultadoRecuperacionDocumental> BuscarAsync(
        ConsultaRecuperacionDocumental consulta,
        CancellationToken ct = default) =>
        Task.FromResult(ResultadoRecuperacionDocumental.NoDisponible(
            "La recuperación semántica no está configurada."));
}
