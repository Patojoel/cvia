import { FileTextIcon, ListChecksIcon, SendIcon } from "lucide-react";
import { Link, useParams } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { Mascot } from "@/components/mascot";
import { PageLoader, TaskLoader } from "@/components/feedback/Loaders";
import { AppShellActionBar, AppShellHeaderTitle } from "@/components/app-shell";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { FindOffersCardView } from "@/modules/candidate/job-searches/infra/ui/find-offers-card/FindOffersCardView";
import { StickyPaper } from "@/modules/candidate/documents/infra/ui/components/StickyPaper";
import { ShareLinkView } from "@/modules/candidate/sharing/infra/ui/share-link/ShareLinkView";

import { PaidRetry } from "../components/PaidRetry";
import { TranslateCvView } from "../translate-cv/TranslateCvView";
import { PushToGlobalSheetView } from "../push-to-global/PushToGlobalSheetView";
import { LiveTailoringView } from "./components/LiveTailoringView";
import { AskedLinksCard } from "./components/AskedLinksCard";
import { TailoredCvPaper } from "./components/TailoredCvPaper";
import { TailoredCvSheets } from "./components/TailoredCvSheets";
import {
  ChangeList,
  ResultActions,
  ResultCard,
  ResultHero,
  ScoreCards,
} from "./components/TailoredResult";
import { useTailoredCvPage } from "./useTailoredCvPage";

/** E11, E12 (UC-060, UC-069) : le CV qui s'adapte en direct, puis son score, ses changements et la suite. */
export function TailoredCvPageView() {
  const { tailoredCvId } = useParams();
  // Un autre CV (copie, traduction) repart d'un écran neuf.
  return <TailoredCv key={tailoredCvId} />;
}

function TailoredCv() {
  const { formatMessage } = useI18n();
  const page = useTailoredCvPage();

  if (page.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.cv" })} />;

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (page.isTranslating)
    return (
      <>
        <AppShellHeaderTitle>{page.title}</AppShellHeaderTitle>
        <TaskLoader
          mood="write"
          label={formatMessage({ id: "loading.translation" })}
          hint={formatMessage({ id: "cvs.translation.waitHint" })}
        />
      </>
    );

  if (page.live)
    return (
      <LiveTailoringView
        live={page.live}
        title={page.title}
        leaveHref={page.leaveHref}
      />
    );

  if (page.failure !== null)
    return (
      <section className="flex flex-1 flex-col gap-4 py-6">
        <Mascot mood="sorry" className="mx-auto w-32" />
        <h2 className="text-center text-xl">
          {formatMessage({
            id: page.isTranslation
              ? "cvs.translation.failed"
              : "cvs.tailored.failed.title",
          })}
        </h2>
        {/* Un seul message : le refus de la nouvelle demande remplace le premier. */}
        <ActionError message={page.aiRetry.errorMessage ?? page.failure} />
        <p className="text-center text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.tailored.failed.refund" })}
        </p>
        <AppShellActionBar>
          <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row">
            {page.aiRetry.action && (
              <PaidRetry
                cost={page.aiRetry.action.cost}
                sending={page.aiRetry.action.sending}
                onRetry={page.aiRetry.action.run}
                className="md:w-auto md:px-8"
              />
            )}
            <Link
              to={page.offerHref}
              className={buttonVariants({
                size: "lg",
                variant: page.aiRetry.action ? "outline" : "default",
                className: "w-full md:w-auto md:px-8",
              })}
            >
              <FileTextIcon aria-hidden="true" />
              {formatMessage({
                id: page.isTranslation
                  ? "cvs.translation.back"
                  : "cvs.tailored.failed.back",
              })}
            </Link>
          </div>
        </AppShellActionBar>
      </section>
    );

  if (!page.cv || !page.document) return null;

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>{page.cv.title}</AppShellHeaderTitle>
      <ResultHero page={page} />

      <div className="grid grid-cols-1 gap-3 md:grid-cols-[minmax(0,1fr)_22rem] md:items-start md:gap-4">
        <StickyPaper
          label={formatMessage({ id: "cvs.tailored.previewLabel" })}
          className="rounded-3xl bg-secondary max-md:hidden"
        >
          <div className="p-6">
            <TailoredCvPaper page={page} fullLength />
          </div>
        </StickyPaper>
        <div className="flex min-w-0 flex-col gap-3">
          <ResultCard page={page} />
          <ActionError message={page.errorMessage} onRetry={page.retryAction} />
          <ScoreCards page={page} />
          <AskedLinksCard page={page} />
          <ChangeList page={page} />
          <ResultActions page={page} />
          <ShareLinkView page={{ kind: "cv", tailoredCvId: page.cv.id }} />
          <TranslateCvView sourceCvId={page.cv.id} language={page.language} />
          <FindOffersCardView tailoredCvId={page.cv.id} />
          <p className="px-1 text-center text-xs text-muted-foreground">
            {formatMessage({
              id: "cvs.tailored.createdOn",
              values: { date: page.createdOn },
            })}
          </p>
        </div>
      </div>

      {page.hasOffer && (
        <AppShellActionBar>
          <div className="flex w-full gap-2 md:justify-end">
            {page.changes.total > 0 && (
              <Link
                to={page.changes.hrefOf()}
                className={buttonVariants({
                  size: "lg",
                  variant: "outline",
                  className: "flex-1 px-3 md:flex-none md:px-8",
                })}
              >
                <ListChecksIcon aria-hidden="true" />
                {formatMessage({ id: "tailoring.result.review" })}
              </Link>
            )}
            <Link
              to={page.resumeHref ?? page.application.href}
              replace={page.resumeHref !== null}
              className={buttonVariants({
                size: "lg",
                className: "min-w-0 flex-[1.5] px-3 md:flex-none md:px-8",
              })}
            >
              <SendIcon aria-hidden="true" />
              {formatMessage({
                id: page.resumeHref
                  ? "applications.apply.resume"
                  : page.application.isSent
                    ? "applications.link.see"
                    : "applications.link.apply",
              })}
            </Link>
          </div>
        </AppShellActionBar>
      )}

      <TailoredCvSheets page={page} />
      <PushToGlobalSheetView push={page.push} />
    </section>
  );
}
