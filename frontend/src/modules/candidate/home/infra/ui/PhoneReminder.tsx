import { PhoneIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { PhoneNumberSheet } from "../../../profile/infra/ui/PhoneNumberSheet";

/**
 * UC-012 R13 : tant que le compte n'a pas de numéro (compte Google), l'accueil
 * le rappelle. Le rappel ne se ferme pas ; il disparaît une fois le numéro ajouté.
 */
export function PhoneReminder() {
  const { formatMessage } = useI18n();
  const { data: me } = useGetMeQuery();
  const [open, setOpen] = useState(false);

  if (!me || me.phoneNumber) return null;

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
      <Button variant="outline" onClick={() => setOpen(true)}>
        {formatMessage({ id: "pages.home.phoneReminder.action" })}
      </Button>
      <PhoneNumberSheet
        key={open ? "open" : "closed"}
        open={open}
        onOpenChange={setOpen}
      />
    </section>
  );
}
