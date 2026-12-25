import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useListMyApplicationsQuery } from "../../../../applications/infra/api/applicationsApi";
import { summarizeApplications } from "../../../../applications/models/Application";
import {
  useGetMyCvDraftQuery,
  useGetMyGlobalCvQuery,
} from "../../../../cvs/infra/api/cvsApi";
import { useGlobalCvScore } from "../../../../cvs/infra/ui/score/useGlobalCvScore";
import { useListMyTailoredCvsQuery } from "../../../../cvs/infra/api/tailoredCvsApi";
import {
  latestTailoredCvs,
  tailoredCvBadge,
} from "../../../../cvs/models/TailoredCv";
import { firstCvProgress } from "../../../../cvs/models/firstCvFlow";
import { candidatePaths } from "../../../../routes/candidateRoutes";

/**
 * Accueil (PRD E04) : l'état du CV global et des CV adaptés sur les tuiles,
 * puis les trois derniers CV adaptés. Une lecture en échec laisse la tuile
 * sans précision : elle reste utilisable, et son écran dit pourquoi.
 */
export function useHomePage() {
  // 1. Paramètres et outils
  const { formatDate, formatMessage } = useI18n();

  // 2. Lectures
  const cvQuery = useGetMyGlobalCvQuery();
  const listQuery = useListMyTailoredCvsQuery();
  const applicationsQuery = useListMyApplicationsQuery();

  // 3. État local
  const [now] = useState(() => new Date());

  // 4. Valeurs dérivées
  const cvError = cvQuery.error;
  const hasNoCv = !!cvError && "kind" in cvError && cvError.kind === "notFound";
  const cv = cvQuery.isError ? undefined : cvQuery.data;
  const draftQuery = useGetMyCvDraftQuery(undefined, { skip: !hasNoCv });
  const score = useGlobalCvScore(!!cv).value;
  const applications =
    applicationsQuery.data && !applicationsQuery.isError
      ? summarizeApplications(applicationsQuery.data, now)
      : null;
  const cards = listQuery.isError ? undefined : listQuery.data;

  // 7. Contrat rendu à la vue
  return {
    globalCv: cv ?? null,
    /** La même note que sur l'écran du CV ; `null` : à venir. */
    globalScore: score ?? null,
    /** UC-038 R11 : sans CV, l'accueil propose de le continuer là où il en est. */
    firstCvProgress:
      hasNoCv && draftQuery.data ? firstCvProgress(draftQuery.data.step) : null,
    globalCvDetail: hasNoCv
      ? formatMessage({ id: "pages.home.tiles.globalCv.none" })
      : cv && score !== undefined
        ? score === null
          ? formatMessage({ id: "score.soon" })
          : formatMessage({
              id: "pages.home.tiles.globalCv.score",
              values: { score },
            })
        : undefined,
    cvsDetail: cards
      ? formatMessage({
          id: "pages.home.tiles.cvs.count",
          values: { count: cards.length },
        })
      : undefined,
    /** Ce qui presse d'abord : un entretien, une relance, un envoi. */
    applicationsDetail: applications
      ? formatMessage({
          id: `applications.home.${applications.kind}`,
          values: { count: applications.count },
        })
      : undefined,
    /** Sans CV global, il n'y a rien à mettre en page : on commence par lui. */
    layoutHref: hasNoCv ? candidatePaths.globalCv : candidatePaths.cvLayout,
    latest: {
      isLoading: listQuery.isLoading,
      isError: listQuery.isError,
      error: listQuery.error,
      isRetrying: listQuery.isFetching,
      retry: () => void listQuery.refetch(),
      rows: latestTailoredCvs(cards).map((card) => ({
        id: card.id,
        title: card.title,
        badge: tailoredCvBadge(card),
        createdOn: formatDate(card.createdAt, {
          day: "numeric",
          month: "long",
        }),
        href: candidatePaths.tailoredCv(card.id),
      })),
    },
    /** Rien encore : le mode d'emploi s'ouvre tout seul. */
    isNewcomer: cards?.length === 0,
  };
}

export type HomePageBehavior = ReturnType<typeof useHomePage>;
