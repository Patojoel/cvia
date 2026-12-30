import type { CvLink } from "@/modules/candidate/cvs/models/CvDocument";
import { linkKey, MAX_CV_LINKS } from "@/modules/candidate/cvs/models/cvLinks";

import { safeLink } from "./links";

/**
 * Les liens du CV avec l'adresse du site en plus ; `null` : rien à proposer (déjà
 * là, liste pleine, ou adresse que le CV refuserait).
 */
export const withSiteLink = (
  links: readonly CvLink[],
  siteUrl: string,
): CvLink[] | null => {
  const safe = safeLink(siteUrl);
  if (!safe || links.length >= MAX_CV_LINKS) return null;
  const key = linkKey(safe.href);
  return links.some((link) => linkKey(link.url) === key)
    ? null
    : [...links, { url: safe.href, onCv: true }];
};
