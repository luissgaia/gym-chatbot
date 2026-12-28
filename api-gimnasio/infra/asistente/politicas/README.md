# Políticas IAM

| Archivo | Identidad | Uso |
|---|---|---|
| `usuario-sandbox-admin.json` | Usuario IAM `sandbox` | Administra todo Amazon (IAM, RDS/pgvector, Bedrock, SSM, Secrets Manager, Lambda, API Gateway, S3, CloudFront, VPC, CloudWatch) para montar y operar el entorno de práctica. Equivale a `AdministratorAccess`. |
| `usuario-servicios.json` | Operador de servicios | Alternativa acotada si no se quiere administrador total: SSM del asistente, Bedrock, secretos `gimnasio/*`, RDS e infraestructura de despliegue. |
| `lambda-ssm.json` | Rol de ejecución de Lambda | Lectura de `/gimnasio/asistente/<ambiente>/*`. Ya va incluida en `Gimnasio.API/serverless.template`. |
| `lambda-bedrock.json` | Rol de ejecución de Lambda | Invocación de Nova y Titan Embeddings v2. Ya va incluida en la plantilla. |
| `lambda-secrets.json` | Rol de ejecución de Lambda | `GetSecretValue` sobre `gimnasio/<ambiente>/app`. Ya va incluida en la plantilla. |

## Usuario `sandbox` (administrador de la cuenta de práctica)

La guía pide dejar el usuario IAM `sandbox` como administrador de Amazon (incluido pgvector). Se crea con
`../crear-usuario-sandbox.sh` o a mano:

```bash
aws iam create-user --user-name sandbox --profile <perfil-admin>
aws iam attach-user-policy --user-name sandbox \
  --policy-arn arn:aws:iam::aws:policy/AdministratorAccess --profile <perfil-admin>
# Opcional: política inline equivalente documentada en el repositorio
aws iam put-user-policy --user-name sandbox --policy-name GimnasioSandboxAdmin \
  --policy-document file://infra/asistente/politicas/usuario-sandbox-admin.json \
  --profile <perfil-admin>
aws iam create-access-key --user-name sandbox --profile <perfil-admin>
aws configure --profile gimnasio-dev
```

- No uses `sandbox` en producción ni en cuentas compartidas: es un administrador total.
- Las claves de acceso se capturan una sola vez; no se guardan en el repositorio.
- Si la cuenta ya tiene un usuario administrador, basta configurar un perfil local con sus credenciales y
  usar `--profile gimnasio-dev` apuntando a ese usuario.
