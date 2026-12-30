import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../components/useAdminWrite";
import type { PromptFamily } from "../../../models/PromptFamily";
import { activatePromptVersionAsync } from "../../../usecases/activate-prompt-version/ActivatePromptVersionAsync";
import { useListPromptsQuery } from "../../api/aiApi";
import { useUsageText } from "../useUsageText";

/** UC-084 : voir les versions livrées et choisir celle qui sert. */
export function usePromptsPage() {
  const dispatch = useAppDispatch();
  const query = useListPromptsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const families = query.isError ? undefined : query.data;
  const [target, setTarget] = useState<{
    prompt: string;
    version: string;
  } | null>(null);
  const write = useAdminWrite();

  const activate = async (family: PromptFamily, version: string) => {
    if (write.isSubmitting) return;
    setTarget({ prompt: family.prompt, version });
    await write.run(() =>
      dispatch(
        activatePromptVersionAsync({
          prompt: family.prompt,
          activeVersion: version,
          version: family.version,
        }),
      ).unwrap(),
    );
  };

  return {
    families: families ?? [],
    text: useUsageText(),
    activate: (family: PromptFamily, version: string) =>
      void activate(family, version),
    /** La version en cours d'activation. */
    pendingVersion: write.isSubmitting ? target?.version : undefined,
    /** Le refus s'affiche sous la famille concernée. */
    errorOf: (family: PromptFamily) =>
      target?.prompt === family.prompt ? write.error : null,
    /** La même version, sur la famille telle qu'elle est lue maintenant. */
    retryOf: (family: PromptFamily) =>
      target?.prompt === family.prompt && !query.isFetching
        ? () => void activate(family, target.version)
        : undefined,
    // La version lue doit être à jour avant un autre choix (RC5).
    isLocked: write.isSubmitting || query.isFetching,
    isLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    isEmpty: families?.length === 0,
    retry: () => void query.refetch(),
  };
}

export type PromptsPageBehavior = ReturnType<typeof usePromptsPage>;
