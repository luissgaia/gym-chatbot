#!/usr/bin/env bash
# Despliegue de la API Pulso Gym (Lambda .NET 10 + API Gateway) con Amazon.Lambda.Tools.
#
# Requisitos:
#   - AWS CLI v2, .NET SDK 10, Amazon.Lambda.Tools (dotnet tool install -g Amazon.Lambda.Tools)
#   - Perfil IAM con privilegios de despliegue; por defecto el usuario sandbox con AdministratorAccess.
#   - Secreto en Secrets Manager y parámetros SSM ya creados (ver infra/asistente/despliegue.md).
#
# Variables:
#   AWS_PROFILE           perfil de AWS CLI (default: gimnasio-dev)
#   REGION                región (default: us-east-1)
#   STACK_NAME            stack CloudFormation (default: Gimnasio-Api-dev)
#   ENTORNO               sufijo SSM /gimnasio/asistente/<ENTORNO> (default: dev)
#   USAR_VPC              true|false (default: true; false para sandbox sin VPC)
#   SUBNETS               subredes separadas por coma (obligatorio si USAR_VPC=true)
#   SECURITY_GROUPS       security groups separados por coma (obligatorio si USAR_VPC=true)
#   BUCKET_ARTEFACTOS     bucket S3 para el paquete Lambda (obligatorio)
#   SECRET_NAME           secreto Secrets Manager (default: gimnasio/dev/app)
#   ASISTENTE_MODO        deterministico | llm (default: deterministico)
#   ASISTENTE_EMBEDDINGS_PROVEEDOR  local | bedrock (default: local)
#   CORS_ORIGINS          orígenes permitidos separados por coma (p. ej. https://gym.example.com)
set -Eeuo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
if [[ -f "$RAIZ/deploy/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$RAIZ/deploy/.env"
  set +a
fi
PERFIL="${AWS_PROFILE:-gimnasio-dev}"
REGION="${REGION:-us-east-1}"
STACK_NAME="${STACK_NAME:-Gimnasio-Api-dev}"
ENTORNO="${ENTORNO:-dev}"
SECRET_NAME="${SECRET_NAME:-gimnasio/dev/app}"
ASISTENTE_MODO="${ASISTENTE_MODO:-deterministico}"
ASISTENTE_EMBEDDINGS_PROVEEDOR="${ASISTENTE_EMBEDDINGS_PROVEEDOR:-local}"
ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA="${ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA:-0.95}"
USAR_VPC="${USAR_VPC:-true}"
CORS_ORIGINS="${CORS_ORIGINS:-}"

requeridas="BUCKET_ARTEFACTOS"
if [[ "$USAR_VPC" == "true" ]]; then
  requeridas="$requeridas SUBNETS SECURITY_GROUPS"
fi
for requerida in $requeridas; do
  [[ -n "${!requerida:-}" ]] || { echo "ERROR: falta la variable $requerida" >&2; exit 1; }
done

command -v aws >/dev/null || { echo "ERROR: falta AWS CLI" >&2; exit 1; }
command -v dotnet >/dev/null || { echo "ERROR: falta .NET SDK" >&2; exit 1; }
dotnet lambda --help >/dev/null 2>&1 || { echo "ERROR: falta Amazon.Lambda.Tools (dotnet tool install -g Amazon.Lambda.Tools)" >&2; exit 1; }

aws sts get-caller-identity --profile "$PERFIL" --region "$REGION" >/dev/null

PLANTILLA_EMPAQUETADA="$(mktemp -t gimnasio-api-template.XXXXXX).yaml"
(
  cd "$RAIZ"
  dotnet lambda package-ci \
    --project-location Gimnasio.API \
    --configuration Release \
    --framework net10.0 \
    --region "$REGION" \
    --profile "$PERFIL" \
    --s3-bucket "$BUCKET_ARTEFACTOS" \
    --s3-prefix gimnasio-api \
    --template serverless.template \
    --output-template "$PLANTILLA_EMPAQUETADA"
)

PARAMS=(
  "Entorno=$ENTORNO"
  "UsarVpc=$USAR_VPC"
  "SecretName=$SECRET_NAME"
  "AsistenteModo=$ASISTENTE_MODO"
  "AsistenteEmbeddingsProveedor=$ASISTENTE_EMBEDDINGS_PROVEEDOR"
  "AsistenteDocumentosDistanciaMaxima=$ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA"
  "CorsOrigins=$CORS_ORIGINS"
)
if [[ "$USAR_VPC" == "true" ]]; then
  PARAMS+=("SubnetIds=$SUBNETS" "SecurityGroupIds=$SECURITY_GROUPS")
fi

aws cloudformation deploy \
  --template-file "$PLANTILLA_EMPAQUETADA" \
  --stack-name "$STACK_NAME" \
  --capabilities CAPABILITY_IAM CAPABILITY_AUTO_EXPAND \
  --profile "$PERFIL" --region "$REGION" \
  --no-fail-on-empty-changeset \
  --parameter-overrides "${PARAMS[@]}"

aws cloudformation describe-stacks \
  --stack-name "$STACK_NAME" --profile "$PERFIL" --region "$REGION" \
  --query 'Stacks[0].Outputs' --output table
