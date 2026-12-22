import { Link } from "react-router-dom";

import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
} from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AppShellConfig } from "./types";

/** Logo et nom de l'application, en tête de la barre latérale. */
export function SidebarBrand({ config }: { config: AppShellConfig }) {
  const { formatMessage } = useI18n();
  const brand = formatMessage({ id: config.brandId });

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <SidebarMenuButton size="lg" render={<Link to={config.homeHref} />}>
          <img
            src="/favicon.svg"
            alt=""
            className="size-8 shrink-0 rounded-lg"
          />
          <span className="truncate font-heading text-base">{brand}</span>
        </SidebarMenuButton>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}
