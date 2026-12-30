import { useState } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { welcomeArrival } from "../../../models/MyCredits";
import { useGetMyCreditsQuery } from "../../api/creditsApi";
import { useCreditsRecheck } from "./useCreditsRecheck";

/**
 * UC-021 R12 : les crédits de bienvenue qu'un compte sans numéro (compte
 * Google) recevra en vérifiant le sien, et la feuille qui le vérifie.
 */
export function useWaitingCredits() {
  // 2. Lectures
  const { data: me } = useGetMeQuery();
  const query = useGetMyCreditsQuery();
  const credits = query.isError ? undefined : query.data;

  // 3. État local
  const [isSheetOpen, setSheetOpen] = useState(false);
  const [hasAsked, setHasAsked] = useState(false);

  // 6. Effets
  const isRechecking = useCreditsRecheck(
    credits,
    me?.phoneNumber,
    query.refetch,
  );

  // 7. Contrat rendu à la vue
  return {
    count: credits?.pendingWelcomeBonus ?? 0,
    /** Le numéro vient d'être vérifié ici : crédits en route, ou jamais arrivés. */
    arrival:
      hasAsked && credits
        ? welcomeArrival(credits, me?.phoneNumber ?? null, !isRechecking)
        : ("none" as const),
    isSheetOpen,
    setSheetOpen,
    verify: () => {
      setHasAsked(true);
      setSheetOpen(true);
    },
  };
}

export type WaitingCreditsBehavior = ReturnType<typeof useWaitingCredits>;
