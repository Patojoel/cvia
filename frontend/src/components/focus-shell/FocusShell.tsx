import type { ReactNode } from "react";
import { Outlet } from "react-router-dom";

import { RouteLoader } from "@/components/feedback/RouteLoader";

/**
 * Mise en page d'un parcours à finir (bienvenue, création, import) : ni barre
 * latérale, ni onglets, ni fil d'Ariane. Rien ne détourne de la question ; on
 * en sort par la croix de `FocusScreen`. L'espace « tableau de bord » a la
 * sienne : `AppShell`.
 */
export function FocusShell({ children }: { children?: ReactNode }) {
  return (
    <div className="flex min-h-dvh flex-col bg-background">
      {children ?? <Outlet />}
      <RouteLoader />
    </div>
  );
}
