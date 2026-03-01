# Funcionamiento de RAG y score en la app

## 1) Flujo RAG en ConejoRag

1. El usuario sube un archivo en `Documentos`.
2. La app llama a `POST /api/v1/document/upload` para almacenar el archivo.
3. Luego vincula el documento al workspace con `POST /api/v1/workspace/{slug}/update-embeddings` (campo `adds`).
4. En chat/query, la app llama a `POST /api/v1/workspace/{slug}/chat`.
5. AnythingLLM devuelve respuesta y fuentes (`sources`) con chunks relevantes.
6. La app muestra esas fuentes en `ChunksPage`.

## 2) Que significa el score

El `score` es una puntuacion de relevancia semantica (normalmente en rango `0.0` a `1.0`) que entrega AnythingLLM por cada chunk recuperado.

- Score mas alto: chunk mas cercano a la consulta.
- Score mas bajo: chunk menos relevante.

Ejemplo practico:

- `0.29` indica relevancia moderada/baja frente a otros chunks potenciales.
- No implica "error"; solo una cercania semantica limitada para esa pregunta concreta.

## 3) Como se calcula en la aplicacion

La app **no calcula** ese score.

- `AnythingLlmService.ChatAsync()` mapea `ChatSourceDto.Score` a `ChunkResult.Score`.
- `ChunksPage` solo lo representa visualmente:
  - `ProgressBar.Progress = Score`
  - Texto formateado a 2 decimales (`{0:0.00}`)

No hay normalizacion adicional, ni reranking propio, ni post-procesado de score en cliente.

## 4) Implicaciones tecnicas

- Si cambia el modelo de embeddings o proveedor en AnythingLLM, el comportamiento del score puede variar.
- El score sirve para interpretar calidad relativa de recuperacion, no como metrica absoluta universal.
- Para mejorar scores en la practica:
  - Mejorar calidad/estructura de documentos.
  - Re-embed (Actualizar embeddings) tras cambios.
  - Ajustar modelo de embeddings y configuracion del servidor AnythingLLM.

