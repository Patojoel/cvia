import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { SITE_TEXTS } from "@/modules/public/portfolio-site/infra/ui/site/siteTexts";
import {
  SITE_PALETTES,
  TEMPLATE_STYLES,
} from "@/modules/public/portfolio-site/models/siteStyle";

import { pageAction } from "../../../models/pageAction";
import { useSiteAddress } from "../address/useSiteAddress";
import { useProjects } from "../projects/useProjects";
import { useMySite } from "../useMySite";
import { useWindows } from "../useWindows";

const WINDOWS = ["projects", "style", "texts", "address", "view"] as const;
export type PageWindow = (typeof WINDOWS)[number];

/** UC-117 : « Mon portfolio », tout se change depuis une seule page. */
export function usePortfolioPage() {
  // 1. Contexte
  const { formatMessage } = useI18n();
  const windows = useWindows();

  // 4. Lectures
  const mine = useMySite();

  // 6. Actions et sous-parties
  const projects = useProjects(mine, windows);
  const address = useSiteAddress(mine);

  // 5. Dérivées
  const { portfolio } = mine;
  const opened = WINDOWS.find((item) => item === windows.window) ?? null;
  const texts = SITE_TEXTS[mine.language];
  const styleName = portfolio
    ? formatMessage({
        id: "portfolio.page.styleValue",
        values: {
          template: texts[TEMPLATE_STYLES[portfolio.template].nameId] ?? "",
          palette: texts[SITE_PALETTES[portfolio.palette].nameId] ?? "",
        },
      })
    : "";
  const action = pageAction({
    hasCv: !mine.needsCv,
    projectCount: portfolio?.projects.length ?? 0,
    isOnline: address.isOnline,
  });

  // 7. Contrat rendu à la vue
  return {
    mine,
    projects,
    address,
    opened,
    preview: mine.preview(),
    styleName,
    projectCount: portfolio?.projects.length ?? 0,
    action,
    open: (window: PageWindow) => windows.open({ open: window }),
    closeWindow: () => windows.close("open"),
    /** Une adresse à corriger : sa fenêtre s'ouvre, au lieu d'un refus muet. */
    publish: () => {
      if (address.canPublish) address.publish();
      else windows.open({ open: "address" });
    },
  };
}

export type PortfolioPageBehavior = ReturnType<typeof usePortfolioPage>;
