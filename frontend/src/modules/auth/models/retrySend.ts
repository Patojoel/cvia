import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

/**
 * Envoi ou vérification d'un code, lien par e-mail : on repropose après une
 * panne, jamais tant qu'une attente est imposée (« trop de demandes »).
 */
export const canRetryNow = (
  error: Pick<ErrorState, "kind"> | null | undefined,
): boolean => error?.kind !== "rateLimited" && canRetry(error);
