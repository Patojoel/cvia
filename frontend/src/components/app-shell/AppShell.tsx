import { useMemo, useState, type CSSProperties, type ReactNode } from "react";
import { Outlet } from "react-router-dom";

import { RouteLoader } from "@/components/feedback/RouteLoader";
import { SidebarInset, SidebarProvider } from "@/components/ui/sidebar";

import { AppBreadcrumbs } from "./AppBreadcrumbs";
import { AppHeader } from "./AppHeader";
import { AppSidebar } from "./AppSidebar";
import { HeaderSlotsContext } from "./headerSlots";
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
 * Mobile : en-tête bleu + contenu + onglets du bas (la barre latérale s'ouvre en
 * tiroir par l'onglet « Menu »). Un écran qui a une `AppShellActionBar` la montre à
 * la place des onglets : le Retour de l'en-tête suffit à en sortir.
 * Ordinateur : barre latérale bleue + en-tête clair + contenu.
 */
export function AppShell({
  config,
  user,
  accountHref,
  onLogout,
  headerActions,
  children,
}: AppShellProps) {
  const [title, setTitle] = useState<HTMLElement | null>(null);
  const [action, setAction] = useState<HTMLElement | null>(null);
  const slots = useMemo(() => ({ title, action }), [title, action]);

  return (
    <SidebarProvider
      className="md:bg-sidebar"
      style={{ "--sidebar-width": "13rem" } as CSSProperties}
    >
      <AppSidebar
        config={config}
        user={user}
        accountHref={accountHref}
        onLogout={onLogout}
      />

      <SidebarInset className="group/shell min-w-0 md:rounded-l-3xl">
        <AppHeader
          config={config}
          actions={headerActions}
          titleRef={setTitle}
          actionRef={setAction}
        />

        <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-1 flex-col overflow-x-clip px-3 pt-3 pb-[calc(6rem+env(safe-area-inset-bottom))] has-data-[slot=app-shell-action-bar]:pb-0 md:px-4 md:pb-4">
          <AppBreadcrumbs />
          <HeaderSlotsContext value={slots}>
            {children ?? <Outlet />}
          </HeaderSlotsContext>
        </div>

        <RouteLoader />
        <MobileTabBar config={config} />
      </SidebarInset>
    </SidebarProvider>
  );
}
