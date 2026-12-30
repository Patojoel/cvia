import { ChevronLeftIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link, useLocation, useMatches } from "react-router-dom";

import { LanguageToggle } from "@/components/ui/language-toggle";
import { SidebarTrigger } from "@/components/ui/sidebar";
import { ThemeToggle } from "@/components/ui/theme-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { breadcrumbTrail } from "./breadcrumbs";
import { headerButtonClassName } from "./headerButton";
import { headerBack } from "./navigation";
import type { AppShellConfig } from "./types";
import { useActiveEntry } from "./useActiveEntry";

interface AppHeaderProps {
  config: AppShellConfig;
  actions?: ReactNode;
  titleRef: (element: HTMLElement | null) => void;
  actionRef: (element: HTMLElement | null) => void;
}

/**
 * En-tête. Mobile : bandeau bleu avec Retour, titre centré et une action ;
 * l'accueil montre le nom de l'application. Ordinateur : bandeau clair avec le
 * titre, la langue et le thème (sur mobile, ils se règlent dans le profil).
 * Une page peut remplacer le titre et poser son action (`AppShellHeaderTitle`,
 * `AppShellHeaderAction`).
 */
export function AppHeader({
  config,
  actions,
  titleRef,
  actionRef,
}: AppHeaderProps) {
  const { formatMessage } = useI18n();
  const { pathname } = useLocation();
  const { activeEntry } = useActiveEntry(config);
  const trail = breadcrumbTrail(useMatches());

  const back = headerBack(config, pathname, trail);
  const isHome = activeEntry?.href === config.homeHref;
  const titleId =
    trail.at(-1)?.titleId ?? activeEntry?.titleId ?? config.brandId;
  // L'accueil a son propre h1 : la promesse.
  const Title = isHome ? "p" : "h1";

  return (
    <header className="sticky top-0 z-20 flex min-h-15 shrink-0 items-center gap-2 rounded-b-3xl bg-header px-3 py-2 text-header-foreground md:rounded-none md:rounded-tl-3xl md:bg-background md:px-4 md:text-foreground">
      <SidebarTrigger className="max-md:hidden" />

      {back && (
        <Link
          to={back.href}
          className={cn(
            headerButtonClassName,
            "md:w-auto md:gap-1 md:pr-3 md:pl-2 md:text-sm md:font-medium",
            !back.onMobile && "max-md:hidden",
          )}
        >
          <ChevronLeftIcon aria-hidden="true" />
          <span className="max-md:sr-only">
            {formatMessage({ id: "appShell.back" })}
          </span>
        </Link>
      )}
      {/* Garde le titre au centre sur téléphone, sans Retour. */}
      {!back?.onMobile && !isHome && (
        <span className="w-11 shrink-0 md:hidden" />
      )}

      <Title
        className={cn(
          "min-w-0 flex-1 truncate font-heading text-[1.0625rem] font-semibold md:text-left md:text-xl",
          !isHome && "text-center",
        )}
      >
        <span ref={titleRef} className="peer" />
        <span className="peer-[:not(:empty)]:hidden">
          {isHome ? (
            <>
              <span className="md:hidden">
                {formatMessage({ id: config.brandId })}
              </span>
              <span className="max-md:hidden">
                {formatMessage({ id: titleId })}
              </span>
            </>
          ) : (
            formatMessage({ id: titleId })
          )}
        </span>
      </Title>

      <div className="flex min-w-11 shrink-0 items-center justify-end gap-1">
        <div ref={actionRef} className="contents" />
        {actions}
        <div className="flex items-center max-md:hidden">
          <LanguageToggle />
          <ThemeToggle />
        </div>
      </div>
    </header>
  );
}
