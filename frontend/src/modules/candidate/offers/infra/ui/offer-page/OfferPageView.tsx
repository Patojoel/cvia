import { CameraIcon, LinkIcon, TextIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar, AppShellHeaderTitle } from "@/components/app-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { ApplyCard } from "@/modules/candidate/applications/infra/ui/components/ApplyCard";
import { TailorOfferView } from "@/modules/candidate/cvs/infra/ui/tailor-offer/TailorOfferView";

import { OfferMatchView } from "./components/OfferMatchView";
import { OfferSheetView } from "./components/OfferSheetView";
import { PasteBlockedOfferView } from "./components/PasteBlockedOfferView";
import { useOfferPage } from "./useOfferPage";

const WAY_ICONS = {
  link: LinkIcon,
  capture: CameraIcon,
  text: TextIcon,
} as const;

/** E10 : la lecture de l'offre, puis ce qu'elle demande face au CV (UC-068) et sa fiche à vérifier. */
export function OfferPageView() {
  const { formatMessage } = useI18n();
  const page = useOfferPage();

  if (page.isLoading)
    return (
      <section className="flex flex-1 flex-col gap-4">
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-48 w-full rounded-xl" />
      </section>
    );

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (page.isReading)
    return (
      <section className="flex flex-1 flex-col items-center gap-4 py-6 text-center">
        <TailorCvIllustration />
        <Spinner className="size-8" />
        <h2 className="text-xl" aria-live="polite">
          {formatMessage({ id: "offers.reading.title" })}
        </h2>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "offers.reading.body" })}
        </p>
      </section>
    );

  if (page.canPaste) return <PasteBlockedOfferView />;

  if (page.failure !== null)
    return (
      <section className="flex flex-1 flex-col gap-4 py-6">
        <h2 className="text-center text-xl">
          {formatMessage({ id: "offers.failed.title" })}
        </h2>
        <Alert variant="destructive">
          <AlertDescription>{page.failure}</AlertDescription>
        </Alert>
        <AppShellActionBar>
          <div className="flex w-full flex-col gap-2 md:flex-row md:justify-end">
            {page.otherWays.map(({ source, href }) => {
              const Icon = WAY_ICONS[source];
              return (
                <Link
                  key={source}
                  to={href}
                  className={buttonVariants({
                    size: "lg",
                    variant: source === "text" ? "default" : "outline",
                  })}
                >
                  <Icon aria-hidden="true" />
                  {formatMessage({ id: `offers.failed.${source}` })}
                </Link>
              );
            })}
          </div>
        </AppShellActionBar>
      </section>
    );

  if (!page.offer || !page.sheet) return null;

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {page.sheet.title || formatMessage({ id: "offers.untitled" })}
      </AppShellHeaderTitle>
      <TailorOfferView
        offerId={page.offer.id}
        offerLanguage={page.sheet.language}
        employer={page.employer}
        fallback={<OfferMatchView offerId={page.offer.id} />}
      >
        <OfferSheetView
          offer={page.offer}
          sheet={page.sheet}
          deadlinePassed={page.deadlinePassed}
        />
        {page.showApplyCard && <ApplyCard offerId={page.offer.id} />}
      </TailorOfferView>
    </section>
  );
}
