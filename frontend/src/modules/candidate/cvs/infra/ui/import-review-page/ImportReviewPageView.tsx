import { CheckIcon, MinusIcon } from "lucide-react";

import { PageLoader } from "@/components/feedback/Loaders";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { IMPORT_STAGES } from "../../../models/firstCvFlow";
import { FirstCvScreen } from "../first-cv/components/FirstCvScreen";
import { PaperCard } from "../first-cv/components/PaperCard";
import { StepActions } from "../first-cv/components/StepActions";
import { useImportReviewPage } from "./useImportReviewPage";

/** E07 : « Votre CV est lu » : ce qui a été trouvé, puis la vérification étape par étape. */
export function ImportReviewPageView() {
  const { formatMessage } = useI18n();
  const page = useImportReviewPage();

  const screen = {
    title: formatMessage({ id: "firstCv.importTitle" }),
    rail: { stages: IMPORT_STAGES, current: 2 },
  };

  if (page.isError)
    return (
      <FirstCvScreen {...screen}>
        <QueryError
          error={page.loadError}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      </FirstCvScreen>
    );
  if (!page.document)
    return (
      <FirstCvScreen {...screen}>
        <PageLoader
          label={formatMessage({ id: "loading.answers" })}
          mood="read"
        />
      </FirstCvScreen>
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
    <FirstCvScreen
      {...screen}
      actions={
        <StepActions
          label={formatMessage({ id: "firstCv.read.check" })}
          pending={page.pending}
          onContinue={page.check}
        />
      }
    >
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
    </FirstCvScreen>
  );
}
