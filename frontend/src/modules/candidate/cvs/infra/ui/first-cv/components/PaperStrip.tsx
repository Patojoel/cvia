import { Maximize2Icon } from "lucide-react";
import { useRef } from "react";

import {
  Sheet,
  SheetContent,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";

import type { CvDocument } from "../../../../models/CvDocument";
import { usePaperFocus } from "./usePaperFocus";

export interface PaperStripProps {
  document: CvDocument;
  /** La partie du CV montrée : celle de la question en cours. */
  focus: string;
  /** Les parties encore à remplir, en gris. */
  pending: readonly string[];
}

/**
 * Le CV qui se remplit. Téléphone : un bandeau qui glisse jusqu'à la partie en
 * cours, à toucher pour le voir en grand. Ordinateur : la page entière à côté.
 */
export function PaperStrip({ document, focus, pending }: PaperStripProps) {
  const { formatMessage } = useI18n();
  const paper = useCvPaperSettings();
  const frame = useRef<HTMLButtonElement>(null);
  const page = useRef<HTMLDivElement>(null);
  usePaperFocus(frame, page, focus, document);
  const label = formatMessage({ id: "firstCv.paperLabel" });

  if (!paper.options)
    return (
      <Skeleton className="h-30 w-full rounded-2xl md:aspect-[595/842] md:h-auto" />
    );

  const props = {
    document,
    options: paper.options,
    style: paper.style,
    photoVersion: paper.photoVersion,
    label,
  };

  return (
    <>
      <div className="max-md:hidden">
        <CvPaper
          {...props}
          pending={pending}
          highlight={focus}
          className="rounded-lg"
        />
      </div>
      <Sheet>
        <SheetTrigger
          ref={frame}
          aria-label={formatMessage({ id: "firstCv.paperOpen" })}
          className="relative block h-30 w-full shrink-0 overflow-hidden rounded-2xl border bg-white text-left outline-none focus-visible:ring-3 focus-visible:ring-ring/40 md:hidden"
        >
          <div
            ref={page}
            className="w-[165%] transition-transform duration-500 ease-out motion-reduce:transition-none"
          >
            <CvPaper
              {...props}
              pending={pending}
              className="border-0 shadow-none"
            />
          </div>
          <span className="absolute right-2 bottom-2 flex size-8 items-center justify-center rounded-full bg-foreground text-background">
            <Maximize2Icon className="size-4" aria-hidden="true" />
          </span>
        </SheetTrigger>
        <SheetContent side="bottom" className="max-h-[92dvh] rounded-t-3xl">
          <SheetTitle className="px-4 pt-5 pb-3">{label}</SheetTitle>
          <div className="overflow-y-auto px-4 pb-6">
            <CvPaper {...props} className="rounded-lg" />
          </div>
        </SheetContent>
      </Sheet>
    </>
  );
}
