import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { CvChoiceBehavior } from "./useCvChoice";

const sheetClassName =
  "absolute top-4 w-[52%] overflow-hidden rounded-lg bg-white shadow-lg transition-transform duration-400 ease-[cubic-bezier(0.2,0.8,0.3,1)] motion-reduce:transition-none";

/** Les deux CV en éventail : celui qui part passe devant, avec son score sur l'offre. */
export function CvPapers({ papers }: { papers: CvChoiceBehavior["papers"] }) {
  const { formatMessage } = useI18n();
  const front = papers.isGlobalInFront;
  return (
    <div
      role="group"
      aria-label={formatMessage({ id: "applications.choice.papers" })}
      className="relative mx-auto h-72 w-full max-w-80 overflow-hidden"
    >
      <div
        aria-hidden="true"
        className={cn(
          sheetClassName,
          "left-[4%]",
          front ? "z-2 translate-x-3 -rotate-3" : "z-1 scale-90 -rotate-9",
        )}
      >
        <Paper papers={papers} which="global" />
      </div>
      <div
        aria-hidden="true"
        className={cn(
          sheetClassName,
          "right-[4%]",
          front ? "z-1 scale-90 rotate-9" : "z-2 -translate-x-3 rotate-3",
        )}
      >
        <Paper papers={papers} which="adapted" />
      </div>
      {papers.score !== null && (
        <p className="absolute right-1 bottom-2 z-3 flex size-24 flex-col items-center justify-center rounded-full bg-highlight text-xs font-semibold text-highlight-foreground">
          <span className="text-4xl leading-none font-extrabold tabular-nums">
            {papers.score}
          </span>
          {formatMessage({ id: "applications.choice.outOf" })}
        </p>
      )}
    </div>
  );
}

function Paper({
  papers,
  which,
}: {
  papers: CvChoiceBehavior["papers"];
  which: "global" | "adapted";
}) {
  const document = papers[which];
  if (document && papers.options)
    return (
      <CvPaper
        document={document}
        options={papers.options}
        style={papers.style}
        photoVersion={papers.photoVersion}
        label=""
      />
    );
  // Pas encore adapté : une page à écrire, où ce que l'offre demande est surligné.
  return (
    <span className="flex aspect-[595/842] w-full flex-col gap-2.5 p-4">
      <span className="h-3 w-3/5 rounded-full bg-tile-blue/70" />
      <span className="h-2 w-2/5 rounded-full bg-highlight" />
      <span className="mt-2 h-1.5 w-full rounded-full bg-black/10" />
      <span className="h-1.5 w-4/5 rounded-full bg-highlight" />
      <span className="h-1.5 w-full rounded-full bg-black/10" />
      <span className="mt-2 h-1.5 w-3/5 rounded-full bg-highlight" />
      <span className="h-1.5 w-full rounded-full bg-black/10" />
      <span className="h-1.5 w-2/3 rounded-full bg-black/10" />
    </span>
  );
}
