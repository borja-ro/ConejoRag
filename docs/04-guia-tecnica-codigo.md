# Guia tecnica del codigo

## 1) `AnythingLlmService` (capa de integracion API)

Archivo: `ConejoRag.Core/Services/AnythingLlmService.cs`

Responsabilidades:

- Construccion de requests HTTP autenticadas.
- Serializacion/deserializacion JSON.
- Mapeo DTO -> modelos de dominio (`Workspace`, `RagDocument`, `ChunkResult`).
- Gestion de endpoints de auth, workspaces, documentos y chat.

Piezas clave:

- `BuildRequest`: compone URL absoluta + header bearer.
- `BuildJsonPost`: helper para POST JSON.
- `UploadDocumentAsync`: multipart upload de archivo.
- `GetDocumentsInWorkspaceAsync`: parse tolerante de JSON + fallback endpoint.
- `Add/Remove/RemoveAll/UpdateEmbeddings`: usa `update-embeddings` con `adds/deletes`.
- `ChatAsync`: soporta `chat` y `query`, con adjuntos de imagen base64 y sources RAG.

## 2) `ChatViewModel` (flujo de conversacion)

Archivo: `ConejoRag/ViewModels/ChatViewModel.cs`

Estado principal:

- `Messages`: historial observable.
- `CurrentInput`: texto actual.
- `Mode`: `Chat` o `Query`.
- `SessionId`: contexto conversacional para modo chat.
- `IsLoading`: lock UI mientras espera respuesta.
- `PendingImage*`: estado del adjunto de imagen.

Comandos relevantes:

- `SendMessageAsync`:
  - valida mensaje/adjunto y workspace activo.
  - agrega mensaje user al historial.
  - llama a `_service.ChatAsync(...)`.
  - agrega respuesta assistant + `Sources`.
  - en error, agrega burbuja con texto de error.
- `SetMode`:
  - `query` limpia historial visual.
  - volver a `chat` crea `SessionId` nuevo.
- `AttachImageAsync` / `RemoveAttachment`.
- `ViewChunksAsync`: abre modal con fuentes RAG.
- `ClearChat`: limpia mensajes y reinicia sesion.

## 3) Flujo de subida de documentos

Archivo: `ConejoRag/ViewModels/DocumentsViewModel.cs`

Secuencia de `UploadDocumentAsync`:

1. Valida workspace activo.
2. Abre `FilePicker` (tipos generales por plataforma).
3. Activa `IsUploading` y mensaje de estado.
4. Sube binario con `UploadDocumentAsync(filePath)`.
5. Vincula al workspace (`AddDocumentToWorkspaceAsync(slug, location)`).
6. Si todo va bien, recarga lista llamando `LoadDocumentsAsync()`.
7. En `finally`, apaga flags de estado.

Notas:

- Si la subida se completa pero no la vinculacion, la app avisa y sugiere "Actualizar embeddings".
- `RemoveDocumentAsync` quita uno, `RemoveAllDocumentsAsync` quita todos del workspace.

## 4) Como se refresca la lista de documentos

Archivos:

- `ConejoRag/Views/DocumentsPage.xaml.cs`
- `ConejoRag/ViewModels/DocumentsViewModel.cs`

Mecanismo:

- `DocumentsPage.OnAppearing()` ejecuta `LoadDocumentsCommand`.
- `LoadDocumentsAsync()`:
  - lee `ActiveWorkspaceSlug`.
  - carga metadatos de workspace activo.
  - obtiene documentos desde API.
  - actualiza `Documents` para refrescar la `CollectionView`.
- Tras operaciones de mutacion (upload/remove/remove-all), el ViewModel vuelve a invocar `LoadDocumentsAsync()`.

## 5) Gestion de estado UI

### En documentos

- `IsLoading`: carga/operaciones generales (muestra overlay central).
- `IsUploading`: estado especifico de subida (overlay semitransparente).
- `IsBusy`: calculado (`IsLoading || IsUploading`) para deshabilitar botones.
- `StatusMessage`: texto contextual de progreso.

### En chat

- `IsLoading`: bloquea envio y muestra indicador "Pensando...".
- `Messages` es `ObservableCollection`, y `ChatPage` hace autoscroll al ultimo mensaje en `CollectionChanged`.
- `HasPendingImage` permite mostrar/ocultar preview del adjunto sin logica en code-behind.

### En ajustes

- `IsLoading` y `IsTesting` separan guardar vs test de conexion.
- `ConnectionStatus` y `ConnectionOk` exponen feedback visual de conectividad.

