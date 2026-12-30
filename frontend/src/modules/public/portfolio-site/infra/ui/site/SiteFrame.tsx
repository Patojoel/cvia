import { useLayoutEffect, useRef, type PropsWithChildren } from "react";
import { IntlProvider } from "react-intl";

import { SUPPORTED_LANG } from "@/lib/i18n/config/i18n-config";
import { cn } from "@/shared/lib/utils";

import type { PortfolioSite } from "../../../models/PortfolioSite";
import { startSiteMotion } from "./siteMotion";
import { SITE_TEXTS } from "./siteTexts";
import { siteVariables } from "./siteVariables";
import "./styles/base.css";
import "./styles/kiosque.css";
import "./styles/mosaique.css";
import "./styles/defile.css";
import "./styles/sommaire.css";
import "./styles/studio.css";
import "./styles/fil.css";
import "./styles/project.css";
import "./styles/motion.css";

/**
 * Le cadre d'un site : ses couleurs, l'écriture du modèle, la langue du CV et
 * ses animations. Il se mesure à sa propre largeur, sur le web comme dans
 * l'aperçu. L'aperçu donne la hauteur de son cadre par `--ps-frame-height` et
 * marque ce qui défile avec `data-site-scroller`.
 */
export function SiteFrame({
  site,
  className,
  children,
}: PropsWithChildren<{ site: PortfolioSite; className?: string }>) {
  const ref = useRef<HTMLDivElement>(null);

  // Avant le premier affichage : rien n'apparaît pour disparaître aussitôt.
  useLayoutEffect(
    () => (ref.current ? startSiteMotion(ref.current) : undefined),
    [site],
  );

  return (
    <IntlProvider
      locale={SUPPORTED_LANG[site.language]}
      messages={SITE_TEXTS[site.language]}
    >
      <div
        ref={ref}
        lang={site.language}
        data-section="top"
        tabIndex={-1}
        className={cn("psite", `psite--${site.template}`, className)}
        style={siteVariables(site.palette)}
      >
        {children}
      </div>
    </IntlProvider>
  );
}
