import type { ReactNode } from "react";

import { FilePlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { ApplyAction } from "@/modules/candidate/applications/infra/ui/components/ApplyAction";

import type { TailorLanguage } from "../../../models/TailoredCv";
import { ScoreNotice } from "../score/components/ScoreNotice";
import { ComparisonHero } from "./components/ComparisonHero";
import { DemandCards } from "./components/DemandCards";
import { GenerateButton, TailorAction } from "./components/TailorAction";
import { TailorSettings } from "./components/TailorSettings";
import { useTailorOffer } from "./useTailorOffer";

export interface TailorOfferViewProps {
  offerId: string;
  offerLanguage: TailorLanguage;
  employer: string;
  /** La fiche de l'offre et ce qui l'accompagne. */
  children?: ReactNode;
}

/**
 * UC-068, UC-060, UC-094 : le score, ce que le CV prouve, puis
 * « Répondre » ou « Adapter mon CV » en bas d'écran, avec le coût. Une fois le
 * CV prêt, l'action principale devient « Postuler » (UC-090) et un autre CV se
 * demande dans la carte.
 */
export function TailorOfferView({
  offerId,
  offerLanguage,
  employer,
  children,
}: TailorOfferViewProps) {
  const tailor = useTailorOffer(offerId, offerLanguage);
  const { comparison } = tailor;

  return (
    <>
      <ComparisonHero comparison={comparison} employer={employer} />
      {comparison.state === "comparing" && <Comparing />}
      {comparison.state === "ready" && <DemandCards tailor={tailor} />}
      {comparison.state === "noGlobalCv" && (
        <NoGlobalCv href={tailor.globalCvHref} />
      )}
      {comparison.state === "unavailable" && (
        <>
          {comparison.limitMessage && (
            <p role="status" className="surface p-3 text-sm md:p-4">
              {comparison.limitMessage}
            </p>
          )}
          <ScoreNotice
            phase="unavailable"
            value={null}
            subject="offer"
            retry={comparison.retry}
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

/** Quelques secondes : la mascotte, et la fiche de l'offre se lit déjà en dessous. */
function Comparing() {
  const { formatMessage } = useI18n();
  return (
    <PageLoader
      mood="read"
      label={formatMessage({ id: "score.comparing" })}
      hint={formatMessage({ id: "score.comparingHint" })}
    />
  );
}

function NoGlobalCv({ href }: { href: string }) {
  const { formatMessage } = useI18n();
  return (
    <section className="surface flex flex-col gap-3 p-3 text-sm md:p-4">
      <p>{formatMessage({ id: "score.noGlobalCv" })}</p>
      <Link to={href} className={buttonVariants({ variant: "outline" })}>
        <FilePlusIcon aria-hidden="true" />
        {formatMessage({ id: "score.createGlobalCv" })}
      </Link>
    </section>
  );
}
