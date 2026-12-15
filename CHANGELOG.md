# Changelog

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
