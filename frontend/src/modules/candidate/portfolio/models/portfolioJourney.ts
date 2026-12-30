import type { Portfolio } from "./Portfolio";

/**
 * UC-116 R1 : le parcours guidé tant que le compte n'a aucune réalisation et n'a
 * jamais mis son portfolio en ligne ; ensuite, la page « Mon portfolio ».
 */
export const portfolioEntry = (
  portfolio: Pick<Portfolio, "projects" | "site">,
): "guided" | "page" =>
  portfolio.projects.length === 0 && portfolio.site === null
    ? "guided"
    : "page";

/** UC-116 R2 : les trois étapes. */
export const JOURNEY_STEPS = ["style", "projects", "site"] as const;
export type JourneyStep = (typeof JOURNEY_STEPS)[number];

export const readStep = (value: string | null): JourneyStep | null =>
  JOURNEY_STEPS.find((step) => step === value) ?? null;

/** `null` : la première étape n'a pas de « Retour ». */
export const previousStep = (step: JourneyStep): JourneyStep | null =>
  JOURNEY_STEPS[JOURNEY_STEPS.indexOf(step) - 1] ?? null;
