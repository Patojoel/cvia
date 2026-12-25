import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetMyReferralQuery } from "../../api/referralApi";

/**
 * La phrase des entrées vers le parrainage. Le nombre de crédits vient de
 * l'API ; sans lui (lecture en cours ou en échec), la phrase reste vraie et
 * l'entrée reste utilisable.
 */
export function useReferralOffer() {
  const { formatMessage } = useI18n();
  const query = useGetMyReferralQuery();
  const count = query.isError ? undefined : query.data?.creditsEach;

  return {
    offer:
      count === undefined
        ? formatMessage({ id: "referral.entry.fallback" })
        : formatMessage({ id: "referral.entry.offer", values: { count } }),
  };
}

export type ReferralOfferBehavior = ReturnType<typeof useReferralOffer>;
