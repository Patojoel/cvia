import { useParams } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { priceInMajorUnits } from "../../../models/CreditPack";
import { paymentPollingInterval } from "../../../models/Payment";
import { creditsApi, useGetMyPaymentQuery } from "../../api/creditsApi";

/**
 * UC-023 : l'attente de la validation sur le téléphone. Le paiement se relit
 * toutes les 3 s tant qu'il est en attente (R11), puis l'écran dit l'issue.
 * Le solde se relit de lui-même à la confirmation (`creditsCacheInvalidations`).
 */
export function usePaymentStatusPage() {
  // 1. Paramètres et outils
  const { paymentId = "" } = useParams();
  const { formatMessage, formatNumber } = useI18n();

  // 2. Lectures : l'intervalle dépend du dernier statut connu, lu dans le cache.
  const cached = creditsApi.endpoints.getMyPayment.useQueryState(paymentId);
  const query = useGetMyPaymentQuery(paymentId, {
    pollingInterval: paymentPollingInterval(cached.data),
    skipPollingIfUnfocused: true,
    refetchOnMountOrArgChange: true,
  });

  // 4. Valeurs dérivées
  const payment = query.isError ? undefined : query.data;
  const priceLabel = payment
    ? formatNumber(priceInMajorUnits(payment.amountMinor, payment.currency), {
        style: "currency",
        currency: payment.currency,
      })
    : "";
  const methodLabel = payment
    ? formatMessage({ id: `pages.credits.payment.methods.${payment.method}` })
    : "";

  // 7. Contrat rendu à la vue
  return {
    payment,
    status: payment?.status,
    priceLabel,
    methodLabel,
    isInitialLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    /** Un paiement absent ou d'un autre compte : rien à réessayer, on revient aux packs. */
    isNotFound:
      !!query.error && "kind" in query.error && query.error.kind === "notFound",
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type PaymentStatusPageBehavior = ReturnType<typeof usePaymentStatusPage>;
