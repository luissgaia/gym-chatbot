#!/usr/bin/env bash
# Crea el usuario IAM "sandbox" con AdministratorAccess para administrar todo Amazon
# (incluido RDS/PostgreSQL con pgvector, Bedrock, SSM, Secrets Manager y el stack de la API).
#
# Requisitos: AWS CLI v2 y un perfil administrador con permisos de IAM.
# Uso:
#   AWS_ADMIN_PROFILE=<perfil-admin> ./infra/asistente/crear-usuario-sandbox.sh
# Luego configura el perfil local gimnasio-dev con las credenciales que genere
# `aws iam create-access-key --user-name sandbox`.
set -Eeuo pipefail

USUARIO="${IAM_USER:-sandbox}"
PERFIL_ADMIN="${AWS_ADMIN_PROFILE:-default}"
REGION="${REGION:-us-east-1}"

command -v aws >/dev/null || { echo "ERROR: falta AWS CLI" >&2; exit 1; }

if ! aws iam get-user --user-name "$USUARIO" --profile "$PERFIL_ADMIN" >/dev/null 2>&1; then
  aws iam create-user --user-name "$USUARIO" --profile "$PERFIL_ADMIN" >/dev/null
  echo "Usuario IAM creado: $USUARIO"
else
  echo "El usuario IAM $USUARIO ya existe; se reutiliza."
fi

aws iam attach-user-policy --user-name "$USUARIO" \
  --policy-arn arn:aws:iam::aws:policy/AdministratorAccess --profile "$PERFIL_ADMIN"
echo "Política AdministratorAccess adjuntada a $USUARIO."

AQUI="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
aws iam put-user-policy --user-name "$USUARIO" --policy-name GimnasioSandboxAdmin \
  --policy-document "file://$AQUI/politicas/usuario-sandbox-admin.json" --profile "$PERFIL_ADMIN"
echo "Política inline GimnasioSandboxAdmin adjuntada (documentada en el repo)."

cat <<EOF

Siguientes pasos:
  1. Crea una llave de acceso (se muestra una sola vez):
       aws iam create-access-key --user-name $USUARIO --profile $PERFIL_ADMIN
  2. Configura el perfil local:
       aws configure --profile gimnasio-dev
       (región sugerida: $REGION)
  3. Verifica la identidad:
       aws sts get-caller-identity --profile gimnasio-dev
EOF
