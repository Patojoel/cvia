import { ChevronRightIcon, FilePenLineIcon, PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { DailyAlertIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import { Paged } from "@/components/ui/pagination";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { AlertOffers } from "./components/AlertOffers";
import { MyAlerts } from "./components/MyAlerts";
import { NotifyCard } from "./components/NotifyCard";
import { useAlertsPage, type AlertsPageBehavior } from "./useAlertsPage";

const WIDE = "w-full md:w-auto md:px-8";

/** E22 : « À envoyer bientôt », « Nouvelles offres », « Mes alertes ». */
export function AlertsPageView() {
  const { formatMessage } = useI18n();
  const page = useAlertsPage();

  if (page.isInitialLoading)
    return <PageLoader label={formatMessage({ id: "loading.alerts" })} />;

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  const notify = page.settingsError ? (
    <QueryError
      error={page.settingsError}
      onRetry={page.retrySettings}
      isRetrying={page.isRetryingSettings}
    />
  ) : (
    page.settings && <NotifyCard settings={page.settings} />
  );

  return (
    <section className="flex flex-1 flex-col gap-3">
      {page.justCreated && (
        <>
          <p role="status" className="surface p-3 text-sm font-medium">
            {formatMessage({ id: "alerts.created" })}
          </p>
          {notify}
        </>
      )}
      <Deadlines page={page} />
      {page.isEmpty ? (
        <NoAlert page={page} />
      ) : (
        <>
          <AlertOffers page={page} />
          <MyAlerts page={page} />
        </>
      )}
      {!page.justCreated && notify}

      {page.canAdd && !page.needsCv && (
        <AppShellActionBar>
          <Link
            to={page.newAlertHref}
            className={buttonVariants({ size: "lg", className: WIDE })}
          >
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "alerts.create" })}
          </Link>
        </AppShellActionBar>
      )}
    </section>
  );
}

/** Rien à envoyer : le bloc n'existe pas. */
function Deadlines({ page }: { page: AlertsPageBehavior }) {
  const { formatMessage } = useI18n();
  const { deadlines, deadlinePages } = page;
  if (deadlines.length === 0) return null;

  return (
    <section aria-labelledby="deadlines" className="surface px-3 py-1">
      <h2 id="deadlines" className="pt-2 text-base font-semibold">
        {formatMessage({ id: "alerts.deadlines.heading" })}
      </h2>
      <Paged pagination={deadlinePages} barClassName="-mx-1 border-t py-1.5">
        <ul>
          {deadlines.map((offer) => (
            <li key={offer.offerId} className="not-last:border-b">
              <Link
                to={offer.href}
                className="flex min-h-13 items-center gap-3 py-2"
              >
                <span className="flex min-w-0 flex-1 flex-col wrap-anywhere">
                  <span className="text-[0.9375rem] font-medium">
                    {offer.title}
                  </span>
                  <span className="text-[0.8125rem] text-muted-foreground">
                    {offer.company}
                  </span>
                  <span className="text-[0.8125rem] font-medium text-warning">
                    {offer.before}
                  </span>
                </span>
                <ChevronRightIcon
                  className="size-5 shrink-0 text-muted-foreground"
                  aria-hidden="true"
                />
              </Link>
            </li>
          ))}
        </ul>
      </Paged>
    </section>
  );
}

function NoAlert({ page }: { page: AlertsPageBehavior }) {
  const { formatMessage } = useI18n();

  return (
    <div className="surface flex flex-col items-center gap-3 p-4 text-center">
      <DailyAlertIllustration />
      <p className="max-w-sm">
        {formatMessage({
          id: page.needsCv ? "alerts.noCv" : "alerts.empty",
        })}
      </p>
      {page.needsCv && (
        <Link
          to={page.createCvHref}
          className={buttonVariants({ size: "lg", className: WIDE })}
        >
          <FilePenLineIcon aria-hidden="true" />
          {formatMessage({ id: "jobSearches.form.createCv" })}
        </Link>
      )}
    </div>
  );
}
