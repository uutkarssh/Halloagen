# Phase 0 audit

Date: 2025-12-16 · Auditor: development agent (this project's initial session).

## 1. Target repository audit

| Item | Finding |
| --- | --- |
| Repository | https://github.com/uutkarssh/Halloagen (public) |
| State on audit | 1 commit (`1b67918` "Initial commit"), a single placeholder file `README.md` containing `# Halloagen`. No branches besides `main`, no workflows, no code, no issues. |
| Conclusion | Nothing to preserve; the repository is greenfield. The initial README is replaced with the real one in this push. |

## 2. Reference project audit — Freefall

Reference: https://github.com/walidboulanouar/freefall (MIT license). Verified via its README and repository page.

What Freefall is (verified):

- A macOS voice + screen AI agent, written in Swift/SwiftUI (app) with a Python "brain" (src/freefall), macOS 14+ only.
- Multi-model: OpenAI, Anthropic, Gemini, OpenRouter, Ollama, LM Studio, vLLM or any OpenAI-compatible server, configured by the user.
- Streams the screen via ScreenCaptureKit (continuous, changed-frames-only) and voice, starts acting while the user is still talking, uses a fast "decision" model so the big model only plans.
- Push-to-talk hotkey, locally generated spoken replies, instant built-in commands that skip model calls, MCP server integration, a safety gate with confirmation for sensitive actions, and four operation modes (Dry-run, Background, Drive, Guide).
- Keys are stored in the macOS Keychain.

What Halloagen deliberately adopts (concepts only, no code — the code is Swift/Python and macOS-only):

- The provider-independent architecture with user-supplied keys in OS-protected storage (Windows Credential Manager instead of Keychain).
- The mode ladder (Observe/Assisted/Autonomous instead of Dry-run/Background/Drive/Guide) and the safety gate with approvals.
- The screen-understanding + act loop.

What Halloagen deliberately does differently:

- **No continuous screen capture.** Freefall streams the screen while idle; Halloagen captures only when a tool needs an image, per the low-end-hardware requirement. This changes the architecture from a frame stream to request-scoped capture.
- Windows-native equivalents: UI Automation (FlaUI/UIA3) instead of macOS Accessibility APIs, SendInput instead of CGEvent, GDI capture instead of ScreenCaptureKit.
- No MCP server, no background drive mode, no wake word in v0.1 — see ROADMAP.

## 3. Technology decisions

| Decision | Choice | Rationale |
| --- | --- | --- |
| ADO-01 | .NET 8 (LTS) + C# | Supported LTS, strong Windows integration, self-contained publishing (no runtime install for users). |
| ADO-02 | WPF (not WinUI 3) | Mature, lighter, simpler packaging via Inno Setup, better low-end behavior, no Windows SDK/MSIX coupling; WinUI 3 would add deployment weight. |
| ADO-03 | GDI (BitBlt/PrintWindow) capture for v0.1 | Works on all Windows 10/11 without WinRT ceremony; screenshots are on-demand, downscaled and compressed. Windows Graphics Capture is on the roadmap for window capture fidelity. |
| ADO-04 | UI Automation via FlaUI (UIA3) | Semantic interaction preferred over coordinates per requirements; FlaUI is MIT-licensed and maintained. |
| ADO-05 | SQLite via Microsoft.Data.Sqlite, hand-written repositories | Local, fast, zero-server; EF Core would add weight without benefit at this scale. |
| ADO-06 | API keys in Windows Credential Manager (advapi32) | Equivalent of macOS Keychain; never written to the database, config files or logs. |
| ADO-07 | Agent loop with tool whitelist + schema validation + permission gate | The model can only ever emit structured tool calls that pass validation and the permission gate; no arbitrary code execution exists in the app. |
| ADO-08 | Inno Setup per-user installer + self-contained publish | Ordinary users install without UAC, without .NET, without terminals. A portable zip is also produced. |
| ADO-09 | 10-project modular layout | Mirrors the requested structure; every concern (providers, agent, computer use, Windows interop, security, storage, voice, UI) is a small replaceable unit. |
| ADO-10 | Cross-platform build verification | `EnableWindowsTargeting` lets the whole solution (including WPF) compile on Linux during development; all non-Windows-only tests run locally; Windows behavior is verified by the CI runner and by end users. |

## 4. Risk register

| Risk | Mitigation |
| --- | --- |
| UIA trees differ per app; some apps expose little | Tools degrade gracefully with clear errors; vision fallback (screen.capture_window + vision model); documented limitation. |
| Model quality varies across providers | Capability detection + "Test connection"; planner without tool support is detected and messaged; permission gate protects regardless of model quality. |
| SendInput blocked by games/secure desktops | Errors surfaced to the model, which reports honestly; no crash. |
| Anthropic/Gemini wire-format drift | Providers isolated behind IAIProvider; covered by unit tests with recorded response shapes. |
| Untrusted content in tool outputs | Engine treats tool output as data; system prompt states it explicitly; test `UntrustedToolOutputIsNeverExecutedAsToolCalls` proves no execution path from output content. |
| Destructive actions | Risk classification + approval gate + max-steps guard + pause/cancel between steps; deletion is permanent by design (documented) and always asks. |

## 5. Milestone plan (phases as defined in the master prompt)

- Phase 1 (desktop foundation) — done in this release.
- Phase 2 (provider framework) — done for all three protocol families (8 integration targets).
- Phase 3 (computer-use foundation) — done (26 tools, permission gate).
- Phase 4 (agent & task engine) — done.
- Phase 5 (advanced: vision integration done; voice TTS done, STT experimental; model routing basic; wake word planned).
- Phase 6 (packaging & release) — done via GitHub Actions; installer built on the release workflow.
