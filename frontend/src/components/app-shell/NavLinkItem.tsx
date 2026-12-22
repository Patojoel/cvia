import { NavLink } from "react-router-dom";

import {
  SidebarMenuBadge,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { navBadgeClassName } from "./navBadge";
import type { AppShellLink } from "./types";

/** Lien simple de la barre latérale. Un vrai lien : Ctrl/Cmd + clic ouvre un onglet. */
export function NavLinkItem({
  link,
  isActive,
}: {
  link: AppShellLink;
  isActive: boolean;
}) {
  const { formatMessage } = useI18n();
  const { setOpenMobile } = useSidebar();
  const title = formatMessage({ id: link.titleId });

  return (
    <SidebarMenuItem>
      <SidebarMenuButton
        tooltip={title}
        isActive={isActive}
        render={
          <NavLink
            to={link.href}
            aria-current={isActive ? "page" : undefined}
            onClick={() => setOpenMobile(false)}
            onPointerEnter={() => void link.preload?.()}
            onFocus={() => void link.preload?.()}
          />
        }
      >
        <link.icon aria-hidden="true" />
        <span>{title}</span>
      </SidebarMenuButton>
      {link.badge ? (
        <SidebarMenuBadge
          className={cn(
            navBadgeClassName,
            "right-2 peer-hover/menu-button:text-primary-foreground peer-data-active/menu-button:text-primary-foreground",
          )}
        >
          {link.badge}
        </SidebarMenuBadge>
      ) : null}
    </SidebarMenuItem>
  );
}
