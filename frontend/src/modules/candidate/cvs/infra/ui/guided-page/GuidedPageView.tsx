import {
  ChevronLeftIcon,
  ChevronRightIcon,
  SkipForwardIcon,
  WalletIcon,
} from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { Progress, ProgressLabel } from "@/components/ui/progress";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { FileTextIcon } from "lucide-react";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { GuidedQuestion } from "./components/GuidedQuestion";
import { useGuidedPage } from "./useGuidedPage";

/** E06 : le parcours guidé, une question par écran, puis l'écran de fin (UC-031). */
export function GuidedPageView() {
  const { formatMessage } = useI18n();
  const page = useGuidedPage();

  if (page.isInitialLoading || (!page.document && !page.isError)) {
    return (
      <section className="flex flex-col gap-4">
        <Skeleton className="h-4 w-40" />
        <Skeleton className="h-8 w-64" />
        <Skeleton className="h-12 w-full" />
      </section>
    );
  }
  if (page.isError || !page.document) {
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  const error = page.errorMessage && (
    <Alert variant="destructive">
      <AlertDescription className="flex flex-col gap-3">
        {page.errorMessage}
        {page.isInsufficient && (
          <Link
            to={candidatePaths.credits}
            className={buttonVariants({ variant: "outline" })}
          >
            <WalletIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.topUp" })}
          </Link>
        )}
      </AlertDescription>
    </Alert>
  );

  if (page.isFinish) {
    return (
      <section className="flex flex-col gap-4">
        <div className="space-y-2">
          <p className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">
            {formatMessage({ id: "cvs.guided.allSections" })}
          </p>
          <h1 className="text-xl">
            {formatMessage({ id: "cvs.guided.finishTitle" })}
          </h1>
          <p className="text-sm text-muted-foreground">
            {formatMessage({
              id: page.forOffer
                ? "cvs.guided.finishBodyOffer"
                : "cvs.guided.finishBody",
            })}
          </p>
        </div>
        <ListGroup>
          {page.summaries.map((summary) => (
            <ListRow
              key={summary.section}
              icon={FileTextIcon}
              title={formatMessage({ id: `cvs.sections.${summary.section}` })}
              value={
                summary.skipped
                  ? formatMessage({ id: "cvs.guided.skipped" })
                  : formatMessage({
                      id: "cvs.guided.entries",
                      values: { count: summary.count },
                    })
              }
              trailing={
                <ChevronRightIcon
                  className="size-5 text-muted-foreground"
                  aria-hidden="true"
                />
              }
              onClick={() => page.openSection(summary.section)}
            />
          ))}
        </ListGroup>
        {page.balance !== undefined && (
          <p className="flex justify-between rounded-xl border bg-card px-4 py-3 text-sm">
            <span>
              {formatMessage({
                id: "cvs.balance",
                values: { count: page.balance },
              })}
            </span>
            <span className="text-muted-foreground">
              {formatMessage({
                id: "cvs.balanceAfter",
                values: { count: page.balanceAfter ?? 0 },
              })}
            </span>
          </p>
        )}
        {!page.canCreate && (
          <p className="text-sm text-destructive">
            {formatMessage({ id: "cvs.errors.CV_DRAFT_INCOMPLETE" })}
          </p>
        )}
        {!page.canAfford && page.balance !== undefined && (
          <Alert>
            <AlertDescription className="flex flex-col gap-3">
              {formatMessage({ id: "cvs.guided.notEnough" })}
              <Link
                to={candidatePaths.credits}
                className={buttonVariants({ variant: "outline" })}
              >
                <WalletIcon aria-hidden="true" />
                {formatMessage({ id: "cvs.topUp" })}
              </Link>
            </AlertDescription>
          </Alert>
        )}
        {error}
        <AppShellActionBar>
          <Button
            size="lg"
            className="w-full md:w-auto md:px-8"
            disabled={page.saving || !page.canCreate || !page.canAfford}
            onClick={page.create}
          >
            {page.saving && <Spinner />}
            {formatMessage({
              id: page.forOffer
                ? "cvs.guided.createForOffer"
                : "cvs.guided.create",
              values: {
                cost: formatMessage({
                  id: "cvs.cost",
                  values: { count: page.cost },
                }),
              },
            })}
          </Button>
        </AppShellActionBar>
      </section>
    );
  }

  const progress = page.progress!;
  const question = page.step as Exclude<typeof page.step, "finish">;
  return (
    <section className="flex flex-col gap-4">
      <Progress value={progress.percent}>
        <ProgressLabel>
          {formatMessage({
            id: "cvs.guided.progress",
            values: {
              section: progress.sectionNumber,
              total: progress.sectionCount,
              name: formatMessage({ id: `cvs.sections.${progress.section}` }),
            },
          })}
        </ProgressLabel>
      </Progress>
      {progress.questionCount > 1 && (
        <p className="text-xs text-muted-foreground">
          {formatMessage({
            id: "cvs.guided.question",
            values: {
              n: progress.questionNumber,
              total: progress.questionCount,
            },
          })}
        </p>
      )}
      <div className="space-y-2">
        <h1 className="text-xl">
          {formatMessage({ id: `cvs.guided.questions.${question}.title` })}
        </h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: `cvs.guided.questions.${question}.body` })}
        </p>
      </div>

      <GuidedQuestion
        question={question}
        document={page.document}
        onChange={page.change}
      />

      {error}

      <div className="flex items-center justify-between gap-2">
        <Button
          type="button"
          variant="ghost"
          onClick={page.back}
          disabled={!page.canGoBack || page.saving}
        >
          <ChevronLeftIcon />
          {formatMessage({ id: "cvs.guided.back" })}
        </Button>
        <Button
          type="button"
          variant="ghost"
          onClick={page.skip}
          disabled={page.saving}
        >
          <SkipForwardIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.guided.skip" })}
        </Button>
      </div>
      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "cvs.guided.keptHint" })}
      </p>

      <AppShellActionBar>
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={page.saving}
          onClick={page.next}
        >
          {page.saving && <Spinner />}
          {formatMessage({ id: "cvs.guided.next" })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
