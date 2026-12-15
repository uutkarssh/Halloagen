# Development guide

## Prerequisites

- .NET 8 SDK (Windows for running the app; the solution also **cross-compiles on Linux/macOS** thanks to `EnableWindowsTargeting` in `Directory.Build.props` — useful for quick compile checks and running the four cross-platform test projects).
- Optional: Inno Setup 6+ to build the installer locally (`installer/Halloagen.iss`).

## Layout

```
src/Halloagen.Core      domain models, results, settings, logging, redaction, storage contracts
src/Halloagen.AI        IAIProvider, chat DTOs, capability detection, ModelRouter
src/Halloagen.Providers OpenAI-compatible / Anthropic / Gemini implementations
src/Halloagen.Security permission gate, secret store contract
src/Halloagen.Storage   SQLite database + repositories
src/Halloagen.Agent     engine, tool registry, argument validation, prompts, approval flow
src/Halloagen.Windows   P/Invoke interop (input, capture, UIA, Credential Manager, hotkeys)
src/Halloagen.ComputerUse  the 26 tools
src/Halloagen.Voice     System.Speech TTS + experimental STT
src/Halloagen.App       WPF application (UI, composition root)
tests/…                 five xUnit projects
```

## Common commands

```bash
dotnet restore
dotnet build -c Release
dotnet test                                  # all tests (Windows runner) — includes Windows-only suites
dotnet test tests/Halloagen.Core.Tests      # any OS: Core, AI, Providers, Agent
dotnet run --project src/Halloagen.App
dotnet publish src/Halloagen.App -c Release -r win-x64 --self-contained true -o dist/app
```

## Testing strategy

- **Cross-platform unit tests** (`Core.Tests`, `AI.Tests`, `Providers.Tests`, `Agent.Tests`) run on any OS. Provider tests mock HTTP with a fake `HttpMessageHandler`; no API keys are needed.
- **Windows-only tests** (`ComputerUse.Tests`) run on the CI windows runner: file tools against temp directories, Win64 struct layout checks for the SendInput P/Invoke, schema sanity. They never inject input or touch user folders.
- **CI** (`.github/workflows/ci.yml`) builds and tests the whole solution on `windows-latest` on every push/PR, and publishes a portable zip artifact on `main`.
- **Release** (`.github/workflows/release.yml`) on a `v*` tag: full build + tests, self-contained publish, Inno Setup installer, SHA-256 checksums, GitHub Release with the files.

## Adding a provider

1. Add a `ProviderTemplate` entry in `src/Halloagen.Core/ProviderModels.cs` (id, display name, kind, default base URL, key portal).
2. If it speaks the OpenAI Chat Completions protocol, nothing else is needed. Otherwise implement a new `HttpProviderBase` subclass following `AnthropicProvider` as the pattern (request mapping, response parse, SSE parse, error mapping) and wire it in `ProviderFactory`.
3. Extend `CapabilityHeuristics` if its model families have predictable capability names.
4. Add request/response tests in `tests/Halloagen.Providers.Tests` with a fake handler.

## Adding a tool

1. Create a class deriving from `ToolBase` in `src/Halloagen.ComputerUse` with `Name` (dotted lowercase), `Description` (what the model needs to decide when to call it), `Category`, `Risk` and a JSON schema via `Schema.Object(...)`.
2. Implement `ExecuteAsync(JsonElement args, ToolContext ctx)`; return `ToolResult.OkText/OkJson/Fail`; attach images when relevant.
3. Register it in `ComputerUseToolFactory.CreateRegistry`.
4. Add tests (argument validation, behavior on temp data). Destructive tools require `ToolRisk.Destructive` — the permission gate does the rest.

## Conventions

- Nullable reference types everywhere; warnings are kept low.
- No secrets in code, tests, logs or workflows. `SecretRedactor` guards log output.
- Every tool goes through validation + the permission gate; never call Windows interop directly from the agent.
- Docs stay in sync: feature status labels (Implemented / Partially implemented / Planned / Experimental) must reflect reality — see README.
