import type { ReactNode } from "react";

/**
 * Le bas d'un parcours : l'action de l'écran, toujours visible. Téléphone :
 * bouton pleine largeur ; ordinateur : aligné sur la fin du contenu.
 */
export function FocusActions({ children }: { children: ReactNode }) {
  return (
    <footer className="sticky bottom-0 z-10 mt-auto border-t bg-card px-3 pt-2 pb-[calc(0.75rem+env(safe-area-inset-bottom))] md:px-0 md:py-3">
      <div className="mx-auto flex w-full max-w-5xl flex-col md:items-end md:px-6">
        {children}
      </div>
    </footer>
  );
}
