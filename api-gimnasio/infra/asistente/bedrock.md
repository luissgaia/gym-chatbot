# Amazon Bedrock

Configuración de modelos, permisos y variables para la narración opcional y los embeddings del RAG.

## Modelos

| Uso | Modelo | ID |
|---|---|---|
| Narración opcional | Amazon Nova Lite | `us.amazon.nova-lite-v1:0` (perfil Geo `us.`) |
| Narración alternativa | Amazon Nova Micro | `us.amazon.nova-micro-v1:0` |
| Embeddings RAG | Amazon Titan Text Embeddings v2 | `amazon.titan-embed-text-v2:0` |

- Nova y Titan son modelos first-party; no requieren solicitud de *model access*.
- Usa prefijo Geo `us.` para mantener el procesamiento en EE. UU.
- `Converse` se autoriza con `bedrock:InvokeModel` (no existe una acción `bedrock:Converse` separada).
- El RAG requiere `bedrock:InvokeModel` sobre `arn:aws:bedrock:*::foundation-model/amazon.titan-embed-*`.

## Políticas IAM

`politicas/lambda-bedrock.json` contiene el mínimo para el rol de Lambda; `Gimnasio.API/serverless.template`
ya lo incorpora. El usuario `sandbox` con `AdministratorAccess` puede invocar modelos desde la CLI para pruebas.
Si el stack usa permissions boundary, las mismas acciones deben estar permitidas en el boundary.

## Variables de entorno

| Variable | Default | Uso |
|---|---|---|
| `ASISTENTE_MODO` | `deterministico` | `deterministico` o `llm` (`mock` solo Development/Testing). |
| `ASISTENTE_BEDROCK_MODEL_ID` | vacío en appsettings; `us.amazon.nova-lite-v1:0` en la plantilla AWS | Modelo de narración por Converse. Vacío = narrador deshabilitado. |
| `ASISTENTE_BEDROCK_REGION` | `AWS_REGION` / `us-east-1` | Región de Bedrock. |
| `ASISTENTE_TEMPERATURE` | `0` | Muestreo. |
| `ASISTENTE_MAX_TOKENS` | `800` | Tope de salida. |
| `ASISTENTE_TIMEOUT_SECONDS` | `12` | Timeout de narración. |
| `ASISTENTE_EMBEDDINGS_PROVEEDOR` | `bedrock` | `bedrock` o `local` (dev/pruebas). |
| `ASISTENTE_EMBEDDINGS_MODEL_ID` | `amazon.titan-embed-text-v2:0` | Modelo de embeddings. |
| `ASISTENTE_EMBEDDINGS_DIMENSIONES` | `1024` | Debe coincidir con `vector(N)` del índice. |

En local, el cliente de Bedrock usa las mismas credenciales que SSM (`AWS_SSM_PROFILE` o
`AWS_SSM_ACCESS_KEY`/`AWS_SSM_SECRET`). En Lambda usa el rol de ejecución.

## Verificación

```bash
# Identidad y perfil
aws sts get-caller-identity --profile gimnasio-dev

# Perfiles de inferencia Nova disponibles
aws bedrock list-inference-profiles --region us-east-1 --profile gimnasio-dev \
  --query "inferenceProfileSummaries[?contains(inferenceProfileId,'nova')].[inferenceProfileId,status]" \
  --output table

# Converse con Nova Lite
aws bedrock-runtime converse --region us-east-1 --profile gimnasio-dev \
  --model-id us.amazon.nova-lite-v1:0 \
  --messages '[{"role":"user","content":[{"text":"Responde solo: hola"}]}]'

# Embedding con Titan v2 (1024 dimensiones)
aws bedrock-runtime invoke-model --region us-east-1 --profile gimnasio-dev \
  --model-id amazon.titan-embed-text-v2:0 \
  --body "$(printf '{"inputText":"sentadilla","dimensions":1024,"normalize":true}' | base64 -w0)" \
  /tmp/embedding.json && head -c 200 /tmp/embedding.json
```

## Comportamiento y errores

- `BedrockNarrador` falla cerrado al modo determinístico: timeout, error o narración con cifras que no
  existen en `<resultado>` (validado por `ValidadorAnclaje`) devuelven `null`; la respuesta conserva `data` y el
  `mensaje` determinístico con `meta.modo=deterministico`.
- `ASISTENTE_MODO=deterministico` no llama a Bedrock para narrar; el RAG sí usa Titan si está configurado.

| Error | Causa | Acción |
|---|---|---|
| `AccessDeniedException: ... is not available for this account` | Plan Free o modelo de terceros sin model access | Usar Nova/Titan first-party o habilitar acceso. |
| `AccessDenied ... bedrock:ListInferenceProfiles` | Falta política de usuario | Usar `sandbox` admin o aplicar política con `bedrock:ListInferenceProfiles`. |
| `not authorized ... bedrock:InvokeModel` en Lambda | Falta statement en rol o boundary | Redesplegar `serverless.template` o ampliar boundary. |
| `ValidationException` por modelo no habilitado | Modelo distinto a Nova/Titan sin acceso | Verificar model access en la cuenta/región. |
