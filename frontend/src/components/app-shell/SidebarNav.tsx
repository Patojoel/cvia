import {
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarMenu,
} from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { NavCollapsibleItem } from "./NavCollapsibleItem";
import { NavLinkItem } from "./NavLinkItem";
import type { AppShellConfig } from "./types";
import { useActiveEntry } from "./useActiveEntry";

/** Groupes de liens de la barre latérale. */
export function SidebarNav({ config }: { config: AppShellConfig }) {
  const { formatMessage } = useI18n();
  const { isActive } = useActiveEntry(config);

  return config.navigation.map((group, index) => (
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
  ));
}
