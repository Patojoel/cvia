import { Trash2Icon, XIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { MyOffersPageBehavior } from "../useMyOffersPage";

/** UC-113 R6 : dit que l'offre ne revient pas, et que rien d'autre n'est effacé. */
export function RemoveOfferSheet({
  removal,
}: {
  removal: MyOffersPageBehavior["removal"];
}) {
  const { formatMessage } = useI18n();
  return (
    <Sheet
      open={removal.isAsking}
      onOpenChange={(open) => !open && removal.cancel()}
    >
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-3xl">
        <SheetHeader className="p-4 pr-14 pb-3">
          <SheetTitle>
            {formatMessage({ id: "myOffers.remove.title" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "myOffers.remove.text" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-4 pb-6">
          <Button size="lg" variant="destructive" onClick={removal.confirm}>
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "myOffers.remove.confirm" })}
          </Button>
          <Button size="lg" variant="outline" onClick={removal.cancel}>
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "myOffers.remove.cancel" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
