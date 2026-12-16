# Halloagen v0.1.2 — real brand icon

Halloagen is a Windows-native AI computer-use assistant: describe a task in plain language, and the
assistant plans it, asks for permission when needed, executes it with Windows-native tools
(UI Automation, SendInput, GDI screen capture, file system) and reports the result.

## What changed in 0.1.2

- **The real Halloagen brand mark is now the app icon everywhere**: the executable, the taskbar and
  window icon, the installer, and the desktop / Start Menu shortcuts — the yellow square with the
  black asterisk, rendered at every Windows icon size (16–256 px). Previously a placeholder icon.
- Includes all v0.1.1 startup reliability fixes.

Upgrading from 0.1.1 is cosmetic — no behavior changes; settings and data are untouched.

## What changed in 0.1.1

Fixes a launch problem reported on first-run machines: the app could end up running invisibly
(no taskbar entry, no window) while holding its single-instance lock, so every later launch showed
only “Halloagen is already running” and nothing ever opened.

- **Re-launching the app now surfaces its window.** Starting Halloagen again while it is running
  brings the existing window to the front (shown and un-minimized) instead of just showing a message.
- **No more invisible instances.** If the main window fails to appear during startup, Halloagen now
  exits with a clear error message instead of living on invisibly in the background.
- **Startup watchdog.** If first-run startup (for example while antivirus scans the fresh download)
  takes longer than 45 seconds, the app exits loudly with a crash report instead of ghosting.
- **Floating assistant setting fixed.** Ctrl+Alt+H now respects the “floating assistant” toggle in
  Settings — previously the toggle had no effect; the floating window was off by default and the
  “already running” dialog pointed users to it anyway.
- **Actionable “already running” dialog.** If the window truly cannot be activated, the dialog now
  says exactly how to recover: Task Manager (Ctrl+Shift+Esc) → end the Halloagen task → start again.

Upgrading from 0.1.0 is strongly recommended for fresh installs. Data (conversations, settings,
stored keys in Windows Credential Manager) is untouched by the upgrade.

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
