# Integracion con AnythingLLM

## 1) Configuracion de URL y API Key

La configuracion se centraliza en `AppSettings` y se edita desde `Ajustes`.

- `AnythingLlmUrl`: URL base del servidor AnythingLLM.
- `AnythingLlmApiKey`: API key bearer.
- `ActiveWorkspaceSlug`: workspace activo.
- `SystemPrompt`: prompt de sistema a propagar al workspace activo.

### Como se persiste

- URL y system prompt: `Preferences`.
- API key: `SecureStorage`, con fallback a `Preferences` si falla (caso comun en iOS Simulator).

### Ciclo de carga/guardado

1. `App` carga URL/system prompt al iniciar y luego API key en inicializacion async.
2. `SettingsViewModel.LoadSettingsAsync()` sincroniza formulario y `AppSettings`.
3. `SettingsViewModel.SaveSettingsAsync()` persiste datos y actualiza el singleton `AppSettings`.
4. `TestConnectionAsync()` prueba con valores temporales sin guardar definitivamente.

## 2) Endpoints usados actualmente

| Metodo | Endpoint | Uso |
|---|---|---|
| GET | `/api/v1/auth` | Test de conexion |
| GET | `/api/v1/workspaces` | Listado de workspaces |
| POST | `/api/v1/workspace/new` | Crear workspace |
| DELETE | `/api/v1/workspace/{slug}` | Eliminar workspace |
| POST | `/api/v1/workspace/{slug}/update` | Actualizar nombre/prompt |
| POST | `/api/v1/document/upload` | Subir archivo a almacenamiento |
| GET | `/api/v1/workspace/{slug}` | Obtener detalle y documentos del workspace |
| GET | `/api/v1/workspace/{slug}/documents` | Fallback de listado de docs |
| POST | `/api/v1/workspace/{slug}/update-embeddings` | Add/remove/reindex de documentos |
| POST | `/api/v1/workspace/{slug}/chat` | Chat/Query y retorno de fuentes RAG |

## 3) Construccion de peticiones HTTP

`AnythingLlmService` usa dos helpers:

- `BuildRequest(method, path)`:
  - Compone URL absoluta con `AppSettings.AnythingLlmUrl.TrimEnd('/')`.
  - Inserta `Authorization: Bearer <API_KEY>` si hay clave.
- `BuildJsonPost(path, body)`:
  - Serializa el body con `System.Text.Json`.
  - Usa `Content-Type: application/json`.

Detalles relevantes:

- El servicio lee `AppSettings` en cada request. Esto permite que un cambio en Ajustes aplique sin reiniciar app.
- `HttpClient.Timeout = 60s`.
- Upload usa `MultipartFormDataContent` + `StreamContent`.

## 4) Manejo de errores

### En la capa service

- Metodos de operacion simple (`bool`/`null`) capturan excepciones, registran en `Debug` y devuelven estado seguro.
- `CreateWorkspaceAsync` y `ChatAsync` lanzan excepcion con detalle HTTP cuando corresponde.
- `ChatAsync` tambien valida el campo JSON `error` que puede venir aun con HTTP 200.

### En la capa ViewModel/UI

- Cada comando usa `try/catch/finally` para:
  - Mostrar alerta o burbuja de error al usuario.
  - Restaurar estado (`IsLoading`, `IsTesting`, `IsUploading`).
- `SettingsViewModel.TestConnectionAsync()` restaura valores originales de `AppSettings` tras la prueba.

