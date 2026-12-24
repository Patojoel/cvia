import { DownloadIcon, PencilIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar, AppShellHeaderTitle } from "@/components/app-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { tailorCost } from "../../../models/CoverLetter";
import { DrawnTick } from "../first-cv/components/DrawnTick";
import { OptionCard } from "../first-cv/components/OptionCard";
import { PaperCard } from "../first-cv/components/PaperCard";
import { useCvReadyPage } from "./useCvReadyPage";

/** Fin du premier CV : un vrai résultat à garder, puis l'étape suivante. */
export function CvReadyPageView() {
  const { formatMessage } = useI18n();
  const page = useCvReadyPage();

  if (page.isError)
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (!page.document)
    return (
      <section className="flex flex-1 flex-col gap-3">
        <Skeleton className="mx-auto size-18 rounded-full" />
        <Skeleton className="h-60 rounded-2xl" />
      </section>
    );

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {formatMessage({ id: "firstCv.createTitle" })}
      </AppShellHeaderTitle>
      <DrawnTick />
      <div className="flex flex-col gap-1 text-center">
        <h2 className="text-[1.375rem] leading-tight">
          {formatMessage({
            id: "firstCv.ready.title",
            values: { name: page.firstName },
          })}
        </h2>
        <p className="text-[0.9375rem] text-muted-foreground">
          {formatMessage({ id: "firstCv.ready.hint" })}
        </p>
      </div>
      <PaperCard document={page.document} />
      <OptionCard
        Illustration={TailorCvIllustration}
        title={formatMessage({
          id: page.hasOffer
            ? "firstCv.ready.backToOffer"
            : "firstCv.ready.offer",
        })}
        hint={formatMessage({
          id: page.hasOffer
            ? "firstCv.ready.backToOfferHint"
            : "firstCv.ready.offerHint",
        })}
        price={{
          label: formatMessage({
            id: "cvs.cost",
            values: { count: tailorCost(false) },
          }),
          isFree: false,
        }}
        render={<Link to={page.offerHref} />}
      />
      {page.isDownloaded && (
        <p role="status" className="text-center text-sm">
          {formatMessage({ id: "firstCv.ready.downloaded" })}
        </p>
      )}
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}
      <AppShellActionBar>
        <div className="flex w-full gap-2 md:w-auto">
          <Link
            to={candidatePaths.cvEdit}
            className={buttonVariants({ variant: "outline", size: "lg" })}
          >
            <PencilIcon aria-hidden="true" />
            {formatMessage({ id: "firstCv.ready.edit" })}
          </Link>
          <Button
            size="lg"
            className="min-w-0 flex-1 px-3"
            disabled={!page.canDownload}
            onClick={page.download}
          >
            {page.isDownloading ? (
              <Spinner />
            ) : (
              <DownloadIcon aria-hidden="true" />
            )}
            {formatMessage({ id: "documents.actions.download" })}
          </Button>
        </div>
      </AppShellActionBar>
    </section>
  );
}
