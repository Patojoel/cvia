import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  calendarDaysBetween,
  deadlineState,
  groupApplications,
  interviewCount,
  type ApplicationToSend,
} from "../../../models/Application";
import { useListMyApplicationsQuery } from "../../api/applicationsApi";
import { useSentLine } from "../components/useSentLine";

/** UC-091 : les entretiens à venir, ce qui reste à envoyer, puis les candidatures parties. */
export function useApplicationsPage() {
  // 1. Paramètres et outils
  const { formatDate, formatMessage } = useI18n();
  const sentLine = useSentLine();

  // 2. Lectures
  const query = useListMyApplicationsQuery();

  // 3. État local : l'heure d'ouverture, pour dater toute la page pareil.
  const [now] = useState(() => new Date());

  // 4. Valeurs dérivées
  const mine = query.data;
  const { interviews, others } = groupApplications(mine?.sent ?? [], now);
  const titleOf = (title: string) =>
    title || formatMessage({ id: "applications.untitled" });

  const deadlineOf = (item: ApplicationToSend) => {
    const state = deadlineState(item.deadline, now);
    if (!state || !item.deadline) return null;
    if (state.kind === "passed")
      return {
        isPressing: true,
        text: formatMessage({ id: "applications.list.deadlinePassed" }),
      };
    if (state.kind === "soon")
      return {
        isPressing: true,
        text:
          state.days === 0
            ? formatMessage({ id: "applications.list.deadlineToday" })
            : formatMessage({
                id: "applications.list.deadlineSoon",
                values: { days: state.days },
              }),
      };
    return {
      isPressing: false,
      text: formatMessage({
        id: "applications.list.deadlineOn",
        values: {
          date: formatDate(`${item.deadline}T00:00`, {
            day: "numeric",
            month: "long",
          }),
        },
      }),
    };
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError && !mine,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    isBusy: query.isFetching && !query.isLoading,
    isEmpty: !!mine && mine.sent.length === 0 && mine.toSend.length === 0,
    sentThisMonth: mine?.sentThisMonth ?? 0,
    interviewCount: interviewCount(mine?.sent ?? []),
    interviews: interviews.map((card) => ({
      id: card.id,
      href: candidatePaths.application(card.id),
      date: new Date(card.interviewAt ?? now),
      time: formatDate(card.interviewAt ?? now, {
        hour: "2-digit",
        minute: "2-digit",
      }),
      title: titleOf(card.title),
      company: card.company,
    })),
    toSend: (mine?.toSend ?? []).map((item) => ({
      id: item.tailoredCvId,
      href: candidatePaths.apply(item.offerId, item.tailoredCvId),
      title: titleOf(item.title),
      company: item.company,
      deadline: deadlineOf(item),
    })),
    sent: others.map((card) => ({
      id: card.id,
      href: candidatePaths.application(card.id),
      followUpHref: card.isFollowUpDue
        ? candidatePaths.applicationFollowUp(card.id)
        : null,
      title: titleOf(card.title),
      line: card.isFollowUpDue
        ? formatMessage({
            id: "applications.list.noAnswer",
            values: {
              days: calendarDaysBetween(new Date(card.lastSentAt), now),
            },
          })
        : sentLine(card.company, card.lastSentAt, now),
      stage: card.stage,
    })),
    newOfferHref: candidatePaths.newOffer,
  };
}

export type ApplicationsPageBehavior = ReturnType<typeof useApplicationsPage>;
