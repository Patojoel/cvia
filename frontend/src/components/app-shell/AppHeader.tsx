import type { ReactNode } from "react";

import { LanguageToggle } from "@/components/ui/language-toggle";
import { SidebarTrigger } from "@/components/ui/sidebar";
import { ThemeToggle } from "@/components/ui/theme-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AppShellConfig } from "./types";
import { useActiveEntry } from "./useActiveEntry";

/**
 * En-tête : titre de la page affichée, actions de l'espace (ex. solde de
 * crédits), langue et thème. Le bouton de la barre latérale n'existe que sur
 * ordinateur : sur mobile, la navigation passe par les onglets du bas, et la
 * langue et le thème se règlent dans le profil.
 */
export function AppHeader({
  config,
  actions,
}: {
  config: AppShellConfig;
  actions?: ReactNode;
}) {
  const { formatMessage } = useI18n();
  const { activeEntry } = useActiveEntry(config);

  return (
    <header className="sticky top-0 z-20 flex h-14 shrink-0 items-center gap-1 border-b bg-background px-2 md:px-4">
      <SidebarTrigger className="max-md:hidden" />

      <p className="min-w-0 flex-1 truncate px-2 font-heading text-lg">
        {formatMessage({ id: activeEntry?.titleId ?? config.brandId })}
      </p>

      {actions}
      <div className="flex items-center max-md:hidden">
        <LanguageToggle />
        <ThemeToggle />
      </div>
    </header>
  );
}
