import { Maximize2Icon } from "lucide-react";

import { PaperLoader } from "@/components/feedback/Loaders";
import {
  Sheet,
  SheetContent,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";

import type { CvDocument } from "../../../../models/CvDocument";

/** Le haut du CV, à toucher pour le voir en grand. */
export function PaperCard({ document }: { document: CvDocument }) {
  const { formatMessage } = useI18n();
  const paper = useCvPaperSettings();
  const label = formatMessage({ id: "firstCv.paperLabel" });
  if (!paper.options)
    return <PaperLoader className="aspect-auto h-60 rounded-2xl" />;

  const sheet = (
    <CvPaper
      document={document}
      options={paper.options}
      style={paper.style}
      photoVersion={paper.photoVersion}
      label={label}
      className="rounded-lg"
    />
  );
  return (
    <Sheet>
      <SheetTrigger
        aria-label={formatMessage({ id: "firstCv.paperOpen" })}
        className="surface relative block h-60 w-full overflow-hidden px-8 pt-4 outline-none focus-visible:ring-3 focus-visible:ring-ring/40 md:h-80"
      >
        {sheet}
        <span className="absolute right-3 bottom-3 flex size-9 items-center justify-center rounded-full bg-foreground text-background">
          <Maximize2Icon className="size-4" aria-hidden="true" />
        </span>
      </SheetTrigger>
      <SheetContent
        side="bottom"
        className="max-h-[92dvh] rounded-t-3xl md:mx-auto md:max-w-xl"
      >
        <SheetTitle className="px-4 pt-5 pb-3">{label}</SheetTitle>
        <div className="overflow-y-auto px-4 pb-6">{sheet}</div>
      </SheetContent>
    </Sheet>
  );
}
