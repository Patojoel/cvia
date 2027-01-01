import { useState } from "react";

import type { ErrorState } from "@/shared/errors/getErrorState";

import type { SourceControl } from "../../../../models/SourceControl";

/**
 * La saisie d'un formulaire et la version du site qu'elle modifie. Quelqu'un
 * d'autre a changé le site : la saisie repart des valeurs à jour, et le refus
 * reste affiché.
 */
export function useSourceDraft<Draft extends object>(
  source: SourceControl,
  error: ErrorState | null,
  toDraft: (source: SourceControl) => Draft,
) {
  const [{ version, draft }, setState] = useState(() => ({
    version: source.version,
    draft: toDraft(source),
  }));
  if (error?.code === "CONCURRENCY_CONFLICT" && source.version !== version)
    setState({ version: source.version, draft: toDraft(source) });

  return {
    version,
    draft,
    edit: (change: Partial<Draft>) =>
      setState((current) => ({
        ...current,
        draft: { ...current.draft, ...change },
      })),
  };
}
