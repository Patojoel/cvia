/** Étapes de la connexion : présentation, numéro, code. */
export type AuthStep = "welcome" | "phone" | "otp";

const STEPS: readonly AuthStep[] = ["welcome", "phone", "otp"];

/** La présentation ne se montre qu'une fois, et jamais au retour d'un refus Google. */
export const firstAuthStep = (
  hasRedirectError: boolean,
  welcomeDone: boolean,
): AuthStep => (hasRedirectError || welcomeDone ? "phone" : "welcome");

/** Étape lue dans l'URL (`?step=`) ; une valeur inconnue ramène au premier écran. */
export const authStepOf = (raw: string | null, first: AuthStep): AuthStep =>
  STEPS.includes(raw as AuthStep) ? (raw as AuthStep) : first;

/** Étape précédente, ou rien sur le premier écran. */
export const previousAuthStep = (
  step: AuthStep,
  first: AuthStep,
): AuthStep | undefined => {
  if (step === "otp") return "phone";
  if (step === "phone" && first === "welcome") return "welcome";
  return undefined;
};
