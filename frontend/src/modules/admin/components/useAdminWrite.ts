import { useState } from "react";

import type { ErrorState } from "@/shared/errors/getErrorState";

/**
 * Suit une écriture admin : en cours, refus, sans double envoi. `run` rend vrai
 * si l'écriture a réussi.
 */
export function useAdminWrite() {
  const [isSubmitting, setSubmitting] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const run = async (write: () => Promise<unknown>): Promise<boolean> => {
    if (isSubmitting) return false;
    setSubmitting(true);
    setError(null);
    try {
      await write();
      return true;
    } catch (failure: unknown) {
      // `unwrap()` rejette avec l'`ErrorState` du thunk.
      setError(failure as ErrorState);
      return false;
    } finally {
      setSubmitting(false);
    }
  };

  return { isSubmitting, error, run, clearError: () => setError(null) };
}
