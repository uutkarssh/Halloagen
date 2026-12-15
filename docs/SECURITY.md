# Security & privacy

## Threat model (summary)

Halloagen runs with the user's own privileges and lets an AI model drive UI Automation, keyboard,
mouse and file tools. The primary risks are: a malicious/compromised model misusing the computer,
prompt injection through content the assistant reads, key leakage, and unsafe file operations. The
architecture counters each with explicit layers.

## Controls

1. **No arbitrary code execution, ever.** The model can only emit structured tool calls. Every call
   is JSON-schema-validated, permission-gated and executed by a whitelisted tool implementation.
   There is no shell/eval tool; direct execution of `.exe/.bat/.cmd/.ps1` paths is refused by design.
2. **Permission gate before every action.** Observe/Assisted/Autonomous modes plus per-category
   toggles (screen, input, files, browser, apps, voice). Destructive and sensitive tools always
   require an explicit approval dialog, in every mode.
3. **Untrusted content is data.** Files, web pages and screenshots are wrapped into tool outputs,
   never re-parsed as instructions. The system prompt states this rule; engine tests assert tool
   output can never trigger execution. (Fundamental defense is structural, not the prompt: only
   assistant messages containing validated tool calls are executed.)
4. **Key handling.** API keys live in Windows Credential Manager under `Halloagen/provider:*`. They
   are never stored in SQLite, config files, or logs; `SecretRedactor` additionally masks
   key-shaped strings anywhere they could leak; crash reports route through the same logger.
5. **Least-privilege automation.** Apps can only be launched through Start Menu shortcuts or
   folders; URLs must be http(s); file moves never overwrite; writes refuse to clobber existing
   files unless explicitly approved.
6. **Cancellation everywhere.** STOP button, Ctrl+Alt+Shift+X global hotkey, pause/resume, and a
   max-step guard against runaway loops. The automation indicator shows whenever a task is live.
7. **Local data only.** Conversations, tasks, settings and logs live in `%LOCALAPPDATA%\Halloagen`.
   No Halloagen-operated service receives anything; AI traffic goes only to the provider the user
   chose. Screenshots/files leave the machine only for the user's own requested task.

## Privacy notes

- Microphone is off by default; push-to-talk listens for a single utterance only.
- Diagnostic logging is off by default; when on, it writes locally with redaction.
- Screenshot handling: capture is per-request; images are downscaled/compressed and only sent to the
  configured vision provider. They are not persisted by the app (v0.1 keeps nothing on disk).
- Data deletion: conversations, task history, activity log and all stored API keys can be removed
  from Settings → Data management.

## Known limitations (honest list)

- Voice recognition uses the Windows desktop recognizer — Experimental quality.
- `files.delete` is permanent (not Recycle Bin) — it always requires approval; consider a "move to
  quarantine folder" workflow instead when recoverability matters.
- UIA coverage varies by application; some windows expose nothing to automation.
- The app itself is not code-signed yet; Windows SmartScreen may warn on first install ("More info →
  Run anyway"). Signing is a roadmap item requiring a certificate.

## Reporting

Please open a GitHub issue (or contact the maintainer privately) for security-relevant findings.
Do not post live API keys in issues.
