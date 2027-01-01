import { BlockLoader } from "@/components/feedback/Loaders";
import { Busy } from "@/components/feedback/Busy";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { PaymentMethodLogos } from "../../payment-method-logo/PaymentMethodLogos";
import { useTopUpMethods } from "../../top-up/useTopUpMethods";
import { PackCard } from "./PackCard";
import { useCreditPacks } from "./useCreditPacks";

/** UC-022 (E17) : les packs du pays du compte, le prix affiché avant tout achat. */
export function CreditPacksSection() {
  const { formatMessage } = useI18n();
  const section = useCreditPacks();
  const topUp = useTopUpMethods();

  return (
    <section
      aria-labelledby="credit-packs-title"
      className="flex flex-col gap-2 md:gap-3"
    >
      <h2 id="credit-packs-title" className="px-1 text-base font-semibold">
        {formatMessage({ id: "pages.credits.packs.title" })}
      </h2>

      {section.isError ? (
        <QueryError
          error={section.error}
          onRetry={section.retry}
          isRetrying={section.isRetrying}
        />
      ) : section.isInitialLoading ? (
        <BlockLoader label={formatMessage({ id: "loading.packs" })} />
      ) : section.isClosed ? (
        <div className="surface flex flex-col items-start gap-2 p-3">
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "pages.credits.packs.closed" })}
          </p>
          <Button
            variant="outline"
            pendingLabel={
              section.isRetrying && formatMessage({ id: "loading.retry" })
            }
            onClick={section.retry}
          >
            {formatMessage({ id: "pages.credits.packs.recheck" })}
          </Button>
        </div>
      ) : (
        <Busy
          busy={section.isRefetching}
          className="flex flex-col gap-3 md:gap-4"
        >
          <ul className="grid gap-3 lg:grid-cols-[repeat(auto-fit,minmax(11.5rem,1fr))] lg:items-center lg:gap-4">
            {section.offers.map((offer) => (
              <PackCard key={offer.pack.id} offer={offer} />
            ))}
          </ul>
          <div className="flex flex-col items-center gap-2 text-center text-[0.8125rem] text-muted-foreground">
            {topUp.isOpen && (
              <p className="flex flex-wrap items-center justify-center gap-2">
                {formatMessage({ id: "credits.payWith" })}
                <PaymentMethodLogos methods={topUp.methods} />
              </p>
            )}
            <p>{formatMessage({ id: "pages.credits.packs.kept" })}</p>
          </div>
        </Busy>
      )}
    </section>
  );
}
