import { Fragment } from "react";
import { Link, useMatches } from "react-router-dom";

import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { breadcrumbTrail } from "./breadcrumbs";

/**
 * Fil d'Ariane de la page courante, lu dans `handle.crumbs` des routes. Sur
 * mobile, le Retour de l'en-tête en tient lieu.
 */
export function AppBreadcrumbs() {
  const { formatMessage } = useI18n();
  const trail = breadcrumbTrail(useMatches());
  if (trail.length === 0) return null;

  return (
    <Breadcrumb
      aria-label={formatMessage({ id: "appShell.breadcrumb" })}
      className="-mt-2 mb-2 max-md:hidden"
    >
      <BreadcrumbList className="flex-nowrap">
        {trail.map((crumb, index) => {
          const title = formatMessage({ id: crumb.titleId });
          return (
            <Fragment key={`${crumb.titleId}-${index}`}>
              {index > 0 && <BreadcrumbSeparator />}
              <BreadcrumbItem>
                {crumb.href ? (
                  <BreadcrumbLink render={<Link to={crumb.href} />}>
                    {title}
                  </BreadcrumbLink>
                ) : (
                  <BreadcrumbPage>{title}</BreadcrumbPage>
                )}
              </BreadcrumbItem>
            </Fragment>
          );
        })}
      </BreadcrumbList>
    </Breadcrumb>
  );
}
