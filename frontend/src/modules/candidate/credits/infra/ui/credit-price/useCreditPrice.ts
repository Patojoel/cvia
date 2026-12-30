import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { priceOf } from "../../../models/Price";
import { useGetMyCreditsQuery } from "../../api/creditsApi";

/**
 * UC-021 R13 : le prix d'une action, écrit partout pareil. « 3 crédits
 * offerts » quand les crédits offerts paient tout, « 3 crédits dont 1 offert »
 * quand ils en paient une partie, « 3 crédits » sinon.
 */
export function useCreditPrice() {
  const { formatMessage } = useI18n();
  const credits = useGetMyCreditsQuery().data;

  return (cost: number) => {
    const price = priceOf(cost, credits);
    return {
      ...price,
      label: formatMessage({
        id: `credits.price.${price.kind}`,
        values: { count: price.cost, offered: price.offered },
      }),
    };
  };
}
