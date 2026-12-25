import { DownloadIcon, HouseIcon, PencilIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Mascot } from "@/components/mascot";
import { PageLoader } from "@/components/feedback/Loaders";
import { FocusActions } from "@/components/focus-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { tailorCost } from "../../../models/CoverLetter";
import { FirstCvScreen } from "../first-cv/components/FirstCvScreen";
import { OptionCard } from "../first-cv/components/OptionCard";
import { PaperCard } from "../first-cv/components/PaperCard";
import { useCvReadyPage, type CvReadyPageBehavior } from "./useCvReadyPage";

/** Fin du premier CV : un vrai résultat à garder, puis l'étape suivante. */
export function CvReadyPageView() {
  const { formatMessage } = useI18n();
  const page = useCvReadyPage();

  const title = formatMessage({ id: "firstCv.createTitle" });

  if (page.isError)
    return (
      <FirstCvScreen title={title}>
        <QueryError
          error={page.loadError}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      </FirstCvScreen>
    );
  if (!page.document)
    return (
      <FirstCvScreen title={title}>
        <PageLoader label={formatMessage({ id: "loading.cv" })} />
      </FirstCvScreen>
    );

  return (
    <FirstCvScreen title={title} actions={<ReadyActions page={page} />}>
      <Mascot mood="yes" className="mx-auto w-28" />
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
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}
    </FirstCvScreen>
  );
}

function ReadyActions({ page }: { page: CvReadyPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <FocusActions>
      <div className="grid w-full grid-cols-[auto_minmax(0,1fr)] gap-2 md:flex md:w-auto">
        <Link
          to={candidatePaths.cvEdit}
          className={buttonVariants({
            variant: "outline",
            size: "lg",
            className: "px-3",
          })}
        >
          <PencilIcon aria-hidden="true" />
          {formatMessage({ id: "firstCv.ready.edit" })}
        </Link>
        <Link
          to={candidatePaths.home}
          className={buttonVariants({
            variant: "outline",
            size: "lg",
            className: "px-3",
          })}
        >
          <HouseIcon aria-hidden="true" />
          {formatMessage({ id: "firstCv.ready.home" })}
        </Link>
        <Button
          pendingLabel={
            page.isDownloading && formatMessage({ id: "loading.pdf" })
          }
          size="lg"
          className="col-span-2 min-w-0 px-3"
          disabled={!page.canDownload}
          onClick={page.download}
        >
          <DownloadIcon aria-hidden="true" />
          {formatMessage({ id: "documents.actions.download" })}
        </Button>
      </div>
    </FocusActions>
  );
}
