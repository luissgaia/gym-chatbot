#!/usr/bin/env bash
# Publica la configuración del asistente en SSM Parameter Store.
#
# Uso:
#   ./publicar-ssm.sh              # falla si algún parámetro ya existe
#   ./publicar-ssm.sh --overwrite  # reemplaza los existentes
#
# Variables:
#   AWS_SSM_PROFILE  perfil local (default: gimnasio-dev)
#   AWS_SSM_REGION   región (default: us-east-1)
#   AWS_SSM_PREFIX   prefijo SSM (default: /gimnasio/asistente/dev)
set -euo pipefail

AQUI="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
if [[ -f "$AQUI/.credentials-asistente" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$AQUI/.credentials-asistente"
  set +a
fi
PERFIL="${AWS_SSM_PROFILE:-gimnasio-dev}"
REGION="${AWS_SSM_REGION:-us-east-1}"
PREFIJO="${AWS_SSM_PREFIX:-/gimnasio/asistente/dev}"
OVERWRITE=()

for arg in "$@"; do
  case "$arg" in
    --overwrite) OVERWRITE=(--overwrite) ;;
    -h|--help) sed -n '2,12p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "Argumento no reconocido: $arg" >&2; exit 2 ;;
  esac
done

command -v aws >/dev/null || { echo "ERROR: falta aws CLI." >&2; exit 1; }
command -v python3 >/dev/null || { echo "ERROR: falta python3." >&2; exit 1; }

minificar() {
  python3 -c '
import json, sys
with open(sys.argv[1], encoding="utf-8") as f:
    print(json.dumps(json.load(f), ensure_ascii=False, separators=(",", ":")))
' "$1"
}

publicar() {
  local nombre="$1" archivo="$2" modo="${3:-json}" valor bytes
  [[ -f "$archivo" ]] || { echo "ERROR: no existe $archivo" >&2; return 1; }
  if [[ "$modo" == "texto" ]]; then
    valor="$(tr -d '\r\n' < "$archivo")"
  else
    valor="$(minificar "$archivo")"
  fi
  [[ -n "$valor" ]] || { echo "ERROR: $archivo está vacío." >&2; return 1; }
  bytes="$(printf '%s' "$valor" | wc -c)"
  if (( bytes > 4096 )); then
    echo "ERROR: $nombre mide $bytes bytes; el tier Standard admite 4096." >&2
    return 1
  fi
  aws ssm put-parameter \
    --profile "$PERFIL" --region "$REGION" --no-cli-pager \
    --name "$PREFIJO/$nombre" --type String --tier Standard \
    --value "$valor" "${OVERWRITE[@]}"
  echo "OK  $PREFIJO/$nombre ($bytes bytes)"
}

echo "Perfil: $PERFIL | Región: $REGION | Prefijo: $PREFIJO"
publicar alcance-lectura "$AQUI/alcance-lectura.json"
publicar capacidades/funciones "$AQUI/capacidades/funciones.json"
publicar capacidades/asistente "$AQUI/capacidades/asistente.json"
publicar habilitado "$AQUI/habilitado" texto
echo "Listo. Verifica con:"
echo "  AWS_PROFILE=$PERFIL aws ssm get-parameters-by-path --region $REGION --path $PREFIJO --recursive --query 'Parameters[].Name'"
