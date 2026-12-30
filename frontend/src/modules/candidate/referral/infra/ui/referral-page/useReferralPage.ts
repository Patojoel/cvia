import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { whatsappHref } from "@/modules/candidate/sharing/models/PublicLink";

import {
  referralLink,
  referralPollingInterval,
} from "../../../models/Referral";
import { referralApi, useGetMyReferralQuery } from "../../api/referralApi";

/** E19, UC-105 : mon code, son partage et mes filleuls. */
export function useReferralPage() {
  // 1. Contexte
  const { formatMessage } = useI18n();

  // 3. État local
  const [copy, setCopy] = useState<"done" | "failed" | null>(null);

  // 4. Lectures : relue tant que le code n'est pas prêt.
  const cached = referralApi.endpoints.getMyReferral.useQueryState(undefined);
  const query = useGetMyReferralQuery(undefined, {
    pollingInterval: referralPollingInterval(cached.data),
    skipPollingIfUnfocused: true,
    refetchOnMountOrArgChange: true,
  });

  // 5. Dérivées
  const referral = query.isError ? undefined : query.data;
  const code = referral?.code ?? null;
  const url = code ? referralLink(window.location.origin, code) : null;
  const message = referral
    ? formatMessage({
        id: "referral.shareMessage",
        values: { count: referral.creditsEach },
      })
    : "";

  // 6. Actions
  const copyCode = async () => {
    setCopy(null);
    try {
      await navigator.clipboard.writeText(code ?? "");
      setCopy("done");
    } catch {
      setCopy("failed");
    }
  };

  // 7. Contrat rendu à la vue
  return {
    referral,
    isInitialLoading: query.isLoading,
    // Les relectures du code en attente ne voilent pas l'écran.
    isRefetching: query.isFetching && code !== null,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    whatsappHref: url ? whatsappHref(message, url) : null,
    canShare: typeof navigator !== "undefined" && "share" in navigator,
    share: () => {
      if (url)
        // Fermer la feuille de partage du téléphone n'est pas une erreur.
        void navigator.share({ text: message, url }).catch(() => undefined);
    },
    copy,
    copyCode: () => void copyCode(),
  };
}

export type ReferralPageBehavior = ReturnType<typeof useReferralPage>;
