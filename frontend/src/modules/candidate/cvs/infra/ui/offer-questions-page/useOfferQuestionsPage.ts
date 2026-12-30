import { useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { useGetMyJobOfferQuery } from "@/modules/candidate/offers/infra/api/offersApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { isLetterTone, tailorCost } from "../../../models/CoverLetter";
import {
  isAnswerComplete,
  questionsToAsk,
  statementFor,
  type AnswerLevel,
  type DraftAnswer,
  type OfferDemand,
} from "../../../models/OfferComparison";
import { hasCvForOffer } from "../../../models/TailoredCv";
import { answerOfferQuestionsAsync } from "../../../usecases/answer-offer-questions/AnswerOfferQuestionsAsync";
import {
  useGetMyOfferComparisonQuery,
  useListMyTailoredCvsQuery,
} from "../../api/tailoredCvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";
import { useRequestTailoredCv } from "../tailor-offer/useRequestTailoredCv";

/**
 * UC-068 R3 à R5 : une question par écran, trois réponses, le poste pour un
 * oui, et la phrase exacte que le CV dira avant de confirmer. La dernière
 * enregistre tout, puis lance l'adaptation si le solde le permet.
 */
export function useOfferQuestionsPage() {
  // 1. Paramètres et outils
  const { offerId = "" } = useParams();
  const [search] = useSearchParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const tailoring = useRequestTailoredCv(offerId);

  // 2. Lectures
  const query = useGetMyOfferComparisonQuery(offerId);
  const offer = useGetMyJobOfferQuery(offerId).data;
  const credits = useGetMyCreditsQuery().data;
  const cards = useListMyTailoredCvsQuery().data;
  const comparison = query.data;

  // 3. État local : les questions ne changent pas pendant qu'on y répond.
  const [questions, setQuestions] = useState<OfferDemand[] | null>(null);
  const [step, setStep] = useState(0);
  const [answers, setAnswers] = useState<Record<string, DraftAnswer>>({});
  const [isSaved, setIsSaved] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  if (questions === null && comparison?.status === "ready")
    setQuestions(questionsToAsk(comparison));

  // 4. Valeurs dérivées
  const total = questions?.length ?? 0;
  const demand = questions?.[step];
  const answer = demand ? answers[demand.label] : undefined;
  const isLast = step === total - 1;
  const tone = search.get("letter") ?? "";
  const letterTone = isLetterTone(tone) ? tone : undefined;
  const cost = tailorCost(letterTone !== undefined);
  // Un CV existe déjà, ou le solde manque : les réponses s'enregistrent, l'offre propose la suite.
  const willTailor =
    (credits?.balance ?? 0) >= cost && !hasCvForOffer(cards, offerId);
  const failure = error ?? tailoring.error;
  const offerHref = candidatePaths.offer(offerId);

  // 5. Actions
  const change = (next: DraftAnswer) => {
    if (!demand) return;
    setIsSaved(false);
    setAnswers((old) => ({ ...old, [demand.label]: next }));
  };

  const save = async (): Promise<boolean> => {
    if (isSaved) return true;
    setSaving(true);
    setError(null);
    const result = await dispatch(
      answerOfferQuestionsAsync({
        offerId,
        answers: (questions ?? []).flatMap((question) => {
          const given = answers[question.label];
          return given
            ? [
                {
                  demand: question.label,
                  level: given.level,
                  place: given.place ?? "",
                  statement: statementFor(question, given.level),
                },
              ]
            : [];
        }),
      }),
    );
    setSaving(false);
    const done = answerOfferQuestionsAsync.fulfilled.match(result);
    setIsSaved(done);
    if (!done) setError(result.payload ?? { kind: "unknown" });
    return done;
  };

  const next = async () => {
    if (!isLast) {
      setStep(step + 1);
      return;
    }
    if (!(await save())) return;
    if (willTailor)
      await tailoring.request(
        search.get("lang") === "en" ? "en" : "fr",
        letterTone,
      );
    else void navigate(offerHref);
  };

  const reload = () => {
    setError(null);
    setAnswers({});
    setStep(0);
    void navigate(offerHref, { replace: true });
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading:
      query.isLoading || (comparison?.status === "ready" && !questions),
    isError: query.isError && !comparison,
    error: query.error,
    retry: () => void query.refetch(),
    isRetrying: query.isFetching,
    title: offer?.sheet?.title ?? "",
    company: offer?.sheet?.company ?? "",
    offerHref,
    demand,
    // Pas de « ? » ni de « : » seul en début de ligne.
    question: demand?.question.replace(/ ([:?!;»])/g, "\u00a0$1") ?? "",
    step,
    total,
    level: answer?.level ?? null,
    place: answer?.place ?? null,
    places: comparison?.places ?? [],
    /** R4 : la phrase au poste choisi ; ailleurs, seulement la compétence. */
    preview:
      demand && answer && answer.level !== "never" && answer.place !== null
        ? answer.place && statementFor(demand, answer.level)
          ? {
              place: answer.place,
              text: statementFor(demand, answer.level),
            }
          : { place: "", text: demand.label }
        : null,
    canContinue: isAnswerComplete(answer),
    isLast,
    willTailor,
    cost,
    busy: saving || tailoring.sending,
    errorMessage: failure ? cvsErrorMessage(failure, formatMessage) : null,
    isOutdated: error?.code === "OFFER_COMPARISON_OUTDATED",
    reload,
    chooseLevel: (level: AnswerLevel) =>
      change({
        level,
        place: level === "never" ? null : (answer?.place ?? null),
      }),
    choosePlace: (place: string) => answer && change({ ...answer, place }),
    previous: step > 0 ? () => setStep(step - 1) : null,
    next: () => void next(),
    /** Seule la dernière question envoie : la refaire avec les réponses à l'écran. */
    retryAction:
      isLast && failure && canRetry(failure) ? () => void next() : undefined,
  };
}

export type OfferQuestionsPageBehavior = ReturnType<
  typeof useOfferQuestionsPage
>;
