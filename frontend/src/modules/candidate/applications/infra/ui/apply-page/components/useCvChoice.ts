import { skipToken } from "@reduxjs/toolkit/query";
import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetMyGlobalCvQuery } from "../../../../../cvs/infra/api/cvsApi";
import {
  useGetMyTailoredCvQuery,
  useListMyTailoredCvsQuery,
} from "../../../../../cvs/infra/api/tailoredCvsApi";
import { useTailorOffer } from "../../../../../cvs/infra/ui/tailor-offer/useTailorOffer";
import type { TailorLanguage } from "../../../../../cvs/models/TailoredCv";
import { inOfferLanguageFirst } from "../../../../../cvs/models/translation";
import { useCvPaperSettings } from "../../../../../documents/infra/ui/components/useCvPaperSettings";
import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { withApplyResume } from "../../../../models/applyResume";

const GLOBAL = "global";
const NEW = "new";

/**
 * UC-090 R3 : un CV adapté déjà prêt pour cette offre, un nouveau (3 crédits),
 * ou le CV global, gratuit. Le score montré est celui du CV choisi ; un CV
 * pas encore adapté n'en a pas.
 */
export function useCvChoice(offerId: string, offerLanguage: TailorLanguage) {
  // 1. Paramètres et outils
  const navigate = useNavigate();
  const { formatDate, formatMessage } = useI18n();
  const tailor = useTailorOffer(offerId, offerLanguage, { fromApply: true });

  // 2. Lectures
  const listQuery = useListMyTailoredCvsQuery();
  const globalQuery = useGetMyGlobalCvQuery();
  const paper = useCvPaperSettings();
  const forOffer = inOfferLanguageFirst(
    (listQuery.data ?? []).filter(
      (card) => card.offerId === offerId && card.status !== "failed",
    ),
    offerLanguage,
  );
  const ready = forOffer.filter((card) => card.status === "ready");
  const generating = forOffer.find((card) => card.status === "generating");
  const first = ready[0];

  // 3. État local
  const [picked, setPicked] = useState<string | null>(null);

  // 4. Valeurs dérivées
  const selected = picked ?? first?.id ?? generating?.id ?? NEW;
  const isGlobal = selected === GLOBAL;
  const selectedReady = ready.find((card) => card.id === selected);
  const shownTailored = selectedReady ?? first;
  const tailoredQuery = useGetMyTailoredCvQuery(shownTailored?.id ?? skipToken);
  const isNew = selected === NEW;

  // 7. Contrat rendu à la vue
  return {
    isLoading: listQuery.isLoading || globalQuery.isLoading,
    hasNoCv: tailor.hasNoGlobalCv && ready.length === 0,
    guidedHref: tailor.guidedHref,
    selected,
    select: setPicked,
    adapted: [
      ...ready.map((card) => ({
        value: card.id,
        title:
          ready.length > 1
            ? card.title
            : formatMessage({ id: "applications.choice.adapted" }),
        hint: formatMessage({
          id: "applications.choice.adaptedReady",
          values: {
            date: formatDate(card.createdAt, {
              day: "numeric",
              month: "long",
            }),
          },
        }),
        /** `null` : prêt, score à venir. */
        score: card.scoreAfter,
      })),
      ...(generating && ready.length === 0
        ? [
            {
              value: generating.id,
              title: formatMessage({ id: "applications.choice.adapted" }),
              hint: formatMessage({ id: "applications.choice.generating" }),
              score: undefined,
            },
          ]
        : []),
    ],
    /** Rien d'adapté encore : le proposer, avec son prix. */
    newCost: ready.length === 0 && !generating ? tailor.cost : null,
    papers: {
      options: paper.options,
      style: paper.style,
      photoVersion: paper.photoVersion,
      global: globalQuery.data?.document ?? null,
      adapted: tailoredQuery.data?.document ?? null,
      isGlobalInFront: isGlobal,
      score: isGlobal
        ? (tailor.comparison.score?.value ?? null)
        : (selectedReady?.scoreAfter ?? null),
    },
    action: isNew
      ? tailor.canAfford
        ? ("adapt" as const)
        : ("topUp" as const)
      : selected === generating?.id
        ? ("follow" as const)
        : ("continue" as const),
    balance: tailor.balance,
    cost: tailor.cost,
    isAdapting: tailor.sending,
    errorMessage: tailor.errorMessage,
    retryAction: tailor.retryAction,
    adapt: tailor.generate,
    go: () =>
      void navigate(
        selected === generating?.id
          ? withApplyResume(candidatePaths.tailoredCv(selected), {
              offerId,
              tailoredCvId: selected,
              step: "cv",
            })
          : candidatePaths.apply(offerId, isGlobal ? null : selected),
      ),
  };
}

export const GLOBAL_CHOICE = GLOBAL;
export const NEW_CHOICE = NEW;

export type CvChoiceBehavior = ReturnType<typeof useCvChoice>;
