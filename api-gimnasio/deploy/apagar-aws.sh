#!/usr/bin/env bash
# Detiene las instancias RDS configuradas para ahorrar costo de cómputo.
# Los datos, SSM, Secrets Manager, S3, API Gateway y Lambda permanecen (estos no cobran cómputo en reposo).
# La configuración local (deploy/.env) define AWS_PROFILE, REGION y RDS_INSTANCES.
# Uso: ./deploy/apagar-aws.sh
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
  if [[ "$estado" == "available" ]]; then
    echo "Deteniendo $id..."
    aws rds stop-db-instance --profile "$PERFIL" --region "$REGION" \
      --db-instance-identifier "$id" --query 'DBInstance.[DBInstanceIdentifier,DBInstanceStatus]' --output text
  else
    echo "$id ya está en estado: $estado"
  fi
done
echo "Listo. AWS reinicia automáticamente una instancia detenida después de 7 días; vuelve a ejecutar este script si la detienes de nuevo."
