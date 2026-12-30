import { PageLoader } from "@/components/feedback/Loaders";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { ApplyFlowView } from "./ApplyFlowView";
import { ApplyScreen } from "./components/ApplyScreen";
import { CvChoiceView } from "./components/CvChoiceView";
import { useApplyPage } from "./useApplyPage";

/** UC-114 : quel CV envoyer, puis quatre étapes, une chose à faire par écran. */
export function ApplyPageView() {
  const { formatMessage } = useI18n();
  const page = useApplyPage();

  if (page.isError)
    return (
      <ApplyScreen header={page.header}>
        <QueryError
          error={page.error}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      </ApplyScreen>
    );
  if (page.isLoading)
    return (
      <ApplyScreen header={page.header}>
        <PageLoader label={formatMessage({ id: "loading.message" })} />
      </ApplyScreen>
    );
  if (page.isChoosing || !page.draft)
    return page.offerLanguage ? (
      <CvChoiceView
        header={page.header}
        offerId={page.offerId}
        offerLanguage={page.offerLanguage}
      />
    ) : (
      <ApplyScreen header={page.header}>{null}</ApplyScreen>
    );

  return (
    <ApplyFlowView
      key={`${page.offerId}:${page.tailoredCvId}`}
      header={page.header}
      offerId={page.offerId}
      tailoredCvId={page.tailoredCvId}
      draft={page.draft}
      dialCode={page.dialCode}
    />
  );
}
