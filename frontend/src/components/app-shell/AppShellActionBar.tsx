import type { ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Barre de l'action principale d'un écran (gros bouton en bas, CLAUDE.md).
 * Mobile : bouton pleine largeur. Ordinateur : aligné à droite.
 * Collée en bas d'écran : sur mobile, elle prend la place des onglets ; sur
 * ordinateur, elle ne passe jamais sous la barre latérale.
 */
export function AppShellActionBar({
  children,
  className,
}: {
  children: ReactNode;
  className?: string;
}) {
  return (
    <div
      data-slot="app-shell-action-bar"
      className={cn(
        "sticky bottom-0 z-10 -mx-3 mt-auto self-stretch border-t bg-card px-3 pt-2 pb-[calc(0.75rem+env(safe-area-inset-bottom))] md:-mx-4 md:-mb-4 md:flex md:flex-col md:items-end md:px-4",
        className,
      )}
    >
      {children}
    </div>
  );
}
