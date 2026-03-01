# Arquitectura General de ConejoRag

## 1) Descripcion del proyecto

ConejoRag es una app cliente multiplataforma (MAUI) que consume la API de AnythingLLM para:

- Crear y gestionar workspaces.
- Subir y vincular documentos al workspace activo.
- Consultar al LLM en modo `chat` o `query`.
- Mostrar las fuentes RAG (chunks) que sustentan cada respuesta.

La app sigue un patron MVVM con separacion clara entre UI, logica de presentacion y acceso a API.

## 2) Diagrama simple de capas

```mermaid
flowchart TD
    UI["UI (Views XAML + Shell + StartupPage)"] --> VM["ViewModels"]
    VM --> SVC["Services (IAnythingLlmService / AnythingLlmService)"]
    SVC --> CORE["Core (Models + AppSettings)"]
    SVC --> API["AnythingLLM API (HTTP)"]
    CORE --> VM
```

## 3) Flujo de consulta (chat/query)

1. El usuario escribe un mensaje en `ChatPage` y pulsa enviar.
2. `ChatViewModel.SendMessageAsync()` valida workspace activo y construye la solicitud.
3. `AnythingLlmService.ChatAsync()` hace `POST /api/v1/workspace/{slug}/chat`.
4. AnythingLLM responde con texto y `sources` (chunks RAG).
5. El ViewModel agrega mensaje del asistente al historial con sus `Sources`.
6. El usuario puede pulsar "Ver fuentes" para abrir `ChunksPage` y revisar score + fragmentos.

## 4) Tecnologias usadas

- .NET 8 + .NET MAUI (Android, iOS, MacCatalyst, Windows).
- Patron MVVM con `CommunityToolkit.Mvvm`.
- `HttpClient` tipado por DI (`Microsoft.Extensions.Http`).
- Persistencia local:
  - `Preferences` para URL/system prompt.
  - `SecureStorage` para API key (con fallback en simulator).
- Navegacion por `Shell` (tabs: Workspaces, Documentos, Chat, Ajustes).
- Blazor Hybrid y MudBlazor estan en el proyecto, pero el flujo principal activo es XAML + MVVM.

