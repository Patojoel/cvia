import {
  ChartColumnIcon,
  CoinsIcon,
  FileCodeIcon,
  GlobeIcon,
  PackageIcon,
  NewspaperIcon,
  ScrollTextIcon,
  SmartphoneIcon,
  UserIcon,
  type LucideIcon,
} from "lucide-react";

import type { TileTone } from "@/components/ui/tile-tone";
import type { LocalMessage } from "@/lib/i18n/lang/fr";

import { adminPaths } from "../routes/adminRoutes";

export interface AdminSection {
  id:
    | "accounts"
    | "packs"
    | "payments"
    | "country"
    | "costs"
    | "prompts"
    | "metrics"
    | "sources"
    | "journal";
  titleId: LocalMessage;
  href: string;
  icon: LucideIcon;
  tone: TileTone;
  /** Onglet du bas sur téléphone (Accueil et Menu s'ajoutent). */
  tab?: boolean;
}

/**
 * Les écrans de l'espace admin, dans l'ordre. Une entrée ici suffit à la faire
 * apparaître dans les onglets, la barre latérale et les tuiles de l'accueil.
 */
export const ADMIN_SECTIONS: readonly AdminSection[] = [
  {
    id: "accounts",
    titleId: "admin.nav.accounts",
    href: adminPaths.accounts,
    icon: UserIcon,
    tone: "blue",
    tab: true,
  },
  {
    id: "packs",
    titleId: "admin.nav.packs",
    href: adminPaths.packs,
    icon: PackageIcon,
    tone: "orange",
  },
  {
    id: "payments",
    titleId: "admin.nav.payments",
    href: adminPaths.paymentMethods,
    icon: SmartphoneIcon,
    tone: "green",
  },
  {
    id: "country",
    titleId: "admin.nav.country",
    href: adminPaths.country,
    icon: GlobeIcon,
    tone: "teal",
  },
  {
    id: "sources",
    titleId: "admin.nav.sources",
    href: adminPaths.sources,
    icon: NewspaperIcon,
    tone: "blue",
  },
  {
    id: "costs",
    titleId: "admin.nav.costs",
    href: adminPaths.aiCosts,
    icon: CoinsIcon,
    tone: "red",
    tab: true,
  },
  {
    id: "prompts",
    titleId: "admin.nav.prompts",
    href: adminPaths.prompts,
    icon: FileCodeIcon,
    tone: "purple",
  },
  {
    id: "metrics",
    titleId: "admin.nav.metrics",
    href: adminPaths.metrics,
    icon: ChartColumnIcon,
    tone: "gold",
  },
  {
    id: "journal",
    titleId: "admin.nav.journal",
    href: adminPaths.journal,
    icon: ScrollTextIcon,
    tone: "pink",
    tab: true,
  },
];
