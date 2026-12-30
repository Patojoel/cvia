import type { ReactNode } from "react";

import { ScrollArea } from "@/components/ui/scroll-area";
import { cn } from "@/shared/lib/utils";

/**
 * Ordinateur : la feuille du CV reste à l'écran pendant que le reste de la page
 * défile. Un CV plus long que l'écran défile dans son cadre, entre l'en-tête et
 * la barre du bouton principal.
 */
export function StickyPaper({
  label,
  className,
  children,
}: {
  /** Ce qui défile, pour les lecteurs d'écran. */
  label: string;
  className?: string;
  children: ReactNode;
}) {
  return (
    // Le cadre qui défile impose sa propre position : c'est son parent qui colle.
    <div className={cn("min-w-0 md:sticky md:top-18", className)}>
      <ScrollArea
        aria-label={label}
        className="rounded-2xl md:max-h-[calc(100dvh-10rem)]"
      >
        {children}
      </ScrollArea>
    </div>
  );
}
