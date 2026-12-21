import { useState } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { mayAddPhoneNumber } from "@/modules/auth/models/SessionUser";

/**
 * UC-012 R13 : tant que le compte n'a pas de numéro (compte Google), l'accueil
 * le rappelle. Le rappel ne se ferme pas ; il disparaît une fois le numéro ajouté.
 */
export function usePhoneReminder() {
  const { data: me } = useGetMeQuery();
  const [sheetOpen, setSheetOpen] = useState(false);

  return {
    visible: mayAddPhoneNumber(me),
    sheetOpen,
    setSheetOpen,
    openSheet: () => setSheetOpen(true),
  };
}

export type PhoneReminderBehavior = ReturnType<typeof usePhoneReminder>;
