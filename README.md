# Halloagen

**A Windows-native AI computer-use assistant.** Describe a task in plain language — *"open my
Downloads folder, find the PDF with my school timetable, summarize it and save the summary"* — and
Halloagen plans it, asks permission when needed, executes it with Windows-native tools, and reports
the result. You bring your own model and API key; the app is not locked to any provider.

[![CI](https://github.com/uutkarssh/Halloagen/actions/workflows/ci.yml/badge.svg)](https://github.com/uutkarssh/Halloagen/actions/workflows/ci.yml)
[![Release](https://github.com/uutkarssh/Halloagen/actions/workflows/release.yml/badge.svg)](https://github.com/uutkarssh/Halloagen/actions/workflows/release.yml)

> Status: **v0.1.0 — first public release.** Windows 10 64-bit and Windows 11. Install from
> [Releases](https://github.com/uutkarssh/Halloagen/releases) — no admin rights, no .NET install,
> no terminal needed. This is a young project: read the honest limitation list below.

## What it does

- **Chat that can act.** The same box answers questions and runs multi-step tasks on your PC —
  every step visible, pauseable (Pause/Resume), cancellable (STOP button or the global
  **Ctrl+Alt+Shift+X** hotkey).
- **Real Windows interaction**, preferring semantic **UI Automation** (inspect controls, click by
  name/automation-id, fill text fields) over coordinate guessing; keyboard/mouse via `SendInput`
  exist as fallbacks. On-demand **screen capture** (GDI) with downscaled/compressed screenshots sent
  only to your configured **vision model** — never a continuous stream.
- **Files and apps:** search, read (text formats), create/write (never silently overwriting),
  move/rename/delete (destructive actions always ask first), launch Start Menu apps, open folders
  and sites in your browser.
- **Three execution modes:** Observe (look & answer only) · Assisted (acts, asks before risky steps)
  · Autonomous (low-risk sequences flow; destructive/sensitive actions still ask).
- **Providers:** Z.ai (GLM), OpenAI, Anthropic, Google Gemini, DeepSeek, OpenRouter,
  Ollama/LM Studio (local), and custom OpenAI-compatible endpoints — with streaming, tool calling,
  vision and connection tests.
- **Keys in Windows Credential Manager** — never in the database, never in logs.
- **Optional voice:** push-to-talk input (experimental, Windows recognizer) and local
  text-to-speech replies that work offline.
- **Privacy-first:** all data local (`%LOCALAPPDATA%\Halloagen`); nothing is uploaded silently;
  there is no Halloagen cloud.
- **Low-end friendly:** ~150 MB installed, self-contained runtime, no background AI processes, no
  continuous capture; animations/voice/floating window are all optional.

## Feature status (honest)

| Feature | Status |
| --- | --- |
| WPF UI (Home/Tasks/Models/Permissions/Settings, dark+light, floating assistant) | Implemented |
| Multi-provider chat + streaming + tool calling + vision | Implemented |
| API keys in Credential Manager + redaction in logs | Implemented |
| Agent engine: validation, permission gate, approvals, pause/resume/cancel, history | Implemented |
| 26 computer-use tools (screen/UIA/input/files/apps/browser/clipboard) | Implemented |
| Installer (Inno Setup, per-user, self-contained) + portable zip via GitHub Actions | Implemented |
| Automated tests (106 across 5 projects; CI on a Windows runner) | Implemented |
| Voice input (push-to-talk via Windows recognizer) | Experimental |
| Reading PDF/Office documents | Planned (text formats only today) |
| Deep browser automation (scroll, tabs, form flows), wake word, MCP server | Planned |

## Quick start

1. Install from [Releases](https://github.com/uutkarssh/Halloagen/releases) (or see
   [docs/INSTALLATION.md](docs/INSTALLATION.md)).
2. **Models → Add provider** — choose e.g. Z.ai (GLM), OpenAI, Anthropic or Gemini; paste your API
   key; **Fetch model list**; **Test connection**; save; assign the **Planner** (and **Vision**) roles.
3. Ask away: *“Describe my screen.”* · *“What windows are open?”* · *“Open my Downloads folder.”*
4. Tune the **Permissions** page to your comfort level (defaults are conservative).

## Safety & privacy in one minute

The model never executes arbitrary code — it can only emit structured tool calls that are
schema-validated and permission-gated. Destructive/sensitive actions always require an explicit
approval dialog. Text found in files, screenshots and web pages is treated as untrusted data, never
instructions. Microphone off by default; diagnostic logging off by default; delete-all controls for
conversations, task history and stored keys in Settings. More: [docs/SECURITY.md](docs/SECURITY.md).

## Development

.NET 8 / C# / WPF, 10-project modular architecture, SQLite, xUnit (106 tests), GitHub Actions CI +
release workflows. The solution cross-compiles on Linux and the four cross-platform test projects
run anywhere; Windows behavior is tested by the CI runner.

```powershell
git clone https://github.com/uutkarssh/Halloagen
cd Halloagen
dotnet restore && dotnet build -c Release
dotnet test
dotnet run --project src/Halloagen.App
```

Docs: [ARCHITECTURE](docs/ARCHITECTURE.md) · [PROVIDERS](docs/PROVIDERS.md) ·
[INSTALLATION](docs/INSTALLATION.md) · [DEVELOPMENT](docs/DEVELOPMENT.md) ·
[SECURITY](docs/SECURITY.md) · [ROADMAP](docs/ROADMAP.md) · [STATUS](docs/PROJECT_STATUS.md) ·
[DEPENDENCIES](docs/DEPENDENCIES.md)

## Marketing website

The source of the marketing site lives in [`website/`](website/) — Next.js 16 + Tailwind CSS 4,
Swiss/neo-brutalist boxed-grid design. Run it locally:

```powershell
cd website
npm install
npm run dev
```

## Credits & license

- MIT license — see [LICENSE](LICENSE).
- Architecture inspired by **[Freefall](https://github.com/walidboulanouar/freefall)** (MIT), a
  macOS computer-use agent: provider independence, OS-protected keys and a safety gate are the
  concepts we ported to Windows. No Freefall code is used; this is an independent C# implementation.

> Warning: computer-use agents can act on your machine. Halloagen gates every action and asks
> before anything destructive, but always review what you approve, as you would for a human operator.
