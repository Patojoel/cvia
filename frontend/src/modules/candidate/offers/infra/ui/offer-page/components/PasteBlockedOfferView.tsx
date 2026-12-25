import { CameraIcon, ClipboardPasteIcon, ExternalLinkIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { OfferTextIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { usePasteBlockedOffer } from "./usePasteBlockedOffer";

/** UC-052 R4 : le site bloque la lecture du lien ; le candidat ouvre l'offre, la copie et la colle en un appui. */
export function PasteBlockedOfferView() {
  const { formatMessage } = useI18n();
  const blocked = usePasteBlockedOffer();

  return (
    <section className="flex flex-1 flex-col gap-5 py-6">
      <div className="flex flex-col items-center gap-2 text-center">
        <OfferTextIllustration />
        <h2 className="text-xl">
          {formatMessage({ id: "offers.blocked.title" })}
        </h2>
        <p className="max-w-sm text-sm text-muted-foreground">
          {formatMessage({ id: "offers.blocked.body" })}
        </p>
      </div>

      <ol className="mx-auto flex max-w-sm list-decimal flex-col gap-2 pl-5 text-sm">
        <li>{formatMessage({ id: "offers.blocked.stepOpen" })}</li>
        <li>{formatMessage({ id: "offers.blocked.stepCopy" })}</li>
        <li>{formatMessage({ id: "offers.blocked.stepPaste" })}</li>
      </ol>

      {blocked.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{blocked.errorMessage}</AlertDescription>
        </Alert>
      )}

      <Link
        to={blocked.captureHref}
        className={buttonVariants({ size: "lg", variant: "ghost" })}
      >
        <CameraIcon aria-hidden="true" />
        {formatMessage({ id: "offers.failed.capture" })}
      </Link>

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-2 md:flex-row md:justify-end">
          {blocked.link && (
            <a
              href={blocked.link}
              target="_blank"
              rel="noopener noreferrer"
              className={buttonVariants({ size: "lg", variant: "outline" })}
            >
              <ExternalLinkIcon aria-hidden="true" />
              {formatMessage({ id: "offers.blocked.open" })}
            </a>
          )}
          <Button
            pendingLabel={
              blocked.pending && formatMessage({ id: "loading.paste" })
            }
            size="lg"
            disabled={blocked.pending}
            onClick={blocked.paste}
          >
            <ClipboardPasteIcon aria-hidden="true" />
            {formatMessage({ id: "offers.blocked.paste" })}
          </Button>
        </div>
      </AppShellActionBar>
    </section>
  );
}
