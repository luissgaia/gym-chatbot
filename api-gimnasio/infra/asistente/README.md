# Asistente de Pulso Gym — infraestructura y operación

Carpeta con lo necesario para configurar, ejecutar y desplegar el asistente
(`Gimnasio.API`, `Gimnasio.Docs` y PostgreSQL + pgvector + Bedrock).

## Contenido

| Archivo | Uso |
|---|---|
| `despliegue.md` | Guía completa de recursos AWS desde cero, incluido el usuario IAM `sandbox` administrador y pgvector en RDS. |
| `rag.md` | Corpus documental, esquema pgvector, embeddings, reindexado y runtime. |
| `bedrock.md` | Modelos Bedrock, permisos y verificación. |
| `politicas/README.md` | Políticas IAM listas para usar por identidad. |
| `crear-usuario-sandbox.sh` | Crea el usuario IAM `sandbox` con `AdministratorAccess`. |
| `publicar-ssm.sh` | Publica `alcance-lectura`, `capacidades/funciones`, `capacidades/asistente` y `habilitado` en SSM. |
| `reindexar-documentos.sh` | Reindexa `docs/biblioteca` en pgvector (local o RDS). |
| `docker-compose.documentos.yml` | PostgreSQL + pgvector local en el puerto 5433. |
| `documentos-rds.template.yaml` | CloudFormation de RDS PostgreSQL con pgvector (subnet group, SG, SSM endpoint). |
| `alcance-lectura.json`, `capacidades/*.json`, `habilitado` | Configuración local/SSM del asistente. |
| `.credentials-asistente.example` | Plantilla de variables locales (copiar a `.credentials-asistente`, gitignored). |

La plantilla de la API está en `Gimnasio.API/serverless.template` y el empaquetado/despliegue en `deploy/deploy.sh`.

## Cuenta y región

No hay una cuenta fija obligatoria. La guía asume una cuenta de práctica (“sandbox”) en `us-east-1`;
cualquier cuenta con permisos equivalentes sirve. El usuario IAM recomendado es **`sandbox`** con
`AdministratorAccess` (ver `politicas/README.md` y `despliegue.md`).

## Configuración en SSM

`ConfiguracionAsistenteService` y `KillSwitchService` comparten `ASISTENTE_CONFIG_FUENTE`:

- `local` (default): lee `alcance-lectura.json`, `capacidades/funciones.json`, `capacidades/asistente.json` y
  `habilitado` desde esta carpeta.
- `ssm`: lee cuatro parámetros `String` bajo `AWS_SSM_PREFIX` (por defecto `/gimnasio/asistente/dev`):

```text
/gimnasio/asistente/dev/alcance-lectura
/gimnasio/asistente/dev/capacidades/funciones
/gimnasio/asistente/dev/capacidades/asistente
/gimnasio/asistente/dev/habilitado        # "true" o "false" (kill switch)
```

Si falta algún parámetro o el JSON es inválido, los endpoints del asistente responden `503` (fail-closed).
En `local`, `ASISTENTE_HABILITADO=false` apaga el asistente.

Publicación (desde `api-gimnasio`):

```bash
AWS_SSM_PROFILE=gimnasio-dev AWS_SSM_REGION=us-east-1 \
AWS_SSM_PREFIX=/gimnasio/asistente/dev \
  ./infra/asistente/publicar-ssm.sh --overwrite
```

Verificación:

```bash
aws ssm get-parameters-by-path --region us-east-1 --profile gimnasio-dev \
  --path /gimnasio/asistente/dev --recursive --query 'Parameters[].Name' --output text
```

## Configuración local

```bash
cp infra/asistente/.credentials-asistente.example infra/asistente/.credentials-asistente
chmod 600 infra/asistente/.credentials-asistente
```

En local no se necesitan credenciales AWS si `ASISTENTE_CONFIG_FUENTE=local`, `ASISTENTE_MODO=deterministico`
y `ASISTENTE_DOCUMENTOS_CONEXION` está vacío (RAG en fallback léxico). Para usar Bedrock/pgvector local, define
`AWS_PROFILE=gimnasio-dev` o variables `AWS_SSM_*`.

## Pruebas

```bash
dotnet test Gimnasio.TESTS/Gimnasio.TESTS.csproj
```

Prueba manual con pgvector local:

```bash
docker compose -f infra/asistente/docker-compose.documentos.yml up -d
ASISTENTE_DOCUMENTOS_CONEXION='Host=localhost;Port=5433;Database=gimnasio_documentos;Username=gimnasio;Password=gimnasio_local_2026' \
ASISTENTE_EMBEDDINGS_PROVEEDOR=local \
  ./infra/asistente/reindexar-documentos.sh
```
