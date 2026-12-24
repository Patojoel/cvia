import { Link } from "react-router-dom";

import { Busy } from "@/components/feedback/Busy";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { CreditPack } from "../../../../models/CreditPack";
import { useCreditPacks } from "./useCreditPacks";

/** UC-022 (E17) : les packs du pays du compte, le prix affiché avant tout achat. */
export function CreditPacksSection() {
  const { formatMessage } = useI18n();
  const section = useCreditPacks();

  return (
    <section
      aria-labelledby="credit-packs-title"
      className="surface flex flex-col gap-2 p-1.5 pt-2.5 md:p-4"
    >
      <h2
        id="credit-packs-title"
        className="px-1.5 text-base font-semibold md:px-0"
      >
        {formatMessage({ id: "pages.credits.packs.title" })}
      </h2>

      {section.isError ? (
        <QueryError
          error={section.error}
          onRetry={section.retry}
          isRetrying={section.isRetrying}
        />
      ) : section.isInitialLoading ? (
        <div className="grid grid-cols-3 gap-1.5" aria-busy="true">
          <Skeleton className="h-31 rounded-xl" />
          <Skeleton className="h-31 rounded-xl" />
          <Skeleton className="h-31 rounded-xl" />
        </div>
      ) : section.isClosed ? (
        <p className="px-1.5 pb-2 text-sm text-muted-foreground">
          {formatMessage({ id: "pages.credits.packs.closed" })}
        </p>
      ) : (
        <Busy busy={section.isRefetching}>
          <ul className="grid grid-cols-3 gap-1.5 md:gap-3">
            {section.packs.map((pack) => (
              <PackTile
                key={pack.id}
                pack={pack}
                price={section.priceOf(pack)}
                currency={section.currency ?? ""}
              />
            ))}
          </ul>
          {section.featuredCode && (
            <p className="pt-2 pb-1 text-center text-[0.8125rem] text-muted-foreground">
              {formatMessage({
                id: "pages.credits.packs.featuredHint",
                values: {
                  name: formatMessage({
                    id: `pages.credits.packs.names.${section.featuredCode}`,
                  }),
                },
              })}
            </p>
          )}
        </Busy>
      )}
    </section>
  );
}

/** R2, R3 : nom, crédits et prix ; le pack mis en avant est plein. Toucher la tuile mène au paiement (UC-023). */
function PackTile({
  pack,
  price,
  currency,
}: {
  pack: CreditPack;
  price: number;
  currency: string;
}) {
  const { formatMessage, formatNumber } = useI18n();
  const small = cn(
    "text-xs",
    !pack.isFeatured && "font-normal text-muted-foreground",
  );

  return (
    <li>
      <Link
        to={candidatePaths.payPack(pack.id)}
        className={cn(
          "flex min-h-31 flex-col items-center justify-center gap-0.5 rounded-[0.875rem] border-[1.5px] px-0.5 py-2 text-center outline-none focus-visible:ring-3 focus-visible:ring-ring/40",
          pack.isFeatured
            ? "border-primary bg-primary text-primary-foreground hover:bg-primary/90"
            : "hover:bg-muted",
        )}
      >
        {pack.code !== "other" && (
          <span className={small}>
            {formatMessage({ id: `pages.credits.packs.names.${pack.code}` })}
          </span>
        )}
        <span className="text-2xl leading-tight font-semibold tabular-nums">
          {formatNumber(pack.credits)}
        </span>
        <span className={small}>
          {formatMessage({
            id: "pages.credits.packs.unit",
            values: { count: pack.credits },
          })}
        </span>
        <span className="text-sm font-semibold tabular-nums">
          {formatNumber(price, { style: "currency", currency })}
        </span>
      </Link>
    </li>
  );
}
