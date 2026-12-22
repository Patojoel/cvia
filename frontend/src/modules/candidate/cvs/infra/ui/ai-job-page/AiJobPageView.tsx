import { ChevronLeftIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { GuidedQuestionsIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useAiJobPage } from "./useAiJobPage";

/** L'attente d'une tâche IA payante, puis son issue. */
export function AiJobPageView() {
  const { formatMessage } = useI18n();
  const page = useAiJobPage();

  if (page.isError) {
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  return (
    <section className="flex flex-col items-center gap-4 py-6 text-center">
      <GuidedQuestionsIllustration />
      {page.isFailed ? (
        <>
          <h1 className="text-xl">
            {formatMessage({ id: "cvs.job.failedTitle" })}
          </h1>
          <Alert variant="destructive" className="text-left">
            <AlertDescription>{page.failure}</AlertDescription>
          </Alert>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "cvs.job.refunded" })}
          </p>
          <AppShellActionBar>
            <Link
              to={candidatePaths.globalCv}
              className={buttonVariants({
                size: "lg",
                className: "w-full md:w-auto md:px-8",
              })}
            >
              <ChevronLeftIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.job.back" })}
            </Link>
          </AppShellActionBar>
        </>
      ) : (
        <>
          <Spinner className="size-8" />
          <h1 className="text-xl" aria-live="polite">
            {formatMessage({
              id:
                page.kind === "cv.import"
                  ? "cvs.job.readingTitle"
                  : page.kind === "photo.retouch"
                    ? "cvs.job.retouchingTitle"
                    : "cvs.job.composingTitle",
            })}
          </h1>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "cvs.job.wait" })}
          </p>
        </>
      )}
    </section>
  );
}
