# Halloagen v0.1.0 — first public release

Halloagen is a Windows-native AI computer-use assistant: describe a task in plain language, and the
assistant plans it, asks for permission when needed, executes it with Windows-native tools
(UI Automation, SendInput, GDI screen capture, file system) and reports the result.

## Highlights

- **Bring your own model.** Works with Z.ai (GLM), OpenAI, Anthropic, Google Gemini, DeepSeek,
  OpenRouter, Ollama / LM Studio (local) and any OpenAI-compatible endpoint. API keys are stored in
  Windows Credential Manager — never in files, never in logs.
- **Three execution modes.** Observe (look and answer only), Assisted (acts with approvals at risky
  steps) and Autonomous (low-risk sequences run, destructive actions still ask).
- **Real Windows computer use.** Semantic UI Automation clicks and text entry (not blind
  coordinate guessing), on-demand screen capture with vision models, window management,
  file operations, app launching and browser opening — all as validated tools behind a permission gate.
- **Low-end friendly.** ~150 MB installed footprint, no .NET prerequisite (self-contained),
  no continuous screen capture, no background AI processes.
- **Transparent task engine.** Every step is shown and logged; tasks can be paused, resumed or
  cancelled at any time, with a global Ctrl+Alt+Shift+X emergency stop.

## Notes for this release

- Voice input is **experimental** (push-to-talk via the Windows built-in recognizer); text-to-speech
  replies are fully local.
- File reading supports text formats; PDF reading is planned (see the roadmap).
- Browser interaction opens sites in your default browser and reads/interacts with them through
  accessibility; deeper browser automation is on the roadmap.

## Requirements

Windows 10 64-bit or Windows 11 (see README for hardware targets). Internet connection required for
cloud AI providers; local providers such as Ollama work offline.

SHA-256 checksums for the installer and portable zip are attached to this release (SHA256SUMS.txt).
