import type { ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Relecture d'une donnée déjà affichée : le contenu reste visible, atténué,
 * et `aria-busy` le signale aux lecteurs d'écran. Jamais de chargeur plein écran.
 */
export function Busy({
  busy,
  children,
  className,
}: {
  busy: boolean;
  children: ReactNode;
  className?: string;
}) {
  return (
    <div
      aria-busy={busy}
      className={cn(
        "transition-opacity",
        busy && "opacity-60 motion-reduce:transition-none",
        className,
      )}
    >
      {children}
    </div>
  );
}
