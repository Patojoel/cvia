import { MenuIcon } from "lucide-react";
import { NavLink } from "react-router-dom";

import { useSidebar } from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { navBadgeClassName } from "./navBadge";
import { getMobileTabs } from "./navigation";
import type { AppShellConfig, AppShellLink } from "./types";
import { useActiveEntry } from "./useActiveEntry";

const tabClassName =
  "flex h-full min-h-11 w-full flex-col items-center justify-center gap-1 text-[0.6875rem] font-medium text-muted-foreground outline-none focus-visible:bg-muted";

function Tab({ link, isActive }: { link: AppShellLink; isActive: boolean }) {
  const { formatMessage } = useI18n();
  const title = formatMessage({ id: link.tabTitleId ?? link.titleId });

  if (link.featured) {
    return (
      <NavLink
        to={link.href}
        aria-current={isActive ? "page" : undefined}
        className="group flex h-full flex-col items-center justify-end gap-1 pb-1.5 text-[0.6875rem] font-medium text-foreground outline-none"
      >
        <span className="-mt-8 flex size-12.5 items-center justify-center rounded-full bg-primary text-primary-foreground ring-4 ring-card group-focus-visible:ring-ring">
          <link.icon className="size-6" aria-hidden="true" />
        </span>
        <span className="whitespace-nowrap">{title}</span>
      </NavLink>
    );
  }

  return (
    <NavLink
      to={link.href}
      aria-current={isActive ? "page" : undefined}
      onFocus={() => void link.preload?.()}
      onPointerDown={() => void link.preload?.()}
      className={cn(tabClassName, isActive && "text-primary")}
    >
      <span className="relative">
        <link.icon className="size-6" aria-hidden="true" />
        {link.badge ? (
          <span
            className={cn(
              navBadgeClassName,
              "absolute -top-2 left-3.5 ring-2 ring-card",
            )}
          >
            {link.badge}
          </span>
        ) : null}
      </span>
      <span className="max-w-full truncate px-1">{title}</span>
    </NavLink>
  );
}

/** Onglets en bas d'écran, à portée de pouce (mobile seulement). */
export function MobileTabBar({ config }: { config: AppShellConfig }) {
  const { formatMessage } = useI18n();
  const { isActive } = useActiveEntry(config);
  const { setOpenMobile } = useSidebar();
  const { tabs, hasMore } = getMobileTabs(config);

  return (
    <nav
      aria-label={formatMessage({ id: "nav.main" })}
      className="pb-safe fixed inset-x-0 bottom-0 z-30 border-t bg-card group-has-data-[slot=app-shell-action-bar]/shell:hidden md:hidden"
    >
      <ul
        className="grid h-16"
        style={{
          gridTemplateColumns: `repeat(${tabs.length + (hasMore ? 1 : 0)}, minmax(0, 1fr))`,
        }}
      >
        {tabs.map((link) => (
          <li key={link.href}>
            <Tab link={link} isActive={isActive(link.href)} />
          </li>
        ))}

        {hasMore ? (
          <li>
            <button
              type="button"
              className={tabClassName}
              onClick={() => setOpenMobile(true)}
            >
              <MenuIcon className="size-6" aria-hidden="true" />
              <span>{formatMessage({ id: "appShell.menu" })}</span>
            </button>
          </li>
        ) : null}
      </ul>
    </nav>
  );
}
