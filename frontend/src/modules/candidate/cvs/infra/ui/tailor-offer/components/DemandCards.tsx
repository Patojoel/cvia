import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import { PillList } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";

import type { OfferDemand } from "../../../../models/OfferComparison";
import { ScoreNotice } from "../../score/components/ScoreNotice";
import { ScoreRows } from "../../score/components/ScoreRows";
import { ScoreSheet } from "../../score/components/ScoreSheet";
import type { TailorOfferBehavior } from "../useTailorOffer";

/** UC-068, UC-094 : ce qui reste à préciser, à renforcer, déjà prouvé, et ce qui n'y sera pas. */
export function DemandCards({ tailor }: { tailor: TailorOfferBehavior }) {
  const { comparison } = tailor;
  return comparison.isFar ? (
    <FarCards tailor={tailor} />
  ) : (
    <>
      {comparison.pending.length > 0 && <PendingCard tailor={tailor} />}
      <ReviewCards tailor={tailor} />
      {comparison.never.length > 0 && <NeverCard tailor={tailor} />}
      {comparison.score && <ScoreSheet parts={comparison.score.parts} />}
    </>
  );
}

function PendingCard({ tailor }: { tailor: TailorOfferBehavior }) {
  const { formatMessage } = useI18n();
  const { pending } = tailor.comparison;
  return (
    <section className="flex flex-col gap-2.5 rounded-[1.125rem] bg-highlight p-3.5 text-highlight-foreground md:p-4">
      <h3 className="text-lg leading-tight">
        {formatMessage({
          id: "tailoring.pending.title",
          values: { count: pending.length },
        })}
      </h3>
      <DemandPills demands={pending} />
      <p className="text-sm">
        {formatMessage({ id: "tailoring.pending.text" })}
      </p>
      {tailor.alreadyTailored && (
        <Link
          to={tailor.questionsHref}
          className={buttonVariants({ className: "self-start" })}
        >
          {formatMessage({ id: "tailoring.pending.answer" })}
        </Link>
      )}
    </section>
  );
}

function DemandPills({ demands }: { demands: readonly OfferDemand[] }) {
  return (
    <ul className="flex flex-wrap gap-2">
      {demands.map((demand) => (
        <li
          key={demand.label}
          className="rounded-full bg-highlight-foreground px-3 py-1.5 text-sm font-semibold text-highlight"
        >
          {demand.label}
        </li>
      ))}
    </ul>
  );
}

function ReviewCards({ tailor }: { tailor: TailorOfferBehavior }) {
  const { formatMessage } = useI18n();
  const { review, retry, isRetrying } = tailor.comparison;
  if (!review)
    return (
      <ScoreNotice
        phase="unavailable"
        value={null}
        subject="offer"
        retry={retry}
        isRetrying={isRetrying}
      />
    );
  return (
    <>
      {review.toStrengthen.length > 0 && (
        <section className="surface px-3 pt-3 pb-1 md:px-4">
          <h3 className="text-base">
            {formatMessage({ id: "score.strengthen" })}
          </h3>
          <ScoreRows rows={review.toStrengthen} />
        </section>
      )}
      <section className="surface px-3 pt-3 pb-1 md:px-4">
        <h3 className="text-base">{formatMessage({ id: "score.proven" })}</h3>
        {review.proven.length === 0 ? (
          <p className="py-2.5 text-sm text-muted-foreground">
            {formatMessage({ id: "score.provenNone" })}
          </p>
        ) : (
          <ScoreRows rows={review.proven} />
        )}
      </section>
    </>
  );
}

function NeverCard({ tailor }: { tailor: TailorOfferBehavior }) {
  const { formatMessage } = useI18n();
  const { never, pending } = tailor.comparison;
  return (
    <section className="surface flex flex-col gap-2 p-3.5 md:p-4">
      <h3 className="text-base">
        {formatMessage({ id: "tailoring.never.title" })}
      </h3>
      <PillList items={never.map((demand) => demand.label)} />
      <p className="text-[0.8125rem] text-muted-foreground">
        {formatMessage({ id: "tailoring.never.text" })}
      </p>
      {pending.length === 0 && (
        <Link
          to={tailor.questionsHref}
          className={buttonVariants({
            variant: "secondary",
            className: "self-start",
          })}
        >
          {formatMessage({ id: "tailoring.never.review" })}
        </Link>
      )}
    </section>
  );
}

/** R8 : prévenir avant tout débit que l'offre est loin du CV. */
function FarCards({ tailor }: { tailor: TailorOfferBehavior }) {
  const { formatMessage } = useI18n();
  const { pending, never } = tailor.comparison;
  return (
    <>
      <section className="surface flex flex-col gap-2.5 p-3.5 md:p-4">
        <h3 className="text-base">
          {formatMessage({ id: "tailoring.far.more" })}
        </h3>
        <PillList
          items={[...pending, ...never].map((demand) => demand.label)}
        />
      </section>
      <section className="flex flex-col gap-1.5 rounded-[1.125rem] bg-highlight p-4 text-highlight-foreground">
        <h3 className="text-xl leading-tight">
          {formatMessage({ id: "tailoring.far.knowTitle" })}
        </h3>
        <p className="text-[0.9375rem]">
          {formatMessage({
            id: "tailoring.far.knowText",
            values: { count: pending.length },
          })}
        </p>
      </section>
      {tailor.comparison.score && (
        <ScoreSheet parts={tailor.comparison.score.parts} />
      )}
      <div className="flex flex-wrap items-center justify-between gap-x-3 px-1">
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "tailoring.far.noDebit" })}
        </p>
        {!tailor.alreadyTailored && tailor.canAfford && (
          <Button
            variant="link"
            className="px-0"
            pendingLabel={
              tailor.sending && formatMessage({ id: "loading.adapt" })
            }
            onClick={tailor.generate}
          >
            {formatMessage({ id: "tailoring.cta.without" })}
            <CreditPrice cost={tailor.cost} />
          </Button>
        )}
      </div>
    </>
  );
}
