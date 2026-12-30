import { useEffect, useMemo, useState } from "react";

import type { PortfolioSite } from "../../../models/PortfolioSite";
import { siteView } from "../../../models/siteView";
import { loadSiteFont } from "./siteFonts";

/** UC-118 : ce qu'un site montre, et le chargement de l'écriture de son modèle. */
export function usePortfolioSite(site: PortfolioSite) {
  // 3. État local
  const [today] = useState(() => new Date());

  // 5. Dérivées
  const view = useMemo(() => siteView(site, today), [site, today]);

  // Parler à l'extérieur : l'écriture du modèle, et elle seule.
  useEffect(() => loadSiteFont(site.template), [site.template]);

  // 7. Contrat rendu à la vue
  return { view };
}

export type PortfolioSiteBehavior = ReturnType<typeof usePortfolioSite>;
