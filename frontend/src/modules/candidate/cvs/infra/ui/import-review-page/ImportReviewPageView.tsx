import { CheckIcon, MinusIcon } from "lucide-react";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { PaperCard } from "../first-cv/components/PaperCard";
import { useImportReviewPage } from "./useImportReviewPage";

/** E07 : « Votre CV est lu » : ce qui a été trouvé, puis la vérification étape par étape. */
export function ImportReviewPageView() {
  const { formatMessage } = useI18n();
  const page = useImportReviewPage();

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
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-64 w-full rounded-2xl" />
      </section>
    );

  const { document } = page;
  const found = [
    {
      label: formatMessage({ id: "firstCv.read.name" }),
      isFound: document.identity.fullName !== "",
    },
    ...(["experiences", "educations", "skills", "languages"] as const).map(
      (section) => ({
        label: formatMessage({
          id: `firstCv.read.${section}`,
          values: { count: document[section].length },
        }),
        isFound: document[section].length > 0,
      }),
    ),
  ];

  return (
    <section className="flex flex-1 flex-col gap-3">
      <div className="flex flex-col gap-1">
        <h2 className="text-[1.375rem] leading-tight">
          {formatMessage({ id: "firstCv.read.title" })}
        </h2>
        <p className="text-[0.9375rem] text-muted-foreground">
          {formatMessage({ id: "firstCv.read.hint" })}
        </p>
      </div>
      <div className="grid items-start gap-3 md:grid-cols-2">
        <PaperCard document={document} />
        <ul className="surface px-3">
          {found.map(({ label, isFound }) => (
            <li
              key={label}
              className="flex min-h-12 items-center justify-between gap-3 not-last:border-b"
            >
              <span
                className={isFound ? "font-medium" : "text-muted-foreground"}
              >
                {label}
              </span>
              {isFound ? (
                <CheckIcon className="size-5 text-success" aria-hidden="true" />
              ) : (
                <MinusIcon
                  className="size-5 text-muted-foreground"
                  aria-hidden="true"
                />
              )}
            </li>
          ))}
        </ul>
      </div>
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
          onClick={page.check}
        >
          {page.pending && <Spinner />}
          {formatMessage({ id: "firstCv.read.check" })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
