import type { ErrorKind, ErrorState } from "./getErrorState";

const PASSING: ReadonlySet<ErrorKind> = new Set([
  "network",
  "server",
  "unknown",
  "rateLimited",
]);

/**
 * La même demande peut réussir plus tard : réseau, panne, trop de demandes. Un
 * refus (solde, valeur, droit, copie périmée) demande d'abord autre chose.
 */
export const canRetry = (
  error: Pick<ErrorState, "kind"> | null | undefined,
): boolean => !!error && PASSING.has(error.kind);
