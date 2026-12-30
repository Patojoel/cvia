import { useEffect } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { offeredReminder, welcomeBonusOf } from "../../../models/MyCredits";
import { useGetMyCreditsQuery } from "../../api/creditsApi";
import { creditsLocalStorage } from "../../storage/creditsLocalStorage";
import { useCreditsRecheck } from "../waiting-credits/useCreditsRecheck";

/**
 * UC-021 R11 : les crédits offerts qui restent et leur échéance. Les crédits
 * de bienvenue montrés ici ne s'annoncent plus sur l'accueil.
 */
export function useOfferedCredits() {
  // 2. Lectures
  const { data: me } = useGetMeQuery();
  const query = useGetMyCreditsQuery();
  const credits = query.isError ? undefined : query.data;

  // 4. Valeurs dérivées
  const offered = credits && offeredReminder(credits, new Date());
  const welcomed = offered && welcomeBonusOf(credits) ? me?.id : undefined;

  // 6. Effets
  useCreditsRecheck(credits, me?.phoneNumber, query.refetch);
  useEffect(() => {
    if (welcomed) creditsLocalStorage.setWelcomeBonusSeen(welcomed);
  }, [welcomed]);

  // 7. Contrat rendu à la vue
  return offered;
}
