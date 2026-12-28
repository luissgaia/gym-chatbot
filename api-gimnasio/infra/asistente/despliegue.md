# Despliegue en Amazon de Punta a Punta

Guía para dejar funcionando `api-gimnasio` en AWS desde una cuenta de práctica/sandbox. Todos los recursos de
infraestructura viven o se documentan dentro de `api-gimnasio` (este archivo, `serverless.template` y
`documentos-rds.template.yaml`).

Región recomendada: `us-east-1`.

## 0. Resumen de recursos que deben existir en Amazon

| Recurso | Nombre sugerido | Para qué |
|---|---|---|
| Usuario IAM | `sandbox` | Administrar todo lo necesario: IAM, VPC, RDS/pgvector, Bedrock, SSM, Secrets Manager, Lambda, API Gateway, S3, CloudFront, CloudWatch. |
| Parámetros SSM | `/gimnasio/asistente/dev/alcance-lectura`, `/capacidades/funciones`, `/capacidades/asistente`, `/habilitado` | Configuración y kill switch del asistente sin redeploy. |
| Secreto Secrets Manager | `gimnasio/dev/app` | JSON plano con `DB_CONNECTION_STRING` (SQL Server de la bitácora) y `ASISTENTE_DOCUMENTOS_CONEXION` (PostgreSQL pgvector). |
| Base SQL Server (RDS o existente) | Base `Gimnasio` | Tabla `Bitacora` (script `deploy/sql/01_esquema.sql`). |
| PostgreSQL con pgvector | `Gimnasio-documentos-dev` (RDS PostgreSQL 16+, o Docker en EC2) | Índice documental del RAG: `asistente_documento_chunks` y su tabla `_meta`. |
| Modelo Bedrock | `us.amazon.nova-lite-v1:0` y `amazon.titan-embed-text-v2:0` | Narración opcional (`ASISTENTE_MODO=llm`) y embeddings del RAG. |
| Lambda + API Gateway | `Gimnasio-Api-dev` | `Gimnasio.API` sobre .NET 10 (`serverless.template`). |
| VPC / subredes / security groups | Red con salida a RDS, SSM (`443`) y Bedrock (`443`) | Conectividad de la Lambda. |
| Bucket S3 de artefactos | p. ej. `gimnasio-artefactos-<account>` | Empaquetado `dotnet lambda package-ci` y sitio estático del frontend (opcional). |
| CloudFront + bucket S3 del frontend | p. ej. `gimnasio-web-dev` | Publicar `app-gimnasio` (opcional pero documentado en `app-gimnasio/README.md`). |
| CloudWatch Logs | `/aws/lambda/Gimnasio-Api-dev` | Logs de la API (retención configurable en la plantilla). |

## 1. Usuario IAM `sandbox`

Crea el usuario `sandbox` con `AdministratorAccess` para administrar toda la cuenta de práctica (incluido
pgvector y RDS):

```bash
cd api-gimnasio
AWS_ADMIN_PROFILE=<perfil-admin> ./infra/asistente/crear-usuario-sandbox.sh
aws iam create-access-key --user-name sandbox --profile <perfil-admin>
aws configure --profile gimnasio-dev   # region us-east-1
aws sts get-caller-identity --profile gimnasio-dev
```

La política inline equivalente queda en `infra/asistente/politicas/usuario-sandbox-admin.json`. Si la cuenta
ya tiene un administrador, puedes usar ese perfil con el nombre local `gimnasio-dev`. No uses este usuario
para producción compartida.

## 2. Configuración del asistente en SSM

```bash
cd api-gimnasio
AWS_SSM_PROFILE=gimnasio-dev AWS_SSM_REGION=us-east-1 \
AWS_SSM_PREFIX=/gimnasio/asistente/dev \
  ./infra/asistente/publicar-ssm.sh --overwrite
```

Publica exactamente cuatro parámetros `String` (tier Standard) en `/gimnasio/asistente/dev`:
`alcance-lectura`, `capacidades/funciones`, `capacidades/asistente` y `habilitado`. La Lambda los lee con
`ASISTENTE_CONFIG_FUENTE=ssm` y `AWS_SSM_PREFIX=/gimnasio/asistente/dev`.

Verifica:

```bash
aws ssm get-parameters-by-path --region us-east-1 --profile gimnasio-dev \
  --path /gimnasio/asistente/dev --recursive --query 'Parameters[].Name' --output text
```

Para apagar el asistente sin redeploy:
`aws ssm put-parameter --name /gimnasio/asistente/dev/habilitado --value false --overwrite ...`

## 3. Red (VPC, subredes, security groups)

Puedes usar la VPC por defecto o crear una red dedicada. Lo importante:

- La Lambda corre en subredes privadas (`SubnetIds`).
- Debe alcanzar por TCP:
  - RDS SQL Server (puerto `1433`) → tabla `Bitacora`.
  - RDS PostgreSQL/pgvector (puerto `5432`) → RAG documental.
  - `ssm.us-east-1.amazonaws.com` y `bedrock-runtime.us-east-1.amazonaws.com` por `443`.
- Opciones de salida: NAT Gateway, o VPC interface endpoints para `ssm`, `ssm-messages` y `bedrock-runtime`.
- Un security group para la Lambda (`SecurityGroupIds`) con salida permitida a los puertos anteriores.

Puedes listar subredes y crear el security group de la Lambda con:

```bash
aws ec2 describe-vpcs --profile gimnasio-dev --region us-east-1 --query 'Vpcs[].VpcId' --output text
aws ec2 describe-subnets --profile gimnasio-dev --region us-east-1 \
  --filters Name=vpc-id,Values=<vpc-id> --query 'Subnets[].[SubnetId,AvailabilityZone]' --output table
```

## 4. Base de datos de bitácora (SQL Server)

Despliega la plantilla `infra/asistente/sqlserver-rds.template.yaml` (crea subnet group, security group,
instancia RDS SQL Server Express y parámetro SSM con el endpoint):

```bash
aws cloudformation deploy \
  --template-file infra/asistente/sqlserver-rds.template.yaml \
  --stack-name Gimnasio-SQL-dev \
  --profile gimnasio-dev --region us-east-1 \
  --parameter-overrides \
    NombreProyecto=gimnasio \
    Entorno=dev \
    VpcId=<vpc-id> \
    SubnetIds=<subnet-a>,<subnet-b> \
    CidrOrigen=<tu-ip-publica>/32 \
    PubliclyAccessible=true \
    UsuarioMaestro=gimnasioadmin \
    ClaveMaestra='<password-fuerte-con-mayusculas-numeros-y-simbolo>'
```

- Para pruebas desde tu equipo: `PubliclyAccessible=true` y `CidrOrigen=<tu-ip>/32`.
- Para producción: `PubliclyAccessible=false` y `CidrOrigen=<cidr-de-la-vpc>`.
- Salidas del stack: `Endpoint`, `Puerto`, `SecurityGroupId` y `CadenaConexionEjemplo`.
- La plantilla **no** crea la base `Gimnasio`; créala con una de estas opciones (la primera también crea la
  tabla `Bitacora` y siembra 39 movimientos de ejemplo):
  ```bash
  # Opción A: arrancando la API local contra el RDS nuevo (EnsureCreated + seed)
  cd api-gimnasio
  DB_PROVIDER=sqlserver DB_SEED=true \
  DB_CONNECTION_STRING='Server=<sql-endpoint>,1433;Database=Gimnasio;User Id=gimnasioadmin;Password=<pass>;TrustServerCertificate=True;Encrypt=True;' \
    dotnet run --project Gimnasio.API

  # Opción B: con sqlcmd (esquema y seed incluidos en deploy/sql/)
  sqlcmd -S <sql-endpoint>,1433 -U gimnasioadmin -P '<pass>' -Q "CREATE DATABASE Gimnasio"
  sqlcmd -S <sql-endpoint>,1433 -U gimnasioadmin -P '<pass>' -d Gimnasio -i deploy/sql/01_esquema.sql
  sqlcmd -S <sql-endpoint>,1433 -U gimnasioadmin -P '<pass>' -d Gimnasio -i deploy/sql/02_seed_bitacora.sql
  ```
- Cadena de conexión para el secreto:
  `Server=<sql-endpoint>,1433;Database=Gimnasio;User Id=gimnasioadmin;Password=<pass>;TrustServerCertificate=True;Encrypt=True;`

## 5. PostgreSQL con pgvector (RAG documental)

Despliega la plantilla `infra/asistente/documentos-rds.template.yaml`:

```bash
aws cloudformation deploy \
  --template-file infra/asistente/documentos-rds.template.yaml \
  --stack-name Gimnasio-Documentos-dev \
  --profile gimnasio-dev --region us-east-1 \
  --parameter-overrides \
    NombreProyecto=gimnasio \
    Entorno=dev \
    VpcId=<vpc-id> \
    SubnetIds=<subnet-a>,<subnet-b> \
    CidrOrigen=<tu-ip-publica>/32 \
    PubliclyAccessible=true \
    UsuarioMaestro=gimnasio \
    ClaveMaestra='<password-fuerte-sin-caracteres-problematicos>' \
    VersionMotor=16.11
```

- Para reindexar desde tu equipo en sandbox: `PubliclyAccessible=true` y `CidrOrigen=<tu-ip>/32`.
- Para producción: `PubliclyAccessible=false` y `CidrOrigen=<cidr-de-la-vpc>`.
- La plantilla crea la instancia PostgreSQL (`gimnasio-documentos-dev`), el DB subnet group, el security group,
  el parámetro SSM `/gimnasio/documentos/dev/endpoint` y los outputs `Endpoint`, `Puerto`, `NombreBaseDatos`.
- La extensión `vector` y las tablas `asistente_documento_chunks` / `_meta` las crea automáticamente
  `Gimnasio.Docs` al reindexar (`CREATE EXTENSION IF NOT EXISTS vector;`).
- Si `VersionMotor=16.11` no está disponible en la región:
  `aws rds describe-db-engine-versions --engine postgres --query 'DBEngineVersions[].EngineVersion'`
  y pasa una versión 16.x/17.x que RDS ofrezca con pgvector.
- Cadena de conexión para el secreto:
  `Host=<pg-endpoint>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=<pass>;SSL Mode=Require;Trust Server Certificate=true`

### 5.1 Recrear las RDS desde cero (si se eliminaron o apagaron definitivamente)

Las instancias RDS de práctica pueden eliminarse para no pagar cómputo/almacenamiento. Para generarlas de nuevo:

```bash
# 1) Recrear las dos instancias (sustituye VPC, subredes, tu IP y contraseñas)
aws cloudformation deploy --template-file infra/asistente/sqlserver-rds.template.yaml \
  --stack-name Gimnasio-SQL-dev --profile gimnasio-dev --region us-east-1 \
  --parameter-overrides NombreProyecto=gimnasio Entorno=dev VpcId=<vpc-id> \
    SubnetIds=<subnet-a>,<subnet-b> CidrOrigen=<tu-ip>/32 PubliclyAccessible=true \
    UsuarioMaestro=gimnasioadmin ClaveMaestra='<password-sql>'

aws cloudformation deploy --template-file infra/asistente/documentos-rds.template.yaml \
  --stack-name Gimnasio-Documentos-dev --profile gimnasio-dev --region us-east-1 \
  --parameter-overrides NombreProyecto=gimnasio Entorno=dev VpcId=<vpc-id> \
    SubnetIds=<subnet-a>,<subnet-b> CidrOrigen=<tu-ip>/32 PubliclyAccessible=true \
    UsuarioMaestro=gimnasio ClaveMaestra='<password-pg>' VersionMotor=16.11

# 2) Leer los endpoints nuevos
aws cloudformation describe-stacks --stack-name Gimnasio-SQL-dev --profile gimnasio-dev --region us-east-1 \
  --query 'Stacks[0].Outputs[?OutputKey==`Endpoint`].OutputValue' --output text
aws cloudformation describe-stacks --stack-name Gimnasio-Documentos-dev --profile gimnasio-dev --region us-east-1 \
  --query 'Stacks[0].Outputs[?OutputKey==`Endpoint`].OutputValue' --output text

# 3) Inicializar SQL Server (crea base Gimnasio, tabla Bitacora y seed)
cd api-gimnasio
DB_PROVIDER=sqlserver DB_SEED=true \
DB_CONNECTION_STRING='Server=<sql-endpoint>,1433;Database=Gimnasio;User Id=gimnasioadmin;Password=<password-sql>;TrustServerCertificate=True;Encrypt=True;' \
  dotnet run --project Gimnasio.API   # esperar a que arranque y Ctrl+C

# 4) Actualizar el secreto gimnasio/dev/app con las dos cadenas nuevas
aws secretsmanager put-secret-value --secret-id gimnasio/dev/app --profile gimnasio-dev --region us-east-1 \
  --secret-string '{"DB_CONNECTION_STRING":"Server=<sql-endpoint>,1433;Database=Gimnasio;User Id=gimnasioadmin;Password=<password-sql>;TrustServerCertificate=True;Encrypt=True;","ASISTENTE_DOCUMENTOS_CONEXION":"Host=<pg-endpoint>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=<password-pg>;SSL Mode=Require;Trust Server Certificate=true"}'

# 5) Reindexar pgvector (mismo proveedor/modelo/dimensión que usa la Lambda)
ASISTENTE_DOCUMENTOS_CONEXION='Host=<pg-endpoint>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=<password-pg>;SSL Mode=Require;Trust Server Certificate=true' \
ASISTENTE_EMBEDDINGS_PROVEEDOR=local ASISTENTE_EMBEDDINGS_DIMENSIONES=1024 \
  ./infra/asistente/reindexar-documentos.sh
```

La Lambda lee el secreto en un arranque en frío; si ya estaba desplegada, fuerza un nuevo arranque
(por ejemplo `aws lambda update-function-configuration --function-name Gimnasio-Api-dev --description "secret-rotated"`).
Si eliminaste también los stacks de RDS con `aws cloudformation delete-stack`, los security groups y subnet
groups creados por las plantillas se eliminan y se vuelven a crear en el siguiente despliegue.

También puedes usar Docker localmente para pruebas (ver `rag.md`).

## 6. Secreto de Secrets Manager

Crea un secreto con nombre `gimnasio/dev/app` y `SecretString` JSON plano:

```bash
aws secretsmanager create-secret --name gimnasio/dev/app \
  --profile gimnasio-dev --region us-east-1 \
  --secret-string '{
    "DB_CONNECTION_STRING": "Server=<sql-host>,1433;Database=Gimnasio;User Id=<user>;Password=<pass>;TrustServerCertificate=True",
    "ASISTENTE_DOCUMENTOS_CONEXION": "Host=<pg-host>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=<pass>;SSL Mode=Require;Trust Server Certificate=true"
  }'
```

`Gimnasio.API/Configuracion/SecretosAws.cs` lee el secreto al arrancar porque la Lambda recibe
`Secretos__Nombres=gimnasio/dev/app`; no hay contraseñas en variables de entorno ni en el repositorio.

## 7. Bedrock

- Modelos usados por defecto: `us.amazon.nova-lite-v1:0` (narración opcional) y
  `amazon.titan-embed-text-v2:0` (embeddings del RAG, 1024 dimensiones). Son modelos first-party;
  no requieren solicitud de acceso especial.
- La política del rol de Lambda ya incluye `bedrock:InvokeModel` para `amazon.nova-*` y
  `amazon.titan-embed-*` (ver `serverless.template`).
- Verifica desde local con `aws bedrock-runtime converse --model-id us.amazon.nova-lite-v1:0 ...`
  o `aws bedrock-runtime invoke-model --model-id amazon.titan-embed-text-v2:0 ...`.
- Si usas `ASISTENTE_MODO=llm` y Bedrock falla, el asistente responde con el relato determinístico.
  Para empezar puedes dejar `ASISTENTE_MODO=deterministico`.

## 8. Reindexar la documentación en pgvector

Con la instancia RDS accesible (sandbox con `PubliclyAccessible=true` y tu IP en `CidrOrigen`):

```bash
cd api-gimnasio
export ASISTENTE_DOCUMENTOS_CONEXION='Host=<pg-host>;Port=5432;Database=gimnasio_documentos;Username=gimnasio;Password=<pass>;SSL Mode=Require;Trust Server Certificate=true'
export ASISTENTE_EMBEDDINGS_PROVEEDOR=bedrock
export ASISTENTE_EMBEDDINGS_MODEL_ID=amazon.titan-embed-text-v2:0
export ASISTENTE_EMBEDDINGS_DIMENSIONES=1024
AWS_PROFILE=gimnasio-dev ./infra/asistente/reindexar-documentos.sh
```

El resultado JSON indica `documentos: 10`, `fragmentos`, `insertadosOActualizados` y `versionIndice`.
Debe ejecutarse con las mismas 1024 dimensiones y el mismo modelo que usa la Lambda.

## 9. Empaquetar y desplegar la API (Lambda + API Gateway)

Requisitos: .NET SDK 10 y `Amazon.Lambda.Tools` (`dotnet tool install -g Amazon.Lambda.Tools`), AWS CLI v2.

```bash
cd api-gimnasio
export AWS_PROFILE=gimnasio-dev
export REGION=us-east-1
export STACK_NAME=Gimnasio-Api-dev
export ENTORNO=dev
export SUBNETS=<subnet-a>,<subnet-b>
export SECURITY_GROUPS=<sg-lambda>
export BUCKET_ARTEFACTOS=gimnasio-artefactos-<account>
export SECRET_NAME=gimnasio/dev/app
export ASISTENTE_MODO=deterministico
export CORS_ORIGINS=https://<tu-cloudfront>.cloudfront.net

aws s3 mb s3://$BUCKET_ARTEFACTOS --region $REGION --profile $AWS_PROFILE
./deploy/deploy.sh
```

El script usa `dotnet lambda package-ci` con `Gimnasio.API/serverless.template` y `aws cloudformation deploy`.
La plantilla crea la función, el rol con permisos a SSM/Bedrock/Secrets/VPC, el API Gateway proxy y el log group.
La salida `ApiUrl` tiene la forma:

```
https://<api-id>.execute-api.us-east-1.amazonaws.com/Prod/api/
```

## 10. Publicar la app Angular (opcional)

`app-gimnasio` puede servirse desde S3 + CloudFront. Ver `app-gimnasio/README.md`; recuerda configurar
`CORS_ORIGINS` en la Lambda con el dominio de CloudFront (o tu dominio) y `apiUrl` de producción `/api/` si
publicas el frontend y la API bajo el mismo dominio, o la URL de API Gateway si son dominios distintos
(ajusta `environment.prod.ts` antes de `npm run build:prod`).

## 11. Verificación

```bash
API=https://<api-id>.execute-api.us-east-1.amazonaws.com/Prod/api

curl -s "$API/salud"
curl -s "$API/asistente/estado"
curl -s "$API/asistente/capacidades"

curl -s -X POST "$API/modulos/pagos/acciones" \
  -H 'Content-Type: application/json' -H 'X-Usuario: sandbox' \
  -d '{"accion":"registrar_pago","entidadId":"PAG-9001","descripcion":"Pago de prueba $500 para socio #104","detalle":{"monto":500}}'

curl -s -X POST "$API/asistente/consulta" -H 'Content-Type: application/json' \
  -d '{"usuario":"sandbox","mensaje":"¿Qué pagos se registraron hoy?"}'

curl -s -X POST "$API/asistente/consulta" -H 'Content-Type: application/json' \
  -d '{"usuario":"sandbox","mensaje":"¿Cómo se hace una sentadilla?"}'
```

Comprueba en la respuesta documental que `meta.recuperacion` sea `semantica` (pgvector funcionando). Si es
`lexica_fallback`, revisa el secreto `ASISTENTE_DOCUMENTOS_CONEXION`, el security group, el endpoint y que el
reindexado se haya ejecutado con la misma dimensión/modelo.

## 12. Diagnóstico rápido

| Síntoma | Causa probable | Acción |
|---|---|---|
| `503` en `/api/asistente/capacidades` | Faltan parámetros SSM o la Lambda no alcanza SSM | Revisa `/gimnasio/asistente/dev/*`, `AWS_SSM_PREFIX` y endpoints/NAT. |
| `503` "configuración no disponible" | JSON SSM incompleto o prefijo incorrecto | Publica los 4 parámetros con `publicar-ssm.sh`. |
| La API responde pero no conecta a SQL | Lambda sin ruta a RDS, secreto mal formado o esquema no aplicado | Revisa `DB_CONNECTION_STRING` en `gimnasio/dev/app`, security groups y `deploy/sql/01_esquema.sql`. |
| `meta.recuperacion=lexica_fallback` | pgvector no configurado/no alcanzable/sin reindexar | Revisa la otra cadena del secreto, puerto 5432 y ejecuta el reindexado. |
| Bedrock `AccessDenied` | Permisos del rol o modelo no disponible | Revisa políticas de la Lambda y prueba con Nova Lite/Titan. |
| `AccessDenied` en `ssm:GetParametersByPath` | Rol sin permisos | Redespliega la plantilla (incluye SSM); si hay permissions boundary, amplíalo. |
