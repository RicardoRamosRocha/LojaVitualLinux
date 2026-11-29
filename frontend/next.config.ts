import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  /* config options here */
  experimental: {
    useTypeScriptCli: false,
  },
  allowedDevOrigins:
    process.env.NODE_ENV === "development"
      ? [
          "berlin-capture-action-dictionary.trycloudflare.com",
          "192.168.1.20",
        ]
      : [],
  cacheComponents: true,
  partialPrefetching: true,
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
