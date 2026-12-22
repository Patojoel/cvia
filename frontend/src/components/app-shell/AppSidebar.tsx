import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarRail,
} from "@/components/ui/sidebar";

import { SidebarBrand } from "./SidebarBrand";
import { SidebarNav } from "./SidebarNav";
import type { AppShellConfig, AppShellUser } from "./types";
import { UserMenu } from "./UserMenu";

interface AppSidebarProps {
  config: AppShellConfig;
  user?: AppShellUser;
  accountHref?: string;
  onLogout?: () => void;
}

/** Barre latérale : fixe sur ordinateur (réductible aux icônes), en tiroir sur mobile. */
export function AppSidebar({
  config,
  user,
  accountHref,
  onLogout,
}: AppSidebarProps) {
  return (
    <Sidebar collapsible="icon">
      <SidebarHeader>
        <SidebarBrand config={config} />
      </SidebarHeader>

      <SidebarContent>
        <SidebarNav config={config} />
      </SidebarContent>

      {user ? (
        <SidebarFooter>
          <UserMenu user={user} accountHref={accountHref} onLogout={onLogout} />
        </SidebarFooter>
      ) : null}

      <SidebarRail />
    </Sidebar>
  );
}
