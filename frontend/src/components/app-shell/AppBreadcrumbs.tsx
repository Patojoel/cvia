import { Fragment } from "react";
import { Link, useMatches } from "react-router-dom";

import {
  Breadcrumb,
  BreadcrumbEllipsis,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { breadcrumbTrail, isFoldedOnMobile } from "./breadcrumbs";

/** Fil d'Ariane de la page courante, lu dans `handle.crumbs` des routes. */
export function AppBreadcrumbs() {
  const { formatMessage } = useI18n();
  const trail = breadcrumbTrail(useMatches());
  if (trail.length === 0) return null;

  const folded = trail.some((_, i) => isFoldedOnMobile(i, trail.length));

  return (
    <Breadcrumb
      aria-label={formatMessage({ id: "appShell.breadcrumb" })}
      className="-mt-1 mb-1"
    >
      <BreadcrumbList className="flex-nowrap">
        {trail.map((crumb, index) => {
          const hidden = isFoldedOnMobile(index, trail.length);
          const title = formatMessage({ id: crumb.titleId });
          return (
            <Fragment key={`${crumb.titleId}-${index}`}>
              {index > 0 && (
                <BreadcrumbSeparator
                  className={cn(hidden && "hidden md:block")}
                />
              )}
              <BreadcrumbItem className={cn(hidden && "hidden md:inline-flex")}>
                {crumb.href ? (
                  <BreadcrumbLink render={<Link to={crumb.href} />}>
                    {title}
                  </BreadcrumbLink>
                ) : (
                  <BreadcrumbPage>{title}</BreadcrumbPage>
                )}
              </BreadcrumbItem>
              {index === 0 && folded && (
                <>
                  <BreadcrumbSeparator className="md:hidden" />
                  <BreadcrumbItem className="md:hidden">
                    <BreadcrumbEllipsis />
                  </BreadcrumbItem>
                </>
              )}
            </Fragment>
          );
        })}
      </BreadcrumbList>
    </Breadcrumb>
  );
}
