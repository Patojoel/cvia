import type { ComponentType } from "react";

import type { PortfolioSite as Site } from "../../../models/PortfolioSite";
import type { SiteTemplate } from "../../../models/siteStyle";
import type { SiteNavigation } from "./navigation";
import { SiteFrame } from "./SiteFrame";
import { DefileSite } from "./templates/DefileSite";
import { FilSite } from "./templates/FilSite";
import { KiosqueSite } from "./templates/KiosqueSite";
import { MosaiqueSite } from "./templates/MosaiqueSite";
import { SommaireSite } from "./templates/SommaireSite";
import { StudioSite } from "./templates/StudioSite";
import type { TemplateProps } from "./templates/TemplateProps";
import { usePortfolioSite } from "./usePortfolioSite";

const TEMPLATES: Record<SiteTemplate, ComponentType<TemplateProps>> = {
  kiosque: KiosqueSite,
  mosaique: MosaiqueSite,
  defile: DefileSite,
  sommaire: SommaireSite,
  studio: StudioSite,
  fil: FilSite,
};

/** UC-118 : le site d'un candidat, pour le public et pour l'aperçu. */
export function PortfolioSite({
  site,
  navigation,
}: {
  site: Site;
  navigation: SiteNavigation;
}) {
  const { view } = usePortfolioSite(site);
  const Template = TEMPLATES[site.template];
  return (
    // Un autre modèle est un autre site : ses animations repartent du début.
    <SiteFrame key={site.template} site={site}>
      <Template view={view} navigation={navigation} />
    </SiteFrame>
  );
}
