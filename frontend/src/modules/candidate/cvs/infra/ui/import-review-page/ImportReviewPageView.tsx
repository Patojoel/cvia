import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CvDocumentEditor } from "../cv-editor/CvDocumentEditor";
import { useImportReviewPage } from "./useImportReviewPage";

/** E07 : vérifier l'import, section par section, avant d'enregistrer le CV global. */
export function ImportReviewPageView() {
  const { formatMessage } = useI18n();
  const page = useImportReviewPage();

  if (page.isError) {
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }
  if (page.isInitialLoading || !page.document) {
    return (
      <section className="flex flex-col gap-4">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-40 w-full" />
      </section>
    );
  }

  return (
    <section className="flex flex-col gap-4">
      <div className="space-y-2">
        <h1 className="text-xl">{formatMessage({ id: "cvs.review.title" })}</h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.review.body" })}
        </p>
      </div>
      {page.pointsCount > 0 && (
        <Alert>
          <AlertDescription>
            {formatMessage({
              id: "cvs.review.points",
              values: { count: page.pointsCount },
            })}
          </AlertDescription>
        </Alert>
      )}

      <CvDocumentEditor
        document={page.document}
        onChange={page.change}
        flagged={page.flagged}
        defaultOpen={page.flagged}
      />

      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.review.free" })}
      </p>
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={page.pending}
          onClick={page.save}
        >
          {page.pending && <Spinner />}
          {formatMessage({ id: "cvs.review.save" })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
