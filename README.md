# Halloagen

**HALLOAGEN. — the AI Voice Studio.** Type text, hear it spoken; describe a voice in plain words and hear it created; clone a voice from a short clip you own. Powered by [VoxCPM2](https://github.com/OpenBMB/VoxCPM), mobile-first, history that never leaves your browser.

[![CI](https://github.com/uutkarssh/Halloagen/actions/workflows/ci.yml/badge.svg)](https://github.com/uutkarssh/Halloagen/actions/workflows/ci.yml)

> **v1.0.0 — the voice tool.** The site lives in [`website/`](website/) (Next.js 16 + Tailwind CSS 4, Swiss/neo-brutalist boxed-grid design). The repository also carries the original Windows computer-use assistant (`src/`, .NET 8 / WPF) — see [the v0.1.x README](https://github.com/uutkarssh/Halloagen/tree/v0.1.2) for that app.

## What the voice tool does

- **Speak.** Text-to-speech, up to 1000 characters. 30 languages (English, Hindi, Arabic, Chinese, Japanese, Spanish, French, German and more), auto-detected by the engine. WAV download.
- **Design.** Describe a voice — gender, age, tone, emotion, pace — and VoxCPM2 creates it from the description alone. One-tap presets included.
- **Clone.** Upload or record up to 30 seconds of a voice **you own or have permission to use**. Mode A (controllable): reference + optional style hint like `(slightly faster, cheerful tone)`. Mode B (ultimate): reference + its exact transcript for the truest likeness. A consent checkbox is required — the server rejects requests without it. Impersonation, fraud and disinformation are forbidden.
- **History.** The last 10 generations — text, settings and audio — stored in your browser (localStorage + IndexedDB) only. No keys, no accounts, no uploads.
- **Settings.** Seed, cfg value (default 2.0) and inference timesteps (default 10; lower is faster on CPU). Same seed + same text = the same voice.

## The engine

Generation runs on the owner's self-hosted **VoxCPM2 (2B, 48 kHz)** engine — a CPU-only 4 vCPU / 8 GB Instabox VPS. What that means in practice:

- **CPU speed.** Roughly 6× real-time: a short sentence takes ~20 seconds; a paragraph can take a couple of minutes. The engine card on the home page shows the live model, device and speed (RTF) — nothing is faked.
- **The VPS sleeps.** The host auto-pauses after 30 minutes idle, so the engine is often offline. The site shows a friendly "Voice engine is asleep. Ask the owner to resume it" banner, disables generation, and re-checks every 20 seconds until it is back.
- **Swappable.** All engine calls live in one file (`website/src/server/voiceEngine.ts`), and the engine itself picks its model from a `VOXCPM_MODEL` environment variable (`voxcpm2`, `voxcpm-0.5b`, `voxcpm-1.5`, …), so a GPU host or a smaller model is a config change, not a rewrite.

## Privacy

Text and reference clips are sent only to be synthesized and come back as audio — nothing is logged or stored server-side. Engine credentials never reach the browser: the site's server proxies every call, and the browser only ever sees `/api/*` on the site's own origin. Keys live in `.env` on the server (see `website/.env.example`).

## Quick start

```bash
cd website
npm install
cp .env.example .env    # set VOXCPM_API_URL (+ optional key / machine id)
npm run dev             # http://localhost:3000
```

Deploy, API details and the full folder layout: [`website/README.md`](website/README.md) · User-facing docs: the site's [Docs page](https://github.com/uutkarssh/Halloagen/tree/main/website/src/app/docs).

## The Windows assistant (v0.1.x)

The original .NET 8 / WPF computer-use assistant — chat that acts on your Windows PC, 26 tools, permission gate, providers with keys in Windows Credential Manager — still lives in `src/` with its docs in `docs/` and tests in `tests/`:

```powershell
dotnet restore && dotnet build -c Release
dotnet test
dotnet run --project src/Halloagen.App
```

Docs: [ARCHITECTURE](docs/ARCHITECTURE.md) · [PROVIDERS](docs/PROVIDERS.md) · [INSTALLATION](docs/INSTALLATION.md) · [DEVELOPMENT](docs/DEVELOPMENT.md) · [SECURITY](docs/SECURITY.md)

## Credits & license

- MIT license — see [LICENSE](LICENSE).
- Voice synthesis by **[VoxCPM](https://github.com/OpenBMB/VoxCPM)** (Apache-2.0, OpenBMB).
- Architecture inspired by **[Freefall](https://github.com/walidboulanouar/freefall)** (MIT) for the original Windows app; no Freefall code is used.
