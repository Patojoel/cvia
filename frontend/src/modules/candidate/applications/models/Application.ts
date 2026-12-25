/** Les applications qui s'ouvrent pour envoyer. */
export const SEND_CHANNELS = ["email", "whatsapp"] as const;
export type SendChannel = (typeof SEND_CHANNELS)[number];
/** `site` ne sert plus qu'à relire les envois notés avant son retrait. */
export type ApplicationChannel = SendChannel | "site";

export const APPLICATION_STAGES = [
  "sent",
  "interview",
  "refused",
  "accepted",
] as const;
export type ApplicationStage = (typeof APPLICATION_STAGES)[number];

/** L'étape à noter : « en attente » ramène à une candidature envoyée. */
export type ApplicationStepKind =
  "waiting" | "interview" | "refused" | "accepted";

/** UC-091 R1 : un CV adapté prêt, pas encore envoyé. */
export interface ApplicationToSend {
  offerId: string;
  tailoredCvId: string;
  title: string;
  company: string;
  /** Date ISO (AAAA-MM-JJ) ou rien. */
  deadline: string | null;
}

/** Une carte du suivi. */
export interface ApplicationCard {
  id: string;
  offerId: string;
  title: string;
  company: string;
  stage: ApplicationStage;
  interviewAt: string | null;
  sends: number;
  lastSentAt: string;
  isFollowUpDue: boolean;
}

export interface MyApplications {
  sentThisMonth: number;
  toSend: ApplicationToSend[];
  sent: ApplicationCard[];
}

/** Un envoi : le premier, puis les relances. */
export interface ApplicationSend {
  id: string;
  channel: ApplicationChannel;
  recipient: string;
  subject: string;
  body: string;
  sentAt: string;
}

export interface Application {
  id: string;
  offerId: string;
  tailoredCvId: string | null;
  title: string;
  company: string;
  location: string;
  stage: ApplicationStage;
  interviewAt: string | null;
  isFollowUpDue: boolean;
  canFollowUp: boolean;
  note: string;
  version: number;
  sends: ApplicationSend[];
}

export const FOLLOW_UP_AFTER_DAYS = 7;
export const NOTE_MAX = 2000;
const DAY_MS = 86_400_000;

const localDay = (date: Date): number =>
  Date.UTC(date.getFullYear(), date.getMonth(), date.getDate());

/** Jours de calendrier entre deux dates, à l'heure du téléphone (hier = 1). */
export const calendarDaysBetween = (from: Date, to: Date): number =>
  Math.round((localDay(to) - localDay(from)) / DAY_MS);

export type DeadlineState =
  { kind: "passed" } | { kind: "soon"; days: number } | { kind: "later" };

const SOON_DAYS = 2;

/** UC-091 R1 : la date limite prévient deux jours avant. */
export const deadlineState = (
  deadline: string | null,
  now: Date,
): DeadlineState | null => {
  if (!deadline) return null;
  const [year = 0, month = 1, day = 1] = deadline.split("-").map(Number);
  const days = calendarDaysBetween(now, new Date(year, month - 1, day));
  if (days < 0) return { kind: "passed" };
  return days <= SOON_DAYS ? { kind: "soon", days } : { kind: "later" };
};

/** Un entretien à venir, ou du jour même. */
export const isInterviewAhead = (
  card: Pick<ApplicationCard, "stage" | "interviewAt">,
  now: Date,
): boolean =>
  card.stage === "interview" &&
  card.interviewAt !== null &&
  calendarDaysBetween(now, new Date(card.interviewAt)) >= 0;

/** Le suivi : les entretiens à venir d'abord, du plus proche au plus lointain, puis le reste. */
export const groupApplications = (
  cards: readonly ApplicationCard[],
  now: Date,
): { interviews: ApplicationCard[]; others: ApplicationCard[] } => ({
  interviews: cards
    .filter((card) => isInterviewAhead(card, now))
    .sort((a, b) => (a.interviewAt ?? "").localeCompare(b.interviewAt ?? "")),
  others: cards.filter((card) => !isInterviewAhead(card, now)),
});

/** Les entretiens décrochés, acceptées comprises. */
export const interviewCount = (cards: readonly ApplicationCard[]): number =>
  cards.filter(
    (card) => card.stage === "interview" || card.stage === "accepted",
  ).length;

/** Où en est la candidature, sur trois étapes : envoyée, entretien, réponse. */
export const STAGE_STEPS = 3;
export const stageStep = (stage: ApplicationStage): number =>
  stage === "sent" ? 1 : stage === "interview" ? 2 : 3;

export type ApplicationsSummary =
  | { kind: "interview"; count: number }
  | { kind: "followUp"; count: number }
  | { kind: "toSend"; count: number }
  | { kind: "sent"; count: number };

/** La tuile de l'accueil : ce qui demande quelque chose d'abord. */
export const summarizeApplications = (
  mine: MyApplications,
  now: Date,
): ApplicationsSummary => {
  const interviews = groupApplications(mine.sent, now).interviews.length;
  if (interviews > 0) return { kind: "interview", count: interviews };
  const due = mine.sent.filter((card) => card.isFollowUpDue).length;
  if (due > 0) return { kind: "followUp", count: due };
  if (mine.toSend.length > 0)
    return { kind: "toSend", count: mine.toSend.length };
  return { kind: "sent", count: mine.sent.length };
};

/** Le jour où une relance se prépare, si l'employeur n'a pas répondu. */
export const followUpDate = (sentAt: string): Date => {
  const date = new Date(sentAt);
  date.setDate(date.getDate() + FOLLOW_UP_AFTER_DAYS);
  return date;
};

/** L'instant de l'entretien, depuis les champs jour et heure du téléphone ; `null` si l'un manque. */
export const interviewInstant = (day: string, time: string): string | null => {
  if (!day || !time) return null;
  const date = new Date(`${day}T${time}`);
  return Number.isNaN(date.getTime()) ? null : date.toISOString();
};

const twoDigits = (value: number): string => String(value).padStart(2, "0");

/** L'inverse : l'instant enregistré, dans les champs jour et heure. */
export const interviewFields = (
  instant: string | null,
): { day: string; time: string } => {
  if (!instant) return { day: "", time: "" };
  const date = new Date(instant);
  return {
    day: `${date.getFullYear()}-${twoDigits(date.getMonth() + 1)}-${twoDigits(date.getDate())}`,
    time: `${twoDigits(date.getHours())}:${twoDigits(date.getMinutes())}`,
  };
};
