# Capítulo 3: Mensajes, streaming y lotes: decide quién está esperando

- **Dominio 2 — Applications and Integration (20%)** · Skill `2.1 Messages API Mechanics`

## Conceptos clave
1. **Who is waiting decides**:
   - Persona mirando el cursor → **Streaming SSE** (`CreateStreaming`).
   - Servicio esperando respuesta → **Messages síncrono** (`Create`).
   - Trabajo masivo sin espera individual → **Message Batches API** (50% descuento, expiración 24h, correlación por `custom_id`).
2. **Stateless + System tardío**: cada llamada envía el historial completo. En modelos nuevos se puede incluir `SystemMessageParam` tras un turno `user` para añadir reglas sin invalidar el prefijo en caché.
3. **`stop_reason`**: 7 valores agrupados en 4 obligaciones (`end_turn`/`stop_sequence`, `tool_use`/`pause_turn`, `max_tokens`/`model_context_window_exceeded`, `refusal`).
4. **Streaming SSE**: `message_start` (con `stop_reason = null`) → `content_block_*` → `message_delta` (con `stop_reason` y `usage`) → `message_stop`. No acelera el tiempo total; evita timeouts y mejora percepción visual.
5. **Batches API**: rechaza `stream` y `fast mode`; resultados llegan desordenados en JSONL y se unen por `custom_id`.

## Qué hace `Chapter03Example.cs`
- Implementa `IStreamingChapterExample` para emitir eventos SSE reales hacia el frontend React (`/api/chapters/3/stream`).
- Muestra cómo construir `BatchCreateParams` y unir resultados desordenados por `custom_id`.
