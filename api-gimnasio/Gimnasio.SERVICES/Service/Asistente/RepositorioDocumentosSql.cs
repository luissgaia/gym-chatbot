using System.Globalization;
using System.Text.RegularExpressions;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>DDL y SQL del índice documental en pgvector. El nombre de tabla se valida.</summary>
public static class RepositorioDocumentosSql
{
    public const string TablaPorDefecto = "asistente_documento_chunks";
    private static readonly Regex NombreTablaValido = new(@"^[a-z_][a-z0-9_]*$", RegexOptions.Compiled);

    public static string ValidarTabla(string? tabla)
    {
        var nombre = string.IsNullOrWhiteSpace(tabla) ? TablaPorDefecto : tabla.Trim().ToLowerInvariant();
        if (!NombreTablaValido.IsMatch(nombre))
        {
            throw new InvalidOperationException($"Nombre de tabla documental inválido: {tabla}");
        }
        return nombre;
    }

    public static string TablaMeta(string tabla) => $"{tabla}_meta";

    public static IReadOnlyList<string> DdlEsquema(string tabla, int dimensiones)
    {
        tabla = ValidarTabla(tabla);
        if (dimensiones < 8 || dimensiones > 4096)
        {
            throw new ArgumentOutOfRangeException(nameof(dimensiones));
        }
        var meta = TablaMeta(tabla);
        var indiceVector = dimensiones <= 2000
            ? $"CREATE INDEX IF NOT EXISTS idx_{tabla}_embedding ON {tabla} USING hnsw (embedding vector_cosine_ops);"
            : $"CREATE INDEX IF NOT EXISTS idx_{tabla}_embedding ON {tabla} USING ivfflat (embedding vector_cosine_ops) WITH (lists = 100);";
        return new[]
        {
            "CREATE EXTENSION IF NOT EXISTS vector;",
            $@"CREATE TABLE IF NOT EXISTS {tabla} (
                documento_id text NOT NULL,
                documento text NOT NULL,
                documento_version text NOT NULL,
                chunk_id text NOT NULL,
                seccion text NOT NULL,
                pagina integer NULL,
                modulos text[] NOT NULL DEFAULT '{{}}',
                roles_permitidos text[] NOT NULL,
                t_code text NULL,
                fuente text NOT NULL,
                vigente_desde date NULL,
                requiere_advertencia_vigencia boolean NOT NULL DEFAULT FALSE,
                contenido text NOT NULL,
                hash_contenido text NOT NULL,
                embedding vector({dimensiones}) NOT NULL,
                vigente boolean NOT NULL DEFAULT TRUE,
                actualizado_en timestamptz NOT NULL DEFAULT now(),
                PRIMARY KEY (documento_id, chunk_id)
            );",
            indiceVector,
            $"CREATE INDEX IF NOT EXISTS idx_{tabla}_roles ON {tabla} USING gin (roles_permitidos);",
            $"CREATE INDEX IF NOT EXISTS idx_{tabla}_modulos ON {tabla} USING gin (modulos);",
            $"CREATE INDEX IF NOT EXISTS idx_{tabla}_documento ON {tabla} (documento_id) WHERE vigente;",
            $@"CREATE TABLE IF NOT EXISTS {meta} (
                clave text PRIMARY KEY,
                valor text NOT NULL,
                actualizado_en timestamptz NOT NULL DEFAULT now()
            );"
        };
    }

    /// <summary>Búsqueda semántica con prefiltro obligatorio antes de ordenar por distancia.</summary>
    public static string SqlBusqueda(string tabla)
    {
        tabla = ValidarTabla(tabla);
        var meta = TablaMeta(tabla);
        return $@"
            SELECT documento_id, documento, documento_version, seccion, pagina,
                   contenido, fuente, t_code, vigente_desde,
                   requiere_advertencia_vigencia,
                   embedding <=> @embedding::vector AS distancia,
                   (SELECT valor FROM {meta} WHERE clave = 'version_indice') AS version_indice
            FROM {tabla}
            WHERE vigente = TRUE
              AND (roles_permitidos @> ARRAY['*']::text[] OR roles_permitidos && @roles::text[])
              AND (@modulo::text IS NULL OR cardinality(modulos) = 0 OR @modulo = ANY(modulos))
              AND (@documento_id::text IS NULL OR documento_id = @documento_id)
              AND (embedding <=> @embedding::vector) <= @distancia_maxima
            ORDER BY embedding <=> @embedding::vector ASC
            LIMIT @top_k;";
    }

    public static string SqlUpsert(string tabla)
    {
        tabla = ValidarTabla(tabla);
        return $@"
            INSERT INTO {tabla} (
                documento_id, documento, documento_version, chunk_id, seccion, pagina,
                modulos, roles_permitidos, t_code, fuente, vigente_desde,
                requiere_advertencia_vigencia, contenido, hash_contenido, embedding,
                vigente, actualizado_en
            ) VALUES (
                @documento_id, @documento, @documento_version, @chunk_id, @seccion, @pagina,
                @modulos, @roles_permitidos, @t_code, @fuente, @vigente_desde,
                @requiere_advertencia, @contenido, @hash_contenido, @embedding::vector,
                TRUE, now()
            )
            ON CONFLICT (documento_id, chunk_id) DO UPDATE SET
                documento = EXCLUDED.documento,
                documento_version = EXCLUDED.documento_version,
                seccion = EXCLUDED.seccion,
                pagina = EXCLUDED.pagina,
                modulos = EXCLUDED.modulos,
                roles_permitidos = EXCLUDED.roles_permitidos,
                t_code = EXCLUDED.t_code,
                fuente = EXCLUDED.fuente,
                vigente_desde = EXCLUDED.vigente_desde,
                requiere_advertencia_vigencia = EXCLUDED.requiere_advertencia_vigencia,
                contenido = EXCLUDED.contenido,
                hash_contenido = EXCLUDED.hash_contenido,
                embedding = EXCLUDED.embedding,
                vigente = TRUE,
                actualizado_en = now();";
    }

    public static string SqlUpsertMeta(string tabla) =>
        $@"INSERT INTO {TablaMeta(ValidarTabla(tabla))} (clave, valor, actualizado_en)
           VALUES (@clave, @valor, now())
           ON CONFLICT (clave) DO UPDATE SET
               valor = EXCLUDED.valor,
               actualizado_en = now();";

    public static string SqlActualizarMetadatos(string tabla)
    {
        tabla = ValidarTabla(tabla);
        return $@"
            UPDATE {tabla} SET
                documento = @documento,
                documento_version = @documento_version,
                seccion = @seccion,
                pagina = @pagina,
                modulos = @modulos,
                roles_permitidos = @roles_permitidos,
                t_code = @t_code,
                fuente = @fuente,
                vigente_desde = @vigente_desde,
                requiere_advertencia_vigencia = @requiere_advertencia,
                vigente = TRUE,
                actualizado_en = now()
            WHERE documento_id = @documento_id AND chunk_id = @chunk_id;";
    }

    public static string FormatearVector(IReadOnlyList<float> valores) =>
        "[" + string.Join(",", valores.Select(v => v.ToString("R", CultureInfo.InvariantCulture))) + "]";
}
