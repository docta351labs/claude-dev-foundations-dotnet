# Chapter 2: Four Parts to Every Call, and Three Places It Breaks

- **Domain 2 — Applications and Integration (20%)** · Skill `2.4 Integration Resilience`

## Key Concepts
1. **The 4 parts of a call**: `Address` (`POST /v1/messages`), `Headers` (`x-api-key`, `anthropic-version`, `content-type`), `Body` (JSON), and `Response` (status + headers + body).
2. **Official SDK vs. manual HTTP**: the SDK handles headers, paginated iterators, `RequestID`, TCP keep-alive, and automatic retries (2 by default for connection errors, `408`, `409`, `429`, `>=500`). Configurable via `.WithOptions(o => o with { MaxRetries = ... })`.
3. **3 failure seams**:
   - **Integration (`400`, `401`, `402`, `403`, `404`, `413`)**: deterministic; fix at the source.
   - **Transport (`408`, `409`, `429`, `500`, `504`, `529`)**: transient; retry with bounded backoff and `Retry-After` (except `429` from a spend cap with no `Retry-After`).
   - **Output (`200` with `stop_reason: refusal` or mid-stream error)**: inspect the body and fall back to another model on `refusal`.

## What `Chapter02Example.cs` Does
- Configures per-request `MaxRetries` using `.WithOptions(opts => opts with { MaxRetries = maxRetries })`.
- Catches typed exceptions from `Anthropic.Exceptions` (`AnthropicRateLimitException`, `AnthropicBadRequestException`, `AnthropicUnauthorizedException`, `AnthropicOverloadedException`, `AnthropicApiException`).
- Implements `ClassifyFailure` covering `409`, `429` with/without `Retry-After`, and `200 refusal`.
