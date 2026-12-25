import { IntlProvider } from "react-intl";

import { PageLoader } from "@/components/feedback/Loaders";
import { NotFoundIllustration } from "@/components/illustrations";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { PublicPage } from "../../../models/PublicPage";
import { PublicCv } from "./components/PublicCv";
import { PublicPortfolio } from "./components/PublicPortfolio";
import { usePublicPage } from "./usePublicPage";

/** UC-100 : la page d'un recruteur. Sans compte, sans menu, dans la langue du CV. */
export function PublicPageView() {
  const { formatMessage } = useI18n();
  const view = usePublicPage();

  if (view.isLoading)
    return (
      <main className="flex min-h-dvh flex-col p-3">
        <PageLoader label={formatMessage({ id: "loading.publicPage" })} />
      </main>
    );

  if (view.isGone)
    return (
      <main className="flex min-h-dvh flex-col items-center justify-center gap-3 p-3 text-center">
        <NotFoundIllustration />
        <h1 className="text-xl font-semibold">
          {formatMessage({ id: "publicPage.gone.title" })}
        </h1>
      </main>
    );

  if (view.isError || !view.page)
    return (
      <main className="mx-auto flex min-h-dvh max-w-lg flex-col justify-center p-3">
        <QueryError
          error={view.error}
          onRetry={view.retry}
          isRetrying={view.isRetrying}
        />
      </main>
    );

  const content = <Content page={view.page} />;
  return view.texts ? (
    <IntlProvider
      locale={view.texts.locale}
      messages={view.texts.messages}
      onError={() => undefined}
    >
      {content}
    </IntlProvider>
  ) : (
    content
  );
}

function Content({ page }: { page: PublicPage }) {
  return (
    <main
      lang={page.language}
      className="mx-auto flex min-h-dvh max-w-2xl flex-col gap-3 p-3 md:gap-4 md:p-4"
    >
      {page.kind === "cv" ? (
        <PublicCv page={page} />
      ) : (
        <PublicPortfolio page={page} />
      )}
    </main>
  );
}
