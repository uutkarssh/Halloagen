# AI providers

Halloagen is provider-independent: it speaks three wire protocols that cover eight integration
targets. You bring the API key; keys are stored in Windows Credential Manager and never leave the
machine except inside the provider's own HTTPS request.

| Template | Protocol | Default endpoint | Key portal | Notes |
| --- | --- | --- | --- | --- |
| Z.ai (GLM) | OpenAI-compatible | `https://api.z.ai/api/paas/v4` | z.ai/manage-apikey | GLM models through the OpenAI-compatible chat completions endpoint. |
| OpenAI | OpenAI-compatible | `https://api.openai.com/v1` | platform.openai.com/api-keys | GPT families. |
| Anthropic | Anthropic Messages | `https://api.anthropic.com` | console.anthropic.com | Claude families, native Messages API. |
| Google Gemini | Gemini v1beta | `https://generativelanguage.googleapis.com` | aistudio.google.com/apikey | Gemini families, native Generative Language API. |
| DeepSeek | OpenAI-compatible | `https://api.deepseek.com/v1` | platform.deepseek.com | |
| OpenRouter | OpenAI-compatible | `https://openrouter.ai/api/v1` | openrouter.ai/keys | Many vendors behind one endpoint. |
| Ollama (local) | OpenAI-compatible | `http://localhost:11434/v1` | — | No key needed. Start Ollama first. |
| LM Studio (local) | OpenAI-compatible | `http://localhost:1234/v1` | — | No key needed. |
| Custom | OpenAI-compatible | yours | — | Any OpenAI-compatible server (vLLM, LiteLLM proxies…). |

## Supported features per provider

All three implementations handle: chat, streaming (SSE), tool/function calling, vision images,
model listing, usage tokens where the API reports them, and mapped errors (invalid key, rate limit
with retry-after, context overflow, invalid model, server trouble).

Protocol notes:

- **OpenAI-compatible** sends `tools` + `tool_calls`, images as `image_url` data URLs, and reads
  streaming `delta.content` / `delta.tool_calls` (argument fragments are reassembled).
- **Anthropic** uses `x-api-key` + `anthropic-version: 2023-06-01`, `tool_use`/`tool_result` blocks,
  and merges consecutive tool results into single user turns (required by the Messages API).
- **Gemini** uses `x-goog-api-key`, `functionDeclarations`/`functionCall`/`functionResponse`;
  dotted tool names (`files.search`) are sanitized to `files_search` on the wire and mapped back.

## Roles

- **Planner** — must support tool calling to drive tasks. If it doesn't, chat still works and the
  assistant tells the user computer actions were unavailable.
- **Vision** — a model that accepts images; required by screen understanding tools.
- **Lightweight (optional)** — used for short questions when *auto-routing* is enabled. Without it,
  the planner handles everything. Providers are never switched silently: auto-routing is explicit
  user configuration.

## Capability detection honesty

Capabilities are inferred from model naming conventions and shown as assumptions; "Test
connection" verifies the endpoint, key and model visibility. Unknown models default to conservative
(no vision / no tools) so nothing fails silently at runtime — the assistant states limitations instead.

## Cost & usage

Token usage is recorded per request when the provider reports it; Settings shows the monthly total
and warns when the optional user budget is exceeded. Auto-routing to a cheap model is the main
cost lever.
