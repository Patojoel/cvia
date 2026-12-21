import { useEffect, useRef } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { useGetMyCreditsQuery } from "../../../../../credits/infra/api/creditsApi";
import { shouldRecheckSoon } from "../../../../../credits/models/MyCredits";

/** UC-020 R7 : délai avant de relire le solde d'un numéro tout juste vérifié. */
const RECHECK_DELAY_MS = 3000;

/**
 * Accueil (PRD E04, UC-021 R10) : le solde. Si le numéro vient d'être
 * vérifié et que les crédits de bienvenue ne sont pas encore arrivés, le
 * solde se relit une fois, un peu plus tard (R7).
 */
export function useHomeCredits() {
  const { data: me } = useGetMeQuery();
  const creditsQuery = useGetMyCreditsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const { refetch } = creditsQuery;
  const credits = creditsQuery.isError ? undefined : creditsQuery.data;
  const rechecked = useRef(false);

  useEffect(() => {
    if (!credits || !me || rechecked.current) return;
    if (!shouldRecheckSoon(credits, me.phoneNumber)) return;
    rechecked.current = true;
    const timer = setTimeout(() => void refetch(), RECHECK_DELAY_MS);
    return () => clearTimeout(timer);
  }, [credits, me, refetch]);

  return {
    userId: me?.id,
    credits,
    balance: credits?.balance,
    /** Le solde n'a pas pu être lu : l'onglet Crédits dit pourquoi et propose de réessayer. */
    isUnavailable: creditsQuery.isError,
  };
}

export type HomeCreditsBehavior = ReturnType<typeof useHomeCredits>;
