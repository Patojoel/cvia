import { FileTextIcon, Trash2Icon } from "lucide-react";
import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { MyOffersPageBehavior } from "../useMyOffersPage";
import type { OfferRow } from "../useOfferRows";
import { OfferActionButton } from "./OfferActionButton";

type Props = { page: MyOffersPageBehavior; row: OfferRow };

/** Ordinateur : le détail à droite du tableau. */
export function OfferDetailPanel({ page, row }: Props) {
  const { formatMessage } = useI18n();
  return (
    <aside
      aria-label={formatMessage({ id: "myOffers.detail.label" })}
      className="surface sticky top-18 flex max-h-[calc(100dvh-5.5rem)] min-w-0 flex-col gap-3 overflow-y-auto p-4 wrap-anywhere"
    >
      <div>
        <h2 className="text-xl leading-tight font-bold">{row.title}</h2>
        {row.employer && (
          <p className="text-muted-foreground">{row.employer}</p>
        )}
      </div>
      <Detail page={page} row={row} />
    </aside>
  );
}

/** Téléphone : le même détail en feuille. */
export function OfferDetailSheet({ page }: { page: MyOffersPageBehavior }) {
  const row = page.selected;
  return (
    <Sheet
      open={row !== null}
      onOpenChange={(open) => !open && page.closeDetail()}
    >
      <SheetContent
        side="bottom"
        className="mx-auto max-h-[90dvh] max-w-2xl overflow-y-auto rounded-t-3xl wrap-anywhere"
      >
        {row && (
          <>
            <SheetHeader className="p-4 pr-14 pb-3">
              <SheetTitle className="text-xl leading-tight font-bold">
                {row.title}
              </SheetTitle>
              <SheetDescription>{row.employer}</SheetDescription>
            </SheetHeader>
            <div className="flex flex-col gap-3 px-4 pb-[calc(1rem+env(safe-area-inset-bottom))]">
              <Detail page={page} row={row} />
            </div>
          </>
        )}
      </SheetContent>
    </Sheet>
  );
}

function Detail({ page, row }: Props) {
  const { formatMessage } = useI18n();
  const { offer } = row;
  const isToPrepare = offer.step === "new" || offer.step === "to_send";

  return (
    <>
      <div className="flex flex-col items-start gap-1 text-sm">
        <Pill
          tone={row.tone}
          className="max-w-full py-1.5 leading-tight whitespace-normal"
        >
          {row.pillText}
        </Pill>
        <span className="text-muted-foreground">{row.publishedText}</span>
        {row.deadline && (
          <span
            className={cn(
              row.deadline.isPressing
                ? "font-semibold text-destructive"
                : "text-muted-foreground",
            )}
          >
            {row.deadline.text}
          </span>
        )}
      </div>

      {offer.reason && (
        <p className="rounded-2xl bg-highlight/25 p-3 text-sm">
          {offer.reason}
        </p>
      )}

      {isToPrepare && (
        <section className="flex flex-col gap-2">
          <h3 className="text-base font-semibold">
            {formatMessage({ id: "myOffers.detail.whatLeaves" })}
          </h3>
          <ul className="flex flex-col gap-2 text-sm font-medium">
            <li>
              {offer.tailoredCvId ? (
                <Link
                  to={candidatePaths.tailoredCv(offer.tailoredCvId)}
                  className="flex min-h-11 items-center gap-2 rounded-xl bg-muted px-3 py-2 underline underline-offset-4 outline-none focus-visible:ring-3 focus-visible:ring-ring/40"
                >
                  <FileTextIcon
                    className="size-5 shrink-0"
                    aria-hidden="true"
                  />
                  {formatMessage({ id: "myOffers.detail.cvReady" })}
                </Link>
              ) : (
                <span className="flex min-h-11 items-center gap-2 rounded-xl bg-muted px-3 py-2">
                  <FileTextIcon
                    className="size-5 shrink-0"
                    aria-hidden="true"
                  />
                  {formatMessage({ id: "myOffers.detail.cv" })}
                </span>
              )}
            </li>
            <li className="flex min-h-11 items-center gap-2 rounded-xl bg-muted px-3 py-2">
              <FileTextIcon className="size-5 shrink-0" aria-hidden="true" />
              {formatMessage({ id: "myOffers.detail.letter" })}
            </li>
          </ul>
        </section>
      )}

      <OfferActionButton page={page} row={row} isLarge />

      <div className="flex flex-col gap-1">
        {row.offerHref && (
          <Link
            to={row.offerHref}
            className={buttonVariants({
              variant: "ghost",
              className: "w-full text-primary",
            })}
          >
            <FileTextIcon aria-hidden="true" />
            {formatMessage({ id: "myOffers.detail.seeOffer" })}
          </Link>
        )}
        <Button
          variant="ghost"
          className="w-full text-destructive"
          onClick={() => page.removal.ask(row.id)}
        >
          <Trash2Icon aria-hidden="true" />
          {formatMessage({ id: "myOffers.remove.action" })}
        </Button>
      </div>
    </>
  );
}
