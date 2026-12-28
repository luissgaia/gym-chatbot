#!/usr/bin/env bash
# Enciende las instancias RDS configuradas (deploy/.env: AWS_PROFILE, REGION, RDS_INSTANCES).
# La API (Lambda/API Gateway) ya está lista; solo necesita las bases disponibles.
# Uso: ./deploy/encender-aws.sh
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
INSTANCIAS="${RDS_INSTANCES:-}"

[[ -n "$INSTANCIAS" ]] || { echo "ERROR: define RDS_INSTANCES en deploy/.env (IDs separados por espacio)." >&2; exit 1; }

for id in $INSTANCIAS; do
  estado="$(aws rds describe-db-instances --profile "$PERFIL" --region "$REGION" \
    --db-instance-identifier "$id" --query 'DBInstances[0].DBInstanceStatus' --output text)"
  if [[ "$estado" == "stopped" ]]; then
    echo "Encendiendo $id..."
    aws rds start-db-instance --profile "$PERFIL" --region "$REGION" \
      --db-instance-identifier "$id" --query 'DBInstance.[DBInstanceIdentifier,DBInstanceStatus]' --output text
  else
    echo "$id está en estado: $estado"
  fi
done

for id in $INSTANCIAS; do
  echo "Esperando a que $id esté available..."
  aws rds wait db-instance-available --profile "$PERFIL" --region "$REGION" --db-instance-identifier "$id"
  echo "$id available"
done
echo "Listo. La API y el sitio S3 ya pueden usar las bases."
