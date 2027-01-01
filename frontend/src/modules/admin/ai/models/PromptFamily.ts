import type { AiUsage } from "./AiUsage";

export const PROMPTS = [
  "cv-assistant",
  "job-offer-reader",
  "posting-reader",
  "photo-retouch",
] as const;

export interface PromptVersion extends AiUsage {
  /** Ex. `cv-assistant/v8`. */
  name: string;
}

/** Une famille de consignes et ses versions livrées (UC-084). Aucun texte n'en sort. */
export interface PromptFamily {
  prompt: string;
  activeVersion: string;
  version: number;
  /** De la plus récente à la plus ancienne. */
  versions: PromptVersion[];
}

export const isPrompt = (value: string): value is (typeof PROMPTS)[number] =>
  (PROMPTS as readonly string[]).includes(value);

/** `cv-assistant/v8` : la famille et son numéro ; `null` si le nom n'a pas cette forme. */
export function parsePromptVersion(
  name: string,
): { prompt: string; number: string } | null {
  const match = /^(.+)\/v(\d+)$/.exec(name);
  return match?.[1] && match[2] ? { prompt: match[1], number: match[2] } : null;
}
