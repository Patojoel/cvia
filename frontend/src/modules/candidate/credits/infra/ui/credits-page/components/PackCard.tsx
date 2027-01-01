import { CheckIcon, ChevronRightIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import { CreditCoinsIllustration } from "@/components/illustrations";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { PackOffer } from "./useCreditPacks";

/**
 * UC-022 R2, R3 : un pack, ce qu'il permet de faire et son prix. Le plus choisi
 * est plein, et dépasse les autres sur ordinateur. Toute la carte mène au
 * paiement (UC-023).
 */
export function PackCard({ offer }: { offer: PackOffer }) {
  const { formatMessage, formatNumber } = useI18n();
  const { pack, currency, uses } = offer;
  const soft = pack.isFeatured
    ? "text-primary-foreground/85"
    : "text-muted-foreground";

  return (
    <li>
      <Link
        to={candidatePaths.payPack(pack.id)}
        className={cn(
          "surface grid grid-cols-[auto_1fr_auto] items-center gap-x-3 gap-y-2.5 p-3 outline-none focus-visible:ring-3 focus-visible:ring-ring/40",
          "[grid-template-areas:'coins_name_badge'_'uses_uses_uses'_'price_price_choose']",
          "lg:gap-y-3 lg:p-5 lg:[grid-template-areas:'coins_._badge'_'name_name_name'_'price_price_price'_'uses_uses_uses'_'choose_choose_choose']",
          pack.isFeatured
            ? "bg-primary text-primary-foreground hover:bg-primary/90 lg:py-8"
            : "hover:bg-muted",
        )}
      >
        <CreditCoinsIllustration
          size={offer.size}
          className="-ml-1 h-12 [grid-area:coins] lg:h-16"
        />
        <span className="flex min-w-0 flex-col [grid-area:name] lg:flex-col-reverse">
          <span className="text-lg leading-tight font-semibold lg:text-[2rem]">
            {formatMessage({
              id: "pages.credits.packs.credits",
              values: { count: pack.credits },
            })}
          </span>
          <span className={cn("text-[0.8125rem] lg:text-sm", soft)}>
            {formatMessage({
              id: "pages.credits.payment.packName",
              values: { name: pack.name },
            })}
          </span>
        </span>
        {pack.isFeatured && (
          <span className="self-start rounded-full bg-highlight px-2.5 py-0.5 text-xs font-semibold text-highlight-foreground [grid-area:badge]">
            {formatMessage({ id: "pages.credits.packs.featured" })}
          </span>
        )}
        <span className="flex flex-wrap gap-x-3 gap-y-1 text-sm [grid-area:uses] lg:flex-col">
          {uses.tailoredCvs > 0 && (
            <Use isFeatured={pack.isFeatured}>
              {formatMessage({
                id: "pages.credits.packs.uses.tailoredCvs",
                values: { count: uses.tailoredCvs },
              })}
            </Use>
          )}
          {uses.jobSearches > 0 && (
            <Use isFeatured={pack.isFeatured}>
              {formatMessage({
                id: "pages.credits.packs.uses.jobSearches",
                values: { count: uses.jobSearches },
              })}
            </Use>
          )}
        </span>
        <span className="flex flex-col tabular-nums [grid-area:price] lg:flex-row lg:flex-wrap lg:items-baseline lg:gap-x-2">
          <span className="text-lg leading-tight font-semibold lg:text-xl">
            {formatNumber(offer.price, { style: "currency", currency })}
          </span>
          <span className={cn("text-[0.8125rem]", soft)}>
            {formatMessage({
              id: "pages.credits.packs.perCredit",
              values: {
                price: formatNumber(offer.perCredit, {
                  style: "currency",
                  currency,
                }),
              },
            })}
          </span>
        </span>
        <span
          className={cn(
            "flex min-h-11 items-center justify-center gap-1 rounded-full pr-3 pl-4 text-[0.9375rem] font-semibold [grid-area:choose] lg:mt-1 lg:min-h-12",
            pack.isFeatured
              ? "bg-primary-foreground text-primary"
              : "bg-secondary text-secondary-foreground",
          )}
        >
          {formatMessage({ id: "pages.credits.packs.choose" })}
          <ChevronRightIcon aria-hidden="true" className="size-5" />
        </span>
      </Link>
    </li>
  );
}

function Use({
  isFeatured,
  children,
}: {
  isFeatured: boolean;
  children: ReactNode;
}) {
  return (
    <span className="flex items-center gap-1.5">
      <CheckIcon
        aria-hidden="true"
        className={cn("size-4 shrink-0", !isFeatured && "text-tile-green")}
      />
      {children}
    </span>
  );
}
