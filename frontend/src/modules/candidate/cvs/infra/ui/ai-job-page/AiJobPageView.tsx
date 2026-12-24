import { ChevronLeftIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { ImportFileIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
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
    <section className="flex flex-1 flex-col items-center gap-4 pt-6 text-center">
      {page.isFailed ? (
        <ImportFileIllustration />
      ) : (
        <div className="relative overflow-hidden rounded-2xl">
          <ImportFileIllustration className="h-44" />
          <span
            aria-hidden="true"
            className="absolute inset-x-6 top-0 h-1 animate-scan rounded-full bg-highlight motion-reduce:hidden"
          />
        </div>
      )}
      {page.isFailed ? (
        <>
          <h2 className="text-xl">
            {formatMessage({ id: "cvs.job.failedTitle" })}
          </h2>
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
          <h2 className="text-xl" aria-live="polite">
            {formatMessage({
              id:
                page.kind === "cv.import"
                  ? "cvs.job.readingTitle"
                  : page.kind === "photo.retouch"
                    ? "cvs.job.retouchingTitle"
                    : "cvs.job.composingTitle",
            })}
          </h2>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "cvs.job.wait" })}
          </p>
        </>
      )}
    </section>
  );
}
