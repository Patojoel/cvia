/**
 * La navigation d'un site, reçue en props : le site public donne les adresses du
 * routeur, l'aperçu dans l'application change seulement d'écran.
 */
export interface SiteNavigation {
  homeHref: string;
  projectHref: (slug: string) => string;
  onOpenHome?: () => void;
  onOpenProject?: (slug: string) => void;
}
