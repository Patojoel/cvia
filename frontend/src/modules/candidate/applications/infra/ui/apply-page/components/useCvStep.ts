import { skipToken } from "@reduxjs/toolkit/query";

import { useGetMyGlobalCvQuery } from "../../../../../cvs/infra/api/cvsApi";
import { useGetMyTailoredCvQuery } from "../../../../../cvs/infra/api/tailoredCvsApi";
import { useGetMyCvLayoutQuery } from "../../../../../documents/infra/api/documentsApi";
import { useCvPaperSettings } from "../../../../../documents/infra/ui/components/useCvPaperSettings";
import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { cvStepState } from "../../../../models/applyFlow";
import { withApplyResume } from "../../../../models/applyResume";
import type { ApplyFlowBehavior } from "../useApplyFlow";

/** UC-114 R2 : relire le CV qui part, en entier. */
export function useCvStep(flow: ApplyFlowBehavior) {
  // 2. Lectures
  const tailored = useGetMyTailoredCvQuery(flow.tailoredCvId ?? skipToken);
  const global = useGetMyGlobalCvQuery(undefined, {
    skip: flow.tailoredCvId !== null,
  });
  const paper = useCvPaperSettings();
  const layout = useGetMyCvLayoutQuery();
  const query = flow.tailoredCvId === null ? global : tailored;

  // 4. Valeurs dérivées
  const document = query.data?.document ?? null;

  const state = cvStepState({
    hasDocument: !!document,
    hasDocumentFailed: query.isError,
    hasLayout: !!paper.options,
    hasLayoutFailed: layout.isError,
  });
  const failed = !document && query.isError ? query : layout;

  // 7. Contrat rendu à la vue
  return {
    ...state,
    isTailored: flow.tailoredCvId !== null,
    error: failed.error,
    isRetrying: failed.isFetching,
    retry: () => {
      if (query.isError) void query.refetch();
      if (layout.isError) void layout.refetch();
    },
    paper:
      document && paper.options
        ? {
            document,
            options: { ...paper.options, language: flow.draft.cvLanguage },
            style: paper.style,
            photoVersion: paper.photoVersion,
          }
        : null,
    correctHref: withApplyResume(
      flow.tailoredCvId === null
        ? candidatePaths.cvEdit
        : candidatePaths.tailoredCvEdit(flow.tailoredCvId),
      {
        offerId: flow.offerId,
        tailoredCvId: flow.tailoredCvId,
        step: "cv",
      },
    ),
    /** Un CV corrigé se télécharge de nouveau. */
    leave: () => flow.change({ downloadedWithLetter: null }),
    confirm: () => flow.confirm(),
  };
}

export type CvStepBehavior = ReturnType<typeof useCvStep>;
