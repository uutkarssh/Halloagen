# HALLOAGEN — Website

The brutalist marketing and documentation site for **Halloagen**, the AI
computer-use assistant for Windows. Swiss / neo-brutalist design: a boxed
modular grid with shared 2px black borders, square corners, no shadows, no
gradients, Anton display type, Archivo labels, signal yellow (#FFD400) and
signal red (#FF3B1F) accents only.

## Pages

| Route | Page |
| --- | --- |
| `/` | Home — hero, strip row, WHAT IT DOES, features split block |
| `/features/` | All 12 features as numbered cells |
| `/how-it-works/` | 5-step timeline + pipeline diagram + example prompts |
| `/models-api/` | Setup guide: 6 steps, 9 provider accordions, FAQ |
| `/safety/` | Permission gate, emergency stop, local-first guarantees |
| `/download/` | Installer / portable / SHA-256, requirements, SmartScreen note |
| `/docs/` | Full docs with sidebar: quick start … uninstall |
| `/changelog/` | v0.1.0 release notes + roadmap (NEXT / LATER) |
| `/about/` | Story, GitHub |
| `/contact/` | Contact form (opens a pre-filled GitHub issue — static site) |
| `/app-ui/` | WPF app UI mockups: 7 screens, light + dark, XAML download |
| `404` | Not-found page in the same style |

## Run locally

```bash
npm install
npm run dev        # http://localhost:3000
npm run build      # static export into ./out
```

Node 20+ recommended. No other dependencies.

## Deploy to Vercel

The site is a **static export** — no server, no API routes.

1. Push this folder to a GitHub repo.
2. In Vercel: *Add New Project* → import the repo. No settings needed;
   Vercel auto-detects Next.js.
3. Optional but recommended: set the environment variable
   `NEXT_PUBLIC_SITE_URL=https://your-domain` so sitemap.xml, robots.txt
   and Open Graph tags emit your absolute URLs.
4. Deploy.

GitHub Pages / Netlify also work: run `npm run build` and publish the
`out/` folder.

## Included assets

- `public/brand/` — the four logo variants cropped from the brand sheet
  (horizontal, vertical, mark, dark tile).
- `public/Halloagen-Styles.xaml` — the WPF color/style resource dictionary
  for the Windows app itself (served at `/Halloagen-Styles.xaml`, linked
  from `/app-ui/`).
- `src/app/icon.svg` — favicon: black square, yellow 8-spoke asterisk.
- `public/og.png` — 1200x630 Open Graph image.

## Tech notes

- Next.js (App Router) + Tailwind CSS v4. No other runtime libraries.
- `next.config.ts` uses `output: "export"` and `trailingSlash: true`
  (directory-style routes, works on every static host).
- Animations are minimal by design: one CSS marquee and hover color flips.
  `prefers-reduced-motion` disables the marquee.
- Accessibility: visible focus outlines, native `<details>` accordions,
  skip link, alt text, AA contrast (black text on yellow and red).
- `src/components/wpf-mockups.tsx` holds the Windows app screen mockups
  used by `/app-ui/` — same design tokens, light + dark.
