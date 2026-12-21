import { useLocation } from "react-router-dom";

import { findActiveEntry, isPathActive } from "./navigation";
import type { AppShellConfig } from "./types";

/** Page affichée et test « ce lien est-il actif ? », pour tous les blocs de l'AppShell. */
export function useActiveEntry(config: AppShellConfig) {
  const { pathname } = useLocation();

  return {
    activeEntry: findActiveEntry(config, pathname),
    isActive: (href: string) => isPathActive(href, pathname, config.homeHref),
  };
}
