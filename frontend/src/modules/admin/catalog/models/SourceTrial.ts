import type { SourceControl } from "./SourceControl";

/** Pourquoi une liste ou une page n'a pas été lue (UC-119 R10). */
export const READING_PROBLEMS = [
  "robots_forbidden",
  "blocked",
  "delay_too_long",
  "link_invalid",
  "not_found",
  "too_large",
  "unreachable",
  "unreadable",
  "platform_unknown",
  "request_body_invalid",
  "money",
  "not_an_offer",
  "unreadable_answer",
  "ai_unavailable",
  "too_slow",
  "empty",
  "other",
] as const;
export type ReadingProblem = (typeof READING_PROBLEMS)[number];

export const CONTRACTS = [
  "cdi",
  "cdd",
  "internship",
  "freelance",
  "temporary",
  "other",
] as const;
export type Contract = (typeof CONTRACTS)[number];

export const TRIAL_STATES = ["running", "done", "failed"] as const;
export type TrialState = (typeof TRIAL_STATES)[number];

/** Une annonce lue pour l'essai : « vide » veut dire « non écrit sur la page ». */
export interface TrialPosting {
  url: string;
  title: string;
  company: string;
  location: string;
  contract: Contract | null;
  salary: string;
  postedOn: string | null;
  deadline: string | null;
  isRemote: boolean;
  missions: string[];
  skills: string[];
  hasContact: boolean;
  readByAi: boolean;
}

export interface SourceTrial {
  revision: number;
  requestedAt: string;
  state: TrialState;
  readCount: number;
  costUsdMicros: number | null;
  linksFound: number;
  problem: ReadingProblem | null;
  suggestedLinkFilter: string | null;
  postings: TrialPosting[];
  refused: { url: string; problem: ReadingProblem }[];
}

export type TrialOutcome =
  | "none"
  | "running"
  /** L'adresse ou le mode a changé depuis : l'essai ne prouve plus rien. */
  | "outdated"
  /** La tâche n'est pas allée au bout. */
  | "failed"
  /** Rien de lisible : ni liste, ni poste. */
  | "unread"
  | "read";

type Tried = Pick<SourceControl, "revision" | "lastTrial">;

export function trialOutcome({ revision, lastTrial }: Tried): TrialOutcome {
  if (!lastTrial) return "none";
  if (lastTrial.state === "running") return "running";
  if (lastTrial.revision !== revision) return "outdated";
  if (lastTrial.state === "failed") return "failed";
  return lastTrial.readCount > 0 ? "read" : "unread";
}

/** L'essai se relit toutes les 3 s tant qu'il tourne : un site lent prend son temps. */
export const trialPollingInterval = (source: Tried | undefined): number =>
  source && trialOutcome(source) === "running" ? 3000 : 0;

type Controlled = Pick<
  SourceControl,
  "step" | "missing" | "refusals" | "revision" | "lastTrial"
>;

/**
 * R10 : tout le reste est fait, rien ne refuse la lecture, aucun essai ne tourne.
 * Un site qui a refusé la dernière lecture peut être essayé une autre fois.
 */
export const canTry = (source: Controlled): boolean =>
  source.step !== "discarded" &&
  source.refusals.every((refusal) => refusal === "site_blocked") &&
  source.missing.every((check) => check === "trial") &&
  trialOutcome(source) !== "running";

/** R11 : il ne manque rien, et le site n'est ni actif ni écarté. */
export const canActivate = (source: Controlled): boolean =>
  source.step !== "discarded" &&
  source.step !== "active" &&
  source.refusals.length === 0 &&
  source.missing.length === 0;
