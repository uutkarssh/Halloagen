# Project status

Living document; updated at the end of each milestone so work can continue across sessions.

## Milestone: v0.1.0 — full vertical slice (2025-12-16)

**Implemented (verified by local builds/tests where noted):**
- All 10 src projects + 5 test projects compile (`dotnet build` Debug & Release on .NET 8.0.428; WPF included via `EnableWindowsTargeting` on Linux).
- Local test results (this session, Linux runner): Core 33/33 · AI 14/14 · Providers 21/21 · Agent 25/25 — **93/93 passed**. ComputerUse.Tests (12 tests) target net8.0-windows and execute on the GitHub Actions Windows runner.
- App: chat UI with streaming bubbles, quick actions, model/mode chips, STOP button + Ctrl+Alt+Shift+X hotkey, automation indicator, Tasks page with live steps + history, Models page with provider CRUD + connection test + model fetch + role assignment, Permissions page with modes/toggles/activity log, Settings (theme, startup, voice, screenshot sizing, privacy, data deletion, about), floating mini-assistant, approval dialog, provider edit dialog.
- Engine: validated tool pipeline, permission gate, approvals, pause/resume/cancel, max-step guard, usage recording, conversation persistence.
- Providers: OpenAI-compatible (Z.ai, OpenAI, DeepSeek, OpenRouter, Ollama, LM Studio, custom), Anthropic, Gemini — streaming, tool calls, vision, model lists, error mapping (tests with fake HTTP).
- Windows interop: SendInput, GDI capture + resize/encode, EnumWindows/focus/state, FlaUI UIA3 inspect/click/set-text/read, Credential Manager CredWrite/CredRead/CredDelete, global hotkeys thread, Start Menu app launching, URL/folder opening.
- Security: permission matrix (mode × category × risk), redaction everywhere, keys only in Credential Manager.
- Storage: SQLite WAL schema v1 with repositories + tests.
- CI/CD: `ci.yml` (build+test on windows-latest, portable artifact on main), `release.yml` (tag → build/test/publish/Inno Setup/SHA-256/GitHub Release).
- Docs: README (honest feature table), ARCHITECTURE, INSTALLATION, DEVELOPMENT, SECURITY, PROVIDERS, ROADMAP, PHASE0_AUDIT, DEPENDENCIES, this file; CHANGELOG + RELEASE_NOTES.

**Files:** ~115 source/doc files under `src/`, `tests/`, `docs/`, `.github/workflows/`, `installer/`.

**Build:** local Debug+Release builds green for the full solution.

**GitHub (verified 2025-12-16):**
- `main` at `ea4428b`; 7 commits; repository contains 129 tracked files (~9,400 lines of C#, ~1,100 lines of XAML).
- CI run on the final commit: **success** (build + 106 tests on the windows-latest runner; 0 failures).
- Release workflow run for tag `v0.1.0`: **success**. GitHub Release https://github.com/uutkarssh/Halloagen/releases/tag/v0.1.0 is live with:
  - `Halloagen-Setup-0.1.0-x64.exe` (48.4 MB, Inno Setup, per-user, self-contained .NET 8)
  - `Halloagen-0.1.0-portable-win-x64.zip` (65.3 MB)
  - `SHA256SUMS.txt` with real SHA-256 checksums for both files.
- Secret scan of the full commit history: no tokens or keys were ever committed.

**Known issues / limitations (honest):**
- Runtime Windows behavior (installer UX, UIA in real apps, hotkeys) was compile-verified and CI-tested, not manually exercised on a physical Windows machine in this session — the first release is labeled accordingly; feedback welcome.
- Voice recognition is experimental (Windows desktop recognizer); delete is permanent (always asks); PDF reading not yet supported; browser automation is accessibility-based (no CDP/Playwright yet).
- No code signing yet (SmartScreen warning on first install is expected).
- Anthropic/Gemini request formats verified against documented wire shapes with recorded fixtures; live-API quirks will be handled in patch releases.

**Next milestone (proposed):** real-Windows hardening pass driven by user feedback, PDF reading, Recycle-Bin delete, browser page automation, conversation context compression.
