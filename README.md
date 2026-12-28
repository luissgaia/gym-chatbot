# Pulso Gym — App + API con bitácora y asistente

Monorepo con la versión minificada del sistema de administración de gimnasio **Pulso Gym**:

- [`app-gimnasio/`](app-gimnasio/README.md): frontend **Angular 22 + Tailwind CSS 4** con login por usuario, 10 módulos operativos con datos de ejemplo, bitácora y chat flotante.
- [`api-gimnasio/`](api-gimnasio/README.md): backend **ASP.NET Core 10** (EF Core SQL Server, AWS Lambda + API Gateway, Bedrock opcional y RAG con PostgreSQL/pgvector).

## Capturas

![Panel general](app-gimnasio/docs/capturas/01-inicio.png)

Consulta al asistente conversacional y su respuesta:

![Consulta al asistente y respuesta](app-gimnasio/docs/capturas/12-chat-consulta.png)

Más capturas de todos los módulos en [`app-gimnasio/README.md`](app-gimnasio/README.md#capturas-de-los-módulos).

## Configuración local y accesos

Este repositorio es público y **no versiona datos de cuentas, usuarios, endpoints internos ni credenciales**.
El detalle de usuarios, perfiles, cuentas y recursos del proyecto se mantiene en un repositorio privado
aparte, fuera de este monorepo.

Para trabajar en local:

- **AWS CLI:** configura tu propio perfil en `~/.aws/credentials` y `~/.aws/config` (no se versiona).
- **Configuración local ignorada por Git:** `api-gimnasio/infra/asistente/.credentials-asistente` y
  `api-gimnasio/deploy/.env` (creados localmente, no forman parte del repositorio).
- **Contra RDS SQL Server y PostgreSQL/pgvector sin guardar contraseñas:**
  ```bash
  cd api-gimnasio
  source infra/asistente/ambiente-aws.sh   # lee el secreto configurado desde Secrets Manager
  dotnet run --project Gimnasio.API
  ```
- **Frontend:** `environment.ts` apunta a `http://localhost:53129/api/` para desarrollo local; el entorno de
  producción usa la URL pública de la API. Las dependencias se instalan con `npm install`.
- **Apagar / encender RDS:** `api-gimnasio/deploy/apagar-aws.sh` y `api-gimnasio/deploy/encender-aws.sh`
  detienen o inician las instancias configuradas en `deploy/.env` (local, ignorado por Git). La API
  (Lambda/API Gateway) y el sitio S3 no cobran cómputo en reposo y solo requieren las bases disponibles.

## Arranque local

```bash
# Terminal 1: API (modo InMemory con 39 registros de ejemplo)
cd api-gimnasio
dotnet run --project Gimnasio.API
# http://localhost:53129

# Terminal 2: App Angular
cd app-gimnasio
npm install
npm start
# http://localhost:4300
```

Entra con cualquier nombre de usuario (por ejemplo `ana`, `luis` o `demo`) y pulsa **Iniciar sesión**; la app redirige a `/#/inicio/<usuario>`.

## Entrenamiento inicial del modo determinístico (mejorable)

El modo determinístico del asistente no entrena un modelo de IA: parte de un **“entrenamiento” inicial**
basado en reglas, catálogos y documentación versionados que se pueden ampliar y mejorar de forma iterativa:

- **Intenciones y vocabulario** en `api-gimnasio/Gimnasio.SERVICES/Service/Asistente/IntencionParser.cs`
  (saludos, bitácora, filtros, fechas, detección documental y navegación).
- **Módulos, acciones y entidades** en `api-gimnasio/Gimnasio.CORE/Lib/CatalogoModulos.cs` (10 módulos y
  27 acciones; alimentan bitácora, catálogo REST y navegación).
- **Relato determinístico y consultas** en `BitacoraTool.cs`, `NavegacionTool.cs` y
  `SugerenciasAsistenteService.cs`.
- **Documentación de ejercicios y dietas** en `api-gimnasio/docs/biblioteca/` (10 documentos extraídos de
  los PDFs) y `DocumentacionTool.cs` (búsqueda léxica + RAG pgvector, citas verificables).
- **Capacidades y kill switch** en `api-gimnasio/infra/asistente/`.

Es una base funcional inicial y deliberadamente acotada: se mejora agregando sinónimos, intenciones,
acciones, documentos o plantillas de respuesta, cubriendo cada cambio con las pruebas de
`api-gimnasio/Gimnasio.TESTS/` y, si cambia el corpus, reindexando pgvector con `Gimnasio.Docs`. El detalle
por archivo está en [`api-gimnasio/README.md`](api-gimnasio/README.md#entrenamientodocumentación-inicial-del-modo-determinístico-mejorable).

## Despliegue en AWS

Las plantillas, scripts y guías genéricas para desplegar en Amazon están en `api-gimnasio/`:

- [`api-gimnasio/infra/asistente/despliegue.md`](api-gimnasio/infra/asistente/despliegue.md): incluye la
  sección **5.1 Recrear las RDS desde cero** (SQL Server y PostgreSQL/pgvector, secreto e indexado).
- [`api-gimnasio/infra/asistente/rag.md`](api-gimnasio/infra/asistente/rag.md)
- [`api-gimnasio/infra/asistente/bedrock.md`](api-gimnasio/infra/asistente/bedrock.md)
- [`api-gimnasio/Gimnasio.API/serverless.template`](api-gimnasio/Gimnasio.API/serverless.template)
- [`api-gimnasio/infra/asistente/sqlserver-rds.template.yaml`](api-gimnasio/infra/asistente/sqlserver-rds.template.yaml)
- [`api-gimnasio/infra/asistente/documentos-rds.template.yaml`](api-gimnasio/infra/asistente/documentos-rds.template.yaml)

El inventario concreto del entorno desplegado (cuenta, usuarios, endpoints y comandos de limpieza) está en el
repositorio privado del proyecto, no aquí.

## Pruebas

```bash
cd api-gimnasio && dotnet test Gimnasio.TESTS/Gimnasio.TESTS.csproj
cd app-gimnasio && npm run build
```

No se versionan credenciales, cadenas de conexión ni archivos `.credentials-asistente`.
