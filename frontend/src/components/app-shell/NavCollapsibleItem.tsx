import { ChevronRightIcon } from "lucide-react";
import { NavLink } from "react-router-dom";

import {
  Collapsible,
  CollapsiblePanel,
  CollapsiblePrimitive,
} from "@/components/ui/collapsible";
import {
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarMenuSub,
  SidebarMenuSubButton,
  SidebarMenuSubItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AppShellLink } from "./types";

/** Lien à sous-pages : ouvert d'office si l'une d'elles est affichée. */
export function NavCollapsibleItem({
  link,
  isActive,
}: {
  link: AppShellLink;
  isActive: (href: string) => boolean;
}) {
  const { formatMessage } = useI18n();
  const { state, isMobile, setOpen, setOpenMobile } = useSidebar();
  const items = link.items ?? [];
  const title = formatMessage({ id: link.titleId });

  return (
    <Collapsible
      defaultOpen={items.some(({ href }) => isActive(href))}
      render={<SidebarMenuItem />}
    >
      <CollapsiblePrimitive.Trigger
        render={
          <SidebarMenuButton
            tooltip={title}
            className="group/collapsible"
            onClick={() => {
              // Sur la barre réduite aux icônes, on la déplie pour voir les sous-pages.
              if (!isMobile && state === "collapsed") setOpen(true);
            }}
          />
        }
      >
        <link.icon aria-hidden="true" />
        <span>{title}</span>
        <ChevronRightIcon
          aria-hidden="true"
          className="ml-auto text-muted-foreground transition-transform group-data-panel-open/collapsible:rotate-90 motion-reduce:transition-none"
        />
      </CollapsiblePrimitive.Trigger>

      <CollapsiblePanel>
        <SidebarMenuSub>
          {items.map((item) => (
            <SidebarMenuSubItem key={item.href}>
              <SidebarMenuSubButton
                isActive={isActive(item.href)}
                render={
                  <NavLink
                    to={item.href}
                    end
                    aria-current={isActive(item.href) ? "page" : undefined}
                    onClick={() => setOpenMobile(false)}
                  />
                }
              >
                <span>{formatMessage({ id: item.titleId })}</span>
              </SidebarMenuSubButton>
            </SidebarMenuSubItem>
          ))}
        </SidebarMenuSub>
      </CollapsiblePanel>
    </Collapsible>
  );
}
