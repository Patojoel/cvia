import { skipToken } from "@reduxjs/toolkit/query";
import { useEffect, useState } from "react";
import { useLocation, useNavigate, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import {
  tailoredCvsApi,
  useGetMyCoverLetterQuery,
} from "../../../../cvs/infra/api/tailoredCvsApi";
import { letterPollingInterval } from "../../../../cvs/models/CoverLetter";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { SendChannel } from "../../../models/Application";
import {
  allowedStep,
  confirmStep,
  editedMessages,
  isRecipientAsked,
  newApplyDraft,
  nextStep,
  previousStep,
  type ApplyDraft,
  type ApplyStep,
} from "../../../models/applyFlow";
import type {
  ApplicationContent,
  ApplicationDraft,
} from "../../../models/ApplicationMessage";
import { sendApplicationAsync } from "../../../usecases/send-application/SendApplicationAsync";
import {
  applyDraftKey,
  clearApplyDraft,
  readApplyDraft,
  writeApplyDraft,
} from "../../storage/applyDraftStorage";
import { useMessageDraft } from "../message-composer/useMessageDraft";
import { useWrittenMessage } from "../written-message/useWrittenMessage";
import type { ApplyHeader } from "./components/ApplyScreen";

export interface ApplyFlowOptions {
  header: ApplyHeader;
  offerId: string;
  /** `null` : le CV global. */
  tailoredCvId: string | null;
  draft: ApplicationDraft;
  dialCode: string;
}

/**
 * UC-114 : les quatre étapes. Ce que le candidat écrit et valide vit ici, d'un
 * écran à l'autre, et se garde le temps de l'onglet.
 */
export function useApplyFlow({
  header,
  offerId,
  tailoredCvId,
  draft,
  dialCode,
}: ApplyFlowOptions) {
  // 1. Paramètres et outils
  const [search] = useSearchParams();
  const navigate = useNavigate();
  const location = useLocation();
  const dispatch = useAppDispatch();
  const requested = search.get("step");
  const key = applyDraftKey(offerId, tailoredCvId);

  // 2. Lectures : la lettre du CV adapté (404 tant qu'aucune n'a été demandée).
  const letterArg = tailoredCvId ?? skipToken;
  const cachedLetter =
    tailoredCvsApi.endpoints.getMyCoverLetter.useQueryState(letterArg);
  const letterQuery = useGetMyCoverLetterQuery(letterArg, {
    pollingInterval: letterPollingInterval(cachedLetter.data),
  });

  // 3. État local
  const [saved, setSaved] = useState<ApplyDraft>(
    () =>
      readApplyDraft(key) ??
      newApplyDraft({
        applicationId: generateUuid(),
        sendId: generateUuid(),
      }),
  );
  const [isCorrecting, setCorrecting] = useState(false);
  const writing = useWrittenMessage({
    offerId,
    tailoredCvId,
    channel: saved.channel ?? draft.channel,
  });
  const message = useMessageDraft({
    draft,
    dialCode,
    initial: saved,
    written: writing.written,
  });

  // 4. Valeurs dérivées
  const step = allowedStep(requested, saved.confirmed, message.isComplete);
  const hasLetter =
    tailoredCvId !== null &&
    (letterQuery.data ? !!letterQuery.data.body : draft.hasLetter);
  const stepHref = (target: ApplyStep) =>
    candidatePaths.applyStep(offerId, tailoredCvId, target);
  const record = JSON.stringify({
    ...saved,
    channel: message.channel,
    edits: editedMessages(message.messages, message.proposed),
  });

  // 5. Actions
  const change = (values: Partial<ApplyDraft>) =>
    setSaved((current) => ({ ...current, ...values }));

  const confirm = (values: Partial<ApplyDraft> = {}) => {
    change({ ...values, confirmed: confirmStep(saved.confirmed, step) });
    setCorrecting(false);
    const next = nextStep(step);
    if (next) void navigate(stepHref(next), { state: { fromStep: true } });
  };

  const back = () => {
    const previous = previousStep(step);
    if (!previous) return header.back();
    if ((location.state as { fromStep?: boolean } | null)?.fromStep)
      void navigate(-1);
    else void navigate(stepHref(previous), { replace: true });
  };

  const send = async (
    content: ApplicationContent,
  ): Promise<ErrorState | null> => {
    const result = await dispatch(
      sendApplicationAsync({
        applicationId: saved.applicationId,
        sendId: saved.sendId,
        offerId,
        tailoredCvId,
        content,
      }),
    );
    if (!sendApplicationAsync.fulfilled.match(result))
      return result.payload ?? { kind: "unknown" };
    clearApplyDraft(key);
    void navigate(candidatePaths.applicationSent(saved.applicationId), {
      replace: true,
    });
    return null;
  };

  // 6. Effets
  useEffect(() => {
    writeApplyDraft(key, JSON.parse(record) as ApplyDraft);
  }, [key, record]);

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [step]);

  // 7. Contrat rendu à la vue
  return {
    header: { ...header, step, back },
    step,
    /** L'adresse demande une autre étape (ou aucune) : la corriger. */
    redirectHref: requested === step ? null : stepHref(step),
    redirectState: location.state as unknown,
    offerId,
    tailoredCvId,
    draft,
    saved,
    change,
    confirm,
    letter: {
      data: letterQuery.data ?? null,
      isLoading: tailoredCvId !== null && letterQuery.isLoading,
      /** Autre chose que « aucune lettre » : on ne sait pas, on le dit. */
      isError:
        letterQuery.isError &&
        !letterQuery.data &&
        !(
          letterQuery.error &&
          "kind" in letterQuery.error &&
          letterQuery.error.kind === "notFound"
        ),
      error: letterQuery.error,
      isRetrying: letterQuery.isFetching,
      retry: () => void letterQuery.refetch(),
      isAvailable: hasLetter,
    },
    withLetter: hasLetter && saved.isJoined,
    message: {
      ...message,
      // Le message sur mesure s'écrit pour la manière choisie.
      selectChannel: (channel: SendChannel) => {
        change({ channel });
        message.selectChannel(channel);
      },
    },
    writing,
    isCorrecting,
    correct: () => setCorrecting(true),
    isRecipientAsked: isRecipientAsked(
      message.channel,
      message.proposed[message.channel].recipient,
    ),
    send,
  };
}

export type ApplyFlowBehavior = ReturnType<typeof useApplyFlow>;
