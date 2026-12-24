import type { ReactNode } from "react";

import { AppShellActionBar } from "@/components/app-shell";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { ApplyAction } from "@/modules/candidate/applications/infra/ui/components/ApplyAction";

import type { TailorLanguage } from "../../../models/TailoredCv";
import { ComparisonHero } from "./components/ComparisonHero";
import { DemandCards } from "./components/DemandCards";
import { GenerateButton, TailorAction } from "./components/TailorAction";
import { TailorSettings } from "./components/TailorSettings";
import { useTailorOffer } from "./useTailorOffer";

export interface TailorOfferViewProps {
  offerId: string;
  offerLanguage: TailorLanguage;
  employer: string;
  /** Le score par mots (UC-054), quand la comparaison n'est pas possible. */
  fallback: ReactNode;
  /** La fiche de l'offre et ce qui l'accompagne. */
  children?: ReactNode;
}

/**
 * UC-068, UC-060 : ce que l'offre demande et ce que le CV dit déjà, puis
 * « Répondre » ou « Adapter mon CV » en bas d'écran, avec le coût. Une fois le
 * CV prêt, l'action principale devient « Postuler » (UC-090) et un autre CV se
 * demande dans la carte.
 */
export function TailorOfferView({
  offerId,
  offerLanguage,
  employer,
  fallback,
  children,
}: TailorOfferViewProps) {
  const tailor = useTailorOffer(offerId, offerLanguage);
  const { comparison } = tailor;

  return (
    <>
      <ComparisonHero comparison={comparison} employer={employer} />
      {comparison.state === "comparing" && (
        <Skeleton className="h-36 w-full rounded-[1.125rem]" />
      )}
      {comparison.state === "ready" && <DemandCards tailor={tailor} />}
      {comparison.state === "noGlobalCv" && fallback}
      {comparison.state === "unavailable" && (
        <>
          {fallback}
          <Unavailable
            onRetry={comparison.retry}
            isRetrying={comparison.isRetrying}
          />
        </>
      )}

      <TailorSettings tailor={tailor}>
        {tailor.alreadyTailored && <GenerateButton tailor={tailor} secondary />}
      </TailorSettings>
      {children}

      <AppShellActionBar>
        {tailor.alreadyTailored ? (
          <ApplyAction offerId={offerId} />
        ) : (
          <TailorAction tailor={tailor} />
        )}
      </AppShellActionBar>
    </>
  );
}

function Unavailable({
  onRetry,
  isRetrying,
}: {
  onRetry: () => void;
  isRetrying: boolean;
}) {
  const { formatMessage } = useI18n();
  return (
    <section className="surface flex flex-col items-start gap-2 p-3.5 text-sm md:p-4">
      <p>{formatMessage({ id: "tailoring.failed.text" })}</p>
      <Button variant="secondary" onClick={onRetry} disabled={isRetrying}>
        {formatMessage({ id: "tailoring.failed.retry" })}
      </Button>
    </section>
  );
}
