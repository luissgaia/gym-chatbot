# api-gimnasio — Backend de administración de gimnasio

Versión minificada del backend basada en la misma pila tecnológica que el proyecto original:
**ASP.NET Core 10**, **Entity Framework Core (SQL Server)**, **AWS Lambda + API Gateway (SAM)**,
**Amazon Bedrock** (Nova Lite para narración opcional y Titan Embeddings v2 para RAG) y
**PostgreSQL + pgvector** para la documentación de ejercicios y dietas.

## Qué incluye

- `Gimnasio.CORE`: modelos, catálogo de 10 módulos + bitácora, DTOs e interfaces.
- `Gimnasio.INFRASTRUCTURE`: `GimnasioContext`, repositorio de `Bitacora` y seed en memoria.
- `Gimnasio.SERVICES`: servicio de bitácora, asistente determinístico, parser de intenciones,
  herramienta de bitácora, herramienta documental (léxica + pgvector), navegación, narrador Bedrock,
  embeddings locales/Bedrock, recuperación e indexador documental, configuración SSM/local y kill switch.
- `Gimnasio.API`: controladores REST, Swagger, arranque local y entrada Lambda (`serverless.template`).
- `Gimnasio.Docs`: consola para reindexar `docs/biblioteca` en pgvector y regenerar textos desde PDFs (PdfPig).
- `Gimnasio.TESTS`: pruebas unitarias y de servicio (xUnit).
- `docs/biblioteca`: 10 documentos de ejercicios, cómo se hacen, beneficios y dietas extraídos de los PDFs
  proporcionados + `catalogo-documentos.json`.
- `infra/asistente`: documentación y artefactos de AWS (SSM, RDS pgvector, políticas, scripts).
- `deploy/sql`: esquema y seed de `Bitacora` para SQL Server.

## Arranque local rápido

Requisitos: .NET SDK 10. Por defecto la API usa EF Core **InMemory** con 39 movimientos de ejemplo, por lo que
no necesita base de datos para probar.

```bash
cd api-gimnasio
dotnet run --project Gimnasio.API
# http://localhost:53129  (Swagger en Development: http://localhost:53129/swagger)
```

Prueba rápida:

```bash
curl -s http://localhost:53129/api/salud
curl -s http://localhost:53129/api/asistente/capacidades
curl -s -X POST http://localhost:53129/api/asistente/consulta \
  -H 'Content-Type: application/json' \
  -d '{"usuario":"ana","mensaje":"¿Qué hizo ana esta semana?"}'
curl -s -X POST http://localhost:53129/api/asistente/consulta \
  -H 'Content-Type: application/json' \
  -d '{"usuario":"ana","mensaje":"¿Cómo se hace una sentadilla?"}'
```

La app Angular `app-gimnasio` consume `http://localhost:53129/api/`.

### Con SQL Server local

```bash
export DB_PROVIDER=sqlserver
export DB_CONNECTION_STRING='Server=localhost,1433;Database=Gimnasio;User Id=sa;Password=<local>;TrustServerCertificate=True'
export DB_SEED=true   # solo si quieres aplicar el seed automático en una tabla vacía
dotnet run --project Gimnasio.API
```

Aplica `deploy/sql/01_esquema.sql` (y opcionalmente `02_seed_bitacora.sql`) antes de levantar la API.

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/salud` | Health check. |
| GET | `/api/modulos/catalogo` | Catálogo de módulos, acciones, operaciones y entidades. |
| POST | `/api/modulos/{modulo}/acciones` | Registra una acción del módulo en `Bitacora`. Body: `{ usuario?, accion, entidadId?, descripcion?, detalle? }` (usuario también por header `X-Usuario`). |
| GET | `/api/bitacora` | Lista paginada con filtros `usuario, modulo, operacion, entidad, entidadId, busqueda, desde, hasta, incluirArchivados, pagina, tamanoPagina`. |
| GET | `/api/bitacora/{id}` | Detalle de un movimiento. |
| GET | `/api/bitacora/usuarios` | Usuarios distintos en bitácora. |
| POST | `/api/bitacora/{id}/archivar` | Archivado lógico. |
| GET | `/api/asistente/estado` | Estado del kill switch (`habilitado`). |
| GET | `/api/asistente/capacidades` | Configuración, módulos y documentos disponibles. |
| GET | `/api/asistente/sugerencias?usuario=&modulo=` | Ejemplos de consulta. |
| POST | `/api/asistente/consulta` | Consulta determinística o narrada. Body: `{ mensaje, usuario?, modulo?, desde?, hasta?, contexto? }`. |

### Módulos y acciones (10 módulos + bitácora)

`inicio`, `socios`, `membresias`, `pagos`, `clases`, `entrenadores`, `asistencia`, `rutinas`, `nutricion`,
`inventario` y `bitacora` (pantalla de consulta). Cada acción de un módulo inserta un registro en `Bitacora`
con `usuario`, `modulo`, `operacion`, `entidad`, `entidad_id`, `descripcion`, `detalle` (JSON) y fecha UTC.
El catálogo exacto está en `Gimnasio.CORE/Lib/CatalogoModulos.cs`.

## Asistente

### Intenciones determinísticas

- **Bitácora**: resumen general, conteo y listado por usuario, módulo, entidad, operación, id o texto;
  periodos (`hoy`, `ayer`, `esta semana`, `últimos N días`, fechas `dd/mm/yyyy` o `yyyy-mm-dd`, `todo el histórico`);
  detalle por número de movimiento (`detalle del movimiento 12`).
- **Documental**: ejercicios (cómo se hacen, para qué sirven, beneficios, rutinas) y dietas
  (`dieta de 1500 calorías`, `menú semanal`, `dieta hipocalórica`, `etiquetas de documentos`).
  Devuelve citas con documento, sección, página, versión y extracto.
- **Navegación**: `¿Dónde registro un pago?`, `¿cómo doy de alta un socio?`, etc. Devuelve módulo, acción y ruta.
- **Contexto**: seguimientos cortos (`y en clases?`) usando `contexto` de la consulta anterior.
- **Saludo/ayuda** y fallback con sugerencias.

Todas las respuestas tienen un **relato determinístico** en `mensaje` (respuesta directa) y en
`data.mensaje`. Si `ASISTENTE_MODO=llm`, se intenta narrar con Bedrock Nova Lite usando únicamente los datos
estructurados; si falla, excede timeout o la narración cita cifras no presentes en la fuente
(`ValidadorAnclaje`), se devuelve el mensaje determinístico y `meta.modo=deterministico`.

### Entrenamiento/documentación inicial del modo determinístico (mejorable)

El modo determinístico **no entrena un modelo de IA**: su “entrenamiento” inicial es un conjunto de reglas,
catálogos y documentación versionados en el repositorio. Es una base funcional deliberadamente acotada que
se puede mejorar de forma iterativa sin reentrenar nada, ampliando vocabulario, acciones y documentos. Los
puntos principales para evolucionarla son:

| Pieza | Archivo | Qué contiene hoy | Cómo mejorarla |
|---|---|---|---|
| **Intenciones y vocabulario** | `Gimnasio.SERVICES/Service/Asistente/IntencionParser.cs` | Saludos/ayuda, consultas de bitácora, filtros de usuario/módulo/entidad/operación, fechas (`hoy`, `ayer`, `esta semana`, `últimos N días`, `dd/mm/yyyy`), detección documental y navegación. | Agregar sinónimos, nuevas intenciones, más formatos de fecha o reglas de desambiguación; cada cambio debe cubrirse con pruebas en `Gimnasio.TESTS/Asistente/IntencionParserTests.cs`. |
| **Catálogo de módulos y acciones** | `Gimnasio.CORE/Lib/CatalogoModulos.cs` | 10 módulos, 27 acciones con `operacion`, `entidad`, `etiqueta` y `descripcionBase`; alimenta el registro de bitácora, el catálogo REST y la navegación del asistente. | Agregar módulos/acciones/alias o afinarlos; al añadir una acción hay que exponerla también en la página Angular correspondiente. |
| **Relato y consultas de bitácora** | `Gimnasio.SERVICES/Service/Asistente/BitacoraTool.cs` | Filtros, conteos por módulo/operación/usuario, rangos de fechas, detalle por id y redacción determinística de la respuesta. | Enriquecer plantillas de respuesta, nuevos desgloses (por día, por entidad) o reglas de orden; ampliar pruebas en `AsistenteServiceTests.cs`. |
| **Navegación guiada** | `Gimnasio.SERVICES/Service/Asistente/NavegacionTool.cs` | Reconoce “dónde registro…”, “cómo doy de alta…”, etc., y devuelve módulo, acción y ruta. | Añadir frases hechas o acciones nuevas conforme crezca el catálogo. |
| **Documentación de ejercicios y dietas** | `docs/biblioteca/` + `catalogo-documentos.json` y `Gimnasio.SERVICES/Service/Asistente/DocumentacionTool.cs` | 10 documentos extraídos de los PDFs, chunking por página, búsqueda léxica y RAG pgvector, citas con documento/sección/página. | Agregar o reemplazar documentos en `docs/biblioteca/`, actualizar alias/metadatos del catálogo, ajustar palabras vacías/umbral y reindexar con `Gimnasio.Docs`. |
| **Sugerencias del chat** | `Gimnasio.SERVICES/Service/Asistente/SugerenciasAsistenteService.cs` | Lista inicial de preguntas de ejemplo para bitácora, documentación y navegación. | Ajustarlas a los casos de uso reales del gimnasio o hacerlas dependientes del módulo/usuario. |
| **Capacidades y kill switch** | `infra/asistente/alcance-lectura.json`, `capacidades/*.json` | Matriz inicial de funciones/capacidades, módulos habilitados y apagado por SSM. | Versionar nuevas capacidades/módulos y publicarlas con `publicar-ssm.sh`. |

> En resumen: el modo determinístico actual es un **punto de partida documentado y probable** (reglas +
> catálogo + corpus). Las mejoras de “entrenamiento” consisten en ampliar esos archivos y sus pruebas, y en
> el caso del RAG, reindexar el corpus cuando cambie la documentación.

### Corpus documental (RAG)

`docs/biblioteca/` contiene los textos extraídos de los PDFs proporcionados:

| Documento | Tema |
|---|---|
| `manual-nutricion-kelloggs.txt` | Manual de nutrición Kellogg's Anexo I (recomendaciones y menús semanales). |
| `menu-semanal.txt` | Menú semanal día a día con kcal y macros. |
| `dieta-1500-kcal.txt` | Dieta de 1500 calorías, menú base y equivalencias. |
| `dietas-hipocaloricas.txt` | Ejemplos de dieta hipocalórica abierta de 1000 y 1500 kcal y grupos de alimentos. |
| `dietas-adelgazamiento.txt` | Dietas de adelgazamiento (Manual de Nutrición y Dietética, Carbajal). |
| `rutina-hombre-intermedio.txt` | Programa de entrenamiento para hombres nivel intermedio (5 días). |
| `enciclopedia-ejercicios.txt` | Enciclopedia de ejercicios por grupo muscular. |
| `ejercicios-sin-gimnasio.txt` | 109 ejercicios sin gimnasio / entrenamiento sin material. |
| `rutina-hipertrofia-intermedia.txt` | Entrenamiento de hipertrofia muscular nivel intermedio (d9). |
| `ejercicios-intensidad-media.txt` | Libro de ejercicios de intensidad media para pacientes (Fammilia). |

El loader (`CorpusDocumentalLoader`) divide por páginas y chunk (~900 caracteres con solapamiento) y lo usan
tanto el fallback léxico como el indexador pgvector. La búsqueda documental usa pgvector si
`ASISTENTE_DOCUMENTOS_CONEXION` está definida y hay índice; si no, cae al corpus léxico local.

## Configuración

Variables principales (ver `Gimnasio.API/appsettings.json` y `infra/asistente/.credentials-asistente.example`):

| Variable | Default | Uso |
|---|---|---|
| `DB_PROVIDER` | `inmemory` (o `sqlserver` si hay `DB_CONNECTION_STRING`) | Proveedor EF Core. |
| `DB_CONNECTION_STRING` | vacío | Cadena SQL Server para `Bitacora`. |
| `DB_SEED` | `true` | Siembra 39 movimientos de ejemplo si la tabla está vacía. |
| `ASISTENTE_CONFIG_FUENTE` | `local` | `local` (archivos en `infra/asistente`) o `ssm` (AWS). |
| `AWS_SSM_PREFIX` | `/gimnasio/asistente/dev` | Prefijo de SSM para alcance, capacidades y kill switch. |
| `ASISTENTE_MODO` | `deterministico` | `deterministico` o `llm` (`mock` solo Development/Testing). |
| `ASISTENTE_BEDROCK_MODEL_ID` | vacío (plantilla AWS: `us.amazon.nova-lite-v1:0`) | Modelo de narración. |
| `ASISTENTE_DOCUMENTOS_CONEXION` | vacío | Cadena Npgsql a PostgreSQL con pgvector. Vacía = fallback léxico. |
| `ASISTENTE_EMBEDDINGS_PROVEEDOR` | `bedrock` | `bedrock` (Titan v2) o `local` (pruebas/dev). |
| `ASISTENTE_EMBEDDINGS_MODEL_ID` | `amazon.titan-embed-text-v2:0` | Debe coincidir al reindexar y consultar. |
| `ASISTENTE_EMBEDDINGS_DIMENSIONES` | `1024` | Debe coincidir con `vector(N)` del índice. |
| `Secretos__Nombres` | vacío | Nombres de secretos de Secrets Manager separados por coma (en AWS: `gimnasio/dev/app`). |
| `AWS_SSM_PROFILE` / `AWS_PROFILE` | vacío | Perfil AWS local (en AWS se usa el rol de la Lambda). |
| `CORS_ORIGINS` | vacío (cualquiera) | Orígenes permitidos separados por coma. |

## Pruebas

```bash
dotnet test Gimnasio.TESTS/Gimnasio.TESTS.csproj
```

Cubren parser de intenciones, corpus loader, búsqueda documental, respuestas determinísticas del asistente
con bitácora en memoria, navegación, seguridad y validador de anclaje.

## RAG local con pgvector (opcional)

```bash
docker compose -f infra/asistente/docker-compose.documentos.yml up -d
export ASISTENTE_DOCUMENTOS_CONEXION='Host=localhost;Port=5433;Database=gimnasio_documentos;Username=gimnasio;Password=gimnasio_local_2026'
export ASISTENTE_EMBEDDINGS_PROVEEDOR=local
export ASISTENTE_DOCUMENTOS_DISTANCIA_MAXIMA=0.95   # embeddings locales; con Bedrock Titan usar 0.45–0.55
./infra/asistente/reindexar-documentos.sh
```

Luego arranca la API con las mismas variables de embeddings y `ASISTENTE_DOCUMENTOS_CONEXION`.
En AWS usa `ASISTENTE_EMBEDDINGS_PROVEEDOR=bedrock` y Titan v2 con 1024 dimensiones.

## Documentación de infraestructura AWS

- El inventario concreto del entorno desplegado (cuenta, endpoints, usuarios y limpieza) vive en el
  repositorio privado del proyecto, no en este repositorio público.
- [`infra/asistente/despliegue.md`](infra/asistente/despliegue.md): guía completa de recursos a crear en Amazon
  (usuario IAM `sandbox` administrador, SSM, Secrets Manager, RDS SQL Server, RDS PostgreSQL pgvector,
  Bedrock, Lambda/API Gateway, S3/CloudFront y verificación).
- [`infra/asistente/rag.md`](infra/asistente/rag.md): corpus, esquema pgvector, embeddings, reindexado y citas.
- [`infra/asistente/bedrock.md`](infra/asistente/bedrock.md): modelos, permisos y pruebas de Bedrock.
- [`infra/asistente/politicas/README.md`](infra/asistente/politicas/README.md): políticas IAM y usuario `sandbox`.
- `Gimnasio.API/serverless.template`, `infra/asistente/sqlserver-rds.template.yaml` y
  `infra/asistente/documentos-rds.template.yaml`: plantillas CloudFormation/SAM.
- `infra/asistente/despliegue.md` sección **5.1**: pasos para recrear desde cero las RDS SQL Server y
  PostgreSQL/pgvector si se eliminaron, actualizar el secreto y reindexar.
- `deploy/deploy.sh`: empaquetado y despliegue de la API.

No se guardan secretos ni cadenas de conexión en el repositorio.
