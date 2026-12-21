import {
  defineConfig,
  minimal2023Preset,
} from "@vite-pwa/assets-generator/config";

// npm run pwa:assets : génère les icônes PWA depuis public/favicon.svg.
export default defineConfig({
  preset: minimal2023Preset,
  images: ["public/favicon.svg"],
});
