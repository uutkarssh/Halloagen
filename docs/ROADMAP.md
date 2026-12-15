# Roadmap

Status legend: **Done** (in this release) · **Next** (planned for the next release) · **Later**.

| Area | Item | Status |
| --- | --- | --- |
| Computer use | UI Automation inspect/click/set-text, SendInput keyboard/mouse, window management, file tools, app launching, browser opening | Done |
| Computer use | Windows Graphics Capture for higher-fidelity window capture (bit-for-bit, incl. hardware overlays) | Later |
| Computer use | PDF/Office document reading (summarize the school-timetable PDF end-to-end) | Next |
| Computer use | Recycle-Bin delete (safe file deletion) | Next |
| Browser | Deep page automation: scroll, tab management, form fill confirmation flows via accessibility in the default browser | Next |
| Voice | Local TTS replies | Done |
| Voice | Push-to-talk recognition (Windows recognizer) | Done (Experimental) |
| Voice | Cloud STT/TTS via a configurable voice model; wake word | Later |
| AI | Multi-provider chat, streaming, tools, vision, capability detection, connection tests | Done |
| AI | Auto-routing to a lightweight model (opt-in), usage tracking + soft budget | Done |
| AI | Conversation context compression for long histories | Next |
| Agent | Multi-step tasks with validation, approvals, pause/resume/cancel, history | Done |
| Agent | Scheduled/recurring tasks | Later |
| Safety | Permission gate, approval dialogs, emergency stop, activity log, secret redaction | Done |
| Safety | Code-signing the installer (requires a certificate) | Later |
| Platform | Dark/light themes, floating assistant, per-user installer, portable build | Done |
| Platform | Localization beyond English | Later |
| Integration | MCP server/tool support for other agents (as Freefall has) | Later |

Guiding rule: ship small, real, tested things rather than large promises. Anything not in "Done" is
labeled honestly in the README's feature table.
