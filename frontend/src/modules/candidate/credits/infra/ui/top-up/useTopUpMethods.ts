import { topUpMethods } from "../../../models/Payment";
import {
  useGetMyCreditPacksQuery,
  useGetMyPaymentMethodsQuery,
} from "../../api/creditsApi";

/** De quoi recharger dans le pays du compte ; une lecture en panne ne promet rien. */
export function useTopUpMethods() {
  const { data: packs } = useGetMyCreditPacksQuery();
  const { data: allMethods } = useGetMyPaymentMethodsQuery();
  const methods = topUpMethods(packs, allMethods);

  return { methods, isOpen: methods.length > 0 };
}

export type TopUpMethodsBehavior = ReturnType<typeof useTopUpMethods>;
