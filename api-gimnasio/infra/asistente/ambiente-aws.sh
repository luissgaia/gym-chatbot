#!/usr/bin/env bash
# Carga en la shell actual las variables para ejecutar la API, pruebas o Gimnasio.Docs
# contra los recursos AWS de la cuenta cuenta-dev (<ACCOUNT_ID>).
#
# Uso (desde la raíz de api-gimnasio):
#   source infra/asistente/ambiente-aws.sh
#   dotnet run --project Gimnasio.API
#
# No guarda contraseñas en el repositorio: las lee de Secrets Manager (gimnasio/dev/app).
# Usa el perfil configurado en .credentials-asistente (si existe) o AWS_PROFILE (default: gimnasio-dev).

_cred_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
if [[ -f "$_cred_dir/.credentials-asistente" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$_cred_dir/.credentials-asistente"
  set +a
fi

export AWS_PROFILE="${AWS_PROFILE:-gimnasio-dev}"
export AWS_REGION="${AWS_REGION:-us-east-1}"
export AWS_SSM_PROFILE="${AWS_SSM_PROFILE:-$AWS_PROFILE}"
export AWS_SSM_REGION="${AWS_SSM_REGION:-$AWS_REGION}"
export ASISTENTE_CONFIG_FUENTE="${ASISTENTE_CONFIG_FUENTE:-local}"
export AWS_SSM_PREFIX="${AWS_SSM_PREFIX:-/gimnasio/asistente/dev}"
export ASISTENTE_MODO="${ASISTENTE_MODO:-deterministico}"
export ASISTENTE_BEDROCK_REGION="${ASISTENTE_BEDROCK_REGION:-$AWS_REGION}"
export ASISTENTE_BEDROCK_MODEL_ID="${ASISTENTE_BEDROCK_MODEL_ID:-us.amazon.nova-lite-v1:0}"
export ASISTENTE_EMBEDDINGS_PROVEEDOR="${ASISTENTE_EMBEDDINGS_PROVEEDOR:-local}"
export ASISTENTE_EMBEDDINGS_MODEL_ID="${ASISTENTE_EMBEDDINGS_MODEL_ID:-amazon.titan-embed-text-v2:0}"
export ASISTENTE_EMBEDDINGS_DIMENSIONES="${ASISTENTE_EMBEDDINGS_DIMENSIONES:-1024}"
export ASISTENTE_DOCUMENTOS_TABLA="${ASISTENTE_DOCUMENTOS_TABLA:-asistente_documento_chunks}"
export ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA="${ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA:-0.95}"

SECRET_NAME="${SECRET_NAME:-gimnasio/dev/app}"
_secreto="$SECRET_NAME"
_secreto_json="$(aws secretsmanager get-secret-value --profile "$AWS_PROFILE" --region "$AWS_REGION" \
  --secret-id "$_secreto" --query SecretString --output text)"
if [[ -z "$_secreto_json" || "$_secreto_json" == "None" ]]; then
  echo "ERROR: no se pudo leer el secreto $_secreto en la cuenta $AWS_PROFILE." >&2
  return 1 2>/dev/null || exit 1
fi

eval "$(SECRET_JSON="$_secreto_json" python3 - <<'PY'
import json, os, shlex
data = json.loads(os.environ["SECRET_JSON"])
for key in ("DB_CONNECTION_STRING", "ASISTENTE_DOCUMENTOS_CONEXION"):
    if data.get(key):
        print(f"export {key}={shlex.quote(data[key])}")
PY
)"

export DB_PROVIDER="sqlserver"
export DB_SEED="${DB_SEED:-false}"

unset _secreto _secreto_json
echo "Ambiente AWS cargado: perfil=$AWS_PROFILE, región=$AWS_REGION, DB_PROVIDER=$DB_PROVIDER, secreto=$SECRET_NAME"
