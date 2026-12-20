import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // The voice tool needs server API routes (/api/tts, /api/design,
  // /api/clone, /api/health), so the site is no longer a pure static
  // export. Deploy anywhere Node runs: `npm run build && npm start`.
  trailingSlash: true,
  images: { unoptimized: true },
  devIndicators: false,
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;
