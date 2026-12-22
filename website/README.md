# Halloagen — Voice Tool (website)

**A voice studio powered by VoiceStudio (default OmniVoice engine)**: text-to-speech in 600+ languages, voice design from plain attributes, and true-to-life voice cloning — in the Halloagen boxed-grid design, mobile-first.

The site is a Next.js 16 (App Router) + Tailwind CSS 4 app. It talks to a VoiceStudio backend running on the owner's own host (an Instabox VPS) through a small server-side proxy: **the engine URL and API key live only in server environment variables and never reach the browser.**

## What it does

| Tab | What |
| --- | --- |
| **Speak** | Text-to-speech, up to 1000 characters, language selector, character counter, WAV download |
| **Design** | Describe a voice with OmniVoice attributes (gender, age, pitch, whisper, English accents, Chinese dialects) — sent as the engine's `instruct` parameter, with clickable presets |
| **Clone** | Upload or record a reference clip (WAV/MP3/M4A, ≤30 s — ≤20 s with a transcript, ≤10 MB). Mode A: reference + optional attributes. Mode B: reference + exact transcript (truest likeness). Consent gate required |
| **History** | The last 10 generations (text, settings, audio) — localStorage + IndexedDB, in this browser only |

Settings panel: seed (same seed + same text = same voice), guidance value (default 2.0), inference steps (default 10, lower is faster on CPU).

## Environment variables (server only)

Copy `.env.example` to `.env` (never commit `.env`):

```
VOICESTUDIO_API_URL=    # base URL of the VoiceStudio backend (required)
VOICESTUDIO_API_KEY=    # the backend's OMNIVOICE_API_KEY; Bearer auth (required)
INSTABOX_API_KEY=      # optional: lets /api/health tell "asleep" from "down"
INSTABOX_MACHINE_ID=   # optional: machine id for the sleep check
```

On the VPS, the backend is the VoiceStudio Python server (`uvicorn backend.main:app`)
with `OMNIVOICE_API_KEY` set; pin a non-default engine with `OMNIVOICE_TTS_BACKEND`
(we keep the default `omnivoice`). See the VoiceStudio docs: `docs/speech-platform.md`,
`docs/engines/omnivoice.md`, `docs/api-auth.md`.

## Run locally

```bash
cd website
npm install
cp .env.example .env   # fill in VOICESTUDIO_API_URL + VOICESTUDIO_API_KEY
npm run dev            # http://localhost:3000
```

Production:

```bash
npm run build
npm start
```

## Deploy

Any Node host works (the API routes need a server, so no longer a pure static export):

- **Vercel / Netlify**: push the repo, set the four environment variables in the dashboard.
- **A VPS / Docker**: `npm ci && npm run build && npm start` behind a reverse proxy; put the env vars in the service's environment.

## API

| Endpoint | What |
| --- | --- |
| `POST /api/tts` | `{ text, language?, params: { guidanceScale, numStep, seed } }` → WAV |
| `POST /api/design` | `{ description, text, params }` → WAV (description → OmniVoice `instruct`) |
| `POST /api/clone` | multipart: `audio`, `mode` (`controllable` / `ultimate`), `text`, `transcript?`, `styleText?`, `consent=true`, `durationSec`, `params` → WAV |
| `GET /api/health` | engine state: `ready / waking / starting / busy / asleep / unconfigured / unreachable` |

Guardrails: 1000-character text limit, 10 MB / 30 s reference limit (20 s with a transcript), consent gate (server-side too), 10 requests/minute/IP rate limit, ~280 s upstream timeout (Vercel routes cap at 300 s). All engine calls live in `src/server/voiceEngine.ts` — swap the engine (GPU host, different VoiceStudio engine) by editing that one file.

## VPS sleep behavior

The engine host is a CPU-only Instabox VPS (4 vCPU / 8 GB) that **auto-pauses after 30 minutes idle**. When it is down, `/api/health` reports `asleep`, the UI shows a friendly banner ("Voice engine is asleep. Ask the owner to resume it."), generate buttons disable, and the site **re-checks every 20 seconds** (plus a Retry button) until the owner resumes it. No raw proxy errors are ever shown.

## Project layout

```
src/app/            pages (home studio, docs, about) + api routes
src/components/     site chrome + voice/ studio components
src/lib/            browser API client, history store, audio helpers
src/server/         voiceEngine.ts (all VPS calls), validation, rate limit
```
