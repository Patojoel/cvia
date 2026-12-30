import type { SiteView } from "../../../../models/siteView";
import type { SiteNavigation } from "../navigation";

export interface TemplateProps {
  view: SiteView;
  navigation: SiteNavigation;
}
