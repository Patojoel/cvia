import type { ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Barre de l'action principale d'un écran (gros bouton en bas, CLAUDE.md).
 * Mobile : bouton pleine largeur. Ordinateur : aligné à droite.
 * Collée au-dessus des onglets sur mobile, en bas de la zone de contenu sur
 * ordinateur : elle ne passe jamais sous la barre latérale.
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
      className={cn(
        "sticky bottom-[calc(4rem+env(safe-area-inset-bottom))] z-10 -mx-3 mt-auto border-t bg-background px-3 py-2 md:bottom-0 md:-mx-6 md:flex md:flex-col md:items-end md:px-6",
        className,
      )}
    >
      {children}
    </div>
  );
}
