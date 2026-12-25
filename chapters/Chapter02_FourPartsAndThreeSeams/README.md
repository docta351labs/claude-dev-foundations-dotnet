# Capítulo 2: Cuatro partes en cada llamada y tres puntos donde se rompe

- **Dominio 2 — Applications and Integration (20%)** · Skill `2.4 Integration Resilience`

## Conceptos clave
1. **Las 4 partes de la llamada**: `Address` (`POST /v1/messages`), `Headers` (`x-api-key`, `anthropic-version`, `content-type`), `Body` (JSON), y `Response` (status + headers + cuerpo).
2. **SDK oficial vs HTTP manual**: el SDK gestiona cabeceras, iteradores paginados, `RequestID`, TCP keep-alive y reintentos automáticos (2 por defecto sobre errores de conexión, `408`, `409`, `429`, `>=500`). Configurable con `.WithOptions(o => o with { MaxRetries = ... })`.
3. **3 costuras de fallo**:
   - **Integration (`400`, `401`, `402`, `403`, `404`, `413`)**: deterministas, reparar en origen.
   - **Transport (`408`, `409`, `429`, `500`, `504`, `529`)**: transitorios, reintentar con backoff acotado y `Retry-After` (salvo `429` por spend cap sin `Retry-After`).
   - **Output (`200` con `stop_reason: refusal` o error dentro de un stream)**: validar el cuerpo y redirigir a otro modelo si hay `refusal`.

## Qué hace `Chapter02Example.cs`
- Configura `MaxRetries` por petición usando `.WithOptions(opts => opts with { MaxRetries = maxRetries })`.
- Captura excepciones tipadas de `Anthropic.Exceptions` (`AnthropicRateLimitException`, `AnthropicBadRequestException`, `AnthropicUnauthorizedException`, `AnthropicOverloadedException`, `AnthropicApiException`).
- Implementa `ClassifyFailure` cubriendo `409`, `429` con/sin `Retry-After` y `200 refusal`.
