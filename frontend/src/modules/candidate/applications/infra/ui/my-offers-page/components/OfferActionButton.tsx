import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { OfferAction } from "../../../../models/MyOffer";
import type { MyOffersPageBehavior } from "../useMyOffersPage";
import type { OfferRow } from "../useOfferRows";

// `cn` : les couleurs d'ici remplacent celles du bouton principal.
const toneClassName: Record<OfferAction, string> = {
  apply: "bg-secondary text-secondary-foreground hover:bg-secondary/80",
  send: "bg-highlight text-highlight-foreground hover:bg-highlight/85",
  followUp: "bg-secondary text-secondary-foreground hover:bg-secondary/80",
  see: "bg-secondary text-secondary-foreground hover:bg-secondary/80",
  prepare: "bg-success/12 text-success hover:bg-success/20",
};

/** La seule action d'une offre : sur sa ligne, ou en grand dans le détail. */
export function OfferActionButton({
  page,
  row,
  isLarge = false,
}: {
  page: MyOffersPageBehavior;
  row: OfferRow;
  isLarge?: boolean;
}) {
  const { formatMessage } = useI18n();
  const isMain = isLarge && row.action === "apply";
  const className = cn(
    buttonVariants({ size: isLarge ? "lg" : "default" }),
    "rounded-full font-bold",
    isLarge ? "w-full" : "px-3.5",
    !isMain && toneClassName[row.action],
  );
  const content = (
    <>
      {row.actionLabel}
      <span className="sr-only">, {row.title}</span>
    </>
  );

  return row.href ? (
    <Link to={row.href} className={className}>
      {content}
    </Link>
  ) : (
    <Button
      className={className}
      pendingLabel={
        page.openingId === row.id && formatMessage({ id: "loading.foundOffer" })
      }
      disabled={page.openingId !== null}
      onClick={() => page.open(row.offer)}
    >
      {content}
    </Button>
  );
}
