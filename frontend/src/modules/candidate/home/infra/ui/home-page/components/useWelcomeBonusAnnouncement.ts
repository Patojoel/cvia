import { useEffect, useState } from "react";

import { creditsLocalStorage } from "../../../../../credits/infra/storage/creditsLocalStorage";
import {
  welcomeBonusToAnnounce,
  type MyCredits,
} from "../../../../../credits/models/MyCredits";

/**
 * R11 : « déjà vu » se lit une fois, à l'arrivée sur l'accueil. Le message
 * reste affiché pendant cette visite, puis ne revient plus.
 */
export function useWelcomeBonusAnnouncement(
  userId: string,
  credits: MyCredits,
) {
  const [alreadySeen] = useState(() =>
    creditsLocalStorage.isWelcomeBonusSeen(userId),
  );
  const bonus = welcomeBonusToAnnounce(credits, alreadySeen);

  useEffect(() => {
    if (bonus) creditsLocalStorage.setWelcomeBonusSeen(userId);
  }, [bonus, userId]);

  return bonus;
}
