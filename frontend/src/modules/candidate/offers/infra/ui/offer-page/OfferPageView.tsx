import { CameraIcon, LinkIcon, TextIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { TailorOfferView } from "@/modules/candidate/cvs/infra/ui/tailor-offer/TailorOfferView";

import { OfferMatchView } from "./components/OfferMatchView";
import { OfferSheetView } from "./components/OfferSheetView";
import { useOfferPage } from "./useOfferPage";

const WAY_ICONS = {
  link: LinkIcon,
  capture: CameraIcon,
  text: TextIcon,
} as const;

/** E10 : la lecture de l'offre, puis sa fiche à vérifier et le score de correspondance (gratuits). */
export function OfferPageView() {
  const { formatMessage } = useI18n();
  const page = useOfferPage();

  if (page.isLoading)
    return (
      <section className="flex flex-col gap-4">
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
      <section className="flex flex-col items-center gap-4 py-6 text-center">
        <TailorCvIllustration />
        <Spinner className="size-8" />
        <h1 className="text-xl" aria-live="polite">
          {formatMessage({ id: "offers.reading.title" })}
        </h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "offers.reading.body" })}
        </p>
      </section>
    );

  if (page.failure !== null)
    return (
      <section className="flex flex-col gap-4 py-6">
        <h1 className="text-center text-xl">
          {formatMessage({ id: "offers.failed.title" })}
        </h1>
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
    <section className="flex flex-col gap-4">
      <h1 className="text-xl">
        {page.title || formatMessage({ id: "offers.untitled" })}
      </h1>
      <OfferMatchView offerId={page.offer.id} />
      <OfferSheetView
        offer={page.offer}
        sheet={page.sheet}
        deadlinePassed={page.deadlinePassed}
      />

      <TailorOfferView
        offerId={page.offer.id}
        offerLanguage={page.sheet.language}
      />
    </section>
  );
}
