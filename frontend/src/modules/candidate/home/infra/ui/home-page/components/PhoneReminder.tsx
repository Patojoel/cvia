import { PhoneIcon, SmartphoneIcon } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { PhoneNumberSheet } from "../../../../../profile/infra/ui/phone-number-sheet/PhoneNumberSheet";
import { usePhoneReminder } from "./usePhoneReminder";

/**
 * UC-012 R13 : tant que le compte n'a pas de numéro (compte Google), l'accueil
 * le rappelle. Le rappel ne se ferme pas ; il disparaît une fois le numéro ajouté.
 */
export function PhoneReminder() {
  const { formatMessage } = useI18n();
  const reminder = usePhoneReminder();

  if (!reminder.visible) return null;

  return (
    <section
      aria-labelledby="phone-reminder-title"
      className="flex flex-col gap-3 rounded-2xl border p-4 sm:flex-row sm:items-center"
    >
      <PhoneIcon aria-hidden="true" className="size-5 shrink-0 text-primary" />
      <div className="flex-1 space-y-1">
        <h2 id="phone-reminder-title" className="text-base font-semibold">
          {formatMessage({ id: "pages.home.phoneReminder.title" })}
        </h2>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "pages.home.phoneReminder.body" })}
        </p>
      </div>
      <Button variant="outline" onClick={reminder.openSheet}>
        <SmartphoneIcon aria-hidden="true" />
        {formatMessage({ id: "pages.home.phoneReminder.action" })}
      </Button>
      <PhoneNumberSheet
        key={reminder.sheetOpen ? "open" : "closed"}
        open={reminder.sheetOpen}
        onOpenChange={reminder.setSheetOpen}
      />
    </section>
  );
}
