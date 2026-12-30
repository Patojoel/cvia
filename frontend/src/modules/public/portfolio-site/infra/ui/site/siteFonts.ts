import type { SiteTemplate } from "../../../models/siteStyle";

const instrument = () =>
  import("@fontsource-variable/instrument-sans/wght.css");

/** Chaque modèle a son écriture, téléchargée seulement quand il s'affiche. */
const LOADERS: Record<SiteTemplate, () => Promise<unknown>> = {
  // L'axe de largeur : le nom de Kiosque est élargi.
  kiosque: () =>
    Promise.all([
      import("@fontsource-variable/archivo/wdth.css"),
      instrument(),
    ]),
  mosaique: () => import("@fontsource-variable/outfit/wght.css"),
  defile: () =>
    Promise.all([import("@fontsource-variable/syne/wght.css"), instrument()]),
  // Sans l'axe optique : 55 Ko au lieu de 131, pour un visiteur en 3G.
  sommaire: () =>
    Promise.all([
      import("@fontsource-variable/newsreader/wght.css"),
      instrument(),
    ]),
  studio: () => import("@fontsource-variable/familjen-grotesk/wght.css"),
  fil: () => import("@fontsource-variable/schibsted-grotesk/wght.css"),
};

/** Écriture non téléchargée (réseau) : celle du téléphone reste, le site se lit. */
export const loadSiteFont = (template: SiteTemplate): void => {
  LOADERS[template]().catch(() => undefined);
};
