import { ExternalLinkIcon, TextIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { SearchPageBehavior } from "../useSearchPage";

/** Écran 11, R9 : l'annonce est trop courte pour bien adapter un CV. */
export function ShortOfferSheet({
  opener,
}: {
  opener: SearchPageBehavior["opener"];
}) {
  const { formatMessage } = useI18n();
  const offer = opener.shortOffer;

  return (
    <Sheet
      open={offer !== null}
      onOpenChange={(open) => !open && opener.closeShort()}
    >
      <SheetContent side="bottom" className="max-h-[85dvh] overflow-y-auto">
        <SheetHeader className="p-3 pr-14">
          <SheetTitle>
            {formatMessage({ id: "jobSearches.shortOffer.title" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "jobSearches.shortOffer.body" })}
          </SheetDescription>
        </SheetHeader>
        {offer && (
          <SheetFooter className="p-3">
            <Link
              to={candidatePaths.newOfferFrom("text")}
              className={buttonVariants({ size: "lg" })}
            >
              <TextIcon aria-hidden="true" />
              {formatMessage({ id: "jobSearches.shortOffer.paste" })}
            </Link>
            {offer.url && (
              <a
                href={offer.url}
                target="_blank"
                rel="noopener noreferrer"
                className={buttonVariants({ size: "lg", variant: "outline" })}
              >
                <ExternalLinkIcon aria-hidden="true" />
                {formatMessage({ id: "jobSearches.seeAd" })}
              </a>
            )}
            <Button
              variant="ghost"
              className="text-primary"
              onClick={opener.continueShort}
            >
              {formatMessage({ id: "jobSearches.shortOffer.continue" })}
            </Button>
          </SheetFooter>
        )}
      </SheetContent>
    </Sheet>
  );
}
