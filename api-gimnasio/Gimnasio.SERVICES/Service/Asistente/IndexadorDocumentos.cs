using System.Globalization;
using Gimnasio.CORE.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace Gimnasio.SERVICES.Service.Asistente;

public sealed class ResultadoIndexacion
{
    public string VersionIndice { get; set; } = string.Empty;
    public int Documentos { get; set; }
    public int Fragmentos { get; set; }
    public int InsertadosOActualizados { get; set; }
    public int Reutilizados { get; set; }
    public int Eliminados { get; set; }
    public string ModeloEmbeddings { get; set; } = string.Empty;
    public int Dimensiones { get; set; }
}

/// <summary>Ingesta/reindexado del corpus a pgvector con reutilización de embeddings.</summary>
public sealed class IndexadorDocumentos
{
    private readonly IEmbeddingsDocumentales _embeddings;

    public IndexadorDocumentos(IEmbeddingsDocumentales embeddings)
    {
        _embeddings = embeddings;
    }

    public async Task<ResultadoIndexacion> ReindexarAsync(
        string docsDir,
        string conexion,
        string? tablaConfigurada = null,
        string? soloDocumentoId = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(conexion))
        {
            throw new ArgumentException("Falta la cadena de conexión de pgvector.", nameof(conexion));
        }
        var tabla = RepositorioDocumentosSql.ValidarTabla(tablaConfigurada);
        var corpus = CorpusDocumentalLoader.CargarDirectorio(docsDir);
        var resultado = new ResultadoIndexacion
        {
            ModeloEmbeddings = _embeddings.Modelo,
            Dimensiones = _embeddings.Dimensiones
        };
        var ids = corpus.Documentos
            .Select(d => d.Id)
            .Where(id => string.IsNullOrWhiteSpace(soloDocumentoId)
                || string.Equals(id, soloDocumentoId, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (!string.IsNullOrWhiteSpace(soloDocumentoId)
            && !ids.Any(id => string.Equals(id, soloDocumentoId, StringComparison.OrdinalIgnoreCase)))
        {
            ids.Add(soloDocumentoId);
        }

        await using var cn = new NpgsqlConnection(conexion);
        await cn.OpenAsync(ct);
        await using var tx = await cn.BeginTransactionAsync(ct);
        foreach (var sentencia in RepositorioDocumentosSql.DdlEsquema(tabla, _embeddings.Dimensiones))
        {
            await using var ddl = new NpgsqlCommand(sentencia, cn, tx) { CommandTimeout = 60 };
            await ddl.ExecuteNonQueryAsync(ct);
        }

        foreach (var documentoId in ids)
        {
            var fragmentos = corpus.Fragmentos
                .Where(f => string.Equals(f.DocumentoId, documentoId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            resultado.Documentos++;
            resultado.Fragmentos += fragmentos.Count;

            var existentes = new Dictionary<string, string>(StringComparer.Ordinal);
            await using (var select = new NpgsqlCommand(
                $"SELECT chunk_id, hash_contenido FROM {tabla} WHERE documento_id = @id AND vigente = TRUE",
                cn, tx))
            {
                select.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Text) { Value = documentoId });
                await using var reader = await select.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    existentes[reader.GetString(0)] = reader.GetString(1);
                }
            }

            foreach (var fragmento in fragmentos)
            {
                if (existentes.TryGetValue(fragmento.ChunkId, out var hash)
                    && string.Equals(hash, fragmento.HashContenido, StringComparison.Ordinal))
                {
                    await EjecutarMetadatosAsync(cn, tx, tabla, fragmento, ct);
                    resultado.Reutilizados++;
                    continue;
                }
                var embedding = await _embeddings.GenerarAsync(fragmento.Texto, ct);
                if (embedding.Length != _embeddings.Dimensiones)
                {
                    throw new InvalidOperationException(
                        $"El embedding de {fragmento.ChunkId} tiene dimensión {embedding.Length} y se esperaban {_embeddings.Dimensiones}.");
                }
                await EjecutarUpsertAsync(cn, tx, tabla, fragmento, embedding, ct);
                resultado.InsertadosOActualizados++;
            }

            var chunkIds = fragmentos.Select(f => f.ChunkId).ToArray();
            await using (var delete = new NpgsqlCommand(
                chunkIds.Length == 0
                    ? $"DELETE FROM {tabla} WHERE documento_id = @id"
                    : $"DELETE FROM {tabla} WHERE documento_id = @id AND NOT (chunk_id = ANY(@ids))",
                cn, tx))
            {
                delete.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Text) { Value = documentoId });
                if (chunkIds.Length > 0)
                {
                    delete.Parameters.Add(new NpgsqlParameter("ids", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = chunkIds });
                }
                resultado.Eliminados += Math.Max(0, await delete.ExecuteNonQueryAsync(ct));
            }
        }

        resultado.VersionIndice = $"pg-{_embeddings.Modelo}-{_embeddings.Dimensiones}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        await using (var meta = new NpgsqlCommand(RepositorioDocumentosSql.SqlUpsertMeta(tabla), cn, tx))
        {
            meta.Parameters.Add(new NpgsqlParameter("clave", NpgsqlDbType.Text) { Value = "version_indice" });
            meta.Parameters.Add(new NpgsqlParameter("valor", NpgsqlDbType.Text) { Value = resultado.VersionIndice });
            await meta.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return resultado;
    }

    private static async Task EjecutarUpsertAsync(
        NpgsqlConnection cn, NpgsqlTransaction tx, string tabla,
        FragmentoCorpus fragmento, float[] embedding, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(RepositorioDocumentosSql.SqlUpsert(tabla), cn, tx);
        AgregarParametrosFragmento(cmd, fragmento);
        cmd.Parameters.Add(new NpgsqlParameter("embedding", NpgsqlDbType.Text)
        {
            Value = RepositorioDocumentosSql.FormatearVector(embedding)
        });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task EjecutarMetadatosAsync(
        NpgsqlConnection cn, NpgsqlTransaction tx, string tabla,
        FragmentoCorpus fragmento, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(RepositorioDocumentosSql.SqlActualizarMetadatos(tabla), cn, tx);
        AgregarParametrosFragmento(cmd, fragmento);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void AgregarParametrosFragmento(NpgsqlCommand cmd, FragmentoCorpus fragmento)
    {
        cmd.Parameters.Add(new NpgsqlParameter("documento_id", NpgsqlDbType.Text) { Value = fragmento.DocumentoId });
        cmd.Parameters.Add(new NpgsqlParameter("documento", NpgsqlDbType.Text) { Value = fragmento.Documento });
        cmd.Parameters.Add(new NpgsqlParameter("documento_version", NpgsqlDbType.Text) { Value = fragmento.Version });
        cmd.Parameters.Add(new NpgsqlParameter("chunk_id", NpgsqlDbType.Text) { Value = fragmento.ChunkId });
        cmd.Parameters.Add(new NpgsqlParameter("seccion", NpgsqlDbType.Text) { Value = fragmento.Seccion });
        cmd.Parameters.Add(new NpgsqlParameter("pagina", NpgsqlDbType.Integer)
        {
            Value = fragmento.Pagina.HasValue ? fragmento.Pagina.Value : DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("modulos", NpgsqlDbType.Array | NpgsqlDbType.Text)
        {
            Value = fragmento.Modulos.ToArray()
        });
        cmd.Parameters.Add(new NpgsqlParameter("roles_permitidos", NpgsqlDbType.Array | NpgsqlDbType.Text)
        {
            Value = fragmento.RolesPermitidos.ToArray()
        });
        cmd.Parameters.Add(new NpgsqlParameter("t_code", NpgsqlDbType.Text)
        {
            Value = (object?)fragmento.TCode ?? DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("fuente", NpgsqlDbType.Text) { Value = fragmento.Fuente });
        DateTime? vigenteDesde = null;
        if (!string.IsNullOrWhiteSpace(fragmento.VigenteDesde)
            && DateTime.TryParse(fragmento.VigenteDesde, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
        {
            vigenteDesde = fecha.Date;
        }
        cmd.Parameters.Add(new NpgsqlParameter("vigente_desde", NpgsqlDbType.Date)
        {
            Value = (object?)vigenteDesde ?? DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("requiere_advertencia", NpgsqlDbType.Boolean)
        {
            Value = fragmento.RequiereAdvertenciaVigencia
        });
        cmd.Parameters.Add(new NpgsqlParameter("contenido", NpgsqlDbType.Text) { Value = fragmento.Texto });
        cmd.Parameters.Add(new NpgsqlParameter("hash_contenido", NpgsqlDbType.Text) { Value = fragmento.HashContenido });
    }
}
