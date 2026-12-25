import { ChevronLeftIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Mascot } from "@/components/mascot";
import { TaskLoader } from "@/components/feedback/Loaders";
import { FocusActions } from "@/components/focus-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { IMPORT_STAGES } from "../../../models/firstCvFlow";
import { FirstCvScreen } from "../first-cv/components/FirstCvScreen";
import { useAiJobPage } from "./useAiJobPage";

/** L'attente d'une tâche IA payante, puis son issue. */
export function AiJobPageView() {
  const { formatMessage } = useI18n();
  const page = useAiJobPage();

  // La même attente sert à l'import et à la retouche de la photo.
  const screen =
    page.kind === "photo.retouch"
      ? { title: formatMessage({ id: "crumb.photo" }) }
      : {
          title: formatMessage({ id: "firstCv.importTitle" }),
          rail: { stages: IMPORT_STAGES, current: 1 },
        };

  if (page.isError)
    return (
      <FirstCvScreen {...screen}>
        <QueryError
          error={page.error}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      </FirstCvScreen>
    );

  if (page.isFailed)
    return (
      <FirstCvScreen
        {...screen}
        actions={
          <FocusActions>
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
          </FocusActions>
        }
      >
        <div className="flex flex-col items-center gap-4 pt-6 text-center">
          <Mascot mood="sorry" className="w-36" />
          <h2 className="text-xl">
            {formatMessage({ id: "cvs.job.failedTitle" })}
          </h2>
          <Alert variant="destructive" className="text-left">
            <AlertDescription>{page.failure}</AlertDescription>
          </Alert>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "cvs.job.refunded" })}
          </p>
        </div>
      </FirstCvScreen>
    );

  return (
    <FirstCvScreen {...screen}>
      <TaskLoader
        mood={page.kind === "cv.import" ? "read" : "write"}
        label={formatMessage({
          id:
            page.kind === "cv.import"
              ? "cvs.job.readingTitle"
              : page.kind === "photo.retouch"
                ? "cvs.job.retouchingTitle"
                : "cvs.job.composingTitle",
        })}
        hint={formatMessage({ id: "cvs.job.wait" })}
      />
    </FirstCvScreen>
  );
}
