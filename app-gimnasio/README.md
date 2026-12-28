# app-gimnasio — Frontend Angular 22 de administración de gimnasio

Versión minificada del frontend con la misma pila tecnológica que el proyecto original: **Angular 22**
(standalone components, signals, router con hash location), **TypeScript 6**, **Tailwind CSS 4** y consumo
REST del backend `api-gimnasio`.

## Objetivo y finalidad

**Pulso Gym** es una aplicación de administración integral para un gimnasio. Su objetivo es concentrar en un
solo panel la operación diaria —socios, membresías, pagos, clases, entrenadores, asistencia, rutinas,
nutrición e inventario— y dejar **trazabilidad de cada acción** en una bitácora auditable.

La finalidad del proyecto es demostrar un flujo completo y verificable de extremo a extremo:

- **10 módulos operativos** con datos estáticos de ejemplo y formularios de acciones que registran
  movimientos reales en la bitácora del backend (`POST /api/modulos/{modulo}/acciones`).
- **Bitácora centralizada** con filtros automáticos por usuario, módulo, operación, entidad, fechas y texto,
  con detalle de cada movimiento y archivado lógico.
- **Asistente conversacional** que responde con relato determinístico sobre la bitácora (qué pasó, quién lo
  hizo, cuándo y en qué módulo), orienta la navegación entre módulos y consulta documentación de ejercicios,
  cómo se hacen, beneficios, rutinas y dietas mediante RAG con pgvector y citas verificables.
- **Identidad simple por usuario en la URL** (`/#/inicio/<usuario>/...`): el login es una pantalla inicial con
  un campo de nombre de usuario que redirige al panel y ese usuario firma cada acción registrada.
- **Acceso guiado al conocimiento**: cada módulo enlaza con el asistente flotante disponible en todas las
  pantallas, para consultar tanto datos operativos como material de entrenamiento y nutrición.

En conjunto, la app sirve como referencia funcional para equipos de operación y producto: muestra cómo una
interfaz ligera puede generar acciones auditables y cómo esas mismas acciones y la documentación del gimnasio
se consultan después de forma determinística o asistida por el chat.

### Capturas de los módulos

Capturas tomadas de la aplicación desplegada en AWS (usuario de ejemplo `demo`).

#### Login

![Login de Pulso Gym](docs/capturas/00-login.png)

#### 1. Panel general

![Panel general](docs/capturas/01-inicio.png)

#### 2. Socios

![Socios](docs/capturas/02-socios.png)

#### 3. Membresías

![Membresías](docs/capturas/03-membresias.png)

#### 4. Pagos

![Pagos](docs/capturas/04-pagos.png)

#### 5. Clases

![Clases](docs/capturas/05-clases.png)

#### 6. Entrenadores

![Entrenadores](docs/capturas/06-entrenadores.png)

#### 7. Asistencia

![Asistencia](docs/capturas/07-asistencia.png)

#### 8. Rutinas

![Rutinas](docs/capturas/08-rutinas.png)

#### 9. Nutrición

![Nutrición](docs/capturas/09-nutricion.png)

#### 10. Inventario

![Inventario](docs/capturas/10-inventario.png)

#### Bitácora

![Bitácora](docs/capturas/11-bitacora.png)

#### Asistente conversacional: consulta y respuesta

Ejemplo de consulta a la bitácora desde el chat flotante y su respuesta determinística con el detalle de las
acciones encontradas:

![Consulta al asistente y respuesta](docs/capturas/12-chat-consulta.png)

## Inicio rápido

Requisitos: Node.js 24+ y npm; el backend `api-gimnasio` corriendo en `http://localhost:53129`.

```bash
cd app-gimnasio
npm install
npm start          # http://localhost:4300
```

Login: escribe un usuario (por ejemplo `ana`, `luis` o `sandbox`) y pulsa **Iniciar sesión**. La app redirige a
`/#/inicio/<usuario>`, por ejemplo `/#/inicio/ana`. Todas las páginas llevan el nombre de usuario en la URL
(`/#/inicio/ana/socios`, `/#/inicio/ana/pagos`, `/#/inicio/ana/bitacora`, …) y lo usan para registrar acciones
en la bitácora.

Compilar:

```bash
npm run build          # producción -> dist/app-gimnasio/browser
npm run build:prod     # igual, explícito
npx ng build --configuration development   # para probar contra localhost:53129
```

`src/environments/environment.ts` apunta a `http://localhost:53129/api/` (desarrollo) y
`environment.prod.ts` a la URL pública de la API desplegada. Si publicas el frontend y la API bajo el mismo
dominio, puedes cambiarla por `/api/`.

Los datos de cuenta, endpoints concretos, usuarios y comandos de limpieza del entorno desplegado están en el
repositorio privado del proyecto (no se versionan en este repositorio público).

## Páginas (10 módulos + bitácora)

| Ruta (con `/:usuario`) | Módulo | Datos estáticos de ejemplo | Acciones que insertan bitácora |
|---|---|---|---|
| `/#/inicio/:usuario` | Panel general | KPIs, agenda de clases, accesos rápidos | `registrar_jornada` (cierre de jornada) |
| `/#/inicio/:usuario/socios` | Socios | 8 socios con plan, entrenador, vencimiento y estado | `alta_socio`, `actualizar_contacto`, `baja_socio` |
| `/#/inicio/:usuario/membresias` | Membresías | 4 planes y 6 membresías | `renovar_membresia`, `cambiar_plan`, `cancelar_membresia` |
| `/#/inicio/:usuario/pagos` | Pagos | KPIs de caja y 8 movimientos | `registrar_pago`, `reembolsar_pago`, `emitir_factura` |
| `/#/inicio/:usuario/clases` | Clases | Horario semanal con 9 clases | `programar_clase`, `inscribir_clase`, `cancelar_clase` |
| `/#/inicio/:usuario/entrenadores` | Entrenadores | 4 entrenadores y evaluaciones físicas | `asignar_entrenador`, `cambiar_horario`, `registrar_evaluacion` |
| `/#/inicio/:usuario/asistencia` | Asistencia | KPIs y accesos recientes | `registrar_acceso`, `marcar_falta` |
| `/#/inicio/:usuario/rutinas` | Rutinas | Biblioteca de rutinas basada en los documentos de ejercicios | `crear_rutina`, `asignar_rutina`, `actualizar_rutina` |
| `/#/inicio/:usuario/nutricion` | Nutrición | Planes de dieta de la biblioteca y seguimiento | `crear_plan`, `asignar_dieta`, `registrar_medicion` |
| `/#/inicio/:usuario/inventario` | Inventario | KPIs y 8 equipos con estado | `registrar_equipo`, `reportar_falla`, `mantenimiento_equipo` |
| `/#/inicio/:usuario/bitacora` | Bitácora | Consulta real de la API (filtros, paginación, detalle, archivo) | — |
| `/#/login` | Login | Input de nombre de usuario | Redirige a `/#/inicio/<usuario>` |

Cada página de módulo muestra datos estáticos y un panel de acciones reutilizable (`AccionModuloComponent`)
que envía `POST /api/modulos/{modulo}/acciones` con el usuario de la URL y muestra el número de registro
creado en bitácora.

## Asistente (chat flotante)

Disponible en todas las pantallas como botón flotante 💬 (`AsistenteChatComponent`). Consulta
`GET /api/asistente/estado`, `GET /api/asistente/sugerencias` y `POST /api/asistente/consulta` enviando
`usuario`, `modulo` actual y `contexto` para seguimientos.

Renderiza según el tipo de respuesta:

- **Bitácora**: relato determinístico + tarjetas de movimientos con operación, módulo, usuario, fecha y
  descripción, botón para abrir la bitácora completa.
- **Documental**: relato + tarjetas de citas (documento, sección, página, versión y extracto) y aviso educativo
  de salud cuando aplica.
- **Navegación**: botón para ir al módulo indicado por la API.
- **Sugerencias**: chips clicables para continuar la conversación.
- **Meta**: modo (`determinístico` / `LLM · modelo`), latencia y origen de recuperación (`RAG semántico` o léxico).

## Estructura

```text
src/app/
  app.config.ts, app.routes.ts, app.component.ts
  core/
    models.ts          # interfaces de API, bitácora y asistente
    modulos.ts         # catálogo de navegación (10 módulos + bitácora)
    api.services.ts    # UsuarioService, BitacoraService, AsistenteService
  shared/
    accion-modulo.component.ts   # formulario reutilizable de acciones por módulo
    asistente-chat.component.ts  # chat flotante determinístico/documental
  pages/
    login/             # input de usuario y redirect a /#/inicio/:usuario
    shell/             # layout con barra lateral, topbar, footer y chat
    inicio/ socios/ membresias/ pagos/ clases/ entrenadores/
    asistencia/ rutinas/ nutricion/ inventario/ bitacora/
```

## Publicación en Amazon (S3 + CloudFront)

El backend y todos los recursos AWS (IAM `sandbox`, SSM, Secrets Manager, RDS SQL Server, RDS PostgreSQL
pgvector, Bedrock, Lambda/API Gateway) están documentados en `api-gimnasio/infra/asistente/despliegue.md`.
Para el frontend estático:

```bash
cd app-gimnasio
npm run build:prod
aws s3 sync dist/app-gimnasio/browser s3://<bucket-web>/ --delete --profile gimnasio-dev
aws cloudfront create-invalidation --distribution-id <dist-id> --paths '/*' --profile gimnasio-dev
```

La plantilla `infra/aws/hosting.yaml` crea el bucket privado, CloudFront con Origin Access Control y la política
del bucket (SPA con error 404/403 a `/index.html`). Requiere una cuenta AWS verificada para crear CloudFront;
si AWS responde `Your account must be verified before you can add new CloudFront resources`, usa el bucket S3
como sitio estático en S3 o pide la verificación. Recuerda agregar el dominio del sitio a
`CORS_ORIGINS` de la Lambda.

```bash
aws cloudformation deploy \
  --template-file infra/aws/hosting.yaml \
  --stack-name Gimnasio-Web-dev \
  --parameter-overrides BucketName=gimnasio-web-<account>-dev \
  --profile gimnasio-dev --region us-east-1
```

No se versionan `node_modules`, `dist` ni credenciales.
