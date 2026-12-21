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
  navigation: AppShellGroup[];
}

export interface AppShellUser {
  name: string;
  /** E-mail ou numéro de téléphone (connexion par OTP). */
  contact?: string;
  initials: string;
}
