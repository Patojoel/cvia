import { DownloadIcon, PencilIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { PaperLoader } from "@/components/feedback/Loaders";
import { buttonVariants } from "@/components/ui/button";
import { Progress } from "@/components/ui/progress";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";

import type { GlobalCv } from "../../../../../cvs/models/GlobalCv";
import { scoreTone } from "../../../../../cvs/models/TailoredCv";
import { candidatePaths } from "../../../../../routes/candidateRoutes";

/** Accueil sur ordinateur : le CV global, son score et ses deux actions. */
export function HomeGlobalCvCard({
  globalCv,
  score,
}: {
  globalCv: GlobalCv;
  /** `null` : pas encore de note. */
  score: number | null;
}) {
  const { formatMessage } = useI18n();
  const paper = useCvPaperSettings();
  const { document } = globalCv;
  const scoreLabel = formatMessage({ id: "cvs.overview.scoreLabel" });

  return (
    <section className="surface flex flex-col gap-3 p-4">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "pages.home.globalCvTitle" })}
      </h2>
      <div className="flex gap-4">
        <div className="w-28 shrink-0 self-start overflow-hidden rounded-lg border">
          {paper.options ? (
            <CvPaper
              document={document}
              options={paper.options}
              style={paper.style}
              photoVersion={paper.photoVersion}
              label={formatMessage({ id: "cvs.overview.previewLabel" })}
            />
          ) : (
            <PaperLoader />
          )}
        </div>
        <div className="flex min-w-0 flex-1 flex-col justify-between gap-3">
          <div>
            <p className="truncate text-lg font-semibold">
              {document.identity.fullName}
            </p>
            <p className="truncate text-[0.8125rem] text-muted-foreground">
              {document.identity.headline}
            </p>
          </div>
          <div className="flex flex-col gap-1.5">
            <p className="flex justify-between">
              <span className="text-[0.8125rem] text-muted-foreground">
                {scoreLabel}
              </span>
              <span className="font-semibold tabular-nums">
                {score === null
                  ? formatMessage({ id: "score.soon" })
                  : formatMessage({ id: "cvs.score", values: { score } })}
              </span>
            </p>
            {score !== null && (
              <Progress
                value={score}
                tone={scoreTone(score)}
                aria-label={scoreLabel}
              />
            )}
          </div>
          <div className="flex flex-wrap gap-2">
            <Link
              to={candidatePaths.cvEdit}
              className={buttonVariants({
                variant: "outline",
                className: "flex-1",
              })}
            >
              <PencilIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.overview.tile.edit" })}
            </Link>
            <Link
              to={candidatePaths.cvLayout}
              className={buttonVariants({ className: "flex-1" })}
            >
              <DownloadIcon aria-hidden="true" />
              {formatMessage({ id: "documents.actions.download" })}
            </Link>
          </div>
        </div>
      </div>
    </section>
  );
}
