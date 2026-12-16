import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Static site: no server features are used anywhere.
  output: "export",
  // Routes are /features/ style directories (works on Vercel and static hosts).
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
