import { skipToken } from "@reduxjs/toolkit/query";
import { useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import {
  canRequestDescription,
  canRewriteDescription,
  DESCRIPTION_COST,
  descriptionPollingInterval,
} from "../../../models/ProjectDescription";
import { requestProjectDescriptionAsync } from "../../../usecases/request-project-description/RequestProjectDescriptionAsync";
import {
  portfolioApi,
  useGetMyProjectDescriptionQuery,
} from "../../api/portfolioApi";
import type { ProjectForm } from "../../storage/portfolioLocalStorage";
import { portfolioErrorMessage } from "../portfolioErrorMessage";

/**
 * UC-102 : faire écrire la description. L'id de la demande reste dans le
 * brouillon : en revenant sur le projet, on retrouve le texte payé. Rien
 * n'entre dans le champ sans « Utiliser ce texte ».
 */
export function useProjectDescription(
  form: ProjectForm,
  update: (patch: Partial<ProjectForm>) => void,
) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage, language } = useI18n();

  // 3. État local : les mêmes ids tant que la même demande n'a pas abouti.
  const attempt = useRef<{
    signature: string;
    descriptionId: string;
    idempotencyKey: string;
  } | null>(null);
  const [isSending, setIsSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const { descriptionId, draft } = form;
  // Les quelques mots du candidat servent de notes à l'assistant.
  const notes = draft.description;

  // 4. Lectures
  const cached = portfolioApi.endpoints.getMyProjectDescription.useQueryState(
    descriptionId ?? skipToken,
  );
  const query = useGetMyProjectDescriptionQuery(descriptionId ?? skipToken, {
    pollingInterval: descriptionPollingInterval(cached.data?.status),
  });
  const balance = useGetMyCreditsQuery().data?.balance;

  // 5. Dérivées
  const description = descriptionId === null ? undefined : query.currentData;
  const isUnreadable = descriptionId !== null && query.isError && !description;
  const isWriting =
    descriptionId !== null &&
    !isUnreadable &&
    (description === undefined || description.status === "writing");

  // 6. Actions
  const write = async () => {
    const wanted = {
      title: draft.title,
      role: draft.role,
      notes,
      language: language === "Fr" ? ("fr" as const) : ("en" as const),
    };
    const signature = JSON.stringify(wanted);
    if (attempt.current?.signature !== signature)
      attempt.current = {
        signature,
        descriptionId: generateUuid(),
        idempotencyKey: generateUuid(),
      };
    const ids = attempt.current;
    setIsSending(true);
    setError(null);
    const result = await dispatch(
      requestProjectDescriptionAsync({
        ...wanted,
        descriptionId: ids.descriptionId,
        idempotencyKey: ids.idempotencyKey,
      }),
    );
    setIsSending(false);
    if (requestProjectDescriptionAsync.fulfilled.match(result)) {
      attempt.current = null;
      update({ descriptionId: result.payload.descriptionId });
    } else setError(result.payload ?? { kind: "unknown" });
  };

  // Le renvoi en cours efface l'échec précédent.
  const failure =
    !isSending && !error && description?.status === "failed"
      ? { kind: "server" as const, code: description.errorCode ?? undefined }
      : null;

  // 7. Contrat rendu à la vue
  return {
    canWrite:
      canRequestDescription(draft.title, notes) &&
      (balance ?? 0) >= DESCRIPTION_COST,
    isShort: balance !== undefined && balance < DESCRIPTION_COST,
    cost: DESCRIPTION_COST,
    write: () => void write(),
    isSending,
    isWriting,
    proposal:
      description?.status === "ready" ? (description.text ?? null) : null,
    use: (text: string) =>
      update({
        draft: { ...draft, description: text },
        descriptionId: null,
      }),
    dismiss: () => update({ descriptionId: null }),
    failureMessage: failure
      ? failure.code && failure.code !== "AI_FAILED"
        ? portfolioErrorMessage(failure, formatMessage)
        : formatMessage({ id: "portfolio.assistant.failed" })
      : null,
    isUnreadable,
    isRereading: query.isFetching,
    /** La demande n'est pas partie, ou le texte payé ne se relit pas. */
    retry: error
      ? canRetry(error) && canRequestDescription(draft.title, notes)
        ? () => void write()
        : undefined
      : isUnreadable
        ? () => void query.refetch()
        : undefined,
    /** La rédaction a échoué, crédits rendus : une nouvelle demande, à son prix. */
    paidRetry:
      failure &&
      canRewriteDescription(failure.code ?? null) &&
      canRequestDescription(draft.title, notes)
        ? () => void write()
        : undefined,
    errorMessage: error
      ? portfolioErrorMessage(error, formatMessage)
      : isUnreadable
        ? portfolioErrorMessage(query.error as ErrorState, formatMessage)
        : null,
  };
}

export type ProjectDescriptionBehavior = ReturnType<
  typeof useProjectDescription
>;
