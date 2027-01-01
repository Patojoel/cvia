import type { SourceHealth, SourceStep } from "./JobCatalog";
import type { SourceTrial } from "./SourceTrial";

/** UC-119 R6 : comment la liste d'offres d'un site se lit. */
export const READING_MODES = [
  "html",
  "api",
  "sitemap",
  "rss",
  "browser",
  "manual",
] as const;
export type ReadingMode = (typeof READING_MODES)[number];

export const ROBOTS_VERDICTS = ["allowed", "forbidden", "unreachable"] as const;
export type RobotsVerdict = (typeof ROBOTS_VERDICTS)[number];

/** R7 à R9 : ce que disent les conditions d'utilisation, lues par une personne. */
export const TERMS_VERDICTS = [
  "silent",
  "allowed",
  "forbidden",
  "link_required",
] as const;
export type TermsVerdict = (typeof TERMS_VERDICTS)[number];

export const MISSING_CHECKS = [
  "listUrl",
  "mode",
  "robots",
  "terms",
  "trial",
] as const;
export type MissingCheck = (typeof MISSING_CHECKS)[number];

export const READING_REFUSALS = [
  "robots_forbidden",
  "terms_forbidden",
  "terms_link_required",
  "site_blocked",
] as const;
export type ReadingRefusal = (typeof READING_REFUSALS)[number];

export interface SourceAccess {
  listUrl: string | null;
  mode: ReadingMode | null;
  platform: string | null;
  linkFilter: string | null;
  requestBody: string | null;
}

export interface SourceRobots {
  verdict: RobotsVerdict;
  delaySeconds: number | null;
  checkedAt: string;
}

export interface SourceTerms {
  verdict: TermsVerdict;
  note: string;
  reviewerName: string;
  reviewedOn: string;
}

/** Un site et tout son contrôle. Ses textes viennent d'un fichier : du texte, rien d'autre. */
export interface SourceControl extends SourceHealth {
  id: string;
  /** À renvoyer avec un changement : deux personnes ne s'écrasent pas. */
  version: number;
  countryCode: string;
  name: string;
  category: string;
  siteUrl: string;
  access: SourceAccess;
  /** Augmente quand l'adresse ou le mode change. */
  revision: number;
  step: SourceStep;
  stepSince: string;
  reason: string | null;
  robots: SourceRobots | null;
  terms: SourceTerms | null;
  missing: MissingCheck[];
  refusals: ReadingRefusal[];
  lastTrial: SourceTrial | null;
}

/** Les champs du formulaire : jamais `null`, « vide » veut dire « pas réglé ». */
export type AccessDraft = {
  [Field in keyof SourceAccess]: Field extends "mode"
    ? ReadingMode | ""
    : string;
};

export const ACCESS_MAX: Record<Exclude<keyof SourceAccess, "mode">, number> = {
  listUrl: 2048,
  platform: 50,
  linkFilter: 500,
  requestBody: 4000,
};
export const NOTE_MAX = 1000;
export const REVIEWER_MAX = 100;
export const REASON_MAX = 500;

export const toAccessDraft = (access: SourceAccess): AccessDraft => ({
  listUrl: access.listUrl ?? "",
  mode: access.mode ?? "",
  platform: access.platform ?? "",
  linkFilter: access.linkFilter ?? "",
  requestBody: access.requestBody ?? "",
});

export const readAccessDraft = (draft: AccessDraft): SourceAccess => ({
  listUrl: draft.listUrl.trim() || null,
  mode: draft.mode || null,
  platform: draft.platform.trim() || null,
  linkFilter: draft.linkFilter.trim() || null,
  requestBody: draft.requestBody.trim() || null,
});

/** Une autre adresse : la réponse de robots.txt ne vaut plus rien. */
export const losesRobots = (
  source: Pick<SourceControl, "access" | "robots">,
  draft: AccessDraft,
): boolean =>
  source.robots !== null &&
  readAccessDraft(draft).listUrl !== source.access.listUrl;

/** R11 : un site actif n'est plus lu dès que change ce que le service y lit. */
export const stopsReading = (
  source: Pick<SourceControl, "access" | "step">,
  draft: AccessDraft,
): boolean => {
  const wanted = readAccessDraft(draft);
  return (
    source.step === "active" &&
    (["listUrl", "mode", "platform", "requestBody"] as const).some(
      (field) => wanted[field] !== source.access[field],
    )
  );
};

/** Le navigateur et la lecture à la main ne sont pas proposés à l'activation (R6). */
export const isReadableMode = (mode: ReadingMode | null): boolean =>
  mode !== null && mode !== "browser" && mode !== "manual";

/** R7 et R8 : une réponse interdit la lecture, et le site n'est pas encore écarté. */
export const isReadingRefused = (
  source: Pick<SourceControl, "step" | "refusals"> | undefined,
): boolean =>
  !!source && source.step !== "discarded" && source.refusals.length > 0;

/** On n'ouvre dans le navigateur qu'une page web, quoi que dise le fichier importé. */
export function openableSite(url: string | null): string | null {
  if (!url) return null;
  try {
    return /^https?:$/.test(new URL(url).protocol) ? url : null;
  } catch {
    return null;
  }
}

/** Le jour d'aujourd'hui sur l'appareil, comme un champ de date l'écrit. */
export const localDay = (now: Date): string =>
  [
    now.getFullYear(),
    String(now.getMonth() + 1).padStart(2, "0"),
    String(now.getDate()).padStart(2, "0"),
  ].join("-");

export type TermsDraft = {
  verdict: TermsVerdict | null;
  note: string;
  reviewerName: string;
  reviewedOn: string;
};

const FORBIDS_READING: readonly (TermsVerdict | null)[] = [
  "forbidden",
  "link_required",
];

/** Revenir sur des conditions qui interdisaient la lecture demande d'écrire pourquoi. */
export const needsTermsNote = (
  previous: TermsVerdict | null,
  draft: Pick<TermsDraft, "verdict" | "note">,
): boolean =>
  FORBIDS_READING.includes(previous) &&
  draft.verdict !== null &&
  !FORBIDS_READING.includes(draft.verdict) &&
  !draft.note.trim();

/** R6 : qui a lu, quand et ce que ça dit ; il en manque un, rien ne part. */
export const readTermsDraft = (
  draft: TermsDraft,
  today: string,
): SourceTerms | null =>
  draft.verdict &&
  draft.reviewerName.trim() &&
  draft.reviewedOn &&
  draft.reviewedOn <= today
    ? {
        verdict: draft.verdict,
        note: draft.note.trim(),
        reviewerName: draft.reviewerName.trim(),
        reviewedOn: draft.reviewedOn,
      }
    : null;
