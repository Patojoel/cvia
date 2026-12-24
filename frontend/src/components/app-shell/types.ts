import type { LucideIcon } from "lucide-react";

import type { LocalMessage } from "@/lib/i18n/lang/fr";

export interface AppShellSubLink {
  titleId: LocalMessage;
  href: string;
}

export interface AppShellLink {
  titleId: LocalMessage;
  href: string;
  icon: LucideIcon;
  /** Pastille (ex. nombre d'éléments en attente). */
  badge?: string;
  /** Sous-pages : le lien devient un groupe dépliable dans la barre latérale. */
  items?: AppShellSubLink[];
  /** Affiché dans les onglets du bas sur mobile (5 onglets au plus). */
  tab?: boolean;
  /** Nom court pour l'onglet, quand le titre n'y tient pas à 360 px. */
  tabTitleId?: LocalMessage;
  /** Action principale de l'espace : bouton rond mis en avant au centre des onglets. */
  featured?: boolean;
  /** Charge le code de la page au survol ou au focus du lien. */
  preload?: () => Promise<unknown>;
}

export interface AppShellGroup {
  /** Titre du groupe dans la barre latérale ; sans titre pour le premier groupe. */
  labelId?: LocalMessage;
  links: AppShellLink[];
}

export interface AppShellConfig {
  brandId: LocalMessage;
  homeHref: string;
  /**
   * `false` : pas d'onglet « Menu » sur mobile, car les liens hors onglets
   * s'ouvrent aussi depuis une page (ex. « CV global » depuis l'accueil).
   */
  mobileMenu?: boolean;
  /** Pages sans « Retour » : on y arrive d'office et rien ne les précède (ex. la bienvenue). */
  entryHrefs?: readonly string[];
  navigation: AppShellGroup[];
}

export interface AppShellUser {
  name: string;
  /** E-mail ou numéro de téléphone (connexion par OTP). */
  contact?: string;
  initials: string;
}
