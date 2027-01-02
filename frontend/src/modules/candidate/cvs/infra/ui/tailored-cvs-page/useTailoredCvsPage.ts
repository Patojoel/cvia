import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListPages } from "@/shared/hooks/usePaging";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { scoreTone, tailoredCvBadge } from "../../../models/TailoredCv";
import { useGetMyGlobalCvQuery } from "../../api/cvsApi";
import { useListMyTailoredCvsQuery } from "../../api/tailoredCvsApi";
import { useGlobalCvScore } from "../score/useGlobalCvScore";

/**
 * E15 (UC-061) : les CV adaptés, un par offre, en cartes, du plus récent au
 * plus ancien. Sans CV adapté, l'écran dit quoi faire ensuite ; sans CV
 * global, il faut d'abord le créer : chaque CV adapté part de lui.
 */
export function useTailoredCvsPage() {
  // 1. Paramètres et outils
  const { formatDate } = useI18n();

  // 2. Lectures
  const globalCvQuery = useGetMyGlobalCvQuery();
  const listQuery = useListMyTailoredCvsQuery();

  // 4. Valeurs dérivées
  const globalError = globalCvQuery.error;
  const hasNoGlobalCv =
    !!globalError && "kind" in globalError && globalError.kind === "notFound";
  const globalCv = hasNoGlobalCv ? undefined : globalCvQuery.data;
  const score = useGlobalCvScore(!!globalCv).value;
  const pages = useListPages(listQuery.data ?? []);
  const cards = pages.items.map((card) => ({
    id: card.id,
    title: card.title,
    status: card.status,
    badge: tailoredCvBadge(card),
    translatedTo: card.isTranslation ? card.language : null,
    createdOn: formatDate(card.createdAt, { day: "numeric", month: "long" }),
    href: candidatePaths.tailoredCv(card.id),
  }));

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: globalCvQuery.isLoading || listQuery.isLoading,
    isError: (globalCvQuery.isError && !hasNoGlobalCv) || listQuery.isError,
    error: listQuery.error ?? globalError,
    isRetrying: globalCvQuery.isFetching || listQuery.isFetching,
    retry: () => {
      void globalCvQuery.refetch();
      void listQuery.refetch();
    },
    hasGlobalCv: !!globalCv,
    /** Le score du CV global, base de tous les CV adaptés. */
    globalScore: globalCv
      ? {
          value: score ?? null,
          tone:
            typeof score === "number" ? scoreTone(score) : ("neutral" as const),
        }
      : null,
    cards,
    pagination: pages.pagination,
    globalCvHref: candidatePaths.globalCv,
    newOfferHref: candidatePaths.newOffer,
  };
}

export type TailoredCvsPageBehavior = ReturnType<typeof useTailoredCvsPage>;
