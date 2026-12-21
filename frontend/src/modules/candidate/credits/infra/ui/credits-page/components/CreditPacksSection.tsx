import { Link } from "react-router-dom";

import { Busy } from "@/components/feedback/Busy";
import { Badge } from "@/components/ui/badge";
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
    <section aria-labelledby="credit-packs-title" className="space-y-3">
      <h2 id="credit-packs-title" className="text-lg">
        {formatMessage({ id: "pages.credits.packs.title" })}
      </h2>

      {section.isError ? (
        <QueryError
          error={section.error}
          onRetry={section.retry}
          isRetrying={section.isRetrying}
        />
      ) : section.isInitialLoading ? (
        <div className="grid gap-3 md:grid-cols-3" aria-busy="true">
          <Skeleton className="h-24 rounded-2xl" />
          <Skeleton className="h-24 rounded-2xl" />
          <Skeleton className="h-24 rounded-2xl" />
        </div>
      ) : section.isClosed ? (
        <p className="rounded-2xl border px-4 py-4 text-sm text-muted-foreground">
          {formatMessage({ id: "pages.credits.packs.closed" })}
        </p>
      ) : (
        <Busy busy={section.isRefetching}>
          <ul className="grid gap-3 md:grid-cols-3">
            {section.packs.map((pack) => (
              <PackCard
                key={pack.id}
                pack={pack}
                price={section.priceOf(pack)}
                currency={section.currency ?? ""}
              />
            ))}
          </ul>
        </Busy>
      )}
    </section>
  );
}

/** R2, R3 : nom, crédits et prix ; le pack mis en avant porte « Le plus choisi ». Toucher la carte mène au paiement (UC-023). */
function PackCard({
  pack,
  price,
  currency,
}: {
  pack: CreditPack;
  price: number;
  currency: string;
}) {
  const { formatMessage, formatNumber } = useI18n();

  return (
    <li>
      <Link
        to={candidatePaths.payPack(pack.id)}
        className={cn(
          "flex min-h-24 flex-col gap-1 rounded-2xl border bg-card p-4 transition-colors hover:bg-muted/50 focus-visible:outline-2 focus-visible:outline-ring",
          pack.isFeatured && "border-primary ring-1 ring-primary",
        )}
      >
        <div className="flex min-h-6 items-center justify-between gap-2">
          <span className="text-sm font-medium text-muted-foreground">
            {pack.code === "other"
              ? null
              : formatMessage({ id: `pages.credits.packs.names.${pack.code}` })}
          </span>
          {pack.isFeatured && (
            <Badge>
              {formatMessage({ id: "pages.credits.packs.featured" })}
            </Badge>
          )}
        </div>
        <p className="text-xl font-semibold">
          {formatMessage({
            id: "pages.credits.packs.credits",
            values: { count: pack.credits },
          })}
        </p>
        <p className="text-sm tabular-nums">
          {formatNumber(price, { style: "currency", currency })}
        </p>
      </Link>
    </li>
  );
}
