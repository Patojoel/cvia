import { CoinsIcon, FilePenLineIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { TailorOfferBehavior } from "../useTailorOffer";

const WIDE = "w-full md:w-auto md:px-8";

/**
 * L'action suivante : créer son CV, répondre aux questions, adapter avec le
 * coût, ou recharger. Répondre passe avant adapter : c'est ce qui change le CV.
 */
export function TailorAction({ tailor }: { tailor: TailorOfferBehavior }) {
  const { formatMessage } = useI18n();
  const { pending, isFar } = tailor.comparison;

  if (tailor.hasNoGlobalCv)
    return (
      <Frame>
        <Link
          to={tailor.guidedHref}
          className={buttonVariants({ size: "lg", className: WIDE })}
        >
          <FilePenLineIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.tailor.guidedCta" })}
        </Link>
      </Frame>
    );

  if (pending.length === 0)
    return (
      <Frame>
        <GenerateButton tailor={tailor} />
        <Balance tailor={tailor} />
        {tailor.comparison.state === "unavailable" && (
          <Link
            to={tailor.applyGlobalHref}
            className={buttonVariants({
              variant: "ghost",
              className: "w-full text-primary md:w-auto",
            })}
          >
            {formatMessage({ id: "score.applyGlobal" })}
          </Link>
        )}
      </Frame>
    );

  return (
    <Frame>
      <Link
        to={tailor.questionsHref}
        className={buttonVariants({
          size: "lg",
          className: `${WIDE} md:order-2`,
        })}
      >
        {formatMessage({
          id: "tailoring.cta.answer",
          values: { count: pending.length },
        })}
      </Link>
      {isFar ? (
        <Link
          to={tailor.otherOfferHref}
          className={buttonVariants({
            variant: "ghost",
            className: "w-full text-primary md:w-auto",
          })}
        >
          {formatMessage({ id: "tailoring.far.other" })}
        </Link>
      ) : tailor.canAfford ? (
        <Button
          variant="ghost"
          className="w-full text-primary md:w-auto"
          pendingLabel={
            tailor.sending && formatMessage({ id: "loading.adapt" })
          }
          onClick={tailor.generate}
        >
          {formatMessage({
            id: "tailoring.cta.without",
            values: { cost: tailor.cost },
          })}
        </Button>
      ) : (
        <Balance tailor={tailor} />
      )}
    </Frame>
  );
}

function Frame({ children }: { children: ReactNode }) {
  return (
    <div className="flex w-full flex-col items-center gap-1 md:flex-row md:justify-end md:gap-3">
      {children}
    </div>
  );
}

/** « Adapter mon CV » avec son coût, ou la recharge si le solde ne suffit pas. */
export function GenerateButton({
  tailor,
  secondary = false,
}: {
  tailor: TailorOfferBehavior;
  /** Un CV existe déjà pour l'offre : l'action principale est ailleurs. */
  secondary?: boolean;
}) {
  const { formatMessage } = useI18n();
  const variant = secondary ? "outline" : "default";

  if (!tailor.canAfford && tailor.balance !== null)
    return (
      <Link
        to={tailor.creditsHref}
        className={buttonVariants({
          size: "lg",
          variant,
          className: `${WIDE} md:order-2`,
        })}
        aria-describedby={secondary ? undefined : "tailor-balance"}
      >
        <CoinsIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailor.topUp" })}
      </Link>
    );

  return (
    <Button
      size="lg"
      variant={variant}
      className={`${WIDE} md:order-2`}
      disabled={!tailor.canAfford}
      pendingLabel={
        tailor.isComparing
          ? formatMessage({ id: "tailoring.comparing.cta" })
          : tailor.sending && formatMessage({ id: "loading.adapt" })
      }
      onClick={tailor.generate}
      aria-describedby={secondary ? undefined : "tailor-balance"}
    >
      <FilePenLineIcon aria-hidden="true" />
      {formatMessage({
        id: secondary
          ? "tailoring.cta.again"
          : tailor.withLetter
            ? "tailoring.cta.tailorWithLetter"
            : "tailoring.cta.tailor",
      })}
      <Pill tone="highlight">
        {formatMessage({ id: "cvs.cost", values: { count: tailor.cost } })}
      </Pill>
    </Button>
  );
}

function Balance({ tailor }: { tailor: TailorOfferBehavior }) {
  const { formatMessage } = useI18n();
  return tailor.balance === null ? null : (
    <p
      id="tailor-balance"
      className="text-center text-xs text-muted-foreground"
    >
      {formatMessage({
        id: tailor.canAfford ? "cvs.tailor.balance" : "cvs.tailor.notEnough",
        values: { balance: tailor.balance, cost: tailor.cost },
      })}
    </p>
  );
}
