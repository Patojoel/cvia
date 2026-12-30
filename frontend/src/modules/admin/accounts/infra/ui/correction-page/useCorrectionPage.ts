import { useState, type FormEvent } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useAdminWrite } from "../../../../components/useAdminWrite";
import { adminPaths } from "../../../../routes/adminRoutes";
import {
  balanceAfter,
  correctionBlocker,
  correctionIssues,
  correctionRefusal,
  editCorrection,
  sourceKindOf,
  EMPTY_CORRECTION,
  signedAmount,
  type CorrectionDraft,
} from "../../../models/creditCorrection";
import { adjustCreditsAsync } from "../../../usecases/adjust-credits/AdjustCreditsAsync";
import { useGetSupportAccountQuery } from "../../api/accountsApi";

/** UC-076 : corriger le solde, une seule fois par formulaire ouvert. */
export function useCorrectionPage() {
  const { userId = "" } = useParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { data: me } = useGetMeQuery();
  const query = useGetSupportAccountQuery(userId);
  const sheet = query.isError ? undefined : query.currentData;

  const [draft, setDraft] = useState<CorrectionDraft>(EMPTY_CORRECTION);
  const [showIssues, setShowIssues] = useState(false);
  // Gardée tant que le formulaire est ouvert : un renvoi ne corrige pas deux fois.
  const [idempotencyKey] = useState(generateUuid);
  const write = useAdminWrite();

  const available = sheet?.balance.available ?? 0;
  const issues = correctionIssues(draft, available);
  const blocker = sheet ? correctionBlocker(sheet, userId, me?.id) : null;

  const sourceKind = sourceKindOf(draft.reason);
  const sources =
    sourceKind === "payment"
      ? { kind: sourceKind, items: sheet?.payments ?? [] }
      : sourceKind === "task"
        ? { kind: sourceKind, items: sheet?.aiJobs ?? [] }
        : null;

  const send = async () => {
    const amount = signedAmount(draft);
    if (Object.keys(issues).length > 0 || amount === null || !draft.reason) {
      setShowIssues(true);
      return;
    }
    const command = {
      userId,
      amount,
      reason: draft.reason,
      comment: draft.comment.trim(),
      sourceId: sourceKind ? draft.sourceId : null,
      idempotencyKey,
    };
    if (await write.run(() => dispatch(adjustCreditsAsync(command)).unwrap()))
      void navigate(adminPaths.account(userId), {
        replace: true,
      });
  };

  return {
    userId,
    draft,
    /** Le formulaire encore ouvert, avec la même clé : rien n'est corrigé deux fois. */
    retryWrite: () => void send(),
    edit: (change: Partial<CorrectionDraft>) => {
      setDraft((current) => editCorrection(current, change));
      write.clearError();
    },
    issues: showIssues ? issues : {},
    available: sheet ? available : undefined,
    after: balanceAfter(draft, available),
    blocker,
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
    isSubmitting: write.isSubmitting,
    submitError: write.error,
    /** Refus propre à la source choisie, plus précis que le message général. */
    refusal: write.error ? correctionRefusal(write.error, draft.reason) : null,
    sources,
    isInitialLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    retry: () => void query.refetch(),
  };
}

export type CorrectionPageBehavior = ReturnType<typeof useCorrectionPage>;
