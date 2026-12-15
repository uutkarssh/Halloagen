# Architecture

## Layered view

```
┌────────────────────────────────────────────────────────────┐
│ Halloagen.App (WPF, net8.0-windows)                        │
│   MainWindow · Home/Tasks/Models/Permissions/Settings      │
│   Floating mini-assistant · dialogs · composition root     │
└──────┬───────────────────────────────────────────┬────────┘
       │ uses                                     │
┌──────▼─────────┐  ┌───────────────┐  ┌──────────▼────────┐
│ Halloagen.Agent│  │Halloagen.Voice│  │Halloagen.Providers│
│ planner loop   │  │ TTS + STT     │  │ OpenAI-compat /   │
│ tool registry  │  │ (System.Speech)│ │ Anthropic / Gemini│
│ validation     │  └───────────────┘  └──────────┬────────┘
│ approval flow  │                               │
└──┬─────────┬──┘                               │
   │        │                    ┌──────────────▼──────┐
   │  ┌─────▼────────────┐      │ Halloagen.AI        │
   │  │Halloagen.Security│      │ IAIProvider contract│
   │  │ permission gate  │      │ routing, capability │
   │  │ secret store ifc │      │ detection, DTOs     │
   │  └─────┬────────────┘      └──────────────┬──────┘
   │        │                                  │
┌──▼────────▼───────────────────┐              │
│ Halloagen.ComputerUse          │              │
│ 26 tools (screen/windows/ui/   │              │
│ keyboard/mouse/files/apps/… ) │              │
└──────┬─────────────────────────┘              │
       │ drives                                 │
┌──────▼───────────────┐   ┌────────────────────▼───┐   ┌────────────────────┐
│ Halloagen.Windows    │   │ Halloagen.Storage       │   │ Halloagen.Core     │
│ SendInput · GDI caps │   │ SQLite repositories     │   │ models · results · │
│ UIA (FlaUI) · CredMgr│   │ settings · history     │   │ logging · redaction│
│ hotkeys · processes  │   └─────────────────────────┘   └────────────────────┘
└──────────────────────┘
```

## The execution pipeline

```
User message (Home or floating window)
        │
        ▼
ChatController  ── owns CancellationTokenSource + PauseGate
        │
        ▼
AgentEngine.RunTaskAsync
        │  1. ModelRouter resolves the Planner (or Lightweight when auto-routing applies)
        │  2. system prompt + tool definitions + conversation → IAIProvider.SendChatAsync
        ▼
ChatResponse (text and/or structured tool calls, streamed deltas forwarded to the UI)
        │
        ▼ per tool call
ToolArgumentValidator      → reject malformed arguments (never executed)
        │
        ▼
PermissionService           → Allowed | RequiresApproval | Denied (mode + toggles + risk)
        │ RequiresApproval → ApprovalDialog (Approve / Deny / Cancel task)
        ▼
IAgentTool.ExecuteAsync      (Halloagen.ComputerUse; Windows interop inside)
        │
        ▼
ToolResult → appended as tool message → next model turn → … → final answer
```

State changes (task status, steps, approvals, usage) are persisted after every step, so the Tasks
page, history and activity log reflect reality even after a crash.

## Projects and dependencies

| Project | TFM | Depends on | Responsibility |
| --- | --- | --- | --- |
| Core | net8.0 | — | Domain types, results, settings, logging, secret redaction, storage contracts |
| AI | net8.0 | Core | IAIProvider, chat DTOs, capability heuristics, model routing |
| Providers | net8.0 | Core, AI, Security | OpenAI-compatible, Anthropic, Gemini HTTP+SSE implementations |
| Security | net8.0 | Core | Permission gate, secret-store contract |
| Storage | net8.0 | Core | SQLite database + repositories |
| Agent | net8.0 | Core, AI, Security, Storage, Providers | Engine, tool contracts/registry, validation, prompts |
| Windows | net8.0-windows (+WPF) | Core, Security | P/Invoke: SendInput, GDI capture, windows, FlaUI UIA3, Credential Manager, hotkeys |
| ComputerUse | net8.0-windows (+WPF) | Core, Agent, Windows | The 26 executable tools |
| Voice | net8.0-windows | Core | System.Speech TTS + experimental push-to-talk STT |
| App | net8.0-windows (WPF) | all | UI, composition root, vision bridge, chat controller |

## Data flow and storage

- SQLite database at `%LOCALAPPDATA%\Halloagen\halloagen.db` (WAL mode) — settings (JSON),
  providers, conversations/messages, tasks/steps, usage, activity log. Schema version in `schema_info`.
- Secrets: Windows Credential Manager targets `Halloagen/provider:key-<id>`. Never in SQLite.
- File log: `%LOCALAPPDATA%\Halloagen\logs\halloagen-YYYYMMDD.log`, always secret-redacted.

## Key decisions

See `docs/PHASE0_AUDIT.md` for the numbered decision log (ADO-01 … ADO-10), including why WPF over
WinUI 3, why GDI capture first, and why the model can never execute arbitrary code.
