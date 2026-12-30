import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { deadlineState } from "../../../models/Application";
import {
  offerAction,
  offerState,
  type MyOffer,
  type OfferAction,
} from "../../../models/MyOffer";

type Tone = "highlight" | "info" | "success" | "neutral";

/** Où mène l'action ; `null` : l'offre doit d'abord être ouverte. */
const actionHref = (offer: MyOffer, action: OfferAction): string | null => {
  const { application } = offer;
  if (action === "apply") {
    if (offer.isOpened) return candidatePaths.apply(offer.id);
    const canOpen =
      offer.origin === "alert" ||
      (offer.origin === "search" && offer.searchId !== null);
    return canOpen ? null : candidatePaths.offer(offer.id);
  }
  if (action === "send")
    return candidatePaths.apply(offer.id, offer.tailoredCvId ?? undefined);
  if (!application) return candidatePaths.offer(offer.id);
  return action === "followUp"
    ? candidatePaths.applicationFollowUp(application.id)
    : candidatePaths.application(application.id);
};

/** Une offre, écrite dans la langue de l'interface. */
export function useOfferRows(now: Date) {
  const { formatDate, formatMessage, formatRelativeTime } = useI18n();
  // Un jour sans heure : lu à midi, aucun fuseau ne le décale.
  const day = (value: string, month: "long" | "short") =>
    formatDate(`${value}T12:00`, { day: "numeric", month });

  const stateOf = (offer: MyOffer): { text: string; tone: Tone } => {
    const state = offerState(offer, now);
    switch (state.kind) {
      case "published":
        return {
          text:
            state.days < 30
              ? formatMessage({
                  id: "myOffers.state.published",
                  values: {
                    when: formatRelativeTime(-state.days, "day", {
                      numeric: "auto",
                    }),
                  },
                })
              : formatMessage({
                  id: "myOffers.state.publishedOn",
                  values: { date: day(state.date, "long") },
                }),
          tone: "info",
        };
      case "undated":
        return {
          text: formatMessage({ id: "myOffers.state.undated" }),
          tone: "info",
        };
      case "cvReady":
        return {
          text: formatMessage({ id: "myOffers.state.cvReady" }),
          tone: "highlight",
        };
      case "sent":
        return {
          text: formatMessage({
            id: state.isFollowUpDue
              ? "myOffers.state.noAnswer"
              : "myOffers.state.sent",
            values: { days: state.days },
          }),
          tone: "info",
        };
      case "interview":
        return {
          text: state.at
            ? formatMessage({
                id: "myOffers.state.interviewOn",
                values: {
                  date: formatDate(state.at, {
                    day: "numeric",
                    month: "long",
                  }),
                },
              })
            : formatMessage({ id: "myOffers.state.interview" }),
          tone: "success",
        };
      case "refused":
        return {
          text: formatMessage({ id: "myOffers.state.refused" }),
          tone: "neutral",
        };
      case "accepted":
        return {
          text: formatMessage({ id: "myOffers.state.accepted" }),
          tone: "success",
        };
    }
  };

  /** La date limite ne compte que tant que rien n'est parti. */
  const deadlineOf = (offer: MyOffer) => {
    if (offer.step !== "new" && offer.step !== "to_send") return null;
    const state = deadlineState(offer.deadline, now);
    if (!state || !offer.deadline) return null;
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
        values: { date: day(offer.deadline, "long") },
      }),
    };
  };

  return (offer: MyOffer) => {
    const action = offerAction(offer);
    const state = stateOf(offer);
    return {
      offer,
      id: offer.id,
      title: offer.title || formatMessage({ id: "applications.untitled" }),
      employer: [
        offer.company,
        offer.isRemote
          ? formatMessage({ id: "myOffers.remote" })
          : offer.location,
      ]
        .filter((part) => part.trim() !== "")
        .join(", "),
      stateText: state.text,
      /** Dans le tableau large, la date a sa colonne. */
      pillText:
        offer.step === "new"
          ? formatMessage({ id: "myOffers.state.new" })
          : state.text,
      tone: state.tone,
      published: offer.postedOn
        ? day(offer.postedOn, "short")
        : formatMessage({ id: "myOffers.undated" }),
      publishedText: offer.postedOn
        ? formatMessage({
            id: "myOffers.state.publishedOn",
            values: { date: day(offer.postedOn, "long") },
          })
        : formatMessage({ id: "myOffers.state.undated" }),
      deadline: deadlineOf(offer),
      action,
      actionLabel: formatMessage({ id: `myOffers.action.${action}` }),
      href: actionHref(offer, action),
      /** Notre lecture de l'annonce ; jamais le site où elle a été trouvée. */
      offerHref: offer.isOpened ? candidatePaths.offer(offer.id) : null,
    };
  };
}

export type OfferRow = ReturnType<ReturnType<typeof useOfferRows>>;
