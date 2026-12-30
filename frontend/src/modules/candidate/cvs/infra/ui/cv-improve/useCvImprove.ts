import { skipToken } from "@reduxjs/toolkit/query";
import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { aiJobPollingInterval } from "../../../models/AiJob";
import type { CvDocument } from "../../../models/CvDocument";
import {
  applyImprovement,
  canAffordImprovement,
  improvementCost,
  improvementFailure,
  improvementPhase,
  improvementRows,
  improvementSubject,
  MAX_IMPROVEMENT_INSTRUCTION,
  toggleSection,
  type ImprovableSection,
  type ImprovementTone,
} from "../../../models/cvImprovement";
import { requestCvImprovementAsync } from "../../../usecases/request-cv-improvement/RequestCvImprovementAsync";
import {
  cvsApi,
  useGetMyAiJobQuery,
  useGetMyCvImprovementQuery,
} from "../../api/cvsApi";
import { cvsErrorMessage, failedJobMessage } from "../cvsErrorMessage";

interface Options {
  /** Le CV en cours de modification (ce que l'on compare et ce que l'on change). */
  document: CvDocument;
  /** Langue du CV, celle des textes proposés (R12). */
  language: "fr" | "en";
  /** « Garder » : le CV avec les sections choisies, en modification non enregistrée (R6). */
  onKeep: (next: CvDocument) => void;
  /** Sections demandées en arrivant (depuis le CV ou un conseil) : la feuille s'ouvre. */
  initialSections?: ImprovableSection[] | null;
  /** UC-064 R2 : améliorer ce CV adapté (1 crédit) plutôt que le CV global. */
  tailoredCvId?: string;
}

/**
 * UC-047 (E13) : une feuille qui demande l'amélioration (ton, consigne, coût),
 * attend la tâche, puis montre avant et après. Rien ne change sans « Garder » ;
 * la seconde proposition est offerte (R9).
 */
export function useCvImprove({
  document,
  language,
  onKeep,
  initialSections = null,
  tailoredCvId,
}: Options) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local
  const [sections, setSections] = useState<ImprovableSection[] | null>(
    initialSections && initialSections.length > 0 ? initialSections : null,
  );
  const [tone, setTone] = useState<ImprovementTone>("none");
  const [instruction, setInstruction] = useState("");
  const [idempotencyKey, setIdempotencyKey] = useState(generateUuid);
  const [jobId, setJobId] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const [variant, setVariant] = useState(0);
  const [dropped, setDropped] = useState<ImprovableSection[]>([]);

  // 2. Lectures : le solde, la tâche (relue tant qu'elle tourne), puis le résultat.
  const creditsQuery = useGetMyCreditsQuery();
  const balance = creditsQuery.data?.balance;
  const cachedJob = cvsApi.endpoints.getMyAiJob.useQueryState(
    jobId ?? skipToken,
  ).data;
  const jobQuery = useGetMyAiJobQuery(jobId ?? skipToken, {
    pollingInterval: aiJobPollingInterval(cachedJob),
  });
  const job = jobQuery.data;
  const improvementQuery = useGetMyCvImprovementQuery(
    jobId && job?.status === "succeeded" ? jobId : skipToken,
  );
  const improvement = improvementQuery.data ?? null;
  const proposal = improvement?.proposals[variant] ?? null;

  // 4. Valeurs dérivées
  const requested = sections ?? [];
  const onTailoredCv = tailoredCvId !== undefined;
  const cost = improvementCost(requested, onTailoredCv);
  const phase = improvementPhase({
    opened: sections !== null,
    requested: jobId !== null,
    failed: job?.status === "failed" || improvementQuery.isError,
    hasProposal: proposal !== null,
  });
  const rows = proposal
    ? improvementRows(document, proposal, requested, dropped)
    : [];
  const keptSections = rows.filter((r) => r.kept).map((r) => r.section);

  // 5. Actions
  const open = (next: ImprovableSection[]) => {
    setSections(next);
    setTone("none");
    setInstruction("");
    setIdempotencyKey(generateUuid());
    setJobId(null);
    setError(null);
    setVariant(0);
    setDropped([]);
  };
  const close = () => setSections(null);

  const start = async (key = idempotencyKey) => {
    if (!sections) return;
    setPending(true);
    setError(null);
    const result = await dispatch(
      requestCvImprovementAsync({
        sections,
        tone,
        instruction,
        language,
        idempotencyKey: key,
        tailoredCvId,
      }),
    );
    setPending(false);
    if (requestCvImprovementAsync.fulfilled.match(result)) {
      setJobId(result.payload.jobId);
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  /** La tâche a échoué (crédits rendus) : une nouvelle demande, une nouvelle clé. */
  const startAgain = () => {
    const key = generateUuid();
    setIdempotencyKey(key);
    setJobId(null);
    void start(key);
  };

  // 7. Contrat rendu à la vue
  return {
    phase,
    isOpen: phase !== "closed",
    open,
    close,
    sections: requested,
    subject: improvementSubject(requested),
    tone,
    chooseTone: (next: ImprovementTone) => {
      setTone(next);
      setIdempotencyKey(generateUuid());
    },
    instruction,
    maxInstruction: MAX_IMPROVEMENT_INSTRUCTION,
    changeInstruction: (value: string) => {
      setInstruction(value.slice(0, MAX_IMPROVEMENT_INSTRUCTION));
      setIdempotencyKey(generateUuid());
    },
    cost,
    balance: balance ?? null,
    canAfford: canAffordImprovement(balance, requested, onTailoredCv),
    pending,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    failedMessage:
      phase === "failed"
        ? failedJobMessage(job?.errorCode ?? null, formatMessage)
        : null,
    start: () => void start(),
    retryAction: error && canRetry(error) ? () => void start() : undefined,
    failure: improvementFailure(job?.status, improvementQuery.isError),
    startAgain,
    reread: () => void improvementQuery.refetch(),
    isRereading: improvementQuery.isFetching,
    rows,
    toggle: (section: ImprovableSection) =>
      setDropped((current) => toggleSection(current, section)),
    hasOtherProposal: (improvement?.proposals.length ?? 0) > variant + 1,
    showOtherProposal: () => setVariant((v) => v + 1),
    keptCount: keptSections.length,
    keep: () => {
      if (proposal && keptSections.length > 0) {
        onKeep(applyImprovement(document, proposal, keptSections));
      }
      close();
    },
  };
}

export type CvImproveBehavior = ReturnType<typeof useCvImprove>;
