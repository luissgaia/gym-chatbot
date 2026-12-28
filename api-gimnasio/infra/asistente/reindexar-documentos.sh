#!/usr/bin/env bash
# Reindexa el corpus documental (docs/biblioteca) en PostgreSQL + pgvector.
#
# Local con docker compose:
#   docker compose -f infra/asistente/docker-compose.documentos.yml up -d
#   ./infra/asistente/reindexar-documentos.sh
#
# Con Bedrock Titan (sandbox/desarrollo) apuntando a RDS u otro PostgreSQL:
#   ASISTENTE_EMBEDDINGS_PROVEEDOR=bedrock \
#   ASISTENTE_DOCUMENTOS_CONEXION='Host=<host>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=...' \
#   AWS_PROFILE=gimnasio-dev \
#   ./infra/asistente/reindexar-documentos.sh
#
# Debe usarse el mismo proveedor/modelo/dimensión al reindexar y en runtime.
set -euo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
if [[ -f "$RAIZ/infra/asistente/.credentials-asistente" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$RAIZ/infra/asistente/.credentials-asistente"
  set +a
fi
CONEXION="${ASISTENTE_DOCUMENTOS_CONEXION:-Host=localhost;Port=5433;Database=gimnasio_documentos;Username=gimnasio;Password=gimnasio_local_2026}"
PROVEEDOR="${ASISTENTE_EMBEDDINGS_PROVEEDOR:-local}"

ARGS=(
  "reindexar"
  "--docs" "$RAIZ/docs"
  "--conexion" "$CONEXION"
  "--embeddings" "$PROVEEDOR"
)

if [[ -n "${ASISTENTE_EMBEDDINGS_MODEL_ID:-}" ]]; then
  ARGS+=("--modelo" "$ASISTENTE_EMBEDDINGS_MODEL_ID")
fi
if [[ -n "${ASISTENTE_EMBEDDINGS_DIMENSIONES:-}" ]]; then
  ARGS+=("--dimensiones" "$ASISTENTE_EMBEDDINGS_DIMENSIONES")
fi
if [[ -n "${AWS_PROFILE:-}" ]]; then
  ARGS+=("--perfil" "$AWS_PROFILE")
fi
if [[ -n "${AWS_REGION:-}" ]]; then
  ARGS+=("--region" "$AWS_REGION")
fi

exec dotnet run --project "$RAIZ/Gimnasio.Docs/Gimnasio.Docs.csproj" -- "${ARGS[@]}" "$@"
