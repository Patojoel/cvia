import { Navigate } from "react-router-dom";

import { PageLoader } from "@/components/feedback/Loaders";
import { NotFoundIllustration } from "@/components/illustrations";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { SiteProject } from "../project/SiteProject";
import { PortfolioSite } from "../site/PortfolioSite";
import { usePublicSite } from "./usePublicSite";

/** UC-110 : le site d'un candidat, tel qu'un visiteur le voit. */
export function PublicSiteView() {
  const { formatMessage } = useI18n();
  const view = usePublicSite();

  if (view.isLoading)
    return (
      <main className="flex min-h-dvh flex-col p-3">
        <PageLoader label={formatMessage({ id: "loading.publicPage" })} />
      </main>
    );

  if (view.isGone)
    return (
      <main className="flex min-h-dvh flex-col items-center justify-center gap-3 p-3 text-center">
        <NotFoundIllustration />
        <h1 className="text-xl font-semibold">
          {formatMessage({ id: "publicPage.gone.title" })}
        </h1>
      </main>
    );

  if (view.isError || !view.site)
    return (
      <main className="mx-auto flex min-h-dvh max-w-lg flex-col justify-center p-3">
        <QueryError
          error={view.error}
          onRetry={view.retry}
          isRetrying={view.isRetrying}
        />
      </main>
    );

  if (view.isUnknownProject) return <Navigate to={view.homeHref} replace />;

  return (
    <main>
      {view.slug === null ? (
        <PortfolioSite site={view.site} navigation={view.navigation} />
      ) : (
        <SiteProject
          key={view.slug}
          site={view.site}
          slug={view.slug}
          navigation={view.navigation}
        />
      )}
    </main>
  );
}
