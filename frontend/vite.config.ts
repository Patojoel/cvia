/// <reference types="vitest/config" />
import path from "node:path";
import { fileURLToPath } from "node:url";

import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
import { VitePWA } from "vite-plugin-pwa";

const rootDir = path.dirname(fileURLToPath(import.meta.url));

export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
    VitePWA({
      registerType: "autoUpdate",
      // Icônes générées depuis public/favicon.svg (npm run pwa:assets).
      includeAssets: [
        "favicon.svg",
        "mascot.svg",
        "apple-touch-icon-180x180.png",
      ],
      manifest: {
        name: "CV IA",
        short_name: "CV IA",
        description: "Créez votre CV et adaptez-le à chaque offre d'emploi.",
        lang: "fr",
        start_url: "/app",
        scope: "/",
        display: "standalone",
        orientation: "portrait",
        background_color: "#f9fafc",
        theme_color: "#2f4fb4",
        icons: [
          { src: "pwa-64x64.png", sizes: "64x64", type: "image/png" },
          { src: "pwa-192x192.png", sizes: "192x192", type: "image/png" },
          { src: "pwa-512x512.png", sizes: "512x512", type: "image/png" },
          {
            src: "maskable-icon-512x512.png",
            sizes: "512x512",
            type: "image/png",
            purpose: "maskable",
          },
        ],
      },
      workbox: {
        // UC-104 : affiche la notification reçue et ouvre les alertes.
        importScripts: ["push-sw.js"],
        // L'application (JS, CSS, polices) est en cache ; l'API ne l'est jamais.
        globPatterns: ["**/*.{js,css,html,svg,png,woff2}"],
        // UC-048 : les polices du CV ne se chargent qu'au besoin, puis restent en cache.
        // UC-109 : de même les écritures des sites de portfolio, une seule par site.
        globIgnores: [
          "fonts/cv/**",
          // UC-112 : les villes d'un pays se lisent à la demande, jamais d'avance.
          "cities/**",
          "assets/{instrument-sans,archivo,newsreader,outfit,syne,familjen-grotesk,schibsted-grotesk}-*.woff2",
        ],
        runtimeCaching: [
          {
            urlPattern: ({ url }) => url.pathname.startsWith("/fonts/cv/"),
            handler: "CacheFirst",
            options: {
              cacheName: "cv-fonts",
              expiration: { maxEntries: 20 },
            },
          },
        ],
        navigateFallback: "/index.html",
        navigateFallbackDenylist: [/^\/api\//, /^\/health/],
      },
    }),
  ],
  resolve: {
    alias: {
      "@": path.resolve(rootDir, "src"),
    },
  },
  server: {
    port: 5173,
    strictPort: true,
    // Même origine que l'API : les cookies de session (HttpOnly, SameSite=Strict)
    // passent sans CORS. Le retour de Google arrive aussi par ce proxy.
    proxy: {
      "/api": { target: "http://localhost:5180", changeOrigin: false },
      "/health": { target: "http://localhost:5180", changeOrigin: false },
    },
  },
  preview: {
    proxy: {
      "/api": { target: "http://localhost:5180", changeOrigin: false },
      "/health": { target: "http://localhost:5180", changeOrigin: false },
    },
  },
  test: {
    environment: "node",
    include: ["src/**/*.test.ts"],
    // Lue par `mascotSplash.test.ts`, qui écrit public/mascot.svg.
    css: { include: [/mascot\.css/] },
    env: { VITE_API_BASE_URL: "http://localhost:5180/api/v1" },
  },
});
