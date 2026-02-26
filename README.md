# ConejoRag
**Un frontend MAUI moderno para sistemas RAG** que integra **AnythingLLM** + **LM Studio** en una aplicación multiplataforma intuitiva.

![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet) ![MAUI](https://img.shields.io/badge/MAUI-2024-512BD4?logo=dotnet) ![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp) ![License: MIT](https://img.shields.io/badge/License-MIT-green)

---

## 📋 Descripción

**ConejoRag** es una aplicación cliente multiplataforma que proporciona una interfaz moderna y completa para trabajar con sistemas de **Retrieval-Augmented Generation (RAG)**. Permite:

- 🔄 Crear y gestionar **workspaces** independientes
- 📄 Subir y procesar **documentos** con embeddings
- 💬 Interactuar en **modo conversación** con historial persistente
- 🔍 Realizar **consultas RAG** contra la base de documentos
- ⚙️ Configurar **system prompts** personalizados
- 📊 Visualizar **chunks de contexto** con scores de relevancia
- 👁️ Soporte para **análisis de imágenes** (modelos multimodales)
- 🔐 **Almacenamiento seguro** de credenciales

### Arquitectura

- **Backend**: AnythingLLM (local) + LM Studio (inferencia local)
- **Frontend**: .NET MAUI con Blazor Hybrid
- **Patrones**: MVVM + Inyección de Dependencias
- **Plataformas**: Windows, macOS, iOS, Android, Tizen

---

## 🏗️ Estructura del Proyecto

```
ConejoRag/
├── ConejoRag.sln                           # Solución Visual Studio
│
├── ConejoRag.Core/                         # Librería compartida (.NET Standard)
│   ├── Models/
│   │   ├── AppSettings.cs                  # Configuración de la app
│   │   ├── ChatMessage.cs                  # Modelo de mensaje
│   │   ├── Workspace.cs                    # Workspace RAG
│   │   ├── RagDocument.cs                  # Documento en RAG
│   │   └── ChunkResult.cs                  # Chunk de contexto con score
│   └── Services/
│       ├── IAnythingLlmService.cs          # Interfaz del servicio
│       └── AnythingLlmService.cs           # Implementación HTTP
│
├── ConejoRag/                              # Aplicación MAUI principal
│   ├── ViewModels/
│   │   ├── WorkspacesViewModel.cs          # Gestión de workspaces
│   │   ├── DocumentsViewModel.cs           # Subida y gestión de documentos
│   │   ├── ChatViewModel.cs                # Lógica de chat/query
│   │   └── SettingsViewModel.cs            # Configuración de la aplicación
│   │
│   ├── Views/
│   │   ├── WorkspacesPage.xaml[.cs]        # Página de workspaces
│   │   ├── DocumentsPage.xaml[.cs]         # Página de documentos
│   │   ├── ChatPage.xaml[.cs]              # Página de chat
│   │   ├── ChunksPage.xaml[.cs]            # Visualización de chunks
│   │   └── SettingsPage.xaml[.cs]          # Página de ajustes
│   │
│   ├── Components/                         # Componentes Blazor Hybrid
│   │   ├── Routes.razor
│   │   ├── Layout/
│   │   │   ├── MainLayout.razor
│   │   │   └── NavMenu.razor
│   │   └── Pages/
│   │       ├── Chat.razor
│   │       ├── Documents.razor
│   │       ├── Workspaces.razor
│   │       └── Settings.razor
│   │
│   ├── Converters/
│   │   └── InverseBoolConverter.cs         # Conversor XAML para booleans inversos
│   │
│   ├── Resources/
│   │   ├── AppIcon/                        # Iconos de la aplicación
│   │   ├── Fonts/                          # Fuentes personalizadas
│   │   ├── Images/                         # Imágenes
│   │   └── Splash/                         # Pantalla de carga
│   │
│   ├── Platforms/
│   │   ├── Android/                        # Configuración Android
│   │   ├── iOS/                            # Configuración iOS
│   │   ├── MacCatalyst/                    # Configuración macOS Catalyst
│   │   ├── Windows/                        # Configuración Windows
│   │   └── Tizen/                          # Configuración Tizen
│   │
│   ├── wwwroot/                            # Assets para Blazor Hybrid
│   ├── MauiProgram.cs                      # Configuración de MAUI y DI
│   ├── App.xaml[.cs]                       # Aplicación principal
│   ├── AppShell.xaml[.cs]                  # Shell de navegación
│   └── ConejoRag.csproj
│
├── ConejoRag.sln
├── global.json                             # Versión global de .NET SDK
└── README.md
```

---

## ⚙️ Requisitos Previos

### Sistema

- **macOS 11.0+** (recomendado para desarrollo) o **Windows 10/11**
- **.NET 8.0 SDK** ([descargar](https://dotnet.microsoft.com/download/dotnet/8.0))
- **JetBrains Rider** (recomendado) o **Visual Studio 2022+**

### Backend

1. **AnythingLLM** ejecutándose localmente
   - Descarga: https://anythingllm.com
   - Configuración recomendada: `http://localhost:3001`
   - API Key: generar desde la interfaz de AnythingLLM

2. **LM Studio** con modelo instalado
   - Descarga: https://lmstudio.ai
   - Modelo recomendado: Qwen3-VL (capacidades multimodales)
   - Modelo alternativo: Llama 2, Mistral, etc.

---

## 🚀 Inicio Rápido

### 1. Clonar el repositorio

```bash
git clone <repository-url>
cd ConejoRag
```

### 2. Restaurar dependencias

```bash
dotnet restore
```

### 3. Compilar la solución

```bash
dotnet build
```

### 4. Ejecutar la aplicación

**Opción A - Desde IDE**
- Abrir `ConejoRag.sln` en Rider/Visual Studio
- Seleccionar plataforma objetivo (ej: `net8.0-maccatalyst`)
- Pulsar `Run` (F5)

**Opción B - Desde terminal**

```bash
# macOS Catalyst
dotnet run -f net8.0-maccatalyst -c Debug

# iOS Simulator
dotnet run -f net8.0-ios -c Debug

# Android Emulator
dotnet run -f net8.0-android -c Debug
```

### 5. Configurar en primera carga

1. Navegar a **Settings** (⚙️)
2. Ingresar:
   - **AnythingLLM URL**: `http://localhost:3001`
   - **API Key**: (obtener de AnythingLLM)
3. Probar conexión (Test Connection)
4. Volver a **Workspaces**

---

## 🎯 Flujo de Uso

### Crear un Workspace

1. Ir a **Workspaces**
2. Pulsar "➕ New Workspace"
3. Ingresar nombre y system prompt (opcional)
4. Confirmar

### Subir Documentos

1. Ir a **Documents**
2. Seleccionar workspace activo
3. Pulsar "📤 Upload Document"
4. Seleccionar archivo (PDF, TXT, DOCX, etc.)
5. El documento se cargará y embeddeará automáticamente

### Chatear (Conversación)

1. Ir a **Chat**
2. Asegurarse que **Mode** = "Chat"
3. Escribir pregunta
4. Pulsar "Enviar" (⏎)
5. Ver respuesta + chunks relacionados

### Consultar (Query)

1. Ir a **Chat**
2. Cambiar **Mode** = "Query"
3. Escribir consulta (sin historial previo)
4. Ver respuesta con contexto fresco

### Visualizar Chunks

1. En la respuesta de chat, pulsar "📊 View Sources"
2. Ver tabla de chunks con:
   - Contenido del chunk
   - Score de relevancia
   - Documento origen

---

## 🛠️ Desarrollo

### Estructura MVVM

El proyecto sigue el patrón **MVVM** con `CommunityToolkit.Mvvm`:

```
View (XAML)
  ↓ binding
ViewModel (Command, Observable Properties)
  ↓ inyección
Service (IAnythingLlmService)
  ↓ HTTP
AnythingLLM API
```

### Ejemplo: Crear un nuevo ViewModel

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConejoRag.Core.Services;

namespace ConejoRag.ViewModels;

public partial class ExampleViewModel : ObservableObject
{
    private readonly IAnythingLlmService _service;

    [ObservableProperty]
    private string message = "Hola";

    [RelayCommand]
    private async Task SendMessage()
    {
        // Lógica aquí
    }

    public ExampleViewModel(IAnythingLlmService service)
    {
        _service = service;
    }
}
```

### Inyección de Dependencias

Configurada en [MauiProgram.cs](ConejoRag/MauiProgram.cs):

```csharp
builder.Services.AddSingleton<AppSettings>();
builder.Services.AddHttpClient<IAnythingLlmService, AnythingLlmService>();
builder.Services.AddTransient<ChatViewModel>();
```

### NuGet Principal

| Paquete | Versión | Uso |
|---------|---------|-----|
| `Microsoft.Maui.Controls` | 8.0+ | Framework MAUI |
| `Microsoft.Maui.Controls.Hosting` | 8.0+ | Hosting MAUI |
| `CommunityToolkit.Mvvm` | 8.2+ | MVVM + observables |
| `MudBlazor` | 7.0+ | Componentes Blazor |

Instalar: `dotnet add package <NuGuET>`

---

## 🔒 Seguridad

### Almacenamiento de Credenciales

- **API Key**: Se almacena en `SecureStorage` (Keychain en macOS, Credential Manager en Windows)
- **URL y otros datos**: Se guardan en `Preferences` (.plist en macOS, SharedPreferences en Android)

Véase [App.xaml.cs](ConejoRag/App.xaml.cs) para detalles.

### HTTPS

- La app soporta HTTPS automáticamente
- En desarrollo local (HTTP sin TLS), la plataforma permite conexiones inseguras

---

## 📱 Plataformas Soportadas

| Plataforma | Estado | Framework |
|-----------|--------|-----------|
| **macOS Catalyst** | ✅ Activo | net8.0-maccatalyst |
| **iOS** | ✅ Activo | net8.0-ios |
| **Android** | ⚠️ Compilable | net8.0-android |
| **Windows** | ⚠️ Compilable | net8.0-windows |
| **Tizen** | ⚠️ Compilable | net8.0-tizen |

> **Nota**: Se ha testeado principalmente en macOS e iOS. Android depende del emulador disponible.

---

## 🐛 Troubleshooting

### "Connection refused" en AnythingLLM

1. Verificar que AnythingLLM está corriendo: `http://localhost:3001`
2. Abrir `Settings` → verificar URL y API Key
3. Pulsar "Test Connection"
4. Revisar logs en AnythingLLM

### Documentos no se embedden

1. Asegurarse que LM Studio está activo
2. Verificar que AnythingLLM "ve" el modelo en Settings
3. En Documents, pulsar "🔄 Update Embeddings"

### Pantalla en blanco al abrir

1. Revisar `StartupPage.cs` y logs de inicialización
2. Verificar que `SecureStorage` no está siendo bloqueado
3. En iOS: revisar permisos en Info.plist

### App se crashea en iOS Simulator

1. Limpiar: `dotnet clean`
2. Borrar caché de build: `rm -rf bin obj`
3. Reconstruir: `dotnet build -f net8.0-ios`

---

## 📚 Documentación Adicional

- [BRIEFING_CONEJORAG.md](BRIEFING_CONEJORAG.md) - Especificación técnica y requisitos académicos
- [AnythingLLM API Docs](https://github.com/Mintplex-Labs/anything-llm/tree/master/server/api)
- [.NET MAUI Docs](https://learn.microsoft.com/es-es/dotnet/maui)

---

## 🤝 Contribuir

1. Crear rama: `git checkout -b feature/nueva-funcionalidad`
2. Hacer cambios y testear en múltiples plataformas
3. Commit: `git commit -am 'Descripción clara'`
4. Push: `git push origin feature/nueva-funcionalidad`
5. Abrir Pull Request

---

## 📜 Licencia

Este proyecto está bajo licencia **MIT**. Véase [LICENSE](LICENSE) para detalles.

---

## 👤 Autor

**b0rjen** (Alumno TAREA 5)
- Email: contribuciones@example.com
- GitHub: [@b0rjen](https://github.com/b0rjen)

---

## 📞 Soporte

Para reportar bugs o sugerir mejoras:
1. Abrir un **Issue** en GitHub
2. Incluir descripción, pasos para reproducir y versión de .NET
3. Adjuntar logs (Console output o archivos de log)

---

**Última actualización**: Febrero 2026
**Versión**: 1.0.0