import { useId } from "react";

import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";

import { MaxPrice } from "../../components/MaxPrice";
import type { SearchFormPageBehavior } from "../useSearchFormPage";

/** UC-121 R3 : combien d'offres, avec le prix écrit à côté. */
export function OffersChoice({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const titleId = useId();
  const { purchase, ready } = page;
  if (!purchase) return null;
  const Price = purchase.kind === "exact" ? CreditPrice : MaxPrice;

  return (
    <div className="surface flex flex-col gap-2 p-3 md:p-4">
      <h2 id={titleId} className="text-base font-semibold">
        {formatMessage({ id: "jobSearches.form.howMany" })}
      </h2>
      <RadioGroup
        aria-labelledby={titleId}
        value={purchase.offers}
        onValueChange={(value) => page.place.setOffers(Number(value))}
        className="grid grid-cols-2 gap-2"
      >
        {ready.prices.map((price) => (
          <label
            key={price.offers}
            className="flex min-h-18 cursor-pointer flex-col items-start justify-center gap-1.5 rounded-xl border-[1.5px] border-input px-2.5 py-2 *:data-[slot=pill]:max-w-full *:data-[slot=pill]:py-1.5 *:data-[slot=pill]:leading-tight *:data-[slot=pill]:whitespace-normal has-data-checked:border-primary has-data-checked:bg-secondary"
          >
            <span className="flex items-center gap-2 font-semibold">
              <RadioGroupItem value={price.offers} />
              {formatMessage({
                id:
                  price.offers === ready.offers
                    ? "jobSearches.form.allOffers"
                    : "jobSearches.form.offers",
                values: { count: price.offers },
              })}
            </span>
            <Price cost={price.credits} />
          </label>
        ))}
      </RadioGroup>
    </div>
  );
}
