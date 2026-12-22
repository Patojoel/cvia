import type { ReactNode } from "react";
import { Outlet } from "react-router-dom";

import { SidebarInset, SidebarProvider } from "@/components/ui/sidebar";

import { AppBreadcrumbs } from "./AppBreadcrumbs";
import { AppHeader } from "./AppHeader";
import { AppSidebar } from "./AppSidebar";
import { MobileTabBar } from "./MobileTabBar";
import type { AppShellConfig, AppShellUser } from "./types";

export interface AppShellProps {
  /** Navigation de l'espace (candidat, admin…). */
  config: AppShellConfig;
  /** Utilisateur connecté : sans lui, pas de menu utilisateur. */
  user?: AppShellUser;
  accountHref?: string;
  onLogout?: () => void;
  /** Actions de l'en-tête, ex. le solde de crédits. */
  headerActions?: ReactNode;
  /** Contenu ; par défaut, la route enfant (`<Outlet />`). */
  children?: ReactNode;
}

/**
 * Mise en page de base de tout espace « tableau de bord ».
 * Mobile : en-tête + contenu + onglets du bas (la barre latérale s'ouvre en tiroir
 * par l'onglet « Menu »). Ordinateur : barre latérale + en-tête + contenu.
 */
export function AppShell({
  config,
  user,
  accountHref,
  onLogout,
  headerActions,
  children,
}: AppShellProps) {
  return (
    <SidebarProvider>
      <AppSidebar
        config={config}
        user={user}
        accountHref={accountHref}
        onLogout={onLogout}
      />

      <SidebarInset>
        <AppHeader config={config} actions={headerActions} />

        <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-1 flex-col overflow-x-clip px-3 pt-3 pb-[calc(5rem+env(safe-area-inset-bottom))] md:px-6 md:pt-6 md:pb-6">
          <AppBreadcrumbs />
          {children ?? <Outlet />}
        </div>

        <MobileTabBar config={config} />
      </SidebarInset>
    </SidebarProvider>
  );
}
