# Installing Halloagen

## Requirements

| Component | Minimum | Recommended |
| --- | --- | --- |
| OS | Windows 10 64-bit | Windows 11 64-bit |
| RAM | 4 GB | 8 GB |
| CPU | dual-core | quad-core |
| Disk | ~600 MB free | 1 GB free |
| GPU | — (integrated fine) | — |
| Internet | required for cloud AI providers | broadband |

These are design targets. Halloagen ships self-contained (the .NET 8 runtime is included), so no
.NET, Python or Node.js installation is ever needed. Local providers such as Ollama work offline.

## Option 1 — installer (recommended)

1. Download `Halloagen-Setup-<version>-x64.exe` from the [Releases](https://github.com/uutkarssh/Halloagen/releases) page.
2. Verify the SHA-256 checksum in `SHA256SUMS.txt` (optional but recommended):
   ```powershell
   Get-FileHash .\Halloagen-Setup-<version>-x64.exe -Algorithm SHA256
   ```
3. Run the installer. It installs per-user into `%LOCALAPPDATA%\Programs\Halloagen` — **no administrator prompt**.
4. Launch Halloagen from the Start Menu (a desktop shortcut is optional).

Uninstall from Windows' Apps & features settings. Uninstalling removes the program only; your
conversations and settings stay in `%LOCALAPPDATA%\Halloagen` until you delete them (the app can
delete them from Settings → Data management).

## Option 2 — portable zip

1. Download `Halloagen-<version>-portable-win-x64.zip` from Releases and extract it anywhere.
2. Run `Halloagen.exe`. Nothing is written outside the folder except `%LOCALAPPDATA%\Halloagen` (database, logs) and stored API keys.

## First run checklist

1. **Models page → Add provider** — pick a template (Z.ai, OpenAI, Anthropic, Gemini, DeepSeek, OpenRouter, Ollama…), paste your API key, fetch the model list, **Test connection**, save.
2. Assign the **Planner** role (and a **Vision** model if you want screen understanding).
3. **Permissions page** — the defaults are safe: Observe-ish tooling with keyboard/mouse control off and every sensitive action asking first. Enable what you want.
4. Ask the assistant something on the Home page.

## Build from source

```powershell
git clone https://github.com/uutkarssh/Halloagen
cd Halloagen
dotnet restore
dotnet build -c Release          # works on Windows; also cross-compiles on Linux with EnableWindowsTargeting
dotnet test                      # Windows-only tests run on a Windows machine; see DEVELOPMENT.md
dotnet run --project src/Halloagen.App
```

See `DEVELOPMENT.md` for the full developer guide and CI behavior.

## Troubleshooting

| Symptom | Cause / fix |
| --- | --- |
| "No planner model set" | Add a provider and assign the Planner role on the Models page. |
| Connection test fails with 401 | The key is wrong or lacks credit; keys are re-entered on the provider's Edit dialog. |
| Screen tools say "no vision model" | Assign a vision-capable model to the Vision role. |
| Clicking does nothing in some apps | Some apps (games, Electron without accessibility) expose no UIA tree; the assistant falls back to screenshots + vision, or tells you honestly it cannot. |
| Two instances? | Only one instance runs at a time by design. |
