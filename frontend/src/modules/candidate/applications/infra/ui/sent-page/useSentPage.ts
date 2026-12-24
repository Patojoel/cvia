import { useParams } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetMyGlobalCvQuery } from "../../../../cvs/infra/api/cvsApi";
import { firstNameOf } from "../../../../cvs/models/firstCvFlow";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import { followUpDate } from "../../../models/Application";
import { useGetMyApplicationQuery } from "../../api/applicationsApi";

/** UC-090 : la candidature vient de partir ; la suite est datée. */
export function useSentPage() {
  // 1. Paramètres et outils
  const { applicationId = "" } = useParams();
  const { formatDate, formatMessage } = useI18n();

  // 2. Lectures
  const query = useGetMyApplicationQuery(applicationId);
  const cv = useGetMyGlobalCvQuery();

  // 4. Valeurs dérivées
  const application = query.data;
  const last = application?.sends.at(-1);
  const firstName = cv.data ? firstNameOf(cv.data.document) : "";

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    ticket:
      application && last
        ? {
            headline:
              application.sends.length > 1
                ? formatMessage({ id: "applications.sent.followUpTitle" })
                : firstName
                  ? formatMessage({
                      id: "applications.sent.title",
                      values: { name: firstName },
                    })
                  : formatMessage({ id: "applications.sent.titleNoName" }),
            title:
              application.title ||
              formatMessage({ id: "applications.untitled" }),
            employer: [application.company, application.location]
              .filter(Boolean)
              .join(", "),
            sentAt: formatDate(last.sentAt, {
              day: "numeric",
              month: "short",
              hour: "2-digit",
              minute: "2-digit",
            }),
            channel: formatMessage({
              id: `applications.channel.${last.channel}`,
            }),
            followUpOn: followUpDate(last.sentAt),
          }
        : null,
    listHref: candidatePaths.applications,
    newOfferHref: candidatePaths.newOffer,
  };
}

export type SentPageBehavior = ReturnType<typeof useSentPage>;
