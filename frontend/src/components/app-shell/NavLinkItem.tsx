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
        className="h-11 gap-3 rounded-full px-3 text-[0.9375rem] font-medium data-active:bg-sidebar-primary data-active:text-sidebar-primary-foreground [&_svg]:size-5"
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
            "top-3! right-3 bg-highlight text-highlight-foreground peer-hover/menu-button:text-highlight-foreground peer-data-active/menu-button:text-highlight-foreground",
          )}
        >
          {link.badge}
        </SidebarMenuBadge>
      ) : null}
    </SidebarMenuItem>
  );
}
