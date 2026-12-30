import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { OFFER_STEPS } from "../../../../models/MyOffer";
import type { OfferFiltersBehavior } from "../useOfferFilters";

/** Les étapes et leur nombre ; la rangée défile sur un petit écran. */
export function StepPills({ filters }: { filters: OfferFiltersBehavior }) {
  const { formatMessage } = useI18n();

  return (
    <ChoiceGroup
      aria-label={formatMessage({ id: "myOffers.filters.step" })}
      value={filters.filters.step}
      onChange={filters.chooseStep}
      className="-mx-3 flex gap-1.5 overflow-x-auto px-3 py-1 [scrollbar-width:none] md:mx-0 md:flex-wrap md:px-0"
    >
      {(["all", ...OFFER_STEPS] as const).map((step) => (
        <Choice
          key={step}
          value={step}
          className="min-h-11 shrink-0 rounded-full bg-header-muted px-3.5 text-sm font-semibold whitespace-nowrap text-header-foreground tabular-nums outline-none focus-visible:ring-3 focus-visible:ring-highlight data-pressed:bg-card data-pressed:text-primary md:bg-card md:text-foreground md:focus-visible:ring-ring/50 md:data-pressed:bg-primary md:data-pressed:text-primary-foreground"
        >
          {formatMessage({
            id: `myOffers.step.${step}`,
            values: { count: filters.counts[step] },
          })}
        </Choice>
      ))}
    </ChoiceGroup>
  );
}
