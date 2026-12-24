import { NavLink } from "react-router-dom";

import {
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { NavCollapsibleItem } from "./NavCollapsibleItem";
import { NavLinkItem } from "./NavLinkItem";
import { splitFeatured } from "./navigation";
import type { AppShellConfig, AppShellLink } from "./types";
import { useActiveEntry } from "./useActiveEntry";

/** Barre latérale : l'action principale en bouton, puis les groupes de liens. */
export function SidebarNav({ config }: { config: AppShellConfig }) {
  const { formatMessage } = useI18n();
  const { isActive } = useActiveEntry(config);

  const { featured, groups } = splitFeatured(config);

  return (
    <>
      {featured ? <FeaturedLink link={featured} /> : null}
      {groups.map((group, index) => (
        <SidebarGroup key={group.labelId ?? index}>
          {group.labelId ? (
            <SidebarGroupLabel>
              {formatMessage({ id: group.labelId })}
            </SidebarGroupLabel>
          ) : null}
          <SidebarGroupContent>
            <SidebarMenu>
              {group.links.map((link) =>
                link.items?.length ? (
                  <NavCollapsibleItem
                    key={link.href}
                    link={link}
                    isActive={isActive}
                  />
                ) : (
                  <NavLinkItem
                    key={link.href}
                    link={link}
                    isActive={isActive(link.href)}
                  />
                ),
              )}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      ))}
    </>
  );
}

function FeaturedLink({ link }: { link: AppShellLink }) {
  const { formatMessage } = useI18n();
  const { setOpenMobile } = useSidebar();
  const title = formatMessage({ id: link.titleId });

  return (
    <SidebarGroup>
      <SidebarMenu>
        <SidebarMenuItem>
          <SidebarMenuButton
            tooltip={title}
            className="h-11.5 justify-center gap-2 rounded-full bg-highlight text-[0.9375rem] font-semibold text-highlight-foreground hover:bg-highlight/90 hover:text-highlight-foreground active:bg-highlight/90 active:text-highlight-foreground [&_svg]:size-5"
            render={
              <NavLink
                to={link.href}
                onClick={() => setOpenMobile(false)}
                onPointerEnter={() => void link.preload?.()}
                onFocus={() => void link.preload?.()}
              />
            }
          >
            <link.icon aria-hidden="true" />
            <span className="group-data-[collapsible=icon]:hidden">
              {title}
            </span>
          </SidebarMenuButton>
        </SidebarMenuItem>
      </SidebarMenu>
    </SidebarGroup>
  );
}
