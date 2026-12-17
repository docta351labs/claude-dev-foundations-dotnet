# Chapter 3: Messages, Streaming, Batches: Who Is Waiting Decides

- **Domain 2 — Applications and Integration (20%)** · Skill `2.1 Messages API Mechanics`

## Key Concepts
1. **Who is waiting decides**:
   - Human watching the cursor → **Streaming SSE** (`CreateStreaming`).
   - Service waiting synchronously → **Synchronous Messages** (`Create`).
   - High-volume batch work with no live caller → **Message Batches API** (50% discount, 24h expiration, correlated by `custom_id`).
2. **Stateless + late `System`**: every call sends the full conversation history. Newer models support adding `SystemMessageParam` after a `user` turn to inject rules without invalidating the cached prefix.
3. **`stop_reason`**: 7 values grouped into 4 caller obligations (`end_turn`/`stop_sequence`, `tool_use`/`pause_turn`, `max_tokens`/`model_context_window_exceeded`, `refusal`).
4. **Streaming SSE**: `message_start` (`stop_reason = null`) → `content_block_*` → `message_delta` (`stop_reason` and `usage`) → `message_stop`. Streaming does not reduce total generation time; it avoids timeouts and improves perceived responsiveness.
5. **Batches API**: rejects `stream` and `fast mode`; results arrive out of order as JSONL and are matched via `custom_id`.

## What `Chapter03Example.cs` Does
- Implements `IStreamingChapterExample` to emit live SSE events to the React frontend (`/api/chapters/3/stream`).
- Demonstrates constructing `BatchCreateParams` and joining out-of-order results by `custom_id`.
