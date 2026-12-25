import { PageLoader } from "@/components/feedback/Loaders";
import { AppShellHeaderTitle } from "@/components/app-shell";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { MessageComposerView } from "../message-composer/MessageComposerView";
import { useFollowUpPage } from "./useFollowUpPage";

/** UC-092 : relancer l'employeur. */
export function FollowUpPageView() {
  const { formatMessage } = useI18n();
  const page = useFollowUpPage();

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (page.isLoading || !page.draft)
    return <PageLoader label={formatMessage({ id: "loading.message" })} />;

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>{page.title}</AppShellHeaderTitle>
      <MessageComposerView
        title={formatMessage({ id: "applications.compose.followUpTitle" })}
        draft={page.draft}
        dialCode={page.dialCode}
        tailoredCvId={page.tailoredCvId}
        onSend={page.send}
      />
    </section>
  );
}
