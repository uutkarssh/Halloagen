# Changelog

## 0.1.2 (2026-12-16)

Brand identity pass.

### Changed
- The app, installer, desktop and Start Menu shortcuts now use the real Halloagen
  brand mark (yellow square, black asterisk) as their icon at all Windows sizes
  (16–256 px). Previously a placeholder icon.

## 0.1.1 (2026-12-16)

Startup reliability fix for first-run machines.

### Fixed
- App could run invisibly (no taskbar entry, no window) while holding its single-instance lock, so
  every later launch showed only "Halloagen is already running" and nothing opened. Launching the
  app again now signals the running instance to bring its window to the front.
- A startup exception no longer leaves a headless background process: the app exits with a clear
  error message if the main window cannot be created.
- Startup watchdog: if the main window has not appeared within 45 seconds (for example while
  antivirus scans the fresh download), the app exits with a crash report instead of ghosting.
- The "floating assistant" toggle in Settings now actually gates the Ctrl+Alt+H floating window;
  previously the toggle had no effect and the "already running" dialog pointed users to a feature
  that is off by default.
- The "already running" dialog now explains the recovery path (Task Manager → End task → start
  again) when the window cannot be activated.

## 0.1.0 (2025-12-16)

First public release.

### Added
- WPF desktop app with Home (chat), Tasks, Models, Permissions and Settings sections, dark and light themes, floating mini-assistant.
- Multi-provider AI layer: OpenAI-compatible (covers Z.ai GLM, OpenAI, DeepSeek, OpenRouter, Ollama, LM Studio, custom endpoints), Anthropic Messages API, Google Gemini — each with streaming, tool calling and vision support where the API provides them.
- API keys stored in Windows Credential Manager; redaction of key-like strings in all logs.
- Agent engine with a controlled tool pipeline: argument schema validation, permission gate, approval dialogs, pause/resume/cancel, max-step guard, per-step activity log and task history.
- 26 computer-use tools: screen capture (GDI) with vision description, window management, UI Automation inspect/click/set-text/read, keyboard and mouse (SendInput), clipboard, file search/read/write/move/rename/delete, Start Menu app launch, folder open, browser open.
- Three execution modes (Observe / Assisted / Autonomous) and per-category permissions with always-on sensitive-action confirmation.
- Local SQLite storage for conversations, tasks, usage and settings.
- Optional voice: push-to-talk recognition (experimental) and local text-to-speech.
- GitHub Actions CI (build + full test suite on a Windows runner) and Release workflow (self-contained publish, Inno Setup installer, checksums, GitHub Release).
- 106 automated tests across five test projects.
