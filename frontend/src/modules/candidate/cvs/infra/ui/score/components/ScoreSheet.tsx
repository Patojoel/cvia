import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetClose,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ScorePart } from "../../../../models/scores";
import { PartRow } from "./PartRow";
import { MarkPill } from "./ScoreRows";

const MARKS = ["proven", "reworded", "listed", "partial", "absent"] as const;

/** UC-094 : « Comment ce score est compté » ; ce que l'offre ne demande pas ne compte pas. */
export function ScoreSheet({ parts }: { parts: readonly ScorePart[] }) {
  const { formatMessage } = useI18n();
  return (
    <Sheet>
      <SheetTrigger
        render={<Button variant="link" className="min-h-11 self-center" />}
      >
        {formatMessage({ id: "score.how.title" })}
      </SheetTrigger>
      <SheetContent
        side="bottom"
        className="mx-auto max-h-[90dvh] max-w-2xl overflow-y-auto rounded-t-2xl"
      >
        <SheetHeader className="p-3 pr-12">
          <SheetTitle>{formatMessage({ id: "score.how.title" })}</SheetTitle>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-3 pb-4">
          <ul>
            {parts.map((part) => (
              <PartRow
                key={part.code}
                label={formatMessage({ id: `score.part.${part.code}` })}
                points={part.points}
                max={part.max}
              />
            ))}
          </ul>
          <h3 className="text-sm font-semibold">
            {formatMessage({ id: "score.how.perDemand" })}
          </h3>
          <ul className="flex flex-col gap-2.5">
            {MARKS.map((mark) => (
              <li key={mark} className="flex items-start gap-2.5">
                <span className="w-31 shrink-0">
                  <MarkPill mark={mark} />
                </span>
                <span className="text-sm">
                  {formatMessage({ id: `score.how.${mark}` })}
                </span>
              </li>
            ))}
          </ul>
          <p className="text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "score.how.note" })}
          </p>
          <SheetClose render={<Button size="lg" />}>
            {formatMessage({ id: "score.how.ok" })}
          </SheetClose>
        </div>
      </SheetContent>
    </Sheet>
  );
}
