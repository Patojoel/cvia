import { useEffect, useState } from "react";

import { shouldRecheckSoon, type MyCredits } from "../../../models/MyCredits";

/** UC-020 R7 : délai avant de relire le solde d'un numéro tout juste vérifié. */
const RECHECK_DELAY_MS = 3000;

/**
 * UC-020 R7 : les crédits de bienvenue arrivent quelques secondes après la
 * vérification du numéro. Le solde se relit une fois, un peu plus tard ; vrai
 * pendant cette attente.
 */
export function useCreditsRecheck(
  credits: MyCredits | undefined,
  phoneNumber: string | null | undefined,
  refetch: () => PromiseLike<unknown>,
): boolean {
  const [isDone, setIsDone] = useState(false);
  const isExpected =
    !isDone && !!credits && shouldRecheckSoon(credits, phoneNumber ?? null);

  useEffect(() => {
    if (!isExpected) return;
    const timer = setTimeout(
      () => void refetch().then(() => setIsDone(true)),
      RECHECK_DELAY_MS,
    );
    return () => clearTimeout(timer);
  }, [isExpected, refetch]);

  return isExpected;
}
