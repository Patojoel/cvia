import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  needsNewSend,
  type ApplicationContent,
} from "../../../models/ApplicationMessage";
import { sendFollowUpAsync } from "../../../usecases/send-follow-up/SendFollowUpAsync";
import {
  useGetFollowUpDraftQuery,
  useGetMyApplicationQuery,
} from "../../api/applicationsApi";
import { useDialCode } from "../message-composer/useDialCode";

/** UC-092 : la relance proposée, à relire puis à envoyer avec le même CV. */
export function useFollowUpPage() {
  // 1. Paramètres et outils
  const { applicationId = "" } = useParams();
  const navigate = useNavigate();
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const applicationQuery = useGetMyApplicationQuery(applicationId);
  const draftQuery = useGetFollowUpDraftQuery(applicationId);
  const country = useDialCode();

  // 3. État local
  const [sendId, setSendId] = useState(generateUuid);

  // 4. Valeurs dérivées
  const application = applicationQuery.data;
  const failed = applicationQuery.isError ? applicationQuery : draftQuery;

  // 5. Actions
  const send = async (
    content: ApplicationContent,
  ): Promise<ErrorState | null> => {
    const result = await dispatch(
      sendFollowUpAsync({ applicationId, sendId, content }),
    );
    if (sendFollowUpAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.applicationSent(applicationId), {
        replace: true,
      });
      return null;
    }
    const error = result.payload ?? { kind: "unknown" };
    if (needsNewSend(error)) setSendId(generateUuid());
    return error;
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading:
      applicationQuery.isLoading || draftQuery.isLoading || country.isLoading,
    isError: applicationQuery.isError || draftQuery.isError,
    error: failed.error,
    isRetrying: failed.isFetching,
    retry: () => void failed.refetch(),
    title: application?.title || formatMessage({ id: "applications.untitled" }),
    tailoredCvId: application?.tailoredCvId ?? null,
    draft: draftQuery.data ?? null,
    dialCode: country.dialCode,
    send,
  };
}

export type FollowUpPageBehavior = ReturnType<typeof useFollowUpPage>;
