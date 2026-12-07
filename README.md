# ConejoRag

Cliente MAUI para trabajar con AnythingLLM en modo RAG: workspaces, documentos y chat.

## Funcionalidades

- Gestion de workspaces (crear, listar, eliminar, seleccionar activo).
- Gestion de documentos del workspace activo:
  - Subir documento.
  - Actualizar embeddings.
  - Quitar un documento.
  - Quitar todos los documentos del workspace.
- Chat con AnythingLLM en dos modos:
  - `Chat` (con contexto de sesion).
  - `Query` (consulta aislada).
- Visualizacion de fuentes RAG (chunks + score).
- Ajustes de conexion (URL, API Key, system prompt) con test de conexion.

## Requisitos

- .NET 10 SDK con el workload de MAUI (`dotnet workload install maui`).
- AnythingLLM levantado y accesible por red.
- Un proveedor de LLM configurado en AnythingLLM (por ejemplo LM Studio).

## Puesta en marcha

1. Levanta AnythingLLM.
2. Verifica que responde en navegador:
   - Ejemplo local en Mac: `http://localhost:3001`
   - Si pruebas desde simulador/dispositivo iOS, normalmente debes usar la IP del Mac, por ejemplo: `http://192.168.1.50:3001`
3. Copia tu API Key de AnythingLLM.
4. Arranca la app:

```bash
dotnet run -f net10.0-maccatalyst
```

Opcional:

```bash
dotnet run -f net10.0-ios
dotnet run -f net10.0-android
```

## Modo de uso recomendado

1. Abre `Ajustes`.
2. Configura:
   - URL de AnythingLLM.
   - API Key.
   - (Opcional) System prompt.
3. Pulsa `Test conexion` y luego `Guardar`.
4. Ve a `Workspaces`:
   - Crea uno nuevo si no existe.
   - Seleccionalo como activo.
5. Ve a `Documentos`:
   - `Subir documento` para cargar archivos.
   - `Actualizar embeddings` si quieres forzar reindexado.
   - `Borrar todos` si quieres vaciar el workspace.
6. Ve a `Chat`:
   - Haz preguntas sobre tus documentos.
   - Pulsa `Ver fuentes` para inspeccionar chunks y score.

## Problemas comunes

- Error de conexion con `localhost` o `::1` en iOS simulator:
  - Usa la IP LAN del Mac en la URL (no `localhost`).
- El documento parece subido pero no aparece en lista:
  - Pulsa `Actualizar embeddings` y recarga la vista de `Documentos`.
- El clip en chat no sustituye RAG de documentos:
  - Es para adjuntar imagenes al mensaje (si el modelo es multimodal).

## Documentacion tecnica

- [Arquitectura general](./docs/01-arquitectura-general.md)
- [Integracion AnythingLLM](./docs/02-integracion-anythingllm.md)
- [RAG y score](./docs/03-funcionamiento-rag-score.md)
- [Guia tecnica del codigo](./docs/04-guia-tecnica-codigo.md)
