import { useMemo } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { useGetMyCreditsQuery } from "../credits/infra/api/creditsApi";
import {
  candidateNavigation,
  withAdminLink,
  withCreditsBadge,
} from "./navigation.config";

/**
 * La navigation de l'espace candidat, avec le solde de crédits sur le lien
 * « Crédits ». Même lecture que l'onglet Crédits : le solde suit les
 * relectures (arrivée sur l'onglet, paiement confirmé).
 */
export function useCandidateNavigation() {
  const { formatNumber } = useI18n();
  const credits = useGetMyCreditsQuery();
  const balance = credits.isError ? undefined : credits.data?.balance;
  const badge = balance === undefined ? undefined : formatNumber(balance);

  const isAdmin = useGetMeQuery().data?.isAdmin === true;

  return useMemo(
    () => withAdminLink(withCreditsBadge(candidateNavigation, badge), isAdmin),
    [badge, isAdmin],
  );
}
