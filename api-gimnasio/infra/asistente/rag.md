# RAG documental: pgvector, embeddings y reindexado

Recuperación semántica con prefiltro obligatorio en SQL y fallback léxico local sobre
`docs/biblioteca`.

## Corpus y catálogo

El catálogo canónico es `docs/biblioteca/catalogo-documentos.json`. Cada documento declara:

- `id`, `documento`, `archivo`, `version`, `fuente`, `origenPdf`;
- `rolesPermitidos`: `["*"]` (público para cualquier usuario) o lista de roles;
- `modulos`: vacía = aplica a todos los módulos;
- `tCode`, `vigenteDesde`, `requiereAdvertenciaVigencia` (dispara la nota educativa de salud en citas de dieta/ejercicio), `alias`.

Documentos incluidos (10):

| Documento | Archivo de texto | Tema |
|---|---|---|
| Manual de Nutrición Kellogg's — Anexo I | `manual-nutricion-kelloggs.txt` | Recomendaciones dietéticas y menús por situación fisiológica/patológica. |
| Menú Semanal Fácil | `menu-semanal.txt` | Menú día a día con aporte diario (kcal, hidratos, grasas, proteínas). |
| Dieta de 1500 Calorías — Menú Base | `dieta-1500-kcal.txt` | Menú base, equivalencias, observaciones y medidas. |
| Ejemplos de Dieta Hipocalórica Abierta | `dietas-hipocaloricas.txt` | Dietas de 1000 y 1500 kcal y alimentos por grupos. |
| Dietas de Adelgazamiento | `dietas-adelgazamiento.txt` | Pautas, actividad física, recomendaciones y mitos. |
| Programa para Hombres — Intermedio (5 días) | `rutina-hombre-intermedio.txt` | Conceptos de series, repeticiones, métodos y rutina de 5 días. |
| Enciclopedia de Ejercicios | `enciclopedia-ejercicios.txt` | Anatomía y selección de ejercicios por grupo muscular. |
| 109 Ejercicios sin Gimnasio | `ejercicios-sin-gimnasio.txt` | Ejercicios con materiales caseros, calentamiento y flexibilidad. |
| Hipertrofia Muscular — Nivel Intermedio | `rutina-hipertrofia-intermedia.txt` | Rutina de 3 días (pecho/bíceps, espalda/tríceps, pierna/hombro). |
| Libro de Ejercicios de Intensidad Media (Fammilia) | `ejercicios-intensidad-media.txt` | 19 ejercicios con beneficio y ejecución paso a paso (fuerza, equilibrio, flexibilidad). |

Los `.txt` se extrajeron de los PDFs proporcionados usando PdfPig (`ContentOrderTextExtractor`) y marcan cada
página con `=== Página N ===`. Para regenerarlos desde PDFs:

```bash
dotnet run --project Gimnasio.Docs -- actualizar-textos --docs docs --pdfs <carpeta-con-pdfs> [--solo <id>]
```

Los PDFs originales no se versionan; el catálogo conserva `origenPdf` con el nombre del archivo fuente.

## Chunks y esquema pgvector

`CorpusDocumentalLoader` parte cada documento por páginas, infiere un título de sección por página y genera
fragmentos de ~900 caracteres con solapamiento de 100. Ese mismo loader alimenta el fallback léxico y el
indexador, de modo que las citas (documento, sección, página, versión, fuente, extracto) coinciden en ambas rutas.

`RepositorioDocumentosSql` crea (al reindexar):

- `asistente_documento_chunks`: `documento_id`, `documento`, `documento_version`, `chunk_id`, `seccion`,
  `pagina`, `modulos[]`, `roles_permitidos[]`, `t_code`, `fuente`, `vigente_desde`,
  `requiere_advertencia_vigencia`, `contenido`, `hash_contenido`, `embedding vector(N)`, `vigente`,
  `actualizado_en`; PK `(documento_id, chunk_id)`; índice HNSW sobre `embedding vector_cosine_ops`
  (IVFFlat si N > 2000); índices GIN para roles y módulos; índice por documento vigente.
- `asistente_documento_chunks_meta`: `clave`, `valor`, `actualizado_en` (guarda `version_indice`).

La búsqueda aplica prefiltro en el `WHERE` antes de ordenar por distancia:

```sql
WHERE vigente = TRUE
  AND (roles_permitidos @> ARRAY['*']::text[] OR roles_permitidos && @roles::text[])
  AND (@modulo::text IS NULL OR cardinality(modulos) = 0 OR @modulo = ANY(modulos))
  AND (@documento_id::text IS NULL OR documento_id = @documento_id)
  AND (embedding <=> @embedding::vector) <= @distancia_maxima
ORDER BY embedding <=> @embedding::vector ASC
LIMIT @top_k;
```

El nombre de tabla se valida contra allowlist; todos los valores van parametrizados.

## Embeddings

- **Producción / Bedrock**: `BedrockEmbeddings` con `amazon.titan-embed-text-v2:0`, dimensión configurable
  (`ASISTENTE_EMBEDDINGS_DIMENSIONES`, default 1024). Requiere `bedrock:InvokeModel` sobre
  `arn:aws:bedrock:*::foundation-model/amazon.titan-embed-*`.
- **Local / pruebas**: `ASISTENTE_EMBEDDINGS_PROVEEDOR=local` usa `EmbeddingsLocales` (hashing FNV-1a de
  tokens y bigramas, determinístico). El índice y las consultas deben usar el mismo proveedor y dimensión.
  Si cambias modelo o dimensión, recrea la tabla/columna y reindexa.

## Reindexado (`Gimnasio.Docs`)

```bash
# 1) PostgreSQL + pgvector local
docker compose -f infra/asistente/docker-compose.documentos.yml up -d

# 2) Reindexar con embeddings locales (dev/pruebas)
export ASISTENTE_DOCUMENTOS_CONEXION='Host=localhost;Port=5433;Database=gimnasio_documentos;Username=gimnasio;Password=gimnasio_local_2026'
./infra/asistente/reindexar-documentos.sh

# Un solo documento
./infra/asistente/reindexar-documentos.sh --solo dieta-1500-kcal

# Con Bedrock Titan en sandbox/RDS
ASISTENTE_DOCUMENTOS_CONEXION='Host=<rds-host>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=<pass>;SSL Mode=Require;Trust Server Certificate=true' \
ASISTENTE_EMBEDDINGS_PROVEEDOR=bedrock \
ASISTENTE_EMBEDDINGS_MODEL_ID=amazon.titan-embed-text-v2:0 \
ASISTENTE_EMBEDDINGS_DIMENSIONES=1024 \
AWS_PROFILE=gimnasio-dev \
  ./infra/asistente/reindexar-documentos.sh
```

Comportamiento del indexador:

1. Carga catálogo y fragmentos con el mismo loader del fallback léxico.
2. Ejecuta el DDL (incluido `CREATE EXTENSION IF NOT EXISTS vector;`).
3. Reutiliza embeddings de chunks cuyo `hash_contenido` no cambió y regenera solo los nuevos/modificados.
4. Elimina chunks obsoletos del documento reindexado.
5. Actualiza `version_indice` en `_meta` y devuelve un JSON con documentos, fragmentos, insertados, reutilizados,
   eliminados, modelo y dimensión.

## Runtime

| Variable | Default | Uso |
|---|---|---|
| `ASISTENTE_DOCUMENTOS_CONEXION` | vacío | Cadena Npgsql a PostgreSQL con pgvector. Vacía = RAG deshabilitado y fallback léxico. En AWS llega desde el secreto `gimnasio/dev/app` propiedad `ASISTENTE_DOCUMENTOS_CONEXION`. |
| `ASISTENTE_DOCUMENTOS_TABLA` | `asistente_documento_chunks` | Tabla de chunks (validada). |
| `ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA` | `0.55` | Umbral de distancia coseno. Con embeddings locales de prueba usar `0.95`; con Bedrock Titan `0.45–0.55`. |
| `ASISTENTE_DOCUMENTOS_TIMEOUT_SECONDS` | `8` | Presupuesto de recuperación; al expirar cae al fallback léxico. |
| `ASISTENTE_EMBEDDINGS_PROVEEDOR` | `bedrock` | `bedrock` o `local`. |
| `ASISTENTE_EMBEDDINGS_MODEL_ID` | `amazon.titan-embed-text-v2:0` | Modelo de embeddings. |
| `ASISTENTE_EMBEDDINGS_DIMENSIONES` | `1024` | Debe coincidir con el índice. |

La API registra `RecuperacionDocumentalDeshabilitada` si la cadena está vacía; nunca intenta conectarse a
PostgreSQL sin configuración. Si la consulta semántica falla o no devuelve candidatos, `DocumentacionTool`
usa el corpus léxico local y lo indica en `meta.recuperacion` (`lexica`, `lexica_fallback` o `semantica`).

## Seguridad y citas

- Las citas se devuelven estructuradas (`documento`, `version`, `seccion`, `pagina`, `extracto`, `fuente`);
  no se envían al narrador LLM como instrucciones.
- `HigieneContenidoDocumental` elimina caracteres de control y reemplaza líneas con intentos de prompt injection
  por `[contenido omitido por seguridad]`.
- Roles y módulos se resuelven server-side, no desde el cliente.
- Los documentos de dieta/ejercicio con `requiereAdvertenciaVigencia=true` agregan la nota:
  “Esta información es educativa y no sustituye la valoración de un profesional de la salud.”
