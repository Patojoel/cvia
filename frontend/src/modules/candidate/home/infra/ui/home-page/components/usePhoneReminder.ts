import { useState } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { mayAddPhoneNumber } from "@/modules/auth/models/SessionUser";

import { useGetMyCreditsQuery } from "../../../../../credits/infra/api/creditsApi";

/**
 * UC-012 R13 : tant que le compte n'a pas de numéro (compte Google), l'accueil
 * le rappelle. Le rappel ne se ferme pas ; il disparaît une fois le numéro ajouté.
 * Si des crédits offerts l'attendent, c'est leur carte qui le demande (UC-021 R12).
 */
export function usePhoneReminder() {
  const { data: me } = useGetMeQuery();
  const creditsQuery = useGetMyCreditsQuery();
  const [sheetOpen, setSheetOpen] = useState(false);

  return {
    visible:
      mayAddPhoneNumber(me) &&
      !creditsQuery.isLoading &&
      !creditsQuery.data?.pendingWelcomeBonus,
    sheetOpen,
    setSheetOpen,
    openSheet: () => setSheetOpen(true),
  };
}

export type PhoneReminderBehavior = ReturnType<typeof usePhoneReminder>;
