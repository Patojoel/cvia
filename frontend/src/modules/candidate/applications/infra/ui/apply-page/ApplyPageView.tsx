import { AppShellHeaderTitle, AppShellHero } from "@/components/app-shell";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { MessageComposerView } from "../message-composer/MessageComposerView";
import { CvChoiceView } from "./components/CvChoiceView";
import { useApplyPage } from "./useApplyPage";

/** UC-090 : quel CV envoyer, puis le message à relire et à envoyer. */
export function ApplyPageView() {
  const { formatMessage } = useI18n();
  const page = useApplyPage();

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (page.isLoading)
    return (
      <section className="flex flex-1 flex-col gap-3">
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-96 rounded-2xl" />
      </section>
    );

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>{page.offerTitle}</AppShellHeaderTitle>
      {page.isChoosing || !page.draft ? (
        page.offerLanguage && (
          <CvChoiceView
            offerId={page.offerId}
            offerLanguage={page.offerLanguage}
          />
        )
      ) : (
        <>
          {page.employer && (
            <AppShellHero>
              <p className="text-center text-sm md:text-left md:text-muted-foreground">
                {page.employer}
              </p>
            </AppShellHero>
          )}
          <MessageComposerView
            title={formatMessage({ id: "applications.compose.title" })}
            sendLabel={formatMessage({ id: "applications.compose.send" })}
            draft={page.draft}
            dialCode={page.dialCode}
            tailoredCvId={page.tailoredCvId}
            onSend={page.send}
          />
        </>
      )}
    </section>
  );
}
